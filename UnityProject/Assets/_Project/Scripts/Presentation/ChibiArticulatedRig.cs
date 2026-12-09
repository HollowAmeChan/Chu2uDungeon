using Chu2uDungeon.PixelWorld;
using UnityEngine;

namespace Chu2uDungeon.Presentation
{
    public enum ChibiExpression
    {
        Idle = 0,
        Blink = 1,
        Happy = 2,
        Battle = 3,
        Surprised = 4,
        Hurt = 5,
        Sleepy = 6,
        Smug = 7
    }

    public enum ChibiRigPose
    {
        Idle = 0,
        Walk = 1,
        Happy = 2,
        Battle = 3,
        Hurt = 4
    }

    /// <summary>
    /// Procedural 12 FPS Articulated Chibi Rig Animator strictly honoring Chu2uDungeon's Two-Layer 12 FPS Iron Law:
    /// - Layer 1 (Root locomotion): smooth XZ world translation is driven externally; this component NEVER moves root position!
    /// - Layer 2 (Articulated Joints + FacePlate): Torso, Head, Stick Arms, Stick Legs, and Expression Atlas
    ///   all step in strict lockstep on the unified 12 FPS ActorAnimationClock with crisp quantized angles!
    /// </summary>
    public sealed class ChibiArticulatedRig : MonoBehaviour, IPixelChibiRig
    {
        [Header("Articulated Joint Pivots")]
        [SerializeField] private Transform torsoPivot;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform armLPivot;
        [SerializeField] private Transform armRPivot;
        [SerializeField] private Transform legLPivot;
        [SerializeField] private Transform legRPivot;
        [SerializeField] private Transform tailPivot;

        [Header("Independent Face Expression Plate")]
        [SerializeField] private Renderer facePlateRenderer;

        [Header("Procedural Animation Settings")]
        [SerializeField] private ChibiRigPose defaultPose = ChibiRigPose.Idle;
        [SerializeField] private ChibiExpression baseExpression = ChibiExpression.Idle;
        [SerializeField] private bool autoDetectWalk = true;
        [SerializeField] private bool autoBlink = true;
        [SerializeField] private float phaseOffset = 0f;

        private readonly ActorAnimationClock _clock = new ActorAnimationClock();
        private MaterialPropertyBlock _faceMpb;
        private static readonly int ExprIndexId = Shader.PropertyToID("_ExprIndex");

        private Vector3 _torsoBaseLocalPos;
        private Vector3 _lastWorldPos;
        private bool _initialized;
        private int _lastSampledFrame = int.MinValue;
        private float _walkGraceTimer;
        private ChibiRigPose _activePose;
        private ChibiExpression _currentExpression;
        private ChibiRigPose _showcaseDefaultPose;
        private ChibiExpression _showcaseDefaultExpression;
        private bool _hasShowcaseDefaults;

        public ChibiExpression BaseExpression => baseExpression;
        public ChibiExpression CurrentExpression => _currentExpression;
        public ChibiRigPose ActivePose => _activePose;

        public void SetClockFps(int fps)
        {
            _clock.fps = fps;
            _clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            _lastSampledFrame = int.MinValue;
        }

        public void SetPoseOverride(int poseIndex)
        {
            EnsureShowcaseDefaults();
            SetPose(poseIndex < 0 ? _showcaseDefaultPose : (ChibiRigPose)Mathf.Clamp(poseIndex, 0, 4));
        }

        public void SetExpressionOverride(int exprIndex)
        {
            EnsureShowcaseDefaults();
            SetExpression(exprIndex < 0 ? _showcaseDefaultExpression : (ChibiExpression)Mathf.Clamp(exprIndex, 0, 7));
        }

        public int CycleExpressionIndex() => (int)CycleExpression();

