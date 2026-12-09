using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    [System.Serializable]
    public sealed class ActorAnimationClock
    {
        public const int DefaultFps = 12;

        public PixelTimeMode timeMode = PixelTimeMode.SampleHold;
        public int fps = DefaultFps;
        public float ContinuousTime { get; private set; }
        public float SampledTime => timeMode == PixelTimeMode.SampleHold && fps > 0 ? Mathf.Floor(ContinuousTime * fps) / fps : ContinuousTime;
        public int FrameIndex => timeMode == PixelTimeMode.SampleHold && fps > 0 ? Mathf.FloorToInt(ContinuousTime * fps) : -1;

        public static float QuantizeTime(float time, int targetFps = DefaultFps)
            => targetFps > 0 ? Mathf.Floor(time * targetFps) / targetFps : time;

        public static int QuantizeFrame(float time, int targetFps = DefaultFps)
            => targetFps > 0 ? Mathf.FloorToInt(time * targetFps) : -1;

        public float Advance(float time)
        {
            float previous = SampledTime;
            Tick(time);
            return Mathf.Max(0f, SampledTime - previous);
        }

        public void Tick(float time) => ContinuousTime = time;
    }
}
