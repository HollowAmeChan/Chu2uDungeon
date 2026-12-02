using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace Chu2uDungeon.Rendering
{
    /// <summary>
    /// Renders the 3D world via an Orthographic camera snapped to a fixed world-origin (0,0,0) pixel grid.
    /// Eliminates pixel swimming / edge shimmering during camera movement while outputting to an independent
    /// high-resolution UI display target (so maps and Chinese text remain razor-sharp).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class FixedOriginPixelCamera : MonoBehaviour
    {
        public enum ResolutionPreset
        {
            Retro320x180,
            Chibi384x216,
            Refined480x270,
            Crisp640x360
        }

        [Header("Pixel Canvas Settings")]
        [SerializeField] private ResolutionPreset preset = ResolutionPreset.Chibi384x216;
        [SerializeField] private float orthoSize = 4.6f;
        [SerializeField] private bool enableSubPixelDisplaySmoothing = true;

        [Header("Follow Target (Logical Unsnapped Anchor)")]
        [SerializeField] private Transform followTarget;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 11.5f, -9.6f);
        [SerializeField] private Vector3 fixedEulerAngles = new Vector3(50f, 0f, 0f);
        [SerializeField] private float followLerpSpeed = 12f;

        [Header("High-Res UI Display Target")]
        [SerializeField] private RawImage displayTarget;

        private Camera _cam;
        private RenderTexture _pixelRT;
        private int _rtWidth;
        private int _rtHeight;
        private Vector3 _unsnappedCameraPosition;
        private Vector2 _subPixelErrorPixels;

        public int PixelWidth => _rtWidth;
        public int PixelHeight => _rtHeight;
        public float UnitsPerPixel => _rtHeight > 0 ? (2f * orthoSize) / _rtHeight : 0.01f;
        public Vector2 SubPixelErrorPixels => _subPixelErrorPixels;
        public ResolutionPreset ActivePreset => preset;
        public bool SubPixelSmoothingEnabled => enableSubPixelDisplaySmoothing;
        public RenderTexture PixelRenderTexture => _pixelRT;

        private Vector3 _smoothedAnchorPos;
        private bool _hasSmoothedAnchor;

        // Seamless Battle Camera Swoop Override (lerps smoothly from 50 deg overhead -> ~28 deg close behind-party DRPG view!)
        private bool _inBattleMode;
        private float _battleBlend; // 0 = Exploration overhead, 1 = Battle close behind-party
        private float _battleBlendSpeed = 2.6f;
        private Vector3 _battleFocusPos;
        private Vector3 _battleOffset = new Vector3(0f, 6.4f, -10.8f);
        private Vector3 _battleEuler = new Vector3(29f, 0f, 0f);
        private float _battleOrthoSize = 3.35f;

        public bool InBattleMode => _inBattleMode;
        public float BattleBlend => _battleBlend;

        public void SetBattleView(bool active, Vector3 arenaCenter, float customOrthoSize = 3.35f, bool instant = false)
        {
            _inBattleMode = active;
            _battleFocusPos = arenaCenter;
            _battleOrthoSize = Mathf.Max(1.8f, customOrthoSize);
            if (instant)
            {
                _battleBlend = active ? 1f : 0f;
                SnapCameraNow(instant: true);
            }
        }

        public void Configure(Transform target, RawImage uiDisplay, ResolutionPreset initialPreset = ResolutionPreset.Chibi384x216, float initialOrthoSize = 4.6f, Vector3? customOffset = null, Vector3? customEuler = null)
        {
            followTarget = target;
            displayTarget = uiDisplay;
            preset = initialPreset;
            orthoSize = initialOrthoSize;
            if (customOffset.HasValue) followOffset = customOffset.Value;
            if (customEuler.HasValue) fixedEulerAngles = customEuler.Value;
            _hasSmoothedAnchor = false;
            EnsureCameraAndTarget();
            SnapCameraNow(instant: true);
        }

        public void SetPreset(ResolutionPreset newPreset)
        {
            if (preset == newPreset && _pixelRT != null) return;
            preset = newPreset;
            RebuildRenderTexture();
            SnapCameraNow();
        }

        public void SetSubPixelSmoothing(bool enabled)
        {
            enableSubPixelDisplaySmoothing = enabled;
            ApplyDisplayUvOffset();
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
            orthoSize = Mathf.Max(1f, orthoSize);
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
            _cam.orthographic = true;
            _cam.orthographicSize = orthoSize;

            var urpData = _cam.GetUniversalAdditionalCameraData();
            if (urpData != null)
            {
                urpData.renderPostProcessing = true;
                urpData.antialiasing = AntialiasingMode.None; // Keep razor-sharp square pixel edges
            }

            GetDesiredDimensions(out int desiredW, out int desiredH);
            if (_pixelRT == null || _rtWidth != desiredW || _rtHeight != desiredH)
            {
                RebuildRenderTexture();
            }
        }

        private void GetDesiredDimensions(out int width, out int height)
        {
            GetPresetDimensions(preset, out int baseW, out int baseH);
            height = baseH;
            if (displayTarget != null)
            {
                Rect r = displayTarget.rectTransform.rect;
                if (r.width > 16f && r.height > 16f)
                {
                    float aspect = r.width / r.height;
                    width = Mathf.Clamp(Mathf.RoundToInt(height * aspect), 120, 1280);
                    return;
                }
            }
            width = baseW;
        }

        private void RebuildRenderTexture()
        {
            ReleaseRenderTexture();
            GetDesiredDimensions(out _rtWidth, out _rtHeight);

            // Pad by +2 px on each side when sub-pixel smoothing is active so UV shift never shows border clamping
            int allocW = _rtWidth + 2;
            int allocH = _rtHeight + 2;

            var desc = new RenderTextureDescriptor(allocW, allocH, RenderTextureFormat.ARGB32, 24)
            {
                msaaSamples = 1,
                useMipMap = false,
                autoGenerateMips = false,
                sRGB = true
            };

            _pixelRT = new RenderTexture(desc)
            {
                name = $"RT_Chu2uPixelCanvas_{_rtWidth}x{_rtHeight}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _pixelRT.Create();

            if (_cam != null)
            {
                _cam.targetTexture = _pixelRT;
            }
            if (displayTarget != null)
            {
                displayTarget.texture = _pixelRT;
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
        /// Snaps camera position onto the world-origin (0,0,0) pixel grid in camera-local Right/Up axes.
        /// </summary>
        public void SnapCameraNow(bool instant = false)
        {
            if (_cam == null || _rtHeight <= 0) return;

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

            Vector3 activeEuler = Vector3.Lerp(fixedEulerAngles, _battleEuler, ease);
            transform.rotation = Quaternion.Euler(activeEuler);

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
                exploreWorldPos = _smoothedAnchorPos + followOffset;
            }
            else
            {
                exploreWorldPos = _unsnappedCameraPosition;
            }

            Vector3 battleWorldPos = _battleFocusPos + _battleOffset;
            Vector3 desiredWorldPos = Vector3.Lerp(exploreWorldPos, battleWorldPos, ease);
            _unsnappedCameraPosition = desiredWorldPos;

            // Total vertical span covers (_rtHeight + 2) allocated pixels so central _rtHeight stays exact
            float activeOrtho = Mathf.Lerp(orthoSize, _battleOrthoSize, ease);
            float allocHeight = _rtHeight + 2f;
            float unitsPerPixel = (2f * activeOrtho) / _rtHeight;
            _cam.orthographicSize = activeOrtho * (allocHeight / _rtHeight);

            Vector3 camRight = transform.right;
            Vector3 camUp = transform.up;
            Vector3 camForward = transform.forward;

            // Project desired world position relative to fixed world origin (0,0,0) onto camera basis
            float projRight = Vector3.Dot(desiredWorldPos, camRight);
            float projUp = Vector3.Dot(desiredWorldPos, camUp);
            float projFwd = Vector3.Dot(desiredWorldPos, camForward);

            float snappedRight = Mathf.Round(projRight / unitsPerPixel) * unitsPerPixel;
            float snappedUp = Mathf.Round(projUp / unitsPerPixel) * unitsPerPixel;

            Vector3 snappedPos = camRight * snappedRight + camUp * snappedUp + camForward * projFwd;
            transform.position = snappedPos;

            // Residual sub-pixel error in pixel units [-0.5, +0.5]
            _subPixelErrorPixels = new Vector2(
                (projRight - snappedRight) / unitsPerPixel,
                (projUp - snappedUp) / unitsPerPixel
            );

            ApplyDisplayUvOffset();
        }

        private void ApplyDisplayUvOffset()
        {
            if (displayTarget == null || _rtWidth <= 0 || _rtHeight <= 0) return;

            float allocW = _rtWidth + 2f;
            float allocH = _rtHeight + 2f;

            // Crop 1-pixel safety border around the RT and shift UV by residual sub-pixel delta
            float offsetX = enableSubPixelDisplaySmoothing ? _subPixelErrorPixels.x : 0f;
            float offsetY = enableSubPixelDisplaySmoothing ? _subPixelErrorPixels.y : 0f;

            float uMin = (1f + offsetX) / allocW;
            float vMin = (1f + offsetY) / allocH;
            float uSize = _rtWidth / allocW;
            float vSize = _rtHeight / allocH;

            displayTarget.uvRect = new Rect(uMin, vMin, uSize, vSize);
        }

        public static void GetPresetDimensions(ResolutionPreset p, out int width, out int height)
        {
            switch (p)
            {
                case ResolutionPreset.Retro320x180:
                    width = 320; height = 180;
                    break;
                case ResolutionPreset.Chibi384x216:
                    width = 384; height = 216;
                    break;
                case ResolutionPreset.Crisp640x360:
                    width = 640; height = 360;
                    break;
                default:
                    width = 480; height = 270;
                    break;
            }
        }
    }
}
