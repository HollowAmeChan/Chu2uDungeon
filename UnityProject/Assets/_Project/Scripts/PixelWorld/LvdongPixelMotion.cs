using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum LvdongExpression
    {
        Idle      = 0, // 深翠绿竖豆眼 + 淡粉腮红 + 可爱 w 嘴
        Blink     = 1, // — — 水平闭眼眨眼（ref lvdong_03_pixel_sprite.gif）
        Happy     = 2, // ^ ^ 开心弯眼 + 腮红 + w 嘴（ref lvdong_01）
        Surprised = 3, // 圆睁豆眼 + o 惊讶嘴
        Battle    = 4, // 认真斜眉豆眼 + 鼓嘴
        Hurt      = 5, // > < 挤眼 + 委屈嘴（搭配 lvdong_05 压扁受击）
        Sleepy    = 6, // - - 舒缓闭眼 + 小点嘴（ref lvdong_11）
        Excited   = 7  // 亮星眼 + 开心大笑 D 嘴
    }

    public sealed class LvdongPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            IdleSquashBreath,
            PatrolBounce,
            JellyJiggle,
            AttackLunge,
            HitSquashFlat,
            VictoryCheer,
            TurntableSpin,
            ExpressionOnly
        }

        public MotionType motion = MotionType.IdleSquashBreath;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Articulated Pivots")]
        public Transform visualRoot;
        public Transform earLPivot;
        public Transform earRPivot;
        public Transform armLPivot;
        public Transform armRPivot;
        public Transform tailPivot;
        public Transform crownCakePivot;

        [Header("Expression, Single-Slot Blink & 12 FPS Jelly FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public LvdongExpression defaultExpression = LvdongExpression.Idle;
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
        private int poseOverride = -1;
        private MotionType showcaseDefaultMotion;
        private bool cachedDefaults;

        private static readonly string[] SandboxMotionLabels =
        {
            "0 待机呼吸", "1 Q弹跳跳", "2 果冻晃晃", "3 突进头槌", "4 拍扁回弹", "5 胜利欢呼", "6 16向转台", "7 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 待机", "1 眨眼", "2 开心", "3 惊讶", "4 战斗", "5 受伤", "6 困倦", "7 兴奋"
        };

        public string MascotSpeciesId => "Lvdong";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "闪光FX";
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
            ApplyEmotionFx(false, 0);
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
        }

        public void SetPoseOverride(int poseIndex)
        {
            CacheDefaults();
            poseOverride = poseIndex;
            if (poseIndex < 0)
            {
                motion = showcaseDefaultMotion;
                return;
            }
            motion = poseIndex switch
            {
                0 => MotionType.IdleSquashBreath,
                1 => MotionType.PatrolBounce,
                2 => MotionType.VictoryCheer,
                3 => MotionType.AttackLunge,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (LvdongExpression)Mathf.Clamp(index, 0, 7));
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
            float tiltZ = 0f;
            float earRollOut = 0f;  // positive flares bunny ears outward softly
            float earPitch = 0f;    // negative tilts ears backward during jump/lunge
            float armLRoll = 0f;    // negative lifts ArmL (-X in Unity LH) up!
            float armRRoll = 0f;    // positive lifts ArmR (+X in Unity LH) up!
            float armPitch = 0f;
            float tailYaw = 0f;
            float cakeTiltZ = 0f;
            float cakeTiltX = 0f;
            bool showFx = false;
            int fxFrame = 0;

            LvdongExpression shownExpr = exprOverride >= 0
                ? (LvdongExpression)Mathf.Clamp(exprOverride, 0, 7)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                }
                shownExpr = ApplySingleSlotBlink(shownExpr, frame);
                ApplyExpression(shownExpr);
                ApplyEmotionFx(showFx, fxFrame);
                BillboardEmotionFx();
                return;
            }

            switch (motion)
            {
                case MotionType.IdleSquashBreath:
                {
                    // Q-bouncy 4-beat discrete jelly breathing (0px / +1px integer texel!)
                    int beat = (frame / 4) % 4;
                    if (beat == 0) { stretchY = 0.94f; earRollOut = 4f; cakeTiltX = 2f; }
                    else if (beat == 1) { height = Texel; stretchY = 1.05f; earRollOut = -3f; armLRoll = -8f; armRRoll = 8f; }
                    else if (beat == 2) { stretchY = 0.98f; tailYaw = 8f; }
                    else { stretchY = 1.01f; tailYaw = -8f; }
                    break;
                }

                case MotionType.PatrolBounce:
                {
                    // Layer 1: smooth root XZ patrol locomotion; Layer 2: 12 FPS 16-dir facing + lvdong_04 Q-bounce!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 0.92f) * 0.72f, 0f, Mathf.Cos(u * 0.92f) * 0.28f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 0.92f) * 0.72f, -Mathf.Sin(t * 0.92f) * 0.28f) * Mathf.Rad2Deg, 22.5f);

                    int step = frame % 8;
                    if (step <= 1)
                    {
                        // Pre-jump jelly squash!
                        height = 0f;
                        stretchY = 0.84f;
                        earRollOut = 9f;
                        armLRoll = 10f;
                        armRRoll = -10f;
                        cakeTiltX = 5f;
                    }
                    else if (step <= 4)
                    {
                        // Crisp integer-texel airborne arc!
                        height = (step == 3) ? Texel * 5f : Texel * 3f;
                        stretchY = (step == 2) ? 1.13f : (step == 3 ? 1.07f : 1.02f);
                        earPitch = -14f;
                        armLRoll = -36f;
                        armRRoll = 36f;
                        armPitch = 14f;
                        tailYaw = (step % 2 == 0) ? 12f : -12f;
                        cakeTiltX = -5f;
                    }
                    else
                    {
                        // Squishy landing recovery!
                        height = 0f;
                        stretchY = (step == 5) ? 0.82f : (step == 6 ? 1.04f : 0.98f);
                        earRollOut = (step == 5) ? 11f : -2f;
                        tiltZ = (step == 5) ? 4f : (step == 6 ? -3f : 0f);
                        cakeTiltZ = -tiltZ * 1.4f;
                    }
                    break;
                }

                case MotionType.JellyJiggle:
                {
                    // Signature 12-tick (1.0s at 12 FPS) elastic jelly wobble + cake counter-jiggle + sparkle FX!
                    int cycle = frame % 12;
                    if (cycle <= 1)
                    {
                        stretchY = 0.88f;
                        tiltZ = 0f;
                        earRollOut = 7f;
                        cakeTiltZ = 0f;
                    }
                    else if (cycle <= 7)
                    {
                        int s = cycle - 2; // 0..5
                        height = (s == 0 || s == 2) ? Texel : 0f;
                        stretchY = (s % 2 == 0) ? 1.09f : 0.90f;
                        tiltZ = (s % 2 == 0) ? 6.5f : -6.5f;
                        earRollOut = (s % 2 == 0) ? -5f : 10f;
                        armLRoll = (s % 2 == 0) ? -28f : -10f;
                        armRRoll = (s % 2 == 0) ? 10f : 28f;
                        tailYaw = (s % 2 == 0) ? 16f : -16f;
                        // Crown cake counter-sways with juicy 1-tick jelly inertia!
                        cakeTiltZ = -tiltZ * 1.35f;
                        showFx = true;
                        fxFrame = s;
                        if (exprOverride < 0 && s >= 1 && s <= 4) shownExpr = LvdongExpression.Happy;
                    }
                    else
                    {
                        int rem = cycle - 8;
                        stretchY = rem == 0 ? 1.03f : (rem == 1 ? 0.97f : 1.0f);
                        tiltZ = rem == 0 ? 2.5f : (rem == 1 ? -1.5f : 0f);
                        cakeTiltZ = -tiltZ * 1.2f;
                    }
                    break;
                }

                case MotionType.AttackLunge:
                {
                    // 18-tick charge-squash -> integer forward lunge ram -> elastic bounce-back!
                    int cycle = frame % 18;
                    float lungeZ = 0f;
                    if (cycle < 6)
                    {
                        stretchY = cycle < 3 ? 0.88f : 0.80f;
                        lungeZ = -0.10f;
                        earRollOut = 10f;
                        earPitch = -12f;
                        armLRoll = 14f;
                        armRRoll = -14f;
                        cakeTiltX = -8f;
                        if (exprOverride < 0) shownExpr = LvdongExpression.Battle;
                    }
                    else if (cycle < 11)
                    {
                        int s = cycle - 6;
                        lungeZ = s <= 2 ? 0.42f : 0.24f;
                        height = s <= 2 ? Texel * 2f : Texel;
                        stretchY = s == 0 ? 1.12f : (s <= 2 ? 0.94f : 1.02f);
                        earPitch = -18f;
                        armLRoll = -42f;
                        armRRoll = 42f;
                        cakeTiltX = 12f;
                        if (exprOverride < 0) shownExpr = LvdongExpression.Battle;
                    }
                    else
                    {
                        int s = cycle - 11;
                        lungeZ = s == 0 ? 0.08f : 0f;
                        stretchY = s == 0 ? 0.90f : (s == 1 ? 1.04f : 1.0f);
                        cakeTiltX = s == 0 ? -6f : 0f;
                    }
                    transform.localPosition = origin + transform.localRotation * (Vector3.forward * lungeZ);
                    break;
                }

                case MotionType.HitSquashFlat:
                {
                    // Comedic lvdong_05_slurp_flat.png pancake squash-and-rebound hit reaction (24 ticks = 2.0s)!
                    int cycle = frame % 24;
                    if (cycle < 4)
                    {
                        // Normal stance right before bonk
                        stretchY = 1.0f;
                    }
                    else if (cycle < 12)
                    {
                        // SPLAT! Wide flat translucent jelly pancake (0.48x height, ~1.44x wide!) + Hurt (> <) face!
                        int s = cycle - 4;
                        stretchY = s == 0 ? 0.56f : (s <= 5 ? 0.48f : 0.58f);
                        stretchXZ = 1f / Mathf.Sqrt(Mathf.Max(0.32f, stretchY));
                        earRollOut = 26f;
                        armLRoll = -52f;
                        armRRoll = 52f;
                        cakeTiltZ = (s % 2 == 0) ? 7f : -7f;
                        if (exprOverride < 0) shownExpr = LvdongExpression.Hurt;
                    }
                    else if (cycle < 18)
                    {
                        // Elastic jelly spring-up rebound!
                        int s = cycle - 12;
                        height = (s == 1 || s == 2) ? Texel * 3f : (s == 3 ? Texel : 0f);
                        stretchY = s == 0 ? 0.78f : (s == 1 ? 1.18f : (s == 2 ? 1.08f : (s == 3 ? 0.92f : 1.03f)));
                        earPitch = s <= 2 ? -10f : 0f;
                        earRollOut = s == 3 ? 8f : -4f;
                        cakeTiltZ = (s % 2 == 0) ? -5f : 5f;
                        if (exprOverride < 0) shownExpr = s <= 2 ? LvdongExpression.Surprised : defaultExpression;
                    }
                    else
                    {
                        stretchY = 1.0f;
                    }
                    break;
                }

                case MotionType.VictoryCheer:
                {
                    // Joyful 12-tick double-hop victory cheer + raised stubby arms + sparkling jelly FX!
                    int cycle = frame % 12;
                    if (cycle <= 1)
                    {
                        stretchY = 0.88f;
                        armLRoll = -20f;
                        armRRoll = 20f;
                    }
                    else if (cycle <= 7)
                    {
                        int s = cycle - 2; // 0..5
                        height = (s == 0 || s == 1 || s == 3 || s == 4) ? Texel * 3f : Texel;
                        stretchY = (s % 2 == 0) ? 1.10f : 0.96f;
                        tiltZ = (s % 2 == 0) ? -5f : 5f;
                        earRollOut = (s % 2 == 0) ? 8f : -4f;
                        armLRoll = (s % 2 == 0) ? -68f : -46f;
                        armRRoll = (s % 2 == 0) ? 68f : 46f;
                        tailYaw = (s % 2 == 0) ? 18f : -18f;
                        cakeTiltZ = -tiltZ * 1.2f;
                        showFx = true;
                        fxFrame = s;
                        if (exprOverride < 0) shownExpr = (s >= 2 && s <= 4) ? LvdongExpression.Excited : LvdongExpression.Happy;
                    }
                    else
                    {
                        stretchY = cycle == 8 ? 0.92f : 1.0f;
                        armLRoll = cycle == 8 ? -24f : 0f;
                        armRRoll = cycle == 8 ? 24f : 0f;
                        if (exprOverride < 0) shownExpr = LvdongExpression.Happy;
                    }
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    // 16-direction discrete turntable (22.5 deg every 6 ticks = 0.5s at 12 FPS)
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    int beat = (frame / 6) % 2;
                    earRollOut = beat == 1 ? 4f : -2f;
                    tailYaw = beat == 1 ? 8f : -8f;
                    break;
                }
            }

            if (enableEmotionFx && motion != MotionType.JellyJiggle && motion != MotionType.VictoryCheer)
            {
                int cycle = frame % 12;
                showFx = cycle >= 2 && cycle <= 7;
                fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
            }

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, yaw, tiltZ);
                visualRoot.localPosition = Vector3.up * height;
                float width = Mathf.Approximately(stretchXZ, 1f)
                    ? 1f / Mathf.Sqrt(Mathf.Max(0.28f, stretchY))
                    : stretchXZ;
                visualRoot.localScale = new Vector3(width, stretchY, width);
            }

            // Unity LH (+Z roll lifts +X toward +Y):
            // EarL & ArmL are on character's own LEFT (-X in Unity LH when facing +Z) -> +Z roll flares EarL outward / -Z lifts ArmL!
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

            if (crownCakePivot != null)
                crownCakePivot.localRotation = Quaternion.Euler(cakeTiltX, 0f, cakeTiltZ);

            shownExpr = ApplySingleSlotBlink(shownExpr, frame);
            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxFrame);
            BillboardEmotionFx();
        }

        LvdongExpression ApplySingleSlotBlink(LvdongExpression current, int frame)
        {
            if (!autoBlink || exprOverride >= 0) return current;
            if (current == LvdongExpression.Idle ||
                current == LvdongExpression.Surprised ||
                current == LvdongExpression.Battle)
            {
                if ((frame % 42) >= 40) return LvdongExpression.Blink;
            }
            return current;
        }

        void ApplyExpression(LvdongExpression expr)
        {
            if (facePlateRenderer == null) return;
            faceMpb ??= new MaterialPropertyBlock();
            facePlateRenderer.GetPropertyBlock(faceMpb);
            faceMpb.SetFloat(ExprIndexId, (float)expr);
            facePlateRenderer.SetPropertyBlock(faceMpb);
        }

        void ApplyEmotionFx(bool visible, int fxFrame)
        {
            if (emotionFxRenderer == null) return;
            emotionFxRenderer.enabled = visible;
            if (!visible) return;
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
