using System.Collections.Generic;
using NUnit.Framework;
using Chu2uDungeon.Battle;

namespace Chu2uDungeon.Tests.EditMode
{
    public class BattleEngineTests
    {
        [Test]
        public void FormationAndHiddenSupport_ResolvesCosmicAegis_BoostsHpAndUnlocksSupportSkill()
        {
            var squad = BattleEncounterFactory.CreateDefaultPlayerSquad();
            int baseChu2uHp = squad[0].MaxHp; // 118 before Support +15%

            var enemies = new List<BattleUnitState>
            {
                new BattleUnitState("e1", "测试猫", BattleSide.Enemy, FanMascotSpecies.CosmicCatGreen,
                    new BattleSlotCoord(BattleRowKind.Front, 0), 50, 0, 12, 5, 10)
            };

            var engine = new BattleEngine("阵型测试", squad, enemies, (min, max) => min);

            Assert.AreEqual(FormationId.CosmicAegis, engine.ActiveFormation.Id);
            Assert.AreEqual(2, engine.ActiveFormation.ActiveSupportCount);
            Assert.AreEqual(4, engine.GetActiveLivingUnits(BattleSide.Player).Count, "Hidden support fans must NOT occupy active battle slots");
            Assert.Greater(squad[0].MaxHp, baseChu2uHp, "Hidden Red Support fan must boost active allies MaxHP");
            Assert.IsTrue(squad[0].Skills.Contains(BattleSkillCatalog.SupportVioletAmplify), "Hidden Purple Support fan must grant covenant skill to Chu2u");
        }

        [Test]
        public void GridTargeting_ResolvesRow6_ColumnPierce2_AndCrossAdjacentOnEnemyBoard()
        {
            var rowSlots = BattleGridTargeting.ResolveTargetSlots(BattleSide.Enemy, TargetPattern.EntireRow, new BattleSlotCoord(BattleRowKind.Front, 2));
            Assert.AreEqual(6, rowSlots.Count, "Enemy front row spans 6 columns");

            var colSlots = BattleGridTargeting.ResolveTargetSlots(BattleSide.Enemy, TargetPattern.ColumnPierce, new BattleSlotCoord(BattleRowKind.Front, 3));
            Assert.AreEqual(2, colSlots.Count);
            Assert.Contains(new BattleSlotCoord(BattleRowKind.Front, 3), colSlots);
            Assert.Contains(new BattleSlotCoord(BattleRowKind.Back, 3), colSlots);

            var crossCenter = BattleGridTargeting.ResolveTargetSlots(BattleSide.Enemy, TargetPattern.CrossAdjacent, new BattleSlotCoord(BattleRowKind.Front, 2));
            Assert.AreEqual(4, crossCenter.Count, "Interior cross hits center + left + right + opposite row");
            Assert.Contains(new BattleSlotCoord(BattleRowKind.Front, 1), crossCenter);
            Assert.Contains(new BattleSlotCoord(BattleRowKind.Front, 3), crossCenter);
            Assert.Contains(new BattleSlotCoord(BattleRowKind.Back, 2), crossCenter);
        }

