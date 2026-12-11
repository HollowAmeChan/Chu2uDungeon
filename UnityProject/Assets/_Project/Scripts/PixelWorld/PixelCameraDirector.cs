using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public sealed class PixelCameraDirector : MonoBehaviour, IPixelCameraSource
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
        public float worldPixelsPerMeterOverride = 0f;
        public Vector3 fixedGridOrigin, focus;
        float targetZoom = 1f;
        float zoom = 1f;
        PixelViewport viewport;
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
        public Vector2Int VisibleSize => Vector2Int.RoundToInt(viewport.Visible);
        public float WorldUnitsPerPixel { get; private set; }
        public Vector3 FixedGridOrigin => fixedGridOrigin;
        public bool ShouldRenderPixelOutline => outline != PixelOutlineMode.Off;
        public Vector3 Focus => focus;
        public PixelOutlineMode Outline => outline;
        public PixelOutlineSettings Settings => settings;
        public bool LowResolution => resolutionPreset != PixelResolutionPreset.NativeHD;
        public Camera WorldCamera => world;
        public PixelViewport CurrentViewport => viewport;
        public Vector2 SubpixelDelta => delta;
        public float CurrentZoom => zoom;
        public float TargetZoom => targetZoom;
        public float CurrentYawDegrees => orbit == PixelOrbitMode.Smooth
            ? orbitOffset
            : PixelGrid.Angle(orbitOffset, orbit == PixelOrbitMode.Discrete8Way ? 45f : 22.5f);
        public bool SuppressKeyboardAndScrollInput { get; set; }
        public static bool TryGetActiveDirector(Camera cam, out PixelCameraDirector dir)
        {
            dir = null;
            return cam && cam.TryGetComponent(out dir) && dir.isActiveAndEnabled;
        }
        void OnEnable()
        {
            world = GetComponent<Camera>();
            PixelCameraRegistry.Register(world, this);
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
            if (cam == world) PixelCameraRegistry.SetGlobals(rampSteps, shadowSteps, ShouldRenderPixelOutline ? 1 : 0);
        }
        void End(ScriptableRenderContext context, Camera cam)
        {
            if (cam == world) PixelCameraRegistry.SetGlobals(0, 0, 0);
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
            PixelCameraRegistry.SetGlobals(0, 0, 0);
            PixelCameraRegistry.Unregister(world, this);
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
        public void SetZoom(float z, bool instant = false)
        {
            targetZoom = Mathf.Clamp(z, PixelGrid.MinZoom, PixelGrid.MaxZoom);
            if (instant) zoom = targetZoom;
        }
        public void ResetOrbit()
        {
            orbitOffset = 0f;
        }
        public void SetYawDegrees(float yawDegrees)
        {
            orbitOffset = yawDegrees;
        }
        static bool IsTypingInUiInputField()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            return es.currentSelectedGameObject.GetComponent<InputField>() != null;
        }
        void ReadInput()
        {
            bool blockKeyboard = SuppressKeyboardAndScrollInput || IsTypingInUiInputField();
            bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null &&
                                 UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            var k = Keyboard.current;
            var m = Mouse.current;
            Vector2 move = Vector2.zero;
            if (k != null && !blockKeyboard)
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
                if (m.rightButton.isPressed && !pointerOverUi) orbitOffset += m.delta.x.ReadValue() * .22f;
                float scroll = (!pointerOverUi && !SuppressKeyboardAndScrollInput) ? m.scroll.y.ReadValue() : 0f;
                if (scroll != 0) targetZoom = PixelGrid.ScrollZoom(targetZoom, scroll);
            }
            focus += Quaternion.Euler(0, transform.eulerAngles.y, 0) * new Vector3(move.x, 0, move.y).normalized * (3 * Time.deltaTime);
            if (autoPan) focus += new Vector3(1, 0, 1).normalized * (.65f * Time.deltaTime);
        }
        void LateUpdate()
        {
            ReadInput();
            float ppm = worldPixelsPerMeterOverride > 1f ? worldPixelsPerMeterOverride : PixelGrid.WorldPixelsPerMeter;
            int baseHeight = worldPixelsPerMeterOverride > 1f && resolutionPreset != PixelResolutionPreset.NativeHD
                ? Mathf.RoundToInt(11.25f * ppm)
                : resolutionPreset switch
                {
                    PixelResolutionPreset.R480x270 => 270,
                    PixelResolutionPreset.R640x360 => 360,
                    PixelResolutionPreset.R800x450 => 450,
                    PixelResolutionPreset.R854x480 => 480,
                    PixelResolutionPreset.R1060x596 => 596,
                    _ => Mathf.Max(1, Screen.height)
                };
            float aspect = resolutionPreset switch
            {
                PixelResolutionPreset.R854x480 => 854f / 480f,
                PixelResolutionPreset.NativeHD => Mathf.Max(1, Screen.width) / (float)baseHeight,
                _ => 16f / 9f
            };
            bool battle = angle == PixelCameraAnglePreset.BattleCloseup;
            zoom = Mathf.Lerp(zoom, battle ? PixelGrid.BattleZoom : targetZoom,
                1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            viewport = new PixelViewport(baseHeight, aspect, zoom);
            int w = viewport.Buffer.x, h = viewport.Buffer.y;
            if (buffer && (buffer.width != w || buffer.height != h)) ReleaseBuffer();
            if (!buffer)
            {
                buffer = new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
                    { name = "Pixel world overscan", antiAliasing = 1, useMipMap = false, wrapMode = TextureWrapMode.Clamp };
                buffer.Create();
                world.targetTexture = buffer;
                world.aspect = (float)w / h;
            }
            world.orthographicSize = viewport.Buffer.y * (.5f / ppm);
            world.orthographic = projection == PixelProjectionMode.Orthographic;
            // Perspective uses the focus plane as its reference scale.
            float half = world.orthographic || LowResolution ? baseHeight * (.5f / ppm) : 6f;
            float fov = battle ? 42 : 34;
            world.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad / 2) * h / baseHeight) * Mathf.Rad2Deg;
            WorldUnitsPerPixel = 2f * half / baseHeight;
            Quaternion basis = angle switch {
                PixelCameraAnglePreset.BattleCloseup => Quaternion.LookRotation(new Vector3(6.3f,-6.75f,12)),
                PixelCameraAnglePreset.Isometric45 => Quaternion.Euler(35,45,0),
                PixelCameraAnglePreset.Cardinal45 => Quaternion.Euler(45,0,0),
                _ => Quaternion.Euler(34,14,0) };
            float yaw = orbit == PixelOrbitMode.Smooth ? orbitOffset : PixelGrid.Angle(orbitOffset, orbit == PixelOrbitMode.Discrete8Way ? 45 : 22.5f);
            Quaternion rotation = Quaternion.Euler(0,yaw,0) * basis;
            Vector3 p = focus - rotation * Vector3.forward * (half / Mathf.Tan(fov * Mathf.Deg2Rad / 2));
            delta = PixelGrid.SetCameraPose(transform, p, rotation, fixedGridOrigin, WorldUnitsPerPixel,
                LowResolution && enableCameraSnap);
            if (!enableSubpixelCompensation || upscale == PixelUpscaleMode.PointStepped) delta = Vector2.zero;
            if (!displayTarget) return;
            displayTarget.enabled = true;
            if (!buffer) return;
            if (displayTarget.TryGetComponent<AspectRatioFitter>(out var fitter))
                fitter.aspectRatio = aspect;
            if (!display) display = new Material(displayShader);
            displayTarget.material = display;
            displayTarget.texture = buffer;
            buffer.filterMode = upscale == PixelUpscaleMode.SharpSubpixel ? FilterMode.Bilinear : FilterMode.Point;
            PixelGrid.ConfigureDisplay(display, viewport, delta, upscale == PixelUpscaleMode.SharpSubpixel);
        }
        public bool TryScreenPointToWorldRay(Vector2 screenPos, out Ray ray)
        {
            ray = default;
            if (!world) return false;
            return PixelGrid.TryViewportRay(world, displayTarget, screenPos,
                viewport, delta, out ray);
        }
    }
}
