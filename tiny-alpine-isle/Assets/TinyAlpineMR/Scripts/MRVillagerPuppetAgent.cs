using System.Collections.Generic;
using UnityEngine;

namespace TinyAlpineMR
{
    /// <summary>
    /// 2.6cm 北欧守林小村民（分件木偶驱动 + 连通石板路/木桥 BFS 寻路 + 驻足微动作 + Shared Space 安全头显感应）：
    /// - 跨溪强制经过木桥 (WP4)，绝不横穿溪流或房屋；
    /// - 驻足微动作：桥上低头看溪水、水车旁看叶轮、篝火旁面向火堆取暖、门廊避雨到位后收起蘑菇伞看雨；
    /// - 雨天问候玩家时右手稳稳撑伞，改用空闲的左手挥手，避免雨伞穿模乱甩。
    /// </summary>
    public class MRVillagerPuppetAgent : MonoBehaviour
    {
        public enum VillagerBehaviorState
        {
            AutonomousStroll,
            PausingAtSpot,
            SeekingRainShelter,
            GreetingMRUser,
            WatchingCloud
        }

        [Header("Connected Waypoints (0=门廊避雨, 2=水车, 4=跨溪木桥中央, 7=篝火)")]
        public Transform[] islandWaypoints;
        public Transform watermillLookTarget;
        public Transform streamLookTarget;
        public Transform campfireLookTarget;

        public float strollSpeedMetersPerSec = 0.030f;
        public float rainRunSpeedMetersPerSec = 0.052f;

        [Header("MR Head-Gaze & Proximity Presence (Shared Space Safe)")]
        public float mrCloseInspectDistanceMeters = 0.42f;
        public float proximityGreetCooldownSeconds = 22f;
        public float greetDurationSeconds = 3.2f;

        [Header("Puppet Joint References")]
        public Transform headJoint;
        public Transform armLeftJoint;
        public Transform armRightJoint;
        public Transform umbrellaProp;

        public MRWeatherCloudController weatherCloud;
        public MRAlpineTimeAndLightController timeController;

        private VillagerBehaviorState _state = VillagerBehaviorState.AutonomousStroll;
        private readonly Queue<int> _pathQueue = new Queue<int>();
        private int _currentNodeIndex = 0;
        private int _activeStepTargetIndex = 0;
        private int _finalDestinationIndex = 0;

        private float _stateTimer;
        private float _proximityCooldownTimer;
        private float _walkCyclePhase;

        // 关节基准姿态（建模原始右臂为向前外侧持伞姿态，晴天需叠加自然下垂偏移）
        private Quaternion _headModelRot = Quaternion.identity;
        private Quaternion _armLModelRot = Quaternion.identity;
        private Quaternion _armRUmbrellaPose = Quaternion.identity;
        private Quaternion _armRSunnyRestPose = Quaternion.identity;

        // 校验 Camera.main 是否真的在移动（兼容 Shared Space Constrained 固定虚拟相机）
        private Vector3 _initialCamPos;
        private bool _camPosInitialized;
        private bool _confirmedDynamicHmdPose;
        private bool _wasOutsideProximity = true;

        // 8 节点连通无向图邻接表:
        // 0(门廊) - 1(石板0) - 2(水车) & 3(左桥头) - 4(木桥中央) - 5(右桥头) - 6(路灯石板) - 7(篝火)
        private static readonly int[][] AdjacencyGraph =
        {
            new[] { 1 },          // 0: 木屋门廊避雨点
            new[] { 0, 2, 3 },    // 1: 左岸高坡石板
            new[] { 1, 3 },       // 2: 溪边水车观景点
            new[] { 1, 2, 4 },    // 3: 左岸桥头石板
            new[] { 3, 5 },       // 4: 跨溪木桥桥面正中央
            new[] { 4, 6 },       // 5: 右岸桥头石板
            new[] { 5, 7 },       // 6: 右岸路灯旁石板
            new[] { 6 }           // 7: 松林篝火树桩旁
        };