        [Test]
        public void TwoWaveChainBattle_PromotesGhostedWaveSeamlessly_AndGrantsExpToHiddenSupport()
        {
            var chu2u = new BattleUnitState("p1", "羽啾", BattleSide.Player, FanMascotSpecies.Chu2u,
                new BattleSlotCoord(BattleRowKind.Front, 1), 150, 40, 60, 15, 25);
            chu2u.Skills.Add(BattleSkillCatalog.CatEarWaveSweep);

            var hiddenFan = new BattleUnitState("sup1", "薰衣草应援猫", BattleSide.Player, FanMascotSpecies.CosmicCatPurple,
                new BattleSlotCoord(BattleRowKind.SupportHidden, 0), 50, 0, 10, 5, 10)
            {
                SupportAttackBonusPct = 0.10f
            };

            var w1Enemy = new BattleUnitState("e1", "一波猫", BattleSide.Enemy, FanMascotSpecies.CosmicCatGreen,
                new BattleSlotCoord(BattleRowKind.Front, 2), 20, 0, 10, 2, 10, expReward: 40);
            var w2GhostFront = new BattleUnitState("e2", "二波前排猫", BattleSide.Enemy, FanMascotSpecies.CosmicCatRed,
                new BattleSlotCoord(BattleRowKind.NextWaveFrontPreview, 1), 20, 0, 10, 2, 10, expReward: 50);
            var w2GhostBack = new BattleUnitState("e3", "二波后排猫", BattleSide.Enemy, FanMascotSpecies.CosmicCatBlue,
                new BattleSlotCoord(BattleRowKind.NextWaveBackPreview, 4), 20, 0, 10, 2, 10, expReward: 60);

            int wavePromotions = 0;
            var engine = new BattleEngine("两波连战测试", new[] { chu2u, hiddenFan }, new[] { w1Enemy, w2GhostFront, w2GhostBack }, (min, max) => (min + max) / 2);
            engine.OnWaveAdvanced += waveNum => wavePromotions = waveNum;

            Assert.AreEqual(2, engine.TotalWaves);
            Assert.AreEqual(1, engine.CurrentWaveNumber);
            Assert.AreEqual(2, engine.GetQueuedWaveEnemies().Count);

            // Sweep Wave 1 Front Row -> triggers seamless promotion of Wave 2!
            var rec1 = engine.ExecutePlayerCommand(BattleSkillCatalog.CatEarWaveSweep, new BattleSlotCoord(BattleRowKind.Front, 2));
            Assert.IsTrue(rec1.TriggeredWaveAdvance, "Clearing Wave 1 must seamlessly promote Wave 2");
            Assert.AreEqual(2, wavePromotions);
            Assert.AreEqual(2, engine.CurrentWaveNumber);
            Assert.AreEqual(BattleOutcome.InProgress, engine.Outcome);
            Assert.AreEqual(BattleRowKind.Front, w2GhostFront.Slot.Row, "NextWaveFrontPreview promotes to Front");
            Assert.AreEqual(BattleRowKind.Back, w2GhostBack.Slot.Row, "NextWaveBackPreview promotes to Back");

            // Sweep Wave 2 Front then Back -> Victory!
            engine.ExecutePlayerCommand(BattleSkillCatalog.CatEarWaveSweep, new BattleSlotCoord(BattleRowKind.Front, 1));
            if (engine.CurrentActor?.Side == BattleSide.Enemy) engine.ExecuteCurrentEnemyTurn();
            engine.ExecutePlayerCommand(BattleSkillCatalog.CatEarWaveSweep, new BattleSlotCoord(BattleRowKind.Back, 4));

            Assert.AreEqual(BattleOutcome.Victory, engine.Outcome);
            Assert.AreEqual(150, engine.TotalExpEarned);
            Assert.AreEqual(150, chu2u.LastBattleExpGained, "Active hero must receive battle EXP");
            Assert.AreEqual(150, hiddenFan.LastBattleExpGained, "Hidden Support fan must also receive full battle EXP!");
        }

        [Test]
        public void StandardSingleWaveBattle_HasOneWaveAndNoGhostQueue()
        {
            var hero = new BattleUnitState("p_fast", "羽啾", BattleSide.Player, FanMascotSpecies.Chu2u,
                new BattleSlotCoord(BattleRowKind.Front, 1), 1000, 20, 500, 100, 1000);
            hero.Skills.Add(BattleSkillCatalog.GlowstickStrike);

            var engine = BattleEncounterFactory.CreateFloor01StandardSingleWaveBattle(new[] { hero });

            Assert.AreEqual(1, engine.TotalWaves);
            Assert.AreEqual(0, engine.GetQueuedWaveEnemies().Count);
            Assert.AreEqual(3, engine.GetActiveLivingUnits(BattleSide.Enemy).Count);

            int actionLimit = 12;
            while (engine.Outcome == BattleOutcome.InProgress && actionLimit-- > 0)
            {
                if (engine.CurrentActor.Side == BattleSide.Player)
                    engine.ExecutePlayerCommand(BattleSkillCatalog.GlowstickStrike, engine.GetDefaultTargetSlot(BattleSide.Enemy));
                else
                    engine.ExecuteCurrentEnemyTurn();
            }

            Assert.AreEqual(BattleOutcome.Victory, engine.Outcome, "Clearing the single enemy wave must end the battle without promoting reinforcements");
        }

        [Test]
        public void GuardAction_ReducesIncomingDamageAndRecoversSp()
        {
            var hero = new BattleUnitState("p1", "羽啾", BattleSide.Player, FanMascotSpecies.Chu2u,
                new BattleSlotCoord(BattleRowKind.Front, 1), 120, 20, 20, 10, 20);
            hero.SpendSp(10); // SP = 10
            hero.Skills.Add(BattleSkillCatalog.GuardAction);

            var enemy = new BattleUnitState("e1", "暴走猫", BattleSide.Enemy, FanMascotSpecies.CosmicCatRed,
                new BattleSlotCoord(BattleRowKind.Front, 1), 80, 0, 30, 5, 16);
            enemy.Skills.Add(BattleSkillCatalog.EnemyGiantSlam);

            var engine = new BattleEngine("防御测试", new[] { hero }, new[] { enemy }, (min, max) => (min + max) / 2);
            engine.ExecutePlayerCommand(BattleSkillCatalog.GuardAction, hero.Slot);

            Assert.IsTrue(hero.IsGuarding);
            Assert.AreEqual(14, hero.Sp, "Guard must recover +4 SP");
            Assert.GreaterOrEqual(hero.ActionGauge, BattleEngine.GuardCtbBoost, "Guard must accelerate next CTB gauge position");

            var enemyRec = engine.ExecuteCurrentEnemyTurn();
            Assert.IsNotNull(enemyRec);
            Assert.AreEqual(1, enemyRec.AffectedUnits.Count);
            Assert.Less(enemyRec.Amounts[0], 18, "Guarding front ally with LoneSpy mitigation must drastically cut incoming damage");
        }

