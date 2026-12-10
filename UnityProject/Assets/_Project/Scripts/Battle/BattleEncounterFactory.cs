using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    /// <summary>
    /// Creates the default Floor 1 player squad, starter Streamer/Fan character catalog,
    /// standard single-wave encounters, and special two-wave chains.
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
                maxHp: 118, maxSp: 32, atk: 24, def: 13, spd: 20, visualScale: 0.78f)
            {
                Category = CharacterCategory.Streamer,
                Faction = StreamerFaction.Chu2u,
                PairSlotIndex = 0
            };
            chu2u.Skills.Add(BattleSkillCatalog.GlowstickStrike);
            chu2u.Skills.Add(BattleSkillCatalog.CatEarWaveSweep);
            chu2u.Skills.Add(BattleSkillCatalog.SpySignalBeam);
            chu2u.Skills.Add(BattleSkillCatalog.StreamBarrier);
            squad.Add(chu2u);

            var greenCat = new BattleUnitState(
                "ally_cat_green", "薄荷宇宙猫", BattleSide.Player, FanMascotSpecies.CosmicCatGreen,
                new BattleSlotCoord(BattleRowKind.Front, 2),
                maxHp: 110, maxSp: 22, atk: 19, def: 16, spd: 10, visualScale: 0.72f)
            {
                Category = CharacterCategory.Fan,
                Faction = StreamerFaction.Chu2u,
                PairSlotIndex = 1,
                OshiAffinity = 28
            };
            greenCat.Skills.Add(BattleSkillCatalog.JellyHeadbutt);
            greenCat.Skills.Add(BattleSkillCatalog.MintGuardPose);
            greenCat.Skills.Add(BattleSkillCatalog.GuardAction);
            squad.Add(greenCat);

            // Back Row (2 of 4 slots occupied)
            var blueCat = new BattleUnitState(
                "ally_cat_blue", "天蓝宇宙猫", BattleSide.Player, FanMascotSpecies.CosmicCatBlue,
                new BattleSlotCoord(BattleRowKind.Back, 1),
                maxHp: 88, maxSp: 34, atk: 20, def: 10, spd: 15, visualScale: 0.72f)
            {
                Category = CharacterCategory.Fan,
                Faction = StreamerFaction.Chu2u,
                PairSlotIndex = 2,
                OshiAffinity = 24
            };
            blueCat.Skills.Add(BattleSkillCatalog.StarlightShot);
            blueCat.Skills.Add(BattleSkillCatalog.BlueLaserPierce);
            blueCat.Skills.Add(BattleSkillCatalog.BlueberryHeal);
            squad.Add(blueCat);

            var yellowCat = new BattleUnitState(
                "ally_cat_yellow", "柠檬宇宙猫", BattleSide.Player, FanMascotSpecies.CosmicCatYellow,
                new BattleSlotCoord(BattleRowKind.Back, 2),
                maxHp: 84, maxSp: 30, atk: 23, def: 9, spd: 24, visualScale: 0.72f)
            {
                Category = CharacterCategory.Fan,
                Faction = StreamerFaction.Chu2u,
                PairSlotIndex = 3,
                OshiAffinity = 22
            };
            yellowCat.Skills.Add(BattleSkillCatalog.StarlightShot);
            yellowCat.Skills.Add(BattleSkillCatalog.LemonCrossBurst);
            yellowCat.Skills.Add(BattleSkillCatalog.GuardAction);
            squad.Add(yellowCat);

            // Hidden Support Slots (1-to-1 bound to Pair 0 and Pair 1)
            var purpleSupport = new BattleUnitState(
                "support_cat_purple", "薰衣草应援猫", BattleSide.Player, FanMascotSpecies.CosmicCatPurple,
                new BattleSlotCoord(BattleRowKind.SupportHidden, 0),
                maxHp: 60, maxSp: 0, atk: 10, def: 8, spd: 10)
            {
                Category = CharacterCategory.Fan,
                Faction = StreamerFaction.Chu2u,
                PairSlotIndex = 0,
                OshiAffinity = 35,
                SupportAttackBonusPct = 0.12f,
                SupportGrantedSkill = BattleSkillCatalog.SupportVioletAmplify
            };
            squad.Add(purpleSupport);

            var redSupport = new BattleUnitState(
                "support_cat_red", "珊瑚打call猫", BattleSide.Player, FanMascotSpecies.CosmicCatRed,
                new BattleSlotCoord(BattleRowKind.SupportHidden, 1),
                maxHp: 60, maxSp: 0, atk: 10, def: 8, spd: 10)
            {
                Category = CharacterCategory.Fan,
                Faction = StreamerFaction.Chu2u,
                PairSlotIndex = 1,
                OshiAffinity = 25,
                SupportMaxHpBonusPct = 0.15f
            };
            squad.Add(redSupport);

            return squad;
        }

        /// <summary>
        /// Builds the complete starter character library (3 unique Streamers + rich multi-variant Fans)
        /// and assigns the initial 4+4 (Active + Paired Support) expedition roster.
        /// </summary>
        public static List<RosterCharacterEntry> CreateStarterRosterCatalog(
            out RosterCharacterEntry[] activeSlots,
            out BattleRowKind[] activeRows,
            out RosterCharacterEntry[] supportSlots)
        {
            var catalog = new List<RosterCharacterEntry>();

            // === 1. Three Unique Streamers (StreamerArchetypeId unique across library & 8-slot formation) ===
            var chu2u = new RosterCharacterEntry
            {
                InstanceUid = "streamer_chu2u",
                Category = CharacterCategory.Streamer,
                StreamerArchetypeId = "chu2u",
                Faction = StreamerFaction.Chu2u,
                SpeciesFamily = FanSpeciesFamily.None,
                MorphVariant = FanMorphVariant.StreamerChu2u,
                BattleSpecies = FanMascotSpecies.Chu2u,
                Stage = GrowthStage.Streamer,
                BaseTitle = "羽啾",
                IsLocked = true,
                Level = 3,
                Aptitude = 1.15f,
                OshiAffinity = 100,
                Personality = FanPersonality.Electrowave,
                BaseMaxHp = 102,
                BaseMaxSp = 30,
                BaseAttack = 21,
                BaseDefense = 11,
                BaseSpeed = 19,
                SupportTransferHpPct = 0.08f,
                SupportTransferAtkPct = 0.12f,
                SupportGrantedSkill = BattleSkillCatalog.StreamBarrier,
                EquippedAccessory = new AccessorySlotData
                {
                    ItemId = "acc_chu2u_mic",
                    DisplayName = "外星猫耳麦克风",
                    Description = "羽啾的专属电波发射器（攻+3 / 速+2）",
                    BonusAtk = 3,
                    BonusSpd = 2
                }
            };
            chu2u.CombatSkills.AddRange(new[]
            {
                BattleSkillCatalog.GlowstickStrike,
                BattleSkillCatalog.CatEarWaveSweep,
                BattleSkillCatalog.SpySignalBeam,
                BattleSkillCatalog.StreamBarrier
            });
            catalog.Add(chu2u);

            var komatsu = new RosterCharacterEntry
            {
                InstanceUid = "streamer_komatsu",
                Category = CharacterCategory.Streamer,
                StreamerArchetypeId = "komatsu",
                Faction = StreamerFaction.Viridis,
                SpeciesFamily = FanSpeciesFamily.None,
                MorphVariant = FanMorphVariant.StreamerKomatsuMidori,
                BattleSpecies = FanMascotSpecies.KomatsuMidori,
                Stage = GrowthStage.Streamer,
                BaseTitle = "小松绿",
                IsLocked = true,
                Level = 3,
                Aptitude = 1.15f,
                OshiAffinity = 100,
                Personality = FanPersonality.ResearchNerd,
                BaseMaxHp = 108,
                BaseMaxSp = 34,
                BaseAttack = 18,
                BaseDefense = 13,
                BaseSpeed = 16,
                SupportTransferHpPct = 0.14f,
                SupportTransferDefPct = 0.10f,
                SupportGrantedSkill = BattleSkillCatalog.SupportViridisRegen,
                EquippedAccessory = new AccessorySlotData
                {
                    ItemId = "acc_komatsu_clip",
                    DisplayName = "荷包蛋发卡",
                    Description = "温室值班时佩戴的幸运饰品（HP+10 / 防+2）",
                    BonusHp = 10,
                    BonusDef = 2
                }
            };
            komatsu.CombatSkills.AddRange(new[]
            {
                BattleSkillCatalog.ViridisLeafSwipe,
                BattleSkillCatalog.PhotosynthesisWave,
                BattleSkillCatalog.SporeMatrix,
                BattleSkillCatalog.BotanicalBarrier
            });
            catalog.Add(komatsu);

            var sumire = new RosterCharacterEntry
            {
                InstanceUid = "streamer_sumire",
                Category = CharacterCategory.Streamer,
                StreamerArchetypeId = "sumire",
                Faction = StreamerFaction.Sumire,
                SpeciesFamily = FanSpeciesFamily.None,
                MorphVariant = FanMorphVariant.StreamerSumire,
                BattleSpecies = FanMascotSpecies.Sumire,
                Stage = GrowthStage.Streamer,
                BaseTitle = "枝堇",
                IsLocked = true,
                Level = 3,
                Aptitude = 1.15f,
                OshiAffinity = 100,
                Personality = FanPersonality.AbyssalCalm,
                BaseMaxHp = 94,
                BaseMaxSp = 32,
                BaseAttack = 23,
                BaseDefense = 10,
                BaseSpeed = 22,
                SupportTransferAtkPct = 0.14f,
                SupportTransferSpdPct = 0.10f,
                SupportGrantedSkill = BattleSkillCatalog.SupportSumireVeil,
                EquippedAccessory = new AccessorySlotData
                {
                    ItemId = "acc_sumire_ribbon",
                    DisplayName = "暮蓝蕾丝发带",
                    Description = "沾染洞穴微光的丝绒发带（攻+3 / 速+3）",
                    BonusAtk = 3,
                    BonusSpd = 3
                }
            };
            sumire.CombatSkills.AddRange(new[]
            {
                BattleSkillCatalog.SumireVinePierce,
                BattleSkillCatalog.AbyssalNocturne,
                BattleSkillCatalog.ShadowColumnPierce,
                BattleSkillCatalog.TwilightVeil
            });
            catalog.Add(sumire);

            // === 2. Cosmic Cat Fans (Chu2u Faction) ===
            var greenCat = MakeFan("fan_cat_green_01", "薄荷宇宙猫", StreamerFaction.Chu2u,
                FanSpeciesFamily.CosmicCat, FanMorphVariant.CosmicCatGreen, GrowthStage.Adult,
                level: 2, affinity: 28, FanPersonality.SlackOff,
                hp: 96, sp: 22, atk: 17, def: 14, spd: 11,
                supHpPct: 0.08f, supAtkPct: 0.04f,
                BattleSkillCatalog.MintGuardPose,
                new[] { BattleSkillCatalog.JellyHeadbutt, BattleSkillCatalog.MintGuardPose, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitJellyBuffer);
            catalog.Add(greenCat);

            var blueCat = MakeFan("fan_cat_blue_01", "天蓝宇宙猫", StreamerFaction.Chu2u,
                FanSpeciesFamily.CosmicCat, FanMorphVariant.CosmicCatBlue, GrowthStage.Adult,
                level: 2, affinity: 24, FanPersonality.GentleCare,
                hp: 80, sp: 32, atk: 18, def: 9, spd: 15,
                supHpPct: 0.06f, supAtkPct: 0.06f,
                BattleSkillCatalog.SupportVioletAmplify,
                new[] { BattleSkillCatalog.StarlightShot, BattleSkillCatalog.BlueLaserPierce, BattleSkillCatalog.BlueberryHeal },
                FanFusionCatalog.TraitOverclockAntenna);
            catalog.Add(blueCat);

            var yellowCat = MakeFan("fan_cat_yellow_01", "柠檬宇宙猫", StreamerFaction.Chu2u,
                FanSpeciesFamily.CosmicCat, FanMorphVariant.CosmicCatYellow, GrowthStage.Adult,
                level: 2, affinity: 22, FanPersonality.Electrowave,
                hp: 76, sp: 28, atk: 20, def: 8, spd: 22,
                supHpPct: 0.04f, supAtkPct: 0.10f,
                BattleSkillCatalog.SupportVioletAmplify,
                new[] { BattleSkillCatalog.StarlightShot, BattleSkillCatalog.LemonCrossBurst, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitGlowstickMaster);
            catalog.Add(yellowCat);

            var purpleSupportCat = MakeFan("fan_cat_purple_01", "薰衣草应援猫", StreamerFaction.Chu2u,
                FanSpeciesFamily.CosmicCat, FanMorphVariant.CosmicCatPurple, GrowthStage.Adult,
                level: 2, affinity: 40, FanPersonality.ZealousOshi,
                hp: 68, sp: 26, atk: 15, def: 9, spd: 14,
                supHpPct: 0.06f, supAtkPct: 0.12f,
                BattleSkillCatalog.SupportVioletAmplify,
                new[] { BattleSkillCatalog.StarlightShot, BattleSkillCatalog.BlueLaserPierce, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitSupportFrontCheer);
            catalog.Add(purpleSupportCat);

            var redSupportCat = MakeFan("fan_cat_red_01", "珊瑚打call猫", StreamerFaction.Chu2u,
                FanSpeciesFamily.CosmicCat, FanMorphVariant.CosmicCatRed, GrowthStage.Adult,
                level: 2, affinity: 28, FanPersonality.Electrowave,
                hp: 74, sp: 20, atk: 17, def: 11, spd: 12,
                supHpPct: 0.15f, supAtkPct: 0.06f,
                BattleSkillCatalog.SupportVioletAmplify,
                new[] { BattleSkillCatalog.JellyHeadbutt, BattleSkillCatalog.StarlightShot, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitSupportNightShift);
            catalog.Add(redSupportCat);

            var reservePurpleCat = MakeFan("fan_cat_purple_02", "夜猫弹幕猫", StreamerFaction.Chu2u,
                FanSpeciesFamily.CosmicCat, FanMorphVariant.CosmicCatPurple, GrowthStage.Adult,
                level: 2, affinity: 32, FanPersonality.ZealousOshi,
                hp: 66, sp: 26, atk: 16, def: 9, spd: 16,
                supHpPct: 0.05f, supAtkPct: 0.10f,
                BattleSkillCatalog.SupportVioletAmplify,
                new[] { BattleSkillCatalog.StarlightShot, BattleSkillCatalog.LemonCrossBurst, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitOverclockAntenna);
            catalog.Add(reservePurpleCat);

            // === 3. Chlorophyll Fans (Viridis / 小松绿 Faction) ===
            var chloroStd = MakeFan("fan_chloro_std_01", "嫩芽叶绿素", StreamerFaction.Viridis,
                FanSpeciesFamily.Chlorophyll, FanMorphVariant.ChlorophyllStandard, GrowthStage.Adult,
                level: 2, affinity: 26, FanPersonality.ResearchNerd,
                hp: 90, sp: 24, atk: 15, def: 13, spd: 12,
                supHpPct: 0.10f, supAtkPct: 0.05f,
                BattleSkillCatalog.SupportViridisRegen,
                new[] { BattleSkillCatalog.ChubbyPeck, BattleSkillCatalog.SproutGuardSong, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitJellyBuffer);
            catalog.Add(chloroStd);

            var chloroEmo = MakeFan("fan_chloro_emo_01", "忧郁叶绿素", StreamerFaction.Viridis,
                FanSpeciesFamily.Chlorophyll, FanMorphVariant.ChlorophyllEmoDark, GrowthStage.Adult,
                level: 3, affinity: 34, FanPersonality.SlackOff,
                hp: 92, sp: 24, atk: 18, def: 13, spd: 11,
                supHpPct: 0.08f, supAtkPct: 0.08f,
                BattleSkillCatalog.SupportViridisRegen,
                new[] { BattleSkillCatalog.ChubbyPeck, BattleSkillCatalog.SporeMatrix, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitSupportNightShift);
            catalog.Add(chloroEmo);

            var chloroGold = MakeFan("fan_chloro_gold_01", "黄金芽叶绿素", StreamerFaction.Viridis,
                FanSpeciesFamily.Chlorophyll, FanMorphVariant.ChlorophyllGoldenSprout, GrowthStage.SpecialVariant,
                level: 3, affinity: 44, FanPersonality.ZealousOshi,
                hp: 98, sp: 28, atk: 18, def: 14, spd: 14,
                supHpPct: 0.12f, supAtkPct: 0.10f,
                BattleSkillCatalog.SupportViridisRegen,
                new[] { BattleSkillCatalog.ChubbyPeck, BattleSkillCatalog.PhotosynthesisWave, BattleSkillCatalog.SproutGuardSong },
                FanFusionCatalog.TraitSupportFrontCheer);
            chloroGold.IsLocked = true; // Locked starter showcase so user can also test lock guard & unlock!
            catalog.Add(chloroGold);

            // === 4. Pink Axolotl Fans (Sumire / 枝堇 Faction) ===
            var axoBabySakura = MakeFan("fan_axo_baby_sakura_01", "樱粉幼体小粉螈", StreamerFaction.Sumire,
                FanSpeciesFamily.PinkAxolotl, FanMorphVariant.PinkAxolotlBabySakura, GrowthStage.Baby,
                level: 2, affinity: 30, FanPersonality.GentleCare,
                hp: 76, sp: 28, atk: 15, def: 10, spd: 16,
                supHpPct: 0.08f, supAtkPct: 0.06f,
                BattleSkillCatalog.SupportSumireVeil,
                new[] { BattleSkillCatalog.AxolotlBubbleShot, BattleSkillCatalog.GillRippleHeal, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitOverclockAntenna);
            catalog.Add(axoBabySakura);

            var axoAdultLav = MakeFan("fan_axo_adult_lav_01", "星渊成体小粉螈", StreamerFaction.Sumire,
                FanSpeciesFamily.PinkAxolotl, FanMorphVariant.PinkAxolotlAdultLavender, GrowthStage.Adult,
                level: 3, affinity: 38, FanPersonality.AbyssalCalm,
                hp: 86, sp: 30, atk: 18, def: 11, spd: 18,
                supHpPct: 0.08f, supAtkPct: 0.10f,
                BattleSkillCatalog.SupportSumireVeil,
                new[] { BattleSkillCatalog.AxolotlBubbleShot, BattleSkillCatalog.AbyssalNocturne, BattleSkillCatalog.GillRippleHeal },
                FanFusionCatalog.TraitSupportFrontCheer);
            catalog.Add(axoAdultLav);

            var axoInkNight = MakeFan("fan_axo_adult_ink_01", "墨夜小粉螈", StreamerFaction.Sumire,
                FanSpeciesFamily.PinkAxolotl, FanMorphVariant.PinkAxolotlAdultInkNight, GrowthStage.Adult,
                level: 3, affinity: 32, FanPersonality.AbyssalCalm,
                hp: 82, sp: 28, atk: 19, def: 10, spd: 20,
                supHpPct: 0.05f, supAtkPct: 0.12f,
                BattleSkillCatalog.SupportSumireVeil,
                new[] { BattleSkillCatalog.AxolotlBubbleShot, BattleSkillCatalog.ShadowColumnPierce, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitGlowstickMaster);
            catalog.Add(axoInkNight);

            var axoEgg = MakeFan("fan_axo_egg_01", "破壳蛋宝小粉螈", StreamerFaction.Sumire,
                FanSpeciesFamily.PinkAxolotl, FanMorphVariant.PinkAxolotlHatchEggSakura, GrowthStage.Baby,
                level: 1, affinity: 18, FanPersonality.SlackOff,
                hp: 70, sp: 22, atk: 13, def: 12, spd: 12,
                supHpPct: 0.10f, supAtkPct: 0.04f,
                BattleSkillCatalog.SupportSumireVeil,
                new[] { BattleSkillCatalog.AxolotlBubbleShot, BattleSkillCatalog.GuardAction },
                FanFusionCatalog.TraitJellyBuffer);
            catalog.Add(axoEgg);

            // === 3. Starter 4+4 Assignment (Pair 0..3) ===
            activeSlots = new[] { chu2u, greenCat, blueCat, yellowCat };
            activeRows = new[] { BattleRowKind.Front, BattleRowKind.Front, BattleRowKind.Back, BattleRowKind.Back };
            supportSlots = new[] { purpleSupportCat, redSupportCat, chloroStd, axoBabySakura };

            return catalog;
        }

        private static RosterCharacterEntry MakeFan(
            string uid, string title, StreamerFaction faction,
            FanSpeciesFamily family, FanMorphVariant variant, GrowthStage stage,
            int level, int affinity, FanPersonality personality,
            int hp, int sp, int atk, int def, int spd,
            float supHpPct, float supAtkPct,
            BattleSkillData supportSkill,
            BattleSkillData[] combatSkills,
            FanTraitData trait)
        {
            var entry = new RosterCharacterEntry
            {
                InstanceUid = uid,
                Category = CharacterCategory.Fan,
                StreamerArchetypeId = string.Empty,
                Faction = faction,
                SpeciesFamily = family,
                MorphVariant = variant,
                BattleSpecies = FanMorphHelper.VariantToBattleSpecies(variant),
                Stage = stage,
                BaseTitle = title,
                Level = level,
                Aptitude = 1.0f,
                OshiAffinity = affinity,
                Personality = personality,
                BaseMaxHp = hp,
                BaseMaxSp = sp,
                BaseAttack = atk,
                BaseDefense = def,
                BaseSpeed = spd,
                SupportTransferHpPct = supHpPct,
                SupportTransferAtkPct = supAtkPct,
                SupportGrantedSkill = supportSkill
            };
            if (combatSkills != null) entry.CombatSkills.AddRange(combatSkills);
            if (trait != null) entry.Traits.Add(trait);
            return entry;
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
