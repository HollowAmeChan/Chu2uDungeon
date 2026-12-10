using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    public class FanFusionPreview
    {
        public RosterCharacterEntry ParentA;
        public RosterCharacterEntry ParentB;
        public string RecipeId;
        public string RecipeTitle;
        public string ResultingBaseTitle;
        public FanSpeciesFamily ResultingFamily;
        public FanMorphVariant ResultingVariant;
        public GrowthStage ResultingStage;
        public StreamerFaction ResultingFaction;
        public StreamerFaction? ResultingSecondaryFaction;
        public FanPersonality ResultingPersonality;
        public int ResultingLevel;
        public float ResultingAptitude;
        public int ResultingAffinity;
        public int ResultingHp;
        public int ResultingSp;
        public int ResultingAtk;
        public int ResultingDef;
        public int ResultingSpd;
        public readonly List<FanFusionTag> GeneratedTags = new List<FanFusionTag>();
        public readonly List<FanTraitData> InheritedTraits = new List<FanTraitData>();
        public readonly List<BattleSkillData> InheritedSkills = new List<BattleSkillData>();
        public BattleSkillData ResultingSupportSkill;
        public EffectiveStatsSnapshot PredictedStats;
    }

    /// <summary>
    /// Fan Fusion & Reincarnation Engine + Meme Pair Tag Recipe Catalog.
    /// Produces named Hybrid / Special Variant fans with real passive gameplay bonuses and humorous tags.
    /// </summary>
    public static class FanFusionCatalog
    {
        // --- Cross-Species & High-Tier Meme Pair Tags ---
        public static readonly FanFusionTag TagPhotosyntheticWave = new FanFusionTag
        {
            Id = "tag_photo_wave",
            DisplayName = "光合电波体",
            EffectSummary = "电波技伤害 +10% · 每回合回复 2 SP",
            FlavorQuote = "「白天晒太阳光合作用，晚上帮羽啾调天线信号！」",
            SignalAttackPct = 0.10f,
            PerTurnSpRegen = 2
        };

        public static readonly FanFusionTag TagSlackingScientistCat = new FanFusionTag
        {
            Id = "tag_slack_lab_cat",
            DisplayName = "摸鱼科研猫",
            EffectSummary = "速度 +8% · 助战转嫁率 +4%",
            FlavorQuote = "「一边在实验室偷喝营养液，一边在弹幕刷摸鱼表情包。」",
            SpeedPct = 0.08f,
            SupportTransferBonusPct = 0.04f
        };

        public static readonly FanFusionTag TagStardustAbyssAxolotl = new FanFusionTag
        {
            Id = "tag_stardust_abyss",
            DisplayName = "星尘深渊螈",
            EffectSummary = "防御 +14% · 最大生命 +12%",
            FlavorQuote = "「能把宇宙电波吸进粉色外鳃里缓冲成 QQ 弹保护罩。」",
            DefensePct = 0.14f,
            MaxHpPct = 0.12f
        };

        public static readonly FanFusionTag TagJellyCuddleBuddy = new FanFusionTag
        {
            Id = "tag_jelly_cuddle",
            DisplayName = "果冻贴贴怪",
            EffectSummary = "应援倍率 +20% · 助战转嫁率 +4%",
            FlavorQuote = "「外星果冻与深海两栖类的终极软萌贴贴！」",
            OshiResonanceBonusPct = 0.20f,
            SupportTransferBonusPct = 0.04f
        };

        public static readonly FanFusionTag TagWetlandMossAxolotl = new FanFusionTag
        {
            Id = "tag_wetland_moss",
            DisplayName = "湿地苔藓螈",
            EffectSummary = "最大生命 +15% · 每回合缓回 5% HP",
            FlavorQuote = "「头上长着嫩芽，背上盖着水草，在温室泥塘里能睡到下个版本。」",
            MaxHpPct = 0.15f,
            PerTurnHpRegenPct = 0.05f
        };

        public static readonly FanFusionTag TagDoubleGloomStack = new FanFusionTag
        {
            Id = "tag_double_gloom",
            DisplayName = "阴郁双倍叠加",
            EffectSummary = "攻击 +14% · 助战转嫁率 +5%",
            FlavorQuote = "「小松绿的科研焦虑 × 枝堇的深渊低气压 = 社恐爆发威力翻倍！」",
            AttackPct = 0.14f,
            SupportTransferBonusPct = 0.05f
        };

        public static readonly FanFusionTag TagPurebloodOshiKing = new FanFusionTag
        {
            Id = "tag_pureblood_oshi",
            DisplayName = "纯血应援王",
            EffectSummary = "同推应援倍率 +35% · 速度 +8%",
            FlavorQuote = "「五色荧光棒同频挥舞，外星直播间人气榜直接断层第一！」",
            OshiResonanceBonusPct = 0.35f,
            SpeedPct = 0.08f
        };

        public static readonly FanFusionTag TagDanmakuResonator = new FanFusionTag
        {
            Id = "tag_danmaku_resonator",
            DisplayName = "弹幕共振炉",
            EffectSummary = "攻击 +10% · 速度 +10%",
            FlavorQuote = "「每一条弹幕都是实打实的电波冲击波！」",
            AttackPct = 0.10f,
            SpeedPct = 0.10f
        };

        public static readonly FanFusionTag TagGreenhouseOverlord = new FanFusionTag
        {
            Id = "tag_greenhouse_lord",
            DisplayName = "温室霸主肥鸡",
            EffectSummary = "防御 +18% · 同推应援 +35%",
            FlavorQuote = "「兼具阴郁黑化与黄金芽资质，温室里最肥最能抗的那一只！」",
            DefensePct = 0.18f,
            OshiResonanceBonusPct = 0.35f
        };

        public static readonly FanFusionTag TagAbyssNeonAxolotl = new FanFusionTag
        {
            Id = "tag_abyss_neon",
            DisplayName = "深渊霓虹螈",
            EffectSummary = "速度 +16% · 同推应援 +35%",
            FlavorQuote = "「从蛋壳一路熬夜进化成夜行态，枝堇最信赖的深渊搭档！」",
            SpeedPct = 0.16f,
            OshiResonanceBonusPct = 0.35f
        };

        public static readonly FanFusionTag TagOshiCeiling = new FanFusionTag
        {
            Id = "tag_oshi_ceiling",
            DisplayName = "单推天花板",
            EffectSummary = "同推应援 +28% · 助战转嫁 +5%",
            FlavorQuote = "「哪怕变成同一只粉丝也要叠在一起发弹幕应援！」",
            OshiResonanceBonusPct = 0.28f,
            SupportTransferBonusPct = 0.05f
        };

        public static readonly FanFusionTag TagCrossCollabDd = new FanFusionTag
        {
            Id = "tag_cross_dd",
            DisplayName = "跨推联名粉",
            EffectSummary = "攻击 +8% · 助战全维转嫁 +4%",
            FlavorQuote = "「谁说只能单推一个？全都要才是同人战队的浪漫！」",
            AttackPct = 0.08f,
            SupportTransferBonusPct = 0.04f
        };

        // --- Trait Pool ---
        public static readonly FanTraitData TraitGlowstickMaster = new FanTraitData
        {
            Id = "tr_glowstick_master",
            DisplayName = "荧光棒连打",
            Description = "攻击 +8%",
            Kind = FanTraitKind.ActiveCombat,
            AttackBonusPct = 0.08f
        };

        public static readonly FanTraitData TraitJellyBuffer = new FanTraitData
        {
            Id = "tr_jelly_buffer",
            DisplayName = "Q弹果冻躯",
            Description = "最大HP +12% · 防御 +6%",
            Kind = FanTraitKind.ActiveCombat,
            MaxHpBonusPct = 0.12f,
            DefenseBonusPct = 0.06f
        };

        public static readonly FanTraitData TraitOverclockAntenna = new FanTraitData
        {
            Id = "tr_overclock_antenna",
            DisplayName = "超频呆毛天线",
            Description = "速度 +10%",
            Kind = FanTraitKind.ActiveCombat,
            SpeedBonusPct = 0.10f
        };

        public static readonly FanTraitData TraitSupportFrontCheer = new FanTraitData
        {
            Id = "tr_sup_front_cheer",
            DisplayName = "前排猛打call",
            Description = "助战全维转嫁率 +6%",
            Kind = FanTraitKind.SupportCovenant,
            SupportTransferBonusPct = 0.06f
        };

        public static readonly FanTraitData TraitSupportNightShift = new FanTraitData
        {
            Id = "tr_sup_night_shift",
            DisplayName = "通宵守播间",
            Description = "助战转嫁 +5% · 防御 +8%",
            Kind = FanTraitKind.SupportCovenant,
            SupportTransferBonusPct = 0.05f,
            DefenseBonusPct = 0.08f
        };

        public static bool CanFuse(
            RosterCharacterEntry a,
            RosterCharacterEntry b,
            bool isSafeFloor,
            bool isInBattle,
            Func<string, bool> isDeployedPredicate,
            out string reason)
        {
            if (isInBattle)
            {
                reason = "战斗中无法进行融合！";
                return false;
            }
            if (!isSafeFloor)
            {
                reason = "迷宫锁定期间禁止融合，请返回安全楼层再试。";
                return false;
            }
            if (a == null || b == null)
            {
                reason = "请选择两只不同的粉丝作为融合素材。";
                return false;
            }
            if (a.InstanceUid == b.InstanceUid)
            {
                reason = "无法将同一只角色与自身融合！";
                return false;
            }
            if (a.Category == CharacterCategory.Streamer || b.Category == CharacterCategory.Streamer)
            {
                reason = "唯一主播不可作为融合素材！";
                return false;
            }
            if (a.IsLocked || b.IsLocked)
            {
                string lockedName = a.IsLocked ? a.DisplayName : b.DisplayName;
                reason = $"[{lockedName}] 已开启加锁保护，请先解锁后再融合。";
                return false;
            }
            if (isDeployedPredicate != null && (isDeployedPredicate(a.InstanceUid) || isDeployedPredicate(b.InstanceUid)))
            {
                string depName = isDeployedPredicate(a.InstanceUid) ? a.DisplayName : b.DisplayName;
                reason = $"[{depName}] 当前正在 4+4 出战位或助战位中，请先卸下后再融合。";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public static FanFusionPreview PreviewFusion(RosterCharacterEntry a, RosterCharacterEntry b)
        {
            if (a == null || b == null) return null;

            var preview = new FanFusionPreview
            {
                ParentA = a,
                ParentB = b,
                ResultingLevel = Math.Max(1, (a.Level + b.Level) / 2 + 1),
                ResultingAptitude = Math.Clamp(Math.Max(a.Aptitude, b.Aptitude) + 0.08f, 0.95f, 1.80f),
                ResultingAffinity = Math.Clamp(Math.Max(a.OshiAffinity, b.OshiAffinity) + 12, 0, 100),
                ResultingPersonality = a.OshiAffinity >= b.OshiAffinity ? a.Personality : b.Personality
            };

            ResolveRecipeOutcome(a, b, preview);

            // Stat inheritance: 62% higher parent + 48% average (rewarding strong parents!)
            preview.ResultingHp  = Math.Max(65, (int)Math.Round(Math.Max(a.BaseMaxHp, b.BaseMaxHp) * 0.62f + (a.BaseMaxHp + b.BaseMaxHp) * 0.24f));
            preview.ResultingSp  = Math.Max(18, (int)Math.Round(Math.Max(a.BaseMaxSp, b.BaseMaxSp) * 0.62f + (a.BaseMaxSp + b.BaseMaxSp) * 0.24f));
            preview.ResultingAtk = Math.Max(12, (int)Math.Round(Math.Max(a.BaseAttack, b.BaseAttack) * 0.62f + (a.BaseAttack + b.BaseAttack) * 0.24f));
            preview.ResultingDef = Math.Max(8,  (int)Math.Round(Math.Max(a.BaseDefense, b.BaseDefense) * 0.62f + (a.BaseDefense + b.BaseDefense) * 0.24f));
            preview.ResultingSpd = Math.Max(8,  (int)Math.Round(Math.Max(a.BaseSpeed, b.BaseSpeed) * 0.62f + (a.BaseSpeed + b.BaseSpeed) * 0.24f));

            // Inherit unique traits (up to 3)
            void CollectTraits(List<FanTraitData> src)
            {
                for (int i = 0; i < src.Count && preview.InheritedTraits.Count < 3; i++)
                {
                    if (src[i] == null) continue;
                    bool exists = preview.InheritedTraits.Exists(t => t.Id == src[i].Id);
                    if (!exists) preview.InheritedTraits.Add(src[i]);
                }
            }
            CollectTraits(a.Traits);
            CollectTraits(b.Traits);

            // Inherit best combat skills (up to 4)
            void CollectSkills(List<BattleSkillData> src)
            {
                for (int i = 0; i < src.Count && preview.InheritedSkills.Count < 4; i++)
                {
                    if (src[i] != null && !preview.InheritedSkills.Contains(src[i]))
                    {
                        preview.InheritedSkills.Add(src[i]);
                    }
                }
            }
            CollectSkills(a.CombatSkills);
            CollectSkills(b.CombatSkills);

            preview.ResultingSupportSkill = a.SupportGrantedSkill ?? b.SupportGrantedSkill ?? BattleSkillCatalog.SupportVioletAmplify;

            // Inherit up to 1 existing tag after newly generated tags (cap 3 total)
            void TryCarryTag(List<FanFusionTag> tags)
            {
                for (int i = 0; i < tags.Count && preview.GeneratedTags.Count < 3; i++)
                {
                    if (tags[i] == null) continue;
                    if (!preview.GeneratedTags.Exists(t => t.Id == tags[i].Id))
                        preview.GeneratedTags.Add(tags[i].Clone());
                }
            }
            TryCarryTag(a.FusionTags);
            TryCarryTag(b.FusionTags);

            // Compute predicted live stats snapshot via temporary entry
            var temp = BuildEntryFromPreview(preview, "preview_tmp");
            preview.PredictedStats = temp.ComputeEffectiveStats();
            return preview;
        }

        public static RosterCharacterEntry ExecuteFusion(RosterCharacterEntry a, RosterCharacterEntry b, int sequenceSeed)
        {
            var preview = PreviewFusion(a, b);
            if (preview == null) return null;
            return BuildEntryFromPreview(preview, $"fan_fused_{sequenceSeed}");
        }

        public static bool CanReincarnate(RosterCharacterEntry target, bool isSafeFloor, bool isInBattle, out string reason)
        {
            if (isInBattle)
            {
                reason = "战斗中无法进行转生！";
                return false;
            }
            if (!isSafeFloor)
            {
                reason = "仅安全楼层可进行转生！";
                return false;
            }
            if (target == null || target.Category != CharacterCategory.Fan)
            {
                reason = "只有粉丝可以进行转生！";
                return false;
            }
            if (target.IsLocked)
            {
                reason = $"[{target.DisplayName}] 已加锁，请先解锁再执行转生。";
                return false;
            }
            reason = string.Empty;
            return true;
        }

        public static string ExecuteReincarnation(RosterCharacterEntry target)
        {
            if (target == null) return string.Empty;
            target.ReincarnationCount++;
            target.Aptitude = Math.Clamp(target.Aptitude + 0.12f, 0.95f, 1.80f);
            target.Level = 1;
            target.TotalExp = 0;

            if (target.Stage == GrowthStage.Baby)
            {
                target.Stage = GrowthStage.Adult;
                if (target.MorphVariant == FanMorphVariant.PinkAxolotlHatchEggSakura ||
                    target.MorphVariant == FanMorphVariant.PinkAxolotlBabySakura)
                {
                    target.MorphVariant = FanMorphVariant.PinkAxolotlAdultSakura;
                    target.BaseTitle = "樱粉成体小粉螈";
                }
                else if (target.MorphVariant == FanMorphVariant.PinkAxolotlBabyLavender)
                {
                    target.MorphVariant = FanMorphVariant.PinkAxolotlAdultLavender;
                    target.BaseTitle = "星渊成体小粉螈";
                }
            }

            return $"[{target.DisplayName}] 完成第 {target.ReincarnationCount} 次转生！资质提升至 {target.Aptitude:0.00}×，已重塑 Lv.1 成长上限！";
        }

        private static RosterCharacterEntry BuildEntryFromPreview(FanFusionPreview p, string uid)
        {
            var entry = new RosterCharacterEntry
            {
                InstanceUid = uid,
                Category = CharacterCategory.Fan,
                StreamerArchetypeId = string.Empty,
                Faction = p.ResultingFaction,
                SecondaryFaction = p.ResultingSecondaryFaction,
                SpeciesFamily = p.ResultingFamily,
                MorphVariant = p.ResultingVariant,
                BattleSpecies = FanMorphHelper.VariantToBattleSpecies(p.ResultingVariant),
                Stage = p.ResultingStage,
                BaseTitle = p.ResultingBaseTitle,
                Level = p.ResultingLevel,
                TotalExp = 0,
                Aptitude = p.ResultingAptitude,
                ReincarnationCount = Math.Max(p.ParentA.ReincarnationCount, p.ParentB.ReincarnationCount),
                OshiAffinity = p.ResultingAffinity,
                Personality = p.ResultingPersonality,
                BaseMaxHp = p.ResultingHp,
                BaseMaxSp = p.ResultingSp,
                BaseAttack = p.ResultingAtk,
                BaseDefense = p.ResultingDef,
                BaseSpeed = p.ResultingSpd,
                SupportTransferHpPct = Math.Max(p.ParentA.SupportTransferHpPct, p.ParentB.SupportTransferHpPct) + 0.02f,
                SupportTransferAtkPct = Math.Max(p.ParentA.SupportTransferAtkPct, p.ParentB.SupportTransferAtkPct) + 0.02f,
                SupportTransferDefPct = Math.Max(p.ParentA.SupportTransferDefPct, p.ParentB.SupportTransferDefPct) + 0.01f,
                SupportTransferSpdPct = Math.Max(p.ParentA.SupportTransferSpdPct, p.ParentB.SupportTransferSpdPct) + 0.01f,
                SupportGrantedSkill = p.ResultingSupportSkill
            };

            entry.CombatSkills.AddRange(p.InheritedSkills);
            entry.Traits.AddRange(p.InheritedTraits);
            entry.FusionTags.AddRange(p.GeneratedTags);
            return entry;
        }

        private static void ResolveRecipeOutcome(RosterCharacterEntry a, RosterCharacterEntry b, FanFusionPreview p)
        {
            FanSpeciesFamily fa = a.SpeciesFamily;
            FanSpeciesFamily fb = b.SpeciesFamily;

            bool hasCat = fa == FanSpeciesFamily.CosmicCat || fb == FanSpeciesFamily.CosmicCat;
            bool hasChloro = fa == FanSpeciesFamily.Chlorophyll || fb == FanSpeciesFamily.Chlorophyll;
            bool hasAxolotl = fa == FanSpeciesFamily.PinkAxolotl || fb == FanSpeciesFamily.PinkAxolotl;

            // 1. CosmicCat x Chlorophyll
            if (hasCat && hasChloro)
            {
                p.RecipeId = "recipe_cat_x_chloro";
                p.RecipeTitle = "异星电波 × 植物科研";
                p.ResultingFamily = FanSpeciesFamily.HybridChimera;
                p.ResultingStage = GrowthStage.SpecialVariant;
                bool catPrimary = fa == FanSpeciesFamily.CosmicCat;
                p.ResultingVariant = catPrimary ? FanMorphVariant.CosmicCatGhostWave : FanMorphVariant.ChlorophyllGoldenSprout;
                p.ResultingBaseTitle = catPrimary ? "绿藻电波猫" : "星尘光敏肥鸡";
                p.ResultingFaction = catPrimary ? StreamerFaction.Chu2u : StreamerFaction.Viridis;
                p.ResultingSecondaryFaction = catPrimary ? StreamerFaction.Viridis : StreamerFaction.Chu2u;
                p.GeneratedTags.Add(TagPhotosyntheticWave.Clone());
                p.GeneratedTags.Add(TagSlackingScientistCat.Clone());
                return;
            }

            // 2. CosmicCat x PinkAxolotl
            if (hasCat && hasAxolotl)
            {
                p.RecipeId = "recipe_cat_x_axolotl";
                p.RecipeTitle = "宇宙果冻 × 深渊霓虹";
                p.ResultingFamily = FanSpeciesFamily.HybridChimera;
                p.ResultingStage = GrowthStage.SpecialVariant;
                bool axolotlPrimary = fa == FanSpeciesFamily.PinkAxolotl;
                p.ResultingVariant = axolotlPrimary ? FanMorphVariant.PinkAxolotlAdultLavender : FanMorphVariant.CosmicCatGhostWave;
                p.ResultingBaseTitle = "星渊果冻螈";
                p.ResultingFaction = axolotlPrimary ? StreamerFaction.Sumire : StreamerFaction.Chu2u;
                p.ResultingSecondaryFaction = axolotlPrimary ? StreamerFaction.Chu2u : StreamerFaction.Sumire;
                p.GeneratedTags.Add(TagStardustAbyssAxolotl.Clone());
                p.GeneratedTags.Add(TagJellyCuddleBuddy.Clone());
                return;
            }

            // 3. Chlorophyll x PinkAxolotl
            if (hasChloro && hasAxolotl)
            {
                p.RecipeId = "recipe_chloro_x_axolotl";
                p.RecipeTitle = "温室苔藓 × 社恐深渊";
                p.ResultingFamily = FanSpeciesFamily.HybridChimera;
                p.ResultingStage = GrowthStage.SpecialVariant;
                bool chloroPrimary = fa == FanSpeciesFamily.Chlorophyll;
                p.ResultingVariant = chloroPrimary ? FanMorphVariant.ChlorophyllMossBoss : FanMorphVariant.PinkAxolotlAdultCherryBoss;
                p.ResultingBaseTitle = "苔藓睡睡螈";
                p.ResultingFaction = chloroPrimary ? StreamerFaction.Viridis : StreamerFaction.Sumire;
                p.ResultingSecondaryFaction = chloroPrimary ? StreamerFaction.Sumire : StreamerFaction.Viridis;
                p.GeneratedTags.Add(TagWetlandMossAxolotl.Clone());
                p.GeneratedTags.Add(TagDoubleGloomStack.Clone());
                return;
            }

            // 4. Same-Species High-Tier Variants
            if (fa == FanSpeciesFamily.CosmicCat && fb == FanSpeciesFamily.CosmicCat)
            {
                p.RecipeId = "recipe_cat_pureblood";
                p.RecipeTitle = "宇宙猫同频共振";
                p.ResultingFamily = FanSpeciesFamily.CosmicCat;
                p.ResultingFaction = StreamerFaction.Chu2u;
                bool crossColorOrGhost = a.MorphVariant != b.MorphVariant
                    || a.MorphVariant == FanMorphVariant.CosmicCatGhostWave
                    || b.MorphVariant == FanMorphVariant.CosmicCatGhostWave;

                if (crossColorOrGhost)
                {
                    p.ResultingStage = GrowthStage.SpecialVariant;
                    p.ResultingVariant = FanMorphVariant.CosmicCatGhostWave;
                    p.ResultingBaseTitle = "星尘幻波猫";
                    p.GeneratedTags.Add(TagPurebloodOshiKing.Clone());
                    p.GeneratedTags.Add(TagDanmakuResonator.Clone());
                }
                else
                {
                    p.ResultingStage = GrowthStage.Adult;
                    p.ResultingVariant = a.MorphVariant;
                    p.ResultingBaseTitle = $"{a.BaseTitle}·高纯体";
                    p.GeneratedTags.Add(TagOshiCeiling.Clone());
                }
                return;
            }

            if (fa == FanSpeciesFamily.Chlorophyll && fb == FanSpeciesFamily.Chlorophyll)
            {
                p.RecipeId = "recipe_chloro_pureblood";
                p.RecipeTitle = "叶绿素生物培养";
                p.ResultingFamily = FanSpeciesFamily.Chlorophyll;
                p.ResultingFaction = StreamerFaction.Viridis;
                bool hasHigh = a.MorphVariant != b.MorphVariant
                    || a.MorphVariant == FanMorphVariant.ChlorophyllGoldenSprout
                    || b.MorphVariant == FanMorphVariant.ChlorophyllGoldenSprout;
                p.ResultingStage = hasHigh ? GrowthStage.SpecialVariant : GrowthStage.Adult;
                p.ResultingVariant = (a.MorphVariant == FanMorphVariant.ChlorophyllEmoDark || b.MorphVariant == FanMorphVariant.ChlorophyllEmoDark)
                    ? FanMorphVariant.ChlorophyllMossBoss
                    : FanMorphVariant.ChlorophyllGoldenSprout;
                p.ResultingBaseTitle = p.ResultingVariant == FanMorphVariant.ChlorophyllMossBoss ? "苔藓领主肥鸡" : "黄金圣芽肥鸡";
                p.GeneratedTags.Add(TagGreenhouseOverlord.Clone());
                return;
            }

            if (fa == FanSpeciesFamily.PinkAxolotl && fb == FanSpeciesFamily.PinkAxolotl)
            {
                p.RecipeId = "recipe_axolotl_pureblood";
                p.RecipeTitle = "深渊粉螈蜕变";
                p.ResultingFamily = FanSpeciesFamily.PinkAxolotl;
                p.ResultingFaction = StreamerFaction.Sumire;
                bool highTier = a.MorphVariant != b.MorphVariant
                    || a.Stage == GrowthStage.Adult
                    || b.Stage == GrowthStage.Adult;
                p.ResultingStage = highTier ? GrowthStage.SpecialVariant : GrowthStage.Adult;
                bool hasInk = a.MorphVariant == FanMorphVariant.PinkAxolotlAdultInkNight || b.MorphVariant == FanMorphVariant.PinkAxolotlAdultInkNight;
                p.ResultingVariant = hasInk ? FanMorphVariant.PinkAxolotlAdultInkNight : FanMorphVariant.PinkAxolotlAdultCherryBoss;
                p.ResultingBaseTitle = hasInk ? "墨夜深渊螈" : "绯樱深渊螈";
                p.GeneratedTags.Add(TagAbyssNeonAxolotl.Clone());
                return;
            }

            // 5. General Hybrid Chimera secondary fusion fallback
            p.RecipeId = "recipe_hybrid_collab";
            p.RecipeTitle = "跨界应援二次融合";
            p.ResultingFamily = FanSpeciesFamily.HybridChimera;
            p.ResultingStage = GrowthStage.SpecialVariant;
            p.ResultingVariant = a.MorphVariant;
            p.ResultingBaseTitle = $"{a.BaseTitle}·联名态";
            p.ResultingFaction = a.Faction;
            p.ResultingSecondaryFaction = b.Faction != a.Faction ? b.Faction : b.SecondaryFaction;
            p.GeneratedTags.Add(TagCrossCollabDd.Clone());
        }
    }
}
