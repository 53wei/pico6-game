using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyAlpineMR
{
    public enum AlpineTimePhase
    {
        Morning = 0,
        Afternoon = 1,
        Dusk = 2,
        StarryNight = 3
    }

    /// <summary>
    /// MR 昼夜天光、黄昏逐次亮灯（壁炉暖窗 -> 篝火 -> 路灯）、低模 20 面体炊烟与日夜翻面拨钮控制器。
    /// 严格遵循 PICO Spatial Engine 限制：不使用 MaterialPropertyBlock，全部采用预置亮/灭双 URP 材质切换。
    /// </summary>
    public class MRAlpineTimeAndLightController : MonoBehaviour
    {
        [Header("MR Passthrough Camera Setup")]
        [Tooltip("强制主相机背景透明(RGBA 0,0,0,0)，确保在 PICO MR 透视中显示真实物理桌面")]
        public bool enforceMRTransparentCamera = true;

        [Header("Autonomous Day-Night Cycle")]
        [Tooltip("不干预时缓慢自动流转昼夜")]
        public bool autoProgressTime = true;
        [Tooltip("完整一天对应的现实秒数（默认 240 秒 = 4 分钟一轮，便于观察生态变化；正式常驻可设为 1200 秒）")]
        public float fullDayDurationSeconds = 240f;
        [Range(0f, 1f)]
        public float normalizedTimeOfDay = 0.28f; // 0=午夜, 0.25=清晨, 0.5=正午, 0.75=黄昏

        [Header("Scene Lights (Directional + Point Lights supported by PICO Spatial)")]
        public Light sunDirectionalLight;
        public Light cabinWarmPointLight;
        public Light campfirePointLight;
        public Light lanternPointLight;

        [Header("Named Nodes")]
        public Transform dayNightDialKnob;
        public Transform chimneyPoint;

        [Header("Pre-Baked Lit/Dim URP Materials (No MaterialPropertyBlock)")]
        public Material windowLitMat;
        public Material windowDimMat;
        public Material fireLitMat;
        public Material fireDimMat;
        public Material lampLitMat;
        public Material lampDimMat;
        public Material smokeLowPolyMat;

        private readonly List<Renderer> _windowRenderers = new List<Renderer>();
        private readonly List<Renderer> _fireRenderers = new List<Renderer>();
        private readonly List<Renderer> _lampRenderers = new List<Renderer>();
        private readonly List<Transform> _smokePuffs = new List<Transform>();

        private Quaternion _dialBaseLocalRot = Quaternion.identity;
        private bool _dialBaseCaptured;

        // 黄昏逐次亮灯 / 清晨反向熄灭计时状态
        private bool _wasNightMode;
        private float _staggerTimer;
        private bool _cabinLitState;
        private bool _fireLitState;
        private bool _lampLitState;

        // URP punctual lights attenuate with 1 / distance². The island is only 28 cm across.
        private const float WarmLightIntensity = .0013f;
        private static Mesh _cachedIcosahedronMesh;
        private float _lanternRewardTime;
        private UnityEngine.Rendering.AmbientMode _originalAmbientMode;
        private Color _originalAmbient;
        private bool _appliedAmbient;
        private bool RewardActive => _lanternRewardTime > 0f;

        public void CelebrateLantern()
        {
            _lanternRewardTime = MRFireflyQuest.CelebrationSeconds;
            RefreshDynamicPropLights();
        }

        private void OnDisable()
        {
            if (!_appliedAmbient) return;
            RenderSettings.ambientLight = _originalAmbient;
            RenderSettings.ambientMode = _originalAmbientMode;
            _appliedAmbient = false;
        }

        public bool IsNightOrDusk => normalizedTimeOfDay >= 0.68f || normalizedTimeOfDay <= 0.20f;
        public event Action<AlpineTimePhase> OnPhaseSteppedManually;

        private void Awake()
        {
            ConfigureMRPassthroughCamera();
            AutoBindNamedNodes();
            // Keep the light above Unity's low-intensity culling threshold and tune the tint
            // at the source. Each position is local to the corresponding baked prefab.
            PlaceWarmLight(cabinWarmPointLight, new Vector3(.0086f, .018f, -.033f), new Color(.28f, .137f, .049f));
            PlaceWarmLight(campfirePointLight, Vector3.up * .021f, new Color(.36f, .151f, .042f));
            PlaceWarmLight(lanternPointLight, new Vector3(.01f, .019f, 0f), new Color(.22f, .119f, .042f));
            InitializeLowPolyChimneySmoke();
            SyncLightingImmediate();
        }

        private static void PlaceWarmLight(Light lamp, Vector3 position, Color tint)
        {
            if (!lamp) return;
            lamp.transform.localPosition = position;
            lamp.range = .055f;
            lamp.color = tint;
        }

        public void ConfigureMRPassthroughCamera()
        {
            if (!enforceMRTransparentCamera) return;
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            }
        }

        public void AutoBindNamedNodes()
        {
            _windowRenderers.Clear();
            _fireRenderers.Clear();
            _lampRenderers.Clear();

            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n.IndexOf("Window_Glow", StringComparison.OrdinalIgnoreCase) >= 0)
                    _windowRenderers.Add(r);
                else if (n.IndexOf("Fire_Glow", StringComparison.OrdinalIgnoreCase) >= 0)
                    _fireRenderers.Add(r);
                else if (n.IndexOf("Lamp_Glow", StringComparison.OrdinalIgnoreCase) >= 0)
                    _lampRenderers.Add(r);
            }

            if (dayNightDialKnob == null)
                dayNightDialKnob = FindExactOrContainingChild(transform, "DayNight_Dial_Knob");

            if (dayNightDialKnob != null && !_dialBaseCaptured)
            {
                _dialBaseLocalRot = dayNightDialKnob.localRotation;
                _dialBaseCaptured = true;
            }

            if (chimneyPoint == null)
                chimneyPoint = FindExactOrContainingChild(transform, "Chimney_Point");

            if (sunDirectionalLight == null)
            {
                foreach (Light l in FindObjectsOfType<Light>())
                {
                    if (l.type == LightType.Directional) { sunDirectionalLight = l; break; }
                }
            }
        }

        private void InitializeLowPolyChimneySmoke()
        {
            if (chimneyPoint == null || _smokePuffs.Count > 0) return;

            if (smokeLowPolyMat == null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit == null) urpLit = Shader.Find("Standard");
                smokeLowPolyMat = new Material(urpLit) { color = new Color(0.93f, 0.94f, 0.96f, 1f) };
                if (smokeLowPolyMat.HasProperty("_BaseColor"))
                    smokeLowPolyMat.SetColor("_BaseColor", new Color(0.93f, 0.94f, 0.96f, 1f));
            }

            Mesh icoMesh = GetOrCreateLowPolyIcosahedronMesh(); // 每个仅 20 面（4 朵合计 80 面，省掉 3,000 面！）
            for (int i = 0; i < 4; i++)
            {
                GameObject puff = new GameObject($"LowPoly_SmokePuff_{i}");
                puff.transform.SetParent(chimneyPoint, false);
                MeshFilter mf = puff.AddComponent<MeshFilter>();
                mf.sharedMesh = icoMesh;
                MeshRenderer mr = puff.AddComponent<MeshRenderer>();
                mr.sharedMaterial = smokeLowPolyMat;
                _smokePuffs.Add(puff.transform);
            }
        }

        /// <summary>
        /// 存档恢复或初始化时立即同步全部灯光、材质与日夜拨钮，不播放逐次过渡演出
        /// </summary>
        public void SyncLightingImmediate()
        {
            bool night = IsNightOrDusk;
            _wasNightMode = night;
            _staggerTimer = 10f;

            ApplyGroupLit(_windowRenderers, windowLitMat, windowDimMat, cabinWarmPointLight, night, WarmLightIntensity);
            ApplyGroupLit(_fireRenderers, fireLitMat, fireDimMat, campfirePointLight, night, WarmLightIntensity);
            ApplyGroupLit(_lampRenderers, lampLitMat, lampDimMat, lanternPointLight, night || RewardActive, WarmLightIntensity);
            _cabinLitState = _fireLitState = _lampLitState = night;

            UpdateSunLight(true);
            if (dayNightDialKnob != null && _dialBaseCaptured)
            {
                float targetYaw = night ? 180f : 0f; // 0° 太阳浮雕面朝玩家，180° 月亮星星浮雕面朝玩家
                dayNightDialKnob.localRotation = _dialBaseLocalRot * Quaternion.Euler(0f, targetYaw, 0f);
            }
        }

        private void Update()
        {
            if (autoProgressTime && fullDayDurationSeconds > 1f)
            {
                normalizedTimeOfDay = Mathf.Repeat(normalizedTimeOfDay + Time.deltaTime / fullDayDurationSeconds, 1f);
            }

            if (RewardActive)
            {
                _lanternRewardTime -= Time.deltaTime;
                if (!RewardActive) RefreshDynamicPropLights();
            }
            UpdateSunLight(false);
            UpdateStaggeredWarmLights();
            UpdateDialRotation();
            UpdateChimneySmoke();
        }

        public void StepNextTimePhase()
        {
            AlpineTimePhase next;
            if (normalizedTimeOfDay >= 0.20f && normalizedTimeOfDay < 0.42f)
            {
                normalizedTimeOfDay = 0.50f;
                next = AlpineTimePhase.Afternoon;
            }
            else if (normalizedTimeOfDay >= 0.42f && normalizedTimeOfDay < 0.68f)
            {
                normalizedTimeOfDay = 0.73f;
                next = AlpineTimePhase.Dusk;
            }
            else if (normalizedTimeOfDay >= 0.68f && normalizedTimeOfDay < 0.88f)
            {
                normalizedTimeOfDay = 0.05f;
                next = AlpineTimePhase.StarryNight;
            }
            else
            {
                normalizedTimeOfDay = 0.28f;
                next = AlpineTimePhase.Morning;
            }

            OnPhaseSteppedManually?.Invoke(next);
        }

        private void UpdateSunLight(bool immediate)
        {
            if (sunDirectionalLight == null) return;

            if (!_appliedAmbient)
            {
                _originalAmbientMode = RenderSettings.ambientMode;
                _originalAmbient = RenderSettings.ambientLight;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                _appliedAmbient = true;
            }
            float sunAzimuth = -40f * Mathf.Sin(normalizedTimeOfDay * Mathf.PI * 2f);
            float daylight = Mathf.Clamp01(Mathf.Sin(normalizedTimeOfDay * Mathf.PI * 2f - Mathf.PI * 0.5f) * 1.15f + 0.35f);
            sunDirectionalLight.transform.localRotation = Quaternion.Euler(Mathf.Lerp(18f, 60f, daylight), sunAzimuth, 0f);

            // Cool sky fill keeps facets readable without a skybox behind the MR volume.
            Color fill = Color.Lerp(new Color(.32f, .39f, .56f), new Color(.66f, .71f, .78f), daylight);
            RenderSettings.ambientLight = immediate ? fill : Color.Lerp(RenderSettings.ambientLight, fill, Time.deltaTime * 4f);

            Color nightBlue = new Color(0.45f, 0.55f, 0.78f);
            Color duskAmber = new Color(1.00f, 0.86f, 0.72f);
            Color noonWarmWhite = new Color(1.00f, 0.97f, 0.91f);

            float twilight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(daylight - .46f) * 2.5f);
            Color targetColor = Color.Lerp(Color.Lerp(nightBlue, noonWarmWhite, daylight), duskAmber, twilight);
            sunDirectionalLight.color = immediate ? targetColor : Color.Lerp(sunDirectionalLight.color, targetColor, Time.deltaTime * 4f);
            sunDirectionalLight.intensity = Mathf.Lerp(.35f, 1.08f, daylight);
        }

        private void UpdateStaggeredWarmLights()
        {
            bool night = IsNightOrDusk;
            if (night != _wasNightMode)
            {
                _wasNightMode = night;
                _staggerTimer = 0f;
            }

            _staggerTimer += Time.deltaTime;

            // Do not flash lights that have not finished switching when the dial is tapped quickly.
            bool wantCabin = night || (_cabinLitState && _staggerTimer < 2.4f);
            bool wantFire = night ? (_fireLitState || _staggerTimer >= 1.5f)
                                  : (_fireLitState && _staggerTimer < 1.2f);
            bool wantLamp = night && (_lampLitState || _staggerTimer >= 3f);
            if (wantCabin != _cabinLitState)
            {
                _cabinLitState = wantCabin;
                ApplyGroupLit(_windowRenderers, windowLitMat, windowDimMat, cabinWarmPointLight, wantCabin, WarmLightIntensity);
            }
            if (wantFire != _fireLitState)
            {
                _fireLitState = wantFire;
                ApplyGroupLit(_fireRenderers, fireLitMat, fireDimMat, campfirePointLight, wantFire, WarmLightIntensity);
            }
            if (wantLamp != _lampLitState)
            {
                _lampLitState = wantLamp;
                ApplyGroupLit(_lampRenderers, lampLitMat, lampDimMat, lanternPointLight, wantLamp || RewardActive, WarmLightIntensity);
            }

            // 篝火点光源轻微呼吸跳动
            if (_fireLitState && campfirePointLight != null && campfirePointLight.enabled)
            {
                float flicker = 0.88f + 0.18f * Mathf.PerlinNoise(Time.time * 5.2f, 1.7f);
                campfirePointLight.intensity = WarmLightIntensity * flicker;
            }
        }

        private static void ApplyGroupLit(List<Renderer> renderers, Material litMat, Material dimMat, Light ptLight, bool lit, float lightIntensity)
        {
            Material targetMat = lit ? litMat : dimMat;
            if (targetMat != null)
            {
                for (int i = 0; i < renderers.Count; i++)
                {
                    if (renderers[i] != null)
                        renderers[i].sharedMaterial = targetMat;
                }
            }

            if (ptLight != null)
            {
                ptLight.enabled = lit && ptLight.gameObject.activeInHierarchy;
                ptLight.intensity = lit ? lightIntensity : 0f;
            }
        }

        public void RefreshDynamicPropLights()
        {
            AutoBindNamedNodes();
            ApplyGroupLit(_lampRenderers, lampLitMat, lampDimMat, lanternPointLight, _lampLitState || RewardActive, WarmLightIntensity);
        }

        private void UpdateDialRotation()
        {
            if (dayNightDialKnob == null || !_dialBaseCaptured) return;
            // 绕局部 Y 轴在 0°（太阳面）与 180°（月亮星星面）间翻面，底部支脚保持朝下不变形
            float targetYaw = IsNightOrDusk ? 180f : 0f;
            Quaternion targetRot = _dialBaseLocalRot * Quaternion.Euler(0f, targetYaw, 0f);
            dayNightDialKnob.localRotation = Quaternion.Slerp(dayNightDialKnob.localRotation, targetRot, Time.deltaTime * 7f);
        }

        private void UpdateChimneySmoke()
        {
            if (_smokePuffs.Count == 0) return;

            bool emitSmoke = _cabinLitState || normalizedTimeOfDay < 0.35f;
            for (int i = 0; i < _smokePuffs.Count; i++)
            {
                Transform puff = _smokePuffs[i];
                if (!emitSmoke)
                {
                    puff.gameObject.SetActive(false);
                    continue;
                }

                puff.gameObject.SetActive(true);
                float cycle = Mathf.Repeat(Time.time * 0.32f + i * 0.25f, 1f);
                float height = cycle * 0.046f;
                float driftX = Mathf.Sin(cycle * Mathf.PI * 2f + i) * 0.0055f;
                puff.localPosition = new Vector3(driftX, height, -cycle * 0.004f);

                float radius = Mathf.Sin(cycle * Mathf.PI) * 0.0042f + 0.0010f;
                puff.localScale = Vector3.one * radius;
            }
        }

        public static Transform FindExactOrContainingChild(Transform root, string targetName)
        {
            if (root == null) return null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in all)
            {
                if (string.Equals(t.name, targetName, StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            foreach (Transform t in all)
            {
                if (t.name.IndexOf(targetName, StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;
            }
            return null;
        }

        public static Mesh GetOrCreateLowPolyIcosahedronMesh()
        {
            if (_cachedIcosahedronMesh != null) return _cachedIcosahedronMesh;

            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] baseVerts =
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            int[] faces =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            // 展开为硬边法线 (20 triangles = 60 vertices)
            Vector3[] verts = new Vector3[faces.Length];
            int[] tris = new int[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                verts[i] = baseVerts[faces[i]];
                tris[i] = i;
            }

            _cachedIcosahedronMesh = new Mesh { name = "LowPoly_Icosahedron_20Tris" };
            _cachedIcosahedronMesh.vertices = verts;
            // Empty top-right swatch in Alpine_SharedPalette is white.
            var uv = new Vector2[verts.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(.99f, .99f);
            _cachedIcosahedronMesh.uv = uv;
            _cachedIcosahedronMesh.triangles = tris;
            _cachedIcosahedronMesh.RecalculateNormals();
            _cachedIcosahedronMesh.RecalculateBounds();
            return _cachedIcosahedronMesh;
        }
    }
}
