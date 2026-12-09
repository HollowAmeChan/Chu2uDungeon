using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum CosmicCatExpression
    {
        InvertedV = 0,   // ^ 官方经典倒V嘴
        FlatDash = 1,    // — 一字嘴（呆萌/蓄力）
        CatSmileW = 2,   // w 猫猫嘴（开心/亲近）
        RadioWaveO = 3,  // o 发电波嘴
        HappyD = 4,      // D 大笑嘴
        HurtPout = 5,    // ∩ 受击撇嘴
        SleepyDot = 6,   // • 困倦小点
        SmugDoubleW = 7  // :3 得意猫嘴
    }

    public sealed class CosmicCatPixelMotion : MonoBehaviour
    {
        public enum MotionType { PatrolHop, IdleSquashBreath, TurntableSpin, GiantFoeLunge, RadioWaveBroadcast, ExpressionOnly }

        public MotionType motion = MotionType.IdleSquashBreath;
        public ActorAnimationClock clock = new ActorAnimationClock();
        public Transform visualRoot, fxRoot;
        public Material live, jelly, solid;
        public bool comparison;

        [Header("Expression & 12 FPS Radio-Wave Broadcast")]
        public Renderer mouthRenderer;
        public Renderer signalWaveRenderer;
        public CosmicCatExpression defaultExpression = CosmicCatExpression.InvertedV;
        public bool enableRadioWave;
        public float baseYaw;
        public float phaseOffset;

        private static readonly int ExprIndexId = Shader.PropertyToID("_ExprIndex");
        private static readonly int FrameIndexId = Shader.PropertyToID("_FrameIndex");

        private Renderer[] bodies;
        private Vector3 origin;
        private MaterialPropertyBlock mouthMpb;
        private MaterialPropertyBlock waveMpb;
        private int exprOverride = -1;
        private int waveOverride = -1; // -1 = use default/motion, 0 = force off, 1 = force on

        void Awake()
        {
            origin = transform.localPosition;
            ApplyExpression(defaultExpression);
            ApplySignalWave(false, 0);
        }

        public void SetSolid(bool enabled)
        {
            if (!visualRoot) return;
            if (bodies == null) bodies = visualRoot.GetComponentsInChildren<Renderer>(true);
            foreach (var r in bodies)
            {
                if (r == mouthRenderer || r == signalWaveRenderer) continue;
                var materials = r.sharedMaterials;
                bool changed = false;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    if (materials[slot] == live || materials[slot] == jelly || materials[slot] == solid)
                    {
                        var target = enabled && !comparison ? solid : jelly;
                        if (target != null && materials[slot] != target)
                        {
                            materials[slot] = target;
                            changed = true;
                        }
                    }
                }
                if (changed) r.sharedMaterials = materials;
            }
        }

        public void SetExpressionOverride(int index)
        {
            exprOverride = index;
            ApplyExpression(index < 0 ? defaultExpression : (CosmicCatExpression)Mathf.Clamp(index, 0, 7));
        }

        public void SetRadioWaveOverride(int mode)
        {
            waveOverride = mode;
        }

        void Update()
        {
            clock.Tick(Time.timeSinceLevelLoad);
            float t = clock.SampledTime + phaseOffset;
            float u = clock.ContinuousTime + phaseOffset;
            int frame = Mathf.Abs(clock.FrameIndex + Mathf.RoundToInt(phaseOffset * Mathf.Max(1, clock.fps)));

            bool broadcasting = waveOverride == 1 || (waveOverride < 0 && (motion == MotionType.RadioWaveBroadcast || enableRadioWave));
            CosmicCatExpression shownExpr = exprOverride >= 0 ? (CosmicCatExpression)Mathf.Clamp(exprOverride, 0, 7) : defaultExpression;

            if (motion == MotionType.ExpressionOnly)
            {
                if (broadcasting)
                {
                    int cycle = frame % 12;
                    bool showArc = cycle <= 9;
                    int wf = cycle <= 2 ? 0 : Mathf.Min(5, (cycle - 2));
                    if (exprOverride < 0)
                        shownExpr = cycle <= 2 ? CosmicCatExpression.FlatDash : (cycle <= 8 ? CosmicCatExpression.RadioWaveO : defaultExpression);
                    ApplySignalWave(showArc, wf);
                }
                else
                {
                    ApplySignalWave(false, 0);
                }
                ApplyExpression(shownExpr);
                BillboardSignalWave();
                return;
            }

            const float Texel = 1f / PixelGrid.WorldPixelsPerMeter;
            float height = 0f, stretch = 1f, yaw = baseYaw, tiltZ = 0f;
            bool showWave = false;
            int waveFrame = 0;

            switch (motion)
            {
                case MotionType.PatrolHop:
                    // Layer 1 (Programmatic root translation only): smooth world-space locomotion; root rotation NEVER rotates continuously!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u) * .85f, 0, Mathf.Cos(u) * .34f);
                    transform.localRotation = Quaternion.identity;
                    // Layer 2 (Unified 12 FPS art/pose layer): quantized 16-dir facing + hop + squash in lockstep!
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t) * .85f, -Mathf.Sin(t) * .34f) * Mathf.Rad2Deg, 22.5f);
                    height = Mathf.Round((Mathf.Abs(Mathf.Sin(t * 4f)) * .24f) / Texel) * Texel;
                    stretch = .90f + height * .85f;
                    break;

                case MotionType.IdleSquashBreath:
                {
                    // Clean 4-beat discrete pixel-jelly breath (exact 0px / +1px integer texel step!)
                    int beat = (frame / 4) % 2;
                    height = beat == 1 ? Texel : 0f;
                    stretch = beat == 1 ? 1.05f : 0.96f;
                    if (fxRoot) fxRoot.localPosition = new Vector3(.42f * Mathf.Cos(u * 3f), 1.2f + .12f * Mathf.Sin(u * 4f), .42f * Mathf.Sin(u * 3f));
                    break;
                }

                case MotionType.TurntableSpin:
                    yaw = baseYaw + PixelGrid.Angle((frame / 6) * 22.5f, 22.5f);
                    break;

                case MotionType.GiantFoeLunge:
                {
                    float phase = Mathf.Repeat(t, 3f) / 3f;
                    stretch = phase < .55f ? .90f : phase < .70f ? 1.12f : 1f;
                    transform.localPosition = origin + Vector3.back * (.75f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((phase - .55f) / .45f)));
                    if (exprOverride < 0)
                        shownExpr = phase < .55f ? CosmicCatExpression.FlatDash : (phase < .75f ? CosmicCatExpression.RadioWaveO : defaultExpression);
                    break;
                }

                case MotionType.RadioWaveBroadcast:
                {
                    // Iconic 12-tick (1.0s at 12 FPS) Psychic Radio-Wave Broadcast ("发电波小动画")!
                    // Ticks 0..2: Squash-charge ('—' mouth + twin ear sparks)
                    // Ticks 3..8: Pop-up +1px/+2px exact texel pulse + cute ±5° ear/body wiggle + expanding 6-frame pixel wave arcs!
                    // Ticks 9..11: Soft landing settle!
                    int cycle = frame % 12;
                    if (cycle <= 2)
                    {
                        height = 0f;
                        stretch = 0.89f;
                        tiltZ = 0f;
                        showWave = true;
                        waveFrame = 0;
                        if (exprOverride < 0) shownExpr = CosmicCatExpression.FlatDash;
                    }
                    else if (cycle <= 8)
                    {
                        height = (cycle % 2 == 1) ? Texel * 2f : Texel;
                        stretch = (cycle % 2 == 1) ? 1.07f : 1.02f;
                        tiltZ = (cycle % 2 == 1) ? 5f : -5f;
                        showWave = true;
                        waveFrame = Mathf.Min(5, cycle - 2);
                        if (exprOverride < 0) shownExpr = CosmicCatExpression.RadioWaveO;
                    }
                    else
                    {
                        height = 0f;
                        stretch = cycle == 9 ? 0.95f : 1.0f;
                        tiltZ = 0f;
                        showWave = cycle == 9;
                        waveFrame = 5;
                    }
                    break;
                }
            }

            // Allow HUD global [全员发电波] override to broadcast signal arcs on ANY motion mode!
            if (broadcasting && motion != MotionType.RadioWaveBroadcast)
            {
                int cycle = frame % 12;
                showWave = cycle <= 9;
                waveFrame = cycle <= 2 ? 0 : Mathf.Min(5, cycle - 2);
                if (cycle >= 3 && cycle <= 8) tiltZ = (cycle % 2 == 1) ? 4f : -4f;
                if (exprOverride < 0 && cycle >= 3 && cycle <= 8) shownExpr = CosmicCatExpression.RadioWaveO;
            }
            if (waveOverride == 0) showWave = false;

            if (visualRoot)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, yaw, tiltZ);
                visualRoot.localPosition = Vector3.up * height;
                float width = 1f / Mathf.Sqrt(Mathf.Max(0.25f, stretch));
                visualRoot.localScale = new Vector3(width, stretch, width);
            }

            ApplyExpression(shownExpr);
            ApplySignalWave(showWave, waveFrame);
            BillboardSignalWave();
        }

        void ApplyExpression(CosmicCatExpression expr)
        {
            if (!mouthRenderer) return;
            if (mouthMpb == null) mouthMpb = new MaterialPropertyBlock();
            mouthMpb.SetFloat(ExprIndexId, (int)expr);
            mouthRenderer.SetPropertyBlock(mouthMpb);
        }

        void ApplySignalWave(bool visible, int frameIdx)
        {
            if (!signalWaveRenderer) return;
            signalWaveRenderer.enabled = visible;
            if (!visible) return;
            if (waveMpb == null) waveMpb = new MaterialPropertyBlock();
            waveMpb.SetFloat(FrameIndexId, frameIdx);
            signalWaveRenderer.SetPropertyBlock(waveMpb);
        }

        void BillboardSignalWave()
        {
            if (!signalWaveRenderer || !signalWaveRenderer.enabled) return;
            var cam = Camera.main;
            if (cam == null) return;
            // Keep pixel radio-wave quad strictly upright and facing camera cleanly in world XZ!
            Vector3 toCam = cam.transform.position - signalWaveRenderer.transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.0001f)
                signalWaveRenderer.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
        }
    }
}
