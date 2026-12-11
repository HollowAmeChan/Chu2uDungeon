using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum YatuanziExpression
    {
        SmugDefault    = 0, // 1:1 官图核心奸诈脸（半眯斜挑亮金眼 + 小圆眉 + 波浪坏笑嘴 + 鼓腮C线）
        EvilGrin       = 1, // 更阴险的弯月金弧眼 + 露齿坏笑
        SchemingSquint = 2, // 打坏主意眯眯眼 + 歪嘴偷笑
        GloatLaugh     = 3, // > ▽ < 金芯幸灾乐祸大笑
        ShockedCaught  = 4, // 干坏事被抓包瞪大惊恐眼 O_O
        FakeInnocent   = 5, // 装无辜水灵圆大金眼 + :3
        HurtDizzy      = 6, // 挨打转圈 @@ 蚊香眼 + 委屈波浪嘴
        AngryHiss      = 7  // 气急败坏皱眉露小尖牙
    }

    public sealed class YatuanziPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            HoverSmug,
            FlyPatrol,
            GloatSpin,
            DiveHeadbutt,
            HitBounce,
            VictoryFlap,
            TurntableSpin,
            ExpressionOnly
        }

        public MotionType motion = MotionType.HoverSmug;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Floating Orb & Articulated Pivots")]
        public Transform visualRoot;
        public Transform orbRoot;
        public Transform haloPivot;
        public Transform wingLPivot;
        public Transform wingRPivot;
        public Transform tailPivot;
        public Transform contactShadow;

        [Header("Floating Height & Secondary 12 FPS Physics")]
        [Tooltip("Local Y of OrbRoot above floor (0.50m center - 0.204m radius = ~0.30m floating gap).")]
        public float hoverCenterY = 0.50f;
        public Vector3 contactShadowBaseScale = new Vector3(0.46f, 0.42f, 1f);
        public PixelFloatingFollowNode haloFloatNode;
        public PixelSpringBone tailSpringBone;

        [Header("Expression & 12 FPS Pixel FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public Material smugSparkFxMaterial;
        public Material dizzyFxMaterial;
        public YatuanziExpression defaultExpression = YatuanziExpression.SmugDefault;
        public bool enableEmotionFx;
        public bool turboFlap;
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
            "0 浮空奸笑", "1 扇翅巡航", "2 得意转圈", "3 俯冲头槌",
            "4 挨打弹飞", "5 欢呼扑扇", "6 16向转台", "7 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 招牌奸笑", "1 腹黑坏笑", "2 眯眼偷笑", "3 >▽<嘲笑",
            "4 O_O抓包", "5 装无辜", "6 @@蚊香", "7 气急露牙"
        };

        public string MascotSpeciesId => "Yatuanzi";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "坏笑/眩晕FX";
        public bool SpecialToggleA => enableEmotionFx;
        public bool HasSpecialToggleB => true;
        public string SpecialToggleBLabel => "高频扑扇";
        public bool SpecialToggleB => turboFlap;
        public Transform VisualRootTransform => visualRoot != null ? visualRoot : transform;

        public string[] GetMotionLabels() => SandboxMotionLabels;
        public string[] GetExpressionLabels() => SandboxExpressionLabels;

        public void PrepareForSandbox()
        {
            CacheDefaults();
            baseYaw = 0f;
            phaseOffset = 0f;
            motion = MotionType.HoverSmug;
            origin = Vector3.zero;
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ResetSecondaryNodes();
        }

        public void SetMotionIndex(int motionIndex)
        {
            CacheDefaults();
            motion = (MotionType)Mathf.Clamp(motionIndex, 0, SandboxMotionLabels.Length - 1);
            transform.localPosition = origin;
            transform.localRotation = Quaternion.identity;
        }

        public void SetSpecialToggleA(bool enabled) => enableEmotionFx = enabled;
        public void SetSpecialToggleB(bool enabled) => turboFlap = enabled;

        public void SyncOriginLocalPosition(Vector3 localOrigin)
        {
            origin = localOrigin;
            transform.localPosition = localOrigin;
            ResetSecondaryNodes();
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

        void ResetSecondaryNodes()
        {
            if (haloFloatNode != null) haloFloatNode.ResetState();
            if (tailSpringBone != null) tailSpringBone.ResetState();
        }

        public void SetClockFps(int fps)
        {
            clock.fps = fps;
            clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            if (haloFloatNode != null)
            {
                haloFloatNode.clock.fps = fps;
                haloFloatNode.clock.timeMode = clock.timeMode;
                haloFloatNode.QuantizeTo12Fps = fps < 60;
            }
            if (tailSpringBone != null)
                tailSpringBone.SetClockFps(fps);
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
                0 => MotionType.HoverSmug,
                1 => MotionType.FlyPatrol,
                2 => MotionType.VictoryFlap,
                3 => MotionType.DiveHeadbutt,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (YatuanziExpression)Mathf.Clamp(index, 0, 7));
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
            float hoverOffset = 0f;
            float stretchY = 1f;
            float stretchXZ = 1f;
            float yaw = baseYaw;
            float pitchX = 0f;
            float tiltZ = 0f;
            float wingFlapUp = 0f;    // positive lifts wings UP (WingL -Z, WingR +Z in Unity LH!)
            float wingSweepBack = 0f; // positive sweeps wings BACK (WingL -Y, WingR +Y in Unity LH!)
            float tailYaw = 0f;
            float tailPitch = 0f;
            bool showFx = false;
            bool useDizzyFx = false;
            int fxFrame = 0;

            YatuanziExpression shownExpr = exprOverride >= 0
                ? (YatuanziExpression)Mathf.Clamp(exprOverride, 0, 7)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                    useDizzyFx = shownExpr == YatuanziExpression.HurtDizzy || shownExpr == YatuanziExpression.ShockedCaught;
                }
                ApplyOrbPose(hoverCenterY, 0f, baseYaw, 0f, 1f, 1f);
                ApplyWingsAndTail(0f, 0f, 0f, 0f);
                ApplyExpression(shownExpr);
                ApplyEmotionFx(showFx, fxFrame, useDizzyFx);
                BillboardEmotionFx();
                return;
            }

            switch (motion)
            {
                case MotionType.HoverSmug:
                {
                    // Leisurely 12 FPS smug floating bob (orb bottom oscillates 0.275m .. 0.335m -> exact integer texels!)
                    int step = (frame / 2) % 8;
                    int[] bobTexels = { 0, 1, 2, 2, 1, 0, -1, -1 };
                    hoverOffset = bobTexels[step] * Texel;
                    stretchY = (step == 6 || step == 7) ? 0.96f : ((step == 2 || step == 3) ? 1.03f : 1.0f);
                    tiltZ = (step <= 3) ? 3.5f : -3.5f;

                    // Relaxed bat-wing beat (or brisk rapid beat when turboFlap is toggled!)
                    int flapStep = turboFlap ? (frame % 4) : ((frame / 2) % 4);
                    float[] flapCurve = { 24f, 6f, -18f, 4f };
                    wingFlapUp = flapCurve[flapStep];
                    wingSweepBack = flapStep == 2 ? 10f : -4f;
                    tailYaw = (step % 4 < 2) ? 11f : -11f;
                    tailPitch = (step == 2 || step == 3) ? -6f : 4f;
                    break;
                }

                case MotionType.FlyPatrol:
                {
                    // Layer 1: smooth XZ aerial orbit; Layer 2: strict 12 FPS 16-dir facing + brisk wing flapping!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 1.05f) * 0.78f, 0f, Mathf.Cos(u * 1.05f) * 0.30f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 1.05f) * 0.78f, -Mathf.Sin(t * 1.05f) * 0.30f) * Mathf.Rad2Deg, 22.5f);

                    int flap = frame % 4;
                    hoverOffset = (flap == 1 || flap == 2) ? Texel * 2f : (flap == 0 ? Texel : 0f);
                    stretchY = (flap == 1) ? 1.05f : (flap == 3 ? 0.96f : 1.0f);
                    pitchX = 11f; // cheeky forward flight lean!
                    tiltZ = (frame / 4) % 2 == 0 ? 5.5f : -5.5f;
                    wingFlapUp = flap switch { 0 => 34f, 1 => -4f, 2 => -28f, _ => 10f };
                    wingSweepBack = flap == 2 ? 16f : 4f;
                    tailPitch = 14f;
                    tailYaw = (flap % 2 == 0) ? 14f : -14f;
                    break;
                }

                case MotionType.GloatSpin:
                {
                    // Mischievous 16-tick gloating pirouette + cheeky wing rub/clap + SmugSparkFX!
                    int cycle = frame % 16;
                    if (cycle < 8)
                    {
                        // Discrete 12 FPS smug spin (45 deg steps = 1 full 360 deg gloat spin!)
                        yaw = baseYaw + PixelGrid.Angle(cycle * 45f, 22.5f);
                        hoverOffset = (cycle % 2 == 0) ? Texel * 3f : Texel * 2f;
                        stretchY = (cycle % 2 == 0) ? 1.06f : 0.96f;
                        tiltZ = (cycle % 2 == 0) ? 7f : -7f;
                        wingFlapUp = (cycle % 2 == 0) ? 30f : -16f;
                        wingSweepBack = -14f; // wings flutter forward cheekily!
                        tailYaw = 18f;
                        if (exprOverride < 0) shownExpr = YatuanziExpression.EvilGrin;
                    }
                    else
                    {
                        // Smug victory hover wobble + rapid cheeky wing pats!
                        int s = cycle - 8;
                        hoverOffset = (s % 2 == 0) ? Texel * 2f : Texel;
                        tiltZ = (s % 2 == 0) ? -6.5f : 6.5f;
                        stretchY = (s % 2 == 0) ? 1.04f : 0.95f;
                        wingFlapUp = (s % 2 == 0) ? 26f : -14f;
                        wingSweepBack = (s % 2 == 0) ? -18f : 4f;
                        tailYaw = (s % 2 == 0) ? 16f : -16f;
                        showFx = s < 6;
                        fxFrame = Mathf.Clamp(s, 0, 5);
                        if (exprOverride < 0) shownExpr = YatuanziExpression.GloatLaugh;
                    }
                    break;
                }

                case MotionType.DiveHeadbutt:
                {
                    // 18-tick aerial dive headbutt: ascend & charge -> low swoop ram -> smug rebound!
                    int cycle = frame % 18;
                    float lungeZ = 0f;
                    if (cycle < 6)
                    {
                        // Wind-up: climb higher (+3 texels -> orb bottom ~0.35m), tilt back, rapid wing charge
                        hoverOffset = (cycle < 3) ? Texel * 2f : Texel * 3f;
                        lungeZ = -0.12f;
                        pitchX = -14f;
                        stretchY = 0.91f;
                        wingFlapUp = (cycle % 2 == 0) ? 36f : -18f;
                        wingSweepBack = -8f;
                        tailPitch = -14f;
                        if (exprOverride < 0)
                            shownExpr = cycle < 3 ? YatuanziExpression.SchemingSquint : YatuanziExpression.AngryHiss;
                    }
                    else if (cycle < 11)
                    {
                        // Swooping headbutt ram! Drops lower (-4 texels -> ContactShadow expands visibly!)
                        int s = cycle - 6;
                        lungeZ = s <= 2 ? 0.44f : 0.24f;
                        hoverOffset = s <= 2 ? -Texel * 4f : -Texel * 2f;
                        pitchX = s <= 2 ? 24f : 10f;
                        stretchY = s == 0 ? 1.09f : (s <= 2 ? 0.90f : 1.02f);
                        wingFlapUp = 16f;
                        wingSweepBack = 32f; // swept sharply back in dive!
                        tailPitch = 22f;
                        if (exprOverride < 0) shownExpr = YatuanziExpression.AngryHiss;
                    }
                    else
                    {
                        // Bouncy recovery back to smug hover
                        int s = cycle - 11;
                        lungeZ = s == 0 ? 0.08f : 0f;
                        hoverOffset = s <= 1 ? Texel : (s == 2 ? Texel * 2f : 0f);
                        pitchX = s == 0 ? -8f : 0f;
                        stretchY = s == 0 ? 0.92f : (s == 1 ? 1.05f : 1.0f);
                        wingFlapUp = (s % 2 == 0) ? 24f : -12f;
                        if (exprOverride < 0)
                            shownExpr = s <= 3 ? YatuanziExpression.GloatLaugh : defaultExpression;
                    }
                    transform.localPosition = origin + transform.localRotation * (Vector3.forward * lungeZ);
                    break;
                }

                case MotionType.HitBounce:
                {
                    // 24-tick comedic hit reaction: slammed down -> rubber-ball tumble bounce -> @@ dizzy hover!
                    int cycle = frame % 24;
                    if (cycle < 4)
                    {
                        hoverOffset = 0f;
                        wingFlapUp = (cycle % 2 == 0) ? 14f : -10f;
                    }
                    else if (cycle < 10)
                    {
                        // SPLAT bounce near ground (orb bottom ~0.09m -> shadow enlarges sharply!)
                        int s = cycle - 4;
                        hoverOffset = s <= 3 ? -Texel * 11f : -Texel * 5f;
                        stretchY = s <= 2 ? 0.74f : 0.88f;
                        stretchXZ = 1f / Mathf.Sqrt(Mathf.Max(0.45f, stretchY));
                        tiltZ = (s % 2 == 0) ? 18f : -18f;
                        pitchX = -12f;
                        wingFlapUp = 42f;
                        wingSweepBack = -20f;
                        if (exprOverride < 0) shownExpr = YatuanziExpression.ShockedCaught;
                    }
                    else if (cycle < 20)
                    {
                        // Tumble-rebound back into mid-air with orbiting DizzyFX stars!
                        int s = cycle - 10;
                        hoverOffset = (s == 0 || s == 1) ? Texel * 2f : ((s == 2 || s == 3) ? -Texel * 3f : 0f);
                        stretchY = s == 0 ? 1.12f : (s == 2 ? 0.90f : 1.0f);
                        tiltZ = (s % 2 == 0) ? -14f : 14f;
                        pitchX = (s % 2 == 0) ? 8f : -8f;
                        wingFlapUp = (s % 2 == 0) ? -24f : 26f;
                        tailYaw = (s % 2 == 0) ? 20f : -20f;
                        showFx = s >= 2 && s <= 7;
                        useDizzyFx = true;
                        fxFrame = Mathf.Clamp(s - 2, 0, 5);
                        if (exprOverride < 0) shownExpr = YatuanziExpression.HurtDizzy;
                    }
                    else
                    {
                        hoverOffset = 0f;
                        wingFlapUp = (cycle % 2 == 0) ? 16f : -12f;
                    }
                    break;
                }

                case MotionType.VictoryFlap:
                {
                    // 12-tick joyous high-hover victory flapping + SmugSparkFX!
                    int cycle = frame % 12;
                    int s = cycle % 6;
                    hoverOffset = (s == 1 || s == 2 || s == 4) ? Texel * 3f : Texel * 2f;
                    stretchY = (s % 2 == 0) ? 1.07f : 0.95f;
                    tiltZ = (cycle < 6) ? 6.5f : -6.5f;
                    wingFlapUp = (cycle % 2 == 0) ? 38f : -22f;
                    wingSweepBack = (cycle % 2 == 0) ? -8f : 10f;
                    tailYaw = (cycle % 2 == 0) ? 18f : -18f;
                    showFx = cycle >= 1 && cycle <= 10;
                    useDizzyFx = false;
                    fxFrame = (cycle - 1) % 6;
                    if (exprOverride < 0) shownExpr = YatuanziExpression.GloatLaugh;
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    // 16-direction discrete turntable (22.5 deg every 6 ticks = 0.5s at 12 FPS)
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    int beat = (frame / 3) % 4;
                    hoverOffset = (beat == 1 || beat == 2) ? Texel : 0f;
                    wingFlapUp = beat switch { 0 => 20f, 1 => 4f, 2 => -14f, _ => 4f };
                    tailYaw = (beat < 2) ? 10f : -10f;
                    break;
                }
            }

            if (enableEmotionFx && motion != MotionType.GloatSpin && motion != MotionType.HitBounce && motion != MotionType.VictoryFlap)
            {
                int cycle = frame % 12;
                showFx = cycle >= 2 && cycle <= 7;
                fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                useDizzyFx = shownExpr == YatuanziExpression.HurtDizzy || shownExpr == YatuanziExpression.ShockedCaught;
            }

            if (turboFlap && motion != MotionType.DiveHeadbutt && motion != MotionType.HitBounce)
            {
                int tf = frame % 2;
                wingFlapUp = tf == 0 ? 36f : -24f;
                wingSweepBack = tf == 0 ? -6f : 12f;
            }

            float finalHoverY = Mathf.Max(0.24f, hoverCenterY + hoverOffset);
            ApplyOrbPose(finalHoverY, pitchX, yaw, tiltZ, stretchY, stretchXZ);
            ApplyWingsAndTail(wingFlapUp, wingSweepBack, tailPitch, tailYaw);

            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxFrame, useDizzyFx);
            BillboardEmotionFx();
        }

        void ApplyOrbPose(float orbY, float pitchX, float yaw, float tiltZ, float stretchY, float stretchXZ)
        {
            float width = Mathf.Approximately(stretchXZ, 1f)
                ? 1f / Mathf.Sqrt(Mathf.Max(0.36f, stretchY))
                : stretchXZ;

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, yaw, 0f);
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localScale = Vector3.one;
            }

            if (orbRoot != null)
            {
                orbRoot.localPosition = new Vector3(0f, orbY, 0f);
                orbRoot.localRotation = Quaternion.Euler(pitchX, 0f, tiltZ);
                orbRoot.localScale = new Vector3(width, stretchY, width);
            }

            // Ground contact shadow inversely scales with levitation height to make 0.25~0.35m flight unmistakable!
            if (contactShadow != null)
            {
                float heightDelta = orbY - hoverCenterY;
                float shadowMul = Mathf.Clamp(1.0f - heightDelta * 1.45f, 0.72f, 1.26f) * Mathf.Lerp(1f, width, 0.45f);
                contactShadow.localScale = new Vector3(
                    contactShadowBaseScale.x * shadowMul,
                    contactShadowBaseScale.y * shadowMul,
                    1f);
            }
        }

        void ApplyWingsAndTail(float flapUpDeg, float sweepBackDeg, float tailPitchDeg, float tailYawDeg)
        {
            // Unity LH (+Z rotates +X toward +Y):
            // WingL sits at -X -> -Z lifts WingL UP, -Y sweeps WingL BACK!
            // WingR sits at +X -> +Z lifts WingR UP, +Y sweeps WingR BACK!
            if (wingLPivot != null)
                wingLPivot.localRotation = Quaternion.Euler(0f, -sweepBackDeg, -flapUpDeg);
            if (wingRPivot != null)
                wingRPivot.localRotation = Quaternion.Euler(0f, sweepBackDeg, flapUpDeg);

            if (tailPivot != null)
                tailPivot.localRotation = Quaternion.Euler(tailPitchDeg, tailYawDeg, 0f);
        }

        void ApplyExpression(YatuanziExpression expr)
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
            Material desired = useDizzy ? dizzyFxMaterial : smugSparkFxMaterial;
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
