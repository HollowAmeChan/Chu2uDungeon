using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    [System.Serializable]
    public sealed class ActorAnimationClock
    {
        public PixelTimeMode timeMode = PixelTimeMode.SampleHold;
        public int fps = 12;
        public float ContinuousTime { get; private set; }
        public float SampledTime => timeMode == PixelTimeMode.SampleHold && fps > 0 ? Mathf.Floor(ContinuousTime * fps) / fps : ContinuousTime;
        public void Tick(float time) => ContinuousTime = time;
    }
}
