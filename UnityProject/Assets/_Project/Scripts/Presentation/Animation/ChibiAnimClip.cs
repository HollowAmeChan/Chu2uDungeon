using System;
using UnityEngine;

namespace Chu2uDungeon.Presentation
{
    public enum ChibiAnimId
    {
        Idle = 0,
        Walk = 1,
        Dash = 2,
        TalkNod = 3,
        SurprisedJump = 4,
        GetItem = 5,
        Sleep = 6,
        BattleIdle = 7,
        AttackMelee = 8,
        SkillCast = 9,
        Guard = 10,
        Dodge = 11,
        Hurt = 12,
        LowHp = 13,
        Faint = 14,
        Defeat = 15,
        Revive = 16,
        BattleEnter = 17,
        Victory = 18,
        LevelUp = 19,
        WeaponShowcase = 20
    }

    public enum ChibiAnimWrapMode
    {
        Loop = 0,
        OneShotReturnToFallback = 1,
        HoldLastFrame = 2
    }

    public enum ChibiVfxTrigger
    {
        None = 0,
        SlashArc = 1,
        LandingDust = 2,
        HitSpark = 3,
        CastAura = 4,
        LevelUpBurst = 5,
        GuardBarrier = 6
    }

    [Serializable]
    public struct ChibiAnimKeyframe
    {
        [Min(1)] public int durationTicks;

        [Header("Root & Torso Offsets (Y strictly quantized to 1/53m texels!)")]
        public Vector3 rootOffsetLocal;
        public Vector3 rootEuler;
        [Tooltip("Optional 12 FPS squash-and-stretch multiplier applied to rigRoot (Vector3.zero = 1,1,1 default).")]
        public Vector3 rootScale;
        public int torsoBobTexels;
        public Vector3 headOffsetLocal;

        [Header("Articulated Joint Local Rotations")]
        public Vector3 torsoEuler;
        public Vector3 headEuler;
        public Vector3 armLEuler;
        public Vector3 armREuler;
        public Vector3 legLEuler;
        public Vector3 legREuler;
        public Vector3 tailEuler;

        [Header("Expression & Emotion Bubble")]
        [Tooltip("-1 keeps rig's base expression; 0..15 Common; 16..23 Character Unique.")]
        public int expressionOverride;
        public bool allowAutoBlink;
        [Tooltip("-1 = none/auto off; 0 = None; 1..8 = EmotionBubbleType.")]
        public int emotionBubbleOverride;

        [Header("Socket Visibility & 12 FPS VFX Events")]
        public bool showRightHandProp;
        public bool showLeftHandProp;
        public bool showOverheadItem;
        public ChibiVfxTrigger vfxTrigger;
        public int vfxFrame;
        public string animEvent;

        public static ChibiAnimKeyframe Default() => new ChibiAnimKeyframe
        {
            durationTicks = 1,
            expressionOverride = -1,
            allowAutoBlink = true,
            emotionBubbleOverride = 0,
            vfxFrame = 0
        };
    }

    /// <summary>
    /// Data-driven 12 FPS discrete animation clip asset for articulated chibi characters.
    /// </summary>
    [CreateAssetMenu(menuName = "Chu2uDungeon/Animation/Chibi Anim Clip", fileName = "Anim_NewClip")]
    public sealed class ChibiAnimClip : ScriptableObject
    {
        public ChibiAnimId animId = ChibiAnimId.Idle;
        public string displayName = "Idle";
        public ChibiAnimWrapMode wrapMode = ChibiAnimWrapMode.Loop;
        public ChibiAnimId returnFallbackId = ChibiAnimId.Idle;
        [Min(0)] public int loopStartFrame = 0;
        public ChibiAnimKeyframe[] frames = System.Array.Empty<ChibiAnimKeyframe>();

        [System.NonSerialized] private int[] _tickToFrame;
        [System.NonSerialized] private int _cachedTotalTicks;
        [System.NonSerialized] private int _cachedLoopStartTick;

        public int FrameCount => frames != null ? frames.Length : 0;

        public int TotalTicks
        {
            get
            {
                EnsureTickCache();
                return _cachedTotalTicks;
            }
        }

        public void InvalidateCache() => _tickToFrame = null;

        private void OnEnable() => InvalidateCache();
        private void OnValidate() => InvalidateCache();

        private void EnsureTickCache()
        {
            if (_tickToFrame != null && _tickToFrame.Length > 0) return;

            if (frames == null || frames.Length == 0)
            {
                _tickToFrame = new[] { 0 };
                _cachedTotalTicks = 1;
                _cachedLoopStartTick = 0;
                return;
            }

            int total = 0;
            int clampedLoopFrame = Mathf.Clamp(loopStartFrame, 0, frames.Length - 1);
            int loopTick = 0;
            for (int i = 0; i < frames.Length; i++)
            {
                if (i == clampedLoopFrame) loopTick = total;
                total += Mathf.Max(1, frames[i].durationTicks);
            }

            var table = new int[total];
            int cursor = 0;
            for (int i = 0; i < frames.Length; i++)
            {
                int dur = Mathf.Max(1, frames[i].durationTicks);
                for (int d = 0; d < dur; d++)
                {
                    table[cursor++] = i;
                }
            }

            _tickToFrame = table;
            _cachedTotalTicks = total;
            _cachedLoopStartTick = loopTick;
        }

        public ChibiAnimKeyframe GetFrameByTick(int tick, bool forceLoop, out int resolvedTick, out int frameIndex, out bool completedOneShot)
        {
            EnsureTickCache();
            completedOneShot = false;

            if (frames == null || frames.Length == 0)
            {
                resolvedTick = 0;
                frameIndex = 0;
                return ChibiAnimKeyframe.Default();
            }

            int total = _cachedTotalTicks;
            if (forceLoop || wrapMode == ChibiAnimWrapMode.Loop)
            {
                int safeTick = Mathf.Abs(tick);
                if (!forceLoop && _cachedLoopStartTick > 0 && safeTick >= _cachedLoopStartTick)
                {
                    int tailLen = Mathf.Max(1, total - _cachedLoopStartTick);
                    resolvedTick = _cachedLoopStartTick + ((safeTick - _cachedLoopStartTick) % tailLen);
                }
                else
                {
                    resolvedTick = safeTick % total;
                }
                frameIndex = _tickToFrame[resolvedTick];
                return frames[frameIndex];
            }

            if (tick >= total)
            {
                completedOneShot = wrapMode == ChibiAnimWrapMode.OneShotReturnToFallback;
                resolvedTick = total - 1;
            }
            else
            {
                resolvedTick = Mathf.Clamp(tick, 0, total - 1);
            }

            frameIndex = _tickToFrame[resolvedTick];
            return frames[frameIndex];
        }
    }
}
