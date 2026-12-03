using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    /// <summary>
    /// Creates the default Floor 1 player squad, standard single-wave encounters, and special two-wave chains.
    /// </summary>
    public static class BattleEncounterFactory
    {
        public static List<BattleUnitState> CreateDefaultPlayerSquad()
        {
            var squad = new List<BattleUnitState>();

            // Front Row (2 of 4 slots occupied) -> triggers 星猫护卫阵 (Cosmic Aegis) with 2 Back allies!
            var chu2u = new BattleUnitState(
                "ally_chu2u", "羽啾", BattleSide.Player, FanMascotSpecies.Chu2u,
                new BattleSlotCoord(BattleRowKind.Front, 1),
                maxHp: 118, maxSp: 32, atk: 24, def: 13, spd: 20, visualScale: 0.78f);
            chu2u.Skills.Add(BattleSkillCatalog.GlowstickStrike);
            chu2u.Skills.Add(BattleSkillCatalog.CatEarWaveSweep);
            chu2u.Skills.Add(BattleSkillCatalog.SpySignalBeam);
            chu2u.Skills.Add(BattleSkillCatalog.StreamBarrier);
            squad.Add(chu2u);

            var greenCat = new BattleUnitState(
                "ally_cat_green", "薄荷宇宙猫", BattleSide.Player, FanMascotSpecies.CosmicCatGreen,
                new BattleSlotCoord(BattleRowKind.Front, 2),
                maxHp: 110, maxSp: 22, atk: 19, def: 16, spd: 10, visualScale: 0.72f);
            greenCat.Skills.Add(BattleSkillCatalog.JellyHeadbutt);
            greenCat.Skills.Add(BattleSkillCatalog.MintGuardPose);
            greenCat.Skills.Add(BattleSkillCatalog.GuardAction);
            squad.Add(greenCat);

            // Back Row (2 of 4 slots occupied)
            var blueCat = new BattleUnitState(
                "ally_cat_blue", "天蓝宇宙猫", BattleSide.Player, FanMascotSpecies.CosmicCatBlue,
                new BattleSlotCoord(BattleRowKind.Back, 1),
                maxHp: 88, maxSp: 34, atk: 20, def: 10, spd: 15, visualScale: 0.72f);
            blueCat.Skills.Add(BattleSkillCatalog.StarlightShot);
            blueCat.Skills.Add(BattleSkillCatalog.BlueLaserPierce);
            blueCat.Skills.Add(BattleSkillCatalog.BlueberryHeal);
            squad.Add(blueCat);

            var yellowCat = new BattleUnitState(
                "ally_cat_yellow", "柠檬宇宙猫", BattleSide.Player, FanMascotSpecies.CosmicCatYellow,
                new BattleSlotCoord(BattleRowKind.Back, 2),
                maxHp: 84, maxSp: 30, atk: 23, def: 9, spd: 24, visualScale: 0.72f);
            yellowCat.Skills.Add(BattleSkillCatalog.StarlightShot);
            yellowCat.Skills.Add(BattleSkillCatalog.LemonCrossBurst);
            yellowCat.Skills.Add(BattleSkillCatalog.GuardAction);
            squad.Add(yellowCat);

            // Hidden Support Slots (2 of 4 occupied — NOT shown on 3D grid, boost stats/skills + earn full EXP!)
            var purpleSupport = new BattleUnitState(
                "support_cat_purple", "薰衣草应援猫", BattleSide.Player, FanMascotSpecies.CosmicCatPurple,
                new BattleSlotCoord(BattleRowKind.SupportHidden, 0),
                maxHp: 60, maxSp: 0, atk: 10, def: 8, spd: 10)
            {
                SupportAttackBonusPct = 0.12f,
                SupportGrantedSkill = BattleSkillCatalog.SupportVioletAmplify
            };
            squad.Add(purpleSupport);

            var redSupport = new BattleUnitState(
                "support_cat_red", "珊瑚打call猫", BattleSide.Player, FanMascotSpecies.CosmicCatRed,
                new BattleSlotCoord(BattleRowKind.SupportHidden, 1),
                maxHp: 60, maxSp: 0, atk: 10, def: 8, spd: 10)
            {
                SupportMaxHpBonusPct = 0.15f
            };
            squad.Add(redSupport);

            return squad;
        }

        public static BattleEngine CreateFloor01StandardSingleWaveBattle(
            IEnumerable<BattleUnitState> existingSquad = null, string customTitle = null)
        {
            var enemies = new List<BattleUnitState>
            {
                MakeEnemy("e_standard_green", "暴走绿宇宙猫", FanMascotSpecies.CosmicCatGreen,
                    new BattleSlotCoord(BattleRowKind.Front, 1), hp: 46, atk: 17, def: 6, spd: 10, scale: 1.48f, exp: 28, isRanged: false),
                MakeEnemy("e_standard_blue", "暴走蓝宇宙猫", FanMascotSpecies.CosmicCatBlue,
                    new BattleSlotCoord(BattleRowKind.Front, 3), hp: 44, atk: 18, def: 6, spd: 15, scale: 1.48f, exp: 28, isRanged: true),
                MakeEnemy("e_standard_purple", "暴走紫宇宙猫", FanMascotSpecies.CosmicCatPurple,
                    new BattleSlotCoord(BattleRowKind.Back, 4), hp: 42, atk: 19, def: 5, spd: 22, scale: 1.45f, exp: 30, isRanged: true)
            };

            return new BattleEngine(
                string.IsNullOrEmpty(customTitle) ? "异常宇宙猫小队" : customTitle,
                existingSquad ?? CreateDefaultPlayerSquad(), enemies);
        }

        /// <summary>
        /// Special two-wave enemy pack used for nearby reinforcements, elite wandering groups, and test encounters.
        /// </summary>
        public static BattleEngine CreateFloor01RandomChainBattle(
            IEnumerable<BattleUnitState> existingSquad = null, string customTitle = null)
        {
            var enemies = new List<BattleUnitState>();

            // --- Wave 1 (Active 6x2) ---
            enemies.Add(MakeEnemy("e_w1_1", "暴走绿宇宙猫 A", FanMascotSpecies.CosmicCatGreen,
                new BattleSlotCoord(BattleRowKind.Front, 1), hp: 46, atk: 17, def: 6, spd: 10, scale: 1.48f, exp: 28, isRanged: false));
            enemies.Add(MakeEnemy("e_w1_2", "暴走蓝宇宙猫 B", FanMascotSpecies.CosmicCatBlue,
                new BattleSlotCoord(BattleRowKind.Front, 3), hp: 44, atk: 18, def: 6, spd: 15, scale: 1.48f, exp: 28, isRanged: true));
            enemies.Add(MakeEnemy("e_w1_3", "暴走紫宇宙猫 C", FanMascotSpecies.CosmicCatPurple,
                new BattleSlotCoord(BattleRowKind.Back, 4), hp: 42, atk: 19, def: 5, spd: 22, scale: 1.45f, exp: 30, isRanged: true));

            // --- Wave 2 (Ghosted Next-Wave Preview Rows directly behind!) ---
            enemies.Add(MakeEnemy("e_w2_1", "连战·暴走黄宇宙猫", FanMascotSpecies.CosmicCatYellow,
                new BattleSlotCoord(BattleRowKind.NextWaveFrontPreview, 1), hp: 48, atk: 19, def: 6, spd: 22, scale: 1.52f, exp: 32, isRanged: false));
            enemies.Add(MakeEnemy("e_w2_2", "连战·暴走红宇宙猫", FanMascotSpecies.CosmicCatRed,
                new BattleSlotCoord(BattleRowKind.NextWaveFrontPreview, 4), hp: 52, atk: 20, def: 7, spd: 10, scale: 1.58f, exp: 35, isRanged: false));
            enemies.Add(MakeEnemy("e_w2_3", "连战·电波紫宇宙猫", FanMascotSpecies.CosmicCatPurple,
                new BattleSlotCoord(BattleRowKind.NextWaveBackPreview, 2), hp: 44, atk: 20, def: 6, spd: 15, scale: 1.48f, exp: 32, isRanged: true));

            return new BattleEngine(
                string.IsNullOrEmpty(customTitle) ? "异常粉丝团 · 两波连战" : customTitle,
                existingSquad ?? CreateDefaultPlayerSquad(), enemies);
        }

        /// <summary>
        /// Giant 2.15x Red Cosmic Cat FOE Boss Encounter (2 waves: Minion vanguard + looming Red FOE Boss!).
        /// </summary>
        public static BattleEngine CreateFloor01FoeBossBattle(IEnumerable<BattleUnitState> existingSquad = null)
        {
            var enemies = new List<BattleUnitState>();

            // Wave 1: Giant Red Cosmic Cat FOE + 2 flanking guards
            var foeBoss = new BattleUnitState(
                "e_foe_boss", "巨型暴走红宇宙猫 FOE", BattleSide.Enemy, FanMascotSpecies.CosmicCatRed,
                new BattleSlotCoord(BattleRowKind.Front, 2),
                maxHp: 135, maxSp: 0, atk: 26, def: 11, spd: 13, visualScale: 2.05f, isBossOrFoe: true, expReward: 120);
            foeBoss.Skills.Add(BattleSkillCatalog.EnemyGiantSlam);
            foeBoss.Skills.Add(BattleSkillCatalog.EnemyFoeCataclysm);
            enemies.Add(foeBoss);

            enemies.Add(MakeEnemy("e_foe_g1", "黑子护卫猫·紫", FanMascotSpecies.CosmicCatPurple,
                new BattleSlotCoord(BattleRowKind.Back, 1), hp: 54, atk: 19, def: 7, spd: 21, scale: 1.50f, exp: 38, isRanged: true));
            enemies.Add(MakeEnemy("e_foe_g2", "黑子护卫猫·黄", FanMascotSpecies.CosmicCatYellow,
                new BattleSlotCoord(BattleRowKind.Back, 4), hp: 54, atk: 19, def: 7, spd: 12, scale: 1.50f, exp: 38, isRanged: true));

            // Wave 2 Ghost reinforcements behind the FOE!
            enemies.Add(MakeEnemy("e_foe_w2_1", "增援·暴走蓝宇宙猫", FanMascotSpecies.CosmicCatBlue,
                new BattleSlotCoord(BattleRowKind.NextWaveFrontPreview, 2), hp: 50, atk: 19, def: 6, spd: 22, scale: 1.52f, exp: 36, isRanged: true));
            enemies.Add(MakeEnemy("e_foe_w2_2", "增援·暴走绿宇宙猫", FanMascotSpecies.CosmicCatGreen,
                new BattleSlotCoord(BattleRowKind.NextWaveFrontPreview, 3), hp: 52, atk: 18, def: 8, spd: 10, scale: 1.52f, exp: 36, isRanged: false));

            return new BattleEngine("强敌遭遇 · 暴走宇宙猫 FOE", existingSquad ?? CreateDefaultPlayerSquad(), enemies);
        }

        private static BattleUnitState MakeEnemy(
            string id, string name, FanMascotSpecies species, BattleSlotCoord slot,
            int hp, int atk, int def, int spd, float scale, int exp, bool isRanged)
        {
            var e = new BattleUnitState(id, name, BattleSide.Enemy, species, slot, hp, 0, atk, def, spd, scale, false, exp);
            e.Skills.Add(BattleSkillCatalog.EnemyGiantSlam);
            if (isRanged) e.Skills.Add(BattleSkillCatalog.EnemyStaticWave);
            return e;
        }
    }
}