        private void Start()
        {
            AutoBindPuppetJoints();

            if (weatherCloud == null) weatherCloud = FindObjectOfType<MRWeatherCloudController>();
            if (timeController == null) timeController = FindObjectOfType<MRAlpineTimeAndLightController>();

            if (weatherCloud != null)
                weatherCloud.OnRainStateChanged += HandleRainChanged;

            // The baked scene starts on stepping stone 1, not under the porch.
            if (islandWaypoints != null)
            {
                float nearest = float.PositiveInfinity;
                for (int i = 0; i < islandWaypoints.Length; i++)
                {
                    if (islandWaypoints[i] == null) continue;
                    float dist = (islandWaypoints[i].position - transform.position).sqrMagnitude;
                    if (dist < nearest) { nearest = dist; _currentNodeIndex = i; }
                }
            }
            _activeStepTargetIndex = _currentNodeIndex;
            if (weatherCloud != null && weatherCloud.IsRaining)
            {
                RouteToDestination(0);
                _state = VillagerBehaviorState.SeekingRainShelter;
            }
            else
            {
                PickNextAutonomousDestination();
            }
            RefreshUmbrellaVisibility();
        }

        private void OnDestroy()
        {
            if (weatherCloud != null)
                weatherCloud.OnRainStateChanged -= HandleRainChanged;
        }

        public void AutoBindPuppetJoints()
        {
            if (headJoint == null)
                headJoint = MRAlpineTimeAndLightController.FindExactOrContainingChild(transform, "Head");
            if (armLeftJoint == null)
                armLeftJoint = MRAlpineTimeAndLightController.FindExactOrContainingChild(transform, "Arm_L");
            if (armRightJoint == null)
                armRightJoint = MRAlpineTimeAndLightController.FindExactOrContainingChild(transform, "Arm_R");
            if (umbrellaProp == null)
                umbrellaProp = MRAlpineTimeAndLightController.FindExactOrContainingChild(transform, "Umbrella_Prop");

            if (headJoint != null) _headModelRot = headJoint.localRotation;
            if (armLeftJoint != null) _armLModelRot = armLeftJoint.localRotation;
            if (armRightJoint != null)
            {
                _armRUmbrellaPose = armRightJoint.localRotation;
                // 建模原始右臂握点偏外前方 (-4.3, -0.7, +3.2)mm，晴天收伞时向下旋转贴合身体侧面
                _armRSunnyRestPose = _armRUmbrellaPose * Quaternion.Euler(-37f, 0f, 30f);
            }
        }

        private void HandleRainChanged(bool isRaining)
        {
            if (Escorting) return;
            if (isRaining)
            {
                RouteToDestination(0);
                if (_state != VillagerBehaviorState.GreetingMRUser)
                {
                    _state = VillagerBehaviorState.WatchingCloud;
                    _stateTimer = 1.05f;
                }
            }
            else
            {
                // 雨停后立即从避雨奔跑切回悠闲散步
                if (_state == VillagerBehaviorState.SeekingRainShelter || _state == VillagerBehaviorState.WatchingCloud)
                {
                    PickNextAutonomousDestination();
                    _state = VillagerBehaviorState.AutonomousStroll;
                }
            }
            RefreshUmbrellaVisibility();
        }

        private bool ShouldHoldUmbrellaOpen()
        {
            bool raining = weatherCloud != null && weatherCloud.IsRaining;
            if (!raining || (_state == VillagerBehaviorState.WatchingCloud && _stateTimer > .52f)) return false;
            if (islandWaypoints != null && islandWaypoints.Length > 0 && islandWaypoints[0] != null &&
                (transform.position - islandWaypoints[0].position).sqrMagnitude < .006f * .006f)
                return false;
            // 如果已经站在 0 号原木小屋门廊屋檐下驻足避雨，收起蘑菇伞安心躲在廊下看雨！
            if (_state == VillagerBehaviorState.PausingAtSpot && _currentNodeIndex == 0)
                return false;
            return true;
        }

        private void RefreshUmbrellaVisibility()
        {
            if (umbrellaProp != null)
                umbrellaProp.gameObject.SetActive(ShouldHoldUmbrellaOpen());
        }

        public void TriggerWaveToMRPlayer()
        {
            _state = VillagerBehaviorState.GreetingMRUser;
            _stateTimer = greetDurationSeconds;
            _proximityCooldownTimer = proximityGreetCooldownSeconds;
            RefreshUmbrellaVisibility();
        }

        public bool Escorting { get; private set; }
        public bool AtStop(int index) => _currentNodeIndex == index &&
            _state == VillagerBehaviorState.PausingAtSpot;

        public void EscortTo(int index)
        {
            Escorting = true;
            RouteToDestination(index);
            _state = VillagerBehaviorState.AutonomousStroll;
        }

        public void EndEscort()
        {
            Escorting = false;
            if (weatherCloud != null && weatherCloud.IsRaining) HandleRainChanged(true);
            else TriggerWaveToMRPlayer();
        }

