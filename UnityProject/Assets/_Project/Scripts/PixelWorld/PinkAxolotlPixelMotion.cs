using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum PinkAxolotlExpression
    {
        Idle      = 0, // • w • soft wide-set dot eyes + sweet w mouth + sakura blush
        Happy     = 1, // ^ D ^ cheerful curved eyes + open happy smile
        BigGrin   = 2, // Iconic sumire_chibi_02 cheeky wide teeth grin
        Sleepy    = 3, // - w - cozy closed-eye snooze arcs (also used for single-slot Blink)
        Surprised = 4, // • o • wide alert dot eyes + round 'o' mouth (great for Hatch Pop!)
        Battle    = 5, // Determined inward-slanted eyebrows + puffed pout
        Hurt      = 6, // > ∩ < squeezed teary eyes + pouty mouth
        Shy       = 7  // ⌒ w ⌒ shy droopy eyes + extra rosy cheeks (ref sumire_chibi_03)
    }

    public sealed class PinkAxolotlPixelMotion : MonoBehaviour, ISandboxMascotRig
    {
        public enum MotionType
        {
            IdleSquashBreath,
            HappyWaveAndWag,
            SleepySnooze,
            HatchingEgg,
            PatrolWaddle,
            TurntableSpin,
            GiantBossBounce,
            ExpressionOnly
        }

        public MotionType motion = MotionType.IdleSquashBreath;
        public ActorAnimationClock clock = new ActorAnimationClock();

        [Header("Articulated Pivots")]
        public Transform visualRoot;
        public Transform headPivot;      // Used on Baby Prone (null on Adult where head is part of Body)
        public Transform gillLPivot;
        public Transform gillRPivot;
        public Transform armLPivot;      // Used on Adult Standing (null on Baby)
        public Transform armRPivot;      // Used on Adult Standing (null on Baby)
        public Transform tailPivot;

        [Header("Optional Hatching Egg Rig")]
        public Transform eggRoot;
        public Transform eggTopLidPivot;
        public Transform babyNestPivot;
        public Vector3 babyNestRestLocalPos = new Vector3(0f, 0.085f, 0.03f);

        [Header("Expression, Single-Slot Blink & 12 FPS Pixel FX")]
        public Renderer facePlateRenderer;
        public Renderer emotionFxRenderer;
        public PinkAxolotlExpression defaultExpression = PinkAxolotlExpression.Idle;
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
            "0 待机呼吸", "1 开心挥爪", "2 趴睡Zzz", "3 破壳彩蛋", "4 摇摆巡逻", "5 16向转台", "6 Boss弹跳", "7 仅表情"
        };

        private static readonly string[] SandboxExpressionLabels =
        {
            "0 •w•待机", "1 ^D^开心", "2 咧嘴笑", "3 困倦", "4 惊讶", "5 战斗", "6 受伤", "7 害羞"
        };

        public string MascotSpeciesId => "PinkAxolotl";
        public int ActiveMotionIndex => (int)motion;
        public int ActiveExpressionIndex => exprOverride >= 0 ? exprOverride : (int)defaultExpression;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "花瓣/气泡FX";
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
            motion = eggTopLidPivot != null ? MotionType.HatchingEgg : MotionType.IdleSquashBreath;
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
            if (eggTopLidPivot != null)
            {
                motion = poseIndex == 0 ? MotionType.HatchingEgg : MotionType.IdleSquashBreath;
                return;
            }
            motion = poseIndex switch
            {
                0 => MotionType.IdleSquashBreath,
                1 => MotionType.PatrolWaddle,
                2 => headPivot != null ? MotionType.SleepySnooze : MotionType.HappyWaveAndWag,
                3 => MotionType.GiantBossBounce,
                _ => showcaseDefaultMotion
            };
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (PinkAxolotlExpression)Mathf.Clamp(index, 0, 7));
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
            float headPitchDeg = 0f;
            float gillYawDeg = 0f;    // positive flares gills softly forward/outward
            float gillRollDeg = 0f;   // positive lifts gill tips playfully up
            float armLRollDeg = 0f;   // negative lifts ArmL (-X in Unity LH) up to wave!
            float armRRollDeg = 0f;   // positive lifts ArmR (+X in Unity LH) up!
            float armPitchDeg = 0f;
            float tailYawDeg = 0f;
            float lidOpenDeg = 0f;    // negative opens EggTopLid backward around rear hinge!
            float eggTiltZ = 0f;
            float babyNestYOffset = 0f;
            float babyNestScale = 0.84f;
            bool showFx = false;
            int fxFrame = 0;

            PinkAxolotlExpression shownExpr = exprOverride >= 0
                ? (PinkAxolotlExpression)Mathf.Clamp(exprOverride, 0, 7)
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
                    // Gentle integer-texel breathing (0px / +1px) + soft gill & tail sway
                    int beat = (frame / 5) % 2;
                    int sway = (frame / 4) % 4;
                    height = beat == 1 ? Texel : 0f;
                    stretch = beat == 1 ? 1.03f : 0.97f;
                    gillRollDeg = beat == 1 ? 5f : -3f;
                    tailYawDeg = sway == 1 ? 8f : (sway == 3 ? -8f : 0f);
                    headPitchDeg = beat == 1 ? -2f : 1f;
                    break;
                }

                case MotionType.HappyWaveAndWag:
                {
                    // Adult signature 12-tick (1.0s at 12 FPS) 'Happy Wave + Gill Wiggle + Tail Wag + Hearts/Petals'!
                    // Ref: pink_axolotl_09_standing_anim.gif
                    int cycle = frame % 12;
                    if (cycle <= 1)
                    {
                        height = 0f;
                        stretch = 0.94f;
                        armLRollDeg = -18f;
                        gillRollDeg = -4f;
                        tailYawDeg = -10f;
                    }
                    else if (cycle <= 7)
                    {
                        int step = cycle - 2; // 0..5
                        height = (step == 0 || step == 2 || step == 4) ? Texel : 0f;
                        stretch = (step % 2 == 0) ? 1.04f : 0.98f;
                        tiltZ = (step % 2 == 0) ? -3f : 3f;
                        // Enthusiastic left paw wave! (ArmL is at -X, negative Z roll swings paw UP!)
                        armLRollDeg = (step % 2 == 0) ? -68f : -44f;
                        armRRollDeg = (step % 2 == 0) ? 12f : 4f;
                        gillRollDeg = (step % 2 == 0) ? 11f : -5f;
                        gillYawDeg = (step % 2 == 0) ? 7f : -4f;
                        tailYawDeg = (step % 2 == 0) ? 16f : -16f;
                        showFx = true;
                        fxFrame = step;
                        if (exprOverride < 0 && step >= 1 && step <= 4)
                            shownExpr = PinkAxolotlExpression.Happy;
                    }
                    else
                    {
                        height = 0f;
                        stretch = cycle == 8 ? 0.97f : 1.0f;
                        armLRollDeg = cycle == 8 ? -20f : 0f;
                        gillRollDeg = 2f;
                        tailYawDeg = (cycle % 2 == 0) ? 7f : -7f;
                    }
                    break;
                }

                case MotionType.SleepySnooze:
                {
                    // Baby signature 18-tick (1.5s at 12 FPS) 'Cozy Snooze + Zzz & Water Bubbles'!
                    // Ref: pink_axolotl_05_sleep.png
                    int cycle = frame % 18;
                    int breath = (cycle / 6) % 3;
                    height = 0f;
                    stretch = breath == 1 ? 1.04f : (breath == 2 ? 0.95f : 0.99f);
                    headPitchDeg = breath == 1 ? 2f : 5f; // cozy head resting forward
                    gillRollDeg = breath == 1 ? 4f : -4f;
                    tailYawDeg = (cycle < 9) ? 6f : -6f;
                    if (exprOverride < 0) shownExpr = PinkAxolotlExpression.Sleepy;
                    if (cycle >= 3 && cycle <= 14)
                    {
                        showFx = true;
                        fxFrame = Mathf.Clamp((cycle - 3) / 2, 0, 5);
                    }
                    break;
                }

                case MotionType.HatchingEgg:
                {
                    // Theatrical 36-tick (3.0s at 12 FPS) 'Spotted Egg Hatching & Peek' Animation!
                    // Ref: pink_axolotl_03_hatch_egg.jpg
                    int cycle = frame % 36;
                    if (cycle < 10)
                    {
                        // Phase 1: Closed egg wobbles left/right & trembles before cracking!
                        lidOpenDeg = 0f;
                        babyNestYOffset = -Texel * 3f;
                        babyNestScale = 0.72f;
                        if (cycle == 2 || cycle == 6) { eggTiltZ = -7f; height = Texel; }
                        else if (cycle == 4 || cycle == 8) { eggTiltZ = 7f; height = Texel; }
                        else { eggTiltZ = 0f; height = 0f; }
                        if (exprOverride < 0) shownExpr = PinkAxolotlExpression.Sleepy;
                    }
                    else if (cycle < 16)
                    {
                        // Phase 2: CRACK & POP! Lid snaps open backward, Baby pops up surprised -> happy + HatchPopFX!
                        int step = cycle - 10; // 0..5
                        lidOpenDeg = step == 0 ? -44f : (step == 1 ? -86f : (step == 2 ? -102f : -92f));
                        babyNestYOffset = step == 0 ? Texel * 2f : (step <= 2 ? Texel * 5f : Texel * 4f);
                        babyNestScale = step == 0 ? 0.80f : 0.88f;
                        height = (step == 0 || step == 1) ? Texel : 0f;
                        stretch = step == 1 ? 1.06f : 1.0f;
                        headPitchDeg = step <= 2 ? -8f : -4f;
                        gillRollDeg = step % 2 == 0 ? 14f : 6f;
                        tailYawDeg = step % 2 == 0 ? 15f : -15f;
                        showFx = true;
                        fxFrame = step;
                        if (exprOverride < 0)
                            shownExpr = step <= 2 ? PinkAxolotlExpression.Surprised : PinkAxolotlExpression.Happy;
                    }
                    else if (cycle < 28)
                    {
                        // Phase 3: Joyful peek inside cracked egg! Wiggling gills, nodding, smiling!
                        int sub = cycle - 16;
                        lidOpenDeg = -92f + ((sub % 4 == 0) ? -3f : 0f);
                        babyNestYOffset = (sub % 4 < 2) ? Texel * 4f : Texel * 3f;
                        babyNestScale = 0.88f;
                        headPitchDeg = (sub % 4 < 2) ? -5f : 0f;
                        gillRollDeg = (sub % 2 == 0) ? 10f : -4f;
                        tailYawDeg = (sub % 2 == 0) ? 14f : -14f;
                        if (exprOverride < 0)
                            shownExpr = (sub >= 6 && sub <= 9) ? PinkAxolotlExpression.BigGrin : PinkAxolotlExpression.Happy;
                    }
                    else
                    {
                        // Phase 4: Shy tuck-in & lid smoothly closes back down for seamless loop!
                        int sub = cycle - 28; // 0..7
                        if (sub <= 2)
                        {
                            lidOpenDeg = -84f + sub * 20f;
                            babyNestYOffset = Texel * (3 - sub);
                            babyNestScale = 0.84f - sub * 0.03f;
                            if (exprOverride < 0) shownExpr = PinkAxolotlExpression.Shy;
                        }
                        else if (sub <= 4)
                        {
                            lidOpenDeg = sub == 3 ? -26f : -8f;
                            babyNestYOffset = -Texel * 2f;
                            babyNestScale = 0.74f;
                            if (exprOverride < 0) shownExpr = PinkAxolotlExpression.Sleepy;
                        }
                        else
                        {
                            lidOpenDeg = 0f;
                            babyNestYOffset = -Texel * 3f;
                            babyNestScale = 0.72f;
                            height = sub == 5 ? Texel : 0f;
                            stretch = sub == 6 ? 0.94f : 1.0f;
                            if (exprOverride < 0) shownExpr = PinkAxolotlExpression.Sleepy;
                        }
                    }
                    break;
                }

                case MotionType.PatrolWaddle:
                {
                    // Layer 1: smooth root XZ patrol; Layer 2: strict 12 FPS 16-dir facing & integer-texel hop/waddle!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u * 0.90f) * 0.68f, 0f, Mathf.Cos(u * 0.90f) * 0.26f);
                    transform.localRotation = Quaternion.identity;
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t * 0.90f) * 0.68f, -Mathf.Sin(t * 0.90f) * 0.26f) * Mathf.Rad2Deg, 22.5f);
                    int wstep = (frame / 2) % 4;
                    height = (wstep == 1 || wstep == 3) ? Texel : 0f;
                    tiltZ = wstep == 1 ? 5.5f : (wstep == 3 ? -5.5f : 0f);
                    stretch = (wstep == 1 || wstep == 3) ? 1.04f : 0.95f;
                    armPitchDeg = wstep == 1 ? 20f : (wstep == 3 ? -20f : 0f);
                    gillRollDeg = (wstep == 1 || wstep == 3) ? 9f : -4f;
                    tailYawDeg = wstep == 1 ? 15f : (wstep == 3 ? -15f : 0f);
                    break;
                }

                case MotionType.TurntableSpin:
                {
                    // 16-direction discrete turntable (22.5 deg every 6 ticks = 0.5s at 12 FPS, SOP v2.4!)
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    int beat = (frame / 6) % 2;
                    gillRollDeg = beat == 1 ? 5f : -3f;
                    tailYawDeg = beat == 1 ? 8f : -8f;
                    break;
                }

                case MotionType.GiantBossBounce:
                {
                    // 1.60x CherryBoss playful mighty bounce + wide gill flare + battle expression!
                    int cycle = frame % 24;
                    if (cycle < 10)
                    {
                        height = 0f;
                        stretch = 0.92f;
                        gillRollDeg = -7f;
                        armLRollDeg = 8f;
                        armRRollDeg = -8f;
                        tailYawDeg = (cycle % 4 < 2) ? 10f : -10f;
                    }
                    else if (cycle < 16)
                    {
                        height = cycle < 13 ? Texel * 2f : Texel;
                        stretch = 1.08f;
                        gillRollDeg = 18f;
                        armLRollDeg = -46f;
                        armRRollDeg = 46f;
                        tailYawDeg = (cycle % 2 == 0) ? 18f : -18f;
                        if (exprOverride < 0) shownExpr = PinkAxolotlExpression.Battle;
                    }
                    else
                    {
                        height = 0f;
                        stretch = cycle == 16 ? 0.89f : 1.0f;
                        gillRollDeg = cycle == 16 ? -12f : 0f;
                        tailYawDeg = (cycle % 4 < 2) ? 7f : -7f;
                    }
                    break;
                }
            }

            if (enableEmotionFx && motion != MotionType.HappyWaveAndWag && motion != MotionType.SleepySnooze && motion != MotionType.HatchingEgg)
            {
                int cycle = frame % 12;
                showFx = cycle >= 2 && cycle <= 7;
                fxFrame = Mathf.Clamp(cycle - 2, 0, 5);
            }

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, yaw, tiltZ + eggTiltZ);
                visualRoot.localPosition = Vector3.up * height;
                float width = 1f / Mathf.Sqrt(Mathf.Max(0.25f, stretch));
                visualRoot.localScale = new Vector3(width, stretch, width);
            }

            if (eggTopLidPivot != null)
                eggTopLidPivot.localRotation = Quaternion.Euler(lidOpenDeg, 0f, 0f);

            if (babyNestPivot != null)
            {
                bool sealedEgg = eggTopLidPivot != null && lidOpenDeg > -4f;
                if (babyNestPivot.gameObject.activeSelf == sealedEgg)
                    babyNestPivot.gameObject.SetActive(!sealedEgg);
                babyNestPivot.localPosition = babyNestRestLocalPos + Vector3.up * babyNestYOffset;
                babyNestPivot.localScale = Vector3.one * babyNestScale;
            }

            if (headPivot != null)
                headPivot.localRotation = Quaternion.Euler(headPitchDeg, 0f, 0f);

            // Unity LH (+Z roll lifts +X toward +Y):
            // GillL & ArmL are on character's own LEFT (-X in Unity LH when facing +Z) -> negative Z roll lifts UP!
            // GillR & ArmR are on character's own RIGHT (+X in Unity LH when facing +Z) -> positive Z roll lifts UP!
            if (gillLPivot != null)
                gillLPivot.localRotation = Quaternion.Euler(0f, -gillYawDeg, -gillRollDeg);
            if (gillRPivot != null)
                gillRPivot.localRotation = Quaternion.Euler(0f, gillYawDeg, gillRollDeg);

            if (armLPivot != null)
                armLPivot.localRotation = Quaternion.Euler(armPitchDeg, 0f, armLRollDeg);
            if (armRPivot != null)
                armRPivot.localRotation = Quaternion.Euler(-armPitchDeg, 0f, armRRollDeg);

            if (tailPivot != null)
                tailPivot.localRotation = Quaternion.Euler(0f, tailYawDeg, 0f);

            shownExpr = ApplySingleSlotBlink(shownExpr, frame);
            ApplyExpression(shownExpr);
            ApplyEmotionFx(showFx, fxFrame);
            BillboardEmotionFx();
        }

        PinkAxolotlExpression ApplySingleSlotBlink(PinkAxolotlExpression current, int frame)
        {
            if (!autoBlink || exprOverride >= 0) return current;
            if (current == PinkAxolotlExpression.Idle ||
                current == PinkAxolotlExpression.Surprised ||
                current == PinkAxolotlExpression.Battle)
            {
                if ((frame % 44) >= 42) return PinkAxolotlExpression.Sleepy;
            }
            return current;
        }

        void ApplyExpression(PinkAxolotlExpression expr)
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
