using System.Collections.Generic;
using NUnit.Framework;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Dungeon;

namespace Chu2uDungeon.Tests.EditMode
{
    public class RosterFormationAndFusionTests
    {
        [Test]
        public void SafeFloorLock_TransitionsBetweenSafeAndDungeon_BlocksSwapsAndFusionWhileAllowingLeadAndRows()
        {
            var safeCells = new DungeonCellData[9];
            for (int i = 0; i < safeCells.Length; i++) safeCells[i].Floor = DungeonFloorKind.WarmStone;

            var safeFloor = new DungeonFloorModel(3, 3, safeCells, new GridCoord(1, 1), CardinalDirection.North, isSafeFloor: true);
            var mazeFloor = new DungeonFloorModel(3, 3, safeCells, new GridCoord(1, 1), CardinalDirection.North, isSafeFloor: false);

            var inv = new PartyInventoryModel();
            Assert.IsTrue(safeFloor.IsSafeFloor);
            Assert.IsFalse(mazeFloor.IsSafeFloor);

            // In Safe Floor: free roster swaps allowed!
            Assert.IsTrue(inv.SyncEnvironmentState(safeFloor.IsSafeFloor, inBattle: false, out _) == false); // already safe
            Assert.IsTrue(inv.TryAssignToActiveSlot(1, "streamer_komatsu", out string assignMsg), assignMsg);
            Assert.AreEqual("streamer_komatsu", inv.ActiveSlots[1].InstanceUid);

            // Step into Dungeon (IsSafeFloor = false) -> locks 4+4 formation!
            bool changed = inv.SyncEnvironmentState(mazeFloor.IsSafeFloor, inBattle: false, out string lockNotice);
            Assert.IsTrue(changed);
            Assert.IsTrue(inv.IsExpeditionLocked);
            StringAssert.Contains("锁定", lockNotice);

            // Forbidden mutations in locked Dungeon
            Assert.IsFalse(inv.TryAssignToActiveSlot(1, "streamer_sumire", out string err1));
            StringAssert.Contains("锁定", err1);
            Assert.IsFalse(inv.TryAssignToSupportSlot(0, "fan_chloro_emo_01", out _));
            Assert.IsFalse(inv.TrySwapActiveAndSupport(0, 0, out _));
            Assert.IsFalse(inv.TryClearSupportSlot(0, out _));
            Assert.IsFalse(inv.TryClearActiveSlot(1, out _));
            Assert.IsFalse(inv.TryFuseFans("fan_cat_purple_02", "fan_chloro_emo_01", out _, out _));
            Assert.IsFalse(inv.TryReincarnateFan("fan_cat_purple_02", out _));

            // Allowed in locked Dungeon (out of battle): Lead switching (1~4) + Front/Back row toggling!
            Assert.IsTrue(inv.SetLeadHeroBySlot(2));
            Assert.AreEqual("fan_cat_blue_01", inv.GetLeadRosterEntry().InstanceUid);

            var lockedSupportBefore = inv.SupportSlots[0];
            Assert.AreEqual(BattleRowKind.Front, inv.ActiveRows[0]);
            Assert.IsTrue(inv.TryToggleActiveRow(0, out string rowMsg), rowMsg);
            Assert.AreEqual(BattleRowKind.Back, inv.ActiveRows[0]);
            Assert.AreSame(lockedSupportBefore, inv.SupportSlots[0], "Support slot must remain strictly bound when toggling Active row");
            Assert.AreEqual(FormationId.SignalSpearhead, inv.GetCurrentFormationSummary().Id, "Moving front unit to back updates formation to 电波尖锋阵");

            // In Battle: row toggling must be blocked too!
            inv.SyncEnvironmentState(mazeFloor.IsSafeFloor, inBattle: true, out _);
            Assert.IsFalse(inv.TryToggleActiveRow(0, out _));

            // Return to ANY Safe Floor (IsSafeFloor = true) -> unlocks free formation & fusion!
            bool unlocked = inv.SyncEnvironmentState(safeFloor.IsSafeFloor, inBattle: false, out string unlockNotice);
            Assert.IsTrue(unlocked);
            Assert.IsFalse(inv.IsExpeditionLocked);
            StringAssert.Contains("解锁", unlockNotice);
            Assert.IsTrue(inv.TryAssignToActiveSlot(1, "streamer_sumire", out _));
        }

        [Test]
        public void StreamerUniqueness_BlocksDuplicateArchetypeAcrossEightSlots_AllowsMultipleFans()
        {
            var inv = new PartyInventoryModel();
            // Add a hypothetical duplicate Chu2u archetype entry to verify archetype uniqueness guard
            var dupChu2u = new RosterCharacterEntry
            {
                InstanceUid = "streamer_chu2u_dup",
                Category = CharacterCategory.Streamer,
                StreamerArchetypeId = "chu2u",
                Faction = StreamerFaction.Chu2u,
                MorphVariant = FanMorphVariant.StreamerChu2u,
                BattleSpecies = FanMascotSpecies.Chu2u,
                Stage = GrowthStage.Streamer,
                BaseTitle = "羽啾·分身"
            };
            inv.AllCharacters.Add(dupChu2u);

            // Chu2u is already in ActiveSlots[0] -> deploying dupChu2u in SupportSlots[1] MUST be blocked!
            Assert.IsFalse(inv.TryAssignToSupportSlot(1, "streamer_chu2u_dup", out string msg));
            StringAssert.Contains("严禁重复", msg);

            // Deploying multiple distinct CosmicCat fans simultaneously across Active & Support is ALLOWED!
            Assert.IsTrue(inv.TryAssignToSupportSlot(2, "fan_cat_purple_02", out _));
            Assert.AreEqual("fan_cat_purple_02", inv.SupportSlots[2].InstanceUid);
        }

