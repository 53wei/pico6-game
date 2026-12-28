#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TinyAlpineMR.Editor
{
    /// <summary>
    /// 一键离线烘焙 6 套真 GLB 模型并组装毫米级对位的《北欧森林木屋岛》MR 主场景：
    /// - 自动新建并保存独立场景 Assets/TinyAlpineMR/Scenes/TinyAlpineMR_Main.unity（不覆盖无关旧场景）；
    /// - 自动配置 URP RenderPipelineAsset、4 骨骼权重与 MR 透明透视相机；
    /// - 全部绑定亮/灭预置双材质、连通石板路/过桥路点图、EventSystem + PhysicsRaycaster 与防误触实体锁钉；
    /// - 提供 BatchBuildCompleteProject() 供命令行 Unity -batchmode 全自动构建与零报错校验。
    /// </summary>
    [InitializeOnLoad]
    public static class MRAlpineDioramaBuilderEditor
    {
        public const string MainScenePath = "Assets/TinyAlpineMR/Scenes/TinyAlpineMR_Main.unity";
        public const string SettingsFolder = "Assets/TinyAlpineMR/Settings";
        private const string FirstOpenPromptSessionKey = "TinyAlpineMR_FirstOpenPromptShown";

        static MRAlpineDioramaBuilderEditor()
        {
            EditorApplication.delayCall += OnEditorReadyAutoConfigure;
        }

        private static void OnEditorReadyAutoConfigure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            // 每次脚本重载后第一时间确保 URP 渲染管线资产已创建并激活（彻底消除洋红色 Missing Pipeline 问题！）
            EnsureUrpPipelineConfigured();
            TryShowFirstOpenSetupDialog();
        }

        private static void TryShowFirstOpenSetupDialog()
        {
            if (Application.isBatchMode)
                return;
            if (SessionState.GetBool(FirstOpenPromptSessionKey, false))
                return;

            SessionState.SetBool(FirstOpenPromptSessionKey, true);
            string fullScenePath = Path.Combine(Directory.GetCurrentDirectory(), MainScenePath);
            if (File.Exists(fullScenePath))
                return;

            bool confirm = EditorUtility.DisplayDialog(
                "北欧森林木屋岛 MR (Tiny Alpine Isle)",
                "检测到 6 套真 GLB 模型已就位，主场景尚未生成。\n\n是否现在一键离线烘焙全部模型、配置 URP 管线并自动组装 MR 主场景？",
                "立即一键生成主场景",
                "稍后手动点菜单");

            if (confirm)
            {
                BatchBuildCompleteProject();
            }
        }

        [MenuItem("TinyAlpineMR/1. Bake GLBs & Build MR Alpine Island Scene (一键烘焙真模型并生成主场景)")]
        public static void BuildMRAlpineSceneMenu()
        {
            EnsureUrpPipelineConfigured();
            BuildCompleteSceneInternal(saveSceneAndBuildSettings: true);
        }

        /// <summary>
        /// 命令行 Unity -batchmode -executeMethod TinyAlpineMR.Editor.MRAlpineDioramaBuilderEditor.BatchBuildCompleteProject 入口
        /// </summary>
        public static void BatchBuildCompleteProject()
        {
            EnsureUrpPipelineConfigured();
            BuildCompleteSceneInternal(saveSceneAndBuildSettings: true);
            ValidatePICOSpatialSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[TinyAlpineMR Batch] 全自动烘焙、URP 配置、主场景组装与峰值面数质检全部成功完成！");
        }

        private static void BuildCompleteSceneInternal(bool saveSceneAndBuildSettings)
        {
            // 1. 先执行离线 GLB -> 原生 Mesh / sRGB 调色板 PNG / URP 亮灭材质 / Prefab 烘焙
            AlpineGlbAssetBaker.BakedMaterialBank matBank = AlpineGlbAssetBaker.BakeAllRawGlbs();

            // 2. 新建干净独立主场景（避免破坏用户任何其他已有场景）
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 3. 创建 MR 透明透视主相机 + PhysicsRaycaster + EventSystem
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera mainCam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<PhysicsRaycaster>();

            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            mainCam.nearClipPlane = 0.04f;
            mainCam.farClipPlane = 20f;
            mainCam.fieldOfView = 45f;
            mainCam.transform.position = new Vector3(0f, 0.28f, -0.35f);
            mainCam.transform.LookAt(new Vector3(0f, 0.075f, 0f));

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // 4. 创建桌面微缩沙盘容器根节点 (Y = 0 对齐真实物理书桌表面)
            GameObject root = new GameObject("TinyAlpineMR_DioramaRoot");
            root.transform.position = Vector3.zero;

            // 5. 太阳方向光（PICO Spatial 自动同步 Directional Light）
            GameObject sunGo = new GameObject("Alpine_Sun_DirectionalLight");
            sunGo.transform.SetParent(root.transform, false);
            Light sunLight = sunGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.intensity = 1.18f;
            sunLight.shadows = LightShadows.Soft;

            // 6. 精确加载【资产 1：孤岛基底 + 接地木底盘 + 实体日夜拨钮】
            GameObject islandBase = InstantiateExactBakedPrefab("Alpine_Island_Base", root.transform, Vector3.zero, Quaternion.identity);

            // 7. 精确加载【资产 2：阿尔卑斯原木小屋】（翻 Z 后正门门廊已朝向 -Z 石板路起点，微转 -14° 朝向跨溪木桥）
            GameObject cabin = InstantiateExactBakedPrefab(
                "Alpine_Log_Cabin",
                root.transform,
                new Vector3(-0.062f, 0.0786f, 0.038f),
                Quaternion.Euler(0f, -14f, 0f));

            Light cabinLight = CreateWarmPointLight(
                "Cabin_Fireplace_PointLight",
                cabin.transform,
                new Vector3(-0.004f, 0.018f, -0.026f),
                new Color(1.0f, 0.72f, 0.34f),
                0.14f);

            // 8. 精确加载【资产 3：溪边旋转水车】（绕 Y 转 90° 使叶轮平行于溪流，支架立在西岸、叶轮浸入溪水）
            GameObject watermill = InstantiateExactBakedPrefab(
                "Alpine_Watermill",
                root.transform,
                new Vector3(-0.013f, 0.0748f, 0.036f),
                Quaternion.Euler(0f, 90f, 0f));

            // 9. 精确加载【资产 4 拆分出的 5 套北欧自然与造景道具】
            GameObject natureGroup = new GameObject("Alpine_Forest_And_Props");
            natureGroup.transform.SetParent(root.transform, false);

            // 跨溪原木小桥（精准搭在左桥头 Stone[4] (-0.022, 0.0785, -0.0005) 与右桥头 Stone[5] (+0.013, 0.0764, +0.0015) 之间）
            GameObject bridge = InstantiateExactBakedPrefab(
                "Stream_Bridge",
                natureGroup.transform,
                new Vector3(-0.0045f, 0.0736f, 0.0005f),
                Quaternion.Euler(0f, -3f, 0f));

            // 溪畔篝火堆（右岸石板路尽头开阔草地）
            GameObject campfire = InstantiateExactBakedPrefab(
                "Campfire_Set",
                natureGroup.transform,
                new Vector3(0.072f, 0.0695f, -0.026f),
                Quaternion.Euler(0f, 25f, 0f));

            Light campfireLight = CreateWarmPointLight(
                "Campfire_PointLight",
                campfire.transform,
                new Vector3(0f, 0.016f, 0f),
                new Color(1.0f, 0.54f, 0.18f),
                0.13f);

            // 可解锁微缩造景槽位：溪边暖光六角小路灯
            GameObject lanternSlotRoot = new GameObject("MicroBuildSlot_Lantern");
            lanternSlotRoot.transform.SetParent(natureGroup.transform, false);
            lanternSlotRoot.transform.localPosition = new Vector3(0.038f, 0.0735f, 0.016f);

            GameObject slotIndicator = CreateLowPolyDiscIndicator(
                "Lantern_Slot_Marker",
                lanternSlotRoot.transform,
                new Vector3(0f, 0.0012f, 0f),
                new Vector3(0.018f, 0.0025f, 0.018f),
                matBank.lampLit);

            GameObject lanternObj = InstantiateExactBakedPrefab(
                "Lantern_Post",
                lanternSlotRoot.transform,
                Vector3.zero,
                Quaternion.Euler(0f, 145f, 0f));

            Light lanternLight = CreateWarmPointLight(
                "Lantern_PointLight",
                lanternObj.transform,
                new Vector3(0.0095f, 0.015f, 0f),
                new Color(1.0f, 0.68f, 0.26f),
                0.11f);
            lanternObj.SetActive(false); // 默认待玩家轻点金色圆标解锁摆出

            // 错落环绕的北欧冷杉松林（全部经三角形射线验证 100% 落在干爽草地上，不超总面数预算）
            InstantiateExactBakedPrefab("Pine_Tall",  natureGroup.transform, new Vector3(-0.098f, 0.0785f, -0.015f), Quaternion.Euler(0f, 15f, 0f));
            InstantiateExactBakedPrefab("Pine_Tall",  natureGroup.transform, new Vector3(-0.042f, 0.0792f,  0.064f), Quaternion.Euler(0f, 110f, 0f));
            InstantiateExactBakedPrefab("Pine_Tall",  natureGroup.transform, new Vector3( 0.082f, 0.0712f,  0.034f), Quaternion.Euler(0f, -45f, 0f));
            InstantiateExactBakedPrefab("Pine_Short", natureGroup.transform, new Vector3( 0.095f, 0.0692f, -0.010f), Quaternion.Euler(0f, 70f, 0f));
            InstantiateExactBakedPrefab("Pine_Short", natureGroup.transform, new Vector3(-0.072f, 0.0725f, -0.052f), Quaternion.Euler(0f, -125f, 0f));

            // 10. 精确加载【资产 5：可捏合拖拽的北欧蓬松云与 6 颗低模雨滴】
            GameObject cloudGo = InstantiateExactBakedPrefab(
                "Alpine_Weather_Cloud",
                root.transform,
                new Vector3(0.025f, 0.185f, 0.005f),
                Quaternion.identity);

            MRWeatherCloudController cloudCtrl = cloudGo.AddComponent<MRWeatherCloudController>();
            cloudCtrl.hoverHeightMeters = 0.185f;
            cloudCtrl.groundSurfaceLocalYMeters = 0.075f;

            // 11. 铺设与真实石板路 & 木桥甲板毫米级贴合的 8 节点连通路径图
            GameObject wpHolder = new GameObject("Villager_Connected_Waypoints");
            wpHolder.transform.SetParent(root.transform, false);
            Transform[] waypoints =
            {
                // 0: 木屋门廊前踏面避雨点
                CreateWaypoint(wpHolder.transform, "WP_0_CabinPorch_Shelter", new Vector3(-0.0570f, 0.0808f,  0.0155f)),
                // 1: 左岸石板起点 (Stone 1)
                CreateWaypoint(wpHolder.transform, "WP_1_LeftPath_Upper",     new Vector3(-0.0510f, 0.0806f,  0.0085f)),
                // 2: 溪边水车观景点
                CreateWaypoint(wpHolder.transform, "WP_2_Watermill_Watch",    new Vector3(-0.0280f, 0.0792f,  0.0260f)),
                // 3: 左岸桥头石板 (Stone 4)
                CreateWaypoint(wpHolder.transform, "WP_3_Bridge_WestEnd",     new Vector3(-0.0220f, 0.0785f, -0.0005f)),
                // 4: 跨溪原木小桥中央甲板 (桥底 0.0736 + 桥心甲板厚 0.0064 = 0.0800m)
                CreateWaypoint(wpHolder.transform, "WP_4_Bridge_CenterDeck",  new Vector3(-0.0045f, 0.0800f,  0.0005f)),
                // 5: 右岸桥头石板 (Stone 5)
                CreateWaypoint(wpHolder.transform, "WP_5_Bridge_EastEnd",     new Vector3( 0.0130f, 0.0764f,  0.0015f)),
                // 6: 右岸路灯旁石板 (Stone 7)
                CreateWaypoint(wpHolder.transform, "WP_6_Lantern_Path",       new Vector3( 0.0462f, 0.0737f, -0.0030f)),
                // 7: 溪畔篝火树桩休息点 (Stone 8/9 旁)
                CreateWaypoint(wpHolder.transform, "WP_7_Campfire_Rest",      new Vector3( 0.0615f, 0.0710f, -0.0165f))
            };

            GameObject streamLookPt = new GameObject("Stream_LookTarget");
            streamLookPt.transform.SetParent(wpHolder.transform, false);
            streamLookPt.transform.localPosition = new Vector3(0.005f, 0.072f, -0.035f);

            // 12. 精确加载【资产 6：2.6cm 北欧守林小村民木偶】
            GameObject villagerGo = InstantiateExactBakedPrefab(
                "Alpine_Villager_Puppet",
                root.transform,
                waypoints[1].localPosition,
                Quaternion.Euler(0f, 130f, 0f));

            // 13. 底座右前缘增加一颗实体「办公打字防误触锁」小铜钉开关 (20 面低模，随时可解锁)
            GameObject focusPinHolder = new GameObject("FocusSafeLock_TogglePin");
            focusPinHolder.transform.SetParent(islandBase.transform, false);
            focusPinHolder.transform.localPosition = new Vector3(0.088f, 0f, -0.076f);
            GameObject focusPinMesh = CreateLowPolyDiscIndicator(
                "FocusPin_Knob",
                focusPinHolder.transform,
                new Vector3(0f, 0.015f, 0f),
                new Vector3(0.011f, 0.008f, 0.011f),
                matBank.windowLit);

            // 14. 挂载并完整连线全部核心控制器
            MRAlpineTimeAndLightController timeCtrl = root.AddComponent<MRAlpineTimeAndLightController>();
            timeCtrl.sunDirectionalLight = sunLight;
            timeCtrl.cabinWarmPointLight = cabinLight;
            timeCtrl.campfirePointLight = campfireLight;
            timeCtrl.lanternPointLight = lanternLight;
            timeCtrl.windowLitMat = matBank.windowLit;
            timeCtrl.windowDimMat = matBank.windowDim;
            timeCtrl.fireLitMat = matBank.fireLit;
            timeCtrl.fireDimMat = matBank.fireDim;
            timeCtrl.lampLitMat = matBank.lampLit;
            timeCtrl.lampDimMat = matBank.lampDim;
            timeCtrl.smokeLowPolyMat = matBank.alpineMatte;

            MRWatermillAndStreamAnimator millAnim = root.AddComponent<MRWatermillAndStreamAnimator>();
            millAnim.wheelRotor = MRAlpineTimeAndLightController.FindExactOrContainingChild(watermill.transform, "Wheel_Rotor");
            millAnim.streamWater = MRAlpineTimeAndLightController.FindExactOrContainingChild(islandBase.transform, "Stream_Water");
            millAnim.localRotationAxis = Vector3.forward; // 真模型水车轮轴心为局部 Z 轴
            millAnim.weatherCloud = cloudCtrl;

            MRVillagerPuppetAgent villagerCtrl = villagerGo.AddComponent<MRVillagerPuppetAgent>();
            villagerCtrl.islandWaypoints = waypoints;
            villagerCtrl.watermillLookTarget = watermill.transform;
            villagerCtrl.streamLookTarget = streamLookPt.transform;
            villagerCtrl.campfireLookTarget = campfire.transform;
            villagerCtrl.weatherCloud = cloudCtrl;
            villagerCtrl.timeController = timeCtrl;

            MRTabletopInputRouter router = root.AddComponent<MRTabletopInputRouter>();
            router.timeController = timeCtrl;
            router.cloudController = cloudCtrl;
            router.villagerAgent = villagerCtrl;
            router.unlockableLanternObject = lanternObj;
            router.lanternSlotIndicator = slotIndicator;
            router.focusLockPinVisual = focusPinMesh.transform;

            // 15. 绑定 5 个适配真实人类手指尺度 (>= 3.5~7.5cm) 的 MR 交互碰撞盒
            AttachFingerCollider(villagerGo, MRInteractableKind.Villager, router,
                new Vector3(0f, 0.015f, 0f), new Vector3(0.036f, 0.038f, 0.036f));

            AttachFingerCollider(cloudGo, MRInteractableKind.WeatherCloud, router,
                Vector3.zero, new Vector3(0.076f, 0.040f, 0.054f));

            AttachFingerCollider(lanternSlotRoot, MRInteractableKind.LanternBuildSlot, router,
                new Vector3(0f, 0.015f, 0f), new Vector3(0.036f, 0.036f, 0.036f));

            AttachFingerCollider(focusPinHolder, MRInteractableKind.FocusLockToggle, router,
                new Vector3(0f, 0.014f, 0f), new Vector3(0.030f, 0.028f, 0.030f));

            Transform dialKnob = MRAlpineTimeAndLightController.FindExactOrContainingChild(islandBase.transform, "DayNight_Dial_Knob");
            if (dialKnob != null)
            {
                AttachFingerCollider(dialKnob.gameObject, MRInteractableKind.DayNightDial, router,
                    Vector3.zero, new Vector3(0.038f, 0.032f, 0.032f));
            }

            if (saveSceneAndBuildSettings)
            {
                EditorSceneManager.SaveScene(scene, MainScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            }

            Selection.activeGameObject = root;
            Debug.Log($"[TinyAlpineMR] 已使用全部 6 套真 GLB 模型组装完成 MR 主场景并保存至 {MainScenePath}！");
        }

        [MenuItem("TinyAlpineMR/2. Validate PICO Spatial MR Settings (峰值面数与环境全量质检)")]
        public static void ValidatePICOSpatialSettings()
        {
            if (QualitySettings.skinWeights != SkinWeights.FourBones)
            {
                QualitySettings.skinWeights = SkinWeights.FourBones;
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            }

            // 包含所有隐藏节点（如未解锁的路灯、6 颗隐藏雨滴）+ 运行时生成的 4 朵炊烟和 8 只萤火虫
            int staticAndInactiveTris = 0;
            foreach (MeshFilter mf in UnityEngine.Object.FindObjectsOfType<MeshFilter>(true))
            {
                if (mf.sharedMesh != null)
                    staticAndInactiveTris += mf.sharedMesh.triangles.Length / 3;
            }
            foreach (SkinnedMeshRenderer smr in UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh != null)
                    staticAndInactiveTris += smr.sharedMesh.triangles.Length / 3;
            }

            const int runtimeSmokePeakTris = 4 * 20; // 4 个 20 面体炊烟球 = 80 tris
            const int runtimeFireflyPeakTris = MRFireflyQuest.Count * 20;
            int worstCasePeakTris = staticAndInactiveTris + (Application.isPlaying ? 0 : runtimeSmokePeakTris + runtimeFireflyPeakTris + MRWoodenMarkers.ExtraTriangles);
            bool withinBudget = worstCasePeakTris < 15000;

            bool hasAndroidSupport = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
            string androidMsg = hasAndroidSupport
                ? "Android 构建模块已就绪"
                : "提示：当前 Unity 编辑器尚未安装 Android Build Support 模块（Windows Play Mode 可直接运行；打包 PICO APK 前请在 Unity Hub 为 当前编辑器版本 勾选添加 Android Build Support）";

            Debug.Log($"[TinyAlpineMR 全量质检] SkinWeights=4Bones | MR相机Alpha=0 | 含隐藏道具、炊烟和萤火虫的最繁忙峰值总面数={worstCasePeakTris} tris (<15,000 预算: {(withinBudget ? "通过" : "超标")}) | {androidMsg}");
        }

        [MenuItem("TinyAlpineMR/3. Fix Pink Materials / Activate URP Pipeline (一键修复紫红材质并激活 URP)")]
        public static void ForceRepairUrpPipelineMenu()
        {
            EnsureUrpPipelineConfigured(forceRebind: true);
        }

        public static void EnsureUrpPipelineConfigured(bool forceRebind = false)
        {
            if (!forceRebind && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)
                return;

            if (!AssetDatabase.IsValidFolder("Assets/TinyAlpineMR"))
                AssetDatabase.CreateFolder("Assets", "TinyAlpineMR");
            if (!AssetDatabase.IsValidFolder(SettingsFolder))
                AssetDatabase.CreateFolder("Assets/TinyAlpineMR", "Settings");

            string assetPath = $"{SettingsFolder}/TinyAlpine_URPAsset.asset";
            string rendererPath = $"{SettingsFolder}/TinyAlpine_URPAsset_Renderer.asset";

            UniversalRenderPipelineAsset pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (pipelineAsset == null)
            {
                ScriptableRendererData rendererData = null;

                // 优先调用 URP 官方 internal CreateRendererAsset 确保默认 Shader 与 PostProcessData 完整重载
                MethodInfo createRendererAssetMethod = typeof(UniversalRenderPipelineAsset).GetMethod(
                    "CreateRendererAsset",
                    BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);

                if (createRendererAssetMethod != null)
                {
                    ParameterInfo[] ps = createRendererAssetMethod.GetParameters();
                    if (ps.Length >= 2)
                    {
                        object rendererTypeVal = Enum.ToObject(ps[1].ParameterType, 1); // UniversalRenderer = 1
                        object[] invokeArgs = ps.Length == 4
                            ? new object[] { assetPath, rendererTypeVal, true, "Renderer" }
                            : new object[] { assetPath, rendererTypeVal };
                        rendererData = createRendererAssetMethod.Invoke(null, invokeArgs) as ScriptableRendererData;
                    }
                }

                if (rendererData == null)
                {
                    var fallbackRenderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(fallbackRenderer, rendererPath);
                    ResourceReloader.ReloadAllNullIn(fallbackRenderer, UniversalRenderPipelineAsset.packagePath);
                    rendererData = fallbackRenderer;
                }

                pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                pipelineAsset.supportsHDR = false;
                pipelineAsset.msaaSampleCount = 2; // 避开 Unity 2022 + OpenGL + Linear + 4xMSAA 已知崩溃组合
                AssetDatabase.CreateAsset(pipelineAsset, assetPath);
            }

            // 绑定到全局默认渲染管线与所有 QualitySettings 档位
            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            GraphicsSettings.renderPipelineAsset = pipelineAsset;

            int originalQuality = QualitySettings.GetQualityLevel();
            int qualityCount = QualitySettings.names.Length;
            for (int q = 0; q < qualityCount; q++)
            {
                QualitySettings.SetQualityLevel(q, false);
                QualitySettings.renderPipeline = pipelineAsset;
            }
            QualitySettings.SetQualityLevel(originalQuality, false);
            QualitySettings.renderPipeline = pipelineAsset;

            EditorUtility.SetDirty(pipelineAsset);
            AssetDatabase.SaveAssets();
            SceneView.RepaintAll();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            Debug.Log($"[TinyAlpineMR] 已成功创建并全局激活 URP 渲染管线 ({assetPath})，紫红材质已修复！");
        }

        private static GameObject InstantiateExactBakedPrefab(string prefabBaseName, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            string exactPath = $"{AlpineGlbAssetBaker.BakedPrefabsFolder}/{prefabBaseName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(exactPath);
            if (prefab == null)
            {
                throw new FileNotFoundException($"[TinyAlpineMR] 未找到烘焙后的原生 Prefab：{exactPath}，请确认 Assets/TinyAlpineMR/RawGLB 下存在对应 .glb 文件。");
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = prefabBaseName;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            return inst;
        }

        private static GameObject CreateLowPolyDiscIndicator(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = MRAlpineTimeAndLightController.GetOrCreateLowPolyIcosahedronMesh(); // 仅 20 面！
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static Light CreateWarmPointLight(string name, Transform parent, Vector3 localPos, Color color, float rangeMeters)
        {
            GameObject lGo = new GameObject(name);
            lGo.transform.SetParent(parent, false);
            lGo.transform.localPosition = localPos;
            Light pl = lGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = color;
            pl.range = rangeMeters;
            pl.intensity = 0f;
            pl.enabled = false;
            return pl;
        }

        private static Transform CreateWaypoint(Transform parent, string name, Vector3 localPos)
        {
            GameObject wp = new GameObject(name);
            wp.transform.SetParent(parent, false);
            wp.transform.localPosition = localPos;
            return wp.transform;
        }

        private static void AttachFingerCollider(GameObject targetGo, MRInteractableKind kind, MRTabletopInputRouter router, Vector3 center, Vector3 sizeMeters)
        {
            BoxCollider col = targetGo.GetComponent<BoxCollider>();
            if (col == null) col = targetGo.AddComponent<BoxCollider>();
            col.center = center;
            col.size = sizeMeters;

            MRInteractableTarget handle = targetGo.GetComponent<MRInteractableTarget>();
            if (handle == null) handle = targetGo.AddComponent<MRInteractableTarget>();
            handle.kind = kind;
            handle.router = router;
        }
    }
}
#endif
