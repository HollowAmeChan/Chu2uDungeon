using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Decoupled interface implemented by articulated chibi rigs so PixelStabilityLabHud
    /// can drive FPS, pose, and expression overrides without creating circular assembly dependencies.
    /// </summary>
    public interface IPixelChibiRig
    {
        void SetClockFps(int fps);
        void SetPoseOverride(int poseIndex); // -1 restores showcase default pose
        void SetExpressionOverride(int exprIndex); // -1 restores showcase default expression
        int CycleExpressionIndex();
    }
}