        private void Update()
        {
            if (_proximityCooldownTimer > 0f)
                _proximityCooldownTimer -= Time.deltaTime;

            if (Escorting)
            {
                RefreshUmbrellaVisibility();
                if (_state == VillagerBehaviorState.PausingAtSpot)
                {
                    RelaxArms(false);
                    if (Camera.main != null) FacePoint(Camera.main.transform.position, 6);
                }
                else UpdatePathWalking(strollSpeedMetersPerSec * 1.28f);
                return;
            }
            CheckSafeMRHeadsetProximity();
            RefreshUmbrellaVisibility();

            switch (_state)
            {
                case VillagerBehaviorState.AutonomousStroll:
                    UpdatePathWalking(strollSpeedMetersPerSec);
                    break;

                case VillagerBehaviorState.SeekingRainShelter:
                    UpdatePathWalking(rainRunSpeedMetersPerSec);
                    break;

                case VillagerBehaviorState.PausingAtSpot:
                    UpdatePurposefulPause();
                    break;

                case VillagerBehaviorState.WatchingCloud:
                    FacePoint(weatherCloud.transform.position, 6f);
                    RelaxArms(true);
                    if (headJoint != null)
                        headJoint.localRotation = Quaternion.Slerp(headJoint.localRotation,
                            _headModelRot * Quaternion.Euler(39f, 0f, 0f), Time.deltaTime * 9f);
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f) _state = VillagerBehaviorState.SeekingRainShelter;
                    break;

                case VillagerBehaviorState.GreetingMRUser:
                    UpdateMRGreeting();
                    break;
            }
        }

        private void CheckSafeMRHeadsetProximity()
        {
            Camera hmdCam = Camera.main;
            if (hmdCam == null) return;

            if (!_camPosInitialized)
            {
                _initialCamPos = hmdCam.transform.position;
                _camPosInitialized = true;
                return;
            }

            if (!_confirmedDynamicHmdPose)
            {
                if (Vector3.Distance(hmdCam.transform.position, _initialCamPos) > 0.015f)
                    _confirmedDynamicHmdPose = true;
                else
                    return; // Shared Space Constrained 固定虚拟相机未移动，不自动误触发
            }

            float dist = Vector3.Distance(hmdCam.transform.position, transform.position);
            if (dist > mrCloseInspectDistanceMeters + 0.06f)
            {
                _wasOutsideProximity = true;
                return;
            }

            if (_wasOutsideProximity && dist <= mrCloseInspectDistanceMeters &&
                _state != VillagerBehaviorState.GreetingMRUser && _proximityCooldownTimer <= 0f)
            {
                _wasOutsideProximity = false;
                TriggerWaveToMRPlayer();
            }
        }

        // The GLB baker mirrors Z. The character looks along local -Z and tilts up about +X.
        private void FacePoint(Vector3 point, float turnSpeed)
        {
            Vector3 back = Vector3.ProjectOnPlane(transform.position - point, Vector3.up);
            if (back.sqrMagnitude > .000001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(back), Time.deltaTime * turnSpeed);
        }

        private void UpdatePathWalking(float speed)
        {
            if (islandWaypoints == null || islandWaypoints.Length == 0) return;

            bool holdingUmbrella = ShouldHoldUmbrellaOpen();
            Transform stepTarget = islandWaypoints[Mathf.Clamp(_activeStepTargetIndex, 0, islandWaypoints.Length - 1)];
            if (stepTarget == null) return;

            Vector3 toTarget = stepTarget.position - transform.position;
            float dist = toTarget.magnitude;

            if (dist < 0.0035f)
            {
                transform.position = stepTarget.position;
                _currentNodeIndex = _activeStepTargetIndex;
                if (_pathQueue.Count > 0)
                {
                    _activeStepTargetIndex = _pathQueue.Dequeue();
                    return;
                }

                // 抵达终点路点，进入有目的地的驻足状态
                _state = VillagerBehaviorState.PausingAtSpot;
                _stateTimer = _currentNodeIndex == 4 ? 3.0f : UnityEngine.Random.Range(4.0f, 7.2f);
                RefreshUmbrellaVisibility();
                return;
            }

            FacePoint(stepTarget.position, 9f);
            transform.position = Vector3.MoveTowards(transform.position, stepTarget.position, speed * Time.deltaTime);

            _walkCyclePhase += Time.deltaTime * (holdingUmbrella ? 14f : 9.5f);
            float swing = Mathf.Sin(_walkCyclePhase) * 26f;

            if (armLeftJoint != null)
                armLeftJoint.localRotation = Quaternion.Slerp(armLeftJoint.localRotation, _armLModelRot * Quaternion.Euler(swing, 0f, 0f), Time.deltaTime * 12f);

            if (armRightJoint != null)
            {
                Quaternion desiredR = holdingUmbrella
                    ? _armRUmbrellaPose
                    : _armRSunnyRestPose * Quaternion.Euler(-swing, 0f, 0f);
                armRightJoint.localRotation = Quaternion.Slerp(armRightJoint.localRotation, desiredR, Time.deltaTime * 12f);
            }

            if (headJoint != null)
                headJoint.localRotation = Quaternion.Slerp(headJoint.localRotation, _headModelRot, Time.deltaTime * 7f);
        }

