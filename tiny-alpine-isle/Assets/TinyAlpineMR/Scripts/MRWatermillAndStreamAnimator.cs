using UnityEngine;

namespace TinyAlpineMR
{
    /// <summary>
    /// 驱动溪边水车叶轮 (Wheel_Rotor) 绕局部 Z 轴平滑旋转，并与降雨量生态联动：
    /// 降雨开始约 1.8 秒后溪水充沛，水车转速从 32°/s 平滑加速至 68°/s；雨停后缓慢回落。
    /// </summary>
    public class MRWatermillAndStreamAnimator : MonoBehaviour
    {
        public Transform wheelRotor;
        public Vector3 localRotationAxis = Vector3.forward; // 真模型 Wheel_Rotor 轮盘在 XY 平面，轴线为局部 Z
        public float calmDegreesPerSecond = 32f;
        public float rainyDegreesPerSecond = 68f;

        public Transform streamWater;
        public MRWeatherCloudController weatherCloud;

        [Min(0.005f)] public float catchRadiusMeters = 0.034f;
        public bool CatchingRain => weatherCloud != null && weatherCloud.IsRaining &&
            weatherCloud.IsAbove(wheelRotor, catchRadiusMeters);
        public float CurrentSpeed => _currentSpeed;

        private Vector3 _initialStreamPos;
        private float _currentSpeed;
        private float _rainReactionDelayTimer;
        private bool _targetRainBoost;

        private void Start()
        {
            if (wheelRotor == null)
                wheelRotor = MRAlpineTimeAndLightController.FindExactOrContainingChild(transform, "Wheel_Rotor");

            if (streamWater == null)
                streamWater = MRAlpineTimeAndLightController.FindExactOrContainingChild(transform, "Stream_Water");

            if (weatherCloud == null)
                weatherCloud = FindObjectOfType<MRWeatherCloudController>();

            if (streamWater != null)
                _initialStreamPos = streamWater.localPosition;

            _currentSpeed = calmDegreesPerSecond;
        }

        private void HandleRainStateChanged(bool raining)
        {
            if (raining)
            {
                _rainReactionDelayTimer = 1.8f; // 雨水汇入溪流的自然延迟
                _targetRainBoost = true;
            }
            else
            {
                _rainReactionDelayTimer = 2.5f;
                _targetRainBoost = false;
            }
        }

        private void Update()
        {
            // Dragging moves the shower without toggling the global rain state.
            bool raining = CatchingRain;
            if (raining != _targetRainBoost) HandleRainStateChanged(raining);
            if (_rainReactionDelayTimer > 0f)
            {
                _rainReactionDelayTimer -= Time.deltaTime;
            }
            else
            {
                float desired = _targetRainBoost ? rainyDegreesPerSecond : calmDegreesPerSecond;
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, desired, Time.deltaTime * 14f);
            }

            if (wheelRotor != null)
            {
                wheelRotor.Rotate(localRotationAxis, _currentSpeed * Time.deltaTime, Space.Self);
            }

            if (streamWater != null)
            {
                float amp = _targetRainBoost ? 0.0009f : 0.00045f;
                float rippleOffset = Mathf.Sin(Time.time * (_targetRainBoost ? 3.4f : 2.1f)) * amp;
                streamWater.localPosition = _initialStreamPos + new Vector3(0f, rippleOffset, 0f);
            }
        }
    }
}
