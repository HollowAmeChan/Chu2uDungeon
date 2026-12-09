using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public sealed class PixelCameraDirector : MonoBehaviour
    {
        public RawImage displayTarget;
        public Shader displayShader;
        public PixelResolutionPreset resolutionPreset = PixelResolutionPreset.R640x360;
        public PixelProjectionMode projection;
        public PixelCameraAnglePreset angle;
        public PixelOrbitMode orbit;
        public PixelUpscaleMode upscale;
        public PixelOutlineMode outline = PixelOutlineMode.DepthAndCrease;
        public PixelOutlineSettings settings = new PixelOutlineSettings();
        public bool enableCameraSnap = true, enableSubpixelCompensation = true, autoPan;
        public int rampSteps = 4, shadowSteps = 4;
        public Vector3 fixedGridOrigin, focus;
        public float[] orthoZoomLevels = { 3.6f, 4.8f, 6f, 7.6f };
        int zoom = 2;
        float orbitOffset;
        Camera world;
        RenderTexture buffer;
        Material display;
        RenderTexture initialTarget;
        bool initialOrtho, initialMsaa, initialPost;
        AntialiasingMode initialAA;
        float initialHalfHeight, initialFov;
        Vector3 initialPosition;
        Quaternion initialRotation;
        Vector2 delta;
        public Vector2Int VisibleSize { get; private set; }
        public float WorldUnitsPerPixel { get; private set; }
        public Vector3 FixedGridOrigin => fixedGridOrigin;
        public bool ShouldRenderPixelOutline => outline != PixelOutlineMode.Off;
        public bool LowResolution => resolutionPreset != PixelResolutionPreset.NativeHD;
        public static bool TryGetActiveDirector(Camera cam, out PixelCameraDirector dir)
        {
            dir = null;
            return cam && cam.TryGetComponent(out dir) && dir.isActiveAndEnabled;
        }
        void OnEnable()
        {
            world = GetComponent<Camera>();
            initialTarget = world.targetTexture;
            initialOrtho = world.orthographic;
            initialHalfHeight = world.orthographicSize;
            initialFov = world.fieldOfView;
            initialMsaa = world.allowMSAA;
            initialPosition = transform.localPosition;
            initialRotation = transform.localRotation;
            world.allowMSAA = false;
            var data = world.GetUniversalAdditionalCameraData();
            initialAA = data.antialiasing;
            initialPost = data.renderPostProcessing;
            data.antialiasing = AntialiasingMode.None;
            data.renderPostProcessing = false;
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }
        void Begin(ScriptableRenderContext context, Camera cam)
        {
            if (cam == world) Globals(rampSteps, shadowSteps, ShouldRenderPixelOutline ? 1 : 0);
        }
        void End(ScriptableRenderContext context, Camera cam)
        {
            if (cam == world) Globals(0, 0, 0);
        }
        static void Globals(int ramp, int shadow, int edge)
        {
            Shader.SetGlobalFloat("_Chu2uPixelRampSteps", ramp);
            Shader.SetGlobalFloat("_Chu2uShadowSteps", shadow);
            Shader.SetGlobalFloat("_Chu2uPixelScreenOutlineActive", edge);
        }
        void ReleaseBuffer()
        {
            if (!buffer) return;
            world.targetTexture = null;
            if (displayTarget) displayTarget.texture = null;
            buffer.Release();
            Destroy(buffer);
            buffer = null;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            Globals(0, 0, 0);
            ReleaseBuffer();
            world.targetTexture = initialTarget;
            world.orthographic = initialOrtho;
            world.orthographicSize = initialHalfHeight;
            world.fieldOfView = initialFov;
            world.allowMSAA = initialMsaa;
            if (world.TryGetComponent<UniversalAdditionalCameraData>(out var data))
            {
                data.antialiasing = initialAA;
                data.renderPostProcessing = initialPost;
            }
            world.ResetAspect();
            transform.SetLocalPositionAndRotation(initialPosition,initialRotation);
            if (displayTarget) { displayTarget.enabled = false; displayTarget.material = null; }
            if (display) Destroy(display);
        }
        public void Turn(int sign)
        {
            orbitOffset += sign * (orbit == PixelOrbitMode.Discrete16Way ? 22.5f : 45f);
        }
        void ReadInput()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            Vector2 move = Vector2.zero;
            if (k != null)
            {
                move = new Vector2(k.dKey.ReadValue() - k.aKey.ReadValue(), k.wKey.ReadValue() - k.sKey.ReadValue());
                if (k.pKey.wasPressedThisFrame) autoPan = !autoPan;
                if (orbit == PixelOrbitMode.Smooth)
                    orbitOffset += (k.eKey.ReadValue() - k.qKey.ReadValue()) * 60 * Time.deltaTime;
                else
                {
                    if (k.qKey.wasPressedThisFrame) Turn(-1);
                    if (k.eKey.wasPressedThisFrame) Turn(1);
                }
            }
            if (m != null)
            {
                if (m.rightButton.isPressed) orbitOffset += m.delta.x.ReadValue() * .22f;
                float scroll = m.scroll.y.ReadValue();
                if (scroll != 0) zoom = Mathf.Clamp(zoom - (int)Mathf.Sign(scroll), 0, orthoZoomLevels.Length - 1);
            }
            focus += Quaternion.Euler(0, transform.eulerAngles.y, 0) * new Vector3(move.x, 0, move.y).normalized * (3 * Time.deltaTime);
            if (autoPan) focus += new Vector3(1, 0, 1).normalized * (.65f * Time.deltaTime);
        }
        void LateUpdate()
        {
            ReadInput();
            VisibleSize = resolutionPreset switch {
                PixelResolutionPreset.R480x270 => new Vector2Int(480,270),
                PixelResolutionPreset.R640x360 => new Vector2Int(640,360),
                PixelResolutionPreset.R854x480 => new Vector2Int(854,480),
                _ => new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height)) };
            var v = VisibleSize;
            int border = LowResolution ? PixelGrid.Overscan : 0;
            int w = v.x + 2 * border, h = v.y + 2 * border;
            if (!LowResolution || (buffer && (buffer.width != w || buffer.height != h))) ReleaseBuffer();
            if (LowResolution && !buffer)
            {
                buffer = new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
                    { name = "Pixel world overscan", antiAliasing = 1, useMipMap = false, wrapMode = TextureWrapMode.Clamp };
                buffer.Create();
                world.targetTexture = buffer;
            }
            world.aspect = (float)w / h;
            world.orthographic = projection == PixelProjectionMode.Orthographic;
            bool battle = angle == PixelCameraAnglePreset.BattleCloseup;
            float half = orthoZoomLevels[zoom] * (battle ? .7f : 1f);
            float fov = battle ? 42 : 34;
            world.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad / 2) * h / v.y) * Mathf.Rad2Deg;
            world.orthographicSize = LowResolution ? PixelGrid.ExpandedHeight(half, v.y) : half;
            WorldUnitsPerPixel = PixelGrid.Units(half, v.y);
            Quaternion basis = angle switch {
                PixelCameraAnglePreset.BattleCloseup => Quaternion.LookRotation(new Vector3(6.3f,-6.75f,12)),
                PixelCameraAnglePreset.Isometric45 => Quaternion.Euler(35,45,0),
                PixelCameraAnglePreset.Cardinal45 => Quaternion.Euler(45,0,0),
                _ => Quaternion.Euler(34,14,0) };
            float yaw = orbit == PixelOrbitMode.Smooth ? orbitOffset : PixelGrid.Angle(orbitOffset, orbit == PixelOrbitMode.Discrete8Way ? 45 : 22.5f);
            Quaternion rotation = Quaternion.Euler(0,yaw,0) * basis;
            Vector3 p = focus - rotation * Vector3.forward * (half / Mathf.Tan(fov * Mathf.Deg2Rad / 2));
            Vector2 e = LowResolution && enableCameraSnap ? PixelGrid.Residual(p-fixedGridOrigin,rotation,WorldUnitsPerPixel) : Vector2.zero;
            transform.SetPositionAndRotation(p - rotation * (Vector3)e, rotation);
            delta = enableSubpixelCompensation && upscale != PixelUpscaleMode.PointStepped ? e / WorldUnitsPerPixel : Vector2.zero;
            if (!displayTarget) return;
            displayTarget.enabled = LowResolution;
            if (!buffer) return;
            if (displayTarget.TryGetComponent<AspectRatioFitter>(out var aspect))
                aspect.aspectRatio = (float)v.x / v.y;
            if (!display) display = new Material(displayShader);
            displayTarget.material = display;
            displayTarget.texture = buffer;
            buffer.filterMode = upscale == PixelUpscaleMode.SharpSubpixel ? FilterMode.Bilinear : FilterMode.Point;
            display.SetVector("_VisibleSize", new Vector4(v.x,v.y));
            display.SetVector("_BufferSize", new Vector4(w,h));
            display.SetFloat("_OverscanPx",border);
            display.SetVector("_SubpixelOffset",delta);
            display.SetFloat("_SharpMode",upscale == PixelUpscaleMode.SharpSubpixel ? 1 : 0);
        }
        public bool TryScreenPointToWorldRay(Vector2 screenPos, out Ray ray)
        {
            ray = default;
            if (!world) return false;
            if (!LowResolution) { ray = world.ScreenPointToRay(screenPos); return world.pixelRect.Contains(screenPos); }
            if (!buffer || !displayTarget) return false;
            var rt = displayTarget.rectTransform;
            var canvas = displayTarget.canvas;
            var uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,screenPos,uiCam,out var local) || !rt.rect.Contains(local)) return false;
            Vector2 uv = Rect.PointToNormalized(rt.rect,local);
            var p = Vector2.Scale(uv, VisibleSize) + Vector2.one * PixelGrid.Overscan + delta;
            ray = world.ViewportPointToRay(new Vector3(p.x / buffer.width,p.y / buffer.height));
            return true;
        }
    }
}
