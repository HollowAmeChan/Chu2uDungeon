using System;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum PixelResolutionPreset { R480x270, R640x360, R854x480, NativeHD }
    public enum PixelProjectionMode { Orthographic, Perspective }
    public enum PixelCameraAnglePreset { ExploreOblique, BattleCloseup, Isometric45, Cardinal45 }
    public enum PixelOrbitMode { Smooth, Discrete8Way, Discrete16Way }
    public enum PixelUpscaleMode { SharpSubpixel, PointSubpixel, PointStepped }
    public enum PixelOutlineMode { Off, DepthOnly, DepthAndCrease }
    public enum PixelPositionMode { Continuous, SnapToCameraGrid, InheritParentGrid }
    public enum PixelRotationMode { Continuous, Quantized8Dir, Quantized16Dir, Stepped }
    public enum PixelScaleMode { Continuous, Fixed, DiscreteLevels }
    public enum PixelTimeMode { Continuous, SampleHold }

    [Serializable]
    public class PixelOutlineSettings
    {
        public float depthThreshold = .18f, angleZCutoff = .30f, angleZScale = 4f;
        public float normalSmoothLow = .05f, normalSmoothHigh = .28f;
        public float creaseDepthLow = .01f, creaseDepthHigh = .08f;
        public float lineDarken = .52f, creaseBrighten = .38f;
        public float lineAlpha = 1f, creaseAlpha = .85f, outlineMaxDistance = 60f;
    }

    public static class PixelGrid
    {
        public const int Overscan = 2;
        public static float Units(float halfHeight, int visibleHeight) => 2 * halfHeight / visibleHeight;
        public static float ExpandedHeight(float halfHeight, int height) => halfHeight * (height + 2f * Overscan) / height;
        public static Vector2 Residual(Vector3 relative, Quaternion axes, float step)
        {
            Vector3 p = Quaternion.Inverse(axes) * relative;
            return new Vector2(p.x - Mathf.Round(p.x / step) * step, p.y - Mathf.Round(p.y / step) * step);
        }
        public static float Angle(float angle, float step) => Mathf.Round(angle / step) * step;
        public static float Nearest(float value, float[] levels)
        {
            if (levels == null || levels.Length == 0) return value;
            float best = levels[0];
            foreach (float level in levels)
                if (Mathf.Abs(level - value) < Mathf.Abs(best - value)) best = level;
            return best;
        }
    }
}
