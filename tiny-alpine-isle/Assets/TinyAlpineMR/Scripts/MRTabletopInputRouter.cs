using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TinyAlpineMR
{
    [Serializable]
    public class AlpineIslandSaveData
    {
        public int schemaVersion = 1;
        public bool lanternUnlocked = false;
        public float savedTimeOfDay = 0.28f;
        public bool focusSafeLock = false;
        public bool firefliesUnlocked;
        public bool journeyComplete;
    }

    /// <summary>
    /// MR 桌面输入路由器 + 实体专注防误触锁 + 水平面连续拖云 + 原子安全 JSON 存档（带 .tmp 与 .bak 备份）。
    /// </summary>
    public class MRTabletopInputRouter : MonoBehaviour
    {
        [Header("MR Anti-Accidental Touch (办公打字防误触锁)")]
        public bool workFocusSafeLock = false;
        public Transform focusLockPinVisual;

        [Header("Core Controllers")]
        public MRAlpineTimeAndLightController timeController;
        public MRWeatherCloudController cloudController;
        public MRVillagerPuppetAgent villagerAgent;

        [Header("Micro-Building Unlockable Prop (溪边暖光路灯)")]
        public GameObject unlockableLanternObject;
        public GameObject lanternSlotIndicator;

        private MRInteractableTarget _activeMouseDragTarget;
        private MRWatermillAndStreamAnimator _mill;
        private MRWoodenMarkers _markers;
        public bool JourneyComplete { get; private set; }
        public bool FirefliesUnlocked { get; private set; }
        public MRFireflyQuest FireflyQuest { get; private set; }

        private string SaveFilePath
        {
            get
            {
#if UNITY_EDITOR
                string folder = Path.GetFullPath("UserSettings");
#elif UNITY_STANDALONE_WIN
                string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Saves"));
#else
                string folder = Application.persistentDataPath;
#endif
                return Path.Combine(folder, "tiny_alpine_mr_save.json");
            }
        }
        internal void CompleteJourney()
        {
            JourneyComplete = true;
            timeController.CelebrateLantern();
            SaveState();
        }
        private string TempSaveFilePath => SaveFilePath + ".tmp";
        private string BackupSaveFilePath => SaveFilePath + ".bak";

        private void Start()
        {
            _markers = new MRWoodenMarkers(this);
            LoadState();
            UpdateFocusPinVisual();
            _mill = GetComponent<MRWatermillAndStreamAnimator>();
            if (_mill != null && _mill.wheelRotor != null && cloudController != null &&
                timeController != null && timeController.lampLitMat != null &&
                unlockableLanternObject != null && lanternSlotIndicator != null)
                FireflyQuest = new MRFireflyQuest(this, _mill);
        }

#if UNITY_STANDALONE || UNITY_WEBGL || UNITY_EDITOR
        private void Awake()
        {
            if (!GetComponent<IslandPlayer>()) gameObject.AddComponent<IslandPlayer>();
        }
#endif

        private void LateUpdate()
        {
            FireflyQuest?.Tick(Time.deltaTime);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ForceCancelActiveDrag();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ForceCancelActiveDrag();
                SaveState();
            }
        }

        private void OnDisable()
        {
            ForceCancelActiveDrag();
            FireflyQuest?.Hide();
        }

        private void OnDestroy()
        {
            _markers?.Dispose();
        }

        private void OnApplicationQuit()
        {
            ForceCancelActiveDrag();
            SaveState();
        }

        private void ForceCancelActiveDrag()
        {
            _activeMouseDragTarget = null;
            if (cloudController != null)
            {
                cloudController.CancelPlayerRain();
                if (cloudController.TryGetComponent<MRInteractableTarget>(out var cloudTarget))
                    cloudTarget.ForgetPointer();
            }
        }

        private void Update()
        {
            // Finish a drag even when an EventSystem becomes active mid-gesture.
            if (_activeMouseDragTarget == null && EventSystem.current != null &&
                EventSystem.current.currentInputModule != null) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            // 鼠标松开检测放在 IsPointerOverGameObject 之前，确保任何情况下松开鼠标都不会遗漏 EndDrag
            if (_activeMouseDragTarget != null)
            {
                if (Input.GetMouseButton(0))
                {
                    Ray dragRay = cam.ScreenPointToRay(Input.mousePosition);
                    HandleDragScreenRay(_activeMouseDragTarget, dragRay);
                }
                else
                {
                    HandleEndDrag(_activeMouseDragTarget);
                    _activeMouseDragTarget = null;
                }
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (Input.GetMouseButtonDown(0))
            {
                Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 5f))
                {
                    MRInteractableTarget target = hit.collider.GetComponentInParent<MRInteractableTarget>();
                    if (target != null)
                    {
                        if (target.kind == MRInteractableKind.WeatherCloud && !workFocusSafeLock)
                        {
                            _activeMouseDragTarget = target;
                            HandleBeginDrag(target);
                        }
                        else
                        {
                            HandleClick(target);
                        }
                    }
                }
            }
        }

        public void HandleClick(MRInteractableTarget target)
        {
            if (target == null) return;

            if (target.kind == MRInteractableKind.FocusLockToggle)
            {
                workFocusSafeLock = !workFocusSafeLock;
                if (workFocusSafeLock) ForceCancelActiveDrag();
                UpdateFocusPinVisual();
                SaveState();
                return;
            }

            if (workFocusSafeLock) return;

            switch (target.kind)
            {
                case MRInteractableKind.Villager:
                    if (FireflyQuest != null && FireflyQuest.Invite()) return;
                    if (villagerAgent != null) villagerAgent.TriggerWaveToMRPlayer();
                    break;

                case MRInteractableKind.DayNightDial:
                    if (timeController != null)
                    {
                        timeController.StepNextTimePhase();
                        SaveState();
                    }
                    break;

                case MRInteractableKind.LanternBuildSlot:
                    ToggleLanternProp();
                    break;

                case MRInteractableKind.WeatherCloud:
                    if (cloudController != null) cloudController.TriggerRainBurst(8f);
                    break;
            }
        }

        public void HandleBeginDrag(MRInteractableTarget target)
        {
            if (workFocusSafeLock || target == null) return;
            if (target.kind == MRInteractableKind.WeatherCloud && cloudController != null)
            {
                cloudController.BeginMRDrag();
            }
        }

        public void HandleDragWorld(MRInteractableTarget target, Vector3 worldPos)
        {
            if (workFocusSafeLock || target == null) return;
            if (target.kind == MRInteractableKind.WeatherCloud && cloudController != null)
            {
                cloudController.UpdateMRDragWorldPosition(worldPos);
            }
        }

        public void HandleDragScreenRay(MRInteractableTarget target, Ray ray)
        {
            if (workFocusSafeLock || target == null) return;
            if (target.kind == MRInteractableKind.WeatherCloud && cloudController != null)
            {
                // Aim at the island under the rain. This also works on a scaled or tilted root.
                Vector3 point = _mill != null && _mill.wheelRotor != null
                    ? _mill.wheelRotor.position
                    : transform.TransformPoint(Vector3.up * cloudController.groundSurfaceLocalYMeters);
                Plane ground = new Plane(transform.up, point);
                if (ground.Raycast(ray, out float enter))
                    HandleDragWorld(target, ray.GetPoint(enter));
            }
        }

        public void HandleEndDrag(MRInteractableTarget target)
        {
            if (target == null) return;
            if (target.kind == MRInteractableKind.WeatherCloud && cloudController != null)
            {
                cloudController.EndMRDrag();
            }
        }

        public void ToggleLanternProp()
        {
            if (unlockableLanternObject == null) return;
            if (FireflyQuest != null && FireflyQuest.HandLight()) return;
            bool completed = FireflyQuest != null && FireflyQuest.TryLight();
            bool nextActive = completed || !unlockableLanternObject.activeSelf;
            unlockableLanternObject.SetActive(nextActive);
            if (lanternSlotIndicator != null)
                lanternSlotIndicator.SetActive(!nextActive);

            if (completed)
            {
                FirefliesUnlocked = true;
                timeController.CelebrateLantern();
                if (villagerAgent != null) villagerAgent.TriggerWaveToMRPlayer();
            }
            else if (timeController != null)
                timeController.RefreshDynamicPropLights();

            SaveState();
        }

        private void UpdateFocusPinVisual()
        {
            _markers?.SetLocked(workFocusSafeLock);
            if (focusLockPinVisual == null) return;
            // 按下锁定时铜钉压低，解锁时弹起
            Vector3 p = focusLockPinVisual.localPosition;
            p.y = workFocusSafeLock ? 0.010f : 0.015f;
            focusLockPinVisual.localPosition = p;
        }

        public void SaveState()
        {
            try
            {
                AlpineIslandSaveData data = new AlpineIslandSaveData
                {
                    schemaVersion = 3,
                    journeyComplete = JourneyComplete,
                    firefliesUnlocked = FirefliesUnlocked,
                    lanternUnlocked = unlockableLanternObject != null && unlockableLanternObject.activeSelf,
                    savedTimeOfDay = timeController != null ? timeController.normalizedTimeOfDay : 0.28f,
                    focusSafeLock = workFocusSafeLock
                };

                string json = JsonUtility.ToJson(data, true);
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString("Alpine.Save", json);
                PlayerPrefs.Save();
#else
                Directory.CreateDirectory(Path.GetDirectoryName(SaveFilePath));
                File.WriteAllText(TempSaveFilePath, json);

                if (File.Exists(SaveFilePath))
                {
                    File.Copy(SaveFilePath, BackupSaveFilePath, true);
                    File.Delete(SaveFilePath);
                }
                File.Move(TempSaveFilePath, SaveFilePath);
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[TinyAlpineMR] Atomic save skipped: {e.Message}");
            }
        }

        public void LoadState()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            AlpineIslandSaveData data;
            try { data = JsonUtility.FromJson<AlpineIslandSaveData>(PlayerPrefs.GetString("Alpine.Save","")); }
            catch (ArgumentException) { return; }
#else
            AlpineIslandSaveData data = TryReadSaveFile(SaveFilePath) ?? TryReadSaveFile(BackupSaveFilePath);
#endif
            if (data == null) return;

            JourneyComplete = data.journeyComplete;
            FirefliesUnlocked = data.firefliesUnlocked || JourneyComplete;
            workFocusSafeLock = data.focusSafeLock;
            if (workFocusSafeLock) ForceCancelActiveDrag();
            UpdateFocusPinVisual();
            if (timeController != null)
                timeController.normalizedTimeOfDay = Mathf.Clamp01(data.savedTimeOfDay);

            if (unlockableLanternObject != null)
                unlockableLanternObject.SetActive(data.lanternUnlocked);
            if (lanternSlotIndicator != null)
                lanternSlotIndicator.SetActive(!data.lanternUnlocked);

            if (timeController != null)
                timeController.SyncLightingImmediate();
        }

        private static AlpineIslandSaveData TryReadSaveFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string txt = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(txt)) return null;
                return JsonUtility.FromJson<AlpineIslandSaveData>(txt);
            }
            catch
            {
                return null;
            }
        }
    }
}
