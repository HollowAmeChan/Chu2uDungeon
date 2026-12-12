using System;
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
        Smug = 7,
        SweatPanic = 8,
        Angry = 9,
        Cry = 10,
        Dizzy = 11,
        DefeatKO = 12,
        ShyBlush = 13,
        Starry = 14,
        Blank = 15,
        Unique0 = 16,
        Unique1 = 17,
        Unique2 = 18,
        Unique3 = 19,
        Unique4 = 20,
        Unique5 = 21,
        Unique6 = 22,
        Unique7 = 23
    }

    public enum ChibiRigPose
    {
        Idle = 0,
        Walk = 1,
        Happy = 2,
        Battle = 3,
        Hurt = 4,
        WeaponShowcase = 5
    }

    /// <summary>
    /// Data-driven 12 FPS Articulated Chibi Rig Animator strictly honoring Chu2uDungeon's Two-Layer 12 FPS Iron Law:
    /// - Layer 1 (Root locomotion): smooth XZ world translation is driven externally; this component NEVER moves root transform.position!
    /// - Layer 2 (Articulated Joints + RigRoot Offset + Dual-Atlas FacePlate + Emotion Bubble + Socket Props/VFX):
    ///   All step in strict lockstep on the unified 12 FPS ActorAnimationClock with integer-texel vertical steps!
    /// </summary>
    public sealed class ChibiArticulatedRig : MonoBehaviour, IPixelTheaterRig
    {
        [Header("Articulated Joint Pivots")]
        [SerializeField] private Transform rigRoot;
        [SerializeField] private Transform torsoPivot;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform armLPivot;
        [SerializeField] private Transform armRPivot;
        [SerializeField] private Transform legLPivot;
        [SerializeField] private Transform legRPivot;
        [SerializeField] private Transform tailPivot;
        [SerializeField] private Transform wingLPivot;
        [SerializeField] private Transform wingRPivot;

        [Header("Independent Face Expression Plate (Dual Atlas 0..23)")]
        [SerializeField] private Renderer facePlateRenderer;

        [Header("Animation Library & Character Overrides")]
        [SerializeField] private string characterId = "Chibi";
        [SerializeField] private ChibiAnimLibrary animLibrary;
        [SerializeField] private ChibiAnimOverrideSet animOverrides;

        [Header("Sockets, Props & 12 FPS VFX")]
        [SerializeField] private Transform rightHandSocket;
        [SerializeField] private Transform leftHandSocket;
        [SerializeField] private Transform overheadItemSocket;
        [SerializeField] private Transform emotionBubbleSocket;
        [SerializeField] private GameObject rightHandPropRoot;
        [SerializeField] private GameObject leftHandPropRoot;
        [SerializeField] private GameObject overheadItemPropRoot;
        [SerializeField] private GameObject backSheathedHiltRoot;
        [SerializeField] private OverheadEmotionBubble emotionBubble;
        [SerializeField] private PixelVfxStripPlayer slashVfxPlayer;
        [SerializeField] private PixelVfxStripPlayer actionVfxPlayer;
        [SerializeField] private Transform groundVfxAnchor;
        [SerializeField] private PixelVfxStripPlayer groundVfxPlayer;
        [SerializeField] private PixelVfxStripPlayer auraVfxPlayer;
        [SerializeField] private PixelVfxStripPlayer guardBarrierPlayer;

        [Header("Signature Weapon Profile (Phase 2 Catalog & Runtime Hot-Swap)")]
        [SerializeField] private string equippedRightWeaponId = "";
        [SerializeField] private string equippedLeftWeaponId = "";
        [SerializeField] private Color weaponSlashTint = Color.white;
        [SerializeField] private string weaponSfxTag = "";
        [SerializeField] private bool showRightWeaponDuringVictory = false;

        [Header("Procedural & Legacy Compatibility Settings")]
        [SerializeField] private ChibiRigPose defaultPose = ChibiRigPose.Idle;
        [SerializeField] private ChibiExpression baseExpression = ChibiExpression.Idle;
        [SerializeField] private bool autoDetectWalk = true;
        [SerializeField] private bool autoBlink = true;
        [SerializeField] private float phaseOffset = 0f;

        private readonly ActorAnimationClock _clock = new ActorAnimationClock();
        private MaterialPropertyBlock _faceMpb;
        private static readonly int ExprIndexId = Shader.PropertyToID("_ExprIndex");

        private Vector3 _rigRootBaseLocalPos;
        private Vector3 _rigRootBaseLocalScale = Vector3.one;
        private Vector3 _bubbleBaseLocalScale = Vector3.one;
        private Vector3 _torsoBaseLocalPos;
        private Vector3 _headBaseLocalPos;
        private Vector3 _groundAnchorBaseLocalPos;
        private Vector3 _lastWorldPos;
        private bool _initialized;
        private int _lastSampledFrame = int.MinValue;
        private float _walkGraceTimer;

        private ChibiRigPose _activePose;
        private ChibiExpression _currentExpression;
        private ChibiRigPose _showcaseDefaultPose;
        private ChibiExpression _showcaseDefaultExpression;
        private bool _hasShowcaseDefaults;

        private ChibiAnimId _activeAnimId = ChibiAnimId.Idle;
        private ChibiAnimId _defaultAnimId = ChibiAnimId.Idle;
        private bool _hasExplicitAnim;
        private bool _forceLoop;
        private bool _isPaused;
        private float _playbackSpeed = 1f;
        private float _scaledTime;
        private int _localTickCounter;
        private int _lastResolvedFrameIndex;
        private int _lastResolvedTotalFrames = 1;
        private int _lastFiredEventTick = int.MinValue;
        private int _manualExprOverride = -1;
        private int _manualBubbleOverride = -1;
        private bool _forceRightProp;
        private bool _forceLeftProp;
        private bool _forceOverheadItem;
        private bool _forceSlashVfx;
        private EmotionBubbleType _activeEmotionBubble = EmotionBubbleType.None;
        private SkillCastTargetSide _castTargetSide = SkillCastTargetSide.AllyBuffBlue;
        private ChibiAdditiveOverlay _additiveOverlay = ChibiAdditiveOverlay.None;
        private int _overlayTickCounter;

        public event Action<ChibiAnimId, string> OnAnimEvent;

        public ChibiExpression BaseExpression => baseExpression;
        public ChibiExpression CurrentExpression => _currentExpression;
        public ChibiRigPose ActivePose => _activePose;

        // IPixelTheaterRig properties
        public string CharacterId => characterId;
        public int ActiveAnimId => (int)_activeAnimId;
        public int CurrentAnimFrame => _lastResolvedFrameIndex;
        public int CurrentAnimFrameCount => _lastResolvedTotalFrames;
        public bool IsPlaybackPaused => _isPaused;
        public float PlaybackSpeed => _playbackSpeed;
        public bool LoopPlayback => _forceLoop;
        public int ActiveExpressionIndex => (int)_currentExpression;
        public EmotionBubbleType ActiveEmotionBubble => _activeEmotionBubble;
        public SkillCastTargetSide CastTargetSide => _castTargetSide;
        public int ActiveAdditiveOverlay => (int)_additiveOverlay;
        public string EquippedRightWeaponId => equippedRightWeaponId;
        public string EquippedLeftWeaponId => equippedLeftWeaponId;
        public Color WeaponSlashTint => weaponSlashTint;
        public string WeaponSfxTag => weaponSfxTag;
        public GameObject RightHandPropRoot => rightHandPropRoot;
        public GameObject LeftHandPropRoot => leftHandPropRoot;
        public PixelVfxStripPlayer GuardBarrierPlayer => guardBarrierPlayer;

        public void SetClockFps(int fps)
        {
            _clock.fps = fps;
            _clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            _lastSampledFrame = int.MinValue;
            if (emotionBubble != null) emotionBubble.SetClockFps(fps);
        }

        public void SetPoseOverride(int poseIndex)
        {
            EnsureShowcaseDefaults();
            if (poseIndex < 0)
            {
                _hasExplicitAnim = false;
                SetPose(_showcaseDefaultPose);
            }
            else
            {
                SetPose((ChibiRigPose)Mathf.Clamp(poseIndex, 0, 5));
            }
        }

        public void SetExpressionOverride(int exprIndex)
        {
            EnsureShowcaseDefaults();
            if (exprIndex < 0)
            {
                _manualExprOverride = -1;
                SetExpression(_showcaseDefaultExpression);
            }
            else
            {
                int clamped = Mathf.Clamp(exprIndex, 0, 23);
                _manualExprOverride = clamped;
                baseExpression = (ChibiExpression)clamped;
                ApplyExpression(clamped);
            }
        }

        public int CycleExpressionIndex() => (int)CycleExpression();

        public void PlayAnimById(int animId, bool loop)
        {
            int maxId = Mathf.Max(0, PixelTheaterCatalog.AnimNames.Length - 1);
            var id = (ChibiAnimId)Mathf.Clamp(animId, 0, maxId);
            PlayAnim(id, loopOverride: loop);
        }

        public void SetLoopMode(bool loop)
        {
            _forceLoop = loop;
            _lastSampledFrame = int.MinValue;
        }

        public void SetPlaybackPaused(bool paused)
        {
            _isPaused = paused;
            if (emotionBubble != null) emotionBubble.SetPlaybackControl(_isPaused, _playbackSpeed);
        }

        public void SetPlaybackSpeed(float speed)
        {
            _playbackSpeed = Mathf.Clamp(speed, 0.05f, 4f);
            if (emotionBubble != null) emotionBubble.SetPlaybackControl(_isPaused, _playbackSpeed);
        }

        public void StepSingleFrame(int delta)
        {
            if (!_initialized) CacheBaseState();
            _isPaused = true;
            var clip = ResolveActiveClip(_activeAnimId);
            int total = Mathf.Max(1, clip != null ? clip.TotalTicks : 1);
            int next = _localTickCounter + delta;
            if (next < 0) next = ((next % total) + total) % total;
            else next %= total;
            _localTickCounter = next;
            if (_additiveOverlay != ChibiAdditiveOverlay.None)
            {
                _overlayTickCounter = ((_overlayTickCounter + delta) % 12 + 12) % 12;
            }
            EvaluateClipAtTick(_activeAnimId, _localTickCounter, forceLoop: true, emitEvents: true);
            if (emotionBubble != null)
            {
                emotionBubble.SetPlaybackControl(true, _playbackSpeed, _localTickCounter);
            }
        }

        public void SetEmotionBubbleOverride(int bubbleId)
        {
            _manualBubbleOverride = bubbleId < 0 ? -1 : Mathf.Clamp(bubbleId, 0, 8);
            EvaluateClipAtTick(_activeAnimId, _localTickCounter, forceLoop: _forceLoop, emitEvents: false);
        }

        public void SetPropLoadoutOverride(bool showRightHandProp, bool showLeftHandProp, bool showOverheadItem, bool forceSlashFx)
        {
            _forceRightProp = showRightHandProp;
            _forceLeftProp = showLeftHandProp;
            _forceOverheadItem = showOverheadItem;
            _forceSlashVfx = forceSlashFx;
            EvaluateClipAtTick(_activeAnimId, _localTickCounter, forceLoop: _forceLoop, emitEvents: false);
        }

        public void SetSkillCastTargetSide(SkillCastTargetSide side)
        {
            _castTargetSide = side;
            EvaluateClipAtTick(_activeAnimId, _lastResolvedFrameIndex, forceLoop: _forceLoop, emitEvents: false);
        }

        public void SetAdditiveOverlay(int overlayId)
        {
            SetAdditiveOverlay((ChibiAdditiveOverlay)Mathf.Clamp(overlayId, 0, 1));
        }

        public void SetAdditiveOverlay(ChibiAdditiveOverlay overlay)
        {
            if (!_initialized) CacheBaseState();
            bool changed = _additiveOverlay != overlay;
            _additiveOverlay = overlay;
            if (changed) _overlayTickCounter = 0;
            EvaluateClipAtTick(_activeAnimId, _lastResolvedFrameIndex, forceLoop: _forceLoop, emitEvents: false);
        }

        public string[] GetUniqueExpressionLabels()
        {
            if (animOverrides != null && animOverrides.uniqueExpressionLabels != null && animOverrides.uniqueExpressionLabels.Length == 8)
                return animOverrides.uniqueExpressionLabels;
            return new[] { "16 特化1", "17 特化2", "18 特化3", "19 特化4", "20 特化5", "21 特化6", "22 特化7", "23 特化8" };
        }

        public void SetShowcaseDefaults(ChibiRigPose pose, ChibiExpression expr, bool detectWalk = false)
        {
            _showcaseDefaultPose = pose;
            _showcaseDefaultExpression = expr;
            _hasShowcaseDefaults = true;
            autoDetectWalk = detectWalk;
            defaultPose = pose;
            baseExpression = expr;
            _activePose = pose;
            _defaultAnimId = PoseToAnimId(pose);
            _activeAnimId = _defaultAnimId;
            _hasExplicitAnim = false;
            _forceLoop = true;
            _manualExprOverride = -1;
            _currentExpression = expr;
            _lastSampledFrame = int.MinValue;
            ApplyExpression((int)expr);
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

        public void ConfigureSocketsAndTheater(
            string charId,
            Transform rootForOffsets,
            ChibiAnimLibrary library,
            ChibiAnimOverrideSet overrides,
            Transform handRSocket,
            Transform handLSocket,
            Transform overheadSocket,
            Transform bubbleSocket,
            GameObject handRProp,
            GameObject handLProp,
            GameObject overheadProp,
            OverheadEmotionBubble bubble,
            PixelVfxStripPlayer slashPlayer,
            PixelVfxStripPlayer actionPlayer)
        {
            characterId = charId;
            rigRoot = rootForOffsets;
            animLibrary = library;
            animOverrides = overrides;
            rightHandSocket = handRSocket;
            leftHandSocket = handLSocket;
            overheadItemSocket = overheadSocket;
            emotionBubbleSocket = bubbleSocket;
            rightHandPropRoot = handRProp;
            leftHandPropRoot = handLProp;
            overheadItemPropRoot = overheadProp;
            emotionBubble = bubble;
            slashVfxPlayer = slashPlayer;
            actionVfxPlayer = actionPlayer;
            _initialized = false;
            CacheBaseState();
        }

        public void ConfigureBackSheathedHilt(GameObject sheathedHilt)
        {
            backSheathedHiltRoot = sheathedHilt;
        }

        public void ConfigureWings(Transform wingL, Transform wingR)
        {
            wingLPivot = wingL;
            wingRPivot = wingR;
        }

        public void ConfigureWeaponProfile(
            string rightWeaponId,
            string leftWeaponId,
            Color slashTint,
            string sfxTag,
            bool showDuringVictory)
        {
            equippedRightWeaponId = rightWeaponId ?? "";
            equippedLeftWeaponId = leftWeaponId ?? "";
            weaponSlashTint = slashTint;
            weaponSfxTag = sfxTag ?? "";
            showRightWeaponDuringVictory = showDuringVictory;
        }

        /// <summary>
        /// Runtime Phase 2 weapon hot-swap: mounts a WeaponDefinition (Prefab with PixelSpringBone chains or fallback Mesh)
        /// into HandRSocket / HandLSocket, binds all weapon spring-bone floor collision references to this character root,
        /// and updates per-weapon slash VFX tint & SFX tag cleanly.
        /// </summary>
        public GameObject EquipWeapon(WeaponDefinition def, Transform floorRefOverride = null)
        {
            if (def == null) return null;
            bool isRight = def.slot == WeaponEquipSlot.RightHand;
            Transform socket = isRight ? rightHandSocket : leftHandSocket;
            if (socket == null) return null;

            GameObject oldProp = isRight ? rightHandPropRoot : leftHandPropRoot;
            bool wasActive = oldProp != null && oldProp.activeSelf;
            if (oldProp != null)
            {
                if (Application.isPlaying) Destroy(oldProp);
                else DestroyImmediate(oldProp);
            }

            GameObject spawned;
            if (def.weaponPrefab != null)
            {
                spawned = Instantiate(def.weaponPrefab, socket, false);
                spawned.name = isRight ? $"Prop_HandR_{def.weaponId}" : $"Prop_HandL_{def.weaponId}";
            }
            else
            {
                spawned = new GameObject(isRight ? $"Prop_HandR_{def.weaponId}" : $"Prop_HandL_{def.weaponId}");
                spawned.transform.SetParent(socket, false);
                if (def.fallbackMesh != null)
                {
                    var mf = spawned.AddComponent<MeshFilter>();
                    mf.sharedMesh = def.fallbackMesh;
                    var mr = spawned.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = def.fallbackMaterial;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }
            }

            spawned.transform.localPosition = def.localPositionOffset;
            spawned.transform.localRotation = Quaternion.Euler(def.localEulerOffset);
            spawned.transform.localScale = def.localScale == Vector3.zero ? Vector3.one : def.localScale;

            Transform floorRef = floorRefOverride != null ? floorRefOverride : transform;
            var springs = spawned.GetComponentsInChildren<PixelSpringBone>(true);
            for (int i = 0; i < springs.Length; i++)
            {
                if (springs[i] != null)
                {
                    springs[i].ConfigureFloorCollision(true, floorRef, springs[i].FloorPlaneY);
                    springs[i].ResetState();
                }
            }
            var plushes = spawned.GetComponentsInChildren<PixelZeroGPlushMotion>(true);
            for (int i = 0; i < plushes.Length; i++)
            {
                if (plushes[i] != null) plushes[i].ResetState();
            }
            var gems = spawned.GetComponentsInChildren<PixelFloatingGemMotion>(true);
            for (int i = 0; i < gems.Length; i++)
            {
                if (gems[i] != null) gems[i].ResetState();
            }

            spawned.SetActive(wasActive);
            if (isRight)
            {
                rightHandPropRoot = spawned;
                equippedRightWeaponId = def.weaponId ?? "";
                weaponSlashTint = def.slashTintColor;
                weaponSfxTag = def.sfxTag ?? "";
                showRightWeaponDuringVictory = def.showDuringVictory;
            }
            else
            {
                leftHandPropRoot = spawned;
                equippedLeftWeaponId = def.weaponId ?? "";
                if (string.IsNullOrEmpty(equippedRightWeaponId))
                {
                    weaponSlashTint = def.slashTintColor;
                    weaponSfxTag = def.sfxTag ?? "";
                    showRightWeaponDuringVictory = def.showDuringVictory;
                }
            }
            return spawned;
        }

        public void ConfigureGroundAndAuraVfx(
            Transform groundAnchor,
            PixelVfxStripPlayer groundPlayer,
            PixelVfxStripPlayer auraPlayer,
            PixelVfxStripPlayer guardPlayer = null)
        {
            groundVfxAnchor = groundAnchor;
            groundVfxPlayer = groundPlayer;
            auraVfxPlayer = auraPlayer;
            if (guardPlayer != null) guardBarrierPlayer = guardPlayer;
            if (groundVfxAnchor != null) _groundAnchorBaseLocalPos = groundVfxAnchor.localPosition;
        }

        public void SetAnimLibrary(ChibiAnimLibrary library, ChibiAnimOverrideSet overrides = null)
        {
            animLibrary = library;
            if (overrides != null) animOverrides = overrides;
            _lastSampledFrame = int.MinValue;
        }

        public void SetExpression(ChibiExpression expr)
        {
            baseExpression = expr;
            _manualExprOverride = -1;
            ApplyExpression((int)expr);
        }

        public ChibiExpression CycleExpression()
        {
            int cur = _manualExprOverride >= 0 ? _manualExprOverride : (int)baseExpression;
            int nextIdx = (cur + 1) % 24;
            var next = (ChibiExpression)nextIdx;
            SetExpression(next);
            return next;
        }

        public void SetPose(ChibiRigPose pose)
        {
            defaultPose = pose;
            _activePose = pose;
            _defaultAnimId = PoseToAnimId(pose);
            _activeAnimId = _defaultAnimId;
            _hasExplicitAnim = false;
            _forceLoop = true;
            _localTickCounter = 0;
            _lastSampledFrame = int.MinValue;
        }

        public void PlayAnim(ChibiAnimId animId, bool? loopOverride = null)
        {
            if (!_initialized) CacheBaseState();
            _activeAnimId = animId;
            _hasExplicitAnim = true;
            var clip = ResolveActiveClip(animId);
            _forceLoop = loopOverride ?? (clip == null || clip.wrapMode == ChibiAnimWrapMode.Loop);
            _localTickCounter = 0;
            _lastFiredEventTick = int.MinValue;
            _lastSampledFrame = int.MinValue;
            _activePose = AnimIdToLegacyPose(animId);
            EvaluateClipAtTick(_activeAnimId, 0, _forceLoop, emitEvents: true);
        }

        public static ChibiAnimId PoseToAnimId(ChibiRigPose pose) => pose switch
        {
            ChibiRigPose.Walk => ChibiAnimId.Walk,
            ChibiRigPose.Happy => ChibiAnimId.Victory,
            ChibiRigPose.Battle => ChibiAnimId.BattleIdle,
            ChibiRigPose.Hurt => ChibiAnimId.Hurt,
            ChibiRigPose.WeaponShowcase => ChibiAnimId.WeaponShowcase,
            _ => ChibiAnimId.Idle
        };

        public static ChibiRigPose AnimIdToLegacyPose(ChibiAnimId id) => id switch
        {
            ChibiAnimId.Walk or ChibiAnimId.Dash => ChibiRigPose.Walk,
            ChibiAnimId.Victory or ChibiAnimId.GetItem or ChibiAnimId.LevelUp => ChibiRigPose.Happy,
            ChibiAnimId.BattleIdle or ChibiAnimId.AttackMelee or ChibiAnimId.SkillCast or ChibiAnimId.Guard => ChibiRigPose.Battle,
            ChibiAnimId.Hurt or ChibiAnimId.Faint or ChibiAnimId.Defeat => ChibiRigPose.Hurt,
            ChibiAnimId.WeaponShowcase => ChibiRigPose.WeaponShowcase,
            _ => ChibiRigPose.Idle
        };

        private void Awake()
        {
            CacheBaseState();
        }

        private void OnEnable()
        {
            CacheBaseState();
            _lastSampledFrame = int.MinValue;
            _scaledTime = Time.time;
            SampleAtTime(Time.time);
        }

        private void CacheBaseState()
        {
            if (_initialized) return;
            if (rigRoot != null)
            {
                _rigRootBaseLocalPos = rigRoot.localPosition;
                _rigRootBaseLocalScale = rigRoot.localScale;
            }
            if (emotionBubbleSocket != null) _bubbleBaseLocalScale = emotionBubbleSocket.localScale;
            if (torsoPivot != null) _torsoBaseLocalPos = torsoPivot.localPosition;
            if (headPivot != null) _headBaseLocalPos = headPivot.localPosition;
            if (groundVfxAnchor != null) _groundAnchorBaseLocalPos = groundVfxAnchor.localPosition;
            _lastWorldPos = transform.position;
            _activePose = defaultPose;
            _defaultAnimId = PoseToAnimId(defaultPose);
            if (!_hasExplicitAnim) _activeAnimId = _defaultAnimId;
            _currentExpression = baseExpression;
            _initialized = true;
            ApplyExpression((int)baseExpression);
        }

        private void Update()
        {
            if (_isPaused) return;
            if (Mathf.Approximately(_playbackSpeed, 1f))
            {
                _scaledTime = Time.time;
            }
            else
            {
                _scaledTime += Time.deltaTime * _playbackSpeed;
            }
            SampleAtTime(_scaledTime);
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

            _clock.Advance(time);
            int frame = _clock.FrameIndex;
            if (frame == _lastSampledFrame) return;
            _lastSampledFrame = frame;

            int phaseFrames = Mathf.RoundToInt(phaseOffset * Mathf.Max(1, _clock.fps));
            int globalBeat = Mathf.Abs(frame + phaseFrames);

            // Auto-walk only switches when idle/walking (never interrupts explicit OneShot / Theater animations)
            if (autoDetectWalk && !_hasExplicitAnim)
            {
                ChibiAnimId walkOrDefault = _walkGraceTimer > 0f ? ChibiAnimId.Walk : _defaultAnimId;
                _activeAnimId = walkOrDefault;
                _activePose = AnimIdToLegacyPose(walkOrDefault);
            }

            var clip = ResolveActiveClip(_activeAnimId);
            bool syncToGlobalBeat = !_hasExplicitAnim && (clip == null || clip.wrapMode == ChibiAnimWrapMode.Loop);

            int evalTick = syncToGlobalBeat ? globalBeat : _localTickCounter;
            EvaluateClipAtTick(_activeAnimId, evalTick, _forceLoop, emitEvents: true, globalBeatForBlink: globalBeat);

            if (!syncToGlobalBeat)
            {
                _localTickCounter++;
            }
            if (_additiveOverlay != ChibiAdditiveOverlay.None)
            {
                _overlayTickCounter++;
            }
        }

        private ChibiAnimClip ResolveActiveClip(ChibiAnimId id)
        {
            var lib = animLibrary != null ? animLibrary : ChibiAnimLibrary.RuntimeFallback;
            return lib.ResolveClip(id, animOverrides);
        }

        private void EvaluateClipAtTick(ChibiAnimId animId, int tick, bool forceLoop, bool emitEvents, int globalBeatForBlink = -1)
        {
            const float Texel = 1f / PixelGrid.WorldPixelsPerMeter;
            var clip = ResolveActiveClip(animId);
            if (clip == null) return;

            var kf = clip.GetFrameByTick(tick, forceLoop, out int resolvedTick, out int frameIndex, out bool completedOneShot);
            if (completedOneShot && !forceLoop)
            {
                ChibiAnimId fallback = clip.returnFallbackId;
                _activeAnimId = fallback;
                _defaultAnimId = fallback;
                _hasExplicitAnim = false;
                var fbClip = ResolveActiveClip(fallback);
                _forceLoop = fbClip == null || fbClip.wrapMode == ChibiAnimWrapMode.Loop;
                _localTickCounter = 0;
                _activePose = AnimIdToLegacyPose(fallback);
                if (fbClip != null)
                {
                    kf = fbClip.GetFrameByTick(0, _forceLoop, out resolvedTick, out frameIndex, out _);
                    clip = fbClip;
                    animId = fallback;
                }
            }

            _lastResolvedFrameIndex = resolvedTick;
            _lastResolvedTotalFrames = Mathf.Max(1, clip.TotalTicks);

            // Optional Additive 12 FPS Overlay (e.g. 120 BPM "朋友的酒" pancake squash & elastic boing stacked on ANY pose/weapon!)
            Vector3 overlayScale = Vector3.one;
            int overlayJumpTexels = 0;
            Vector3 overlayRootEuler = Vector3.zero;
            Vector3 overlayHeadEuler = Vector3.zero;
            if (_additiveOverlay == ChibiAdditiveOverlay.FriendsWineBounce)
            {
                EvaluateFriendsWineOverlay(_overlayTickCounter, out overlayScale, out overlayJumpTexels, out overlayRootEuler, out overlayHeadEuler);
            }

            // Strict integer-texel vertical quantization (zero sub-pixel crawl!)
            float rootQuantizedY = Mathf.Round(kf.rootOffsetLocal.y / Texel) * Texel + overlayJumpTexels * Texel;
            Vector3 quantizedRootOffset = new Vector3(kf.rootOffsetLocal.x, rootQuantizedY, kf.rootOffsetLocal.z);
            float torsoBobY = kf.torsoBobTexels * Texel;

            Vector3 clipScale = kf.rootScale.sqrMagnitude > 1e-4f ? kf.rootScale : Vector3.one;
            Vector3 scaleMul = Vector3.Scale(clipScale, overlayScale);
            if (rigRoot != null)
            {
                rigRoot.localPosition = _rigRootBaseLocalPos + quantizedRootOffset;
                rigRoot.localRotation = Quaternion.Euler(overlayRootEuler) * Quaternion.Euler(kf.rootEuler);
                rigRoot.localScale = Vector3.Scale(_rigRootBaseLocalScale, scaleMul);
            }
            if (emotionBubbleSocket != null)
            {
                // Counter-scale overhead bubble so music notes stay crisp even during extreme pancake squash-stretch!
                emotionBubbleSocket.localScale = new Vector3(
                    _bubbleBaseLocalScale.x / Mathf.Max(0.25f, scaleMul.x),
                    _bubbleBaseLocalScale.y / Mathf.Max(0.25f, scaleMul.y),
                    _bubbleBaseLocalScale.z / Mathf.Max(0.25f, scaleMul.z));
            }
            if (torsoPivot != null)
            {
                Vector3 extraOffset = rigRoot == null ? quantizedRootOffset : Vector3.zero;
                torsoPivot.localPosition = _torsoBaseLocalPos + new Vector3(extraOffset.x, torsoBobY + extraOffset.y, extraOffset.z);
                torsoPivot.localRotation = rigRoot == null && (kf.rootEuler != Vector3.zero || overlayRootEuler != Vector3.zero)
                    ? Quaternion.Euler(overlayRootEuler) * Quaternion.Euler(kf.rootEuler) * Quaternion.Euler(kf.torsoEuler)
                    : Quaternion.Euler(kf.torsoEuler);
            }
            if (headPivot != null)
            {
                headPivot.localPosition = _headBaseLocalPos + kf.headOffsetLocal;
                headPivot.localRotation = Quaternion.Euler(overlayHeadEuler) * Quaternion.Euler(kf.headEuler);
            }
            if (groundVfxAnchor != null)
            {
                // Keep ground magic circle & rising cylinder anchored cleanly on floor Y while tracking XZ step!
                groundVfxAnchor.localPosition = _groundAnchorBaseLocalPos + new Vector3(quantizedRootOffset.x, 0f, quantizedRootOffset.z);
            }
            if (armLPivot != null) armLPivot.localRotation = Quaternion.Euler(kf.armLEuler);
            if (armRPivot != null) armRPivot.localRotation = Quaternion.Euler(kf.armREuler);
            if (legLPivot != null) legLPivot.localRotation = Quaternion.Euler(kf.legLEuler);
            if (legRPivot != null) legRPivot.localRotation = Quaternion.Euler(kf.legREuler);
            if (tailPivot != null) tailPivot.localRotation = Quaternion.Euler(kf.tailEuler);
            if (wingLPivot != null || wingRPivot != null)
            {
                bool calmPose = animId == ChibiAnimId.Sleep || animId == ChibiAnimId.Defeat || animId == ChibiAnimId.Faint;
                float flapSpeed = (animId == ChibiAnimId.Dash || animId == ChibiAnimId.SkillCast || animId == ChibiAnimId.Victory) ? 1.5f : 1.0f;
                float flapWave = calmPose ? 0f : Mathf.Sin((resolvedTick * flapSpeed + phaseOffset * 12f) * (Mathf.PI * 2f / 12f));
                float yawFlap = flapWave * (calmPose ? 0f : 15f);
                float rollFlap = flapWave * (calmPose ? 0f : 6f);
                if (wingLPivot != null) wingLPivot.localRotation = Quaternion.Euler(0f, yawFlap, rollFlap);
                if (wingRPivot != null) wingRPivot.localRotation = Quaternion.Euler(0f, -yawFlap, -rollFlap);
            }

            // Expression resolution: Manual Theater override > Character Override > Clip Frame > BaseExpression + AutoBlink
            int exprSlot;
            bool allowBlink = false;
            if (_manualExprOverride >= 0)
            {
                exprSlot = _manualExprOverride;
            }
            else if (kf.expressionOverride >= 0)
            {
                if (animOverrides != null && kf.expressionOverride != (int)ChibiExpression.Blink &&
                    animOverrides.TryGetExpressionOverride(animId, out int remappedSlot))
                {
                    exprSlot = remappedSlot;
                }
                else
                {
                    exprSlot = kf.expressionOverride;
                }
                allowBlink = kf.allowAutoBlink;
            }
            else
            {
                exprSlot = (int)baseExpression;
                allowBlink = kf.allowAutoBlink;
            }

            if (autoBlink && allowBlink && _manualExprOverride < 0 &&
                (exprSlot == (int)ChibiExpression.Idle || exprSlot == (int)ChibiExpression.Battle || exprSlot == (int)ChibiExpression.Smug))
            {
                int blinkClock = globalBeatForBlink >= 0 ? globalBeatForBlink : resolvedTick;
                if ((blinkClock % 42) >= 40) exprSlot = (int)ChibiExpression.Blink;
            }
            ApplyExpression(exprSlot);

            // Overhead Emotion Bubble resolution
            EmotionBubbleType resolvedBubble = _manualBubbleOverride >= 0
                ? (EmotionBubbleType)_manualBubbleOverride
                : (EmotionBubbleType)Mathf.Clamp(kf.emotionBubbleOverride, 0, 8);
            _activeEmotionBubble = resolvedBubble;
            if (emotionBubble != null)
            {
                emotionBubble.SetBubble(resolvedBubble);
            }

            // Socket Props visibility (supports RightHand, LeftHand-only, AND Dual-Wield signature loadouts seamlessly!)
            bool hasRightProp = rightHandPropRoot != null;
            bool hasLeftProp = leftHandPropRoot != null;
            bool primaryShowSignal = _forceRightProp || kf.showRightHandProp || (showRightWeaponDuringVictory && animId == ChibiAnimId.Victory);
            if (hasRightProp)
            {
                bool showR = primaryShowSignal;
                if (rightHandPropRoot.activeSelf != showR)
                {
                    rightHandPropRoot.SetActive(showR);
                    if (showR) ResetChildSprings(rightHandPropRoot);
                }
                if (backSheathedHiltRoot != null)
                {
                    bool showSheathed = !showR;
                    if (backSheathedHiltRoot.activeSelf != showSheathed)
                        backSheathedHiltRoot.SetActive(showSheathed);
                }
            }
            if (hasLeftProp)
            {
                // Left-hand weapon mounts natively to HandLSocket (decoupled from right-hand tool animations!):
                //   - Left-only signature weapon users (e.g. XiaoKioi) automatically show during weapon/combat poses;
                //   - Dual-wield characters show left weapon via kf.showLeftHandProp, _forceLeftProp, or WeaponShowcase!
                bool showL = _forceLeftProp || kf.showLeftHandProp
                    || (!hasRightProp && primaryShowSignal)
                    || (hasRightProp && animId == ChibiAnimId.WeaponShowcase);
                if (leftHandPropRoot.activeSelf != showL)
                {
                    leftHandPropRoot.SetActive(showL);
                    if (showL) ResetChildSprings(leftHandPropRoot);
                }
            }
            if (overheadItemPropRoot != null)
            {
                bool showItem = _forceOverheadItem || kf.showOverheadItem;
                if (overheadItemPropRoot.activeSelf != showItem) overheadItemPropRoot.SetActive(showItem);
            }

            // 12 FPS Combat & Action VFX Strips (tints SlashArc cleanly to equipped weapon's signature palette!)
            if (slashVfxPlayer != null)
            {
                if (_forceSlashVfx)
                {
                    slashVfxPlayer.ShowFrame(0, Mathf.Abs(resolvedTick) % 6, resolvedTick, weaponSlashTint);
                }
                else if (kf.vfxTrigger == ChibiVfxTrigger.SlashArc)
                {
                    slashVfxPlayer.ShowFrame(0, kf.vfxFrame, resolvedTick, weaponSlashTint);
                }
                else
                {
                    slashVfxPlayer.Hide();
                }
            }

            if (actionVfxPlayer != null)
            {
                switch (kf.vfxTrigger)
                {
                    case ChibiVfxTrigger.LandingDust:
                        actionVfxPlayer.ShowFrame(0, kf.vfxFrame);
                        break;
                    case ChibiVfxTrigger.HitSpark:
                        actionVfxPlayer.ShowFrame(1, kf.vfxFrame);
                        break;
                    case ChibiVfxTrigger.CastAura:
                    case ChibiVfxTrigger.LevelUpBurst:
                        // Replaced by grounded magic circle & encircling rising 3D cylinder when wired; fallback only if missing
                        if (groundVfxPlayer == null && auraVfxPlayer == null)
                            actionVfxPlayer.ShowFrame(2, kf.vfxFrame);
                        else
                            actionVfxPlayer.Hide();
                        break;
                    default:
                        actionVfxPlayer.Hide();
                        break;
                }
            }

            if (groundVfxPlayer != null || auraVfxPlayer != null)
            {
                if (kf.vfxTrigger == ChibiVfxTrigger.LevelUpBurst)
                {
                    if (groundVfxPlayer != null)
                    {
                        // Child GroundMagicQuad is already rotated +90X; rotate socket strictly around Y!
                        groundVfxPlayer.transform.localRotation = Quaternion.Euler(0f, resolvedTick * 15f, 0f);
                        groundVfxPlayer.ShowFrame(0, kf.vfxFrame, resolvedTick);
                    }
                    auraVfxPlayer?.ShowFrame(0, kf.vfxFrame, resolvedTick);
                }
                else if (kf.vfxTrigger == ChibiVfxTrigger.CastAura)
                {
                    int castRow = (animId != ChibiAnimId.Revive && _castTargetSide == SkillCastTargetSide.EnemyAttackRed) ? 2 : 1;
                    if (groundVfxPlayer != null)
                    {
                        groundVfxPlayer.transform.localRotation = Quaternion.identity;
                        groundVfxPlayer.ShowFrame(castRow, kf.vfxFrame, resolvedTick);
                    }
                    auraVfxPlayer?.ShowFrame(castRow, kf.vfxFrame, resolvedTick);
                }
                else
                {
                    groundVfxPlayer?.Hide();
                    auraVfxPlayer?.Hide();
                }
            }

            if (guardBarrierPlayer != null)
            {
                if (kf.vfxTrigger == ChibiVfxTrigger.GuardBarrier || (_forceLeftProp && leftHandPropRoot == null))
                {
                    int barrierFrame = kf.vfxTrigger == ChibiVfxTrigger.GuardBarrier ? kf.vfxFrame : (Mathf.Abs(resolvedTick) % 4);
                    guardBarrierPlayer.ShowFrame(0, barrierFrame, resolvedTick);
                }
                else
                {
                    guardBarrierPlayer.Hide();
                }
            }

            // Fire animation events cleanly once per entered tick
            if (emitEvents && !string.IsNullOrEmpty(kf.animEvent) && _lastFiredEventTick != resolvedTick)
            {
                _lastFiredEventTick = resolvedTick;
                OnAnimEvent?.Invoke(animId, kf.animEvent);
            }
        }

        /// <summary>
        /// Exact 120.0 BPM @ 12 FPS (6 ticks = 0.500s per cute mochi squish + crisp vertical pop beat).
        /// Pure vertical squash-and-bounce with ZERO left/right rotation or excessive skinny stretch;
        /// composes additively over ANY active pose/weapon/guard/expression!
        /// </summary>
        public static void EvaluateFriendsWineOverlay(
            int beatTick,
            out Vector3 scaleMul,
            out int jumpTexels,
            out Vector3 rootEulerAdd,
            out Vector3 headEulerAdd)
        {
            FriendsWineOverlayMath.Evaluate(beatTick, out scaleMul, out jumpTexels, out rootEulerAdd, out headEulerAdd);
        }

        private static void ResetChildSprings(GameObject rootGo)
        {
            if (rootGo == null) return;
            var springs = rootGo.GetComponentsInChildren<PixelSpringBone>(true);
            for (int i = 0; i < springs.Length; i++)
            {
                if (springs[i] != null) springs[i].ResetState();
            }
            var plushes = rootGo.GetComponentsInChildren<PixelZeroGPlushMotion>(true);
            for (int i = 0; i < plushes.Length; i++)
            {
                if (plushes[i] != null) plushes[i].ResetState();
            }
            var gems = rootGo.GetComponentsInChildren<PixelFloatingGemMotion>(true);
            for (int i = 0; i < gems.Length; i++)
            {
                if (gems[i] != null) gems[i].ResetState();
            }
            var floats = rootGo.GetComponentsInChildren<PixelFloatingFollowNode>(true);
            for (int i = 0; i < floats.Length; i++)
            {
                if (floats[i] != null) floats[i].ResetState();
            }
        }

        private void ApplyExpression(int exprSlot)
        {
            int clamped = Mathf.Clamp(exprSlot, 0, 23);
            _currentExpression = (ChibiExpression)clamped;
            if (facePlateRenderer == null) return;
            _faceMpb ??= new MaterialPropertyBlock();
            _faceMpb.SetFloat(ExprIndexId, clamped);
            facePlateRenderer.SetPropertyBlock(_faceMpb);
        }
    }
}
