using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum EmotionBubbleType
    {
        None = 0,
        Zzz = 1,
        DizzyStars = 2,
        SweatDrop = 3,
        Exclamation = 4,
        Heart = 5,
        LevelUpSparkle = 6,
        AngerVein = 7,
        MusicNote = 8
    }

    public enum SkillCastTargetSide
    {
        AllyBuffBlue = 0,
        EnemyAttackRed = 1
    }

    /// <summary>
    /// Additive 12 FPS comedic/performance overlay stacked cleanly on top of ANY base animation/pose/weapon/expression!
    /// </summary>
    public enum ChibiAdditiveOverlay
    {
        None = 0,
        FriendsWineBounce = 1
    }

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

    /// <summary>
    /// Extended control surface implemented by ChibiArticulatedRig for the Action & Physics Theater.
    /// </summary>
    public interface IPixelTheaterRig : IPixelChibiRig
    {
        string CharacterId { get; }
        int ActiveAnimId { get; }
        int CurrentAnimFrame { get; }
        int CurrentAnimFrameCount { get; }
        bool IsPlaybackPaused { get; }
        float PlaybackSpeed { get; }
        bool LoopPlayback { get; }
        int ActiveExpressionIndex { get; }
        EmotionBubbleType ActiveEmotionBubble { get; }
        SkillCastTargetSide CastTargetSide { get; }
        int ActiveAdditiveOverlay { get; }

        void PlayAnimById(int animId, bool loop);
        void SetLoopMode(bool loop);
        void SetPlaybackPaused(bool paused);
        void SetPlaybackSpeed(float speed);
        void StepSingleFrame(int delta);
        void SetEmotionBubbleOverride(int bubbleId); // -1 = auto from clip, 0 = off, 1..8 = forced bubble
        void SetPropLoadoutOverride(bool showRightHandProp, bool showLeftHandProp, bool showOverheadItem, bool forceSlashFx);
        void SetSkillCastTargetSide(SkillCastTargetSide side);
        void SetAdditiveOverlay(int overlayId);
        string[] GetUniqueExpressionLabels();
    }

    /// <summary>
    /// Shared display metadata for the 20 universal animations, 16 common expressions, and 8 bubbles.
    /// </summary>
    public static class PixelTheaterCatalog
    {
        public static readonly string[] AnimNames =
        {
            "00 待机 Idle",
            "01 行走 Walk",
            "02 疾跑 Dash",
            "03 点头 Talk",
            "04 惊跳 Jump",
            "05 举道具 Item",
            "06 睡觉 Sleep",
            "07 战备 Battle",
            "08 挥砍 Melee",
            "09 施法 Cast",
            "10 格挡 Guard",
            "11 闪避 Dodge",
            "12 受击 Hurt",
            "13 濒死 LowHp",
            "14 晕倒 Faint",
            "15 战败 KO",
            "16 复活 Revive",
            "17 登场 Enter",
            "18 胜利 Victory",
            "19 升级 LvUp",
            "20 专武 Weapon",
        };

        public static readonly string[] CommonExpressionNames =
        {
            "0 原设", "1 眨眼", "2 开心", "3 战斗",
            "4 惊讶", "5 受伤", "6 困睡", "7 得意",
            "8 慌张", "9 生气", "10 泪眼", "11 蚊香",
            "12 失神", "13 害羞", "14 星眼", "15 豆豆"
        };

        public static readonly string[] BubbleNames =
        {
            "自动", "关", "Zzz", "晕星", "冷汗", "感叹", "爱心", "升级", "怒筋", "音符"
        };
    }

    /// <summary>
    /// Shared 120.0 BPM @ 12 FPS mochi squash-and-bounce additive overlay curve used by both
    /// articulated chibi rigs and mascot rigs in Free Sandbox.
    /// </summary>
    public static class FriendsWineOverlayMath
    {
        public static void Evaluate(
            int beatTick,
            out Vector3 scaleMul,
            out int jumpTexels,
            out Vector3 rootEulerAdd,
            out Vector3 headEulerAdd)
        {
            int local = ((beatTick % 6) + 6) % 6;
            rootEulerAdd = Vector3.zero;
            headEulerAdd = Vector3.zero;
            switch (local)
            {
                case 0:
                    scaleMul = new Vector3(1.18f, 0.70f, 1.10f);
                    jumpTexels = 0;
                    break;
                case 1:
                    scaleMul = new Vector3(1.10f, 0.82f, 1.06f);
                    jumpTexels = 0;
                    break;
                case 2:
                    scaleMul = new Vector3(0.94f, 1.10f, 0.96f);
                    jumpTexels = 4;
                    break;
                case 3:
                    scaleMul = new Vector3(0.98f, 1.04f, 0.99f);
                    jumpTexels = 6;
                    break;
                case 4:
                    scaleMul = new Vector3(0.96f, 1.07f, 0.98f);
                    jumpTexels = 3;
                    break;
                default:
                    scaleMul = new Vector3(1.08f, 0.88f, 1.05f);
                    jumpTexels = 0;
                    break;
            }
        }
    }
}
