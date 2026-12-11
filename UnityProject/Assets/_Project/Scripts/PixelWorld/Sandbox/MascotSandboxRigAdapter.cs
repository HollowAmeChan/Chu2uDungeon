using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    public sealed class MascotSandboxRigAdapter : ISandboxRigAdapter
    {
        private ISandboxMascotRig _mascot;
        private MonoBehaviour _mascotBehaviour;
        private Transform _overlayPivot;
        private Transform _bubbleAnchor;
        private OverheadEmotionBubble _emotionBubble;
        private GameObject _bubbleQuadGo;
        private PixelSpringBone[] _springs = Array.Empty<PixelSpringBone>();
        private PixelZeroGPlushMotion[] _plushes = Array.Empty<PixelZeroGPlushMotion>();
        private float _overlayTime;
        private int _steppedOverlayTick;
        private bool _defaultToggleA;
        private bool _defaultToggleB;

        public bool IsChibi => false;
        public bool SupportsLoopAndSpeed => false;
        public bool SupportsWeaponProps => false;
        public bool SupportsCastSide => false;
        public bool HasSpecialToggleA => _mascot != null && _mascot.HasSpecialToggleA;
        public string SpecialToggleALabel => _mascot != null ? _mascot.SpecialToggleALabel : "特化A";
        public bool DefaultSpecialToggleA => _defaultToggleA;
        public bool HasSpecialToggleB => _mascot != null && _mascot.HasSpecialToggleB;
        public string SpecialToggleBLabel => _mascot != null ? _mascot.SpecialToggleBLabel : "特化B";
        public bool DefaultSpecialToggleB => _defaultToggleB;
        public int CurrentAnimFrame => 0;
        public int CurrentAnimFrameCount => 1;

        public string[] GetAnimLabels()
        {
            return _mascot != null ? _mascot.GetMotionLabels() : new[] { "0 待机" };
        }

        public string[] GetExpressionLabels()
        {
            return _mascot != null ? _mascot.GetExpressionLabels() : new[] { "0 默认" };
        }

        public void Initialize(
            GameObject modelRoot,
            SandboxActorDefinition def,
            Transform agentRoot,
            Transform overlayPivot,
            Transform bubbleMountAnchor,
            Material bubbleMaterial,
            int fps)
        {
            _overlayPivot = overlayPivot;
            _bubbleAnchor = bubbleMountAnchor;

            // Disable ProceduralBounceMotion if baked on companion prefab for dungeon use.
            foreach (MonoBehaviour mb in modelRoot.GetComponents<MonoBehaviour>())
            {
                if (mb == null) continue;
                if (string.Equals(mb.GetType().Name, "ProceduralBounceMotion", StringComparison.Ordinal))
                    mb.enabled = false;
            }

            _mascot = modelRoot.GetComponent<ISandboxMascotRig>();
            _mascotBehaviour = _mascot as MonoBehaviour;
            if (_mascot != null)
            {
                _mascot.PrepareForSandbox();
                _mascot.SetClockFps(fps);
                _defaultToggleA = _mascot.SpecialToggleA;
                _defaultToggleB = _mascot.SpecialToggleB;
            }

            _springs = modelRoot.GetComponentsInChildren<PixelSpringBone>(true);
            _plushes = modelRoot.GetComponentsInChildren<PixelZeroGPlushMotion>(true);
            for (int i = 0; i < _springs.Length; i++)
            {
                if (_springs[i] == null) continue;
                _springs[i].SetClockFps(fps);
                _springs[i].FloorReferenceTransform = agentRoot;
            }

            SetupEmotionBubble(def, bubbleMountAnchor, bubbleMaterial, fps);
        }

        public void ApplyState(SandboxActorState state, bool forceAnimRestart = false)
        {
            if (state == null)
                return;

            if (_mascot != null)
            {
                string[] motions = _mascot.GetMotionLabels();
                int maxAnim = motions != null ? Mathf.Max(0, motions.Length - 1) : 0;
                state.animIndex = Mathf.Clamp(state.animIndex, 0, maxAnim);
                _mascot.SetMotionIndex(state.animIndex);

                string[] exprs = _mascot.GetExpressionLabels();
                int maxExpr = exprs != null ? Mathf.Max(0, exprs.Length - 1) : 7;
                int clampedExpr = state.expressionIndex < 0 ? -1 : Mathf.Clamp(state.expressionIndex, 0, maxExpr);
                state.expressionIndex = clampedExpr;
                _mascot.SetExpressionOverride(clampedExpr);

                _mascot.SetSpecialToggleA(state.specialToggleA);
                _mascot.SetSpecialToggleB(state.specialToggleB);
            }

            if (_mascotBehaviour != null)
                _mascotBehaviour.enabled = !state.paused;

            if (_emotionBubble != null)
            {
                EmotionBubbleType bType = state.emotionBubbleId > 0
                    ? (EmotionBubbleType)Mathf.Clamp(state.emotionBubbleId, 0, 8)
                    : EmotionBubbleType.None;
                _emotionBubble.SetBubble(bType);
                _emotionBubble.SetPlaybackControl(state.paused, Mathf.Clamp(state.playbackSpeed, 0.25f, 3.0f));
            }

            if (state.additiveOverlayId == 0 && _overlayPivot != null)
            {
                _overlayPivot.localPosition = Vector3.zero;
                _overlayPivot.localScale = Vector3.one;
            }
        }

        public void SetClockFps(int fps)
        {
            _mascot?.SetClockFps(fps);
            _emotionBubble?.SetClockFps(fps);
            for (int i = 0; i < _springs.Length; i++)
            {
                if (_springs[i] != null)
                    _springs[i].SetClockFps(fps);
            }
        }

        public void StepSingleFrame(int delta)
        {
            _steppedOverlayTick += delta;
            _emotionBubble?.SetPlaybackControl(true, 1.0f, Mathf.Abs(_steppedOverlayTick));
        }

        public void TickOverlayAndSync(SandboxActorState state, float deltaTime, int fps)
        {
            if (_overlayPivot == null || state == null)
                return;

            if (state.additiveOverlayId == (int)ChibiAdditiveOverlay.FriendsWineBounce)
            {
                if (!state.paused)
                    _overlayTime += Mathf.Max(0f, deltaTime) * Mathf.Clamp(state.playbackSpeed, 0.25f, 3.0f);

                int rate = fps > 0 && fps < 60 ? fps : ActorAnimationClock.DefaultFps;
                int beatTick = state.paused ? _steppedOverlayTick : Mathf.FloorToInt(_overlayTime * rate);
                FriendsWineOverlayMath.Evaluate(beatTick, out Vector3 scaleMul, out int jumpTexels, out _, out _);

                const float Texel = 1f / PixelGrid.WorldPixelsPerMeter;
                _overlayPivot.localPosition = new Vector3(0f, jumpTexels * Texel, 0f);
                _overlayPivot.localScale = scaleMul;
            }
            else
            {
                if (_overlayPivot.localPosition != Vector3.zero)
                    _overlayPivot.localPosition = Vector3.zero;
                if (_overlayPivot.localScale != Vector3.one)
                    _overlayPivot.localScale = Vector3.one;
            }
        }

        public void OnTeleported()
        {
            for (int i = 0; i < _springs.Length; i++)
            {
                if (_springs[i] != null)
                    _springs[i].ResetState();
            }
            for (int i = 0; i < _plushes.Length; i++)
            {
                if (_plushes[i] != null)
                    _plushes[i].ResetState();
            }
        }

        private void SetupEmotionBubble(
            SandboxActorDefinition def,
            Transform bubbleMountAnchor,
            Material bubbleMaterial,
            int fps)
        {
            if (bubbleMountAnchor == null || bubbleMaterial == null)
                return;

            float height = def != null ? Mathf.Max(0.75f, def.pickHeight) : 1.0f;
            bubbleMountAnchor.localPosition = new Vector3(0f, height + 0.14f, 0.04f);

            if (_bubbleQuadGo != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_bubbleQuadGo);
                else UnityEngine.Object.DestroyImmediate(_bubbleQuadGo);
            }

            _bubbleQuadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _bubbleQuadGo.name = "EmotionBubbleQuad";
            _bubbleQuadGo.transform.SetParent(bubbleMountAnchor, false);
            _bubbleQuadGo.transform.localPosition = Vector3.zero;
            _bubbleQuadGo.transform.localScale = new Vector3(0.46f, 0.46f, 1f);

            var col = _bubbleQuadGo.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(col);
                else UnityEngine.Object.DestroyImmediate(col);
            }

            var mr = _bubbleQuadGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = bubbleMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.enabled = false;

            _emotionBubble = bubbleMountAnchor.GetComponent<OverheadEmotionBubble>();
            if (_emotionBubble == null)
                _emotionBubble = bubbleMountAnchor.gameObject.AddComponent<OverheadEmotionBubble>();

            _emotionBubble.Configure(mr, cols: 6, rowCount: 8, phase: 0f);
            _emotionBubble.SetClockFps(fps);
            _emotionBubble.SetBubble(EmotionBubbleType.None);
        }
    }
}
