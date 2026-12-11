using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum XiaobotuExpression
    {
        Idle      = 0, // 招牌平顶半眯黑豆眼 + 淡粉小椭圆腮红 + :3 嘴
        Blink     = 1, // 单帧清爽水平闭眼眨眼
        Happy     = 2, // 开心 > < 眼 + 亮粉腮红 + 开心笑嘴
        Surprised = 3, // 圆睁豆眼 + o 惊讶嘴
        Pout      = 4, // 委屈垂眉 + 小泪珠 + 委屈嘴
        Battle    = 5, // 认真斜眉 + 鼓腮头槌战意
        Hurt      = 6, // 受击 x x 眼 + 深腮红 + 波浪嘴
        Dizzy     = 7  // @ @ 蚊香晕倒眼 + /// 脸红（ref mizuki_alt_04）
    }

    public enum XiaobotuHatVariant
    {
        DoctorCap = 0, // 默认主形态 Xiaobotu（黑博士方帽 + 金流苏）
        WitchHat  = 1  // 变体形态 Xiaobotu_Witch（深炭紫微歪魔女帽 + 白色四角星 + 弹簧帽尖）
    }

    public sealed class XiaobotuPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            IdleSquashBreath,
            PatrolHop,
            AttackHeadbutt,
            HitSquashBounce,
            VictoryCheer,
            TurntableSpin,
            ExpressionOnly
        }

        public XiaobotuHatVariant hatVariant = XiaobotuHatVariant.DoctorCap;
        public MotionType motion = MotionType.IdleSquashBreath;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Articulated Pivots (100% Shared Mini Bunny Base)")]
        public Transform visualRoot;
        public Transform earLPivot;
        public Transform earRPivot;
        public Transform armLPivot;
        public Transform armRPivot;
        public Transform tailPivot;
        public Transform hatPivot;

        [Header("12 FPS Secondary Spring (DocCap Tassel / WitchHat Tip)")]
        public PixelSpringBone hatSpringBone;

        [Header("Expression, Single-Slot Blink & 12 FPS Pixel FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public Material starSparkFxMaterial;
        public Material dizzyFxMaterial;
        public XiaobotuExpression defaultExpression = XiaobotuExpression.Idle;
        public bool autoBlink = true;
        public bool enableEmotionFx;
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
            "0 待机呼吸", "1 碎步蹦跳", "2 头槌突击", "3 拍扁晕晕", "4 举手欢呼", "5 16向转台", "6 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 :3待机", "1 眨眼", "2 开心", "3 惊讶", "4 委屈", "5 战意", "6 xx受伤", "7 @@蚊香"
        };

        public string MascotSpeciesId => "Xiaobotu";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "星光/眩晕FX";
        public bool SpecialToggleA => enableEmotionFx;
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
            motion = MotionType.IdleSquashBreath;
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

        public void SetSpecialToggleA(bool enabled) => enableEmotionFx = enabled;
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
            if (hatSpringBone != null)
                hatSpringBone.SetClockFps(fps);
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
                2 => MotionType.VictoryCheer,
                3 => MotionType.AttackHeadbutt,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (XiaobotuExpression)Mathf.Clamp(index, 0, 7));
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
            float pitchX = 0f;
            float tiltZ = 0f;
            float earRollOut = 0f;
            float earPitch = 0f;
            float armLRoll = 0f;   // ArmL is at -X (char left in Unity LH): negative Z lifts up!
            float armRRoll = 0f;   // ArmR is at +X (char right in Unity LH): positive Z lifts up!
            float armPitch = 0f;
            float tailYaw = 0f;
            float hatPitch = 0f;
            float hatRoll = 0f;
            bool showFx = false;
            bool useDizzyFx = false;
            int fxFrame = 0;

            XiaobotuExpression shownExpr = exprOverride >= 0
                ? (XiaobotuExpression)Mathf.Clamp(exprOverride, 0, 7)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                    useDizzyFx = shownExpr == XiaobotuExpression.Dizzy || shownExpr == XiaobotuExpression.Hurt;
                }
                shownExpr = ApplySingleSlotBlink(shownExpr, frame);
                ApplyExpression(shownExpr);
                ApplyEmotionFx(showFx, fxFrame, useDizzyFx);
                BillboardEmotionFx();
                return;
            }

            switch (motion)
            {
                case MotionType.IdleSquashBreath:
                {
                    // Deadpan cute 4-beat discrete breathing (0px / +1px integer texel!)
                    int beat = (frame / 4) % 4;
                    if (beat == 0)
                    {
                        stretchY = 0.95f;
                        earRollOut = 3.5f;
                        hatPitch = 1.5f;
                    }
                    else if (beat == 1)
                    {
                        height = Texel;
                        stretchY = 1.04f;
                        earRollOut = -2.5f;
                        armLRoll = -6f;
                        armRRoll = 6f;
                        hatPitch = -1.5f;
                    }
                    else if (beat == 2)
                    {
                        stretchY = 0.98f;
                        tailYaw = 7f;
                        hatRoll = 1.5f;
                    }
                    else
                    {
                        stretchY = 1.01f;
                        tailYaw = -7f;
                        hatRoll = -1.5f;
                    }
                    break;
                }

                case MotionType.PatrolHop:
                {
                    // Short-leg mini-hop / pattering patrol: Layer 1 smooth XZ, Layer 2 12 FPS 16-dir hop!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 0.95f) * 0.68f, 0f, Mathf.Cos(u * 0.95f) * 0.26f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 0.95f) * 0.68f, -Mathf.Sin(t * 0.95f) * 0.26f) * Mathf.Rad2Deg, 22.5f);

                    int step = frame % 6;
                    if (step == 0)
                    {
                        // Quick stubby pre-hop crouch
                        height = 0f;
                        stretchY = 0.87f;
                        earRollOut = 7f;
                        armLRoll = 10f;
                        armRRoll = -10f;
                        hatPitch = 3f;
                    }
                    else if (step <= 3)
                    {
                        // Bouncy mini bunny hop (2~4 integer texels)
                        height = (step == 2) ? Texel * 4f : Texel * 2f;
                        stretchY = (step == 1) ? 1.11f : (step == 2 ? 1.05f : 1.01f);
                        tiltZ = (step % 2 == 0) ? 3.5f : -3.5f;
                        earPitch = -11f;
                        armLRoll = -32f;
                        armRRoll = 32f;
                        armPitch = 12f;
                        tailYaw = (step % 2 == 0) ? 14f : -14f;
                        hatPitch = -4f;
                        hatRoll = -tiltZ * 0.8f;
                    }
                    else
                    {
                        // Crisp landing squish
                        height = 0f;
                        stretchY = (step == 4) ? 0.86f : 1.02f;
                        earRollOut = (step == 4) ? 8f : -2f;
                        hatPitch = (step == 4) ? 4f : -1f;
                    }
                    break;
                }

                case MotionType.AttackHeadbutt:
                {
                    // 18-tick headbutt lunge: crouch back -> lean forward + headbutt dash -> bouncy recoil!
                    int cycle = frame % 18;
                    float lungeZ = 0f;
                    if (cycle < 6)
                    {
                        stretchY = cycle < 3 ? 0.89f : 0.82f;
                        lungeZ = -0.10f;
                        pitchX = -6f;
                        earPitch = -10f;
                        earRollOut = 8f;
                        armLRoll = 14f;
                        armRRoll = -14f;
                        hatPitch = -6f;
                        if (exprOverride < 0) shownExpr = XiaobotuExpression.Battle;
                    }
                    else if (cycle < 11)
                    {
                        int s = cycle - 6;
                        lungeZ = s <= 2 ? 0.40f : 0.22f;
                        height = s <= 1 ? Texel * 2f : Texel;
                        pitchX = s <= 2 ? 18f : 8f;
                        stretchY = s == 0 ? 1.10f : (s <= 2 ? 0.92f : 1.02f);
                        earPitch = -18f;
                        armLRoll = -44f;
                        armRRoll = 44f;
                        hatPitch = 8f;
                        if (exprOverride < 0) shownExpr = XiaobotuExpression.Battle;
                    }
                    else
                    {
                        int s = cycle - 11;
                        lungeZ = s == 0 ? 0.06f : 0f;
                        pitchX = s == 0 ? -5f : 0f;
                        stretchY = s == 0 ? 0.90f : (s == 1 ? 1.04f : 1.0f);
                        hatPitch = s == 0 ? -5f : 0f;
                    }
                    transform.localPosition = origin + transform.localRotation * (Vector3.forward * lungeZ);
                    break;
                }

                case MotionType.HitSquashBounce:
                {
                    // Q-elastic squash-and-dizzy rebound (24 ticks = 2.0s at 12 FPS)!
                    int cycle = frame % 24;
                    if (cycle < 4)
                    {
                        stretchY = 1.0f;
                    }
                    else if (cycle < 11)
                    {
                        int s = cycle - 4;
                        stretchY = s == 0 ? 0.62f : (s <= 4 ? 0.56f : 0.68f);
                        stretchXZ = 1f / Mathf.Sqrt(Mathf.Max(0.38f, stretchY));
                        earRollOut = 22f;
                        armLRoll = -48f;
                        armRRoll = 48f;
                        tiltZ = (s % 2 == 0) ? 5f : -5f;
                        hatRoll = -tiltZ * 1.1f;
                        if (exprOverride < 0) shownExpr = XiaobotuExpression.Hurt;
                    }
                    else if (cycle < 20)
                    {
                        int s = cycle - 11; // 0..8
                        height = (s == 1 || s == 2) ? Texel * 2f : 0f;
                        stretchY = s == 0 ? 0.84f : (s == 1 ? 1.14f : (s == 2 ? 1.04f : (s == 3 ? 0.94f : 1.0f)));
                        tiltZ = (s % 2 == 0) ? -4f : 4f;
                        hatRoll = -tiltZ * 1.15f;
                        showFx = s >= 2 && s <= 7;
                        useDizzyFx = true;
                        fxFrame = Mathf.Clamp(s - 2, 0, 5);
                        if (exprOverride < 0) shownExpr = XiaobotuExpression.Dizzy;
                    }
                    else
                    {
                        stretchY = 1.0f;
                    }
                    break;
                }

                case MotionType.VictoryCheer:
                {
                    // Joyful 12-tick double-hop raising ultra-short stubby arms + sparkling 4-point star FX!
                    int cycle = frame % 12;
                    if (cycle <= 1)
                    {
                        stretchY = 0.89f;
                        armLRoll = -26f;
                        armRRoll = 26f;
                    }
                    else if (cycle <= 7)
                    {
                        int s = cycle - 2; // 0..5
                        height = (s == 0 || s == 1 || s == 3 || s == 4) ? Texel * 3f : Texel;
                        stretchY = (s % 2 == 0) ? 1.09f : 0.96f;
                        tiltZ = (s % 2 == 0) ? -5f : 5f;
                        earRollOut = (s % 2 == 0) ? 7f : -4f;
                        armLRoll = (s % 2 == 0) ? -82f : -58f;
                        armRRoll = (s % 2 == 0) ? 82f : 58f;
                        tailYaw = (s % 2 == 0) ? 16f : -16f;
                        hatRoll = -tiltZ * 0.95f;
                        showFx = true;
                        useDizzyFx = false;
                        fxFrame = s;
                        if (exprOverride < 0) shownExpr = XiaobotuExpression.Happy;
                    }
                    else
                    {
                        stretchY = cycle == 8 ? 0.92f : 1.0f;
                        armLRoll = cycle == 8 ? -32f : 0f;
                        armRRoll = cycle == 8 ? 32f : 0f;
                        if (exprOverride < 0) shownExpr = XiaobotuExpression.Happy;
                    }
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

            if (enableEmotionFx && motion != MotionType.VictoryCheer && motion != MotionType.HitSquashBounce)
            {
                int cycle = frame % 12;
                showFx = cycle >= 2 && cycle <= 7;
                fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                useDizzyFx = shownExpr == XiaobotuExpression.Dizzy || shownExpr == XiaobotuExpression.Hurt;
            }

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(pitchX, yaw, tiltZ);
                visualRoot.localPosition = Vector3.up * height;
                float width = Mathf.Approximately(stretchXZ, 1f)
                    ? 1f / Mathf.Sqrt(Mathf.Max(0.32f, stretchY))
                    : stretchXZ;
                visualRoot.localScale = new Vector3(width, stretchY, width);
            }

            if (earLPivot != null)
                earLPivot.localRotation = Quaternion.Euler(earPitch, 0f, earRollOut);
            if (earRPivot != null)
                earRPivot.localRotation = Quaternion.Euler(earPitch, 0f, -earRollOut);

            if (armLPivot != null)
                armLPivot.localRotation = Quaternion.Euler(armPitch, 0f, armLRoll);
            if (armRPivot != null)
                armRPivot.localRotation = Quaternion.Euler(-armPitch, 0f, armRRoll);

            if (tailPivot != null)
                tailPivot.localRotation = Quaternion.Euler(0f, tailYaw, 0f);

            if (hatPivot != null)
                hatPivot.localRotation = Quaternion.Euler(hatPitch, 0f, hatRoll);

            shownExpr = ApplySingleSlotBlink(shownExpr, frame);
            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxFrame, useDizzyFx);
            BillboardEmotionFx();
        }

        XiaobotuExpression ApplySingleSlotBlink(XiaobotuExpression current, int frame)
        {
            if (!autoBlink || exprOverride >= 0) return current;
            if (current == XiaobotuExpression.Idle ||
                current == XiaobotuExpression.Surprised ||
                current == XiaobotuExpression.Battle ||
                current == XiaobotuExpression.Pout)
            {
                if ((frame % 44) >= 42) return XiaobotuExpression.Blink;
            }
            return current;
        }

        void ApplyExpression(XiaobotuExpression expr)
        {
            if (facePlateRenderer == null) return;
            faceMpb ??= new MaterialPropertyBlock();
            facePlateRenderer.GetPropertyBlock(faceMpb);
            faceMpb.SetFloat(ExprIndexId, (float)expr);
            facePlateRenderer.SetPropertyBlock(faceMpb);
        }

        void ApplyEmotionFx(bool visible, int fxFrame, bool useDizzy)
        {
            if (emotionFxRenderer == null) return;
            emotionFxRenderer.enabled = visible;
            if (!visible) return;
            Material desired = useDizzy ? dizzyFxMaterial : starSparkFxMaterial;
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
