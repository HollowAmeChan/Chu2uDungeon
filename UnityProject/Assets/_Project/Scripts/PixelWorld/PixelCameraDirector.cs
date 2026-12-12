using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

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
        public float keyboardPanSpeed = 3f;
        public float keyboardFastPanMultiplier = 7f;
        public bool adaptiveScreenAspect;
        public float minZoomOverride;
        public float maxZoomOverride;
        public float verticalScreenFramingBias;
        public PixelSingleFingerAction touchSingleFingerAction = PixelSingleFingerAction.Pan;
        public int rampSteps = 4, shadowSteps = 4;
        public float worldPixelsPerMeterOverride = 0f;
        public Vector3 fixedGridOrigin, focus;
        float targetZoom = 1f;
        float zoom = 1f;
        float smoothedFramingBias;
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
        readonly PixelTouchGestureSolver touchSolver = new PixelTouchGestureSolver();
        readonly List<PixelTouchSample> worldTouchBuffer = new List<PixelTouchSample>(4);
        readonly HashSet<int> uiCapturedTouchIds = new HashSet<int>();
        readonly HashSet<int> seenTouchIdsThisFrame = new HashSet<int>();
        readonly List<RaycastResult> uiRaycastBuffer = new List<RaycastResult>(16);
        readonly Vector3[] displayCorners = new Vector3[4];
        bool hasSeenTouchInput;
        int activeWorldTouchCount;
        float lastTouchTime = -10f;
        public event Action OnResetViewRequested;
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
        public float EffectiveMinZoom => minZoomOverride > 0.25f ? minZoomOverride : PixelGrid.MinZoom;
        public float EffectiveMaxZoom => maxZoomOverride > EffectiveMinZoom ? maxZoomOverride : PixelGrid.MaxZoom;
        public bool HasSeenTouchInput => hasSeenTouchInput;
        public int ActiveWorldTouchCount => activeWorldTouchCount;
        public float CurrentYawDegrees => orbit == PixelOrbitMode.Smooth
            ? orbitOffset
            : PixelGrid.Angle(orbitOffset, orbit == PixelOrbitMode.Discrete8Way ? 45f : 22.5f);
        public bool SuppressKeyboardAndScrollInput { get; set; }
        public bool SuppressSingleFingerTouch { get; set; }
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
            targetZoom = Mathf.Clamp(z, EffectiveMinZoom, EffectiveMaxZoom);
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
        public void ResetTouchGestures()
        {
            touchSolver.Reset();
            uiCapturedTouchIds.Clear();
            activeWorldTouchCount = 0;
        }
        bool IsScreenPointOverUi(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screenPos };
            uiRaycastBuffer.Clear();
            es.RaycastAll(data, uiRaycastBuffer);
            bool hit = uiRaycastBuffer.Count > 0;
            uiRaycastBuffer.Clear();
            return hit;
        }
        Vector2 GetDisplayRectScreenPixels()
        {
            if (displayTarget != null)
            {
                displayTarget.rectTransform.GetWorldCorners(displayCorners);
                float w = Mathf.Abs(displayCorners[2].x - displayCorners[0].x);
                float h = Mathf.Abs(displayCorners[2].y - displayCorners[0].y);
                if (w > 4f && h > 4f)
                    return new Vector2(w, h);
            }
            return new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        }
        static bool IsTypingInUiInputField()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            return es.currentSelectedGameObject.GetComponent<InputField>() != null;
        }
        void ReadTouchInput(bool blockInput)
        {
            worldTouchBuffer.Clear();
            seenTouchIdsThisFrame.Clear();
            var ts = Touchscreen.current;
            bool anyTouchActive = false;

            if (ts != null)
            {
                var touches = ts.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    TouchControl tc = touches[i];
                    TouchPhase phase = tc.phase.ReadValue();
                    if (phase == TouchPhase.None) continue;

                    int id = tc.touchId.ReadValue();
                    Vector2 pos = tc.position.ReadValue();

                    if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                    {
                        uiCapturedTouchIds.Remove(id);
                        continue;
                    }

                    anyTouchActive = true;
                    seenTouchIdsThisFrame.Add(id);

                    if (phase == TouchPhase.Began)
                    {
                        if (blockInput || IsScreenPointOverUi(pos))
                            uiCapturedTouchIds.Add(id);
                        else
                            uiCapturedTouchIds.Remove(id);
                    }

                    if (!blockInput && !uiCapturedTouchIds.Contains(id))
                    {
                        worldTouchBuffer.Add(new PixelTouchSample
                        {
                            id = id,
                            position = pos,
                            delta = tc.delta.ReadValue()
                        });
                    }
                }
            }

            if (uiCapturedTouchIds.Count > 0)
                uiCapturedTouchIds.RemoveWhere(id => !seenTouchIdsThisFrame.Contains(id));

            if (anyTouchActive)
            {
                hasSeenTouchInput = true;
                lastTouchTime = Time.unscaledTime;
            }

            activeWorldTouchCount = worldTouchBuffer.Count;

            if (blockInput)
            {
                touchSolver.Reset();
                return;
            }

            PixelSingleFingerAction singleAction = SuppressSingleFingerTouch
                ? PixelSingleFingerAction.Disabled
                : touchSingleFingerAction;
            float pitchDeg = angle switch
            {
                PixelCameraAnglePreset.BattleCloseup => 26f,
                PixelCameraAnglePreset.Isometric45 => 35f,
                PixelCameraAnglePreset.Cardinal45 => 45f,
                _ => 34f
            };
            Vector2 visPx = viewport.Visible.y > 1f ? viewport.Visible : new Vector2(1060f, 596f);
            float units = WorldUnitsPerPixel > 1e-5f ? WorldUnitsPerPixel : (1f / PixelGrid.WorldPixelsPerMeter);
            Vector2 rectPx = GetDisplayRectScreenPixels();

            PixelGestureOutput gesture = touchSolver.Evaluate(
                worldTouchBuffer,
                singleAction,
                transform.forward,
                transform.right,
                pitchDeg,
                units,
                visPx,
                rectPx,
                Screen.width,
                Time.unscaledTime);

            if (gesture.panWorldDelta.sqrMagnitude > 1e-10f)
                focus += gesture.panWorldDelta;
            if (Mathf.Abs(gesture.yawDeltaDeg) > 1e-5f)
                orbitOffset += gesture.yawDeltaDeg;
            if (Mathf.Abs(gesture.zoomMultiplier - 1f) > 1e-5f)
                targetZoom = Mathf.Clamp(targetZoom * gesture.zoomMultiplier, EffectiveMinZoom, EffectiveMaxZoom);
            if (gesture.resetViewRequested)
                OnResetViewRequested?.Invoke();
        }
        public static float ComputeKeyboardPanSpeed(float baseSpeed, float fastMultiplier, bool shiftHeld)
            => shiftHeld ? baseSpeed * Mathf.Max(1f, fastMultiplier) : baseSpeed;
        void ReadInput()
        {
            bool blockKeyboard = SuppressKeyboardAndScrollInput || IsTypingInUiInputField();
            ReadTouchInput(blockKeyboard);

            bool pointerOverUi = EventSystem.current != null &&
                                 EventSystem.current.IsPointerOverGameObject();
            var k = Keyboard.current;
            var m = Mouse.current;
            Vector2 move = Vector2.zero;
            bool shiftHeld = false;
            if (k != null && !blockKeyboard)
            {
                move = new Vector2(k.dKey.ReadValue() - k.aKey.ReadValue(), k.wKey.ReadValue() - k.sKey.ReadValue());
                shiftHeld = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                if (k.pKey.wasPressedThisFrame) autoPan = !autoPan;
                if (orbit == PixelOrbitMode.Smooth)
                    orbitOffset += (k.eKey.ReadValue() - k.qKey.ReadValue()) * 60 * Time.deltaTime;
                else
                {
                    if (k.qKey.wasPressedThisFrame) Turn(-1);
                    if (k.eKey.wasPressedThisFrame) Turn(1);
                }
            }
            bool recentTouch = (Time.unscaledTime - lastTouchTime) < 0.25f;
            if (m != null && !recentTouch)
            {
                if (m.rightButton.isPressed && !pointerOverUi) orbitOffset += m.delta.x.ReadValue() * .22f;
                float scroll = (!pointerOverUi && !SuppressKeyboardAndScrollInput) ? m.scroll.y.ReadValue() : 0f;
                if (scroll != 0)
                    targetZoom = Mathf.Clamp(targetZoom * Mathf.Pow(1.12f, Mathf.Sign(scroll)), EffectiveMinZoom, EffectiveMaxZoom);
            }
            float moveSpeed = ComputeKeyboardPanSpeed(keyboardPanSpeed, keyboardFastPanMultiplier, shiftHeld);
            focus += Quaternion.Euler(0, transform.eulerAngles.y, 0) * new Vector3(move.x, 0, move.y).normalized * (moveSpeed * Time.unscaledDeltaTime);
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
            float screenAspect = Mathf.Clamp(Mathf.Max(1, Screen.width) / (float)Mathf.Max(1, Screen.height), 0.38f, 2.6f);
            float aspect = adaptiveScreenAspect
                ? screenAspect
                : resolutionPreset switch
                {
                    PixelResolutionPreset.R854x480 => 854f / 480f,
                    PixelResolutionPreset.NativeHD => screenAspect,
                    _ => 16f / 9f
                };
            bool battle = angle == PixelCameraAnglePreset.BattleCloseup;
            targetZoom = Mathf.Clamp(targetZoom, EffectiveMinZoom, EffectiveMaxZoom);
            zoom = Mathf.Lerp(zoom, targetZoom,
                1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            viewport = new PixelViewport(baseHeight, aspect, zoom, EffectiveMinZoom, EffectiveMaxZoom);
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
            smoothedFramingBias = Mathf.Lerp(smoothedFramingBias, Mathf.Clamp(verticalScreenFramingBias, -0.35f, 0.35f),
                1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            Vector3 framedFocus = focus;
            if (Mathf.Abs(smoothedFramingBias) > 0.0005f)
            {
                float visibleWorldHeight = viewport.Visible.y * WorldUnitsPerPixel;
                framedFocus -= (rotation * Vector3.up) * (smoothedFramingBias * visibleWorldHeight);
            }
            Vector3 p = framedFocus - rotation * Vector3.forward * (half / Mathf.Tan(fov * Mathf.Deg2Rad / 2));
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
