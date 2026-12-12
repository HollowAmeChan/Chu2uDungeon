using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum QimingzheExpression
    {
        DumbStare   = 0, // 经典呆滞圆滚滚大金瞳 + w 嘴 + 粉腮红粗胡须（1:1 51a767d0）
        SmugSquint  = 1, // 灵魂斜眼半眯嘲讽笑 + 歪 w 嘴（1:1 ecd82fe6）
        PixelShades = 2, // 8-bit 酷炫黑墨镜带白像素反光点（1:1 7862b405）
        BlankDerp   = 3  // 极度呆傻斗鸡豆豆眼 + 傻张嘴 o
    }

    public sealed class QimingzhePixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            MochiBreath,
            GoofyHopRoll,
            SmugShrug,
            HitSquashPop,
            TailWhipWag,
            TurntableSpin,
            ExpressionOnly
        }

        public MotionType motion = MotionType.MochiBreath;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Articulated Pivots")]
        public Transform visualRoot;
        public Transform tailPivot;
        public Transform hatPivot;
        public GameObject shades3DProp;
        public PixelSpringBone tailSpringBone;
        public PixelSpringBone hatTipSpringBone;

        [Header("Expression & 12 FPS Comedy FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public QimingzheExpression defaultExpression = QimingzheExpression.DumbStare;
        public bool enableEmotionFx;
        public bool show3DShades;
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
            "0 麻薯呼吸", "1 滑稽滚跳", "2 嘲讽抖肩", "3 拍扁弹回",
            "4 猛甩猫尾", "5 16向转台", "6 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 呆萌金瞳", "1 斜眼嘲讽", "2 像素墨镜", "3 斗鸡呆傻"
        };

        public string MascotSpeciesId => "Qimingzhe";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "搞笑特效FX";
        public bool SpecialToggleA => enableEmotionFx;
        public bool HasSpecialToggleB => shades3DProp != null;
        public string SpecialToggleBLabel => "3D像素墨镜";
        public bool SpecialToggleB => show3DShades;
        public Transform VisualRootTransform => visualRoot != null ? visualRoot : transform;

        public string[] GetMotionLabels() => SandboxMotionLabels;
        public string[] GetExpressionLabels() => SandboxExpressionLabels;

        public void PrepareForSandbox()
        {
            CacheDefaults();
            baseYaw = 0f;
            phaseOffset = 0f;
            motion = MotionType.MochiBreath;
            origin = Vector3.zero;
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ApplyShadesProp();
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

        public void SetSpecialToggleB(bool enabled)
        {
            show3DShades = enabled;
            ApplyShadesProp();
        }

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
            ApplyShadesProp();
            ApplyExpression(defaultExpression);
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
            if (tailSpringBone != null) tailSpringBone.ResetState();
            if (hatTipSpringBone != null) hatTipSpringBone.ResetState();
        }

        void ApplyShadesProp()
        {
            if (shades3DProp != null && shades3DProp.activeSelf != show3DShades)
                shades3DProp.SetActive(show3DShades);
        }

        public void SetClockFps(int fps)
        {
            clock.fps = fps;
            clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            if (tailSpringBone != null) tailSpringBone.SetClockFps(fps);
            if (hatTipSpringBone != null) hatTipSpringBone.SetClockFps(fps);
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
                0 => MotionType.MochiBreath,
                1 => MotionType.GoofyHopRoll,
                2 => MotionType.SmugShrug,
                3 => MotionType.HitSquashPop,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (QimingzheExpression)Mathf.Clamp(index, 0, 3));
        }

        public int CycleExpressionIndex()
        {
            int next = ((exprOverride < 0 ? (int)defaultExpression : exprOverride) + 1) % 4;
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
            float tailYaw = 0f;
            float tailRoll = 0f;
            float hatTiltZ = 0f;
            bool showFx = false;
            int fxFrame = 0;

            QimingzheExpression shownExpr = exprOverride >= 0
                ? (QimingzheExpression)Mathf.Clamp(exprOverride, 0, 3)
                : defaultExpression;

            ApplyShadesProp();

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                }
                ApplyMochiPose(0f, 0f, baseYaw, 0f, 1f, 1f, 0f, 0f, 0f);
                ApplyExpression(shownExpr);
                ApplyEmotionFx(showFx, fxFrame);
                BillboardEmotionFx();
                return;
            }

            switch (motion)
            {
                case MotionType.MochiBreath:
                {
                    // Soft squishy mochi cat breathing + leisurely big-tail swish!
                    int beat = (frame / 3) % 6;
                    if (beat == 0)      { stretchY = 0.94f; tailYaw = -12f; tailRoll = -5f; }
                    else if (beat == 1) { stretchY = 0.97f; tailYaw = -4f;  tailRoll = -2f; }
                    else if (beat == 2) { height = Texel; stretchY = 1.04f; tailYaw = 10f; tailRoll = 5f; }
                    else if (beat == 3) { stretchY = 1.02f; tailYaw = 16f;  tailRoll = 7f; }
                    else if (beat == 4) { stretchY = 0.98f; tailYaw = 6f;   tailRoll = 2f; }
                    else                { stretchY = 0.95f; tailYaw = -8f;  tailRoll = -4f; }
                    break;
                }

                case MotionType.GoofyHopRoll:
                {
                    // Comedic bouncing mochi roll patrol (smooth XZ + bouncy 12 FPS wobble-hops!)
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 0.95f) * 0.72f, 0f, Mathf.Cos(u * 0.95f) * 0.28f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 0.95f) * 0.72f, -Mathf.Sin(t * 0.95f) * 0.28f) * Mathf.Rad2Deg, 22.5f);

                    int step = frame % 8;
                    if (step <= 1)
                    {
                        height = 0f;
                        stretchY = 0.80f;
                        tiltZ = -7f;
                        tailYaw = -16f;
                    }
                    else if (step <= 4)
                    {
                        height = (step == 3) ? Texel * 5f : Texel * 3f;
                        stretchY = (step == 2) ? 1.15f : (step == 3 ? 1.05f : 0.98f);
                        pitchX = (step == 3) ? 14f : 6f;
                        tiltZ = (step == 2) ? 12f : (step == 3 ? -12f : 6f);
                        tailYaw = (step % 2 == 0) ? 24f : -22f;
                        tailRoll = (step % 2 == 0) ? 12f : -10f;
                        hatTiltZ = -tiltZ * 0.9f;
                    }
                    else
                    {
                        height = 0f;
                        stretchY = (step == 5) ? 0.78f : (step == 6 ? 1.06f : 0.97f);
                        tiltZ = (step == 5) ? 8f : -4f;
                        tailYaw = (step == 5) ? 18f : -8f;
                        hatTiltZ = -tiltZ * 1.1f;
                    }
                    break;
                }

                case MotionType.SmugShrug:
                {
                    // Iconic comedic smug shoulder-shrug taunt ("heh~" bounce + side-eye squint + cheeky tail sway!)
                    int cycle = frame % 12;
                    int s = cycle % 4;
                    height = (s == 1) ? Texel : 0f;
                    stretchY = (s == 0) ? 0.89f : ((s == 1) ? 1.09f : ((s == 2) ? 0.92f : 1.03f));
                    tiltZ = (cycle < 6) ? (s % 2 == 0 ? 9.5f : 5.5f) : (s % 2 == 0 ? -9.5f : -5.5f);
                    pitchX = (s == 1) ? -6f : 3f;
                    tailYaw = (cycle % 2 == 0) ? 24f : -20f;
                    tailRoll = (cycle % 2 == 0) ? 11f : -9f;
                    hatTiltZ = -tiltZ * 0.85f;
                    showFx = cycle >= 1 && cycle <= 10;
                    fxFrame = (cycle - 1) % 6;
                    if (exprOverride < 0 && !show3DShades)
                        shownExpr = QimingzheExpression.SmugSquint;
                    break;
                }

                case MotionType.HitSquashPop:
                {
                    // Hilarious 22-tick pancake splat -> BlankDerp cross-eyed freeze -> elastic boing rebound!
                    int cycle = frame % 22;
                    if (cycle < 4)
                    {
                        stretchY = 1.0f;
                        tailYaw = -6f;
                    }
                    else if (cycle < 12)
                    {
                        // SPLAT! Wide flat black cat mochi pancake!
                        int s = cycle - 4;
                        stretchY = s == 0 ? 0.56f : (s <= 5 ? 0.48f : 0.60f);
                        stretchXZ = 1f / Mathf.Sqrt(Mathf.Max(0.32f, stretchY));
                        tiltZ = (s % 2 == 0) ? 7f : -7f;
                        tailYaw = (s % 2 == 0) ? 28f : -24f;
                        tailRoll = -18f;
                        hatTiltZ = (s % 2 == 0) ? -12f : 12f;
                        if (exprOverride < 0) shownExpr = QimingzheExpression.BlankDerp;
                    }
                    else if (cycle < 18)
                    {
                        // Boing elastic spring-up!
                        int s = cycle - 12;
                        height = (s == 1 || s == 2) ? Texel * 4f : (s == 3 ? Texel * 2f : 0f);
                        stretchY = s == 0 ? 0.78f : (s == 1 ? 1.22f : (s == 2 ? 1.09f : (s == 3 ? 0.88f : 1.04f)));
                        tiltZ = (s % 2 == 0) ? -10f : 10f;
                        tailYaw = (s % 2 == 0) ? -22f : 22f;
                        showFx = s <= 5;
                        fxFrame = Mathf.Clamp(s, 0, 5);
                        if (exprOverride < 0) shownExpr = s <= 3 ? QimingzheExpression.BlankDerp : defaultExpression;
                    }
                    else
                    {
                        stretchY = 1.0f;
                    }
                    break;
                }

                case MotionType.TailWhipWag:
                {
                    // Big goofy cat tail whip-wagging + silly body counter-wiggle!
                    int step = frame % 8;
                    float[] wagYaw = { -32f, -14f, 16f, 34f, 20f, -10f, -30f, -20f };
                    tailYaw = wagYaw[step];
                    tailRoll = wagYaw[step] * 0.45f;
                    tiltZ = -wagYaw[step] * 0.22f;
                    stretchY = (step == 0 || step == 3) ? 0.94f : ((step == 2 || step == 6) ? 1.05f : 1.0f);
                    height = (step == 2 || step == 6) ? Texel : 0f;
                    hatTiltZ = -tiltZ * 1.1f;
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    int beat = (frame / 4) % 4;
                    tailYaw = beat switch { 0 => -16f, 1 => 0f, 2 => 16f, _ => 0f };
                    stretchY = (beat == 1) ? 1.03f : 0.98f;
                    break;
                }
            }

            if (enableEmotionFx && motion != MotionType.SmugShrug && motion != MotionType.HitSquashPop)
            {
                int cycle = frame % 12;
                showFx = cycle >= 2 && cycle <= 7;
                fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
            }

            ApplyMochiPose(height, pitchX, yaw, tiltZ, stretchY, stretchXZ, tailYaw, tailRoll, hatTiltZ);
            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxFrame);
            BillboardEmotionFx();
        }

        void ApplyMochiPose(
            float height, float pitchX, float yaw, float tiltZ,
            float stretchY, float stretchXZ, float tailYaw, float tailRoll, float hatTiltZ)
        {
            float width = Mathf.Approximately(stretchXZ, 1f)
                ? 1f / Mathf.Sqrt(Mathf.Max(0.28f, stretchY))
                : stretchXZ;

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(pitchX, yaw, tiltZ);
                visualRoot.localPosition = Vector3.up * height;
                visualRoot.localScale = new Vector3(width, stretchY, width);
            }

            if (tailPivot != null)
                tailPivot.localRotation = Quaternion.Euler(0f, tailYaw, tailRoll);

            if (hatPivot != null)
                hatPivot.localRotation = Quaternion.Euler(0f, 0f, hatTiltZ);
        }

        void ApplyExpression(QimingzheExpression expr)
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
