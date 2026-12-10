using System.Collections.Generic;
using Chu2uDungeon.PixelWorld;
using UnityEngine;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Universal 20-clip character animation library shared across all humanoid chibi characters,
    /// with seamless runtime fallback so EditMode tests and procedurally spawned rigs always work.
    /// </summary>
    [CreateAssetMenu(menuName = "Chu2uDungeon/Animation/Chibi Anim Library", fileName = "ChibiAnimLibrary")]
    public sealed class ChibiAnimLibrary : ScriptableObject
    {
        public ChibiAnimClip[] clips = System.Array.Empty<ChibiAnimClip>();

        private static ChibiAnimLibrary _runtimeFallback;

        public static ChibiAnimLibrary RuntimeFallback
        {
            get
            {
                if (_runtimeFallback == null)
                    _runtimeFallback = BuildRuntimeLibrary();
                return _runtimeFallback;
            }
        }

        public ChibiAnimClip GetClip(ChibiAnimId id)
        {
            if (clips != null)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] != null && clips[i].animId == id)
                        return clips[i];
                }
            }
            return null;
        }

        public ChibiAnimClip ResolveClip(ChibiAnimId id, ChibiAnimOverrideSet overrides)
        {
            if (overrides != null)
            {
                var ov = overrides.TryGetClipOverride(id);
                if (ov != null) return ov;
            }
            return GetClip(id) ?? (RuntimeFallback != this ? RuntimeFallback.GetClip(id) : null);
        }

        public static ChibiAnimLibrary BuildRuntimeLibrary()
        {
            var lib = CreateInstance<ChibiAnimLibrary>();
            lib.name = "RuntimeDefault_ChibiAnimLibrary";
            lib.hideFlags = HideFlags.HideAndDontSave;
            lib.clips = ChibiDefaultAnimFactory.CreateAllDefaultClips(markRuntimeOnly: true);
            return lib;
        }
    }

    /// <summary>
    /// Authoritative procedural builder for all 20 universal 12 FPS ChibiAnimClips.
    /// Used both by the Editor asset builder (saving .asset files) and RuntimeFallback.
    /// </summary>
    public static class ChibiDefaultAnimFactory
    {
        private const float T = 1f / PixelGrid.WorldPixelsPerMeter; // Exact 1 world pixel step (~0.01887m)

        public static ChibiAnimClip[] CreateAllDefaultClips(bool markRuntimeOnly = false)
        {
            var list = new List<ChibiAnimClip>(21);
            for (int i = 0; i < 21; i++)
            {
                var clip = CreateClip((ChibiAnimId)i, markRuntimeOnly);
                list.Add(clip);
            }
            return list.ToArray();
        }

        public static ChibiAnimClip CreateClip(ChibiAnimId id, bool markRuntimeOnly = false)
        {
            var clip = ScriptableObject.CreateInstance<ChibiAnimClip>();
            clip.animId = id;
            clip.name = $"Anim_{(int)id:00}_{id}";
            if (markRuntimeOnly) clip.hideFlags = HideFlags.HideAndDontSave;

            switch (id)
            {
                case ChibiAnimId.Idle: BuildIdle(clip); break;
                case ChibiAnimId.Walk: BuildWalk(clip); break;
                case ChibiAnimId.Dash: BuildDash(clip); break;
                case ChibiAnimId.TalkNod: BuildTalkNod(clip); break;
                case ChibiAnimId.SurprisedJump: BuildSurprisedJump(clip); break;
                case ChibiAnimId.GetItem: BuildGetItem(clip); break;
                case ChibiAnimId.Sleep: BuildSleep(clip); break;
                case ChibiAnimId.BattleIdle: BuildBattleIdle(clip); break;
                case ChibiAnimId.AttackMelee: BuildAttackMelee(clip); break;
                case ChibiAnimId.SkillCast: BuildSkillCast(clip); break;
                case ChibiAnimId.Guard: BuildGuard(clip); break;
                case ChibiAnimId.Dodge: BuildDodge(clip); break;
                case ChibiAnimId.Hurt: BuildHurt(clip); break;
                case ChibiAnimId.LowHp: BuildLowHp(clip); break;
                case ChibiAnimId.Faint: BuildFaint(clip); break;
                case ChibiAnimId.Defeat: BuildDefeat(clip); break;
                case ChibiAnimId.Revive: BuildRevive(clip); break;
                case ChibiAnimId.BattleEnter: BuildBattleEnter(clip); break;
                case ChibiAnimId.Victory: BuildVictory(clip); break;
                case ChibiAnimId.LevelUp: BuildLevelUp(clip); break;
                case ChibiAnimId.WeaponShowcase: BuildWeaponShowcase(clip); break;
            }
            clip.InvalidateCache();
            return clip;
        }

        private static ChibiAnimKeyframe Kf(
            int dur = 1,
            Vector3? rootOff = null,
            Vector3? rootRot = null,
            Vector3? rootScale = null,
            int bob = 0,
            Vector3? torso = null,
            Vector3? head = null,
            Vector3? headOff = null,
            Vector3? armL = null,
            Vector3? armR = null,
            Vector3? legL = null,
            Vector3? legR = null,
            Vector3? tail = null,
            int expr = -1,
            bool blink = false,
            int bubble = 0,
            bool propR = false,
            bool propL = false,
            bool propItem = false,
            ChibiVfxTrigger vfx = ChibiVfxTrigger.None,
            int vfxFrame = 0,
            string evt = null)
        {
            return new ChibiAnimKeyframe
            {
                durationTicks = Mathf.Max(1, dur),
                rootOffsetLocal = rootOff ?? Vector3.zero,
                rootEuler = rootRot ?? Vector3.zero,
                rootScale = rootScale ?? Vector3.zero,
                torsoBobTexels = bob,
                headOffsetLocal = headOff ?? Vector3.zero,
                torsoEuler = torso ?? Vector3.zero,
                headEuler = head ?? Vector3.zero,
                armLEuler = armL ?? Vector3.zero,
                armREuler = armR ?? Vector3.zero,
                legLEuler = legL ?? Vector3.zero,
                legREuler = legR ?? Vector3.zero,
                tailEuler = tail ?? Vector3.zero,
                expressionOverride = expr,
                allowAutoBlink = blink,
                emotionBubbleOverride = bubble,
                showRightHandProp = propR,
                showLeftHandProp = propL,
                showOverheadItem = propItem,
                vfxTrigger = vfx,
                vfxFrame = vfxFrame,
                animEvent = evt
            };
        }

        // 0: Idle — Crisp 12 FPS 2-beat breath + gentle 4-beat tail wag, ZERO head wobble
        private static void BuildIdle(ChibiAnimClip c)
        {
            c.displayName = "Idle";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.frames = new[]
            {
                Kf(4, bob: 0, armL: new Vector3(0, 0, 6), armR: new Vector3(0, 0, -6), tail: new Vector3(0, 0, 0), blink: true),
                Kf(4, bob: 1, armL: new Vector3(6, 0, 10), armR: new Vector3(-6, 0, -10), tail: new Vector3(3, 8, 3), blink: true),
                Kf(4, bob: 0, armL: new Vector3(0, 0, 6), armR: new Vector3(0, 0, -6), tail: new Vector3(0, 0, 0), blink: true),
                Kf(4, bob: 1, armL: new Vector3(6, 0, 10), armR: new Vector3(-6, 0, -10), tail: new Vector3(-3, -8, -3), blink: true),
            };
        }

        // 1: Walk — Crisp 6-tick pixel march (0px -> +1px -> +2px)
        private static void BuildWalk(ChibiAnimClip c)
        {
            c.displayName = "Walk";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.frames = new[]
            {
                Kf(1, bob: 0, torso: new Vector3(6, 0, 0), armL: new Vector3(-28, 0, 6), armR: new Vector3(28, 0, -6), legL: new Vector3(32, 0, 0), legR: new Vector3(-32, 0, 0), tail: new Vector3(4, 10, 4), blink: true),
                Kf(1, bob: 1, torso: new Vector3(3, 0, 0), armL: new Vector3(-14, 0, 6), armR: new Vector3(14, 0, -6), legL: new Vector3(16, 0, 0), legR: new Vector3(-16, 0, 0), tail: new Vector3(2, 5, 2), blink: true),
                Kf(1, bob: 2, torso: Vector3.zero, armL: new Vector3(0, 0, 6), armR: new Vector3(0, 0, -6), blink: true),
                Kf(1, bob: 0, torso: new Vector3(6, 0, 0), armL: new Vector3(28, 0, 6), armR: new Vector3(-28, 0, -6), legL: new Vector3(-32, 0, 0), legR: new Vector3(32, 0, 0), tail: new Vector3(4, -10, -4), blink: true),
                Kf(1, bob: 1, torso: new Vector3(3, 0, 0), armL: new Vector3(14, 0, 6), armR: new Vector3(-14, 0, -6), legL: new Vector3(-16, 0, 0), legR: new Vector3(16, 0, 0), tail: new Vector3(2, -5, -2), blink: true),
                Kf(1, bob: 2, torso: Vector3.zero, armL: new Vector3(0, 0, 6), armR: new Vector3(0, 0, -6), blink: true),
            };
        }

        // 2: Dash — Energetic forward-leaning sprint driving twin-tail trail + dust puffs
        private static void BuildDash(ChibiAnimClip c)
        {
            c.displayName = "Dash";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.frames = new[]
            {
                Kf(1, rootOff: new Vector3(0, 0, 0.04f), torso: new Vector3(22, 0, 0), head: new Vector3(-14, 0, 0), armL: new Vector3(54, 0, 14), armR: new Vector3(-34, 0, -14), legL: new Vector3(48, 0, 0), legR: new Vector3(-46, 0, 0), tail: new Vector3(-10, 12, 4), expr: 3, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 0),
                Kf(1, rootOff: new Vector3(0, 2 * T, 0.08f), torso: new Vector3(18, 0, 0), head: new Vector3(-12, 0, 0), armL: new Vector3(22, 0, 14), armR: new Vector3(22, 0, -14), legL: new Vector3(12, 0, 0), legR: new Vector3(-12, 0, 0), tail: new Vector3(-14, 0, 0), expr: 3, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 2),
                Kf(1, rootOff: new Vector3(0, 0, 0.04f), torso: new Vector3(22, 0, 0), head: new Vector3(-14, 0, 0), armL: new Vector3(-34, 0, 14), armR: new Vector3(54, 0, -14), legL: new Vector3(-46, 0, 0), legR: new Vector3(48, 0, 0), tail: new Vector3(-10, -12, -4), expr: 3, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 1),
                Kf(1, rootOff: new Vector3(0, 2 * T, 0.08f), torso: new Vector3(18, 0, 0), head: new Vector3(-12, 0, 0), armL: new Vector3(22, 0, 14), armR: new Vector3(22, 0, -14), legL: new Vector3(-12, 0, 0), legR: new Vector3(12, 0, 0), tail: new Vector3(-14, 0, 0), expr: 3, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 3),
            };
        }

        // 3: TalkNod — Friendly rhythmic nod + expressive hand gesture
        private static void BuildTalkNod(ChibiAnimClip c)
        {
            c.displayName = "TalkNod";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.frames = new[]
            {
                Kf(2, bob: 0, torso: new Vector3(2, 0, 0), head: Vector3.zero, armL: new Vector3(0, 0, 8), armR: new Vector3(-34, 0, -12), tail: new Vector3(2, 6, 0), expr: 2, bubble: 8),
                Kf(2, bob: 1, torso: new Vector3(5, 0, 0), head: new Vector3(14, 0, 0), armL: new Vector3(-6, 0, 10), armR: new Vector3(-52, 0, -18), tail: new Vector3(6, -6, 0), expr: 2, bubble: 8),
                Kf(2, bob: 0, torso: new Vector3(2, 0, 0), head: Vector3.zero, armL: new Vector3(0, 0, 8), armR: new Vector3(-36, 0, -12), tail: new Vector3(2, 6, 0), expr: 0, blink: true, bubble: 8),
                Kf(2, bob: 0, torso: new Vector3(4, 0, 0), head: new Vector3(10, 0, 4), armL: new Vector3(-4, 0, 8), armR: new Vector3(-24, 0, -10), tail: new Vector3(4, -6, 0), expr: 2, bubble: 8),
            };
        }

        // 4: SurprisedJump — Startle crouch -> high shock jump -> landing dust (head tucked snug to prevent long neck!)
        private static void BuildSurprisedJump(ChibiAnimClip c)
        {
            c.displayName = "SurprisedJump";
            c.wrapMode = ChibiAnimWrapMode.OneShotReturnToFallback;
            c.returnFallbackId = ChibiAnimId.Idle;
            Vector3 headTuck = new Vector3(0f, -0.026f, 0.008f);
            c.frames = new[]
            {
                Kf(1, rootOff: new Vector3(0, -1 * T, 0), torso: new Vector3(8, 0, 0), head: new Vector3(0, 0, 0), headOff: headTuck, armL: new Vector3(-24, 0, 14), armR: new Vector3(-24, 0, -14), legL: new Vector3(-16, 0, 0), legR: new Vector3(-16, 0, 0), expr: 4, bubble: 4),
                Kf(1, rootOff: new Vector3(0, 5 * T, -0.04f), torso: new Vector3(-4, 0, 0), head: new Vector3(-2, 0, 0), headOff: headTuck, armL: new Vector3(-110, 0, -32), armR: new Vector3(-110, 0, 32), legL: new Vector3(-34, 0, 0), legR: new Vector3(-34, 0, 0), tail: new Vector3(-16, 0, 0), expr: 4, bubble: 4),
                Kf(2, rootOff: new Vector3(0, 7 * T, -0.06f), torso: new Vector3(-6, 0, 0), head: new Vector3(-2, 0, 0), headOff: headTuck, armL: new Vector3(-124, 0, -38), armR: new Vector3(-124, 0, 38), legL: new Vector3(-40, 0, 0), legR: new Vector3(-40, 0, 0), tail: new Vector3(-20, 0, 0), expr: 4, bubble: 4),
                Kf(1, rootOff: new Vector3(0, 4 * T, -0.04f), torso: new Vector3(-2, 0, 0), head: new Vector3(0, 0, 0), headOff: new Vector3(0f, -0.018f, 0.005f), armL: new Vector3(-92, 0, -24), armR: new Vector3(-92, 0, 24), legL: new Vector3(-20, 0, 0), legR: new Vector3(-20, 0, 0), expr: 4, bubble: 4),
                Kf(2, rootOff: new Vector3(0, -1 * T, 0), torso: new Vector3(8, 0, 0), head: new Vector3(2, 0, 0), headOff: new Vector3(0f, -0.014f, 0.004f), armL: new Vector3(-28, 0, 22), armR: new Vector3(-28, 0, -22), legL: new Vector3(-12, 0, 0), legR: new Vector3(-12, 0, 0), expr: 4, bubble: 4, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 0, evt: "Dust"),
                Kf(3, rootOff: Vector3.zero, armL: new Vector3(-12, 0, 12), armR: new Vector3(-12, 0, -12), expr: 4, bubble: 4, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 3),
            };
        }

        // 5: GetItem — Classic RPG hands raised high presenting drawstring cloth pouch cleanly!
        private static void BuildGetItem(ChibiAnimClip c)
        {
            c.displayName = "GetItem";
            c.wrapMode = ChibiAnimWrapMode.OneShotReturnToFallback;
            c.returnFallbackId = ChibiAnimId.Idle;
            c.frames = new[]
            {
                Kf(1, bob: -1, torso: new Vector3(8, 0, 0), armL: new Vector3(-40, 0, 12), armR: new Vector3(-40, 0, -12), expr: 2),
                Kf(2, rootOff: new Vector3(0, 3 * T, 0), head: new Vector3(-4, 0, 0), headOff: new Vector3(0f, -0.016f, 0.004f), armL: new Vector3(-156, 0, 16), armR: new Vector3(-156, 0, -16), tail: new Vector3(10, 12, 0), expr: 14, propItem: true, evt: "GetItem"),
                Kf(3, rootOff: Vector3.zero, bob: 1, head: new Vector3(-4, 0, 0), headOff: new Vector3(0f, -0.016f, 0.004f), armL: new Vector3(-162, 0, 12), armR: new Vector3(-162, 0, -12), tail: new Vector3(12, -10, 0), expr: 14, propItem: true),
                Kf(4, rootOff: Vector3.zero, bob: 1, head: new Vector3(-4, 0, 0), headOff: new Vector3(0f, -0.016f, 0.004f), armL: new Vector3(-160, 0, 14), armR: new Vector3(-160, 0, -14), tail: new Vector3(10, 10, 0), expr: 14, propItem: true),
                Kf(4, rootOff: Vector3.zero, bob: 0, head: new Vector3(-2, 0, 0), headOff: new Vector3(0f, -0.010f, 0.002f), armL: new Vector3(-156, 0, 14), armR: new Vector3(-156, 0, -14), tail: new Vector3(8, 0, 0), expr: 2, propItem: true),
                Kf(2, rootOff: Vector3.zero, bob: 0, armL: new Vector3(-56, 0, 12), armR: new Vector3(-56, 0, -12), expr: 2),
            };
        }

        // 6: Sleep — Cozy curled floor sleep + Sleepy closed eyes + Zzz bubble + floor-safe twin-tails!
        private static void BuildSleep(ChibiAnimClip c)
        {
            c.displayName = "Sleep";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            Vector3 sleepRootOff = new Vector3(0, 8 * T, 0);
            Vector3 sleepRootRot = new Vector3(-76, 14, 18);
            c.frames = new[]
            {
                Kf(6, rootOff: sleepRootOff, rootRot: sleepRootRot, bob: 0, torso: new Vector3(6, 0, 0), head: new Vector3(10, 0, -8), armL: new Vector3(-48, 0, 24), armR: new Vector3(-42, 0, -22), legL: new Vector3(-24, 0, 6), legR: new Vector3(-34, 0, -6), tail: new Vector3(4, 6, 0), expr: 6, bubble: 1),
                Kf(6, rootOff: sleepRootOff, rootRot: sleepRootRot, bob: 1, torso: new Vector3(4, 0, 0), head: new Vector3(8, 0, -6), armL: new Vector3(-44, 0, 24), armR: new Vector3(-38, 0, -22), legL: new Vector3(-22, 0, 6), legR: new Vector3(-30, 0, -6), tail: new Vector3(6, -6, 0), expr: 6, bubble: 1),
            };
        }

        // 7: BattleIdle — Crisp alert combat stance with right-hand weapon ready
        private static void BuildBattleIdle(ChibiAnimClip c)
        {
            c.displayName = "BattleIdle";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.frames = new[]
            {
                Kf(4, bob: 0, torso: new Vector3(8, 0, 0), armL: new Vector3(-26, 0, 14), armR: new Vector3(-38, 0, -14), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), tail: new Vector3(6, -6, -2), expr: 3, blink: true, propR: true),
                Kf(4, bob: 1, torso: new Vector3(6, 0, 0), armL: new Vector3(-18, 0, 14), armR: new Vector3(-28, 0, -14), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), tail: new Vector3(8, 10, 4), expr: 3, blink: true, propR: true),
            };
        }

        // 8: AttackMelee — Windup -> explosive forward lunge + forward-locked right-to-left Slash VFX -> hop-back recovery
        private static void BuildAttackMelee(ChibiAnimClip c)
        {
            c.displayName = "AttackMelee";
            c.wrapMode = ChibiAnimWrapMode.OneShotReturnToFallback;
            c.returnFallbackId = ChibiAnimId.BattleIdle;
            c.frames = new[]
            {
                // Frame 0: Windup (twist torso right +22 deg Y so ArmR pulls back-right, raise weapon high right)
                Kf(2, rootOff: new Vector3(0, 0, -0.08f), torso: new Vector3(-4, 22, 0), head: new Vector3(0, -18, 0), armL: new Vector3(18, 0, 18), armR: new Vector3(-136, 0, 28), legL: new Vector3(-18, 0, 0), legR: new Vector3(22, 0, 0), tail: new Vector3(8, -14, 0), expr: 3, propR: true),
                // Frame 1: Slash start (arm sweeps down-forward from upper right along forward strike arc)
                Kf(1, rootOff: new Vector3(0, 2 * T, 0.32f), torso: new Vector3(14, 10, 0), head: new Vector3(0, -8, 0), armL: new Vector3(26, 0, 18), armR: new Vector3(-58, -10, 22), legL: new Vector3(-34, 0, 0), legR: new Vector3(36, 0, 0), tail: new Vector3(-12, 16, 0), expr: 9, propR: true, vfx: ChibiVfxTrigger.SlashArc, vfxFrame: 0, evt: "Slash"),
                // Frame 2: Slash peak impact (torso twists left -22 deg driving ArmR & weapon horizontally across center front)
                Kf(1, rootOff: new Vector3(0, 1 * T, 0.38f), torso: new Vector3(18, -22, 0), head: new Vector3(-2, 18, 0), armL: new Vector3(36, 0, 20), armR: new Vector3(-30, -24, -22), legL: new Vector3(-36, 0, 0), legR: new Vector3(40, 0, 0), tail: new Vector3(-14, 20, 0), expr: 9, propR: true, vfx: ChibiVfxTrigger.SlashArc, vfxFrame: 2, evt: "Hit"),
                // Frame 3: Follow-through across left front
                Kf(1, rootOff: new Vector3(0, 0, 0.36f), torso: new Vector3(16, -28, 0), head: new Vector3(-2, 22, 0), armL: new Vector3(32, 0, 18), armR: new Vector3(-22, -38, -30), legL: new Vector3(-32, 0, 0), legR: new Vector3(34, 0, 0), tail: new Vector3(-10, 12, 0), expr: 3, propR: true, vfx: ChibiVfxTrigger.SlashArc, vfxFrame: 4),
                // Frame 4: Trailing arc fade
                Kf(1, rootOff: new Vector3(0, 0, 0.32f), torso: new Vector3(12, -20, 0), head: new Vector3(0, 16, 0), armL: new Vector3(22, 0, 14), armR: new Vector3(-26, -24, -22), legL: new Vector3(-22, 0, 0), legR: new Vector3(24, 0, 0), expr: 3, propR: true, vfx: ChibiVfxTrigger.SlashArc, vfxFrame: 5),
                Kf(1, rootOff: new Vector3(0, 2 * T, 0.16f), torso: new Vector3(8, -6, 0), armL: new Vector3(-12, 0, 14), armR: new Vector3(-38, 0, -14), legL: new Vector3(10, 0, 0), legR: new Vector3(-10, 0, 0), expr: 3, propR: true),
                Kf(2, rootOff: Vector3.zero, torso: new Vector3(8, 0, 0), armL: new Vector3(-22, 0, 14), armR: new Vector3(-36, 0, -14), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), expr: 3, propR: true, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 1, evt: "Dust"),
                Kf(1, rootOff: Vector3.zero, torso: new Vector3(8, 0, 0), armL: new Vector3(-26, 0, 14), armR: new Vector3(-38, 0, -14), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), expr: 3, propR: true),
            };
        }

        // 9: SkillCast — Raised wand charge-up -> spell release with 6-frame ground pulse rings & rising flame ring!
        private static void BuildSkillCast(ChibiAnimClip c)
        {
            c.displayName = "SkillCast";
            c.wrapMode = ChibiAnimWrapMode.OneShotReturnToFallback;
            c.returnFallbackId = ChibiAnimId.BattleIdle;
            c.frames = new[]
            {
                Kf(2, bob: -1, torso: new Vector3(10, 0, 0), head: new Vector3(-2, 0, 0), armL: new Vector3(-118, 0, 18), armR: new Vector3(-146, 0, -16), legL: new Vector3(-10, 0, 0), legR: new Vector3(10, 0, 0), expr: 3, bubble: 6, propR: true, vfx: ChibiVfxTrigger.CastAura, vfxFrame: 0),
                Kf(2, bob: -1, torso: new Vector3(8, 0, 0), head: new Vector3(-4, 0, 0), armL: new Vector3(-132, 0, 22), armR: new Vector3(-156, 0, -18), legL: new Vector3(-12, 0, 0), legR: new Vector3(12, 0, 0), tail: new Vector3(12, 10, 0), expr: 14, bubble: 6, propR: true, vfx: ChibiVfxTrigger.CastAura, vfxFrame: 1),
                Kf(2, rootOff: new Vector3(0, 3 * T, 0.10f), torso: new Vector3(-6, 0, 0), head: new Vector3(0, 0, 0), headOff: new Vector3(0f, -0.018f, 0.005f), armL: new Vector3(-92, 0, -10), armR: new Vector3(-92, 0, 10), legL: new Vector3(16, 0, 0), legR: new Vector3(-12, 0, 0), tail: new Vector3(16, -12, 0), expr: 14, bubble: 6, propR: true, vfx: ChibiVfxTrigger.CastAura, vfxFrame: 2, evt: "Cast"),
                Kf(2, rootOff: new Vector3(0, 2 * T, 0.12f), torso: new Vector3(-4, 0, 0), head: new Vector3(0, 0, 0), headOff: new Vector3(0f, -0.014f, 0.004f), armL: new Vector3(-84, 0, -14), armR: new Vector3(-84, 0, 14), expr: 14, propR: true, vfx: ChibiVfxTrigger.CastAura, vfxFrame: 3),
                Kf(2, rootOff: Vector3.zero, bob: 0, torso: new Vector3(8, 0, 0), armL: new Vector3(-42, 0, 14), armR: new Vector3(-50, 0, -14), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), expr: 3, propR: true, vfx: ChibiVfxTrigger.CastAura, vfxFrame: 4),
                Kf(2, rootOff: Vector3.zero, torso: new Vector3(8, 0, 0), armL: new Vector3(-26, 0, 14), armR: new Vector3(-38, 0, -14), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), expr: 3, propR: true, vfx: ChibiVfxTrigger.CastAura, vfxFrame: 5),
            };
        }

        // 10: Guard — Clean two-handed defensive cross-brace + projected forward digital force-field barrier (no held shield!)
        private static void BuildGuard(ChibiAnimClip c)
        {
            c.displayName = "Guard";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.frames = new[]
            {
                Kf(2, bob: -1, torso: new Vector3(12, 0, 0), head: new Vector3(6, 0, 0), armL: new Vector3(-94, 28, 38), armR: new Vector3(-94, -28, -38), legL: new Vector3(-16, 0, -8), legR: new Vector3(18, 0, 8), tail: new Vector3(-4, 4, 0), expr: 3, vfx: ChibiVfxTrigger.GuardBarrier, vfxFrame: 0),
                Kf(2, bob: -1, torso: new Vector3(13, 0, 0), head: new Vector3(7, 0, 0), armL: new Vector3(-98, 30, 40), armR: new Vector3(-98, -30, -40), legL: new Vector3(-16, 0, -8), legR: new Vector3(18, 0, 8), tail: new Vector3(-4, -2, 0), expr: 3, vfx: ChibiVfxTrigger.GuardBarrier, vfxFrame: 1),
                Kf(2, bob: -1, torso: new Vector3(14, 0, 0), head: new Vector3(8, 0, 0), armL: new Vector3(-100, 32, 42), armR: new Vector3(-100, -32, -42), legL: new Vector3(-16, 0, -8), legR: new Vector3(18, 0, 8), tail: new Vector3(-4, -4, 0), expr: 3, vfx: ChibiVfxTrigger.GuardBarrier, vfxFrame: 2),
                Kf(2, bob: -1, torso: new Vector3(13, 0, 0), head: new Vector3(7, 0, 0), armL: new Vector3(-96, 30, 40), armR: new Vector3(-96, -30, -40), legL: new Vector3(-16, 0, -8), legR: new Vector3(18, 0, 8), tail: new Vector3(-4, 2, 0), expr: 3, vfx: ChibiVfxTrigger.GuardBarrier, vfxFrame: 3),
            };
        }

        // 11: Dodge — Quick side-back evasive leap + dust
        private static void BuildDodge(ChibiAnimClip c)
        {
            c.displayName = "Dodge";
            c.wrapMode = ChibiAnimWrapMode.OneShotReturnToFallback;
            c.returnFallbackId = ChibiAnimId.BattleIdle;
            c.frames = new[]
            {
                Kf(1, rootOff: new Vector3(0, -1 * T, 0), torso: new Vector3(12, 0, 0), armL: new Vector3(18, 0, 12), armR: new Vector3(18, 0, -12), expr: 4, propR: true),
                Kf(2, rootOff: new Vector3(-0.18f, 3 * T, -0.32f), rootRot: new Vector3(-14, -18, 8), torso: new Vector3(10, 0, 0), armL: new Vector3(-34, 0, -20), armR: new Vector3(30, 0, 18), legL: new Vector3(-26, 0, 0), legR: new Vector3(28, 0, 0), tail: new Vector3(14, -12, 0), expr: 4, propR: true, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 0, evt: "Dust"),
                Kf(2, rootOff: new Vector3(-0.14f, 1 * T, -0.24f), rootRot: new Vector3(-8, -10, 4), torso: new Vector3(12, 0, 0), armL: new Vector3(-26, 0, 16), armR: new Vector3(-30, 0, -16), legL: new Vector3(16, 0, 0), legR: new Vector3(-16, 0, 0), expr: 3, propR: true, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 3),
                Kf(3, rootOff: Vector3.zero, torso: new Vector3(8, 0, 0), armL: new Vector3(-26, 0, 14), armR: new Vector3(-38, 0, -14), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), expr: 3, propR: true),
            };
        }

        // 12: Hurt — Knockback impulse + HitSpark VFX + compact neck recoil recovery
        private static void BuildHurt(ChibiAnimClip c)
        {
            c.displayName = "Hurt";
            c.wrapMode = ChibiAnimWrapMode.OneShotReturnToFallback;
            c.returnFallbackId = ChibiAnimId.BattleIdle;
            c.frames = new[]
            {
                Kf(2, rootOff: new Vector3(0, 1 * T, -0.24f), torso: new Vector3(-12, 0, 0), head: new Vector3(4, 0, 10), headOff: new Vector3(0f, -0.036f, 0.012f), armL: new Vector3(-42, 0, -34), armR: new Vector3(-42, 0, 34), legL: new Vector3(-18, 0, 0), legR: new Vector3(14, 0, 0), tail: new Vector3(-14, -10, 0), expr: 5, vfx: ChibiVfxTrigger.HitSpark, vfxFrame: 0, evt: "Hit"),
                Kf(2, rootOff: new Vector3(0, 0, -0.16f), torso: new Vector3(-6, 0, 0), head: new Vector3(2, 0, -6), headOff: new Vector3(0f, -0.024f, 0.008f), armL: new Vector3(-32, 0, 22), armR: new Vector3(-32, 0, -22), tail: new Vector3(-10, 8, 0), expr: 5, vfx: ChibiVfxTrigger.HitSpark, vfxFrame: 3),
                Kf(2, rootOff: new Vector3(0, 0, -0.08f), torso: new Vector3(0, 0, 0), head: Vector3.zero, headOff: new Vector3(0f, -0.012f, 0.004f), armL: new Vector3(-22, 0, 16), armR: new Vector3(-26, 0, -16), expr: 5, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 2),
                Kf(2, rootOff: Vector3.zero, torso: new Vector3(8, 0, 0), armL: new Vector3(-26, 0, 14), armR: new Vector3(-38, 0, -14), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), expr: 3),
            };
        }

        // 13: LowHp — Exhausted heavy breathing + SweatPanic + SweatDrop bubble
        private static void BuildLowHp(ChibiAnimClip c)
        {
            c.displayName = "LowHp";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.frames = new[]
            {
                Kf(4, bob: -1, torso: new Vector3(18, 0, 0), head: new Vector3(10, 0, -4), armL: new Vector3(12, 0, 14), armR: new Vector3(12, 0, -14), legL: new Vector3(-10, 0, -6), legR: new Vector3(10, 0, 6), tail: new Vector3(-12, 4, 0), expr: 8, bubble: 3),
                Kf(4, bob: -2, torso: new Vector3(24, 0, 0), head: new Vector3(14, 0, 4), armL: new Vector3(18, 0, 16), armR: new Vector3(18, 0, -16), legL: new Vector3(-12, 0, -6), legR: new Vector3(12, 0, 6), tail: new Vector3(-16, -4, 0), expr: 8, bubble: 3),
            };
        }

        // 14: Faint — Stagger -> collapse onto floor -> loop dizzy head wobble (chin tucked snug to collar!) + DizzyStars!
        private static void BuildFaint(ChibiAnimClip c)
        {
            c.displayName = "Faint";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.loopStartFrame = 2; // Collapse in frames 0..1, then loop frames 2..3 on the ground!
            Vector3 floorPos = new Vector3(0, 8 * T, -0.10f);
            Vector3 faintHeadTuck = new Vector3(0f, -0.040f, 0.014f);
            c.frames = new[]
            {
                Kf(2, rootOff: new Vector3(0, 3 * T, -0.04f), rootRot: new Vector3(-14, 0, -12), head: new Vector3(8, 0, 12), headOff: new Vector3(0f, -0.028f, 0.009f), armL: new Vector3(-40, 0, -30), armR: new Vector3(-40, 0, 30), expr: 11, bubble: 2),
                Kf(3, rootOff: floorPos, rootRot: new Vector3(-78, 0, 6), torso: Vector3.zero, head: new Vector3(12, 0, -8), headOff: faintHeadTuck, armL: new Vector3(-14, 0, -48), armR: new Vector3(-14, 0, 48), legL: new Vector3(8, 0, -14), legR: new Vector3(8, 0, 14), expr: 11, bubble: 2, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 0, evt: "Dust"),
                Kf(4, rootOff: floorPos, rootRot: new Vector3(-78, 0, 6), head: new Vector3(14, 0, 8), headOff: faintHeadTuck, armL: new Vector3(-14, 0, -44), armR: new Vector3(-14, 0, 44), legL: new Vector3(8, 0, -14), legR: new Vector3(8, 0, 14), expr: 11, bubble: 2),
                Kf(4, rootOff: floorPos, rootRot: new Vector3(-78, 0, 6), head: new Vector3(14, 0, -8), headOff: faintHeadTuck, armL: new Vector3(-18, 0, -50), armR: new Vector3(-18, 0, 50), legL: new Vector3(8, 0, -14), legR: new Vector3(8, 0, 14), expr: 11, bubble: 2),
            };
        }

        // 15: Defeat — Heavy collapse -> flat KO pose held on floor (chin tucked snug!) with DefeatKO (X X) eyes!
        private static void BuildDefeat(ChibiAnimClip c)
        {
            c.displayName = "Defeat";
            c.wrapMode = ChibiAnimWrapMode.HoldLastFrame;
            Vector3 koPos = new Vector3(0, 8 * T, -0.16f);
            Vector3 koHeadTuck = new Vector3(0f, -0.042f, 0.014f);
            c.frames = new[]
            {
                Kf(2, rootOff: new Vector3(0, 4 * T, -0.10f), rootRot: new Vector3(-34, 0, -8), torso: new Vector3(-4, 0, 0), head: new Vector3(10, 0, 0), headOff: new Vector3(0f, -0.030f, 0.010f), armL: new Vector3(-30, 0, -40), armR: new Vector3(-30, 0, 40), expr: 5),
                Kf(2, rootOff: koPos, rootRot: new Vector3(-82, 0, -6), head: new Vector3(12, 0, -4), headOff: koHeadTuck, armL: new Vector3(-14, 0, -56), armR: new Vector3(-14, 0, 56), legL: new Vector3(10, 0, -16), legR: new Vector3(10, 0, 16), expr: 12, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 0, evt: "Dust"),
                Kf(2, rootOff: koPos + new Vector3(0, 1 * T, 0), rootRot: new Vector3(-80, 0, -6), head: new Vector3(12, 0, -4), headOff: koHeadTuck, armL: new Vector3(-20, 0, -52), armR: new Vector3(-20, 0, 52), legL: new Vector3(12, 0, -16), legR: new Vector3(12, 0, 16), expr: 12, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 3),
                Kf(4, rootOff: koPos, rootRot: new Vector3(-82, 0, -6), head: new Vector3(12, 0, -4), headOff: koHeadTuck, armL: new Vector3(-16, 0, -58), armR: new Vector3(-16, 0, 58), legL: new Vector3(10, 0, -18), legR: new Vector3(10, 0, 18), expr: 12),
            };
        }

        // 16: Revive — Push up from floor -> hopeful rebound hop -> return to Idle (chin tucked cleanly throughout!)
        private static void BuildRevive(ChibiAnimClip c)
        {
            c.displayName = "Revive";
            c.wrapMode = ChibiAnimWrapMode.OneShotReturnToFallback;
            c.returnFallbackId = ChibiAnimId.Idle;
            c.frames = new[]
            {
                Kf(2, rootOff: new Vector3(0, 8 * T, -0.10f), rootRot: new Vector3(-76, 0, 0), head: new Vector3(12, 0, 0), headOff: new Vector3(0f, -0.040f, 0.014f), armL: new Vector3(-18, 0, -40), armR: new Vector3(-18, 0, 40), expr: 6),
                Kf(3, rootOff: new Vector3(0, 5 * T, -0.04f), rootRot: new Vector3(-34, 0, 0), torso: new Vector3(14, 0, 0), head: new Vector3(8, 0, 0), headOff: new Vector3(0f, -0.028f, 0.010f), armL: new Vector3(-68, 0, 12), armR: new Vector3(-68, 0, -12), legL: new Vector3(-24, 0, 0), legR: new Vector3(24, 0, 0), expr: 4),
                Kf(3, rootOff: new Vector3(0, 3 * T, 0), rootRot: Vector3.zero, torso: new Vector3(-4, 0, 0), head: new Vector3(2, 0, 0), headOff: new Vector3(0f, -0.016f, 0.005f), armL: new Vector3(-115, 0, -22), armR: new Vector3(-115, 0, 22), expr: 2, bubble: 5, vfx: ChibiVfxTrigger.CastAura, vfxFrame: 1, evt: "Revive"),
                Kf(4, rootOff: Vector3.zero, bob: 1, armL: new Vector3(-28, 0, 14), armR: new Vector3(-28, 0, -14), expr: 2, bubble: 5, vfx: ChibiVfxTrigger.CastAura, vfxFrame: 4),
            };
        }

        // 17: BattleEnter — High airborne drop-in -> dust slam cushion -> spring into BattleIdle
        private static void BuildBattleEnter(ChibiAnimClip c)
        {
            c.displayName = "BattleEnter";
            c.wrapMode = ChibiAnimWrapMode.OneShotReturnToFallback;
            c.returnFallbackId = ChibiAnimId.BattleIdle;
            c.frames = new[]
            {
                Kf(2, rootOff: new Vector3(0, 24 * T, 0), torso: new Vector3(-10, 0, 0), armL: new Vector3(-46, 0, -34), armR: new Vector3(-46, 0, 34), legL: new Vector3(-24, 0, 0), legR: new Vector3(18, 0, 0), expr: 3, propR: true),
                Kf(1, rootOff: new Vector3(0, 12 * T, 0), torso: new Vector3(-4, 0, 0), armL: new Vector3(-34, 0, -24), armR: new Vector3(-34, 0, 24), legL: new Vector3(-18, 0, 0), legR: new Vector3(14, 0, 0), expr: 3, propR: true),
                Kf(1, rootOff: new Vector3(0, 4 * T, 0), torso: new Vector3(8, 0, 0), armL: new Vector3(-22, 0, -14), armR: new Vector3(-22, 0, 14), expr: 3, propR: true),
                Kf(2, rootOff: Vector3.zero, bob: -2, torso: new Vector3(22, 0, 0), head: new Vector3(-10, 0, 0), armL: new Vector3(24, 0, -26), armR: new Vector3(24, 0, 26), legL: new Vector3(-26, 0, 0), legR: new Vector3(26, 0, 0), expr: 3, bubble: 4, propR: true, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 0, evt: "Dust"),
                Kf(2, rootOff: Vector3.zero, bob: -1, torso: new Vector3(14, 0, 0), armL: new Vector3(-12, 0, 16), armR: new Vector3(-24, 0, -16), legL: new Vector3(10, 0, 0), legR: new Vector3(-10, 0, 0), expr: 3, bubble: 4, propR: true, vfx: ChibiVfxTrigger.LandingDust, vfxFrame: 3),
                Kf(4, rootOff: Vector3.zero, bob: 0, torso: new Vector3(8, 0, 0), armL: new Vector3(-26, 0, 14), armR: new Vector3(-38, 0, -14), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), expr: 3, propR: true),
            };
        }

        // 18: Victory — Joyful double cheer pump + Happy (^ ^) + Heart bubble
        private static void BuildVictory(ChibiAnimClip c)
        {
            c.displayName = "Victory";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.frames = new[]
            {
                Kf(2, bob: 0, armL: new Vector3(-48, 0, 18), armR: new Vector3(-48, 0, -18), tail: new Vector3(2, 0, 0), expr: 2, bubble: 5),
                Kf(2, rootOff: new Vector3(0, 3 * T, 0), head: new Vector3(-4, 0, 6), armL: new Vector3(-142, 0, -22), armR: new Vector3(-142, 0, 22), legL: new Vector3(-14, 0, 0), legR: new Vector3(14, 0, 0), tail: new Vector3(10, 14, 6), expr: 2, bubble: 5),
                Kf(2, bob: 0, armL: new Vector3(-48, 0, 18), armR: new Vector3(-48, 0, -18), tail: new Vector3(2, 0, 0), expr: 2, bubble: 5),
                Kf(2, rootOff: new Vector3(0, 3 * T, 0), head: new Vector3(-4, 0, -6), armL: new Vector3(-142, 0, -22), armR: new Vector3(-142, 0, 22), legL: new Vector3(14, 0, 0), legR: new Vector3(-14, 0, 0), tail: new Vector3(10, -14, -6), expr: 2, bubble: 5),
            };
        }

        // 19: LevelUp — Radiant celebratory spin leap + Starry eyes + golden ground magic circle & rising pillars!
        private static void BuildLevelUp(ChibiAnimClip c)
        {
            c.displayName = "LevelUp";
            c.wrapMode = ChibiAnimWrapMode.OneShotReturnToFallback;
            c.returnFallbackId = ChibiAnimId.Idle;
            c.frames = new[]
            {
                Kf(2, bob: -1, torso: new Vector3(10, 0, 0), armL: new Vector3(-28, 0, 14), armR: new Vector3(-28, 0, -14), expr: 2, vfx: ChibiVfxTrigger.LevelUpBurst, vfxFrame: 0),
                Kf(1, rootOff: new Vector3(0, 4 * T, 0), rootRot: new Vector3(0, 45, 0), armL: new Vector3(-148, 0, -18), armR: new Vector3(-148, 0, 18), expr: 14, bubble: 6, vfx: ChibiVfxTrigger.LevelUpBurst, vfxFrame: 1, evt: "LevelUp"),
                Kf(1, rootOff: new Vector3(0, 6 * T, 0), rootRot: new Vector3(0, 112.5f, 0), armL: new Vector3(-158, 0, -22), armR: new Vector3(-158, 0, 22), expr: 14, bubble: 6, vfx: ChibiVfxTrigger.LevelUpBurst, vfxFrame: 1),
                Kf(1, rootOff: new Vector3(0, 7 * T, 0), rootRot: new Vector3(0, 180, 0), armL: new Vector3(-158, 0, -22), armR: new Vector3(-158, 0, 22), expr: 14, bubble: 6, vfx: ChibiVfxTrigger.LevelUpBurst, vfxFrame: 2),
                Kf(1, rootOff: new Vector3(0, 6 * T, 0), rootRot: new Vector3(0, 247.5f, 0), armL: new Vector3(-158, 0, -22), armR: new Vector3(-158, 0, 22), expr: 14, bubble: 6, vfx: ChibiVfxTrigger.LevelUpBurst, vfxFrame: 2),
                Kf(1, rootOff: new Vector3(0, 4 * T, 0), rootRot: new Vector3(0, 315, 0), armL: new Vector3(-148, 0, -18), armR: new Vector3(-148, 0, 18), expr: 14, bubble: 6, vfx: ChibiVfxTrigger.LevelUpBurst, vfxFrame: 3),
                Kf(2, rootOff: Vector3.zero, rootRot: Vector3.zero, bob: -1, torso: new Vector3(8, 0, 0), armL: new Vector3(-118, 0, -24), armR: new Vector3(-118, 0, 24), expr: 14, bubble: 6, vfx: ChibiVfxTrigger.LevelUpBurst, vfxFrame: 4, evt: "Dust"),
                Kf(5, rootOff: Vector3.zero, bob: 1, head: new Vector3(-2, 0, 0), headOff: new Vector3(0f, -0.012f, 0.004f), armL: new Vector3(-144, 0, -20), armR: new Vector3(-144, 0, 20), tail: new Vector3(10, 12, 0), expr: 14, bubble: 6, vfx: ChibiVfxTrigger.LevelUpBurst, vfxFrame: 5),
                Kf(2, rootOff: Vector3.zero, bob: 0, armL: new Vector3(-40, 0, 12), armR: new Vector3(-40, 0, -12), expr: 2),
            };
        }

        // 20: WeaponShowcase — Calm, proud signature-weapon display idle stance!
        // Right arm holds signature weapon cleanly out in clear 34-deg overhead silhouette with gentle 12 FPS sway
        // so GreatGohei's white shide + crimson ribbons and KaguraSuzu's 5-color silk ribbons breathe gracefully!
        private static void BuildWeaponShowcase(ChibiAnimClip c)
        {
            c.displayName = "WeaponShowcase";
            c.wrapMode = ChibiAnimWrapMode.Loop;
            c.frames = new[]
            {
                Kf(4, bob: 0, torso: new Vector3(4, -14, 0), head: new Vector3(0, 10, 0), armL: new Vector3(-10, 0, 14), armR: new Vector3(-58, -14, -22), legL: new Vector3(6, 0, 0), legR: new Vector3(-8, 0, 0), tail: new Vector3(2, 4, 0), expr: 0, blink: true, propR: true),
                Kf(4, bob: 1, torso: new Vector3(2, -16, 0), head: new Vector3(0, 12, 0), armL: new Vector3(-14, 0, 16), armR: new Vector3(-66, -16, -26), legL: new Vector3(6, 0, 0), legR: new Vector3(-8, 0, 0), tail: new Vector3(4, -6, 2), expr: 0, blink: true, propR: true),
                Kf(4, bob: 0, torso: new Vector3(4, -14, 0), head: new Vector3(0, 10, 0), armL: new Vector3(-10, 0, 14), armR: new Vector3(-58, -14, -22), legL: new Vector3(6, 0, 0), legR: new Vector3(-8, 0, 0), tail: new Vector3(2, 4, 0), expr: 0, blink: true, propR: true),
                Kf(4, bob: 1, torso: new Vector3(2, -12, 0), head: new Vector3(0,  8, 0), armL: new Vector3(-12, 0, 16), armR: new Vector3(-54, -10, -18), legL: new Vector3(6, 0, 0), legR: new Vector3(-8, 0, 0), tail: new Vector3(0, -4, -2), expr: 0, blink: true, propR: true),
            };
        }
    }
}
