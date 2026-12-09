using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// 12 FPS quantized 16-direction turntable spinner for auditing character silhouettes across all 360 degrees
    /// inside PixelStabilityLab's Character Calibration Bay.
    /// </summary>
    public sealed class PixelCharacterTurntable : MonoBehaviour
    {
        public float degreesPerSecond = 45f;
        public float snapStepDegrees = 22.5f;
        public ActorAnimationClock clock = new ActorAnimationClock();

        private float _baseYaw;
        private bool _initialized;

        private void Awake()
        {
            _baseYaw = transform.localEulerAngles.y;
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized) { _baseYaw = transform.localEulerAngles.y; _initialized = true; }
            clock.Tick(Time.timeSinceLevelLoad);
            float t = clock.SampledTime;
            float yaw = _baseYaw + t * degreesPerSecond;
            if (snapStepDegrees > 0.01f) yaw = PixelGrid.Angle(yaw, snapStepDegrees);
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
