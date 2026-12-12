using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Lightweight, zero-GC, WebGL2-native 12 FPS snappy floating-follow crystal controller
    /// built for Mizuki's Primogem Crystal signature weapon (原石星晶).
    /// 1. Position: follows Mizuki's right-hand socket anchor with responsive, energetic ("snappy")
    ///    world-space damped spring lag + subtle levitation bob + floor & teleport protection.
    /// 2. Rotation: decoupled from wild ArmR joint twists so the 4-pointed cut-crystal stays upright
    ///    and gently tilted toward the 34-degree top-down pixel camera in Front, 3/4, Back, Attack & Cast!
    /// 3. Orbiting Shards: twin sakura-pink & crystal-cyan diamond motes orbit cleanly around the crystal.
    /// 4. Commits strictly on unified 12 FPS ActorAnimationClock beats (zero 60 FPS sub-pixel crawl).
    /// </summary>
    [DefaultExecutionOrder(46)]
    public sealed class PixelFloatingGemMotion : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Transform gemPivot;
        [SerializeField] private Transform[] orbitShards;

        [Header("Snappy Floating Follow (World Space)")]
        [Tooltip("Offset in character root space added to HandRSocket so the crystal floats cleanly outside the sleeve.")]
        [SerializeField] private Vector3 anchorCharacterOffset = new Vector3(0.30f, 0.27f, 0.08f);
        [Tooltip("Responsive spring angular frequency (higher = snappier, tighter follow).")]
        [Range(8f, 45f)] [SerializeField] private float followStiffness = 24f;
        [Tooltip("Damping ratio (0.72-0.85 = snappy follow with crisp settling, minimal mush).")]
        [Range(0.25f, 1.4f)] [SerializeField] private float followDamping = 0.78f;
        [Tooltip("Max trailing distance behind the target anchor during rapid swings or dashes.")]
        [Range(0.05f, 0.55f)] [SerializeField] private float maxDriftRadius = 0.25f;
        [Tooltip("Minimum height above character root floor so bottom crystal tip never clips floor.")]
        [Range(0.05f, 0.60f)] [SerializeField] private float minFloorHeight = 0.26f;
        [Min(0.15f)] [SerializeField] private float maxTeleportDistance = 1.00f;

        [Header("Top-Down Presentation & Shimmer")]
        [Tooltip("Keep upright & gently face the active top-down camera so all 4 crystal quadrants read cleanly from any angle.")]
        [SerializeField] private bool faceTopDownCamera = true;
        [Tooltip("Upward pitch toward the 34-degree top-down camera (negative X tilts front +Z face upward).")]
        [Range(-45f, 15f)] [SerializeField] private float topDownPitchDeg = -26f;
        [Range(0f, 0.08f)] [SerializeField] private float hoverAmplitudeY = 0.020f;
        [Range(0f, 0.05f)] [SerializeField] private float hoverAmplitudeX = 0.007f;
        [Range(0f, 25f)] [SerializeField] private float yawRockDeg = 10f;
        [Range(0f, 15f)] [SerializeField] private float rollRockDeg = 5f;
        [Range(0f, 15f)] [SerializeField] private float pitchRockDeg = 4f;
        [Range(0f, 30f)] [SerializeField] private float velocityTiltGain = 12f;
        [Range(0f, 24f)] [SerializeField] private float maxVelocityTiltDeg = 15f;
        [Range(0.2f, 5f)] [SerializeField] private float hoverSpeed = 1.75f;

        [Header("Orbiting Diamond Motes")]
        [Range(0.08f, 0.50f)] [SerializeField] private float orbitRadius = 0.280f;
        [Range(0f, 0.14f)] [SerializeField] private float orbitVerticalAmp = 0.072f;
        [Range(0.2f, 5f)] [SerializeField] private float orbitSpeed = 1.55f;
        [SerializeField] private float phaseOffset = 0.25f;

        [Header("12 FPS Pixel Clock")]
        [SerializeField] private bool quantizeTo12Fps = true;
        public ActorAnimationClock clock = new ActorAnimationClock();

        private Transform _characterRoot;
        private Camera _cachedCamera;
        private Vector3 _simWorldPos;
        private Vector3 _simWorldVel;
        private Vector3 _lastAnchorWorldPos;
        private float _simTime;
        private int _lastCommittedFrame = int.MinValue;
        private bool _initialized;

        public Transform GemPivot => gemPivot;
        public int OrbitShardCount => orbitShards != null ? orbitShards.Length : 0;
        public float HoverAmplitudeY => hoverAmplitudeY;
        public float FollowStiffness => followStiffness;
        public float MaxDriftRadius => maxDriftRadius;
        public bool FaceTopDownCamera => faceTopDownCamera;
        public Vector3 SimulatedWorldPosition => _simWorldPos;

        public void Configure(
            Transform mainGemPivot,
            Transform[] shards,
            Vector3 charOffset,
            float stiffness = 24f,
            float damping = 0.78f,
            float driftRadius = 0.25f,
            float topDownPitch = -26f,
            bool billboardTopDown = true,
            float hoverAmpY = 0.020f,
            float hoverAmpX = 0.007f,
            float yawRock = 10f,
            float rollRock = 5f,
            float pitchRock = 4f,
            float speed = 1.75f,
            float radius = 0.280f,
            float vertAmp = 0.072f,
            float orbSpeed = 1.55f,
            float phase = 0.25f,
            float minFloorH = 0.26f)
        {
            gemPivot = mainGemPivot;
            orbitShards = shards;
            anchorCharacterOffset = charOffset;
            followStiffness = Mathf.Clamp(stiffness, 8f, 45f);
            followDamping = Mathf.Clamp(damping, 0.25f, 1.4f);
            maxDriftRadius = Mathf.Clamp(driftRadius, 0.05f, 0.55f);
            minFloorHeight = Mathf.Clamp(minFloorH, 0.05f, 0.60f);
            topDownPitchDeg = Mathf.Clamp(topDownPitch, -45f, 15f);
            faceTopDownCamera = billboardTopDown;
            hoverAmplitudeY = Mathf.Clamp(hoverAmpY, 0f, 0.08f);
            hoverAmplitudeX = Mathf.Clamp(hoverAmpX, 0f, 0.05f);
            yawRockDeg = Mathf.Clamp(yawRock, 0f, 25f);
            rollRockDeg = Mathf.Clamp(rollRock, 0f, 15f);
            pitchRockDeg = Mathf.Clamp(pitchRock, 0f, 15f);
            hoverSpeed = Mathf.Clamp(speed, 0.2f, 5f);
            orbitRadius = Mathf.Clamp(radius, 0.08f, 0.50f);
            orbitVerticalAmp = Mathf.Clamp(vertAmp, 0f, 0.14f);
            orbitSpeed = Mathf.Clamp(orbSpeed, 0.2f, 5f);
            phaseOffset = phase;
            _initialized = false;
            EnsureInitialized();
            CommitPose(0f);
        }

        public void ResetState()
        {
            _initialized = false;
            EnsureInitialized();
            CommitPose(0f);
        }

        private void Awake()
        {
            EnsureInitialized();
            CommitPose(0f);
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
            _characterRoot = ResolveCharacterRoot();
            Vector3 target = ComputeTargetAnchorWorld();
            _simWorldPos = target;
            _lastAnchorWorldPos = target;
            _simWorldVel = Vector3.zero;
            _simTime = 0f;
            _lastCommittedFrame = int.MinValue;
            _initialized = true;
        }

        private Transform ResolveCharacterRoot()
        {
            Transform cur = transform.parent;
            Transform root = transform.root;
            while (cur != null)
            {
                if (cur.name.StartsWith("PF_Unit_") || cur.name.StartsWith("Theater_") || cur.GetComponent<PixelPolicyNode>() != null)
                {
                    return cur;
                }
                cur = cur.parent;
            }
            return root != null ? root : transform;
        }

        private Vector3 ComputeTargetAnchorWorld()
        {
            Transform root = _characterRoot != null ? _characterRoot : transform;
            Vector3 anchor;
            if (root != transform)
            {
                anchor = transform.position + root.rotation * anchorCharacterOffset;
                float floorY = root.position.y + minFloorHeight;
                if (anchor.y < floorY) anchor.y = floorY;
            }
            else
            {
                // Isolated weapon preview (not mounted on a character)
                anchor = transform.position;
            }
            return anchor;
        }

        private Quaternion ComputeBaseOrientationWorld()
        {
            Transform root = _characterRoot != null ? _characterRoot : transform;
            if (root == transform)
            {
                // Standalone prefab preview: preserve transform's own facing
                return transform.rotation;
            }

            if (faceTopDownCamera)
            {
                Camera cam = ResolveActivePixelCamera();
                if (cam != null)
                {
                    Vector3 toCam = -cam.transform.forward;
                    toCam.y = 0f;
                    if (toCam.sqrMagnitude > 0.0001f)
                    {
                        Quaternion uprightTowardCam = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                        return uprightTowardCam * Quaternion.Euler(topDownPitchDeg, 0f, 0f);
                    }
                }
            }

            // Clean upright character-aligned fallback (used in headless EditMode tests or when camera is unavailable)
            return root.rotation * Quaternion.Euler(topDownPitchDeg, 12f, 0f);
        }

        private Camera ResolveActivePixelCamera()
        {
            if (_cachedCamera != null && _cachedCamera.isActiveAndEnabled) return _cachedCamera;
            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.isActiveAndEnabled)
            {
                _cachedCamera = mainCam;
                return _cachedCamera;
            }
            var dir = Object.FindFirstObjectByType<PixelCameraDirector>();
            if (dir != null && dir.WorldCamera != null && dir.WorldCamera.isActiveAndEnabled)
            {
                _cachedCamera = dir.WorldCamera;
                return _cachedCamera;
            }
            return null;
        }

        /// <summary>
        /// Deterministic step usable in both runtime LateUpdate and EditMode unit tests.
        /// </summary>
        public void StepMotion(float dt, float sampleTime)
        {
            EnsureInitialized();
            float clampedDt = Mathf.Clamp(dt, 0.0001f, 0.05f);
            _simTime += clampedDt;

            Vector3 targetWorld = ComputeTargetAnchorWorld();
            Vector3 jump = targetWorld - _lastAnchorWorldPos;
            float maxJumpSq = maxTeleportDistance * maxTeleportDistance;
            if (jump.sqrMagnitude > maxJumpSq)
            {
                _simWorldPos = targetWorld;
                _simWorldVel = Vector3.zero;
            }
            else
            {
                // Sub-stepped symplectic spring-damper for unconditional WebGL2 stability & snappy catch-up
                const float maxSubDt = 1f / 60f;
                int steps = Mathf.Max(1, Mathf.CeilToInt(clampedDt / maxSubDt));
                float subDt = clampedDt / steps;
                float omega = followStiffness;
                float k = omega * omega;
                float c = 2f * followDamping * omega;

                for (int s = 0; s < steps; s++)
                {
                    Vector3 disp = targetWorld - _simWorldPos;
                    Vector3 acc = disp * k - _simWorldVel * c;
                    _simWorldVel += acc * subDt;
                    _simWorldPos += _simWorldVel * subDt;
                }

                Vector3 offset = _simWorldPos - targetWorld;
                float offsetSq = offset.sqrMagnitude;
                float maxSq = maxDriftRadius * maxDriftRadius;
                if (offsetSq > maxSq && offsetSq > 1e-8f)
                {
                    _simWorldPos = targetWorld + offset * (maxDriftRadius / Mathf.Sqrt(offsetSq));
                }

                if (_characterRoot != null && _characterRoot != transform)
                {
                    float floorY = _characterRoot.position.y + minFloorHeight;
                    if (_simWorldPos.y < floorY)
                    {
                        _simWorldPos.y = floorY;
                        if (_simWorldVel.y < 0f) _simWorldVel.y = 0f;
                    }
                }
            }
            _lastAnchorWorldPos = targetWorld;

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

            if (shouldCommit)
            {
                CommitPose(_simTime);
            }
        }

        private void CommitPose(float t)
        {
            Quaternion baseRot = ComputeBaseOrientationWorld();
            float hPhase = t * hoverSpeed + phaseOffset;
            float bobY = Mathf.Sin(hPhase) * hoverAmplitudeY;
            float swayX = Mathf.Cos(hPhase * 0.72f) * hoverAmplitudeX;

            Vector3 worldRight = baseRot * Vector3.right;
            Vector3 gemWorldPos = _simWorldPos + Vector3.up * bobY + worldRight * swayX;

            // Subtle crystal shimmer + snappy directional tilt driven by follow velocity
            Vector3 localVel = Quaternion.Inverse(baseRot) * _simWorldVel;
            float velPitch = Mathf.Clamp(localVel.z * velocityTiltGain, -maxVelocityTiltDeg, maxVelocityTiltDeg);
            float velRoll = Mathf.Clamp(-localVel.x * velocityTiltGain, -maxVelocityTiltDeg, maxVelocityTiltDeg);

            float yaw = Mathf.Sin(hPhase * 0.85f) * yawRockDeg;
            float roll = Mathf.Cos(hPhase * 0.65f) * rollRockDeg + velRoll;
            float pitch = Mathf.Sin(hPhase * 1.15f + 0.6f) * pitchRockDeg + velPitch;
            Quaternion gemWorldRot = baseRot * Quaternion.Euler(pitch, yaw, roll);

            if (gemPivot != null)
            {
                gemPivot.SetPositionAndRotation(gemWorldPos, gemWorldRot);
            }

            if (orbitShards == null || orbitShards.Length == 0) return;
            float baseAngle = t * orbitSpeed + phaseOffset;
            float countInv = 1f / orbitShards.Length;
            for (int i = 0; i < orbitShards.Length; i++)
            {
                Transform shard = orbitShards[i];
                if (shard == null) continue;
                float ang = baseAngle + i * (Mathf.PI * 2f * countInv);
                Vector3 localOrbit = new Vector3(
                    Mathf.Cos(ang) * orbitRadius,
                    Mathf.Sin(ang + 0.65f) * orbitVerticalAmp,
                    Mathf.Sin(ang) * (orbitRadius * 0.45f));
                Vector3 shardWorldPos = gemWorldPos + baseRot * localOrbit;
                Quaternion shardWorldRot = baseRot * Quaternion.Euler(
                    Mathf.Sin(ang * 1.5f) * 18f,
                    ang * Mathf.Rad2Deg * 1.25f,
                    Mathf.Cos(ang * 1.2f) * 14f);
                shard.SetPositionAndRotation(shardWorldPos, shardWorldRot);
            }
        }
    }
}
