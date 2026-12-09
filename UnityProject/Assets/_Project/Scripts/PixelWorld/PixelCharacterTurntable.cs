using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Strict discrete 16-direction turntable spinner synchronized to the unified ActorAnimationClock.
    /// Holds each discrete 22.5-degree angle rock-solid for multiple frames so every silhouette angle
    /// can be audited cleanly with zero inter-frame crawl.
    /// </summary>
    public sealed class PixelCharacterTurntable : MonoBehaviour
    {
        public float snapStepDegrees = 22.5f;
        public int holdTicksPerStep = 6; // 6 ticks @ 12 FPS = 0.50s crisp hold per discrete facing!
        public ActorAnimationClock clock = new ActorAnimationClock();

        private float _baseYaw;
        private bool _initialized;
        private int _lastStep = int.MinValue;

        private void Awake()
        {
            _baseYaw = transform.localEulerAngles.y;
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized) { _baseYaw = transform.localEulerAngles.y; _initialized = true; }
            clock.Advance(Time.time);
            int stepIndex = clock.timeMode == PixelTimeMode.Continuous
                ? Mathf.FloorToInt(Time.time * 2f)
                : clock.FrameIndex / Mathf.Max(1, holdTicksPerStep);
            if (stepIndex == _lastStep) return;
            _lastStep = stepIndex;
            float step = Mathf.Max(1f, snapStepDegrees);
            float yaw = PixelGrid.Angle(_baseYaw + stepIndex * step, step);
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
