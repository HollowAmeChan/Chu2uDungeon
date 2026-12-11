using UnityEngine;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    public interface ISandboxRigAdapter
    {
        bool IsChibi { get; }
        bool SupportsLoopAndSpeed { get; }
        bool SupportsWeaponProps { get; }
        bool SupportsCastSide { get; }
        bool HasSpecialToggleA { get; }
        string SpecialToggleALabel { get; }
        bool DefaultSpecialToggleA { get; }
        bool HasSpecialToggleB { get; }
        string SpecialToggleBLabel { get; }
        bool DefaultSpecialToggleB { get; }
        int CurrentAnimFrame { get; }
        int CurrentAnimFrameCount { get; }

        string[] GetAnimLabels();
        string[] GetExpressionLabels();

        void Initialize(
            GameObject modelRoot,
            SandboxActorDefinition def,
            Transform agentRoot,
            Transform overlayPivot,
            Transform bubbleMountAnchor,
            Material bubbleMaterial,
            int fps);

        void ApplyState(SandboxActorState state, bool forceAnimRestart = false);
        void SetClockFps(int fps);
        void StepSingleFrame(int delta);
        void TickOverlayAndSync(SandboxActorState state, float deltaTime, int fps);
        void OnTeleported();
    }
}