        [Test]
        public void OshiResonance_OneToOnePairingScalesWithAffinityAndGrantsBoundSkill()
        {
            var inv = new PartyInventoryModel();
            // Pair 0: Chu2u (Streamer, Chu2u) + PurpleCat (Fan, Chu2u) => OshiResonance!
            var pair0Low = inv.GetPairSummary(0);
            Assert.AreEqual(OshiResonanceTier.OshiResonance, pair0Low.Tier);
            Assert.Greater(pair0Low.ResonanceMultiplier, 1.50f);

            // Increase affinity of PurpleCat from 40 -> 100: resonance multiplier & directed stat transfers must scale up!
            inv.SupportSlots[0].OshiAffinity = 100;
            var pair0High = inv.GetPairSummary(0);
            Assert.Greater(pair0High.ResonanceMultiplier, pair0Low.ResonanceMultiplier);
            Assert.Greater(pair0High.BonusAtk, pair0Low.BonusAtk);
            Assert.Greater(pair0High.BonusHp, pair0Low.BonusHp);

            // Pair 2: BlueCat (Chu2u) + ChlorophyllStandard (Viridis) => StandardSupport (1.00x)
            var pair2 = inv.GetPairSummary(2);
            Assert.AreEqual(OshiResonanceTier.StandardSupport, pair2.Tier);
            Assert.AreEqual(1.00f, pair2.ResonanceMultiplier, 0.001f);

            // Swap Komatsu Midori into Active Slot 2 (Viridis + ChlorophyllStandard -> OshiResonance!)
            Assert.IsTrue(inv.TryAssignToActiveSlot(2, "streamer_komatsu", out _));
            var pair2Res = inv.GetPairSummary(2);
            Assert.AreEqual(OshiResonanceTier.OshiResonance, pair2Res.Tier);
            Assert.IsTrue(pair2Res.IsOshiResonance);

            // Run BattleEngine with this squad -> verify directed skill granted ONLY to paired active unit and affinity grows on victory!
            inv.SyncBattleRosterFromSlots(preserveHpSp: false);
            var weakEnemy = new BattleUnitState("e1", "测试猫", BattleSide.Enemy, FanMascotSpecies.CosmicCatGreen,
                new BattleSlotCoord(BattleRowKind.Front, 0), 10, 0, 5, 1, 1, expReward: 80);
            var engine = new BattleEngine("推活共鸣实战", inv.Roster, new[] { weakEnemy }, (min, max) => min);

            var activeAllies = engine.GetActiveLivingUnits(BattleSide.Player);
            Assert.AreEqual(OshiResonanceTier.OshiResonance, activeAllies[0].ActiveResonanceTier);
            Assert.IsTrue(activeAllies[0].Skills.Contains(BattleSkillCatalog.SupportVioletAmplify));
            Assert.IsTrue(activeAllies[2].Skills.Contains(BattleSkillCatalog.SupportViridisRegen));

            int affBefore = inv.SupportSlots[2].OshiAffinity;
            while (engine.Outcome == BattleOutcome.InProgress)
            {
                if (engine.CurrentActor.Side == BattleSide.Player)
                    engine.ExecutePlayerCommand(engine.CurrentActor.Skills[0], weakEnemy.Slot);
                else
                    engine.ExecuteCurrentEnemyTurn();
            }
            Assert.AreEqual(BattleOutcome.Victory, engine.Outcome);
            inv.SyncBackFromBattleResults();
            Assert.AreEqual(affBefore + 5, inv.SupportSlots[2].OshiAffinity, "OshiResonance pair support fan gains +5 OshiAffinity on victory");
        }

