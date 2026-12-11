using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Lightweight adapter contract implemented by all mascot *PixelMotion components so Free Sandbox
    /// can drive their motions, expressions, FPS clock, and species toggles uniformly without affecting Zone 2.
    /// </summary>
    public interface ISandboxMascotRig : IPixelChibiRig
    {
        string MascotSpeciesId { get; }
        string[] GetMotionLabels();
        string[] GetExpressionLabels();
        int ActiveMotionIndex { get; }
        int ActiveExpressionIndex { get; }
        bool HasSpecialToggleA { get; }
        string SpecialToggleALabel { get; }
        bool SpecialToggleA { get; }
        bool HasSpecialToggleB { get; }
        string SpecialToggleBLabel { get; }
        bool SpecialToggleB { get; }
        Transform VisualRootTransform { get; }

        void PrepareForSandbox();
        void SetMotionIndex(int motionIndex);
        void SetSpecialToggleA(bool enabled);
        void SetSpecialToggleB(bool enabled);
        void SyncOriginLocalPosition(Vector3 localOrigin);
    }
}
