using Chu2uDungeon.PixelWorld;
using UnityEngine.Rendering;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace Chu2uDungeon.Rendering
{
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public class FixedOriginPixelCamera : MonoBehaviour, IPixelCameraSource
    {
        float targetZoom = 1f;
        float exploreZoom = 1f;
        PixelViewport viewport;
        private PixelResolutionPreset resolution = PixelResolutionPreset.R1060x596;
        [SerializeField] Shader displayShader;
        Material viewportMaterial;
        Vector2 deltaPixels;
        public Vector2Int VisibleSize => Vector2Int.RoundToInt(viewport.Visible);
        public Vector3 FixedGridOrigin => Vector3.zero;
        public Vector3 Focus { get; private set; }
        public float WorldUnitsPerPixel => 1f / PixelGrid.WorldPixelsPerMeter;
        public bool LowResolution => resolution != PixelResolutionPreset.NativeHD;
        public bool ShouldRenderPixelOutline => true;
        public PixelOutlineMode Outline => PixelOutlineMode.DepthAndCrease;
        public PixelOutlineSettings Settings { get; } = new PixelOutlineSettings { creaseTint = new Color(1f, .90f, .72f) };

        [Header("Follow Target")]
        [SerializeField] private Transform followTarget;
        [SerializeField] private Vector3 followOffset = new Vector3(-2.77f, 8.27f, -11.10f);
        [SerializeField] private Vector3 fixedEulerAngles = new Vector3(34f, 14f, 0f);
        [SerializeField] private float followLerpSpeed = 12f;

        [Header("High-Res UI Display Target")]
        [SerializeField] private RawImage displayTarget;

        private Camera _cam;
        private RenderTexture _pixelRT;
        private int _rtWidth;
        private int _rtHeight;
        private Vector3 _lastCameraPosition;

        public int PixelWidth => _rtWidth;
        public int PixelHeight => _rtHeight;
        private Vector3 _smoothedAnchorPos;
        private bool _hasSmoothedAnchor;

        // Discrete 90-degree Right-Click Drag Camera Orbit (preserves exact Pitch 34 deg & crisp DRPG grid feel!)
        private int _quarterTurnIndex;
        private float _currentOrbitOffsetDeg;
        private float _orbitVelocityDeg;
        private float _targetOrbitDragPreviewDeg;
        private float _currentOrbitDragPreviewDeg;
        private bool _isContinuousOrbitDragging;
        private float _continuousOrbitTargetDeg;

        // Blend between the exploration and formation-relative orthographic poses.
        private bool _inBattleMode;
        private float _battleBlend; // 0 = exploration, 1 = battle
        private float _battleBlendSpeed = 1.35f;
        private Vector3 _battleAnchorWorld;
        private float _battleYawDegrees;
        // Framed cleanly around our compact 4x4 battle grid so allies + enemies + Wave 2 ghosts sit comfortably above UI V2!
        private Vector3 _battleCameraLocalOffset = new Vector3(-5.6f, 6.8f, -9.2f);
        private Vector3 _battleLookAtLocalOffset = new Vector3(0.0f, 0.45f, 1.15f);

        public bool InBattleMode => _inBattleMode;
        public float ExploreZoomScale => exploreZoom;
        public float BattleBlend => _battleBlend;
        public Camera WorldCamera => _cam != null ? _cam : GetComponent<Camera>();
        public RawImage DisplayTarget => displayTarget;

        public void SetBattleView(bool active, Vector3 arenaAnchorWorld, float customFov = 38f, bool instant = false, float arenaYawDegrees = 0f)
        {
            _inBattleMode = active;
            // Retain the encounter pose while blending back to the exploration camera.
            if (active)
            {
                _battleAnchorWorld = arenaAnchorWorld;
                _battleYawDegrees = arenaYawDegrees;
            }
            if (instant)
            {
                _battleBlend = active ? 1f : 0f;
                SnapCameraNow(instant: true);
            }
        }

        public void CycleResolution()
        {
            resolution = resolution switch
            {
                PixelResolutionPreset.R1060x596 => PixelResolutionPreset.R800x450,
                PixelResolutionPreset.R800x450 => PixelResolutionPreset.R640x360,
                PixelResolutionPreset.R640x360 => PixelResolutionPreset.NativeHD,
                _ => PixelResolutionPreset.R1060x596
            };
        }

        public void AdjustExploreZoom(float scrollDelta)
        {
            if (Mathf.Abs(scrollDelta) < 0.0001f) return;
            SetExploreZoom(PixelGrid.ScrollZoom(targetZoom, scrollDelta));
        }

        public void SetExploreZoom(float zoom)
        {
            targetZoom = Mathf.Clamp(zoom, PixelGrid.MinZoom, PixelGrid.MaxZoom);
        }

        /// <summary>
        /// Converts a screen-space mouse position into a world-space ray through the DisplayTarget RawImage viewport.
        /// Works identically in both full-screen Battle mode and split-screen Exploration mode across any WebGL canvas DPI.
        /// </summary>
        public bool TryScreenPointToWorldRay(Vector2 screenPos, out Ray worldRay)
        {
            return PixelGrid.TryViewportRay(WorldCamera, displayTarget, screenPos,
                viewport, deltaPixels, out worldRay);
        }

        public void Configure(Transform target, RawImage uiDisplay, Vector3? customOffset = null, Vector3? customEuler = null, float exploreFov = 34f, Shader viewportShader = null)
        {
            followTarget = target;
            displayTarget = uiDisplay;
            if (viewportShader) displayShader = viewportShader;
            if (customOffset.HasValue) followOffset = customOffset.Value;
            if (customEuler.HasValue) fixedEulerAngles = customEuler.Value;
            _hasSmoothedAnchor = false;
            EnsureCameraAndTarget();
            SnapCameraNow(instant: true);
        }

        public float ExploreYawDegrees => fixedEulerAngles.y + _currentOrbitOffsetDeg + _currentOrbitDragPreviewDeg;
        public float CurrentOrbitOffsetDeg => _currentOrbitOffsetDeg + _currentOrbitDragPreviewDeg;
        public int QuarterTurnIndex => _quarterTurnIndex;
        public int ScreenQuarterTurns => Mathf.FloorToInt(Mathf.Repeat(ExploreYawDegrees + 45f, 360f) / 90f);

        public void RotateQuarterTurn(int steps)
        {
            if (steps == 0) return;
            _isContinuousOrbitDragging = false;
            _quarterTurnIndex = ((_quarterTurnIndex + steps) % 4 + 4) % 4;
            // Absorb current preview angle into _currentOrbitOffsetDeg so snapping feels seamless with zero recoil!
            _currentOrbitOffsetDeg += _currentOrbitDragPreviewDeg;
            _currentOrbitDragPreviewDeg = 0f;
            _targetOrbitDragPreviewDeg = 0f;
        }

        /// <summary>
        /// Starts a total-offset low-sensitivity RMB hold-drag from the current orbit yaw.
        /// </summary>
        public void BeginOrbitDrag()
        {
            _currentOrbitOffsetDeg += _currentOrbitDragPreviewDeg;
            _currentOrbitDragPreviewDeg = 0f;
            _targetOrbitDragPreviewDeg = 0f;
            _continuousOrbitTargetDeg = _currentOrbitOffsetDeg;
            _isContinuousOrbitDragging = true;
        }

        /// <summary>
        /// Updates the target orbit angle from total horizontal mouse offset while RMB is held.
        /// </summary>
        public void UpdateOrbitDragTarget(float absoluteOrbitOffsetDeg)
        {
            _isContinuousOrbitDragging = true;
            _continuousOrbitTargetDeg = absoluteOrbitOffsetDeg;
        }

        /// <summary>
        /// Releases RMB drag and smoothly settles into the nearest 90-degree quarter-turn stop.
        /// </summary>
        public int EndOrbitDragAndSnapToNearestQuarter()
        {
            if (_isContinuousOrbitDragging)
            {
                int snappedRaw = Mathf.RoundToInt(_currentOrbitOffsetDeg / 90f);
                _quarterTurnIndex = ((snappedRaw % 4) + 4) % 4;
                _isContinuousOrbitDragging = false;
            }
            _currentOrbitDragPreviewDeg = 0f;
            _targetOrbitDragPreviewDeg = 0f;
            return _quarterTurnIndex;
        }

        public static float ComputeTotalDragOrbitDegrees(float startOrbitDeg, float totalDeltaPx, float screenWidth)
        {
            float pxPer90Deg = Mathf.Max(280f, screenWidth * 0.24f);
            return startOrbitDeg + (totalDeltaPx / pxPer90Deg) * 90f;
        }

        /// <summary>
        /// Sets a bounded elastic drag twist (e.g., +/-16 deg) while pulling RMB before crossing the 90-degree detent threshold.
        /// Springs back cleanly to 0 on release without altering QuarterTurnIndex.
        /// </summary>
        public void SetOrbitDragPreview(float degrees)
        {
            _targetOrbitDragPreviewDeg = Mathf.Clamp(degrees, -16f, 16f);
        }

        public void ResetQuarterTurn(bool instant = false)
        {
            _isContinuousOrbitDragging = false;
            _quarterTurnIndex = 0;
            _targetOrbitDragPreviewDeg = 0f;
            if (instant)
            {
                _currentOrbitOffsetDeg = 0f;
                _orbitVelocityDeg = 0f;
                _currentOrbitDragPreviewDeg = 0f;
            }
        }

        private void OnEnable()
        {
            _lastCameraPosition = transform.position;
            EnsureCameraAndTarget();
            PixelCameraRegistry.Register(_cam, this);
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
            SnapCameraNow();
        }

        void Begin(ScriptableRenderContext context, Camera camera)
        {
            if (camera == _cam) PixelCameraRegistry.SetGlobals(4, 4, 1);
        }

        void End(ScriptableRenderContext context, Camera camera)
        {
            if (camera == _cam) PixelCameraRegistry.SetGlobals(0, 0, 0);
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            PixelCameraRegistry.Unregister(_cam, this);
            PixelCameraRegistry.SetGlobals(0, 0, 0);
            ReleaseRenderTexture();
            if (displayTarget && displayTarget.material == viewportMaterial) displayTarget.material = null;
            CoreUtils.Destroy(viewportMaterial);
            viewportMaterial = null;
        }

        private void LateUpdate()
        {
            EnsureCameraAndTarget();
            SnapCameraNow();
        }

        private void EnsureCameraAndTarget()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            _cam.allowMSAA = false;
            var urpData = _cam.GetUniversalAdditionalCameraData();
            if (urpData != null)
            {
                urpData.renderPostProcessing = false;
                urpData.antialiasing = AntialiasingMode.None;
            }
        }

        private PixelViewport GetViewport(float battleEase)
        {
            Rect rect = displayTarget ? displayTarget.rectTransform.rect : new Rect(0, 0, Screen.width, Screen.height);
            float aspect = rect.height > 0 && rect.width > 0 ? rect.width / rect.height : 16f / 9f;
            int visibleHeight = resolution switch
            {
                PixelResolutionPreset.R1060x596 => 596,
                PixelResolutionPreset.R854x480 => 480,
                PixelResolutionPreset.R800x450 => 450,
                PixelResolutionPreset.R640x360 => 360,
                PixelResolutionPreset.R480x270 => 270,
                PixelResolutionPreset.NativeHD => Mathf.Max(1, Mathf.RoundToInt(rect.height *
                    (displayTarget && displayTarget.canvas ? displayTarget.canvas.scaleFactor : 1f))),
                _ => 596
            };
            // Keep the whole formation above the portraits on smaller presets and narrow viewports.
            float battleZoom = Mathf.Min(PixelGrid.BattleZoom, visibleHeight * WorldUnitsPerPixel
                / (2f * Mathf.Max(4.25f, 5.6f / aspect)));
            return new PixelViewport(visibleHeight, aspect, Mathf.Lerp(exploreZoom, battleZoom, battleEase));
        }

        private void RebuildRenderTexture()
        {
            ReleaseRenderTexture();
            _rtWidth = viewport.Buffer.x;
            _rtHeight = viewport.Buffer.y;
            _cam.aspect = (float)_rtWidth / _rtHeight;
            _cam.orthographicSize = viewport.HalfHeight;

            var desc = new RenderTextureDescriptor(_rtWidth, _rtHeight, RenderTextureFormat.ARGB32, 24)
            {
                msaaSamples = 1,
                useMipMap = false,
                autoGenerateMips = false,
                sRGB = true
            };

            _pixelRT = new RenderTexture(desc)
            {
                hideFlags = HideFlags.DontSave,
                name = $"RT_Chu2uViewport_{_rtWidth}x{_rtHeight}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0
            };
            _pixelRT.Create();
            // Explicitly enforce sampler state after Create() for WebGL2 consistency.
            _pixelRT.filterMode = FilterMode.Bilinear;
            _pixelRT.wrapMode = TextureWrapMode.Clamp;
            _pixelRT.anisoLevel = 0;

            if (_cam != null)
            {
                _cam.targetTexture = _pixelRT;
            }
            if (displayTarget != null)
            {
                displayTarget.texture = _pixelRT;
                displayTarget.uvRect = new Rect(0f, 0f, 1f, 1f);
            }
        }

        private void ReleaseRenderTexture()
        {
            if (_cam != null && _cam.targetTexture == _pixelRT)
            {
                _cam.targetTexture = null;
            }
            if (displayTarget && displayTarget.texture == _pixelRT) displayTarget.texture = null;
            if (_pixelRT != null)
            {
                _pixelRT.Release();
                if (Application.isPlaying) Destroy(_pixelRT);
                else DestroyImmediate(_pixelRT);
                _pixelRT = null;
            }
        }

        /// <summary>
        /// Updates the orthographic exploration pose and blends into the diagonal battle view.
        /// </summary>
        public void SnapCameraNow(bool instant = false)
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam == null) return;
            float targetBlend = _inBattleMode ? 1f : 0f;
            if (instant || !Application.isPlaying)
            {
                _battleBlend = targetBlend;
            }
            else if (!Mathf.Approximately(_battleBlend, targetBlend))
            {
                _battleBlend = Mathf.MoveTowards(_battleBlend, targetBlend, _battleBlendSpeed * Time.deltaTime);
            }
            float ease = _battleBlend * _battleBlend * (3f - 2f * _battleBlend);

            exploreZoom = instant || !Application.isPlaying ? targetZoom
                : Mathf.Lerp(exploreZoom, targetZoom, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            viewport = GetViewport(ease);
            _cam.orthographic = true;
            if (!_pixelRT || _rtWidth != viewport.Buffer.x || _rtHeight != viewport.Buffer.y)
                RebuildRenderTexture();

            // Smooth total-offset RMB drag (rate-limited at 220 deg/s) or gentle 90-degree quarter-turn snap
            float targetOrbitDeg = _quarterTurnIndex * 90f;
            if (instant || !Application.isPlaying)
            {
                _currentOrbitOffsetDeg = _isContinuousOrbitDragging ? _continuousOrbitTargetDeg : targetOrbitDeg;
                _orbitVelocityDeg = 0f;
                _currentOrbitDragPreviewDeg = 0f;
            }
            else if (_isContinuousOrbitDragging)
            {
                _currentOrbitOffsetDeg = Mathf.SmoothDamp(_currentOrbitOffsetDeg, _continuousOrbitTargetDeg, ref _orbitVelocityDeg, 0.10f, 220f, Time.unscaledDeltaTime);
                _currentOrbitDragPreviewDeg = 0f;
            }
            else
            {
                _currentOrbitOffsetDeg = Mathf.SmoothDampAngle(_currentOrbitOffsetDeg, targetOrbitDeg, ref _orbitVelocityDeg, 0.18f, 320f, Time.deltaTime);
                float previewLerp = 1f - Mathf.Exp(-14f * Time.deltaTime);
                _currentOrbitDragPreviewDeg = Mathf.Lerp(_currentOrbitDragPreviewDeg, _targetOrbitDragPreviewDeg, previewLerp);
            }

            float totalOrbitDeg = _currentOrbitOffsetDeg + _currentOrbitDragPreviewDeg;
            Quaternion orbitYawRot = Quaternion.Euler(0f, totalOrbitDeg, 0f);
            Vector3 rotatedOffset = orbitYawRot * followOffset;

            Vector3 exploreWorldPos;
            if (followTarget != null)
            {
                Vector3 targetAnchor = followTarget.position;
                if (!_hasSmoothedAnchor || instant || !Application.isPlaying || followLerpSpeed <= 0f)
                {
                    _smoothedAnchorPos = targetAnchor;
                    _hasSmoothedAnchor = true;
                }
                else
                {
                    float t = 1f - Mathf.Exp(-followLerpSpeed * Time.deltaTime);
                    _smoothedAnchorPos = Vector3.Lerp(_smoothedAnchorPos, targetAnchor, t);
                }
                exploreWorldPos = _smoothedAnchorPos + rotatedOffset;
            }
            else
            {
                exploreWorldPos = _lastCameraPosition;
            }

            Quaternion exploreRot = Quaternion.Euler(fixedEulerAngles.x, fixedEulerAngles.y + totalOrbitDeg, fixedEulerAngles.z);

            Quaternion battleYawRot = Quaternion.Euler(0f, _battleYawDegrees, 0f);
            Vector3 battleCamPos = _battleAnchorWorld + battleYawRot * _battleCameraLocalOffset;
            Vector3 battleLookPos = _battleAnchorWorld + battleYawRot * _battleLookAtLocalOffset;
            Quaternion battleRot = Quaternion.LookRotation((battleLookPos - battleCamPos).normalized, Vector3.up);

            // Reserve the lower part of the viewport for the native party portraits.
            battleCamPos -= battleRot * Vector3.up * 0.68f;
            Vector3 position = Vector3.Lerp(exploreWorldPos, battleCamPos, ease);
            Quaternion axes = Quaternion.Slerp(exploreRot, battleRot, ease);
            _lastCameraPosition = exploreWorldPos;
            Focus = Vector3.Lerp(_smoothedAnchorPos, _battleAnchorWorld, ease);
            deltaPixels = PixelGrid.SetCameraPose(transform, position, axes, FixedGridOrigin, WorldUnitsPerPixel, LowResolution);
            if (!displayTarget) return;
            if (!viewportMaterial)
            {
                var shader = displayShader ? displayShader : Shader.Find("UI/Chu2u_PixelViewportDisplay");
                viewportMaterial = CoreUtils.CreateEngineMaterial(shader);
            }
            displayTarget.material = viewportMaterial;
            displayTarget.texture = _pixelRT;
            PixelGrid.ConfigureDisplay(viewportMaterial, viewport, deltaPixels, LowResolution);
        }
    }
}
