using System;
using UnityEngine;
using UnityEngine.UI;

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
        public Color creaseTint = Color.white;
        public float lineDarken = .52f, creaseBrighten = .38f;
        public float lineAlpha = 1f, creaseAlpha = .85f, outlineMaxDistance = 60f;
    }

    public interface IPixelCameraSource
    {
        Vector3 FixedGridOrigin { get; }
        Vector3 Focus { get; }
        float WorldUnitsPerPixel { get; }
        bool LowResolution { get; }
        bool ShouldRenderPixelOutline { get; }
        PixelOutlineMode Outline { get; }
        PixelOutlineSettings Settings { get; }
    }

    public static class PixelCameraRegistry
    {
        static readonly System.Collections.Generic.Dictionary<Camera, IPixelCameraSource> Sources = new();

        public static void Register(Camera camera, IPixelCameraSource source) => Sources[camera] = source;
        public static void Unregister(Camera camera, IPixelCameraSource source)
        {
            if (Sources.TryGetValue(camera, out var current) && current == source) Sources.Remove(camera);
        }
        public static bool TryGet(Camera camera, out IPixelCameraSource source)
            => Sources.TryGetValue(camera, out source);

        public static void SetGlobals(int ramp, int shadow, int edge)
        {
            Shader.SetGlobalFloat("_Chu2uPixelRampSteps", ramp);
            Shader.SetGlobalFloat("_Chu2uShadowSteps", shadow);
            Shader.SetGlobalFloat("_Chu2uPixelScreenOutlineActive", edge);
            Shader.SetGlobalFloat("_Chu2uEnablePixelDepthNormals", edge);
        }
    }

    public static class PixelGrid
    {
        public static Vector2 SetCameraPose(Transform camera, Vector3 position, Quaternion axes,
            Vector3 origin, float units, bool snap)
        {
            var error = snap ? Residual(position - origin, axes, units) : Vector2.zero;
            camera.SetPositionAndRotation(position - axes * (Vector3)error, axes);
            return error / units;
        }

        public static bool TryViewportRay(Camera camera, RawImage display, Vector2 screenPoint,
            Vector2Int visible, int border, Vector2 delta, out Ray ray)
        {
            ray = default;
            if (!camera || !display || !camera.targetTexture || visible.x <= 0 || visible.y <= 0) return false;
            var rt = display.rectTransform;
            var canvas = display.canvas;
            var uiCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (rt.rect.width <= 0 || rt.rect.height <= 0 ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPoint, uiCamera, out var point) ||
                !rt.rect.Contains(point)) return false;
            var uv = Rect.NormalizedToPoint(display.uvRect, Rect.PointToNormalized(rt.rect, point));
            ray = camera.ViewportPointToRay(BufferUV(uv, visible, border, delta));
            return true;
        }

        public static Vector2 BufferUV(Vector2 uv, Vector2Int visible, int border, Vector2 delta)
        {
            Vector2 p = Vector2.Scale(uv, visible) + Vector2.one * border + delta;
            return new Vector2(p.x / (visible.x + 2 * border), p.y / (visible.y + 2 * border));
        }

        public static void ConfigureDisplay(Material display, Vector2Int visible, int border, Vector2 delta, bool sharp)
        {
            display.SetVector("_VisibleSize", new Vector4(visible.x, visible.y));
            display.SetVector("_BufferSize", new Vector4(visible.x + 2 * border, visible.y + 2 * border));
            display.SetFloat("_OverscanPx", border);
            display.SetVector("_SubpixelOffset", delta);
            display.SetFloat("_SharpMode", sharp ? 1 : 0);
        }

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
