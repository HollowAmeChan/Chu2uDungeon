using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum RongrongminExpression
    {
        Idle        = 0, // 3D 梦境半透浆果粉圆眼 + 软萌腮红 + w 小嘴
        Happy       = 1, // ^ ^ 开心弯眼 + 腮红 + w 笑
        Wink        = 2, // 左 3D 圆眼 + 右 < 俏皮眨眼
        Sleepy      = 3, // u u 困倦闭眼 + 小呼呼嘴
        Surprised   = 4, // 3D 圆眼放大弹出 + o 惊讶嘴
        StarryDream = 5, // ✦ ✦ 梦境星眼 + 开心开口笑
        Dizzy       = 6  // @ @ 蚊香眼 + 波浪晕眩嘴
    }

    public sealed class RongrongminPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            HoverFloat,
            DreamFlyPatrol,
            HappySpin,
            HitPuffSquash,
            SleepyDrift,
            AttackDash,
            TurntableSpin,
            ExpressionOnly
        }

        public MotionType motion = MotionType.HoverFloat;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Floating Body & Articulated Pivots")]
        public Transform visualRoot;
        public Transform floatRoot;
        public Transform earLPivot;
        public Transform earRPivot;
        public Transform tailPivot;
        public Transform eyeLPivot;
        public Transform eyeRPivot;
        public Transform contactShadow;

        [Header("Optional AngelBoss Dream Accessories")]
        public PixelFloatingFollowNode angelHaloNode;
        public Transform tailHaloPivot;
        public Transform chestHeartPivot;

        [Header("Floating Height & Shadow Scaling")]
        [Tooltip("Local Y of FloatRoot above floor (0.26~0.38m continuous dream-hover band).")]
        public float hoverBaseY = 0.30f;
        public Vector3 contactShadowBaseScale = new Vector3(0.56f, 0.56f, 1f);

        [Header("3D Eyes + FacePlate + 12 FPS Dream FX")]
        public Renderer eyeLRenderer;
        public Renderer eyeRRenderer;
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public RongrongminExpression defaultExpression = RongrongminExpression.Idle;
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
        private Vector3 chestHeartBaseLocalPos;
        private bool cachedChestHeartPos;
        private int exprOverride = -1;
        private MotionType showcaseDefaultMotion;
        private bool cachedDefaults;

        private static readonly string[] SandboxMotionLabels =
        {
            "0 悬浮漂浮", "1 梦境巡航", "2 开心转圈", "3 炸毛压扁",
            "4 瞌睡漂移", "5 飞扑突进", "6 16向转台", "7 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 待机", "1 ^▽^开心", "2 俏皮Wink", "3 困倦打盹",
            "4 惊讶", "5 ✦星梦眼", "6 @@蚊香"
        };

        public string MascotSpeciesId => "Rongrongmin";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "梦境星心FX";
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
            motion = MotionType.HoverFloat;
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
            if (chestHeartPivot != null)
            {
                chestHeartBaseLocalPos = chestHeartPivot.localPosition;
                cachedChestHeartPos = true;
            }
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
            if (angelHaloNode != null) angelHaloNode.ResetState();
        }

        public void SetClockFps(int fps)
        {
            clock.fps = fps;
            clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            if (angelHaloNode != null)
            {
                angelHaloNode.clock.fps = fps;
                angelHaloNode.clock.timeMode = clock.timeMode;
                angelHaloNode.QuantizeTo12Fps = fps < 60;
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
                0 => MotionType.HoverFloat,
                1 => MotionType.DreamFlyPatrol,
                2 => MotionType.HappySpin,
                3 => MotionType.AttackDash,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (RongrongminExpression)Mathf.Clamp(index, 0, 6), false);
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
            float earFlapUp = 0f;   // positive lifts floppy ears outward/upward
            float earPitch = 0f;    // negative sweeps ears slightly back in flight
            float tailYaw = 0f;
            float tailPitch = 0f;
            bool showFx = false;
            int fxFrame = 0;

            RongrongminExpression shownExpr = exprOverride >= 0
                ? (RongrongminExpression)Mathf.Clamp(exprOverride, 0, 6)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                }
                bool blinking = ShouldBlink(shownExpr, frame);
                ApplyFloatPose(hoverBaseY, 0f, baseYaw, 0f, 1f, 1f);
                ApplyEarsAndTail(0f, 0f, 0f, 0f, frame);
                ApplyExpression(shownExpr, blinking);
                ApplyEmotionFx(showFx, fxFrame);
                BillboardEmotionFx();
                return;
            }

            switch (motion)
            {
                case MotionType.HoverFloat:
                {
                    // Gentle 12 FPS sinusoidal aerial float (bottom oscillates ~0.26..0.36m in crisp integer texels!)
                    float sinBob = Mathf.Sin(t * 2.55f);
                    hoverOffset = Mathf.Round((sinBob * 0.048f) / Texel) * Texel;
                    stretchY = 1.0f + Mathf.Round(sinBob * 2f) * 0.018f;
                    pitchX = 5.5f + Mathf.Round(Mathf.Cos(t * 2.55f) * 2f) * 1.5f;
                    tiltZ = ((frame / 6) % 2 == 0) ? 3.0f : -3.0f;

                    // Soft floppy puppy ear flutter + cheerful cloud-tail wag
                    int earStep = (frame / 2) % 4;
                    earFlapUp = earStep switch { 0 => 14f, 1 => 4f, 2 => -8f, _ => 4f };
                    earPitch = -4f;
                    int wag = (frame / 2) % 4;
                    tailYaw = wag == 0 ? 15f : (wag == 2 ? -15f : 0f);
                    tailPitch = (earStep == 0 || earStep == 1) ? 8f : -5f;
                    break;
                }

                case MotionType.DreamFlyPatrol:
                {
                    // Layer 1: smooth aerial flight orbit; Layer 2: strict 12 FPS 16-dir facing + brisk ear paddle!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 1.02f) * 0.78f, 0f, Mathf.Cos(u * 1.02f) * 0.30f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 1.02f) * 0.78f, -Mathf.Sin(t * 1.02f) * 0.30f) * Mathf.Rad2Deg, 22.5f);

                    int flap = frame % 4;
                    hoverOffset = (flap == 1 || flap == 2) ? Texel * 3f : (flap == 0 ? Texel : -Texel);
                    stretchY = flap == 1 ? 1.05f : (flap == 3 ? 0.95f : 1.0f);
                    pitchX = 12.5f; // adorable forward flying tilt!
                    tiltZ = (frame / 4) % 2 == 0 ? 6.5f : -6.5f;
                    earFlapUp = flap switch { 0 => 26f, 1 => 6f, 2 => -16f, _ => 8f };
                    earPitch = -12f;
                    tailYaw = (flap % 2 == 0) ? 18f : -18f;
                    tailPitch = 12f;
                    break;
                }

                case MotionType.HappySpin:
                {
                    // Joyful 16-tick aerial twirl + StarryDream / Happy expression + dream hearts & stars FX!
                    int cycle = frame % 16;
                    if (cycle < 8)
                    {
                        yaw = baseYaw + PixelGrid.Angle(cycle * 45f, 22.5f);
                        hoverOffset = (cycle % 2 == 0) ? Texel * 3f : Texel * 2f;
                        stretchY = (cycle % 2 == 0) ? 1.07f : 0.96f;
                        tiltZ = (cycle % 2 == 0) ? 7.5f : -7.5f;
                        earFlapUp = (cycle % 2 == 0) ? 28f : -10f;
                        tailYaw = 22f;
                        tailPitch = 10f;
                        if (exprOverride < 0) shownExpr = RongrongminExpression.StarryDream;
                    }
                    else
                    {
                        int s = cycle - 8;
                        hoverOffset = (s % 2 == 0) ? Texel * 2f : Texel;
                        stretchY = (s % 2 == 0) ? 1.05f : 0.95f;
                        tiltZ = (s % 2 == 0) ? -6f : 6f;
                        earFlapUp = (s % 2 == 0) ? 22f : -6f;
                        tailYaw = (s % 2 == 0) ? 20f : -20f;
                        showFx = s < 6;
                        fxFrame = Mathf.Clamp(s, 0, 5);
                        if (exprOverride < 0) shownExpr = RongrongminExpression.Happy;
                    }
                    break;
                }

                case MotionType.HitPuffSquash:
                {
                    // 24-tick fluffy cloud hit reaction: downward puff squash -> bouncy dizzy rebound!
                    int cycle = frame % 24;
                    if (cycle < 4)
                    {
                        hoverOffset = 0f;
                    }
                    else if (cycle < 10)
                    {
                        int s = cycle - 4;
                        hoverOffset = s <= 3 ? -Texel * 6f : -Texel * 3f;
                        stretchY = s <= 2 ? 0.72f : 0.86f;
                        stretchXZ = 1.05f / Mathf.Sqrt(Mathf.Max(0.42f, stretchY));
                        tiltZ = (s % 2 == 0) ? 14f : -14f;
                        pitchX = -10f;
                        earFlapUp = 32f;
                        tailPitch = -16f;
                        if (exprOverride < 0) shownExpr = RongrongminExpression.Surprised;
                    }
                    else if (cycle < 20)
                    {
                        int s = cycle - 10;
                        hoverOffset = (s <= 1) ? Texel * 2f : (s <= 3 ? -Texel * 2f : 0f);
                        stretchY = s == 0 ? 1.12f : (s == 2 ? 0.91f : 1.0f);
                        tiltZ = (s % 2 == 0) ? -10f : 10f;
                        earFlapUp = (s % 2 == 0) ? -14f : 18f;
                        tailYaw = (s % 2 == 0) ? 18f : -18f;
                        if (exprOverride < 0) shownExpr = RongrongminExpression.Dizzy;
                    }
                    break;
                }

                case MotionType.SleepyDrift:
                {
                    // Slow dreamy cloud nap hover (half-tempo bob + droopy relaxed ears + Sleepy face!)
                    float slowBob = Mathf.Sin(t * 1.45f);
                    hoverOffset = Mathf.Round((slowBob * 0.036f - 0.020f) / Texel) * Texel;
                    stretchY = slowBob > 0f ? 1.03f : 0.96f;
                    pitchX = -5f;
                    tiltZ = Mathf.Round(Mathf.Cos(t * 1.45f) * 2f) * 3.5f;
                    earFlapUp = -14f;
                    tailYaw = Mathf.Round(slowBob * 2f) * 4f;
                    tailPitch = -10f;
                    if (exprOverride < 0) shownExpr = RongrongminExpression.Sleepy;
                    break;
                }

                case MotionType.AttackDash:
                {
                    // 18-tick cute cloud-puppy aerial dash tackle!
                    int cycle = frame % 18;
                    float lungeZ = 0f;
                    if (cycle < 6)
                    {
                        hoverOffset = cycle < 3 ? Texel : Texel * 2f;
                        lungeZ = -0.14f;
                        pitchX = -12f;
                        stretchY = 0.90f;
                        earFlapUp = (cycle % 2 == 0) ? 26f : 4f;
                        earPitch = -16f;
                        tailPitch = -12f;
                        if (exprOverride < 0) shownExpr = RongrongminExpression.StarryDream;
                    }
                    else if (cycle < 11)
                    {
                        int s = cycle - 6;
                        lungeZ = s <= 2 ? 0.44f : 0.22f;
                        hoverOffset = s <= 2 ? -Texel * 2f : 0f;
                        pitchX = s <= 2 ? 20f : 8f;
                        stretchY = s == 0 ? 1.09f : (s <= 2 ? 0.92f : 1.02f);
                        earFlapUp = 18f;
                        earPitch = -22f;
                        tailPitch = 20f;
                        showFx = s <= 3;
                        fxFrame = Mathf.Clamp(s, 0, 5);
                        if (exprOverride < 0) shownExpr = RongrongminExpression.Happy;
                    }
                    else
                    {
                        int s = cycle - 11;
                        lungeZ = s == 0 ? 0.08f : 0f;
                        hoverOffset = s <= 1 ? Texel : 0f;
                        pitchX = s == 0 ? -6f : 0f;
                        stretchY = s == 0 ? 0.93f : 1.0f;
                        earFlapUp = (s % 2 == 0) ? 14f : -4f;
                    }
                    transform.localPosition = origin + transform.localRotation * (Vector3.forward * lungeZ);
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    yaw = baseYaw + PixelGrid.Angle((frame / 5) * 22.5f, 22.5f);
                    hoverOffset = ((frame / 4) % 2 == 0) ? Texel : 0f;
                    earFlapUp = ((frame / 3) % 2 == 0) ? 12f : -4f;
                    tailYaw = ((frame / 3) % 2 == 0) ? 12f : -12f;
                    break;
                }
            }

            if (enableEmotionFx && !showFx)
            {
                int fxCycle = frame % 12;
                showFx = fxCycle >= 2 && fxCycle <= 7;
                fxFrame = Mathf.Clamp(fxCycle - 2, 0, 5);
            }

            float finalHoverY = Mathf.Max(0.14f, hoverBaseY + hoverOffset);
            ApplyFloatPose(finalHoverY, pitchX, yaw, tiltZ, stretchY, stretchXZ);
            ApplyEarsAndTail(earFlapUp, earPitch, tailYaw, tailPitch, frame);
            ApplyExpression(shownExpr, ShouldBlink(shownExpr, frame));
            ApplyEmotionFx(showFx, fxFrame);
            BillboardEmotionFx();
        }

        bool ShouldBlink(RongrongminExpression current, int frame)
        {
            if (!autoBlink) return false;
            if (current != RongrongminExpression.Idle) return false;
            return (frame % 46) >= 44;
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

            // Ground ContactShadow stays flat on floor Y=0.012m and scales inversely with hover height!
            if (contactShadow != null)
            {
                float heightRatio = Mathf.Clamp(hoverBaseY / Mathf.Max(0.12f, floatY), 0.72f, 1.32f);
                contactShadow.localScale = new Vector3(
                    contactShadowBaseScale.x * heightRatio,
                    contactShadowBaseScale.y * heightRatio,
                    1f);
            }
        }

        void ApplyEarsAndTail(float earFlapUp, float earPitch, float tailYaw, float tailPitch, int frame)
        {
            // Unity LH: EarL is at -X (lifting up/out = -Z roll), EarR is at +X (lifting up/out = +Z roll)!
            if (earLPivot != null)
                earLPivot.localRotation = Quaternion.Euler(earPitch, 0f, -earFlapUp);
            if (earRPivot != null)
                earRPivot.localRotation = Quaternion.Euler(earPitch, 0f, earFlapUp);
            if (tailPivot != null)
                tailPivot.localRotation = Quaternion.Euler(tailPitch, tailYaw, 0f);

            // Optional AngelBoss accessories: 12 FPS gentle hover & heartbeat pulse!
            if (tailHaloPivot != null)
            {
                float spinY = PixelGrid.Angle((frame % 16) * 22.5f, 22.5f);
                tailHaloPivot.localRotation = Quaternion.Euler(14f, spinY, 0f);
            }
            if (chestHeartPivot != null)
            {
                if (!cachedChestHeartPos)
                {
                    chestHeartBaseLocalPos = chestHeartPivot.localPosition;
                    cachedChestHeartPos = true;
                }
                const float Texel = 1f / PixelGrid.WorldPixelsPerMeter;
                int beat = (frame / 3) % 4;
                float hbScale = beat == 1 ? 1.09f : (beat == 3 ? 0.95f : 1.0f);
                float hbY = (beat == 1 || beat == 2) ? Texel : 0f;
                chestHeartPivot.localPosition = chestHeartBaseLocalPos + new Vector3(0f, hbY, 0f);
                chestHeartPivot.localScale = Vector3.one * hbScale;
            }
        }

        void ApplyExpression(RongrongminExpression expr, bool blinking)
        {
            // Coordinate independent 3D Dream Eyes (Part_EyeL at -X / viewer-right, Part_EyeR at +X / viewer-left)
            // with FacePlate 4x2 atlas so there are NEVER overlapping eyes!
            bool showEyeL;
            bool showEyeR;
            float eyeScale = 1.0f;
            int atlasSlot;

            if (blinking)
            {
                showEyeL = false;
                showEyeR = false;
                atlasSlot = BlinkAtlasSlot;
            }
            else
            {
                atlasSlot = (int)expr;
                switch (expr)
                {
                    case RongrongminExpression.Idle:
                        showEyeL = true;
                        showEyeR = true;
                        break;
                    case RongrongminExpression.Surprised:
                        showEyeL = true;
                        showEyeR = true;
                        eyeScale = 1.18f;
                        break;
                    case RongrongminExpression.Wink:
                        // FacePlate slot 2 draws '<' on viewer-right (EyeL side); keep viewer-left 3D EyeR visible!
                        showEyeL = false;
                        showEyeR = true;
                        break;
                    default:
                        // Happy / Sleepy / StarryDream / Dizzy render full crisp 2D eyes on FacePlate!
                        showEyeL = false;
                        showEyeR = false;
                        break;
                }
            }

            if (eyeLRenderer != null) eyeLRenderer.enabled = showEyeL;
            if (eyeRRenderer != null) eyeRRenderer.enabled = showEyeR;
            if (eyeLPivot != null) eyeLPivot.localScale = Vector3.one * eyeScale;
            if (eyeRPivot != null) eyeRPivot.localScale = Vector3.one * eyeScale;

            if (facePlateRenderer == null) return;
            if (faceMpb == null) faceMpb = new MaterialPropertyBlock();
            facePlateRenderer.GetPropertyBlock(faceMpb);
            faceMpb.SetFloat(ExprIndexId, atlasSlot);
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
