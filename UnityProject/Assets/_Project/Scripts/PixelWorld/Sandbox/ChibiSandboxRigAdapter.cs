using System;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    public sealed class ChibiSandboxRigAdapter : ISandboxRigAdapter
    {
        private IPixelTheaterRig _rig;
        private PixelSpringBone[] _springs = Array.Empty<PixelSpringBone>();
        private PixelZeroGPlushMotion[] _plushes = Array.Empty<PixelZeroGPlushMotion>();
        private string[] _combinedExprLabels;
        private int _lastAnimId = int.MinValue;
        private bool _lastLoop = true;

        public bool IsChibi => true;
        public bool SupportsLoopAndSpeed => true;
        public bool SupportsWeaponProps => true;
        public bool SupportsCastSide => true;
        public bool HasSpecialToggleA => true;
        public string SpecialToggleALabel => "力场护盾";
        public bool DefaultSpecialToggleA => false;
        public bool HasSpecialToggleB => true;
        public string SpecialToggleBLabel => "刀光常亮";
        public bool DefaultSpecialToggleB => false;
        public int CurrentAnimFrame => _rig != null ? _rig.CurrentAnimFrame : 0;
        public int CurrentAnimFrameCount => _rig != null ? _rig.CurrentAnimFrameCount : 1;

        public string[] GetAnimLabels() => PixelTheaterCatalog.AnimNames;

        public string[] GetExpressionLabels()
        {
            if (_combinedExprLabels != null)
                return _combinedExprLabels;

            string[] common = PixelTheaterCatalog.CommonExpressionNames;
            string[] unique = _rig != null ? _rig.GetUniqueExpressionLabels() : null;
            _combinedExprLabels = new string[24];
            for (int i = 0; i < 16; i++)
                _combinedExprLabels[i] = i < common.Length ? common[i] : $"{i}";
            for (int i = 0; i < 8; i++)
            {
                _combinedExprLabels[16 + i] = (unique != null && i < unique.Length && !string.IsNullOrEmpty(unique[i]))
                    ? unique[i]
                    : $"{16 + i} 特化";
            }
            return _combinedExprLabels;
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
            _rig = modelRoot.GetComponent<IPixelTheaterRig>();
            _springs = modelRoot.GetComponentsInChildren<PixelSpringBone>(true);
            _plushes = modelRoot.GetComponentsInChildren<PixelZeroGPlushMotion>(true);

            for (int i = 0; i < _springs.Length; i++)
            {
                if (_springs[i] == null) continue;
                _springs[i].SetClockFps(fps);
                _springs[i].FloorReferenceTransform = agentRoot;
            }

            if (_rig != null)
                _rig.SetClockFps(fps);

            _lastAnimId = int.MinValue;
            _combinedExprLabels = null;
        }

        public void ApplyState(SandboxActorState state, bool forceAnimRestart = false)
        {
            if (_rig == null || state == null)
                return;

            int animCount = PixelTheaterCatalog.AnimNames.Length;
            int clampedAnim = Mathf.Clamp(state.animIndex, 0, Mathf.Max(0, animCount - 1));
            state.animIndex = clampedAnim;

            if (forceAnimRestart || _lastAnimId != clampedAnim || _lastLoop != state.loopAnim)
            {
                _rig.PlayAnimById(clampedAnim, state.loopAnim);
                _lastAnimId = clampedAnim;
                _lastLoop = state.loopAnim;
            }

            _rig.SetLoopMode(state.loopAnim);
            _rig.SetPlaybackPaused(state.paused);
            _rig.SetPlaybackSpeed(Mathf.Clamp(state.playbackSpeed, 0.25f, 3.0f));
            _rig.SetExpressionOverride(state.expressionIndex < 0 ? -1 : Mathf.Clamp(state.expressionIndex, 0, 23));
            _rig.SetEmotionBubbleOverride(state.emotionBubbleId < 0 ? -1 : Mathf.Clamp(state.emotionBubbleId, 0, 8));
            _rig.SetPropLoadoutOverride(state.showRightHandProp, state.specialToggleA, state.showOverheadItem, state.specialToggleB);
            _rig.SetSkillCastTargetSide((SkillCastTargetSide)Mathf.Clamp(state.castTargetSide, 0, 1));
            _rig.SetAdditiveOverlay(Mathf.Clamp(state.additiveOverlayId, 0, 1));
        }

        public void SetClockFps(int fps)
        {
            _rig?.SetClockFps(fps);
            for (int i = 0; i < _springs.Length; i++)
            {
                if (_springs[i] != null)
                    _springs[i].SetClockFps(fps);
            }
        }

        public void StepSingleFrame(int delta)
        {
            _rig?.StepSingleFrame(delta);
        }

        public void TickOverlayAndSync(SandboxActorState state, float deltaTime, int fps) { }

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
    }
}
