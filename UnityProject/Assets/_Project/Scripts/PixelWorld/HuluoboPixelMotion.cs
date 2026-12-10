using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum HuluoboExpression
    {
        Idle      = 0, // huluobo_01: amber vertical oval eyes + dot brows + smoky cheek + '=' whiskers + tiny 'w' mouth
        Cheer     = 1, // huluobo_02: bright sparkling cheer amber eyes + joyful open bean mouth (pairs w/ Glowsticks!)
        HappyXD   = 2, // huluobo_03: bold '> <' laughing eyes + happy open orange mouth
        CozySmile = 3, // huluobo_04: cozy curved '⌒ ⌒' closed happy eyes + warm smile (also single-slot Blink!)
        Cry       = 4, // huluobo_05: watery multi-highlight amber eyes + wavy sky-blue waterfall tears T_T + '^' frown
        Angry     = 5, // huluobo_06: glaring pressed amber eyes + furrowed brows + '^' grimace + twin crimson '💢'
        Gaming    = 6, // huluobo_07: focused round alert amber eyes + serious cute open mouth
        Omega     = 7  // huluobo_10: iconic derpy doodle '| ω |' vertical stick eyes + wide omega bunny mouth
    }

    public enum HuluoboVariant
    {
        Standard   = 0, // Default canonical sitting black-orange bunny (huluobo_01)
        Headphones = 1  // Easter-egg variant wearing chunky charcoal & carrot-orange over-ear headphones (huluobo_08)
    }

    public sealed class HuluoboPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            IdleSquashBreath,
            CheerGlowsticks,
            PatrolHop,
            HappyBounce,
            HeadphonesGroove,
            CryShiver,
            AngryHeadbutt,
            TurntableSpin,
            ExpressionOnly
        }

        public HuluoboVariant variant = HuluoboVariant.Standard;
        public MotionType motion = MotionType.IdleSquashBreath;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Articulated Pivots")]
        public Transform visualRoot;
        public Transform headPivot;
        public Transform earLPivot;
        public Transform earRPivot;
        public Transform armLPivot;   // Cheer paw + orange glowstick L (visible during CheerGlowsticks or forceGlowsticks)
        public Transform armRPivot;   // Cheer paw + orange glowstick R
        public Transform tailPivot;
        public GameObject headphonesRoot;

        [Header("Optional 12 FPS Ear Secondary Springs (Standard Variant)")]
        public PixelSpringBone earLSpringBone;
        public PixelSpringBone earRSpringBone;

        [Header("Expression, Single-Slot Blink & 12 FPS Pixel FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public Material cheerSparksFxMaterial;
        public Material musicNotesFxMaterial;
        public HuluoboExpression defaultExpression = HuluoboExpression.Idle;
        public bool autoBlink = true;
        public bool enableEmotionFx;
        public bool forceGlowsticks;
        public float baseYaw;
        public float phaseOffset;

        private static readonly int ExprIndexId = Shader.PropertyToID("_ExprIndex");
        private static readonly int FrameIndexId = Shader.PropertyToID("_FrameIndex");

        private Vector3 origin;
        private MaterialPropertyBlock faceMpb;
        private MaterialPropertyBlock fxMpb;
        private int exprOverride = -1;
        private MotionType showcaseDefaultMotion;
        private bool cachedDefaults;

        private static readonly string[] SandboxMotionLabels =
        {
            "0 蹲坐呼吸", "1 荧光棒打Call", "2 原地蹦跳", "3 开心蹦哒", "4 耳机律动",
            "5 委屈哭哭", "6 生气头槌", "7 16向转台", "8 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 呆萌待机", "1 闪亮打Call", "2 >▽<大笑", "3 ⌒▽⌒治愈",
            "4 T_T瀑布泪", "5 💢生气", "6 专注打游戏", "7 |ω|豆豆眼"
        };

        public string MascotSpeciesId => "Huluobo";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "应援荧光棒";
        public bool SpecialToggleA => forceGlowsticks || motion == MotionType.CheerGlowsticks;
        public bool HasSpecialToggleB => true;
        public string SpecialToggleBLabel => "自动眨眼";
        public bool SpecialToggleB => autoBlink;
        public Transform VisualRootTransform => visualRoot != null ? visualRoot : transform;

        public string[] GetMotionLabels() => SandboxMotionLabels;
        public string[] GetExpressionLabels() => SandboxExpressionLabels;

        public void PrepareForSandbox()
        {
            CacheDefaults();
            baseYaw = 0f;
            phaseOffset = 0f;
            motion = variant == HuluoboVariant.Headphones ? MotionType.HeadphonesGroove : MotionType.IdleSquashBreath;
            origin = Vector3.zero;
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        public void SetMotionIndex(int motionIndex)
        {
            CacheDefaults();
            motion = (MotionType)Mathf.Clamp(motionIndex, 0, SandboxMotionLabels.Length - 1);
            transform.localPosition = origin;
            transform.localRotation = Quaternion.identity;
        }

        public void SetSpecialToggleA(bool enabled) => forceGlowsticks = enabled;
        public void SetSpecialToggleB(bool enabled) => autoBlink = enabled;

        public void SyncOriginLocalPosition(Vector3 localOrigin)
        {
            origin = localOrigin;
            transform.localPosition = localOrigin;
        }

        void Awake()
        {
            origin = transform.localPosition;
            CacheDefaults();
            ApplyExpression(defaultExpression);
            ApplyEmotionFx(false, 0, false);
            SetGlowsticksVisible(forceGlowsticks || motion == MotionType.CheerGlowsticks);
        }

        void CacheDefaults()
        {
            if (cachedDefaults) return;
            showcaseDefaultMotion = motion;
            cachedDefaults = true;
        }

        public void SetClockFps(int fps)
        {
            clock.fps = fps;
            clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            if (earLSpringBone != null) earLSpringBone.SetClockFps(fps);
            if (earRSpringBone != null) earRSpringBone.SetClockFps(fps);
        }

        public void SetPoseOverride(int poseIndex)
        {
            CacheDefaults();
            if (poseIndex < 0)
            {
                motion = showcaseDefaultMotion;
                return;
            }
            motion = poseIndex switch
            {
                0 => MotionType.IdleSquashBreath,
                1 => MotionType.PatrolHop,
                2 => MotionType.CheerGlowsticks,
                3 => MotionType.AngryHeadbutt,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (HuluoboExpression)Mathf.Clamp(index, 0, 7));
        }

        public int CycleExpressionIndex()
        {
            int next = ((exprOverride < 0 ? (int)defaultExpression : exprOverride) + 1) % 8;
            SetExpressionOverride(next);
            return next;
        }

        void Update()
        {
            clock.Tick(Time.timeSinceLevelLoad);
            float t = clock.SampledTime + phaseOffset;
            float u = clock.ContinuousTime + phaseOffset;
            int frame = Mathf.Abs(clock.FrameIndex + Mathf.RoundToInt(phaseOffset * Mathf.Max(1, clock.fps)));

            const float Texel = 1f / PixelGrid.WorldPixelsPerMeter;
            float height = 0f;
            float stretchY = 1f;
            float stretchXZ = 1f;
            float yaw = baseYaw;
            float bodyPitchX = 0f;
            float bodyTiltZ = 0f;
            float headPitchX = 0f;
            float headYawY = 0f;
            float headTiltZ = 0f;
            float earRollOut = 0f;
            float earPitch = 0f;
            float armLPitch = 0f;
            float armRPitch = 0f;
            float armLRoll = 0f;
            float armRRoll = 0f;
            float tailYaw = 0f;
            bool showGlowsticks = forceGlowsticks;
            bool showFx = false;
            bool useMusicFx = variant == HuluoboVariant.Headphones;
            int fxFrame = 0;

            HuluoboExpression shownExpr = exprOverride >= 0
                ? (HuluoboExpression)Mathf.Clamp(exprOverride, 0, 7)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                }
                SetGlowsticksVisible(showGlowsticks);
                shownExpr = ApplySingleSlotBlink(shownExpr, frame);
                ApplyExpression(shownExpr);
                ApplyEmotionFx(showFx, fxFrame, useMusicFx);
                BillboardEmotionFx();
                return;
            }

            switch (motion)
            {
                case MotionType.IdleSquashBreath:
                {
                    // Cozy Q-elastic seated breathing (0px / +1px integer texel!) + soft head & ear micro-sway
                    int beat = (frame / 5) % 4;
                    if (beat == 0)
                    {
                        stretchY = 0.96f;
                        headPitchX = 2.0f;
                        earRollOut = 3.0f;
                        tailYaw = -6f;
                    }
                    else if (beat == 1)
                    {
                        height = Texel;
                        stretchY = 1.04f;
                        headPitchX = -2.5f;
                        earRollOut = -2.0f;
                        tailYaw = 7f;
                    }
                    else if (beat == 2)
                    {
                        stretchY = 0.98f;
                        headTiltZ = 2.0f;
                        tailYaw = 4f;
                    }
                    else
                    {
                        stretchY = 1.01f;
                        headTiltZ = -2.0f;
                        tailYaw = -4f;
                    }
                    break;
                }

                case MotionType.CheerGlowsticks:
                {
                    // Iconic 12-tick (1.0s at 12 FPS) Liko-fan double orange glowstick cheer! (ref huluobo_02)
                    showGlowsticks = true;
                    int cycle = frame % 12;
                    int half = cycle / 6;       // 0 = wave left, 1 = wave right
                    int sub = cycle % 6;        // 0..5 beat
                    bool upBeat = (sub == 1 || sub == 2 || sub == 4);
                    height = (sub == 1 || sub == 2) ? Texel * 2f : (sub == 4 ? Texel : 0f);
                    stretchY = upBeat ? 1.06f : 0.94f;
                    headTiltZ = half == 0 ? 6.5f : -6.5f;
                    headPitchX = upBeat ? -5f : 3f;
                    earRollOut = upBeat ? -4f : 6f;
                    earPitch = upBeat ? -6f : 3f;
                    // Alternating enthusiastic glowstick pump & sway high beside cheeks!
                    float sway = half == 0 ? 18f : -18f;
                    armLPitch = upBeat ? -12f : 4f;
                    armRPitch = upBeat ? -12f : 4f;
                    armLRoll = sway + (upBeat ? -14f : 6f);
                    armRRoll = sway + (upBeat ? 14f : -6f);
                    tailYaw = half == 0 ? 16f : -16f;
                    if (exprOverride < 0) shownExpr = HuluoboExpression.Cheer;
                    if (cycle >= 1 && cycle <= 10)
                    {
                        showFx = true;
                        useMusicFx = false;
                        fxFrame = (cycle - 1) % 6;
                    }
                    break;
                }

                case MotionType.PatrolHop:
                {
                    // Layer 1 smooth XZ sitting-hop patrol + Layer 2 12 FPS 16-dir bouncy seated bunny hop!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 0.90f) * 0.64f, 0f, Mathf.Cos(u * 0.90f) * 0.26f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 0.90f) * 0.64f, -Mathf.Sin(t * 0.90f) * 0.26f) * Mathf.Rad2Deg, 22.5f);

                    int step = frame % 6;
                    if (step == 0)
                    {
                        stretchY = 0.87f;
                        headPitchX = 5f;
                        earRollOut = 7f;
                    }
                    else if (step <= 3)
                    {
                        height = (step == 2) ? Texel * 4f : Texel * 2f;
                        stretchY = (step == 1) ? 1.10f : (step == 2 ? 1.05f : 1.01f);
                        bodyTiltZ = (step % 2 == 0) ? 3.5f : -3.5f;
                        headPitchX = -6f;
                        earPitch = -11f;
                        tailYaw = (step % 2 == 0) ? 14f : -14f;
                    }
                    else
                    {
                        stretchY = (step == 4) ? 0.86f : 1.02f;
                        headPitchX = (step == 4) ? 6f : -1f;
                        earRollOut = (step == 4) ? 8f : -2f;
                    }
                    break;
                }

                case MotionType.HappyBounce:
                {
                    // Energetic >▽< joyful double-hop + rapid ear wiggle + orange cheer sparks! (ref huluobo_03)
                    int cycle = frame % 12;
                    if (cycle <= 1)
                    {
                        stretchY = 0.88f;
                        headPitchX = 5f;
                        earRollOut = 8f;
                    }
                    else if (cycle <= 7)
                    {
                        int s = cycle - 2; // 0..5
                        height = (s == 0 || s == 1 || s == 3 || s == 4) ? Texel * 3f : Texel;
                        stretchY = (s % 2 == 0) ? 1.09f : 0.95f;
                        bodyTiltZ = (s % 2 == 0) ? -4.5f : 4.5f;
                        headTiltZ = (s % 2 == 0) ? -6f : 6f;
                        earRollOut = (s % 2 == 0) ? -5f : 9f;
                        tailYaw = (s % 2 == 0) ? 18f : -18f;
                        showFx = true;
                        useMusicFx = false;
                        fxFrame = s;
                    }
                    else
                    {
                        stretchY = cycle == 8 ? 0.90f : 1.0f;
                        headPitchX = cycle == 8 ? 4f : 0f;
                    }
                    if (exprOverride < 0) shownExpr = HuluoboExpression.HappyXD;
                    break;
                }

                case MotionType.HeadphonesGroove:
                {
                    // Cozy music groove with floating ♪ ♫ pixel notes! (ref huluobo_08 & huluobo_04)
                    int cycle = frame % 12;
                    int side = (cycle / 6) % 2;
                    int sub = cycle % 6;
                    bool dip = (sub == 0 || sub == 3);
                    stretchY = dip ? 0.94f : 1.03f;
                    height = sub == 1 || sub == 4 ? Texel : 0f;
                    headTiltZ = side == 0 ? 8.5f : -8.5f;
                    headPitchX = dip ? 7f : -2f;
                    headYawY = side == 0 ? -5f : 5f;
                    tailYaw = side == 0 ? 11f : -11f;
                    if (exprOverride < 0) shownExpr = HuluoboExpression.CozySmile;
                    showFx = true;
                    useMusicFx = true;
                    fxFrame = (frame / 2) % 6;
                    break;
                }

                case MotionType.CryShiver:
                {
                    // Pitiful T_T waterfall tears + droopy flattened bunny ears + rapid 12 FPS shiver! (ref huluobo_05)
                    int cycle = frame % 16;
                    bool shake = (cycle % 2 == 0);
                    stretchY = (cycle % 8 < 4) ? 0.93f : 0.97f;
                    bodyTiltZ = shake ? 2.5f : -2.5f;
                    headPitchX = 9f;
                    headTiltZ = shake ? -3.5f : 3.5f;
                    earRollOut = 22f;
                    earPitch = 4f;
                    tailYaw = shake ? 5f : -5f;
                    if (exprOverride < 0) shownExpr = HuluoboExpression.Cry;
                    break;
                }

                case MotionType.AngryHeadbutt:
                {
                    // Grumpy 💢 18-tick headbutt lunge: crouch back -> snappy forward headbutt -> bouncy recoil! (ref huluobo_06)
                    int cycle = frame % 18;
                    float lungeZ = 0f;
                    if (cycle < 6)
                    {
                        stretchY = cycle < 3 ? 0.90f : 0.83f;
                        lungeZ = -0.09f;
                        bodyPitchX = -6f;
                        headPitchX = -8f;
                        earPitch = -14f;
                        earRollOut = 10f;
                    }
                    else if (cycle < 11)
                    {
                        int s = cycle - 6;
                        lungeZ = s <= 2 ? 0.36f : 0.20f;
                        height = s <= 1 ? Texel * 2f : Texel;
                        bodyPitchX = s <= 2 ? 14f : 6f;
                        headPitchX = s <= 2 ? 22f : 10f;
                        stretchY = s == 0 ? 1.09f : (s <= 2 ? 0.92f : 1.02f);
                        earPitch = -20f;
                    }
                    else
                    {
                        int s = cycle - 11;
                        lungeZ = s == 0 ? 0.05f : 0f;
                        bodyPitchX = s == 0 ? -4f : 0f;
                        headPitchX = s == 0 ? -5f : 0f;
                        stretchY = s == 0 ? 0.90f : (s == 1 ? 1.04f : 1.0f);
                    }
                    if (exprOverride < 0) shownExpr = HuluoboExpression.Angry;
                    transform.localPosition = origin + transform.localRotation * (Vector3.forward * lungeZ);
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    // 16-direction discrete turntable (22.5 deg every 6 ticks = 0.5s at 12 FPS)
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    int beat = (frame / 6) % 2;
                    earRollOut = beat == 1 ? 3.5f : -1.5f;
                    tailYaw = beat == 1 ? 8f : -8f;
                    break;
                }
            }

            if (enableEmotionFx && motion != MotionType.CheerGlowsticks && motion != MotionType.HappyBounce && motion != MotionType.HeadphonesGroove)
            {
                int cycle = frame % 12;
                showFx = cycle >= 2 && cycle <= 7;
                fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
            }

            // Clamp ear roll gently when wearing over-ear headphones so ears never clip through the orange earpads!
            float earClampScale = variant == HuluoboVariant.Headphones ? 0.32f : 1.0f;

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(bodyPitchX, yaw, bodyTiltZ);
                visualRoot.localPosition = Vector3.up * height;
                float width = Mathf.Approximately(stretchXZ, 1f)
                    ? 1f / Mathf.Sqrt(Mathf.Max(0.36f, stretchY))
                    : stretchXZ;
                visualRoot.localScale = new Vector3(width, stretchY, width);
            }

            if (headPivot != null)
                headPivot.localRotation = Quaternion.Euler(headPitchX, headYawY, headTiltZ);

            if (earLPivot != null)
                earLPivot.localRotation = Quaternion.Euler(earPitch * earClampScale, 0f, earRollOut * earClampScale);
            if (earRPivot != null)
                earRPivot.localRotation = Quaternion.Euler(earPitch * earClampScale, 0f, -earRollOut * earClampScale);

            SetGlowsticksVisible(showGlowsticks);
            if (showGlowsticks)
            {
                if (armLPivot != null)
                    armLPivot.localRotation = Quaternion.Euler(armLPitch, 0f, armLRoll);
                if (armRPivot != null)
                    armRPivot.localRotation = Quaternion.Euler(armRPitch, 0f, armRRoll);
            }

            if (tailPivot != null)
                tailPivot.localRotation = Quaternion.Euler(0f, tailYaw, 0f);

            shownExpr = ApplySingleSlotBlink(shownExpr, frame);
            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxFrame, useMusicFx);
            BillboardEmotionFx();
        }

        void SetGlowsticksVisible(bool visible)
        {
            if (armLPivot != null && armLPivot.gameObject.activeSelf != visible)
                armLPivot.gameObject.SetActive(visible);
            if (armRPivot != null && armRPivot.gameObject.activeSelf != visible)
                armRPivot.gameObject.SetActive(visible);
        }

        HuluoboExpression ApplySingleSlotBlink(HuluoboExpression current, int frame)
        {
            if (!autoBlink || exprOverride >= 0) return current;
            if (current == HuluoboExpression.Idle ||
                current == HuluoboExpression.Cheer ||
                current == HuluoboExpression.Gaming)
            {
                // Single-slot blink cleanly reuses slot 3 (CozySmile ⌒ ⌒)!
                if ((frame % 46) >= 44) return HuluoboExpression.CozySmile;
            }
            return current;
        }

        void ApplyExpression(HuluoboExpression expr)
        {
            if (facePlateRenderer == null) return;
            faceMpb ??= new MaterialPropertyBlock();
            facePlateRenderer.GetPropertyBlock(faceMpb);
            faceMpb.SetFloat(ExprIndexId, (float)expr);
            facePlateRenderer.SetPropertyBlock(faceMpb);
        }

        void ApplyEmotionFx(bool visible, int fxFrame, bool useMusicNotes)
        {
            if (emotionFxRenderer == null) return;
            emotionFxRenderer.enabled = visible;
            if (!visible) return;
            Material desired = useMusicNotes ? musicNotesFxMaterial : cheerSparksFxMaterial;
            if (desired != null && emotionFxRenderer.sharedMaterial != desired)
                emotionFxRenderer.sharedMaterial = desired;
            fxMpb ??= new MaterialPropertyBlock();
            emotionFxRenderer.GetPropertyBlock(fxMpb);
            fxMpb.SetFloat(FrameIndexId, fxFrame);
            emotionFxRenderer.SetPropertyBlock(fxMpb);
        }

        void BillboardEmotionFx()
        {
            if (emotionFxRenderer == null || !emotionFxRenderer.enabled) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 toCam = cam.transform.position - emotionFxRenderer.transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 1e-4f)
                emotionFxRenderer.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
        }
    }
}
