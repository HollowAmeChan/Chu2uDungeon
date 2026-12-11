using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Lightweight, allocation-free, WebGL2-native 12 FPS floating soft-follow attachment controller.
    /// Designed for detached magnetic/sci-fi floating accessories (e.g., Mizuki's floating mechanical bunny ears,
    /// drones, halos, floating charms) parented under HeadPivot or TorsoPivot:
    /// 1. World-space damped spring position lag so the floating piece trails gently behind jumps, dashes, and head nods.
    /// 2. Smooth rotational soft-follow + subtle inertia tilt + asynchronous zero-gravity hover bob.
    /// 3. Floor plane collision & teleport snap protection.
    /// 4. Strictly committed in local space on unified 12 FPS ActorAnimationClock beats (zero 60fps sub-pixel crawl).
    /// </summary>
    [DefaultExecutionOrder(46)]
    public sealed class PixelFloatingFollowNode : MonoBehaviour
    {
        [Header("Soft Position Follow")]
        [Tooltip("Angular natural frequency (rad/s) pulling the floating node toward its parent anchor.")]
        [Range(3f, 30f)] [SerializeField] private float positionStiffness = 13.5f;
        [Tooltip("Dimensionless damping ratio zeta (0.45 = floaty bounce, 0.65 = silky magnetic levitation, 1.0 = critically damped).")]
        [Range(0.15f, 1.5f)] [SerializeField] private float positionDamping = 0.58f;
        [Tooltip("Maximum world-space drift radius (meters) from the ideal anchor during fast dashes or hits.")]
        [Range(0.01f, 0.25f)] [SerializeField] private float maxDriftRadius = 0.068f;

        [Header("Soft Rotation & Inertia Tilt")]
        [Tooltip("Exponential rotation catch-up rate (1/s) toward the parent's animated orientation.")]
        [Range(2f, 30f)] [SerializeField] private float rotationFollowSpeed = 11.0f;
        [Tooltip("Subtle inertia tilt (degrees) driven by horizontal lag displacement.")]
        [Range(0f, 25f)] [SerializeField] private float maxInertiaTiltDeg = 12.0f;
        [Range(0f, 300f)] [SerializeField] private float inertiaTiltGain = 140f;

        [Header("Zero-G Levitation Hover")]
        [Range(0f, 0.06f)] [SerializeField] private float hoverAmplitudeY = 0.015f;
        [Range(0f, 0.04f)] [SerializeField] private float hoverAmplitudeXZ = 0.004f;
        [Range(0.2f, 6f)] [SerializeField] private float hoverSpeed = 2.15f;
        [SerializeField] private float phaseOffset = 0f;

        [Header("Floor Plane Collision & Teleport Safety")]
        [SerializeField] private bool enableFloorCollision = true;
        [SerializeField] private Transform floorReferenceTransform;
        [SerializeField] private float floorPlaneY = 0.02f;
        [Min(0f)] [SerializeField] private float colliderRadius = 0.035f;
        [Min(0.05f)] [SerializeField] private float maxTeleportDistance = 0.85f;

        [Header("12 FPS Pixel Clock")]
        [SerializeField] private bool quantizeTo12Fps = true;
        public ActorAnimationClock clock = new ActorAnimationClock();

        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot = Quaternion.identity;
        private Vector3 _posWS;
        private Vector3 _velWS;
        private Quaternion _rotWS = Quaternion.identity;
        private Vector3 _committedLocalPos;
        private Quaternion _committedLocalRot = Quaternion.identity;
        private float _simTime;
        private int _lastCommittedFrame = int.MinValue;
        private bool _initialized;
        private bool _hasWrittenPose;

        public float PositionStiffness { get => positionStiffness; set => positionStiffness = Mathf.Clamp(value, 3f, 30f); }
        public float PositionDamping { get => positionDamping; set => positionDamping = Mathf.Clamp(value, 0.15f, 1.5f); }
        public float MaxDriftRadius { get => maxDriftRadius; set => maxDriftRadius = Mathf.Clamp(value, 0.01f, 0.25f); }
        public bool QuantizeTo12Fps { get => quantizeTo12Fps; set => quantizeTo12Fps = value; }
        public bool EnableFloorCollision { get => enableFloorCollision; set => enableFloorCollision = value; }
        public Transform FloorReferenceTransform { get => floorReferenceTransform; set => floorReferenceTransform = value; }
        public float FloorPlaneY { get => floorPlaneY; set => floorPlaneY = value; }
        public Vector3 SimulatedWorldPosition => _posWS;

        public void Configure(
            float posStiffness = 13.5f,
            float posDamping = 0.58f,
            float driftRadius = 0.068f,
            float rotFollowSpeed = 11.0f,
            float maxTiltDeg = 12.0f,
            float hoverAmpY = 0.015f,
            float hoverAmpXZ = 0.004f,
            float speed = 2.15f,
            float phase = 0f,
            Transform floorRef = null,
            float floorY = 0.02f,
            float radius = 0.035f)
        {
            positionStiffness = Mathf.Clamp(posStiffness, 3f, 30f);
            positionDamping = Mathf.Clamp(posDamping, 0.15f, 1.5f);
            maxDriftRadius = Mathf.Clamp(driftRadius, 0.01f, 0.25f);
            rotationFollowSpeed = Mathf.Clamp(rotFollowSpeed, 2f, 30f);
            maxInertiaTiltDeg = Mathf.Clamp(maxTiltDeg, 0f, 25f);
            hoverAmplitudeY = Mathf.Clamp(hoverAmpY, 0f, 0.06f);
            hoverAmplitudeXZ = Mathf.Clamp(hoverAmpXZ, 0f, 0.04f);
            hoverSpeed = Mathf.Clamp(speed, 0.2f, 6f);
            phaseOffset = phase;
            if (floorRef != null) floorReferenceTransform = floorRef;
            floorPlaneY = floorY;
            colliderRadius = Mathf.Max(0f, radius);
            enableFloorCollision = true;
            _initialized = false;
            EnsureInitialized();
        }

        public void ResetState()
        {
            if (_initialized)
            {
                transform.localPosition = _baseLocalPos;
                transform.localRotation = _baseLocalRot;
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

        private Transform ResolveDefaultFloorReference()
        {
            if (floorReferenceTransform != null) return floorReferenceTransform;
            var rig = GetComponentInParent<IPixelChibiRig>() as Component;
            return rig != null ? rig.transform : transform.root;
        }

        public float GetFloorWorldY()
        {
            Transform refT = ResolveDefaultFloorReference();
            return (refT != null ? refT.position.y : 0f) + floorPlaneY;
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
            _posWS = transform.position;
            _velWS = Vector3.zero;
            _rotWS = transform.rotation;
            _committedLocalPos = _baseLocalPos;
            _committedLocalRot = _baseLocalRot;
            _simTime = 0f;
            _lastCommittedFrame = int.MinValue;
            _hasWrittenPose = false;
            _initialized = true;
        }

        /// <summary>
        /// Deterministic step callable in both runtime LateUpdate and EditMode unit tests.
        /// </summary>
        public void StepMotion(float dt, float sampleTime)
        {
            EnsureInitialized();
            Transform parent = transform.parent;
            if (parent == null) return;

            float clampedDt = Mathf.Clamp(dt, 0.0001f, 0.05f);
            _simTime += clampedDt;

            // Compute subtle asynchronous magnetic-levitation hover in parent local space
            float t = _simTime * hoverSpeed + phaseOffset;
            Vector3 hoverLocal = new Vector3(
                Mathf.Sin(t * 0.71f + 0.4f) * hoverAmplitudeXZ,
                Mathf.Sin(t) * hoverAmplitudeY + Mathf.Cos(t * 1.63f) * (hoverAmplitudeY * 0.22f),
                Mathf.Cos(t * 0.83f + 1.1f) * hoverAmplitudeXZ);

            Vector3 targetPosWS = parent.TransformPoint(_baseLocalPos + hoverLocal);
            Quaternion targetRotWS = parent.rotation * _baseLocalRot;

            // Teleport guard (battle arena transitions / floor teleports)
            Vector3 toTarget = targetPosWS - _posWS;
            if (toTarget.sqrMagnitude > maxTeleportDistance * maxTeleportDistance)
            {
                _posWS = targetPosWS;
                _velWS = Vector3.zero;
                _rotWS = targetRotWS;
            }
            else
            {
                int substeps = Mathf.Clamp(Mathf.CeilToInt(clampedDt / (1f / 60f)), 1, 4);
                float subDt = clampedDt / substeps;
                float omega = positionStiffness;
                float omegaSq = omega * omega;
                float damp = 2f * positionDamping * omega;
                float minWorldY = enableFloorCollision ? (GetFloorWorldY() + colliderRadius) : float.NegativeInfinity;

                for (int s = 0; s < substeps; s++)
                {
                    Vector3 disp = targetPosWS - _posWS;
                    Vector3 acc = disp * omegaSq - _velWS * damp;
                    _velWS += acc * subDt;
                    _posWS += _velWS * subDt;

                    // Clamp max drift radius around anchor
                    Vector3 drift = _posWS - targetPosWS;
                    float driftSq = drift.sqrMagnitude;
                    float maxR = maxDriftRadius;
                    if (driftSq > maxR * maxR && driftSq > 1e-10f)
                    {
                        Vector3 clampedDrift = drift.normalized * maxR;
                        _posWS = targetPosWS + clampedDrift;
                        // Remove outward radial velocity component
                        float outVel = Vector3.Dot(_velWS, clampedDrift.normalized);
                        if (outVel > 0f) _velWS -= clampedDrift.normalized * outVel;
                    }

                    // Floor collision protection (keeps floating ears cleanly above floor on Defeat / Sleep)
                    if (enableFloorCollision && _posWS.y < minWorldY)
                    {
                        _posWS.y = minWorldY;
                        if (_velWS.y < 0f) _velWS.y = 0f;
                    }
                }

                // Soft rotational catch-up + subtle lag-driven inertia tilt
                float rotAlpha = 1f - Mathf.Exp(-rotationFollowSpeed * clampedDt);
                _rotWS = Quaternion.Slerp(_rotWS, targetRotWS, rotAlpha);
            }

            // Add subtle inertia tilt based on lag vector (clamped for crisp 53 px/m readability)
            Vector3 lagWS = _posWS - targetPosWS;
            Quaternion tiltedRotWS = _rotWS;
            if (maxInertiaTiltDeg > 0.01f && lagWS.sqrMagnitude > 1e-8f)
            {
                Vector3 upRef = parent.up;
                Vector3 tiltAxis = Vector3.Cross(upRef, lagWS);
                if (tiltAxis.sqrMagnitude > 1e-8f)
                {
                    float tiltAngle = Mathf.Clamp(lagWS.magnitude * inertiaTiltGain, 0f, maxInertiaTiltDeg);
                    tiltedRotWS = Quaternion.AngleAxis(tiltAngle, tiltAxis.normalized) * _rotWS;
                }
            }

            Vector3 simLocalPos = parent.InverseTransformPoint(_posWS);
            Quaternion simLocalRot = Quaternion.Inverse(parent.rotation) * tiltedRotWS;

            // Unified 12 FPS Discrete Commit (zero 60fps sub-pixel crawl!)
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

            if (shouldCommit || !_hasWrittenPose)
            {
                _committedLocalPos = simLocalPos;
                _committedLocalRot = simLocalRot;
            }

            transform.localPosition = _committedLocalPos;
            transform.localRotation = _committedLocalRot;
            _hasWrittenPose = true;
        }
    }
}