        [Test]
        public void CtbSpeedBar_FasterUnitOvertakesSlowerUnit_AndSnapshotsNormalizedPositions()
        {
            var fastHero = new BattleUnitState("p_fast", "极速羽啾", BattleSide.Player, FanMascotSpecies.Chu2u,
                new BattleSlotCoord(BattleRowKind.Front, 1), 120, 20, 10, 10, 20); // With LoneSpy +25% SPD -> effective 25 vs 10 (2.5x!)
            fastHero.Skills.Add(BattleSkillCatalog.GlowstickStrike);

            var slowEnemy = new BattleUnitState("e_slow", "慢速巨猫", BattleSide.Enemy, FanMascotSpecies.CosmicCatGreen,
                new BattleSlotCoord(BattleRowKind.Front, 1), 300, 0, 10, 5, 10);
            slowEnemy.Skills.Add(BattleSkillCatalog.EnemyGiantSlam);

            var engine = new BattleEngine("CTB 超车测试", new[] { fastHero }, new[] { slowEnemy }, (min, max) => (min + max) / 2);

            // Fast hero reaches 100% first while slow enemy is still behind on the speed bar
            Assert.AreSame(fastHero, engine.CurrentActor);
            var snap1 = engine.GetLiveCtbSnapshot();
            Assert.AreEqual(2, snap1.Count);
            Assert.AreEqual(1f, snap1[0].NormalizedGauge, 0.001f);
            Assert.Less(snap1[1].NormalizedGauge, 0.50f, "Slow enemy should sit under 50% when 2.6x faster hero reaches ACT");

            // Action 1 -> fast hero resets to 0 and STILL overtakes slow enemy for Action 2!
            engine.ExecutePlayerCommand(BattleSkillCatalog.GlowstickStrike, slowEnemy.Slot);
            Assert.AreSame(fastHero, engine.CurrentActor, "2.6x speed unit must genuinely lap and overtake slow unit before slow unit acts");
            Assert.AreEqual(1, engine.TotalActionsTaken);

            // Action 2 -> now slow enemy finishes reaching 100% and gets Action 3
            engine.ExecutePlayerCommand(BattleSkillCatalog.GlowstickStrike, slowEnemy.Slot);
            Assert.AreSame(slowEnemy, engine.CurrentActor, "Slow enemy must act after fast hero's two lapped turns");
        }

        [Test]
        public void PartyInventory_HealsInExplorationAndBattle_AndSwitchesLeadHeroWithoutMutatingStats()
        {
            var inv = new PartyInventoryModel();
            var active = inv.GetActiveMembers();
            Assert.AreEqual(4, active.Count);
            Assert.AreEqual(FanMascotSpecies.Chu2u, inv.LeadHero.Species);

            // Switch lead hero to Blue Cosmic Cat (index 2)
            Assert.IsTrue(inv.SetLeadHero(2));
            Assert.AreEqual(FanMascotSpecies.CosmicCatBlue, inv.LeadHero.Species);

            // Out-of-battle MintCandy heals injured ally
            active[0].TakeDamage(40);
            int hpBefore = active[0].Hp;
            Assert.IsTrue(inv.TryUseItemOutOfBattle(PartyItemKind.MintCandy, active[0], out string msg));
            Assert.Greater(active[0].Hp, hpBefore);
            Assert.AreEqual(2, inv.GetQuantity(PartyItemKind.MintCandy));

            // In-battle item usage consumes item and advances CTB action count
            var engine = BattleEncounterFactory.CreateFloor01RandomChainBattle(inv.Roster);
            active[0].TakeDamage(30);
            var rec = engine.ExecutePlayerItem(inv, PartyItemKind.MintCandy, active[0]);
            Assert.IsNotNull(rec);
            Assert.IsTrue(rec.IsHeal);
            Assert.AreEqual(1, inv.GetQuantity(PartyItemKind.MintCandy));
            Assert.AreEqual(1, engine.TotalActionsTaken);
        }
    }
}
