using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum YuzhulingExpression
    {
        Idle         = 0, // 经典柔和蓝灰圆眼 + 浅冰蓝腮红 + :3 小嘴
        Happy        = 1, // ^ ^ 开心弯眼 + 微笑张嘴（ref 5ba5cf16 新衣图）
        Wink         = 2, // 俏皮单眼 Wink + :3 嘴
        Surprised    = 3, // 圆睁眼 + o 惊讶小嘴
        Sleepy       = 4, // 舒缓闭眼 + 小点嘴
        FlameExcited = 5, // 发光薄荷青星眼 + 兴奋 D 笑
        Dizzy        = 6  // @ @ 蚊香眼 + 波浪晕眩嘴
    }

    public sealed class YuzhulingPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            HoverIdle,
            WispPatrol,
            HappyBob,
            CastFlame,
            HitSquash,
            SleepyFloat,
            TurntableSpin,
            ExpressionOnly
        }

        public MotionType motion = MotionType.HoverIdle;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Floating Ghost Lamb & Articulated Pivots")]
        public Transform visualRoot;
        public Transform floatRoot;
        public Transform earLPivot;
        public Transform earRPivot;
        public Transform hornLPivot;
        public Transform hornRPivot;
        public Transform contactShadow;

        [Header("12 FPS Secondary Ribbons & FlameBoss Orbiting Wisps")]
        public PixelSpringBone ribbonLSpring;
        public PixelSpringBone ribbonRSpring;
        public PixelFloatingFollowNode wispLFloatNode;
        public PixelFloatingFollowNode wispRFloatNode;
        public Transform wispOrbitRoot;

        [Header("Floating Height & Shadow Scaling")]
        [Tooltip("Local Y of FloatRoot above floor (0.20~0.32m legless ghost-lamb hover band).")]
        public float hoverBaseY = 0.23f;
        public Vector3 contactShadowBaseScale = new Vector3(0.50f, 0.46f, 1f);

        [Header("Expression, Single-Slot Blink & 12 FPS Ghost-Flame Wisp FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public YuzhulingExpression defaultExpression = YuzhulingExpression.Idle;
        public bool enableEmotionFx;
        public bool autoBlink = true;
        public float baseYaw;
        public float phaseOffset;

        private static readonly int ExprIndexId = Shader.PropertyToID("_ExprIndex");
        private static readonly int FrameIndexId = Shader.PropertyToID("_FrameIndex");
        private const int BlinkAtlasSlot = 7;

        private Vector3 origin;
        private MaterialPropertyBlock faceMpb;
        private MaterialPropertyBlock fxMpb;
        private int exprOverride = -1;
        private MotionType showcaseDefaultMotion;
        private bool cachedDefaults;

        private static readonly string[] SandboxMotionLabels =
        {
            "0 悬浮待机", "1 幽焰巡航", "2 开心摇摆", "3 释放鬼火",
            "4 受击压扁", "5 瞌睡浮游", "6 16向转台", "7 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 经典待机", "1 ^▽^开心", "2 俏皮Wink", "3 惊讶",
            "4 困倦打盹", "5 幽焰兴奋", "6 @@蚊香"
        };

        public string MascotSpeciesId => "Yuzhuling";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "幽焰粒子FX";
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
            motion = MotionType.HoverIdle;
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
        public void SetSpecialToggleB(bool enabled) => autoBlink = enabled;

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
            ApplyExpression(defaultExpression, false);
            ApplyEmotionFx(false, 0);
        }

        void CacheDefaults()
        {
            if (cachedDefaults) return;
            showcaseDefaultMotion = motion;
            cachedDefaults = true;
        }

        void ResetSecondaryNodes()
        {
            if (ribbonLSpring != null) ribbonLSpring.ResetState();
            if (ribbonRSpring != null) ribbonRSpring.ResetState();
            if (wispLFloatNode != null) wispLFloatNode.ResetState();
            if (wispRFloatNode != null) wispRFloatNode.ResetState();
        }

        public void SetClockFps(int fps)
        {
            clock.fps = fps;
            clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            if (ribbonLSpring != null) ribbonLSpring.SetClockFps(fps);
            if (ribbonRSpring != null) ribbonRSpring.SetClockFps(fps);
            if (wispLFloatNode != null)
            {
                wispLFloatNode.clock.fps = fps;
                wispLFloatNode.clock.timeMode = clock.timeMode;
                wispLFloatNode.QuantizeTo12Fps = fps < 60;
            }
            if (wispRFloatNode != null)
            {
                wispRFloatNode.clock.fps = fps;
                wispRFloatNode.clock.timeMode = clock.timeMode;
                wispRFloatNode.QuantizeTo12Fps = fps < 60;
            }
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
                0 => MotionType.HoverIdle,
                1 => MotionType.WispPatrol,
                2 => MotionType.HappyBob,
                3 => MotionType.CastFlame,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (YuzhulingExpression)Mathf.Clamp(index, 0, 6), false);
        }

        public int CycleExpressionIndex()
        {
            int next = ((exprOverride < 0 ? (int)defaultExpression : exprOverride) + 1) % 7;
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
            float hoverOffset = 0f;
            float stretchY = 1f;
            float stretchXZ = 1f;
            float yaw = baseYaw;
            float pitchX = 0f;
            float tiltZ = 0f;
            float earTwitchUp = 0f;
            float hornPulse = 1.0f;
            bool showFx = false;
            int fxFrame = 0;

            YuzhulingExpression shownExpr = exprOverride >= 0
                ? (YuzhulingExpression)Mathf.Clamp(exprOverride, 0, 6)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                }
                ApplyFloatPose(hoverBaseY, 0f, baseYaw, 0f, 1f, 1f);
                ApplyEarsHornsAndWisps(0f, 1.0f, frame, t);
                ApplyExpression(shownExpr, ShouldBlink(shownExpr, frame));
                ApplyEmotionFx(showFx, fxFrame);
                BillboardEmotionFx();
                return;
            }

            switch (motion)
            {
                case MotionType.HoverIdle:
                {
                    // Ethereal 12 FPS breathing hover (0.20~0.30m above ground!) + subtle lamb-ear twitch + flame-horn pulse
                    float bob = Mathf.Sin(t * 2.25f);
                    hoverOffset = Mathf.Round((bob * 0.042f) / Texel) * Texel;
                    stretchY = 1.0f + Mathf.Round(bob * 2f) * 0.016f;
                    tiltZ = ((frame / 6) % 2 == 0) ? 2.5f : -2.5f;
                    // Occasional cute lamb ear twitch!
                    int twitchCycle = frame % 28;
                    earTwitchUp = (twitchCycle == 4 || twitchCycle == 6) ? 10f : (twitchCycle == 5 ? -4f : (bob > 0.3f ? 4f : -2f));
                    int pBeat = (frame / 3) % 4;
                    hornPulse = pBeat == 1 ? 1.07f : (pBeat == 3 ? 0.96f : 1.0f);
                    break;
                }

                case MotionType.WispPatrol:
                {
                    // Layer 1 smooth aerial drift; Layer 2 strict 12 FPS 16-dir facing + trailing dual white ribbons!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 0.95f) * 0.74f, 0f, Mathf.Cos(u * 0.95f) * 0.28f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 0.95f) * 0.74f, -Mathf.Sin(t * 0.95f) * 0.28f) * Mathf.Rad2Deg, 22.5f);

                    int step = (frame / 2) % 4;
                    hoverOffset = step == 1 ? Texel * 3f : (step == 3 ? -Texel : Texel);
                    stretchY = step == 1 ? 1.04f : (step == 3 ? 0.97f : 1.0f);
                    pitchX = 9.5f;
                    tiltZ = (frame / 4) % 2 == 0 ? 5.0f : -5.0f;
                    earTwitchUp = step == 1 ? 12f : -6f;
                    hornPulse = (step % 2 == 0) ? 1.06f : 0.98f;
                    break;
                }

                case MotionType.HappyBob:
                {
                    // Cheerful 12-tick lamb bounce + happy ear wiggle + orbiting WispFX!
                    int cycle = frame % 12;
                    if (cycle <= 1)
                    {
                        hoverOffset = -Texel;
                        stretchY = 0.91f;
                        earTwitchUp = -8f;
                    }
                    else if (cycle <= 7)
                    {
                        int s = cycle - 2;
                        hoverOffset = (s % 2 == 0) ? Texel * 3f : Texel;
                        stretchY = (s % 2 == 0) ? 1.07f : 0.96f;
                        tiltZ = (s % 2 == 0) ? -7.0f : 7.0f;
                        earTwitchUp = (s % 2 == 0) ? 16f : -4f;
                        hornPulse = (s % 2 == 0) ? 1.11f : 0.98f;
                        showFx = true;
                        fxFrame = Mathf.Clamp(s, 0, 5);
                        if (exprOverride < 0) shownExpr = YuzhulingExpression.Happy;
                    }
                    else
                    {
                        hoverOffset = 0f;
                        stretchY = 1.0f;
                        tiltZ = cycle == 8 ? -3f : 0f;
                        if (exprOverride < 0) shownExpr = YuzhulingExpression.Happy;
                    }
                    break;
                }

                case MotionType.CastFlame:
                {
                    // 18-tick spectral ghost-flame cast: gather energy -> rise + flare horns + FlameExcited + WispFX burst!
                    int cycle = frame % 18;
                    if (cycle < 6)
                    {
                        hoverOffset = -Texel * 2f;
                        stretchY = cycle < 3 ? 0.90f : 0.84f;
                        pitchX = 8f;
                        earTwitchUp = -10f;
                        hornPulse = 0.92f + cycle * 0.04f;
                        if (exprOverride < 0) shownExpr = YuzhulingExpression.Idle;
                    }
                    else if (cycle < 13)
                    {
                        int s = cycle - 6;
                        hoverOffset = s <= 3 ? Texel * 4f : Texel * 2f;
                        stretchY = s == 0 ? 1.11f : (s <= 3 ? 1.05f : 1.0f);
                        pitchX = -9f;
                        tiltZ = (s % 2 == 0) ? 4f : -4f;
                        earTwitchUp = 18f;
                        hornPulse = (s % 2 == 0) ? 1.24f : 1.14f;
                        showFx = s < 6;
                        fxFrame = Mathf.Clamp(s, 0, 5);
                        if (exprOverride < 0) shownExpr = YuzhulingExpression.FlameExcited;
                    }
                    else
                    {
                        int s = cycle - 13;
                        hoverOffset = s == 0 ? Texel : 0f;
                        stretchY = s == 0 ? 0.96f : 1.0f;
                        hornPulse = 1.04f;
                    }
                    break;
                }

                case MotionType.HitSquash:
                {
                    // 24-tick fluffy wool squash & dizzy float rebound!
                    int cycle = frame % 24;
                    if (cycle < 4)
                    {
                        hoverOffset = 0f;
                    }
                    else if (cycle < 10)
                    {
                        int s = cycle - 4;
                        hoverOffset = s <= 3 ? -Texel * 5f : -Texel * 2f;
                        stretchY = s <= 2 ? 0.72f : 0.86f;
                        stretchXZ = 1.05f / Mathf.Sqrt(Mathf.Max(0.42f, stretchY));
                        tiltZ = (s % 2 == 0) ? 13f : -13f;
                        earTwitchUp = 24f;
                        hornPulse = 0.86f;
                        if (exprOverride < 0) shownExpr = YuzhulingExpression.Surprised;
                    }
                    else if (cycle < 20)
                    {
                        int s = cycle - 10;
                        hoverOffset = (s <= 1) ? Texel * 2f : 0f;
                        stretchY = s == 0 ? 1.10f : (s == 2 ? 0.92f : 1.0f);
                        tiltZ = (s % 2 == 0) ? -9f : 9f;
                        earTwitchUp = (s % 2 == 0) ? -10f : 12f;
                        if (exprOverride < 0) shownExpr = YuzhulingExpression.Dizzy;
                    }
                    break;
                }

                case MotionType.SleepyFloat:
                {
                    float slowBob = Mathf.Sin(t * 1.40f);
                    hoverOffset = Mathf.Round((slowBob * 0.032f - 0.015f) / Texel) * Texel;
                    stretchY = slowBob > 0f ? 1.025f : 0.965f;
                    tiltZ = Mathf.Round(Mathf.Cos(t * 1.40f) * 2f) * 3.0f;
                    earTwitchUp = -12f;
                    hornPulse = 0.94f + (slowBob > 0f ? 0.05f : 0f);
                    if (exprOverride < 0) shownExpr = YuzhulingExpression.Sleepy;
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    yaw = baseYaw + PixelGrid.Angle((frame / 5) * 22.5f, 22.5f);
                    hoverOffset = ((frame / 4) % 2 == 0) ? Texel : 0f;
                    hornPulse = ((frame / 3) % 2 == 0) ? 1.06f : 0.98f;
                    break;
                }
            }

            if (enableEmotionFx && !showFx)
            {
                int fxCycle = frame % 12;
                showFx = fxCycle >= 2 && fxCycle <= 7;
                fxFrame = Mathf.Clamp(fxCycle - 2, 0, 5);
            }

            float finalHoverY = Mathf.Max(0.12f, hoverBaseY + hoverOffset);
            ApplyFloatPose(finalHoverY, pitchX, yaw, tiltZ, stretchY, stretchXZ);
            ApplyEarsHornsAndWisps(earTwitchUp, hornPulse, frame, t);
            ApplyExpression(shownExpr, ShouldBlink(shownExpr, frame));
            ApplyEmotionFx(showFx, fxFrame);
            BillboardEmotionFx();
        }

        bool ShouldBlink(YuzhulingExpression current, int frame)
        {
            if (!autoBlink) return false;
            if (current != YuzhulingExpression.Idle) return false;
            return (frame % 48) >= 46;
        }

        void ApplyFloatPose(float floatY, float pitchX, float yaw, float tiltZ, float stretchY, float stretchXZ)
        {
            if (visualRoot != null)
            {
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.Euler(0f, yaw, 0f);
                visualRoot.localScale = Vector3.one;
            }

            if (floatRoot != null)
            {
                floatRoot.localPosition = new Vector3(0f, floatY, 0f);
                floatRoot.localRotation = Quaternion.Euler(pitchX, 0f, tiltZ);
                float xz = Mathf.Approximately(stretchXZ, 1f)
                    ? 1f / Mathf.Sqrt(Mathf.Max(0.35f, stretchY))
                    : stretchXZ;
                floatRoot.localScale = new Vector3(xz, stretchY, xz);
            }

            if (contactShadow != null)
            {
                float heightRatio = Mathf.Clamp(hoverBaseY / Mathf.Max(0.10f, floatY), 0.72f, 1.32f);
                contactShadow.localScale = new Vector3(
                    contactShadowBaseScale.x * heightRatio,
                    contactShadowBaseScale.y * heightRatio,
                    1f);
            }
        }

        void ApplyEarsHornsAndWisps(float earTwitchUp, float hornPulse, int frame, float sampledTime)
        {
            // Unity LH: EarL at -X (lifting up = -Z roll), EarR at +X (lifting up = +Z roll)
            if (earLPivot != null)
                earLPivot.localRotation = Quaternion.Euler(0f, 0f, -earTwitchUp);
            if (earRPivot != null)
                earRPivot.localRotation = Quaternion.Euler(0f, 0f, earTwitchUp);

            // Ghost-flame horns gently pulse in Y & sway slightly at 12 FPS
            Vector3 hornScale = new Vector3(1f / Mathf.Sqrt(Mathf.Max(0.5f, hornPulse)), hornPulse, 1f / Mathf.Sqrt(Mathf.Max(0.5f, hornPulse)));
            float hornSway = ((frame / 4) % 2 == 0) ? 2.5f : -2.5f;
            if (hornLPivot != null)
            {
                hornLPivot.localScale = hornScale;
                hornLPivot.localRotation = Quaternion.Euler(0f, 0f, hornSway);
            }
            if (hornRPivot != null)
            {
                hornRPivot.localScale = hornScale;
                hornRPivot.localRotation = Quaternion.Euler(0f, 0f, -hornSway);
            }

            // Optional FlameBoss twin orbiting ghost-flame wisps (12 FPS gentle orbit around body!)
            if (wispOrbitRoot != null)
            {
                float orbitYaw = PixelGrid.Angle(sampledTime * 54f, 15f);
                wispOrbitRoot.localRotation = Quaternion.Euler(0f, orbitYaw, 0f);
            }
        }

        void ApplyExpression(YuzhulingExpression expr, bool blinking)
        {
            if (facePlateRenderer == null) return;
            if (faceMpb == null) faceMpb = new MaterialPropertyBlock();
            facePlateRenderer.GetPropertyBlock(faceMpb);
            faceMpb.SetFloat(ExprIndexId, blinking ? BlinkAtlasSlot : (int)expr);
            facePlateRenderer.SetPropertyBlock(faceMpb);
        }

        void ApplyEmotionFx(bool visible, int frameIndex)
        {
            if (emotionFxRenderer == null) return;
            emotionFxRenderer.enabled = visible;
            if (!visible) return;
            if (fxMpb == null) fxMpb = new MaterialPropertyBlock();
            emotionFxRenderer.GetPropertyBlock(fxMpb);
            fxMpb.SetFloat(FrameIndexId, Mathf.Clamp(frameIndex, 0, 5));
            emotionFxRenderer.SetPropertyBlock(fxMpb);
        }

        void BillboardEmotionFx()
        {
            if (emotionFxRenderer == null || !emotionFxRenderer.enabled) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 toCam = cam.transform.position - emotionFxRenderer.transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.0001f)
                emotionFxRenderer.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
        }
    }
}
