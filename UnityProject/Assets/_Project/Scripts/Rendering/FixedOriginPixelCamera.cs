using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace Chu2uDungeon.Rendering
{
    /// <summary>
    /// Renders exploration and battle through a native-HD perspective viewport.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class FixedOriginPixelCamera : MonoBehaviour
    {
        [Header("Light Oblique Perspective Exploration")]
        [SerializeField] private float explorePerspectiveFov = 34f;
        [SerializeField, Range(0.72f, 2f)] private float _exploreZoomScale = 1f;
        private float _targetExploreZoomScale = 1f;
        private float _exploreZoomVelocity;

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

        // Seamless Battle Camera Swoop Override (Comfortable Oblique -> Wide Diagonal 3/4 Perspective oriented toward enemy wave!)
        private bool _inBattleMode;
        private float _battleBlend; // 0 = exploration, 1 = battle
        private float _battleBlendSpeed = 2.6f;
        private Vector3 _battleAnchorWorld;
        private float _battleYawDegrees;
        // Pulled cleanly so ALL 4 closer allies + 6x2 active enemies sit well above bottom party bar while Wave 2 ghosts loom deep behind!
        private Vector3 _battleCameraLocalOffset = new Vector3(-6.2f, 7.2f, -10.2f);
        private Vector3 _battleLookAtLocalOffset = new Vector3(0.1f, 0.45f, 1.8f);
        private float _battlePerspectiveFov = 42f;

        public bool InBattleMode => _inBattleMode;
        public float ExploreZoomScale => _exploreZoomScale;
        public float BattleBlend => _battleBlend;
        public Camera WorldCamera => _cam != null ? _cam : GetComponent<Camera>();
        public RawImage DisplayTarget => displayTarget;

        public void SetBattleView(bool active, Vector3 arenaAnchorWorld, float customFov = 38f, bool instant = false, float arenaYawDegrees = 0f)
        {
            _inBattleMode = active;
            _battleAnchorWorld = arenaAnchorWorld;
            _battleYawDegrees = arenaYawDegrees;
            _battlePerspectiveFov = Mathf.Clamp(customFov, 24f, 55f);
            if (instant)
            {
                _battleBlend = active ? 1f : 0f;
                SnapCameraNow(instant: true);
            }
        }

        public void AdjustExploreZoom(float scrollDelta)
        {
            if (Mathf.Abs(scrollDelta) < 0.0001f) return;
            // Unity 6 New Input System normalizes WebGL wheel events to small values (~0.1..3 per notch),
            // whereas Desktop platforms report raw +/-120 per notch. Normalize cleanly across both!
            float abs = Mathf.Abs(scrollDelta);
            float notches;
            if (abs >= 20f)
                notches = scrollDelta / 120f;
            else if (abs >= 0.5f)
                notches = Mathf.Clamp(scrollDelta, -2.5f, 2.5f);
            else
                notches = Mathf.Sign(scrollDelta) * Mathf.Max(0.6f, abs * 6f);

            _targetExploreZoomScale = Mathf.Clamp(_targetExploreZoomScale - notches * 0.14f, 0.72f, 2.00f);
        }

        /// <summary>
        /// Converts a screen-space mouse position into a world-space ray through the DisplayTarget RawImage viewport.
        /// Works identically in both full-screen Battle mode and split-screen Exploration mode across any WebGL canvas DPI.
        /// </summary>
        public bool TryScreenPointToWorldRay(Vector2 screenPos, out Ray worldRay)
        {
            worldRay = default;
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam == null || displayTarget == null) return false;

            RectTransform rt = displayTarget.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, null, out Vector2 localPt))
                return false;

            Rect r = rt.rect;
            if (r.width <= 1f || r.height <= 1f) return false;

            float nx = (localPt.x - r.xMin) / r.width;
            float ny = (localPt.y - r.yMin) / r.height;
            if (nx < 0f || nx > 1f || ny < 0f || ny > 1f) return false;

            // Map through the displayed texture rectangle for correct picking in any viewport layout.
            Rect uv = displayTarget.uvRect;
            Vector3 vp = new Vector3(uv.x + nx * uv.width, uv.y + ny * uv.height, 0f);
            worldRay = _cam.ViewportPointToRay(vp);
            return true;
        }

        public void Configure(Transform target, RawImage uiDisplay, Vector3? customOffset = null, Vector3? customEuler = null, float exploreFov = 34f)
        {
            followTarget = target;
            displayTarget = uiDisplay;
            explorePerspectiveFov = Mathf.Clamp(exploreFov, 22f, 52f);
            if (customOffset.HasValue) followOffset = customOffset.Value;
            if (customEuler.HasValue) fixedEulerAngles = customEuler.Value;
            _hasSmoothedAnchor = false;
            EnsureCameraAndTarget();
            SnapCameraNow(instant: true);
        }

        public float ExploreYawDegrees => fixedEulerAngles.y + _currentOrbitOffsetDeg + _currentOrbitDragPreviewDeg;
        public int QuarterTurnIndex => _quarterTurnIndex;

        /// <summary>
        /// Snaps exploration camera orbit by discrete 90-degree increments (+1 spins world CCW like pulling a drum right, -1 CW).
        /// Never allows free-floating awkward angles that break grid navigation!
        /// </summary>
        public void RotateQuarterTurn(int deltaQuarterTurns)
        {
            if (deltaQuarterTurns == 0) return;
            _quarterTurnIndex = ((_quarterTurnIndex + deltaQuarterTurns) % 4 + 4) % 4;
            // Absorb current preview angle into _currentOrbitOffsetDeg so snapping feels seamless with zero recoil!
            _currentOrbitOffsetDeg += _currentOrbitDragPreviewDeg;
            _currentOrbitDragPreviewDeg = 0f;
            _targetOrbitDragPreviewDeg = 0f;
        }

        /// <summary>
        /// Sets a bounded elastic drag twist (e.g., +/-16 deg) while pulling RMB before crossing the 90-degree detent threshold.
        /// Springs back cleanly to 0 on release without altering QuarterTurnIndex.
        /// </summary>
        public void SetOrbitDragPreview(float degrees)
        {
            _targetOrbitDragPreviewDeg = Mathf.Clamp(degrees, -20f, 20f);
        }

        public void ResetQuarterTurn(bool instant = false)
        {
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
            EnsureCameraAndTarget();
            SnapCameraNow();
        }

        private void OnDisable()
        {
            ReleaseRenderTexture();
        }

        private void OnValidate()
        {
            _exploreZoomScale = Mathf.Clamp(_exploreZoomScale, 0.72f, 2f);
            _targetExploreZoomScale = _exploreZoomScale;
            if (isActiveAndEnabled)
            {
                EnsureCameraAndTarget();
                SnapCameraNow();
            }
        }

        private void LateUpdate()
        {
            EnsureCameraAndTarget();
            SnapCameraNow();
        }

        private void EnsureCameraAndTarget()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            _cam.allowMSAA = true;
            var urpData = _cam.GetUniversalAdditionalCameraData();
            if (urpData != null)
            {
                urpData.renderPostProcessing = true;
                urpData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
        }

        private void GetDesiredDimensions(out int width, out int height)
        {
            if (displayTarget != null)
            {
                Rect rect = displayTarget.rectTransform.rect;
                if (rect.width > 16f && rect.height > 16f)
                {
                    height = Mathf.Clamp(Mathf.RoundToInt(rect.height), 480, 900);
                    width = Mathf.Clamp(Mathf.RoundToInt(height * rect.width / rect.height), 480, 1600);
                    return;
                }
            }
            width = 1280;
            height = 720;
        }

        private void RebuildRenderTexture()
        {
            ReleaseRenderTexture();
            GetDesiredDimensions(out _rtWidth, out _rtHeight);

            var desc = new RenderTextureDescriptor(_rtWidth, _rtHeight, RenderTextureFormat.ARGB32, 24)
            {
                msaaSamples = 2,
                useMipMap = false,
                autoGenerateMips = false,
                sRGB = true
            };

            _pixelRT = new RenderTexture(desc)
            {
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
            if (_pixelRT != null)
            {
                _pixelRT.Release();
                if (Application.isPlaying) Destroy(_pixelRT);
                else DestroyImmediate(_pixelRT);
                _pixelRT = null;
            }
        }

        /// <summary>
        /// Updates the perspective exploration pose and blends into the diagonal battle view.
        /// </summary>
        public void SnapCameraNow(bool instant = false)
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam == null) return;
            if (instant || !Application.isPlaying)
            {
                _exploreZoomScale = _targetExploreZoomScale;
                _exploreZoomVelocity = 0f;
            }
            else
            {
                _exploreZoomScale = Mathf.SmoothDamp(_exploreZoomScale, _targetExploreZoomScale, ref _exploreZoomVelocity, 0.16f, Mathf.Infinity, Time.deltaTime);
            }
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

            // Smooth discrete 90-degree camera orbit + elastic drum-pull preview (snaps cleanly to 90° detents!)
            float targetOrbitDeg = _quarterTurnIndex * 90f;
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
            Vector3 rotatedOffset = orbitYawRot * (followOffset * _exploreZoomScale);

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

            _cam.ResetProjectionMatrix();
            _cam.orthographic = false;
            _cam.fieldOfView = Mathf.Lerp(explorePerspectiveFov, _battlePerspectiveFov, ease);
            if (ease <= 0.001f)
            {
                transform.SetPositionAndRotation(exploreWorldPos, exploreRot);
                _lastCameraPosition = exploreWorldPos;
                return;
            }

            // Diagonal 3/4 Perspective Battle Framing rotated to match enemy wave approach direction!
            Quaternion battleYawRot = Quaternion.Euler(0f, _battleYawDegrees, 0f);
            Vector3 battleCamPos = _battleAnchorWorld + battleYawRot * _battleCameraLocalOffset;
            Vector3 battleLookPos = _battleAnchorWorld + battleYawRot * _battleLookAtLocalOffset;
            Quaternion battleRot = Quaternion.LookRotation((battleLookPos - battleCamPos).normalized, Vector3.up);

            transform.position = Vector3.Lerp(exploreWorldPos, battleCamPos, ease);
            transform.rotation = Quaternion.Slerp(exploreRot, battleRot, ease);
            _lastCameraPosition = transform.position;
        }
    }
}
