using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Independent 12 FPS pixel emotion bubble renderer mounted at EmotionBubbleSocket.
    /// Uses Chu2u/PixelSpriteStripUnlit (transparent, zero DepthNormals) over a 6x8 sprite atlas
    /// so status bubbles (Zzz, DizzyStars, SweatDrop, Exclamation, Heart, LevelUpSparkle, AngerVein, MusicNote)
    /// compose cleanly with any facial expression without combinatoric face-atlas bloat.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class OverheadEmotionBubble : MonoBehaviour
    {
        [SerializeField] private Renderer quadRenderer;
        [SerializeField] private EmotionBubbleType bubbleType = EmotionBubbleType.None;
        [SerializeField] private int columns = 6;
        [SerializeField] private int rows = 8;
        [SerializeField] private float phaseOffset = 0f;
        [SerializeField] private Vector3 baseLocalOffset = Vector3.zero;

        public ActorAnimationClock clock = new ActorAnimationClock();

        private MaterialPropertyBlock _mpb;
        private Camera _cachedWorldCamera;
        private float _accumulatedTime;
        private float _lastSampleTime;
        private float _playbackSpeed = 1f;
        private bool _paused;
        private int _manualFrame = -1;
        private int _lastAppliedFrame = -1;
        private EmotionBubbleType _lastAppliedType = (EmotionBubbleType)(-1);

        private static readonly int FrameIndexId = Shader.PropertyToID("_FrameIndex");
        private static readonly int RowIndexId = Shader.PropertyToID("_RowIndex");
        private static readonly int ColsId = Shader.PropertyToID("_Cols");
        private static readonly int RowsId = Shader.PropertyToID("_Rows");

        public EmotionBubbleType BubbleType => bubbleType;

        public void Configure(Renderer targetRenderer, int cols = 6, int rowCount = 8, float phase = 0f)
        {
            quadRenderer = targetRenderer;
            columns = Mathf.Max(1, cols);
            rows = Mathf.Max(1, rowCount);
            phaseOffset = phase;
            baseLocalOffset = transform.localPosition;
            ApplyState(true);
        }

        public void SetBubble(EmotionBubbleType type)
        {
            if (bubbleType == type) return;
            bubbleType = type;
            ApplyState(true);
        }

        public void SetClockFps(int fps)
        {
            clock.fps = fps;
            clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            ApplyState(true);
        }

        public void SetPlaybackControl(bool paused, float speed, int forcedFrame = -1)
        {
            _paused = paused;
            _playbackSpeed = Mathf.Max(0.05f, speed);
            _manualFrame = forcedFrame;
            ApplyState(true);
        }

        private void Awake()
        {
            baseLocalOffset = transform.localPosition;
            _lastSampleTime = Time.time;
            ApplyState(true);
        }

        private void LateUpdate()
        {
            if (!_paused)
            {
                float dt = Time.deltaTime;
                if (dt > 0f) _accumulatedTime += dt * _playbackSpeed;
            }

            if (bubbleType == EmotionBubbleType.None)
            {
                if (quadRenderer != null && quadRenderer.enabled) quadRenderer.enabled = false;
                return;
            }

            ApplyState(false);
            BillboardToWorldCamera();
        }

        private void ApplyState(bool force)
        {
            if (quadRenderer == null) return;
            bool visible = bubbleType != EmotionBubbleType.None;
            if (quadRenderer.enabled != visible) quadRenderer.enabled = visible;
            if (!visible)
            {
                _lastAppliedType = EmotionBubbleType.None;
                return;
            }

            // Slightly center DizzyStars over head, while floating bubbles sit subtly to upper-right
            if (bubbleType == EmotionBubbleType.DizzyStars || bubbleType == EmotionBubbleType.LevelUpSparkle)
            {
                transform.localPosition = baseLocalOffset;
            }
            else
            {
                transform.localPosition = baseLocalOffset + new Vector3(0.18f, -0.02f, 0f);
            }

            int frame;
            if (_manualFrame >= 0)
            {
                frame = _manualFrame % Mathf.Max(1, columns);
            }
            else
            {
                clock.Advance(_accumulatedTime + phaseOffset);
                int f = clock.FrameIndex >= 0 ? clock.FrameIndex : Mathf.FloorToInt((_accumulatedTime + phaseOffset) * 12f);
                // Step emotion bubble sprites cleanly every 2 ticks (6 poses/sec) on the 12 FPS clock
                frame = Mathf.Abs(f / 2) % Mathf.Max(1, columns);
            }

            if (!force && frame == _lastAppliedFrame && bubbleType == _lastAppliedType) return;
            _lastAppliedFrame = frame;
            _lastAppliedType = bubbleType;

            _mpb ??= new MaterialPropertyBlock();
            quadRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(ColsId, columns);
            _mpb.SetFloat(RowsId, rows);
            _mpb.SetFloat(RowIndexId, (int)bubbleType - 1);
            _mpb.SetFloat(FrameIndexId, frame);
            quadRenderer.SetPropertyBlock(_mpb);
        }

        private void BillboardToWorldCamera()
        {
            Camera cam = ResolveWorldCamera();
            if (cam == null) return;
            Vector3 toCam = cam.transform.position - transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 1e-4f)
            {
                transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }
        }

        private Camera ResolveWorldCamera()
        {
            if (_cachedWorldCamera != null && _cachedWorldCamera.isActiveAndEnabled && _cachedWorldCamera.cullingMask != 0)
                return _cachedWorldCamera;

            var mainCam = Camera.main;
            if (mainCam != null && mainCam.isActiveAndEnabled && mainCam.cullingMask != 0)
            {
                _cachedWorldCamera = mainCam;
                return _cachedWorldCamera;
            }

            var director = FindFirstObjectByType<PixelCameraDirector>();
            if (director != null)
            {
                var c = director.GetComponent<Camera>();
                if (c != null && c.isActiveAndEnabled)
                {
                    _cachedWorldCamera = c;
                    return _cachedWorldCamera;
                }
            }

            foreach (var c in Camera.allCameras)
            {
                if (c != null && c.isActiveAndEnabled && c.cullingMask != 0)
                {
                    _cachedWorldCamera = c;
                    return _cachedWorldCamera;
                }
            }
            return null;
        }
    }
}
