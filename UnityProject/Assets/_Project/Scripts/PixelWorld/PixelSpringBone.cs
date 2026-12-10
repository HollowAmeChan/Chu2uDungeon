using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Lightweight, allocation-free, WebGL2-native Mass-Spring-Damper secondary motion for pixel-art 3D actors.
    /// Designed for twin-tails, tails, tentacles, ribbons, ears, and capes while strictly honoring
    /// Chu2uDungeon's Two-Layer 12 FPS Discrete Animation Iron Law:
    /// - Physics integrates continuously in framerate-independent substeps (symplectic spring-damper + length constraint + cone clamp).
    /// - Visual bone rotations commit ONLY on unified 12 FPS ActorAnimationClock beats (zero 60fps sub-pixel crawl!).
    /// - Transparently layers over root-only K-frame / procedural animation (key the root bone; the chain trails & damps automatically).
    /// </summary>
    [DefaultExecutionOrder(45)]
    public sealed class PixelSpringBone : MonoBehaviour
    {
        [System.Serializable]
        public struct SphereColliderRef
        {
            public Transform referenceTransform;
            public Vector3 localOffset;
            [Min(0.01f)] public float radius;

            public SphereColliderRef(Transform reference, Vector3 offset, float radius)
            {
                referenceTransform = reference;
                localOffset = offset;
                this.radius = Mathf.Max(0.01f, radius);
            }
        }

        [Header("Chain Setup (Leave empty to simulate this Transform as a 1-bone pendulum)")]
        [SerializeField] private Transform[] bones;
        [SerializeField] private bool autoCollectChildChain = false;
        [SerializeField] private Vector3 tipLocalOffset = new Vector3(0f, -0.45f, 0f);
        [SerializeField] private bool excludeRootFromSimulation = false;

        [Header("Spring-Damper Dynamics")]
        [Tooltip("Restoring spring stiffness (0.35 = soft long hair, 0.55 = lively twin-tail, 0.85 = snappy tail).")]
        [Range(0.05f, 2.5f)] [SerializeField] private float stiffness = 0.50f;
        [Tooltip("Dimensionless damping ratio zeta (0.25 = bouncy anime hair, 0.45 = silky damped, 0.85+ = heavy cloth/tentacle).")]
        [Range(0.05f, 1.5f)] [SerializeField] private float drag = 0.34f;
        [Tooltip("Progressive stiffness taper toward the tip of multi-bone chains (<1 makes tips whip softer).")]
        [Range(0.15f, 1.2f)] [SerializeField] private float tipStiffnessScale = 0.65f;
        [Tooltip("World-space gravity direction.")]
        [SerializeField] private Vector3 gravityDir = Vector3.down;
        [Tooltip("Gravity pull strength in m/s^2 (0 for upright tails/antennas; 1.2~2.5 for hanging twin-tails).")]
        [Range(0f, 12f)] [SerializeField] private float gravityPower = 1.4f;
        [Tooltip("Maximum angular deflection in degrees relative to the animated/authored rest pose.")]
        [Range(0f, 160f)] [SerializeField] private float maxAngleDeg = 28f;

        [Header("Animation Layering & Ambient Breeze")]
        [Tooltip("Preserves and layers spring follow-through on top of K-frame / procedural root animation.")]
        [SerializeField] private bool layerOverAnimation = true;
        [Tooltip("Subtle idle breeze/breathing acceleration (m/s^2) so idle silhouettes feel alive without root movement.")]
        [Range(0f, 4f)] [SerializeField] private float ambientSwayAmplitude = 0.25f;
        [SerializeField] private float ambientSwaySpeed = 2.4f;
        [SerializeField] private Vector3 ambientSwayAxis = new Vector3(1f, 0f, 0.35f);
        [SerializeField] private float ambientPhaseOffset = 0f;
        [Tooltip("Enables multi-harmonic 3D weightless orbital drift (ideal for zero-gravity plush props & floating charms).")]
        [SerializeField] private bool zeroGravityFloat = false;
        [SerializeField] private Vector3 secondarySwayAxis = new Vector3(0.28f, 0.35f, 1f);

        [Header("Simple Sphere Push-Out (Zero PhysX Overhead)")]
        [SerializeField] private SphereColliderRef[] repelColliders;
        [Min(0f)] [SerializeField] private float tipRadius = 0.045f;

        [Header("Floor Plane Collision")]
        [Tooltip("Prevents twin-tails, tails, and ribbons from penetrating the floor when lying down (Defeat / Faint / Sleep).")]
        [SerializeField] private bool enableFloorCollision = true;
        [Tooltip("Reference transform whose Y defines ground level (defaults to the character root Transform).")]
        [SerializeField] private Transform floorReferenceTransform;
        [SerializeField] private float floorPlaneY = 0.02f;

        [Header("Pixel Clock & Teleport Safety")]
        [SerializeField] private bool quantizeTo12Fps = true;
        [Min(0.05f)] [SerializeField] private float maxTeleportDistance = 0.85f;
        public ActorAnimationClock clock = new ActorAnimationClock();

        private struct BoneRuntime
        {
            public Transform bone;
            public Vector3 localTipDir;
            public float boneLength;
            public Quaternion cachedAnimatedLocalRot;
            public Quaternion simLocalRot;
            public Quaternion committedLocalRot;
            public Quaternion lastWrittenLocalRot;
            public Vector3 tipPosWS;
            public Vector3 tipVelWS;
            public Vector3 lastHeadWS;
            public bool hasWrittenPose;
        }

        private BoneRuntime[] _states;
        private bool _initialized;
        private int _lastCommittedFrame = int.MinValue;
        private float _simTime;

        public int BoneCount => _states != null ? _states.Length : 0;
        public float Stiffness { get => stiffness; set => stiffness = Mathf.Clamp(value, 0.05f, 2.5f); }
        public float Drag { get => drag; set => drag = Mathf.Clamp(value, 0.05f, 1.5f); }
        public float GravityPower { get => gravityPower; set => gravityPower = Mathf.Max(0f, value); }
        public bool ZeroGravityFloat { get => zeroGravityFloat; set => zeroGravityFloat = value; }
        public float MaxAngleDeg { get => maxAngleDeg; set => maxAngleDeg = Mathf.Clamp(value, 0f, 160f); }
        public bool QuantizeTo12Fps { get => quantizeTo12Fps; set => quantizeTo12Fps = value; }
        public bool EnableFloorCollision { get => enableFloorCollision; set => enableFloorCollision = value; }
        public Transform FloorReferenceTransform { get => floorReferenceTransform; set => floorReferenceTransform = value; }
        public float FloorPlaneY { get => floorPlaneY; set => floorPlaneY = value; }

        public void ConfigureFloorCollision(bool enabled, Transform reference = null, float planeLocalY = 0.02f)
        {
            enableFloorCollision = enabled;
            if (reference != null) floorReferenceTransform = reference;
            floorPlaneY = planeLocalY;
        }

        public float GetFloorWorldY()
        {
            Transform refT = ResolveDefaultFloorReference();
            return (refT != null ? refT.position.y : 0f) + floorPlaneY;
        }

        private Transform ResolveDefaultFloorReference()
        {
            if (floorReferenceTransform != null) return floorReferenceTransform;
            var rig = GetComponentInParent<IPixelChibiRig>() as Component;
            return rig != null ? rig.transform : transform.root;
        }

        public void ConfigureSingleBone(
            Transform targetBone,
            Vector3 localTip,
            float springStiffness = 0.50f,
            float dampingRatio = 0.34f,
            float gravity = 1.4f,
            float maxConeDeg = 28f,
            SphereColliderRef[] colliders = null,
            float colliderTipRadius = 0.045f,
            float breezeAmplitude = 0.25f,
            float breezePhase = 0f,
            bool floorCollision = true,
            Transform floorRef = null,
            float floorOffsetY = 0.02f,
            float breezeSpeed = 2.4f,
            bool enableZeroGFloat = false)
        {
            bones = targetBone != null ? new[] { targetBone } : new[] { transform };
            autoCollectChildChain = false;
            excludeRootFromSimulation = false;
            tipLocalOffset = localTip.sqrMagnitude > 1e-6f ? localTip : EstimateLocalTipFromMesh(bones[0]);
            stiffness = Mathf.Clamp(springStiffness, 0.05f, 2.5f);
            drag = Mathf.Clamp(dampingRatio, 0.05f, 1.5f);
            gravityPower = Mathf.Max(0f, gravity);
            maxAngleDeg = Mathf.Clamp(maxConeDeg, 0f, 160f);
            repelColliders = colliders;
            tipRadius = Mathf.Max(0f, colliderTipRadius);
            ambientSwayAmplitude = Mathf.Max(0f, breezeAmplitude);
            ambientSwaySpeed = Mathf.Max(0.1f, breezeSpeed);
            ambientPhaseOffset = breezePhase;
            zeroGravityFloat = enableZeroGFloat;
            enableFloorCollision = floorCollision;
            if (floorRef != null) floorReferenceTransform = floorRef;
            floorPlaneY = floorOffsetY;
            _initialized = false;
            EnsureInitialized();
        }

        public void ConfigureChain(
            Transform[] chainBones,
            Vector3 leafLocalTip,
            float springStiffness = 0.50f,
            float dampingRatio = 0.36f,
            float gravity = 1.2f,
            float maxConeDeg = 35f,
            float tipScale = 0.60f,
            bool excludeRoot = false,
            SphereColliderRef[] colliders = null,
            float colliderTipRadius = 0.04f,
            bool floorCollision = true,
            Transform floorRef = null,
            float floorOffsetY = 0.02f,
            float breezeAmplitude = 0.25f,
            float breezePhase = 0f,
            float breezeSpeed = 2.4f,
            bool enableZeroGFloat = false)
        {
            bones = chainBones;
            autoCollectChildChain = false;
            excludeRootFromSimulation = excludeRoot;
            Transform leaf = (chainBones != null && chainBones.Length > 0) ? chainBones[chainBones.Length - 1] : transform;
            tipLocalOffset = leafLocalTip.sqrMagnitude > 1e-6f ? leafLocalTip : EstimateLocalTipFromMesh(leaf);
            stiffness = Mathf.Clamp(springStiffness, 0.05f, 2.5f);
            drag = Mathf.Clamp(dampingRatio, 0.05f, 1.5f);
            tipStiffnessScale = Mathf.Clamp(tipScale, 0.15f, 1.2f);
            gravityPower = Mathf.Max(0f, gravity);
            maxAngleDeg = Mathf.Clamp(maxConeDeg, 0f, 160f);
            repelColliders = colliders;
            tipRadius = Mathf.Max(0f, colliderTipRadius);
            ambientSwayAmplitude = Mathf.Max(0f, breezeAmplitude);
            ambientSwaySpeed = Mathf.Max(0.1f, breezeSpeed);
            ambientPhaseOffset = breezePhase;
            zeroGravityFloat = enableZeroGFloat;
            enableFloorCollision = floorCollision;
            if (floorRef != null) floorReferenceTransform = floorRef;
            floorPlaneY = floorOffsetY;
            _initialized = false;
            EnsureInitialized();
        }

        public void SetClockFps(int fps)
        {
            clock.fps = fps;
            clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            quantizeTo12Fps = fps < 60 && fps > 0;
            _lastCommittedFrame = int.MinValue;
        }

        public void ResetState()
        {
            _initialized = false;
            EnsureInitialized();
        }

        public float GetCurrentSwingAngleDeg(int boneIndex = 0)
        {
            if (!_initialized || _states == null || boneIndex < 0 || boneIndex >= _states.Length)
                return 0f;
            ref readonly var st = ref _states[boneIndex];
            if (st.bone == null) return 0f;
            Quaternion parentRot = st.bone.parent != null ? st.bone.parent.rotation : Quaternion.identity;
            Vector3 restDir = (parentRot * st.cachedAnimatedLocalRot) * st.localTipDir;
            Vector3 curDir = (parentRot * st.committedLocalRot) * st.localTipDir;
            return Vector3.Angle(restDir, curDir);
        }

        public Vector3 GetSimulatedTipWorldPos(int boneIndex = 0)
        {
            if (!_initialized || _states == null || boneIndex < 0 || boneIndex >= _states.Length)
                return transform.position;
            return _states[boneIndex].tipPosWS;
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
            StepSimulation(dt, Time.time);
        }

        private void EnsureInitialized()
        {
            if (_initialized && _states != null && _states.Length > 0) return;

            Transform[] chain = ResolveChain();
            if (chain == null || chain.Length == 0)
            {
                _states = null;
                _initialized = false;
                return;
            }

            _states = new BoneRuntime[chain.Length];
            for (int i = 0; i < chain.Length; i++)
            {
                Transform b = chain[i];
                Vector3 localTip;
                if (i < chain.Length - 1 && chain[i + 1] != null)
                {
                    localTip = b.InverseTransformPoint(chain[i + 1].position);
                    if (localTip.sqrMagnitude < 1e-6f) localTip = Vector3.down * 0.25f;
                }
                else
                {
                    localTip = tipLocalOffset.sqrMagnitude > 1e-6f ? tipLocalOffset : EstimateLocalTipFromMesh(b);
                }

                float len = Mathf.Max(0.02f, localTip.magnitude);
                Vector3 dir = localTip / len;
                Quaternion restLocal = b.localRotation;
                Quaternion parentRot = b.parent != null ? b.parent.rotation : Quaternion.identity;
                Vector3 headWS = b.position;
                Vector3 restDirWS = ((parentRot * restLocal) * dir).normalized;

                _states[i] = new BoneRuntime
                {
                    bone = b,
                    localTipDir = dir,
                    boneLength = len,
                    cachedAnimatedLocalRot = restLocal,
                    simLocalRot = restLocal,
                    committedLocalRot = restLocal,
                    lastWrittenLocalRot = restLocal,
                    tipPosWS = headWS + restDirWS * len,
                    tipVelWS = Vector3.zero,
                    lastHeadWS = headWS,
                    hasWrittenPose = false
                };
            }

            _lastCommittedFrame = int.MinValue;
            _simTime = 0f;
            _initialized = true;
        }

        private Transform[] ResolveChain()
        {
            if (bones != null && bones.Length > 0)
            {
                int valid = 0;
                for (int i = 0; i < bones.Length; i++) if (bones[i] != null) valid++;
                if (valid > 0)
                {
                    if (valid == bones.Length) return bones;
                    var clean = new Transform[valid];
                    int k = 0;
                    for (int i = 0; i < bones.Length; i++) if (bones[i] != null) clean[k++] = bones[i];
                    return clean;
                }
            }

            if (autoCollectChildChain)
            {
                int depth = 1;
                Transform cursor = transform;
                while (cursor.childCount > 0 && depth < 16)
                {
                    Transform next = FindNextBoneChild(cursor);
                    if (next == null) break;
                    cursor = next;
                    depth++;
                }
                var chain = new Transform[depth];
                cursor = transform;
                for (int i = 0; i < depth; i++)
                {
                    chain[i] = cursor;
                    if (i + 1 < depth) cursor = FindNextBoneChild(cursor);
                }
                return chain;
            }

            return new[] { transform };
        }

        private static Transform FindNextBoneChild(Transform parent)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.GetComponent<MeshFilter>() == null) return c;
            }
            return null;
        }

        private static Vector3 EstimateLocalTipFromMesh(Transform bone)
        {
            var mf = bone.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable)
                return new Vector3(0f, -0.40f, 0f);

            Vector3[] verts = mf.sharedMesh.vertices;
            if (verts == null || verts.Length == 0)
                return new Vector3(0f, -0.40f, 0f);

            Matrix4x4 toBone = bone.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            float maxDistSq = 0f;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = toBone.MultiplyPoint3x4(verts[i]);
                float d2 = p.sqrMagnitude;
                if (d2 > maxDistSq) maxDistSq = d2;
            }

            if (maxDistSq < 1e-5f) return new Vector3(0f, -0.40f, 0f);
            float threshSq = maxDistSq * 0.72f;
            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = toBone.MultiplyPoint3x4(verts[i]);
                if (p.sqrMagnitude >= threshSq)
                {
                    sum += p;
                    count++;
                }
            }
            return count > 0 ? (sum / count) : new Vector3(0f, -0.40f, 0f);
        }

        /// <summary>
        /// Advances the spring-damper simulation deterministically by <paramref name="dt"/> seconds
        /// and commits discrete rotations according to <see cref="clock"/> at <paramref name="sampleTime"/>.
        /// Safe to call directly in EditMode unit tests.
        /// </summary>
        public void StepSimulation(float dt, float sampleTime)
        {
            EnsureInitialized();
            if (!_initialized || _states == null || _states.Length == 0) return;

            float clampedDt = Mathf.Clamp(dt, 0.0001f, 0.05f);
            int substeps = Mathf.Clamp(Mathf.CeilToInt(clampedDt / (1f / 60f)), 1, 4);
            float subDt = clampedDt / substeps;

            // Step 1: Restore underlying K-frame / authored rest poses (or capture newly keyed rotations from Animator / ChibiArticulatedRig)
            for (int i = 0; i < _states.Length; i++)
            {
                ref var st = ref _states[i];
                if (st.bone == null) continue;

                if (layerOverAnimation)
                {
                    bool untouchedSinceLastWrite = st.hasWrittenPose &&
                        Mathf.Abs(Quaternion.Dot(st.bone.localRotation, st.lastWrittenLocalRot)) > 0.99998f;
                    if (!untouchedSinceLastWrite)
                    {
                        st.cachedAnimatedLocalRot = st.bone.localRotation;
                    }
                }
                st.bone.localRotation = st.cachedAnimatedLocalRot;
            }

            // Step 2: Teleport impulse guard (shifts particles rigidly when character warps to battle / new floor)
            float maxJumpSq = maxTeleportDistance * maxTeleportDistance;
            for (int i = 0; i < _states.Length; i++)
            {
                ref var st = ref _states[i];
                if (st.bone == null) continue;
                Vector3 headWS = st.bone.position;
                Vector3 deltaHead = headWS - st.lastHeadWS;
                if (deltaHead.sqrMagnitude > maxJumpSq)
                {
                    st.tipPosWS += deltaHead;
                    st.tipVelWS = Vector3.zero;
                }
                st.lastHeadWS = headWS;
            }

            Vector3 gravAccel = gravityDir.sqrMagnitude > 1e-6f
                ? gravityDir.normalized * gravityPower
                : Vector3.zero;
            Vector3 swayAxisNorm = ambientSwayAxis.sqrMagnitude > 1e-6f
                ? ambientSwayAxis.normalized
                : Vector3.right;
            Vector3 secondaryAxisNorm = secondarySwayAxis.sqrMagnitude > 1e-6f
                ? secondarySwayAxis.normalized
                : Vector3.forward;

            // Step 3: Framerate-independent Symplectic Spring-Damper + Exact Length Constraint + Cone Clamp
            for (int step = 0; step < substeps; step++)
            {
                _simTime += subDt;
                for (int i = 0; i < _states.Length; i++)
                {
                    ref var st = ref _states[i];
                    if (st.bone == null) continue;

                    Quaternion parentRotWS = st.bone.parent != null ? st.bone.parent.rotation : Quaternion.identity;
                    Vector3 headWS = st.bone.position;
                    Vector3 restDirWS = ((parentRotWS * st.cachedAnimatedLocalRot) * st.localTipDir).normalized;
                    Vector3 restTipWS = headWS + restDirWS * st.boneLength;

                    if (excludeRootFromSimulation && i == 0)
                    {
                        st.tipPosWS = restTipWS;
                        st.tipVelWS = Vector3.zero;
                        st.simLocalRot = st.cachedAnimatedLocalRot;
                        st.bone.localRotation = st.simLocalRot;
                        continue;
                    }

                    float chainT = _states.Length > 1 ? (float)i / (_states.Length - 1) : 0f;
                    float segStiffness = stiffness * Mathf.Lerp(1f, tipStiffnessScale, chainT);
                    float omega = segStiffness * 24f;
                    float dampingCoeff = Mathf.Max(0.1f, drag * 2f * omega);

                    Vector3 springAccel = (restTipWS - st.tipPosWS) * (omega * omega);
                    Vector3 extAccel = gravAccel;
                    if (ambientSwayAmplitude > 0.0001f)
                    {
                        float wave = Mathf.Sin(_simTime * ambientSwaySpeed + ambientPhaseOffset + i * 0.75f);
                        extAccel += (parentRotWS * swayAxisNorm) * (wave * ambientSwayAmplitude);
                        if (zeroGravityFloat)
                        {
                            float crossWave = Mathf.Cos(_simTime * (ambientSwaySpeed * 0.71f) + ambientPhaseOffset * 1.37f + i * 1.15f);
                            extAccel += (parentRotWS * secondaryAxisNorm) * (crossWave * ambientSwayAmplitude * 0.78f);
                        }
                    }

                    Vector3 prevPos = st.tipPosWS;
                    st.tipVelWS += (springAccel + extAccel) * subDt;
                    st.tipVelWS *= Mathf.Exp(-dampingCoeff * subDt);
                    st.tipPosWS += st.tipVelWS * subDt;

                    // Optional lightweight sphere push-out (keeps twin-tails/tails outside shoulders & torso)
                    if (repelColliders != null)
                    {
                        for (int c = 0; c < repelColliders.Length; c++)
                        {
                            var col = repelColliders[c];
                            if (col.referenceTransform == null || col.radius <= 0f) continue;
                            Vector3 centerWS = col.referenceTransform.TransformPoint(col.localOffset);
                            Vector3 diff = st.tipPosWS - centerWS;
                            float minDist = col.radius + tipRadius;
                            float distSq = diff.sqrMagnitude;
                            if (distSq < minDist * minDist)
                            {
                                Vector3 pushDir = distSq > 1e-8f ? (diff / Mathf.Sqrt(distSq)) : restDirWS;
                                st.tipPosWS = centerWS + pushDir * minDist;
                            }
                        }
                    }

                    // Floor plane collision clamp before exact length constraint (prevents hair/tail clipping floor when prone!)
                    float minTipY = float.NegativeInfinity;
                    if (enableFloorCollision)
                    {
                        minTipY = GetFloorWorldY() + tipRadius;
                        if (st.tipPosWS.y < minTipY)
                        {
                            st.tipPosWS.y = minTipY;
                        }
                    }

                    // Exact length constraint
                    Vector3 fromHead = st.tipPosWS - headWS;
                    Vector3 simDirWS = fromHead.sqrMagnitude > 1e-8f ? fromHead.normalized : restDirWS;

                    // Swing cone clamp relative to restDirWS
                    if (maxAngleDeg < 179.9f)
                    {
                        float angle = Vector3.Angle(restDirWS, simDirWS);
                        if (angle > maxAngleDeg)
                        {
                            Vector3 axis = Vector3.Cross(restDirWS, simDirWS);
                            if (axis.sqrMagnitude < 1e-8f)
                            {
                                axis = Vector3.Cross(restDirWS, Vector3.up);
                                if (axis.sqrMagnitude < 1e-8f) axis = Vector3.right;
                            }
                            simDirWS = (Quaternion.AngleAxis(maxAngleDeg, axis.normalized) * restDirWS).normalized;
                        }
                    }

                    // Spherical-cap floor guarantee after cone clamp so length projection never re-penetrates the floor
                    if (enableFloorCollision)
                    {
                        float minDirY = (minTipY - headWS.y) / st.boneLength;
                        if (minDirY > -0.9999f && simDirWS.y < minDirY)
                        {
                            float clampedDirY = Mathf.Clamp(minDirY, -1f, 0.45f);
                            Vector2 horiz = new Vector2(simDirWS.x, simDirWS.z);
                            float hLen = horiz.magnitude;
                            if (hLen < 1e-4f)
                            {
                                horiz = new Vector2(restDirWS.x, restDirWS.z);
                                hLen = horiz.magnitude;
                                horiz = hLen >= 1e-4f ? (horiz / hLen) : new Vector2(0f, -1f);
                            }
                            else
                            {
                                horiz /= hLen;
                            }
                            float targetHoriz = Mathf.Sqrt(Mathf.Max(0f, 1f - clampedDirY * clampedDirY));
                            simDirWS = new Vector3(horiz.x * targetHoriz, clampedDirY, horiz.y * targetHoriz).normalized;
                        }
                    }

                    st.tipPosWS = headWS + simDirWS * st.boneLength;

                    // Re-project constrained velocity (bounded for unconditional stability)
                    st.tipVelWS = (st.tipPosWS - prevPos) / subDt;
                    float maxSpeed = st.boneLength * 24f;
                    if (st.tipVelWS.sqrMagnitude > maxSpeed * maxSpeed)
                    {
                        st.tipVelWS = st.tipVelWS.normalized * maxSpeed;
                    }

                    Quaternion swingDeltaWS = Quaternion.FromToRotation(restDirWS, simDirWS);
                    Quaternion simWorldRot = swingDeltaWS * (parentRotWS * st.cachedAnimatedLocalRot);
                    st.simLocalRot = Quaternion.Inverse(parentRotWS) * simWorldRot;

                    // Apply temporarily so downstream child bones in a multi-bone chain see exact parent world poses
                    st.bone.localRotation = st.simLocalRot;
                }
            }

            // Step 4: Unified 12 FPS Discrete Commit (zero 60fps sub-pixel shimmer!)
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

            for (int i = 0; i < _states.Length; i++)
            {
                ref var st = ref _states[i];
                if (st.bone == null) continue;
                if (shouldCommit || !st.hasWrittenPose)
                {
                    st.committedLocalRot = st.simLocalRot;
                }
                st.bone.localRotation = st.committedLocalRot;
                st.lastWrittenLocalRot = st.committedLocalRot;
                st.hasWrittenPose = true;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_initialized && _states != null)
            {
                for (int i = 0; i < _states.Length; i++)
                {
                    var st = _states[i];
                    if (st.bone == null) continue;
                    Vector3 headWS = st.bone.position;
                    Quaternion parentRot = st.bone.parent != null ? st.bone.parent.rotation : Quaternion.identity;
                    Vector3 restTip = headWS + ((parentRot * st.cachedAnimatedLocalRot) * st.localTipDir).normalized * st.boneLength;

                    Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.8f);
                    Gizmos.DrawLine(headWS, restTip);
                    Gizmos.color = new Color(0.20f, 0.92f, 1f, 1f);
                    Gizmos.DrawLine(headWS, st.tipPosWS);
                    Gizmos.DrawWireSphere(st.tipPosWS, Mathf.Max(0.015f, tipRadius));
                }
            }
            else
            {
                Transform root = (bones != null && bones.Length > 0 && bones[0] != null) ? bones[0] : transform;
                Vector3 tip = root.TransformPoint(tipLocalOffset.sqrMagnitude > 1e-6f ? tipLocalOffset : new Vector3(0f, -0.4f, 0f));
                Gizmos.color = new Color(0.20f, 0.92f, 1f, 0.9f);
                Gizmos.DrawLine(root.position, tip);
                Gizmos.DrawWireSphere(tip, Mathf.Max(0.015f, tipRadius));
            }

            if (repelColliders != null)
            {
                Gizmos.color = new Color(0.35f, 0.95f, 0.45f, 0.55f);
                for (int c = 0; c < repelColliders.Length; c++)
                {
                    var col = repelColliders[c];
                    if (col.referenceTransform == null || col.radius <= 0f) continue;
                    Gizmos.DrawWireSphere(col.referenceTransform.TransformPoint(col.localOffset), col.radius);
                }
            }
        }
    }
}