        private void UpdatePurposefulPause()
        {
            bool holdingUmbrella = ShouldHoldUmbrellaOpen();
            RelaxArms(holdingUmbrella);

            // 按所在地点展现有生命的驻足微动作：
            // 0=木屋门廊朝外看雨/看风景；2=面向水车仰看叶轮；4=木桥中央面向溪流低头看水；7=面向篝火取暖
            Transform focusTarget = null;
            float headPitchDeg = 0f;

            if (_currentNodeIndex == 2 && watermillLookTarget != null)
            {
                focusTarget = watermillLookTarget;
                headPitchDeg = -10f; // 微微抬头看水车
            }
            else if (_currentNodeIndex == 4 && streamLookTarget != null)
            {
                focusTarget = streamLookTarget;
                headPitchDeg = 18f; // 站在木桥上微微低头看脚下冰川溪水
            }
            else if (_currentNodeIndex == 7 && campfireLookTarget != null)
            {
                focusTarget = campfireLookTarget;
                headPitchDeg = 8f; // 面向篝火低头烤火
            }

            if (focusTarget != null)
            {
                FacePoint(focusTarget.position, 5f);
            }
            else if (_currentNodeIndex == 0)
            {
                // 站在木屋门廊面向岛前方 (-Z) 看雨
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.identity, Time.deltaTime * 5f);
            }