        public void SetShowcaseDefaults(ChibiRigPose pose, ChibiExpression expr, bool detectWalk = false)
        {
            _showcaseDefaultPose = pose;
            _showcaseDefaultExpression = expr;
            _hasShowcaseDefaults = true;
            autoDetectWalk = detectWalk;
            defaultPose = pose;
            baseExpression = expr;
            _activePose = pose;
            _currentExpression = expr;
            _lastSampledFrame = int.MinValue;
            ApplyExpression(expr);
        }

        private void EnsureShowcaseDefaults()
        {
            if (_hasShowcaseDefaults) return;
            _showcaseDefaultPose = defaultPose;
            _showcaseDefaultExpression = baseExpression;
            _hasShowcaseDefaults = true;
        }

        public void Configure(
            Transform torso, Transform head, Transform armL, Transform armR, Transform legL, Transform legR,
            Renderer facePlate, float phase = 0f, Transform tail = null)
        {
            torsoPivot = torso;
            headPivot = head;
            armLPivot = armL;
            armRPivot = armR;
            legLPivot = legL;
            legRPivot = legR;
            tailPivot = tail;
            facePlateRenderer = facePlate;
            phaseOffset = phase;
            _initialized = false;
            _lastSampledFrame = int.MinValue;
            CacheBaseState();
        }

        public void SetExpression(ChibiExpression expr)
        {
            baseExpression = expr;
            ApplyExpression(expr);
        }

        public ChibiExpression CycleExpression()
        {
            var next = (ChibiExpression)(((int)baseExpression + 1) % 8);
            SetExpression(next);
            return next;
        }

        public void SetPose(ChibiRigPose pose)
        {
            defaultPose = pose;
            _activePose = pose;
            _lastSampledFrame = int.MinValue;
        }

        private void Awake()
        {
            CacheBaseState();
        }

        private void OnEnable()
        {
            CacheBaseState();
            _lastSampledFrame = int.MinValue;
            SampleAtTime(Time.time);
        }

        private void CacheBaseState()
        {
            if (_initialized) return;
            if (torsoPivot != null) _torsoBaseLocalPos = torsoPivot.localPosition;
            _lastWorldPos = transform.position;
            _activePose = defaultPose;
            _currentExpression = baseExpression;
            _initialized = true;
            ApplyExpression(baseExpression);
        }

        private void Update()
        {
            SampleAtTime(Time.time);
        }

