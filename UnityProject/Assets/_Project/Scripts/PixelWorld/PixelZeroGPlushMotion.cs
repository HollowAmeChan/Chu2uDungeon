using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Lightweight, allocation-free, WebGL2-native zero-gravity plush & soft-body feel simulator.
    /// Designed for Chu2u's giant Cosmic Cat bolster pillow (大宇宙猫抱枕):
    /// 1. Gentle weightless 3D orbital buoyancy hover & soft drift on a float root wrapper.
    /// 2. Velocity/acceleration-driven volume-preserving marshmallow squash & stretch applied ONLY to visual
    ///    mesh leaf nodes (never to PixelSpringBone parent pivots, avoiding transform shear!).
    /// 3. Strictly committed on unified 12 FPS ActorAnimationClock beats (zero 60fps sub-pixel crawl).
    /// </summary>
    [DefaultExecutionOrder(44)]
    public sealed class PixelZeroGPlushMotion : MonoBehaviour
    {
        [Header("Targets")]
        [Tooltip("Optional child pivot that floats weightlessly inside the hand grip (keeps root socket clean).")]
        [SerializeField] private Transform floatRoot;
        [Tooltip("Visual leaf mesh transforms that receive volume-preserving plush squash & stretch (never parent pivots!).")]
        [SerializeField] private Transform[] squishLeafMeshes;

        [Header("Zero-G Weightless Hover")]
        [Range(0f, 0.08f)] [SerializeField] private float hoverAmplitudeY = 0.024f;
        [Range(0f, 0.06f)] [SerializeField] private float hoverAmplitudeXZ = 0.015f;
        [Range(0f, 18f)] [SerializeField] private float hoverTiltDeg = 6.5f;
        [Range(0.2f, 5f)] [SerializeField] private float hoverSpeed = 1.45f;
        [SerializeField] private float phaseOffset = 0.35f;

        [Header("Soft Marshmallow Squash & Stretch")]
        [Tooltip("Gentle idle zero-G breathing puff factor (+/- percentage).")]
        [Range(0f, 0.12f)] [SerializeField] private float idleSquishAmplitude = 0.042f;
        [Tooltip("Impulse sensitivity to hand swing acceleration.")]
        [Range(0f, 0.12f)] [SerializeField] private float accelSquishGain = 0.022f;
        [Range(4f, 40f)] [SerializeField] private float squishStiffness = 14f;
        [Range(0.1f, 2f)] [SerializeField] private float squishDamping = 0.32f;
        [Range(0.02f, 0.24f)] [SerializeField] private float maxSquishDelta = 0.14f;
        [Min(0.05f)] [SerializeField] private float maxTeleportDistance = 0.85f;

        [Header("12 FPS Pixel Clock")]
        [SerializeField] private bool quantizeTo12Fps = true;
        public ActorAnimationClock clock = new ActorAnimationClock();

        private Vector3 _baseFloatLocalPos;
        private Quaternion _baseFloatLocalRot = Quaternion.identity;
        private Vector3[] _baseLeafScales;
        private Vector3 _lastWorldPos;
        private Vector3 _lastWorldVel;
        private float _squishOffset;
        private float _squishVel;
        private float _simTime;
        private int _lastCommittedFrame = int.MinValue;
        private bool _initialized;
        private bool _hasWrittenPose;

        public float CurrentSquishOffset => _squishOffset;
        public float HoverAmplitudeY => hoverAmplitudeY;
        public int SquishLeafCount => squishLeafMeshes != null ? squishLeafMeshes.Length : 0;

        public void Configure(
            Transform floatPivot,
            Transform[] leafMeshes,
            float hoverAmpY = 0.024f,
            float hoverAmpXZ = 0.015f,
            float tiltDeg = 6.5f,
            float speed = 1.45f,
            float idleSquish = 0.042f,
            float accelGain = 0.022f,
            float stiffness = 14f,
            float damping = 0.32f,
            float maxSquish = 0.14f,
            float phase = 0.35f)
        {
            floatRoot = floatPivot;
            squishLeafMeshes = leafMeshes;
            hoverAmplitudeY = Mathf.Clamp(hoverAmpY, 0f, 0.08f);
            hoverAmplitudeXZ = Mathf.Clamp(hoverAmpXZ, 0f, 0.06f);
            hoverTiltDeg = Mathf.Clamp(tiltDeg, 0f, 18f);
            hoverSpeed = Mathf.Clamp(speed, 0.2f, 5f);
            idleSquishAmplitude = Mathf.Clamp(idleSquish, 0f, 0.12f);
            accelSquishGain = Mathf.Clamp(accelGain, 0f, 0.12f);
            squishStiffness = Mathf.Clamp(stiffness, 4f, 40f);
            squishDamping = Mathf.Clamp(damping, 0.1f, 2f);
            maxSquishDelta = Mathf.Clamp(maxSquish, 0.02f, 0.24f);
            phaseOffset = phase;
            _initialized = false;
            EnsureInitialized();
        }

        public void ResetState()
        {
            if (_initialized)
            {
                if (floatRoot != null)
                {
                    floatRoot.localPosition = _baseFloatLocalPos;
                    floatRoot.localRotation = _baseFloatLocalRot;
                }
                if (squishLeafMeshes != null && _baseLeafScales != null)
                {
                    int n = Mathf.Min(squishLeafMeshes.Length, _baseLeafScales.Length);
                    for (int i = 0; i < n; i++)
                    {
                        if (squishLeafMeshes[i] != null) squishLeafMeshes[i].localScale = _baseLeafScales[i];
                    }
                }
            }
            _initialized = false;
            EnsureInitialized();
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            ResetState();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            StepMotion(dt, Time.time);
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            if (floatRoot != null)
            {
                _baseFloatLocalPos = floatRoot.localPosition;
                _baseFloatLocalRot = floatRoot.localRotation;
            }
            if (squishLeafMeshes != null && squishLeafMeshes.Length > 0)
            {
                _baseLeafScales = new Vector3[squishLeafMeshes.Length];
                for (int i = 0; i < squishLeafMeshes.Length; i++)
                {
                    _baseLeafScales[i] = squishLeafMeshes[i] != null ? squishLeafMeshes[i].localScale : Vector3.one;
                }
            }
            else
            {
                _baseLeafScales = System.Array.Empty<Vector3>();
            }

            _lastWorldPos = transform.position;
            _lastWorldVel = Vector3.zero;
            _squishOffset = 0f;
            _squishVel = 0f;
            _simTime = 0f;
            _lastCommittedFrame = int.MinValue;
            _hasWrittenPose = false;
            _initialized = true;
        }

        /// <summary>
        /// Deterministic step usable in both runtime LateUpdate and EditMode unit tests.
        /// </summary>
        public void StepMotion(float dt, float sampleTime)
        {
            EnsureInitialized();
            float clampedDt = Mathf.Clamp(dt, 0.0001f, 0.05f);
            _simTime += clampedDt;

            // Measure hand swing acceleration (projected along pillow's vertical axis for natural plush stretch/squish!)
            Vector3 curPos = transform.position;
            Vector3 delta = curPos - _lastWorldPos;
            float maxJumpSq = maxTeleportDistance * maxTeleportDistance;
            Vector3 curVel = delta.sqrMagnitude > maxJumpSq ? Vector3.zero : (delta / clampedDt);
            Vector3 accel = delta.sqrMagnitude > maxJumpSq ? Vector3.zero : ((curVel - _lastWorldVel) / clampedDt);
            _lastWorldPos = curPos;
            _lastWorldVel = curVel;

            float axialAccel = Vector3.Dot(accel, transform.up);
            float lateralSpeed = Vector3.ProjectOnPlane(curVel, transform.up).magnitude;
            float impulseTarget = Mathf.Clamp(
                axialAccel * accelSquishGain + lateralSpeed * (accelSquishGain * 0.95f),
                -maxSquishDelta,
                maxSquishDelta);

            // Underdamped spring-damper for soft marshmallow rebound!
            float omega = squishStiffness;
            float damp = 2f * squishDamping * omega;
            float springAcc = (impulseTarget - _squishOffset) * (omega * omega) - _squishVel * damp;
            _squishVel += springAcc * clampedDt;
            _squishOffset = Mathf.Clamp(_squishOffset + _squishVel * clampedDt, -maxSquishDelta, maxSquishDelta);

            // Unified 12 FPS commit gate (zero 60fps shimmer!)
            bool shouldCommit = !quantizeTo12Fps || clock.timeMode == PixelTimeMode.Continuous || clock.fps <= 0;
            if (!shouldCommit)
            {
                clock.Advance(sampleTime);
                int frame = clock.FrameIndex;
                if (frame != _lastCommittedFrame)
                {
                    _lastCommittedFrame = frame;
                    shouldCommit = true;
                }
            }

            if (!shouldCommit && _hasWrittenPose) return;
            _hasWrittenPose = true;

            float t = _simTime * hoverSpeed + phaseOffset;
            if (floatRoot != null)
            {
                // Dreamy zero-G multi-harmonic hover & slow buoyant tilt
                float dy = Mathf.Sin(t) * hoverAmplitudeY;
                float dx = Mathf.Cos(t * 0.73f + 0.5f) * hoverAmplitudeXZ;
                float dz = Mathf.Sin(t * 0.59f + 1.2f) * (hoverAmplitudeXZ * 0.85f);
                floatRoot.localPosition = _baseFloatLocalPos + new Vector3(dx, dy, dz);

                float rx = Mathf.Sin(t * 0.67f + 0.4f) * hoverTiltDeg;
                float ry = Mathf.Cos(t * 0.53f + 1.1f) * (hoverTiltDeg * 0.70f);
                float rz = Mathf.Cos(t * 0.81f + 0.2f) * hoverTiltDeg;
                floatRoot.localRotation = _baseFloatLocalRot * Quaternion.Euler(rx, ry, rz);
            }

            if (squishLeafMeshes != null && _baseLeafScales != null)
            {
                int n = Mathf.Min(squishLeafMeshes.Length, _baseLeafScales.Length);
                for (int i = 0; i < n; i++)
                {
                    Transform leaf = squishLeafMeshes[i];
                    if (leaf == null) continue;
                    // Traveling marshmallow puff wave along pillow segments + dynamic acceleration squish!
                    float idleWave = Mathf.Sin(t * 1.18f + i * 0.95f) * idleSquishAmplitude;
                    float s = Mathf.Clamp(_squishOffset + idleWave, -maxSquishDelta, maxSquishDelta);
                    float sy = 1f + s;
                    float sxz = 1f / Mathf.Sqrt(Mathf.Max(0.55f, sy));
                    Vector3 baseS = _baseLeafScales[i];
                    leaf.localScale = new Vector3(baseS.x * sxz, baseS.y * sy, baseS.z * sxz);
                }
            }
        }
    }
}