        [Test]
        public void FanFusionEngine_ProducesSpecialVariantsAndMemeTags_AndEnforcesSafetyGuards()
        {
            var inv = new PartyInventoryModel();

            // 1. Lock Guard: fan_chloro_gold_01 starts IsLocked = true
            Assert.IsFalse(inv.TryPreviewFusion("fan_cat_purple_02", "fan_chloro_gold_01", out _, out string lockErr));
            StringAssert.Contains("加锁", lockErr);

            // 2. Deployed Guard: fan_cat_purple_01 is currently in SupportSlots[0]
            Assert.IsFalse(inv.TryFuseFans("fan_cat_purple_01", "fan_cat_purple_02", out _, out string depErr));
            StringAssert.Contains("正在 4+4", depErr);

            // 3. Streamer Guard: cannot fuse Streamer
            Assert.IsFalse(inv.TryFuseFans("streamer_komatsu", "fan_cat_purple_02", out _, out string strErr));
            StringAssert.Contains("主播", strErr);

            // 4. Recipe 1: CosmicCat x Chlorophyll -> 绿藻电波猫 + 光合电波体 / 摸鱼科研猫
            Assert.IsTrue(inv.TryFuseFans("fan_cat_purple_02", "fan_chloro_emo_01", out var hybridCatChloro, out string msg1), msg1);
            Assert.AreEqual(GrowthStage.SpecialVariant, hybridCatChloro.Stage);
            Assert.IsTrue(hybridCatChloro.FusionTags.Exists(t => t.Id == "tag_photo_wave"));
            Assert.IsTrue(hybridCatChloro.FusionTags.Exists(t => t.Id == "tag_slack_lab_cat"));
            Assert.IsTrue(hybridCatChloro.MatchesFaction(StreamerFaction.Chu2u));
            Assert.IsTrue(hybridCatChloro.MatchesFaction(StreamerFaction.Viridis));

            // 5. Recipe 2: CosmicCat x PinkAxolotl -> 星渊果冻螈 + 星尘深渊螈 / 果冻贴贴怪
            // First vacate Support Slot 1 & Active Slot 3? No, use benched axolotl + unlock or move cat!
            Assert.IsTrue(inv.TryClearActiveSlot(3, out _)); // moves yellowCat to bench
            Assert.IsTrue(inv.TryFuseFans("fan_cat_yellow_01", "fan_axo_adult_lav_01", out var hybridCatAxo, out string msg2), msg2);
            Assert.AreEqual("星渊果冻螈", hybridCatAxo.BaseTitle);
            Assert.IsTrue(hybridCatAxo.FusionTags.Exists(t => t.Id == "tag_stardust_abyss"));
            Assert.IsTrue(hybridCatAxo.FusionTags.Exists(t => t.Id == "tag_jelly_cuddle"));

            // 6. Recipe 3: Chlorophyll x PinkAxolotl -> 苔藓睡睡螈 + 湿地苔藓螈 / 阴郁双倍叠加
            Assert.IsTrue(inv.TryToggleCharacterLock("fan_chloro_gold_01", out bool isLocked, out _));
            Assert.IsFalse(isLocked);
            Assert.IsTrue(inv.TryFuseFans("fan_chloro_gold_01", "fan_axo_adult_ink_01", out var hybridChloroAxo, out string msg3), msg3);
            Assert.AreEqual("苔藓睡睡螈", hybridChloroAxo.BaseTitle);
            Assert.IsTrue(hybridChloroAxo.FusionTags.Exists(t => t.Id == "tag_wetland_moss"));
            Assert.IsTrue(hybridChloroAxo.FusionTags.Exists(t => t.Id == "tag_double_gloom"));

            // 7. Put newborn hybridChloroAxo in Support Slot 3 and verify live HP regen tag fires in BattleEngine!
            Assert.IsTrue(inv.TryAssignToActiveSlot(3, hybridCatChloro.InstanceUid, out _));
            Assert.IsTrue(inv.TryAssignToSupportSlot(3, hybridChloroAxo.InstanceUid, out _));
            inv.SyncBattleRosterFromSlots(preserveHpSp: false);

            var dummy = new BattleUnitState("e_hp", "测试桩", BattleSide.Enemy, FanMascotSpecies.CosmicCatGreen,
                new BattleSlotCoord(BattleRowKind.Front, 0), 500, 0, 5, 2, 5);
            var engine = new BattleEngine("融合Tag实战", inv.Roster, new[] { dummy }, (min, max) => min);
            var active3 = engine.GetActiveLivingUnits(BattleSide.Player)[3];
            Assert.Greater(active3.PairHpRegenPctPerTurn, 0f, "Support tag 湿地苔藓螈 must inject per-turn HP regen onto bonded active unit");
            Assert.Greater(active3.PairSignalAttackBonusPct, 0f, "Active tag 光合电波体 must boost signal attack");
        }

        [Test]
        public void SoulReincarnation_IncreasesAptitudeResetsLevelPreservesTagsAndEvolvesBaby()
        {
            var inv = new PartyInventoryModel();
            var baby = inv.FindCharacterByUid("fan_axo_egg_01");
            Assert.NotNull(baby);
            Assert.AreEqual(GrowthStage.Baby, baby.Stage);
            baby.Level = 5;
            baby.TotalExp = 500;
            baby.FusionTags.Add(FanFusionCatalog.TagJellyCuddleBuddy.Clone());

            Assert.IsTrue(inv.TryReincarnateFan(baby.InstanceUid, out string msg), msg);
            Assert.AreEqual(1, baby.ReincarnationCount);
            Assert.AreEqual(1, baby.Level);
            Assert.AreEqual(0, baby.TotalExp);
            Assert.Greater(baby.Aptitude, 1.05f);
            Assert.AreEqual(GrowthStage.Adult, baby.Stage, "Baby fan must evolve to Adult on reincarnation");
            Assert.AreEqual(1, baby.FusionTags.Count, "Fusion tags must survive Soul Reincarnation");
        }
    }
}
