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
        static readonly float[] ZoomLevels = { 4f, 5.2f, 6.4f, 8f };
        int zoomIndex = 1;
        private PixelResolutionPreset resolution = PixelResolutionPreset.R640x360;
        private int Border => LowResolution ? PixelGrid.Overscan : 0;
        [SerializeField] Shader displayShader;
        Material viewportMaterial;
        Vector2 deltaPixels;
        public Vector2Int VisibleSize { get; private set; }
        public Vector3 FixedGridOrigin => Vector3.zero;
        public Vector3 Focus { get; private set; }
        public float WorldUnitsPerPixel { get; private set; }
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

        // Discrete 45-degree Right-Click Drag Camera Orbit (preserves exact Pitch 34 deg & crisp DRPG grid feel!)
        private int _orbitIndex;
        private float _currentOrbitOffsetDeg;
        private float _orbitVelocityDeg;
        private float _targetOrbitDragPreviewDeg;
        private float _currentOrbitDragPreviewDeg;

        // Blend between the exploration and formation-relative orthographic poses.
        private bool _inBattleMode;
        private float _battleBlend; // 0 = exploration, 1 = battle
        private float _battleBlendSpeed = 2.6f;
        private Vector3 _battleAnchorWorld;
        private float _battleYawDegrees;
        // Pulled cleanly so ALL 4 closer allies + 6x2 active enemies sit well above bottom party bar while Wave 2 ghosts loom deep behind!
        private Vector3 _battleCameraLocalOffset = new Vector3(-6.2f, 7.2f, -10.2f);
        private Vector3 _battleLookAtLocalOffset = new Vector3(0.1f, 0.45f, 1.8f);
        const float BattleHalfHeight = 4.3f;

        public bool InBattleMode => _inBattleMode;
        public float ExploreZoomScale => ZoomLevels[zoomIndex] / 5.2f;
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
                PixelResolutionPreset.R640x360 => PixelResolutionPreset.R854x480,
                PixelResolutionPreset.R854x480 => PixelResolutionPreset.R480x270,
                PixelResolutionPreset.R480x270 => PixelResolutionPreset.NativeHD,
                _ => PixelResolutionPreset.R640x360
            };
        }

        public void AdjustExploreZoom(float scrollDelta)
        {
            if (Mathf.Abs(scrollDelta) < 0.0001f) return;
            zoomIndex = Mathf.Clamp(zoomIndex - (int)Mathf.Sign(scrollDelta), 0, ZoomLevels.Length - 1);
        }

        /// <summary>
        /// Converts a screen-space mouse position into a world-space ray through the DisplayTarget RawImage viewport.
        /// Works identically in both full-screen Battle mode and split-screen Exploration mode across any WebGL canvas DPI.
        /// </summary>
        public bool TryScreenPointToWorldRay(Vector2 screenPos, out Ray worldRay)
        {
            return PixelGrid.TryViewportRay(WorldCamera, displayTarget, screenPos,
                VisibleSize, Border, deltaPixels, out worldRay);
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
        public int OrbitIndex => _orbitIndex;
        public int QuarterTurnIndex => ((_orbitIndex + 1) / 2) % 4;
        public int ScreenQuarterTurns => Mathf.FloorToInt(Mathf.Repeat(ExploreYawDegrees + 45f, 360f) / 90f);

        public void RotateQuarterTurn(int deltaQuarterTurns) => RotateEighthTurn(2 * deltaQuarterTurns);

        public void RotateEighthTurn(int steps)
        {
            if (steps == 0) return;
            _orbitIndex = ((_orbitIndex + steps) % 8 + 8) % 8;
            // Absorb current preview angle into _currentOrbitOffsetDeg so snapping feels seamless with zero recoil!
            _currentOrbitOffsetDeg += _currentOrbitDragPreviewDeg;
            _currentOrbitDragPreviewDeg = 0f;
            _targetOrbitDragPreviewDeg = 0f;
        }

        /// <summary>
        /// Sets a bounded elastic drag twist (e.g., +/-16 deg) while pulling RMB before crossing the 45-degree detent threshold.
        /// Springs back cleanly to 0 on release without altering QuarterTurnIndex.
        /// </summary>
        public void SetOrbitDragPreview(float degrees)
        {
            _targetOrbitDragPreviewDeg = Mathf.Clamp(degrees, -16f, 16f);
        }

        public void ResetQuarterTurn(bool instant = false)
        {
            _orbitIndex = 0;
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

        private void GetDesiredDimensions(out int width, out int height)
        {
            Rect viewport = displayTarget ? displayTarget.rectTransform.rect : new Rect(0, 0, Screen.width, Screen.height);
            float aspect = viewport.height > 0 && viewport.width > 0 ? viewport.width / viewport.height : 16f / 9f;
            int visibleHeight = resolution switch
            {
                PixelResolutionPreset.R854x480 => 480,
                PixelResolutionPreset.R480x270 => 270,
                PixelResolutionPreset.NativeHD => Mathf.Max(1, Mathf.RoundToInt(viewport.height *
                    (displayTarget && displayTarget.canvas ? displayTarget.canvas.scaleFactor : 1f))),
                _ => 360
            };
            int visibleWidth = Mathf.Max(1, Mathf.RoundToInt(visibleHeight * aspect));
            if (resolution == PixelResolutionPreset.R854x480 && Mathf.Approximately(aspect, 16f / 9f))
                visibleWidth = 854;
            VisibleSize = new Vector2Int(visibleWidth, visibleHeight);
            width = VisibleSize.x + 2 * Border;
            height = VisibleSize.y + 2 * Border;
        }

        private void RebuildRenderTexture()
        {
            ReleaseRenderTexture();
            GetDesiredDimensions(out _rtWidth, out _rtHeight);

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
            GetDesiredDimensions(out int desiredW, out int desiredH);
            if (_pixelRT == null || _rtWidth != desiredW || _rtHeight != desiredH)
            {
                RebuildRenderTexture();
            }
            if (_rtHeight <= 0) return;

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

            // Smooth discrete 45-degree camera orbit + elastic drum-pull preview (snaps cleanly to 45° detents!)
            float targetOrbitDeg = _orbitIndex * 45f;
            if (instant || !Application.isPlaying)
            {
                _currentOrbitOffsetDeg = targetOrbitDeg;
                _orbitVelocityDeg = 0f;
                _currentOrbitDragPreviewDeg = 0f;
            }
            else
            {
                _currentOrbitOffsetDeg = Mathf.SmoothDampAngle(_currentOrbitOffsetDeg, targetOrbitDeg, ref _orbitVelocityDeg, 0.14f, 680f, Time.deltaTime);
                float previewLerp = 1f - Mathf.Exp(-18f * Time.deltaTime);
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
            // The far ghost row needs 5.6 world units on either side of the view axis.
            float battleHalf = Mathf.Max(BattleHalfHeight, 5.6f * VisibleSize.y / VisibleSize.x);
            float half = Mathf.Lerp(ZoomLevels[zoomIndex], battleHalf, ease);
            _cam.orthographic = true;
            _cam.aspect = (float)_rtWidth / _rtHeight;
            _cam.orthographicSize = LowResolution ? PixelGrid.ExpandedHeight(half, VisibleSize.y) : half;
            WorldUnitsPerPixel = PixelGrid.Units(half, VisibleSize.y);
            deltaPixels = PixelGrid.SetCameraPose(transform, position, axes, FixedGridOrigin, WorldUnitsPerPixel, LowResolution);
            if (!displayTarget) return;
            if (!viewportMaterial)
            {
                var shader = displayShader ? displayShader : Shader.Find("UI/Chu2u_PixelViewportDisplay");
                viewportMaterial = CoreUtils.CreateEngineMaterial(shader);
            }
            displayTarget.material = viewportMaterial;
            displayTarget.texture = _pixelRT;
            PixelGrid.ConfigureDisplay(viewportMaterial, VisibleSize, Border, deltaPixels, LowResolution);
        }
    }
}
