using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum LingjuliExpression
    {
        Idle      = 0, // Cat: 黑豆眼+小红嘴+胡须 / Dog: 呆萌黑豆眼+小狗鼻+λ嘴
        Wink      = 1, // 致敬 lingjuli_01_cat_canonical.png 经典单眼 Wink!
        Happy     = 2, // ^ ▽ ^ 开心弯眼笑
        Sleepy    = 3, // — ω — 团成球打盹（兼单槽眨眼 Blink）
        Surprised = 4, // • o • 圆睁豆眼惊讶小嘴
        Cry       = 5, // 委屈泪目 + 久远澪青蓝数字泪滴
        Angry     = 6, // 炸毛斜眉鼓腮生气
        Dizzy     = 7  // @ @ 蚊香眼晕眩
    }

    public enum LingjuliSpecies
    {
        Cat = 0, // 主形态 Lingjuli：棕耳+天蓝项圈深蓝∞铭牌软萌小白猫 + 2段大翘猫尾
        Dog = 1  // 变种形态 Lingjuli_Dog：纯白垂耳+天蓝项圈暖棕∞吊牌比熊小白狗 + 圆球短尾
    }

    public sealed class LingjuliPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            IdleBreathWag,
            PatrolScamper,
            HappyNuzzle,
            AttackPounce,
            HitPuffSquash,
            SleepyCurl,
            TurntableSpin,
            ExpressionOnly
        }

        public LingjuliSpecies species = LingjuliSpecies.Cat;
        public MotionType motion = MotionType.IdleBreathWag;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Articulated Pivots")]
        public Transform visualRoot;
        public Transform headPivot;
        public Transform earLPivot;
        public Transform earRPivot;
        public Transform tailPivot;
        public Transform tailTipPivot; // Used on Cat 2-segment curled tail (null on Dog pom-pom tail)

        [Header("12 FPS Secondary Springs")]
        public PixelSpringBone tailSpringBone; // Cat 2-segment curled tail spring
        public PixelSpringBone earLSpringBone; // Dog floppy ear L spring (optional on Cat)
        public PixelSpringBone earRSpringBone; // Dog floppy ear R spring (optional on Cat)

        [Header("Expression, Single-Slot Blink & 12 FPS Digital-Life Pixel FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public Material digitalHeartFxMaterial;
        public Material sleepZzzFxMaterial;
        public Material dizzyGlitchFxMaterial;
        public LingjuliExpression defaultExpression = LingjuliExpression.Idle;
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
            "0 呼吸摇尾", "1 哒哒小跑", "2 开心蹭蹭", "3 扑击头槌",
            "4 炸毛压扁", "5 团球打盹", "6 16向转台", "7 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 待机", "1 招牌Wink", "2 ^▽^开心", "3 —ω—打盹",
            "4 •o•惊讶", "5 委屈泪目", "6 炸毛生气", "7 @@蚊香"
        };

        public string MascotSpeciesId => "Lingjuli";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "数字爱心FX";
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
            motion = MotionType.IdleBreathWag;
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
            ApplyEmotionFx(false, 0, 0);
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
            if (tailSpringBone != null) tailSpringBone.SetClockFps(fps);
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
                0 => MotionType.IdleBreathWag,
                1 => MotionType.PatrolScamper,
                2 => MotionType.HappyNuzzle,
                3 => MotionType.AttackPounce,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (LingjuliExpression)Mathf.Clamp(index, 0, 7));
        }

        public int CycleExpressionIndex()
        {
            int next = ((exprOverride < 0 ? (int)defaultExpression : exprOverride) + 1) % 8;
            SetExpressionOverride(next);
            return next;
        }

        void Update()
        {
            CacheDefaults();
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
            float headPitchDeg = 0f;
            float headRollDeg = 0f;
            float headYawDeg = 0f;
            float earRollOut = 0f;
            float earPitch = 0f;
            float tailYaw = 0f;
            float tailPitch = 0f;
            bool showFx = false;
            int fxKind = 0; // 0 = DigitalHeart, 1 = SleepZzz, 2 = DizzyGlitch
            int fxFrame = 0;

            LingjuliExpression shownExpr = exprOverride >= 0
                ? (LingjuliExpression)Mathf.Clamp(exprOverride, 0, 7)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                    fxKind = ResolveFxKindForExpression(shownExpr);
                }
                shownExpr = ApplySingleSlotBlink(shownExpr, frame);
                ApplyExpression(shownExpr);
                ApplyEmotionFx(showFx, fxKind, fxFrame);
                BillboardEmotionFx();
                return;
            }

            bool isDog = species == LingjuliSpecies.Dog;

            switch (motion)
            {
                case MotionType.IdleBreathWag:
                {
                    // Soft 12 FPS mochi breathing (0px / +1px integer texel) + cozy tail wag & ear twitch!
                    int beat = (frame / 5) % 4;
                    int wag = (frame / 3) % 4;
                    height = (beat == 1) ? Texel : 0f;
                    stretchY = beat == 1 ? 1.035f : (beat == 3 ? 0.965f : 1.0f);
                    headPitchDeg = beat == 1 ? -4.0f : -1.5f; // gentle upward gaze for 34-50 deg overhead camera!
                    headRollDeg = beat == 2 ? 3.0f : (beat == 0 ? -2.0f : 0f);
                    earRollOut = beat == 1 ? (isDog ? 6.0f : 4.0f) : -2.0f;
                    // Dog wags pom-pom faster & wider; Cat sways tall curled tail gracefully
                    float wagAmp = isDog ? 18f : 13f;
                    tailYaw = wag == 1 ? wagAmp : (wag == 3 ? -wagAmp : 0f);
                    tailPitch = beat == 1 ? 4f : -3f;
                    break;
                }

                case MotionType.PatrolScamper:
                {
                    // Layer 1 smooth root XZ scamper; Layer 2 strict 12 FPS 16-dir facing & pattering short-leg hops!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 1.05f) * 0.68f, 0f, Mathf.Cos(u * 1.05f) * 0.26f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 1.05f) * 0.68f, -Mathf.Sin(t * 1.05f) * 0.26f) * Mathf.Rad2Deg, 22.5f);

                    int step = frame % 6;
                    if (step == 0)
                    {
                        height = 0f;
                        stretchY = 0.89f;
                        pitchX = 5f;
                        earRollOut = isDog ? 14f : 5f;
                        tailYaw = -16f;
                    }
                    else if (step <= 3)
                    {
                        height = (step == 2) ? Texel * 3f : Texel * 2f;
                        stretchY = (step == 1) ? 1.09f : 1.02f;
                        tiltZ = (step % 2 == 0) ? 5.0f : -5.0f;
                        headPitchDeg = -6f;
                        earRollOut = isDog ? (step == 2 ? 22f : 12f) : -4f;
                        earPitch = -8f;
                        tailYaw = (step % 2 == 0) ? 20f : -20f;
                        tailPitch = 8f;
                    }
                    else
                    {
                        height = 0f;
                        stretchY = (step == 4) ? 0.88f : 1.01f;
                        earRollOut = isDog ? 10f : 3f;
                        tailYaw = 8f;
                    }
                    break;
                }

                case MotionType.HappyNuzzle:
                {
                    // Joyful 14-tick nuzzle & enthusiastic tail wag + Wink / ^▽^ + cyan pixel heart '0/1' FX!
                    int cycle = frame % 14;
                    if (cycle <= 1)
                    {
                        stretchY = 0.92f;
                        headRollDeg = -8f;
                        tailYaw = -18f;
                    }
                    else if (cycle <= 9)
                    {
                        int s = cycle - 2; // 0..7
                        height = (s == 0 || s == 3 || s == 6) ? Texel * 2f : 0f;
                        stretchY = (s % 2 == 0) ? 1.06f : 0.96f;
                        tiltZ = (s % 2 == 0) ? -5.5f : 5.5f;
                        headRollDeg = (s % 2 == 0) ? -10f : 10f;
                        headYawDeg = (s % 2 == 0) ? -8f : 8f;
                        headPitchDeg = -6f;
                        earRollOut = isDog ? ((s % 2 == 0) ? 18f : 6f) : ((s % 2 == 0) ? 8f : -4f);
                        tailYaw = (s % 2 == 0) ? 26f : -26f;
                        tailPitch = 10f;
                        showFx = s <= 5;
                        fxKind = 0; // Cyan pixel heart + 0/1 digital bubbles!
                        fxFrame = Mathf.Clamp(s, 0, 5);
                        if (exprOverride < 0)
                            shownExpr = (s >= 2 && s <= 5) ? LingjuliExpression.Wink : LingjuliExpression.Happy;
                    }
                    else
                    {
                        stretchY = 0.99f;
                        headRollDeg = (cycle % 2 == 0) ? 4f : -4f;
                        tailYaw = (cycle % 2 == 0) ? 12f : -12f;
                        if (exprOverride < 0) shownExpr = LingjuliExpression.Happy;
                    }
                    break;
                }

                case MotionType.AttackPounce:
                {
                    // 18-tick cute kitten/puppy pounce & headbutt lunge!
                    int cycle = frame % 18;
                    float lungeZ = 0f;
                    if (cycle < 6)
                    {
                        // Crouch & wiggle rump ready to pounce!
                        stretchY = cycle < 3 ? 0.87f : 0.80f;
                        lungeZ = -0.10f;
                        pitchX = -6f;
                        headPitchDeg = -8f;
                        tiltZ = (cycle % 2 == 0) ? -4f : 4f;
                        earPitch = -14f;
                        earRollOut = isDog ? 14f : 10f;
                        tailYaw = (cycle % 2 == 0) ? 20f : -20f;
                        if (exprOverride < 0) shownExpr = LingjuliExpression.Angry;
                    }
                    else if (cycle < 11)
                    {
                        // Forward pounce & headbutt!
                        int s = cycle - 6;
                        lungeZ = s <= 2 ? 0.38f : 0.18f;
                        height = s <= 1 ? Texel * 3f : Texel;
                        pitchX = s <= 2 ? 16f : 6f;
                        stretchY = s == 0 ? 1.12f : (s <= 2 ? 0.93f : 1.02f);
                        headPitchDeg = s <= 2 ? 10f : 0f;
                        earPitch = -18f;
                        earRollOut = isDog ? 26f : 8f;
                        tailPitch = 16f;
                        if (exprOverride < 0) shownExpr = LingjuliExpression.Angry;
                    }
                    else
                    {
                        int s = cycle - 11;
                        lungeZ = s == 0 ? 0.05f : 0f;
                        pitchX = s == 0 ? -4f : 0f;
                        stretchY = s == 0 ? 0.90f : (s == 1 ? 1.04f : 1.0f);
                    }
                    transform.localPosition = origin + transform.localRotation * (Vector3.forward * lungeZ);
                    break;
                }

                case MotionType.HitPuffSquash:
                {
                    // 24-tick puffed-up squash + dizzy rebound with orbiting cyan digital glitch FX!
                    int cycle = frame % 24;
                    if (cycle < 4)
                    {
                        stretchY = 1.0f;
                    }
                    else if (cycle < 11)
                    {
                        int s = cycle - 4;
                        stretchY = s == 0 ? 0.64f : (s <= 4 ? 0.58f : 0.72f);
                        // Extra puffy horizontal expansion (炸毛压扁!)
                        stretchXZ = 1.06f / Mathf.Sqrt(Mathf.Max(0.40f, stretchY));
                        earRollOut = isDog ? 30f : 22f;
                        tiltZ = (s % 2 == 0) ? 6f : -6f;
                        headPitchDeg = 8f;
                        tailPitch = -18f;
                        if (exprOverride < 0) shownExpr = LingjuliExpression.Surprised;
                    }
                    else if (cycle < 20)
                    {
                        int s = cycle - 11;
                        height = (s == 1 || s == 2) ? Texel * 2f : 0f;
                        stretchY = s == 0 ? 0.85f : (s == 1 ? 1.13f : (s == 2 ? 1.03f : 0.98f));
                        tiltZ = (s % 2 == 0) ? -4.5f : 4.5f;
                        headRollDeg = (s % 2 == 0) ? -7f : 7f;
                        showFx = s >= 2 && s <= 7;
                        fxKind = 2; // DizzyGlitch FX!
                        fxFrame = Mathf.Clamp(s - 2, 0, 5);
                        if (exprOverride < 0) shownExpr = LingjuliExpression.Dizzy;
                    }
                    else
                    {
                        stretchY = 1.0f;
                    }
                    break;
                }

                case MotionType.SleepyCurl:
                {
                    // 24-tick cozy curled-up loaf nap + slow breath + — ω — + floating Zzz / '0/1' bubbles!
                    int cycle = frame % 24;
                    int breath = (cycle / 8) % 3;
                    height = 0f;
                    stretchY = breath == 1 ? 0.88f : (breath == 2 ? 0.81f : 0.84f);
                    stretchXZ = 1.10f;
                    headPitchDeg = breath == 1 ? 10f : 14f; // cozy sleepy head droop
                    headRollDeg = 5f;
                    earRollOut = isDog ? 10f : 12f;
                    earPitch = 8f;
                    tailYaw = cycle < 12 ? 10f : 4f;
                    tailPitch = -10f;
                    if (exprOverride < 0) shownExpr = LingjuliExpression.Sleepy;
                    if (cycle >= 4 && cycle <= 19)
                    {
                        showFx = true;
                        fxKind = 1; // SleepZzz + 0/1 bubbles!
                        fxFrame = Mathf.Clamp((cycle - 4) / 3, 0, 5);
                    }
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    // 16-direction discrete turntable (22.5 deg every 6 ticks = 0.5s at 12 FPS)
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    int beat = (frame / 6) % 2;
                    tailYaw = beat == 1 ? 12f : -12f;
                    earRollOut = beat == 1 ? 4f : -2f;
                    break;
                }
            }

            if (enableEmotionFx && !showFx)
            {
                int fxCycle = frame % 12;
                if (fxCycle >= 2 && fxCycle <= 7)
                {
                    showFx = true;
                    fxFrame = fxCycle - 2;
                    fxKind = ResolveFxKindForExpression(shownExpr);
                }
            }

            if (visualRoot != null)
            {
                float inv = stretchXZ != 1f ? stretchXZ : 1f / Mathf.Sqrt(Mathf.Max(0.45f, stretchY));
                visualRoot.localPosition = new Vector3(0f, height, 0f);
                visualRoot.localRotation = Quaternion.Euler(pitchX, yaw, tiltZ);
                visualRoot.localScale = new Vector3(inv, stretchY, inv);
            }

            if (headPivot != null)
                headPivot.localRotation = Quaternion.Euler(headPitchDeg, headYawDeg, headRollDeg);

            if (earLPivot != null)
                earLPivot.localRotation = Quaternion.Euler(earPitch, 0f, earRollOut);
            if (earRPivot != null)
                earRPivot.localRotation = Quaternion.Euler(earPitch, 0f, -earRollOut);

            if (tailPivot != null)
                tailPivot.localRotation = Quaternion.Euler(tailPitch, tailYaw, 0f);

            shownExpr = ApplySingleSlotBlink(shownExpr, frame);
            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxKind, fxFrame);
            BillboardEmotionFx();
        }

        static int ResolveFxKindForExpression(LingjuliExpression expr)
        {
            if (expr == LingjuliExpression.Sleepy) return 1;
            if (expr == LingjuliExpression.Dizzy) return 2;
            return 0; // DigitalHeart + 0/1!
        }

        LingjuliExpression ApplySingleSlotBlink(LingjuliExpression current, int frame)
        {
            if (!autoBlink) return current;
            if (current == LingjuliExpression.Idle ||
                current == LingjuliExpression.Surprised ||
                current == LingjuliExpression.Angry ||
                current == LingjuliExpression.Cry)
            {
                if ((frame % 44) >= 42) return LingjuliExpression.Sleepy;
            }
            return current;
        }

        void ApplyExpression(LingjuliExpression expr)
        {
            if (facePlateRenderer == null) return;
            faceMpb ??= new MaterialPropertyBlock();
            facePlateRenderer.GetPropertyBlock(faceMpb);
            faceMpb.SetFloat(ExprIndexId, (int)expr);
            facePlateRenderer.SetPropertyBlock(faceMpb);
        }

        void ApplyEmotionFx(bool active, int fxKind, int frameIndex)
        {
            if (emotionFxRenderer == null) return;
            emotionFxRenderer.enabled = active;
            if (!active) return;

            Material targetMat = fxKind switch
            {
                1 => sleepZzzFxMaterial != null ? sleepZzzFxMaterial : digitalHeartFxMaterial,
                2 => dizzyGlitchFxMaterial != null ? dizzyGlitchFxMaterial : digitalHeartFxMaterial,
                _ => digitalHeartFxMaterial
            };
            if (targetMat != null && emotionFxRenderer.sharedMaterial != targetMat)
                emotionFxRenderer.sharedMaterial = targetMat;

            fxMpb ??= new MaterialPropertyBlock();
            emotionFxRenderer.GetPropertyBlock(fxMpb);
            fxMpb.SetFloat(FrameIndexId, frameIndex);
            emotionFxRenderer.SetPropertyBlock(fxMpb);
        }

        void BillboardEmotionFx()
        {
            if (emotionFxRenderer == null || !emotionFxRenderer.enabled) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.0001f)
                emotionFxRenderer.transform.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);
        }
    }
}
