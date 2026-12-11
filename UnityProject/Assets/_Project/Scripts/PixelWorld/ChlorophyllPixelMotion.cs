using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum ChlorophyllExpression
    {
        GloomyShy  = 0, // 忧郁垂眼 + 八字眉 + 害羞腮红（官方图02默认招牌）
        Blink      = 1, // 闭眼眨眼（单槽位自动眨眼）
        Neutral    = 2, // 标准呆萌豆眼（官方图01）
        EmoDeadpan = 3, // emo 半睁死鱼眼（配 Part_EmoHair 绝佳）
        Battle     = 4, // 战斗 V 型怒眉锐眼
        Hurt       = 5, // 受击 > < 挤眼 + 腮红
        Sleepy     = 6, // 困倦半睁厚眼皮
        Happy      = 7  // 开心 ^ ^ 弯眼 + 腮红
    }

    public sealed class ChlorophyllPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            IdleSquashBreath,
            GloomSigh,
            PatrolWaddle,
            TurntableSpin,
            GiantBossStomp,
            ExpressionOnly
        }

        public MotionType motion = MotionType.IdleSquashBreath;
        public ActorAnimationClock clock = new ActorAnimationClock();
        public Transform visualRoot;
        public Transform wingLPivot;
        public Transform wingRPivot;

        [Header("Expression, Single-Slot Blink & 12 FPS Gloom Sigh FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public ChlorophyllExpression defaultExpression = ChlorophyllExpression.GloomyShy;
        public bool autoBlink = true;
        public bool enableGloomFx;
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
            "0 待机呼吸", "1 阴郁叹气", "2 摇摆巡逻", "3 16向转台", "4 Boss重踏", "5 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 害羞", "1 眨眼", "2 豆眼", "3 Emo死鱼", "4 战斗", "5 受伤", "6 困倦", "7 开心"
        };

        public string MascotSpeciesId => "Chlorophyll";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "阴郁叹气FX";
        public bool SpecialToggleA => enableGloomFx;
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

        public void SetSpecialToggleA(bool enabled) => enableGloomFx = enabled;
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
                1 => MotionType.PatrolWaddle,
                2 => MotionType.GloomSigh,
                3 => MotionType.GiantBossStomp,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (ChlorophyllExpression)Mathf.Clamp(index, 0, 7));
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
            float stretch = 1f;
            float yaw = baseYaw;
            float tiltZ = 0f;
            float wingRollDeg = 0f; // positive = wings flare slightly up, negative = wings droop down in sigh
            float wingPitchDeg = 0f;
            bool showFx = false;
            int fxFrame = 0;

            ChlorophyllExpression shownExpr = exprOverride >= 0
                ? (ChlorophyllExpression)Mathf.Clamp(exprOverride, 0, 7)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableGloomFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 3 && cycle <= 8;
                    fxFrame = Mathf.Clamp(cycle - 3, 0, 5);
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
                    // Crisp 2-beat integer-texel breathing (0px / +1px) + subtle wing relax!
                    int beat = (frame / 5) % 2;
                    height = beat == 1 ? Texel : 0f;
                    stretch = beat == 1 ? 1.03f : 0.97f;
                    wingRollDeg = beat == 1 ? 4f : -3f;
                    break;
                }

                case MotionType.GloomSigh:
                {
                    // Signature 12-tick (1.0s at 12 FPS) 'Gloom Sigh & Leaf Drift' animation!
                    // Ticks 0..2 : Quiet inhale prep (slight squash + wings lift +8 deg)
                    // Ticks 3..8 : Heavy gloomy sigh (wings droop -14/-10 deg, 0/+1px discrete step, 6-frame cloud + falling leaf FX)
                    // Ticks 9..11: Soft settle back to idle stance
                    int cycle = frame % 12;
                    if (cycle <= 2)
                    {
                        height = 0f;
                        stretch = 0.93f;
                        wingRollDeg = 8f;
                        showFx = false;
                    }
                    else if (cycle <= 8)
                    {
                        int step = cycle - 3; // 0..5
                        height = (step == 0) ? Texel : 0f;
                        stretch = (step == 0) ? 1.04f : (step <= 3 ? 0.94f : 0.97f);
                        tiltZ = (step % 2 == 0) ? -2.5f : 2.5f;
                        wingRollDeg = (step % 2 == 0) ? -14f : -10f;
                        showFx = true;
                        fxFrame = step;
                    }
                    else
                    {
                        height = 0f;
                        stretch = cycle == 9 ? 0.98f : 1.0f;
                        wingRollDeg = -2f;
                        showFx = false;
                    }
                    break;
                }

                case MotionType.PatrolWaddle:
                {
                    // Layer 1: smooth root XZ patrol locomotion
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 0.85f) * 0.72f, 0f, Mathf.Cos(u * 0.85f) * 0.28f);
                    transform.localRotation = Quaternion.identity;
                    // Layer 2: strict 12 FPS 16-dir facing + integer-texel chubby bird waddle & wing flap!
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 0.85f) * 0.72f, -Mathf.Sin(t * 0.85f) * 0.28f) * Mathf.Rad2Deg, 22.5f);
                    int wstep = (frame / 2) % 4;
                    height = (wstep == 1 || wstep == 3) ? Texel : 0f;
                    tiltZ = wstep == 1 ? 6f : (wstep == 3 ? -6f : 0f);
                    stretch = (wstep == 1 || wstep == 3) ? 1.04f : 0.95f;
                    wingRollDeg = (wstep == 1 || wstep == 3) ? 14f : -6f;
                    wingPitchDeg = wstep == 1 ? 8f : (wstep == 3 ? -8f : 0f);
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    // 16-direction discrete turntable (22.5 deg every 6 ticks = 0.5s at 12 FPS, matches SOP v2.4!)
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    break;
                }

                case MotionType.GiantBossStomp:
                {
                    // Boss 1.60x intimidating heavy breath + occasional stomp + wing flare!
                    int cycle = frame % 24;
                    if (cycle < 10)
                    {
                        height = 0f;
                        stretch = 0.92f;
                        wingRollDeg = -8f;
                    }
                    else if (cycle < 15)
                    {
                        height = cycle < 13 ? Texel * 2f : Texel;
                        stretch = 1.08f;
                        wingRollDeg = 22f;
                        if (exprOverride < 0) shownExpr = ChlorophyllExpression.Battle;
                    }
                    else
                    {
                        height = 0f;
                        stretch = cycle == 15 ? 0.89f : 1.0f;
                        wingRollDeg = cycle == 15 ? -14f : 0f;
                    }
                    break;
                }
            }

            // Optional always-on gloom FX flag on other motion modes
            if (enableGloomFx && motion != MotionType.GloomSigh)
            {
                int cycle = frame % 12;
                showFx = cycle >= 3 && cycle <= 8;
                fxFrame = Mathf.Clamp(cycle - 3, 0, 5);
            }

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, yaw, tiltZ);
                visualRoot.localPosition = Vector3.up * height;
                float width = 1f / Mathf.Sqrt(Mathf.Max(0.25f, stretch));
                visualRoot.localScale = new Vector3(width, stretch, width);
            }

            // Unity LH (+Z rotates +X toward +Y): WingR is at +X (+roll lifts up), WingL is at -X (-roll lifts up)!
            if (wingLPivot != null)
                wingLPivot.localRotation = Quaternion.Euler(wingPitchDeg, 0f, -wingRollDeg);
            if (wingRPivot != null)
                wingRPivot.localRotation = Quaternion.Euler(-wingPitchDeg, 0f, wingRollDeg);

            shownExpr = ApplySingleSlotBlink(shownExpr, frame);
            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxFrame);
            BillboardEmotionFx();
        }

        ChlorophyllExpression ApplySingleSlotBlink(ChlorophyllExpression current, int frame)
        {
            // Single-slot periodic blink (2 ticks closed every 42 ticks = 3.5s at 12 FPS, matches ChibiArticulatedRig!)
            if (!autoBlink || exprOverride >= 0) return current;
            if (current == ChlorophyllExpression.GloomyShy ||
                current == ChlorophyllExpression.Neutral ||
                current == ChlorophyllExpression.EmoDeadpan ||
                current == ChlorophyllExpression.Battle)
            {
                if ((frame % 42) >= 40) return ChlorophyllExpression.Blink;
            }
            return current;
        }

        void ApplyExpression(ChlorophyllExpression expr)
        {
            if (facePlateRenderer == null) return;
            if (faceMpb == null) faceMpb = new MaterialPropertyBlock();
            faceMpb.SetFloat(ExprIndexId, (int)expr);
            facePlateRenderer.SetPropertyBlock(faceMpb);
        }

        void ApplyEmotionFx(bool visible, int frameIdx)
        {
            if (emotionFxRenderer == null) return;
            emotionFxRenderer.enabled = visible;
            if (!visible) return;
            if (fxMpb == null) fxMpb = new MaterialPropertyBlock();
            fxMpb.SetFloat(FrameIndexId, frameIdx);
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