            if (headJoint != null)
            {
                float gentleYaw = Mathf.Sin(Time.time * 1.25f) * 10f;
                Quaternion headTarget = _headModelRot * Quaternion.Euler(-headPitchDeg, gentleYaw, 0f);
                headJoint.localRotation = Quaternion.Slerp(headJoint.localRotation, headTarget, Time.deltaTime * 4.5f);
            }

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                bool raining = weatherCloud != null && weatherCloud.IsRaining;
                if (raining)
                {
                    if (_currentNodeIndex != 0)
                    {
                        RouteToDestination(0);
                        _state = VillagerBehaviorState.SeekingRainShelter;
                    }
                    else
                    {
                        _stateTimer = 2.5f; // 继续在门廊避雨
                    }
                }
                else
                {
                    PickNextAutonomousDestination();
                    _state = VillagerBehaviorState.AutonomousStroll;
                }
            }
        }

        private void UpdateMRGreeting()
        {
            bool holdingUmbrella = ShouldHoldUmbrellaOpen();
            Camera hmdCam = Camera.main;

            if (hmdCam != null)
            {
                Vector3 toHmd = hmdCam.transform.position - transform.position;
                Vector3 flatToHmd = new Vector3(toHmd.x, 0f, toHmd.z);
                FacePoint(hmdCam.transform.position, 9f);

                if (headJoint != null)
                {
                    float hDist = Mathf.Max(0.05f, flatToHmd.magnitude);
                    float pitchUpDeg = Mathf.Clamp(Mathf.Atan2(toHmd.y, hDist) * Mathf.Rad2Deg, -10f, 40f);
                    headJoint.localRotation = Quaternion.Slerp(headJoint.localRotation, _headModelRot * Quaternion.Euler(pitchUpDeg, 0f, 0f), Time.deltaTime * 10f);
                }
            }

            float waveOsc = Mathf.Sin(Time.time * 16f) * 22f;
            if (holdingUmbrella)
            {
                // 雨天右手稳稳撑住蘑菇小伞，改用空闲的左手向玩家挥手！
                if (armRightJoint != null)
                    armRightJoint.localRotation = Quaternion.Slerp(armRightJoint.localRotation, _armRUmbrellaPose, Time.deltaTime * 10f);
                if (armLeftJoint != null)
                {
                    Quaternion leftWave = _armLModelRot * Quaternion.Euler(108f, 0f, 32f + waveOsc);
                    armLeftJoint.localRotation = Quaternion.Slerp(armLeftJoint.localRotation, leftWave, Time.deltaTime * 14f);
                }
            }
            else
            {
                // 晴天举起右手挥手
                if (armLeftJoint != null)
                    armLeftJoint.localRotation = Quaternion.Slerp(armLeftJoint.localRotation, _armLModelRot, Time.deltaTime * 8f);
                if (armRightJoint != null)
                {
                    Quaternion rightWave = _armRUmbrellaPose * Quaternion.Euler(30f, 0f, -40f + waveOsc);
                    armRightJoint.localRotation = Quaternion.Slerp(armRightJoint.localRotation, rightWave, Time.deltaTime * 14f);
                }
            }

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                bool raining = weatherCloud != null && weatherCloud.IsRaining;
                if (raining)
                {
                    RouteToDestination(0);
                    _state = VillagerBehaviorState.SeekingRainShelter;
                }
                else
                {
                    if (_currentNodeIndex == _finalDestinationIndex && _pathQueue.Count == 0)
                        PickNextAutonomousDestination();
                    _state = VillagerBehaviorState.AutonomousStroll;
                }
            }
        }

        private void RelaxArms(bool holdingUmbrella)
        {
            if (armLeftJoint != null)
                armLeftJoint.localRotation = Quaternion.Slerp(armLeftJoint.localRotation, _armLModelRot, Time.deltaTime * 8f);

            if (armRightJoint != null)
            {
                Quaternion desiredR = holdingUmbrella ? _armRUmbrellaPose : _armRSunnyRestPose;
                armRightJoint.localRotation = Quaternion.Slerp(armRightJoint.localRotation, desiredR, Time.deltaTime * 8f);
            }
        }

        private void PickNextAutonomousDestination()
        {
            if (islandWaypoints == null || islandWaypoints.Length <= 1)
            {
                RouteToDestination(0);
                return;
            }

            // 夜晚更偏好在木屋门廊(0)、篝火树桩(7)或路灯旁(6)活动；白天逛水车(2)、木桥(4)、篝火(7)
            int[] nightFavorites = { 0, 7, 6, 4 };
            int[] dayFavorites = { 2, 4, 7, 6, 0 };
            int[] pool = (timeController != null && timeController.IsNightOrDusk) ? nightFavorites : dayFavorites;

            int chosen = _currentNodeIndex;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                int candidate = pool[UnityEngine.Random.Range(0, pool.Length)];
                if (candidate < islandWaypoints.Length && candidate != _currentNodeIndex && islandWaypoints[candidate] != null)
                {
                    chosen = candidate;
                    break;
                }
            }
            RouteToDestination(chosen);
        }

        private void RouteToDestination(int targetIdx)
        {
            if (islandWaypoints == null || islandWaypoints.Length == 0) return;
            targetIdx = Mathf.Clamp(targetIdx, 0, Mathf.Min(islandWaypoints.Length - 1, AdjacencyGraph.Length - 1));
            // On a mid-edge reversal, return to its endpoint before taking another branch.
            int previousStep = _activeStepTargetIndex;
            _finalDestinationIndex = targetIdx;
            _pathQueue.Clear();

            if (_currentNodeIndex == targetIdx)
            {
                _activeStepTargetIndex = targetIdx;
                return;
            }

            // BFS 在无向连通图上求最短路线（保证跨溪必过 4 号木桥节点）
            int n = Mathf.Min(islandWaypoints.Length, AdjacencyGraph.Length);
            int[] prev = new int[n];
            for (int i = 0; i < n; i++) prev[i] = -1;

            var q = new Queue<int>();
            int start = Mathf.Clamp(_currentNodeIndex, 0, n - 1);
            q.Enqueue(start);
            prev[start] = start;

            while (q.Count > 0)
            {
                int u = q.Dequeue();
                if (u == targetIdx) break;
                foreach (int v in AdjacencyGraph[u])
                {
                    if (v < n && prev[v] == -1)
                    {
                        prev[v] = u;
                        q.Enqueue(v);
                    }
                }
            }

            if (prev[targetIdx] == -1)
            {
                _activeStepTargetIndex = targetIdx;
                return;
            }

            var rev = new List<int>();
            for (int at = targetIdx; at != start; at = prev[at])
                rev.Add(at);
            rev.Reverse();

            foreach (int step in rev)
                _pathQueue.Enqueue(step);

            if (previousStep != _pathQueue.Peek() && islandWaypoints[start] != null &&
                (transform.position - islandWaypoints[start].position).sqrMagnitude > .0035f * .0035f)
                _activeStepTargetIndex = start;
            else
                _activeStepTargetIndex = _pathQueue.Dequeue();
        }
    }
}
