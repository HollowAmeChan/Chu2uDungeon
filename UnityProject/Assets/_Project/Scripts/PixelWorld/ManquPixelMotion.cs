using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum ManquExpression
    {
        Idle    = 0, // manqu_07 signature: big bright-highlighted oval eyes + peach blush + sweet CLOSED tiny mouth
        Blink   = 1, // Single-slot crisp closed-eye blink
        HappyD  = 2, // manqu_01 classic joyful open 'D' laughing mouth
        HappyXD = 3, // hazel_chibi_expr_02 energetic '> <' eyes + playful tongue grin
        Shock   = 4, // hazel_chibi_expr_03 wide 'O O' shocked eyes + open panic mouth
        Cry     = 5, // manqu_08 "我哭了" big watery eyes + streaming cyan tears + quivering pout
        Smug    = 6, // manqu_08 "我装的" half-lidded teasing eyes + cheeky tongue (also Battle!)
        Sleepy  = 7  // Cozy droopy snooze eyes + tiny relaxed mouth
    }

    public enum ManquForm
    {
        Small = 0, // Mini low-lying curled grub (ref manqu_07 / manqu_04)
        Large = 1, // Medium 3-4 stacked upright-curved plump grub
        Giant = 2  // Tall 6-segment comical Jenga-stack boss grub (ref manqu_03)
    }

    public sealed class ManquPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            IdleWiggleBreath,
            HappyHopAndWiggle,
            HeadbuttSlam,
            CrySquashBounce,
            PatrolCrawl,
            TurntableSpin,
            ExpressionOnly
        }

        public ManquForm form = ManquForm.Small;
        public MotionType motion = MotionType.IdleWiggleBreath;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Articulated Pivots")]
        public Transform visualRoot;
        public Transform[] segmentPivots;
        public Transform headPivot;
        public Transform sideTailPivot;

        [Header("12 FPS Spring Chains")]
        public PixelSpringBone bodySpringChain;
        public PixelSpringBone sideTailSpring;

        [Header("Expression, Single-Slot Blink & 12 FPS Pixel FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public Material sparkleFxMaterial;
        public Material cryFxMaterial;
        public ManquExpression defaultExpression = ManquExpression.Idle;
        public bool autoBlink = true;
        public bool enableEmotionFx;
        public float baseYaw;
        public float phaseOffset;

        private static readonly int ExprIndexId = Shader.PropertyToID("_ExprIndex");
        private static readonly int FrameIndexId = Shader.PropertyToID("_FrameIndex");

        private Vector3 origin;
        private Vector3[] segmentRestLocalPos;
        private Vector3 headRestLocalPos;
        private MaterialPropertyBlock faceMpb;
        private MaterialPropertyBlock fxMpb;
        private int exprOverride = -1;
        private MotionType showcaseDefaultMotion;
        private bool cachedDefaults;

        private static readonly string[] SandboxMotionLabels =
        {
            "0 叠叠晃", "1 开心跳扭", "2 甩头重击", "3 压扁爆哭", "4 蠕动巡逻", "5 16向转台", "6 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 待机", "1 眨眼", "2 大笑D", "3 ><笑", "4 震惊", "5 爆哭", "6 得意", "7 困倦"
        };

        public string MascotSpeciesId => "Manqu";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "情绪FX";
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
            motion = MotionType.IdleWiggleBreath;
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
            if (segmentPivots != null && segmentPivots.Length > 0)
            {
                segmentRestLocalPos = new Vector3[segmentPivots.Length];
                for (int i = 0; i < segmentPivots.Length; i++)
                    segmentRestLocalPos[i] = segmentPivots[i] != null ? segmentPivots[i].localPosition : Vector3.zero;
            }
            if (headPivot != null)
                headRestLocalPos = headPivot.localPosition;
            cachedDefaults = true;
        }

        public void SetClockFps(int fps)
        {
            clock.fps = fps;
            clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            if (bodySpringChain != null) bodySpringChain.SetClockFps(fps);
            if (sideTailSpring != null) sideTailSpring.SetClockFps(fps);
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
                0 => MotionType.IdleWiggleBreath,
                1 => MotionType.PatrolCrawl,
                2 => MotionType.HappyHopAndWiggle,
                3 => MotionType.HeadbuttSlam,
                4 => MotionType.CrySquashBounce,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (ManquExpression)Mathf.Clamp(index, 0, 7));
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
            float stretch = 1f;
            float yaw = baseYaw;
            float tiltZ = 0f;
            float headPitchDeg = 0f;
            float headRollDeg = 0f;
            float headYawDeg = 0f;
            float segWaveRollDeg = 0f;
            float segPitchDeg = 0f;
            float segCompress = 1f; // < 1 compresses stacked segments accordion-style!
            float sideTailRollDeg = 0f;
            bool showFx = false;
            bool useCryFx = false;
            int fxFrame = 0;

            ManquExpression shownExpr = exprOverride >= 0
                ? (ManquExpression)Mathf.Clamp(exprOverride, 0, 7)
                : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (enableEmotionFx)
                {
                    int cycle = frame % 12;
                    showFx = cycle >= 2 && cycle <= 7;
                    fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                    useCryFx = shownExpr == ManquExpression.Cry;
                }
                shownExpr = ApplySingleSlotBlink(shownExpr, frame);
                ApplyExpression(shownExpr);
                ApplyEmotionFx(showFx, fxFrame, useCryFx);
                BillboardEmotionFx();
                return;
            }

            bool isStacked = segmentPivots != null && segmentPivots.Length > 0;

            switch (motion)
            {
                case MotionType.IdleWiggleBreath:
                {
                    int beat = (frame / 5) % 2;
                    int sway = (frame / 4) % 4;
                    if (isStacked)
                    {
                        // Comical Jenga-like 12 FPS wave sway along stacked creamy segments!
                        float amp = form == ManquForm.Giant ? 6.5f : 5.0f;
                        segWaveRollDeg = sway == 1 ? amp : (sway == 3 ? -amp : 0f);
                        segPitchDeg = beat == 1 ? -1.5f : 0.5f;
                        segCompress = beat == 1 ? 1.02f : 0.97f;
                        headRollDeg = sway == 1 ? 4.0f : (sway == 3 ? -4.0f : 0f);
                        headPitchDeg = beat == 1 ? -7.0f : -3.5f; // sweet slight upward gaze for 50 deg overhead camera!
                        stretch = beat == 1 ? 1.02f : 0.98f;
                    }
                    else
                    {
                        // Small mini grub: super cute cozy breathing + sweet slight upward gaze
                        height = 0f;
                        stretch = beat == 1 ? 1.03f : 0.96f;
                        headPitchDeg = beat == 1 ? -8.0f : -4.0f;
                        headRollDeg = sway == 1 ? 4.5f : (sway == 3 ? -4.5f : 0f);
                        sideTailRollDeg = beat == 1 ? -6.0f : 4.0f;
                    }
                    break;
                }

                case MotionType.HappyHopAndWiggle:
                {
                    // 12-tick (1.0s at 12 FPS) cheerful bouncy hop + wiggle + HappyD/HappyXD + sparkles!
                    int cycle = frame % 12;
                    if (cycle <= 1)
                    {
                        stretch = 0.91f;
                        segCompress = 0.88f;
                        headPitchDeg = 6.0f;
                    }
                    else if (cycle <= 7)
                    {
                        int step = cycle - 2; // 0..5
                        height = (step == 0 || step == 2 || step == 4) ? Texel * (form == ManquForm.Small ? 2f : 1f) : 0f;
                        stretch = (step % 2 == 0) ? 1.06f : 0.95f;
                        tiltZ = (step % 2 == 0) ? -5.0f : 5.0f;
                        segWaveRollDeg = (step % 2 == 0) ? -7.5f : 7.5f;
                        segCompress = (step % 2 == 0) ? 1.05f : 0.94f;
                        headRollDeg = (step % 2 == 0) ? -7.0f : 7.0f;
                        headPitchDeg = (step % 2 == 0) ? -6.0f : 2.0f;
                        sideTailRollDeg = (step % 2 == 0) ? -14.0f : 10.0f;
                        showFx = true;
                        fxFrame = step;
                        if (exprOverride < 0 && step >= 1 && step <= 4)
                            shownExpr = form == ManquForm.Small ? ManquExpression.HappyD : ManquExpression.HappyXD;
                    }
                    else
                    {
                        stretch = cycle == 8 ? 0.94f : 1.0f;
                        segCompress = cycle == 8 ? 0.92f : 1.0f;
                        headRollDeg = (cycle % 2 == 0) ? 3.0f : -3.0f;
                    }
                    break;
                }

                case MotionType.HeadbuttSlam:
                {
                    // 18-tick (1.5s at 12 FPS) spring-loaded forward headbutt whip slam!
                    int cycle = frame % 18;
                    if (cycle < 5)
                    {
                        // Wind-up: coil & lean back + compress stack!
                        stretch = 0.90f;
                        segCompress = 0.84f;
                        segPitchDeg = form == ManquForm.Giant ? -9.5f : -7.5f;
                        headPitchDeg = -10.0f;
                        if (exprOverride < 0) shownExpr = ManquExpression.Smug;
                    }
                    else if (cycle < 9)
                    {
                        // SNAP FORWARD WHIP SLAM!
                        int step = cycle - 5;
                        height = step == 0 ? Texel : 0f;
                        stretch = step == 0 ? 1.07f : 0.93f;
                        segCompress = step == 0 ? 1.06f : 0.92f;
                        segPitchDeg = step <= 1 ? (form == ManquForm.Giant ? 12.5f : 10.5f) : 6.0f;
                        headPitchDeg = step <= 1 ? 18.0f : 8.0f;
                        sideTailRollDeg = -18.0f;
                        if (exprOverride < 0) shownExpr = ManquExpression.Smug;
                    }
                    else if (cycle < 13)
                    {
                        // Spring rebound wobble!
                        int step = cycle - 9;
                        segPitchDeg = (step % 2 == 0) ? -5.0f : 3.5f;
                        segWaveRollDeg = (step % 2 == 0) ? 6.0f : -6.0f;
                        stretch = step == 0 ? 1.04f : 0.98f;
                    }
                    break;
                }

                case MotionType.CrySquashBounce:
                {
                    // 16-tick (1.33s at 12 FPS) dramatic hurt accordion squash + manqu_08 streaming tears!
                    int cycle = frame % 16;
                    if (cycle < 4)
                    {
                        // Heavy impact squash!
                        stretch = cycle < 2 ? 0.78f : 0.84f;
                        segCompress = cycle < 2 ? 0.62f : 0.72f;
                        headPitchDeg = 10.0f;
                        tiltZ = (cycle % 2 == 0) ? -6.0f : 6.0f;
                        if (exprOverride < 0) shownExpr = ManquExpression.Shock;
                    }
                    else if (cycle < 12)
                    {
                        // Quivering cry & elastic wobble!
                        int step = cycle - 4;
                        stretch = (step % 2 == 0) ? 0.94f : 1.04f;
                        segCompress = (step % 2 == 0) ? 0.86f : 1.04f;
                        tiltZ = (step % 2 == 0) ? -4.5f : 4.5f;
                        segWaveRollDeg = (step % 2 == 0) ? -6.0f : 6.0f;
                        headRollDeg = (step % 2 == 0) ? -6.0f : 6.0f;
                        headPitchDeg = 6.0f;
                        showFx = true;
                        useCryFx = true;
                        fxFrame = Mathf.Clamp(step % 6, 0, 5);
                        if (exprOverride < 0) shownExpr = ManquExpression.Cry;
                    }
                    else
                    {
                        stretch = 0.98f;
                        segCompress = 0.96f;
                        headPitchDeg = 3.0f;
                        if (exprOverride < 0) shownExpr = ManquExpression.Cry;
                    }
                    break;
                }

                case MotionType.PatrolCrawl:
                {
                    // Layer 1: smooth root XZ patrol; Layer 2: strict 12 FPS 16-dir facing & inching caterpillar wiggle!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 0.85f) * 0.62f, 0f, Mathf.Cos(u * 0.85f) * 0.24f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 0.85f) * 0.62f, -Mathf.Sin(t * 0.85f) * 0.24f) * Mathf.Rad2Deg, 22.5f);
                    int wstep = (frame / 2) % 4;
                    height = (wstep == 1 || wstep == 3) ? Texel : 0f;
                    stretch = (wstep == 1 || wstep == 3) ? 1.05f : 0.93f;
                    tiltZ = wstep == 1 ? 5.5f : (wstep == 3 ? -5.5f : 0f);
                    segWaveRollDeg = wstep == 1 ? 6.5f : (wstep == 3 ? -6.5f : 0f);
                    segCompress = (wstep == 1 || wstep == 3) ? 1.04f : 0.92f;
                    headYawDeg = wstep == 1 ? 7.0f : (wstep == 3 ? -7.0f : 0f);
                    headPitchDeg = (wstep == 1 || wstep == 3) ? -4.0f : 3.0f;
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    int beat = (frame / 6) % 2;
                    headRollDeg = beat == 1 ? 3.0f : -3.0f;
                    segWaveRollDeg = beat == 1 ? 3.5f : -3.5f;
                    break;
                }
            }

            if (enableEmotionFx && motion != MotionType.HappyHopAndWiggle && motion != MotionType.CrySquashBounce)
            {
                int cycle = frame % 12;
                showFx = cycle >= 2 && cycle <= 7;
                fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
                useCryFx = shownExpr == ManquExpression.Cry;
            }

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, yaw, tiltZ);
                visualRoot.localPosition = Vector3.up * height;
                float width = 1f / Mathf.Sqrt(Mathf.Max(0.30f, stretch));
                visualRoot.localScale = new Vector3(width, stretch, width);
            }

            if (isStacked)
            {
                int n = segmentPivots.Length;
                for (int i = 0; i < n; i++)
                {
                    Transform seg = segmentPivots[i];
                    if (seg == null) continue;
                    // Phase-staggered playful S-wave up the cream ring stack!
                    float waveSign = (i % 2 == 0) ? 1f : 0.85f;
                    float segRoll = segWaveRollDeg * waveSign;
                    float segPitch = segPitchDeg * (0.85f + 0.15f * i);
                    seg.localRotation = Quaternion.Euler(segPitch, 0f, segRoll);
                    if (segmentRestLocalPos != null && i < segmentRestLocalPos.Length)
                    {
                        Vector3 rest = segmentRestLocalPos[i];
                        seg.localPosition = new Vector3(rest.x, rest.y * segCompress, rest.z);
                    }
                }
            }

            if (headPivot != null)
            {
                headPivot.localRotation = Quaternion.Euler(headPitchDeg, headYawDeg, headRollDeg);
                headPivot.localPosition = new Vector3(headRestLocalPos.x, headRestLocalPos.y * segCompress, headRestLocalPos.z);
            }

            if (sideTailPivot != null)
            {
                sideTailPivot.localRotation = Quaternion.Euler(0f, 0f, sideTailRollDeg);
            }

            shownExpr = ApplySingleSlotBlink(shownExpr, frame);
            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxFrame, useCryFx);
            BillboardEmotionFx();
        }

        ManquExpression ApplySingleSlotBlink(ManquExpression current, int frame)
        {
            if (!autoBlink || exprOverride >= 0) return current;
            if (current == ManquExpression.Idle || current == ManquExpression.HappyD)
            {
                if ((frame % 46) >= 44) return ManquExpression.Blink;
            }
            return current;
        }

        void ApplyExpression(ManquExpression expr)
        {
            if (facePlateRenderer == null) return;
            faceMpb ??= new MaterialPropertyBlock();
            facePlateRenderer.GetPropertyBlock(faceMpb);
            faceMpb.SetFloat(ExprIndexId, (float)expr);
            facePlateRenderer.SetPropertyBlock(faceMpb);
        }

        void ApplyEmotionFx(bool visible, int fxFrame, bool cryMode)
        {
            if (emotionFxRenderer == null) return;
            emotionFxRenderer.enabled = visible;
            if (!visible) return;
            Material desired = cryMode && cryFxMaterial != null ? cryFxMaterial : sparkleFxMaterial;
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
