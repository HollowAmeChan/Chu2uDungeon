using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld
{
    public enum PixelResolutionPreset { R480x270, R640x360, R800x450, R854x480, R1060x596, NativeHD }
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
        public bool outerDilateOutline = false;
        public float internalLineStrength = .65f;
        public float depthThreshold = .14f, angleZCutoff = .62f, angleZScale = 1.6f;
        public float normalSmoothLow = .08f, normalSmoothHigh = .32f;
        public float creaseDepthLow = .01f, creaseDepthHigh = .08f;
        public Color creaseTint = Color.white;
        public float lineDarken = .20f, creaseBrighten = .16f;
        public float lineAlpha = 1f, creaseAlpha = .70f, outlineMaxDistance = 60f;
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

        public static void ConfigurePixelUrpCamera(Camera cam)
        {
            if (cam == null) return;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            var urpCam = cam.GetUniversalAdditionalCameraData();
            if (urpCam != null)
            {
                urpCam.requiresDepthOption = CameraOverrideOption.On;
                urpCam.requiresColorOption = CameraOverrideOption.Off;
                urpCam.renderPostProcessing = false;
                urpCam.antialiasing = AntialiasingMode.None;
            }
        }
    }

    public readonly struct PixelViewport
    {
        public readonly Vector2Int Buffer;
        public readonly Vector2 Visible;
        public Vector2 Origin => ((Vector2)Buffer - Visible) * .5f;
        public float HalfHeight => Buffer.y * (.5f / PixelGrid.WorldPixelsPerMeter);

        public PixelViewport(int baseHeight, float aspect, float zoom)
            : this(baseHeight, aspect, zoom, PixelGrid.MinZoom, PixelGrid.MaxZoom)
        {
        }

        public PixelViewport(int baseHeight, float aspect, float zoom, float minZoom, float maxZoom)
        {
            float clampedMin = Mathf.Max(0.25f, minZoom);
            float clampedMax = Mathf.Max(clampedMin, maxZoom);
            float maxHeight = baseHeight / clampedMin;
            // Round outward so fractional crops always retain both guard pixels.
            Buffer = new Vector2Int(Mathf.CeilToInt(maxHeight * aspect), Mathf.CeilToInt(maxHeight))
                + Vector2Int.one * (2 * PixelGrid.Overscan);
            float height = baseHeight / Mathf.Clamp(zoom, clampedMin, clampedMax);
            Visible = new Vector2(height * aspect, height);
        }

        public Vector2 BufferUV(Vector2 uv, Vector2 delta)
        {
            Vector2 source = Origin + Vector2.Scale(uv, Visible) + delta;
            return new Vector2(source.x / Buffer.x, source.y / Buffer.y);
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
            PixelViewport viewport, Vector2 delta, out Ray ray)
        {
            ray = default;
            if (!camera || !display || !camera.targetTexture || viewport.Visible.y <= 0) return false;
            var rt = display.rectTransform;
            var canvas = display.canvas;
            var uiCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (rt.rect.width <= 0 || rt.rect.height <= 0 ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPoint, uiCamera, out var point) ||
                !rt.rect.Contains(point)) return false;
            var uv = Rect.NormalizedToPoint(display.uvRect, Rect.PointToNormalized(rt.rect, point));
            ray = camera.ViewportPointToRay(viewport.BufferUV(uv, delta));
            return true;
        }

        public const float WorldPixelsPerMeter = 53f;
        public const float MinZoom = .75f;
        public const float MaxZoom = 1.65f;
        public const float BattleZoom = 1.32f;

        public static float ScrollZoom(float zoom, float scroll)
            => Mathf.Clamp(zoom * Mathf.Pow(1.12f, Mathf.Sign(scroll)), MinZoom, MaxZoom);

        public static void ConfigureDisplay(Material display, PixelViewport viewport, Vector2 delta, bool sharp)
        {
            display.SetVector("_VisibleSize", viewport.Visible);
            display.SetVector("_BufferSize", new Vector4(viewport.Buffer.x, viewport.Buffer.y));
            display.SetVector("_CropOrigin", new Vector4(viewport.Origin.x, viewport.Origin.y, 1f));
            display.SetFloat("_OverscanPx", Overscan);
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
