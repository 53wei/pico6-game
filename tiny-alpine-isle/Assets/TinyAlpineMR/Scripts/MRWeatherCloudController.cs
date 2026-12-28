using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyAlpineMR
{
    /// <summary>
    /// MR 漂浮游云控制器：
    /// - 悬浮在孤岛上方约 18.5cm 处缓慢 8 字巡游，偶发微雨；
    /// - 支持用户捏合拖拽到任意位置降雨；
    /// - 动态根据云朵高度与草坡地面高度 (0.075m) 计算雨滴落点，确保雨滴真实落到地表而不半空消失。
    /// </summary>
    public class MRWeatherCloudController : MonoBehaviour
    {
        [Header("Floating Bounds (Relative to Island Root, in Meters)")]
        public float hoverHeightMeters = 0.185f;
        public float groundSurfaceLocalYMeters = 0.075f;
        public Vector2 horizontalBoundsMeters = new Vector2(0.105f, 0.075f);
        public float autoDriftSpeed = 0.18f;

        [Header("Autonomous & Interactive Rain")]
        public float autoRainIntervalSeconds = 110f;
        public float rainDurationSeconds = 12f;

        private readonly List<Transform> _rainDrops = new List<Transform>();
        private readonly List<Vector3> _rainDropXZOffsets = new List<Vector3>();
        private Transform _islandRoot;
        private bool _isBeingDragged;
        private float _placedRainTimer;
        private Vector3 _dragTarget;

        public bool IsPlayerRain => _isBeingDragged || _placedRainTimer > 0f;
        public bool IsBeingDragged => _isBeingDragged;
        private float _rainTimer;
        private float _nextAutoRainCountdown;
        private float _driftPhase;

        public bool IsRaining => _rainTimer > 0f || IsPlayerRain;
        public event Action<bool> OnRainStateChanged;
        private bool _lastNotifiedRainState;

        private void Start()
        {
            _islandRoot = transform.parent != null ? transform.parent : transform;
            _nextAutoRainCountdown = autoRainIntervalSeconds;
            BindRainDrops();
            SetRainDropsActive(false);
        }

        private void OnDisable()
        {
            CancelPlayerRain();
            _rainTimer = 0f;
            _lastNotifiedRainState = false;
            SetRainDropsActive(false);
        }

        private void BindRainDrops()
        {
            _rainDrops.Clear();
            _rainDropXZOffsets.Clear();

            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t != transform && t.name.IndexOf("Rain_Drop", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _rainDrops.Add(t);
                    _rainDropXZOffsets.Add(new Vector3(t.localPosition.x, 0f, t.localPosition.z));
                }
            }
        }

        private void Update()
        {
            if (IsPlayerRain)
            {
                // Pointer events may stop while a hand holds still. Finish settling each frame.
                transform.localPosition = Vector3.Lerp(transform.localPosition, _dragTarget,
                    1f - Mathf.Exp(-22f * Time.deltaTime));
                if (!_isBeingDragged) _placedRainTimer -= Time.deltaTime;
            }
            else
            {
                _driftPhase += Time.deltaTime * autoDriftSpeed;
                float localX = Mathf.Sin(_driftPhase) * horizontalBoundsMeters.x * 0.65f;
                float localZ = Mathf.Sin(_driftPhase * 2f) * horizontalBoundsMeters.y * 0.45f;
                float bobY = hoverHeightMeters + Mathf.Sin(Time.time * 1.4f) * 0.0035f;

                Vector3 targetLocal = new Vector3(localX, bobY, localZ);
                transform.localPosition = Vector3.Lerp(transform.localPosition, targetLocal, Time.deltaTime * 2.5f);

                _nextAutoRainCountdown -= Time.deltaTime;
                if (_nextAutoRainCountdown <= 0f)
                {
                    TriggerRainBurst(rainDurationSeconds);
                    _nextAutoRainCountdown = autoRainIntervalSeconds;
                }
            }

            if (_rainTimer > 0f)
            {
                _rainTimer -= Time.deltaTime;
            }

            bool rainingNow = IsRaining;
            if (rainingNow != _lastNotifiedRainState)
            {
                _lastNotifiedRainState = rainingNow;
                SetRainDropsActive(rainingNow);
                OnRainStateChanged?.Invoke(rainingNow);
            }

            if (rainingNow)
            {
                AnimateRainDropsToGround();
            }
        }

        public void BeginMRDrag()
        {
            _isBeingDragged = true;
            _dragTarget = transform.localPosition;
            _dragTarget.y = hoverHeightMeters;
        }

        public void UpdateMRDragWorldPosition(Vector3 worldTargetPos)
        {
            if (!_isBeingDragged || _islandRoot == null) return;
            Vector3 localPos = _islandRoot.InverseTransformPoint(worldTargetPos);
            localPos.x = Mathf.Clamp(localPos.x, -horizontalBoundsMeters.x, horizontalBoundsMeters.x);
            localPos.z = Mathf.Clamp(localPos.z, -horizontalBoundsMeters.y, horizontalBoundsMeters.y);
            localPos.y = hoverHeightMeters;
            _dragTarget = localPos;
        }

        public void EndMRDrag()
        {
            if (!_isBeingDragged) return;
            _isBeingDragged = false;
            _placedRainTimer = rainDurationSeconds * 0.65f;
        }

        public void CancelPlayerRain()
        {
            _isBeingDragged = false;
            _placedRainTimer = 0f;
        }

        public bool IsAbove(Transform target, float radiusMeters)
        {
            if (target == null || _islandRoot == null) return false;
            Vector3 delta = _islandRoot.InverseTransformPoint(target.position) - transform.localPosition;
            return delta.x * delta.x + delta.z * delta.z <= radiusMeters * radiusMeters;
        }

        public void TriggerRainBurst(float duration)
        {
            _rainTimer = Mathf.Max(_rainTimer, duration);
        }

        private void SetRainDropsActive(bool active)
        {
            for (int i = 0; i < _rainDrops.Count; i++)
            {
                if (_rainDrops[i] != null)
                    _rainDrops[i].gameObject.SetActive(active);
            }
        }

        private void AnimateRainDropsToGround()
        {
            const float startBelowCloud = 0.014f;
            float fallDistance = Mathf.Max(0.06f, transform.localPosition.y - groundSurfaceLocalYMeters - startBelowCloud);

            for (int i = 0; i < _rainDrops.Count; i++)
            {
                Transform d = _rainDrops[i];
                if (d == null) continue;

                float t = Mathf.Repeat(Time.time * 1.85f + i * 0.17f, 1f);
                Vector3 xz = i < _rainDropXZOffsets.Count ? _rainDropXZOffsets[i] : Vector3.zero;
                d.localPosition = new Vector3(xz.x, -startBelowCloud - t * fallDistance, xz.z);
            }
        }
    }
}
