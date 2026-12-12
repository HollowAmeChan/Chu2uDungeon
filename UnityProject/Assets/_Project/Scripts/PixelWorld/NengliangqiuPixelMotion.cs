using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum NengliangqiuExpression
    {
        Idle         = 0, // 经典深蓝竖豆眼 + Z/N 纹粉圆腮红 + 蓝微笑嘴（1:1 官方原设）
        Happy        = 1, // 开心 ^ ^ 蓝弯眼 + 亮粉腮红 + 开心笑嘴
        FlashExcited = 2, // 叮！猛地一亮星光大眼 + 兴奋 D 嘴
        Wink         = 3, // 俏皮单眼 Wink + 微笑嘴
        Sleepy       = 4, // 节能困倦 u u 闭眼 + 淡腮红 + 小点嘴
        Dizzy        = 5, // 短路频闪 @@ 蚊香眼 + 波浪嘴
        Surprised    = 6, // 惊讶圆睁眼 + o 嘴
        Blink        = 7  // 干净水平 — — 自动眨眼槽
    }

    public sealed class NengliangqiuPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            HoverGlow,
            FlyPatrol,
            FlashBurst,
            HappyBob,
            HitFlicker,
            SleepyDim,
            TurntableSpin,
            ExpressionOnly
        }

        public MotionType motion = MotionType.HoverGlow;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Floating Bulb & Articulated Pivots")]
        public Transform visualRoot;
        public Transform bulbRoot;
        public Transform footLPivot;
        public Transform footRPivot;
        public Transform antennaPivot;
        public Transform contactShadow;

        [Header("Floating Height & Secondary 12 FPS Physics")]
        [Tooltip("Local Y of BulbRoot above floor (hover bottom band ~0.24..0.36m).")]
        public float hoverBaseY = 0.28f;
        public Vector3 contactShadowBaseScale = new Vector3(0.46f, 0.42f, 1f);
        public PixelSpringBone antennaSpringBone;

        [Header("Bulb Glow Renderers (Zero-GC Flash Pulse)")]
        public Renderer[] glowRenderers;

        [Header("Expression & 12 FPS Flash Spark FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public NengliangqiuExpression defaultExpression = NengliangqiuExpression.Idle;
        public bool autoBlink = true;
        public bool enableEmotionFx;
        public bool overdriveGlow;
        public float baseYaw;
        public float phaseOffset;

        private static readonly int ExprIndexId = Shader.PropertyToID("_ExprIndex");
        private static readonly int FrameIndexId = Shader.PropertyToID("_FrameIndex");
        private static readonly int FlashBoostId = Shader.PropertyToID("_FlashBoost");

        private Vector3 origin;
        private MaterialPropertyBlock faceMpb;
        private MaterialPropertyBlock fxMpb;
        private MaterialPropertyBlock glowMpb;
        private int exprOverride = -1;
        private MotionType showcaseDefaultMotion;
        private bool cachedDefaults;

        private static readonly string[] SandboxMotionLabels =
        {
            "0 悬浮发光", "1 飞行巡航", "2 叮！强闪", "3 开心飘晃",
            "4 受击频闪", "5 节能打盹", "6 16向转台", "7 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 呆萌待机", "1 开心弯眼", "2 叮！星闪", "3 俏皮眨眼",
            "4 节能困倦", "5 短路蚊香", "6 惊讶O嘴", "7 闭眼"
        };

        public string MascotSpeciesId => "Nengliangqiu";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "闪光星芒FX";
        public bool SpecialToggleA => enableEmotionFx;
        public bool HasSpecialToggleB => true;
        public string SpecialToggleBLabel => "过载高光";
        public bool SpecialToggleB => overdriveGlow;
        public Transform VisualRootTransform => visualRoot != null ? visualRoot : transform;

        public string[] GetMotionLabels() => SandboxMotionLabels;
        public string[] GetExpressionLabels() => SandboxExpressionLabels;

        public void PrepareForSandbox()
        {
            CacheDefaults();
            baseYaw = 0f;
            phaseOffset = 0f;
            motion = MotionType.HoverGlow;
            origin = Vector3.zero;
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (antennaSpringBone != null) antennaSpringBone.ResetState();
        }

        public void SetMotionIndex(int motionIndex)
        {
            CacheDefaults();
            motion = (MotionType)Mathf.Clamp(motionIndex, 0, SandboxMotionLabels.Length - 1);
            transform.localPosition = origin;
            transform.localRotation = Quaternion.identity;
        }

        public void SetSpecialToggleA(bool enabled) => enableEmotionFx = enabled;
        public void SetSpecialToggleB(bool enabled) => overdriveGlow = enabled;

        public void SyncOriginLocalPosition(Vector3 localOrigin)
        {
            origin = localOrigin;
            transform.localPosition = localOrigin;
            if (antennaSpringBone != null) antennaSpringBone.ResetState();
        }

        void Awake()
        {
            origin = transform.localPosition;
            CacheDefaults();
            ApplyExpression(defaultExpression);
            ApplyEmotionFx(false, 0);
            ApplyFlashBoost(overdriveGlow ? 0.45f : 0f);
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
            if (antennaSpringBone != null)
                antennaSpringBone.SetClockFps(fps);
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
                0 => MotionType.HoverGlow,
                1 => MotionType.FlyPatrol,
                2 => MotionType.HappyBob,
                3 => MotionType.FlashBurst,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (NengliangqiuExpression)Mathf.Clamp(index, 0, 7));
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
            float footLPitch = 0f;
            float footRPitch = 0f;
            float flashBoost = overdriveGlow ? 0.45f : 0f;
            bool showFx = false;
            int fxFrame = 0;

            NengliangqiuExpression shownExpr = exprOverride >= 0
                ? (NengliangqiuExpression)Mathf.Clamp(exprOverride, 0, 7)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                    if (showFx && fxFrame <= 2) flashBoost += 0.55f;
                }
                shownExpr = ApplySingleSlotBlink(shownExpr, frame);
                ApplyBulbPose(hoverBaseY, 0f, baseYaw, 0f, 1f, 1f);
                ApplyFeet(0f, 0f);
                ApplyFlashBoost(flashBoost);
                ApplyExpression(shownExpr);
                ApplyEmotionFx(showFx, fxFrame);
                BillboardEmotionFx();
                return;
            }

            switch (motion)
            {
                case MotionType.HoverGlow:
                {
                    // Gentle 12 FPS floating bulb bob (~0.26..0.34m off floor) + tiny mid-air foot paddling!
                    int step = (frame / 2) % 8;
                    int[] bobTexels = { 0, 1, 2, 3, 2, 1, 0, -1 };
                    hoverOffset = bobTexels[step] * Texel;
                    stretchY = (step == 7) ? 0.96f : ((step == 3) ? 1.04f : 1.0f);
                    tiltZ = (step <= 3) ? 3.0f : -3.0f;

                    int kick = (frame / 2) % 4;
                    footLPitch = kick switch { 0 => 22f, 1 => 6f, 2 => -20f, _ => -4f };
                    footRPitch = -footLPitch;
                    flashBoost += (step == 2 || step == 3) ? 0.16f : 0f;
                    break;
                }

                case MotionType.FlyPatrol:
                {
                    // Layer 1: smooth aerial figure/ellipse patrol; Layer 2: strict 12 FPS facing + excited foot paddling!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 1.05f) * 0.74f, 0f, Mathf.Cos(u * 1.05f) * 0.30f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 1.05f) * 0.74f, -Mathf.Sin(t * 1.05f) * 0.30f) * Mathf.Rad2Deg, 22.5f);

                    int step = frame % 4;
                    hoverOffset = (step == 1 || step == 2) ? Texel * 3f : Texel;
                    stretchY = (step == 1) ? 1.06f : (step == 3 ? 0.95f : 1.0f);
                    pitchX = 12f;
                    tiltZ = ((frame / 4) % 2 == 0) ? 5.5f : -5.5f;
                    footLPitch = (step % 2 == 0) ? 32f : -28f;
                    footRPitch = -footLPitch;
                    flashBoost += (step == 1 || step == 2) ? 0.20f : 0f;
                    break;
                }

                case MotionType.FlashBurst:
                {
                    // Signature 18-tick "叮！猛地一亮！" lightbulb flash burst + golden starburst FX!
                    int cycle = frame % 18;
                    if (cycle < 5)
                    {
                        // Charge: dip down & dim slightly, curl feet in!
                        hoverOffset = (cycle < 2) ? -Texel : -Texel * 2f;
                        stretchY = (cycle < 2) ? 0.92f : 0.84f;
                        pitchX = -6f;
                        footLPitch = 24f;
                        footRPitch = 24f;
                        flashBoost = -0.32f;
                        if (exprOverride < 0) shownExpr = NengliangqiuExpression.Blink;
                    }
                    else if (cycle < 12)
                    {
                        // DING!! Instant radiant lightbulb flash pop + starburst FX!
                        int s = cycle - 5; // 0..6
                        hoverOffset = (s <= 2) ? Texel * 4f : Texel * 3f;
                        stretchY = s == 0 ? 1.15f : (s <= 2 ? 1.07f : 1.02f);
                        tiltZ = (s % 2 == 0) ? 5f : -5f;
                        footLPitch = (s % 2 == 0) ? -34f : 30f;
                        footRPitch = -footLPitch;
                        flashBoost += (s == 0) ? 1.55f : (s <= 2 ? 1.25f : (s <= 4 ? 0.72f : 0.30f));
                        showFx = s < 6;
                        fxFrame = Mathf.Clamp(s, 0, 5);
                        if (exprOverride < 0) shownExpr = NengliangqiuExpression.FlashExcited;
                    }
                    else
                    {
                        // Gentle buoyant afterglow settle
                        int s = cycle - 12;
                        hoverOffset = s <= 1 ? Texel * 2f : Texel;
                        stretchY = s == 0 ? 0.95f : 1.0f;
                        footLPitch = (s % 2 == 0) ? 14f : -14f;
                        footRPitch = -footLPitch;
                        flashBoost += s <= 1 ? 0.18f : 0f;
                        if (exprOverride < 0) shownExpr = s <= 2 ? NengliangqiuExpression.Happy : defaultExpression;
                    }
                    break;
                }

                case MotionType.HappyBob:
                {
                    // Joyful 12-tick upbeat floating bounce + cheerful tilt & sparkle!
                    int cycle = frame % 12;
                    int half = cycle % 6;
                    hoverOffset = (half == 1 || half == 2 || half == 4) ? Texel * 3f : Texel;
                    stretchY = (half % 2 == 0) ? 1.08f : 0.93f;
                    tiltZ = (cycle < 6) ? 7.5f : -7.5f;
                    footLPitch = (cycle % 2 == 0) ? 30f : -26f;
                    footRPitch = -footLPitch;
                    flashBoost += (half == 1 || half == 2) ? 0.42f : 0.14f;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                    if (exprOverride < 0) shownExpr = NengliangqiuExpression.Happy;
                    break;
                }

                case MotionType.HitFlicker:
                {
                    // Comedic 20-tick short-circuit bulb flicker (dim/bright strobe + stunned drop & rebound)!
                    int cycle = frame % 20;
                    if (cycle < 4)
                    {
                        hoverOffset = 0f;
                        footLPitch = 10f;
                        footRPitch = -10f;
                    }
                    else if (cycle < 14)
                    {
                        int s = cycle - 4; // 0..9
                        hoverOffset = (s <= 3) ? -Texel * 5f : -Texel * 2f;
                        stretchY = (s <= 2) ? 0.80f : ((s % 2 == 0) ? 1.07f : 0.92f);
                        stretchXZ = 1f / Mathf.Sqrt(Mathf.Max(0.45f, stretchY));
                        tiltZ = (s % 2 == 0) ? 16f : -16f;
                        pitchX = (s % 2 == 0) ? -10f : 10f;
                        footLPitch = (s % 2 == 0) ? 38f : -36f;
                        footRPitch = (s % 2 == 0) ? -32f : 34f;
                        // Faulty filament flicker strobe!
                        flashBoost = (s % 3 == 0) ? -0.68f : ((s % 3 == 1) ? 0.92f : -0.45f);
                        showFx = s >= 1 && s <= 6;
                        fxFrame = Mathf.Clamp(s - 1, 0, 5);
                        if (exprOverride < 0) shownExpr = s <= 2 ? NengliangqiuExpression.Surprised : NengliangqiuExpression.Dizzy;
                    }
                    else
                    {
                        int s = cycle - 14;
                        hoverOffset = (s <= 1) ? Texel * 2f : 0f;
                        stretchY = s == 0 ? 1.06f : 1.0f;
                        flashBoost = (s % 2 == 0) ? -0.15f : 0.15f;
                        if (exprOverride < 0) shownExpr = s <= 2 ? NengliangqiuExpression.Dizzy : defaultExpression;
                    }
                    break;
                }

                case MotionType.SleepyDim:
                {
                    // Energy-saving snooze hover: low drift (~0.24m), warm dimmed glow, sleepy dangling feet!
                    int step = (frame / 4) % 6;
                    int[] drowsyTexels = { -2, -2, -1, 0, -1, -2 };
                    hoverOffset = drowsyTexels[step] * Texel;
                    stretchY = (step == 0 || step == 1) ? 0.95f : 1.01f;
                    pitchX = (step == 0 || step == 1) ? 6f : 2f;
                    tiltZ = (step < 3) ? -4f : 4f;
                    footLPitch = -12f;
                    footRPitch = -12f;
                    flashBoost = -0.56f + (step == 3 ? 0.08f : 0f);
                    if (exprOverride < 0) shownExpr = NengliangqiuExpression.Sleepy;
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    int beat = (frame / 3) % 4;
                    hoverOffset = (beat == 1 || beat == 2) ? Texel * 2f : Texel;
                    footLPitch = (beat < 2) ? 18f : -18f;
                    footRPitch = -footLPitch;
                    break;
                }
            }

            if (enableEmotionFx && motion != MotionType.FlashBurst && motion != MotionType.HappyBob && motion != MotionType.HitFlicker)
            {
                int cycle = frame % 12;
                showFx = cycle >= 2 && cycle <= 7;
                fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                if (showFx && fxFrame <= 2) flashBoost += 0.45f;
            }

            float finalHoverY = Mathf.Max(0.14f, hoverBaseY + hoverOffset);
            ApplyBulbPose(finalHoverY, pitchX, yaw, tiltZ, stretchY, stretchXZ);
            ApplyFeet(footLPitch, footRPitch);
            ApplyFlashBoost(flashBoost);

            shownExpr = ApplySingleSlotBlink(shownExpr, frame);
            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxFrame);
            BillboardEmotionFx();
        }

        void ApplyBulbPose(float hoverY, float pitchX, float yaw, float tiltZ, float stretchY, float stretchXZ)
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

            if (bulbRoot != null)
            {
                bulbRoot.localPosition = new Vector3(0f, hoverY, 0f);
                bulbRoot.localRotation = Quaternion.Euler(pitchX, 0f, tiltZ);
                bulbRoot.localScale = new Vector3(width, stretchY, width);
            }

            if (contactShadow != null)
            {
                float heightDelta = hoverY - hoverBaseY;
                float shadowMul = Mathf.Clamp(1.0f - heightDelta * 1.45f, 0.72f, 1.26f) * Mathf.Lerp(1f, width, 0.40f);
                contactShadow.localScale = new Vector3(
                    contactShadowBaseScale.x * shadowMul,
                    contactShadowBaseScale.y * shadowMul,
                    1f);
            }
        }

        void ApplyFeet(float footLPitchDeg, float footRPitchDeg)
        {
            if (footLPivot != null)
                footLPivot.localRotation = Quaternion.Euler(footLPitchDeg, 0f, 0f);
            if (footRPivot != null)
                footRPivot.localRotation = Quaternion.Euler(footRPitchDeg, 0f, 0f);
        }

        void ApplyFlashBoost(float boost)
        {
            if (glowRenderers == null || glowRenderers.Length == 0) return;
            glowMpb ??= new MaterialPropertyBlock();
            float clamped = Mathf.Clamp(boost, -0.78f, 1.85f);
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                var r = glowRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(glowMpb);
                glowMpb.SetFloat(FlashBoostId, clamped);
                r.SetPropertyBlock(glowMpb);
            }
        }

        NengliangqiuExpression ApplySingleSlotBlink(NengliangqiuExpression current, int frame)
        {
            if (!autoBlink || exprOverride >= 0) return current;
            if (current == NengliangqiuExpression.Idle || current == NengliangqiuExpression.Surprised)
            {
                if ((frame % 44) >= 42) return NengliangqiuExpression.Blink;
            }
            return current;
        }

        void ApplyExpression(NengliangqiuExpression expr)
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