        public void SampleAtTime(float time)
        {
            if (!_initialized) CacheBaseState();

            if (autoDetectWalk)
            {
                Vector3 curPos = transform.position;
                Vector2 deltaXZ = new Vector2(curPos.x - _lastWorldPos.x, curPos.z - _lastWorldPos.z);
                _lastWorldPos = curPos;
                if (deltaXZ.sqrMagnitude > 0.000015f)
                {
                    _walkGraceTimer = 0.16f;
                }
                else if (_walkGraceTimer > 0f)
                {
                    _walkGraceTimer = Mathf.Max(0f, _walkGraceTimer - Time.deltaTime);
                }
            }

            float dt = _clock.Advance(time);
            int frame = _clock.FrameIndex;
            if (frame == _lastSampledFrame) return;
            _lastSampledFrame = frame;

            // Strict discrete pixel-art keyframe discipline:
            // - All vertical offsets are EXACT integer multiples of 1 world texel (1/40m = 0.025m) -> ZERO sub-pixel crawl!
            // - Head stays rock-steady (0 deg) in Idle/Walk/Battle so eyes & spiky bangs NEVER shimmer!
            const float Texel = 1f / PixelGrid.WorldPixelsPerMeter; // 0.025m = 1 exact pixel!
            int phaseFrames = Mathf.RoundToInt(phaseOffset * Mathf.Max(1, _clock.fps));
            int f = Mathf.Abs(frame + phaseFrames);
            ChibiRigPose pose = (autoDetectWalk && _walkGraceTimer > 0f) ? ChibiRigPose.Walk : defaultPose;
            _activePose = pose;

            float torsoBobY = 0f;
            float torsoPitch = 0f;
            Vector3 headEuler = Vector3.zero;
            Vector3 armLEuler = Vector3.zero;
            Vector3 armREuler = Vector3.zero;
            Vector3 legLEuler = Vector3.zero;
            Vector3 legREuler = Vector3.zero;
            Vector3 tailEuler = Vector3.zero;

            switch (pose)
            {
                case ChibiRigPose.Walk:
                {
                    // Crisp 6-frame hand-stepped pixel march (Contact-L -> Mid-L -> Pass-L -> Contact-R -> Mid-R -> Pass-R)
                    int step = f % 6;
                    switch (step)
                    {
                        case 0: // Contact-L
                            torsoBobY = 0f; torsoPitch = 6f;
                            armLEuler = new Vector3(-28f, 0f, 6f); armREuler = new Vector3( 28f, 0f, -6f);
                            legLEuler = new Vector3( 32f, 0f, 0f); legREuler = new Vector3(-32f, 0f, 0f);
                            tailEuler = new Vector3(4f, 10f, 4f);
                            break;
                        case 1: // Recoil-L (+1 exact pixel)
                            torsoBobY = Texel; torsoPitch = 3f;
                            armLEuler = new Vector3(-14f, 0f, 6f); armREuler = new Vector3( 14f, 0f, -6f);
                            legLEuler = new Vector3( 16f, 0f, 0f); legREuler = new Vector3(-16f, 0f, 0f);
                            tailEuler = new Vector3(2f, 5f, 2f);
                            break;
                        case 2: // Passing-L (+2 exact pixels)
                            torsoBobY = Texel * 2f; torsoPitch = 0f;
                            armLEuler = new Vector3(0f, 0f, 6f); armREuler = new Vector3(0f, 0f, -6f);
                            tailEuler = new Vector3(0f, 0f, 0f);
                            break;
                        case 3: // Contact-R
                            torsoBobY = 0f; torsoPitch = 6f;
                            armLEuler = new Vector3( 28f, 0f, 6f); armREuler = new Vector3(-28f, 0f, -6f);
                            legLEuler = new Vector3(-32f, 0f, 0f); legREuler = new Vector3( 32f, 0f, 0f);
                            tailEuler = new Vector3(4f, -10f, -4f);
                            break;
                        case 4: // Recoil-R (+1 exact pixel)
                            torsoBobY = Texel; torsoPitch = 3f;
                            armLEuler = new Vector3( 14f, 0f, 6f); armREuler = new Vector3(-14f, 0f, -6f);
                            legLEuler = new Vector3(-16f, 0f, 0f); legREuler = new Vector3( 16f, 0f, 0f);
                            tailEuler = new Vector3(2f, -5f, -2f);
                            break;
                        default: // Passing-R (+2 exact pixels)
                            torsoBobY = Texel * 2f; torsoPitch = 0f;
                            armLEuler = new Vector3(0f, 0f, 6f); armREuler = new Vector3(0f, 0f, -6f);
                            tailEuler = new Vector3(0f, 0f, 0f);
                            break;
                    }
                    break;
                }
                case ChibiRigPose.Happy:
                {
                    // Crisp 4-pose discrete cheer jump (holds 2 ticks per pose at 12 FPS = 6 poses/sec)
                    int step = (f / 2) % 4;
                    if (step == 1 || step == 3)
                    {
                        torsoBobY = Texel * 2f;
                        headEuler = new Vector3(0f, 0f, step == 1 ? 6f : -6f);
                        armLEuler = new Vector3(-60f, 0f, 24f);
                        armREuler = new Vector3(-60f, 0f, -24f);
                        legLEuler = new Vector3(step == 1 ? -12f : 12f, 0f, 0f);
                        legREuler = new Vector3(step == 1 ?  12f : -12f, 0f, 0f);
                        tailEuler = new Vector3(8f, step == 1 ? 14f : -14f, step == 1 ? 6f : -6f);
                    }
                    else
                    {
                        torsoBobY = 0f;
                        armLEuler = new Vector3(-36f, 0f, 16f);
                        armREuler = new Vector3(-36f, 0f, -16f);
                        tailEuler = new Vector3(2f, 0f, 0f);
                    }
                    break;
                }
                case ChibiRigPose.Battle:
                {
                    // Crisp 2-pose battle ready stance (holds 4 ticks = 0.33s per pose, exact 1px bob!)
                    int beat = (f / 4) % 2;
                    torsoBobY = beat == 1 ? Texel : 0f;
                    torsoPitch = 6f;
                    armLEuler = new Vector3(beat == 1 ? -18f : -26f, 0f, 12f);
                    armREuler = new Vector3(beat == 1 ? -24f : -32f, 0f, -12f);
                    legLEuler = new Vector3(12f, 0f, 0f);
                    legREuler = new Vector3(-12f, 0f, 0f);
                    tailEuler = new Vector3(6f, beat == 1 ? 10f : -6f, beat == 1 ? 4f : -2f);
                    break;
                }
                case ChibiRigPose.Hurt:
                {
                    torsoPitch = -12f;
                    headEuler = new Vector3(-6f, 0f, 6f);
                    armLEuler = new Vector3(-36f, 0f, 24f);
                    armREuler = new Vector3(-36f, 0f, -24f);
                    tailEuler = new Vector3(-10f, -8f, 0f);
                    break;
                }
                default: // Idle: crisp 2-pose retro JRPG hold (4 ticks = 0.33s per pose, exact 0px / +1px, ZERO head wobble!)
                {
                    int beat = (f / 4) % 2;
                    int tailBeat = (f / 4) % 4;
                    torsoBobY = beat == 1 ? Texel : 0f;
                    armLEuler = new Vector3(beat == 1 ? 6f : 0f, 0f, beat == 1 ? 10f : 6f);
                    armREuler = new Vector3(beat == 1 ? -6f : 0f, 0f, beat == 1 ? -10f : -6f);
                    tailEuler = tailBeat == 1
                        ? new Vector3(3f, 8f, 3f)
                        : (tailBeat == 3 ? new Vector3(-3f, -8f, -3f) : Vector3.zero);
                    break;
                }
            }

            if (torsoPivot != null)
            {
                torsoPivot.localPosition = _torsoBaseLocalPos + new Vector3(0f, torsoBobY, 0f);
                torsoPivot.localRotation = Quaternion.Euler(torsoPitch, 0f, 0f);
            }
            if (headPivot != null) headPivot.localRotation = Quaternion.Euler(headEuler);
            if (armLPivot != null) armLPivot.localRotation = Quaternion.Euler(armLEuler);
            if (armRPivot != null) armRPivot.localRotation = Quaternion.Euler(armREuler);
            if (legLPivot != null) legLPivot.localRotation = Quaternion.Euler(legLEuler);
            if (legRPivot != null) legRPivot.localRotation = Quaternion.Euler(legREuler);
            if (tailPivot != null) tailPivot.localRotation = Quaternion.Euler(tailEuler);

            // Crisp frame-locked eye blink (2 ticks closed every 42 ticks = 3.5s at 12 FPS!)
            ChibiExpression shown = baseExpression;
            if (autoBlink && (baseExpression == ChibiExpression.Idle || baseExpression == ChibiExpression.Battle || baseExpression == ChibiExpression.Smug))
            {
                if ((f % 42) >= 40) shown = ChibiExpression.Blink;
            }
            ApplyExpression(shown);
        }

        private void ApplyExpression(ChibiExpression expr)
        {
            _currentExpression = expr;
            if (facePlateRenderer == null) return;
            if (_faceMpb == null) _faceMpb = new MaterialPropertyBlock();
            _faceMpb.SetFloat(ExprIndexId, (int)expr);
            facePlateRenderer.SetPropertyBlock(_faceMpb);
        }

        private static float Quantize(float angle, float step)
        {
            return Mathf.Round(angle / step) * step;
        }
    }
}
