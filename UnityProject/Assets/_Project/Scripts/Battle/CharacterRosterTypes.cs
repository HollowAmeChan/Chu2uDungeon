using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    public enum CharacterCategory
    {
        Streamer = 0, // Unique named protagonist (1 copy in library & max 1 in 8-slot squad)
        Fan = 1       // Multi-instance collectible/breedable mascot fans
    }

    public enum StreamerFaction
    {
        Chu2u = 0,
        Viridis = 1,
        Sumire = 2,
        Hybrid = 3
    }

    public enum FanSpeciesFamily
    {
        None = 0,
        CosmicCat = 1,
        Chlorophyll = 2,
        PinkAxolotl = 3,
        HybridChimera = 4
    }

    public enum GrowthStage
    {
        Streamer = 0,
        Baby = 1,
        Adult = 2,
        SpecialVariant = 3
    }

    public enum FanMorphVariant
    {
        StreamerChu2u = 0,
        StreamerKomatsuMidori = 1,
        StreamerSumire = 2,

        CosmicCatGreen = 10,
        CosmicCatBlue = 11,
        CosmicCatPurple = 12,
        CosmicCatRed = 13,
        CosmicCatYellow = 14,
        CosmicCatGhostWave = 15,

        ChlorophyllStandard = 20,
        ChlorophyllEmoDark = 21,
        ChlorophyllGoldenSprout = 22,
        ChlorophyllMossBoss = 23,

        PinkAxolotlHatchEggSakura = 30,
        PinkAxolotlBabySakura = 31,
        PinkAxolotlBabyLavender = 32,
        PinkAxolotlAdultSakura = 33,
        PinkAxolotlAdultLavender = 34,
        PinkAxolotlAdultInkNight = 35,
        PinkAxolotlAdultCherryBoss = 36
    }

    public enum FanPersonality
    {
        Electrowave = 0,
        SlackOff = 1,
        ZealousOshi = 2,
        GentleCare = 3,
        AbyssalCalm = 4,
        ResearchNerd = 5
    }

    public enum FanTraitKind
    {
        ActiveCombat = 0,
        SupportCovenant = 1
    }

    [Serializable]
    public class FanTraitData
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public FanTraitKind Kind;
        public float AttackBonusPct;
        public float DefenseBonusPct;
        public float MaxHpBonusPct;
        public float SpeedBonusPct;
        public float SupportTransferBonusPct;
    }

    [Serializable]
    public class FanFusionTag
    {
        public string Id;
        public string DisplayName;
        public string EffectSummary;
        public string FlavorQuote;
        public float AttackPct;
        public float SignalAttackPct;
        public float DefensePct;
        public float MaxHpPct;
        public float SpeedPct;
        public int PerTurnSpRegen;
        public float PerTurnHpRegenPct;
        public float SupportTransferBonusPct;
        public float OshiResonanceBonusPct;

        public FanFusionTag Clone()
        {
            return new FanFusionTag
            {
                Id = Id,
                DisplayName = DisplayName,
                EffectSummary = EffectSummary,
                FlavorQuote = FlavorQuote,
                AttackPct = AttackPct,
                SignalAttackPct = SignalAttackPct,
                DefensePct = DefensePct,
                MaxHpPct = MaxHpPct,
                SpeedPct = SpeedPct,
                PerTurnSpRegen = PerTurnSpRegen,
                PerTurnHpRegenPct = PerTurnHpRegenPct,
                SupportTransferBonusPct = SupportTransferBonusPct,
                OshiResonanceBonusPct = OshiResonanceBonusPct
            };
        }
    }

    [Serializable]
    public class AccessorySlotData
    {
        public string ItemId;
        public string DisplayName;
        public string Description;
        public int BonusHp;
        public int BonusAtk;
        public int BonusDef;
        public int BonusSpd;

        public AccessorySlotData Clone()
        {
            return new AccessorySlotData
            {
                ItemId = ItemId,
                DisplayName = DisplayName,
                Description = Description,
                BonusHp = BonusHp,
                BonusAtk = BonusAtk,
                BonusDef = BonusDef,
                BonusSpd = BonusSpd
            };
        }
    }

    public struct EffectiveStatsSnapshot
    {
        public int MaxHp;
        public int MaxSp;
        public int Attack;
        public int Defense;
        public int Speed;
        public float SupportTransferBonusPct;
        public float OshiResonanceBonusPct;
        public int PerTurnSpRegen;
        public float PerTurnHpRegenPct;
        public float SignalAttackBonusPct;
        public float PhysicalAttackBonusPct;

        public int PowerRating => MaxHp / 3 + MaxSp + Attack * 4 + Defense * 3 + Speed * 3;
    }

    /// <summary>
    /// Unified pure-C# character/fan record in the global roster library.
    /// Separates unique Streamers from multi-instance Fans with growth stages, traits, fusion tags, and Oshi affinity.
    /// </summary>
    [Serializable]
    public class RosterCharacterEntry
    {
        public string InstanceUid;
        public CharacterCategory Category;
        public string StreamerArchetypeId; // Empty for Fans; unique key ("chu2u"/"komatsu"/"sumire") for Streamers
        public StreamerFaction Faction;
        public StreamerFaction? SecondaryFaction;
        public FanSpeciesFamily SpeciesFamily;
        public FanMorphVariant MorphVariant;
        public FanMascotSpecies BattleSpecies;
        public GrowthStage Stage;

        public string BaseTitle;
        public string CustomNickname;
        public bool IsLocked;

        public int Level = 1;
        public int TotalExp;
        public float Aptitude = 1.0f;
        public int ReincarnationCount;
        public int OshiAffinity = 20;

        public FanPersonality Personality;
        public int BaseMaxHp = 80;
        public int BaseMaxSp = 24;
        public int BaseAttack = 16;
        public int BaseDefense = 10;
        public int BaseSpeed = 14;

        public float SupportTransferHpPct;
        public float SupportTransferAtkPct;
        public float SupportTransferDefPct;
        public float SupportTransferSpdPct;
        public BattleSkillData SupportGrantedSkill;

        public readonly List<BattleSkillData> CombatSkills = new List<BattleSkillData>();
        public readonly List<FanTraitData> Traits = new List<FanTraitData>();
        public readonly List<FanFusionTag> FusionTags = new List<FanFusionTag>();
        public AccessorySlotData EquippedAccessory;

        public string DisplayName => string.IsNullOrWhiteSpace(CustomNickname) ? BaseTitle : CustomNickname;

        public bool MatchesFaction(StreamerFaction faction)
        {
            return Faction == faction
                || (SecondaryFaction.HasValue && SecondaryFaction.Value == faction)
                || Faction == StreamerFaction.Hybrid;
        }

        public static int ExpRequiredForNextLevel(int currentLevel)
        {
            return 60 + Math.Max(1, currentLevel) * 35;
        }

        public int ExpTowardNextLevel
        {
            get
            {
                int rem = TotalExp;
                int lv = 1;
                while (lv < Level)
                {
                    rem -= ExpRequiredForNextLevel(lv);
                    lv++;
                }
                return Math.Max(0, rem);
            }
        }

        public int GrantBattleExpAndAffinity(int expGain, bool inOshiResonance)
        {
            int levelsGained = 0;
            if (expGain > 0)
            {
                TotalExp += expGain;
                int consumed = 0;
                for (int lv = 1; lv < Level; lv++) consumed += ExpRequiredForNextLevel(lv);

                while (TotalExp - consumed >= ExpRequiredForNextLevel(Level) && Level < 99)
                {
                    consumed += ExpRequiredForNextLevel(Level);
                    Level++;
                    levelsGained++;
                }
            }

            if (Category == CharacterCategory.Fan)
            {
                int affGain = inOshiResonance ? 5 : 3;
                OshiAffinity = Math.Clamp(OshiAffinity + affGain, 0, 100);
            }
            return levelsGained;
        }

        public EffectiveStatsSnapshot ComputeEffectiveStats()
        {
            float lvScale = 1f + Math.Max(0, Level - 1) * 0.085f * Math.Clamp(Aptitude, 0.8f, 1.85f);
            float hpMult = 1f;
            float spMult = 1f;
            float atkMult = 1f;
            float defMult = 1f;
            float spdMult = 1f;
            float supTransferBonus = 0f;
            float oshiResBonus = 0f;
            int spRegen = 0;
            float hpRegen = 0f;
            float signalPct = 0f;
            float physPct = 0f;

            switch (Personality)
            {
                case FanPersonality.Electrowave: spdMult += 0.08f; atkMult += 0.06f; break;
                case FanPersonality.SlackOff:    hpMult += 0.07f; defMult += 0.06f; break;
                case FanPersonality.ZealousOshi: supTransferBonus += 0.04f; oshiResBonus += 0.10f; break;
                case FanPersonality.GentleCare:  spMult += 0.08f; hpMult += 0.06f; break;
                case FanPersonality.AbyssalCalm: defMult += 0.07f; atkMult += 0.05f; break;
                case FanPersonality.ResearchNerd: spMult += 0.07f; spdMult += 0.06f; break;
            }

            for (int i = 0; i < Traits.Count; i++)
            {
                var t = Traits[i];
                if (t == null) continue;
                hpMult += t.MaxHpBonusPct;
                atkMult += t.AttackBonusPct;
                defMult += t.DefenseBonusPct;
                spdMult += t.SpeedBonusPct;
                supTransferBonus += t.SupportTransferBonusPct;
            }

            for (int i = 0; i < FusionTags.Count; i++)
            {
                var tag = FusionTags[i];
                if (tag == null) continue;
                hpMult += tag.MaxHpPct;
                atkMult += tag.AttackPct;
                defMult += tag.DefensePct;
                spdMult += tag.SpeedPct;
                signalPct += tag.SignalAttackPct;
                spRegen += tag.PerTurnSpRegen;
                hpRegen += tag.PerTurnHpRegenPct;
                supTransferBonus += tag.SupportTransferBonusPct;
                oshiResBonus += tag.OshiResonanceBonusPct;
            }

            int accHp = EquippedAccessory != null ? EquippedAccessory.BonusHp : 0;
            int accAtk = EquippedAccessory != null ? EquippedAccessory.BonusAtk : 0;
            int accDef = EquippedAccessory != null ? EquippedAccessory.BonusDef : 0;
            int accSpd = EquippedAccessory != null ? EquippedAccessory.BonusSpd : 0;

            return new EffectiveStatsSnapshot
            {
                MaxHp = Math.Max(10, (int)Math.Round(BaseMaxHp * lvScale * hpMult) + accHp),
                MaxSp = Math.Max(0, (int)Math.Round(BaseMaxSp * (1f + (Level - 1) * 0.04f) * spMult)),
                Attack = Math.Max(1, (int)Math.Round(BaseAttack * lvScale * atkMult) + accAtk),
                Defense = Math.Max(0, (int)Math.Round(BaseDefense * lvScale * defMult) + accDef),
                Speed = Math.Max(1, (int)Math.Round(BaseSpeed * (1f + (Level - 1) * 0.045f * Aptitude) * spdMult) + accSpd),
                SupportTransferBonusPct = supTransferBonus,
                OshiResonanceBonusPct = oshiResBonus,
                PerTurnSpRegen = spRegen,
                PerTurnHpRegenPct = hpRegen,
                SignalAttackBonusPct = signalPct,
                PhysicalAttackBonusPct = physPct
            };
        }

        public BattleUnitState ToBattleUnitState(BattleSlotCoord slot, int pairIndex)
        {
            var stats = ComputeEffectiveStats();
            float visualScale = Category == CharacterCategory.Streamer ? 0.78f : 0.72f;
            var unit = new BattleUnitState(
                InstanceUid,
                DisplayName,
                BattleSide.Player,
                BattleSpecies,
                slot,
                stats.MaxHp,
                stats.MaxSp,
                stats.Attack,
                stats.Defense,
                stats.Speed,
                visualScale: visualScale)
            {
                SourceInstanceUid = InstanceUid,
                Category = Category,
                Faction = Faction,
                SecondaryFaction = SecondaryFaction,
                MorphVariant = MorphVariant,
                PairSlotIndex = pairIndex,
                OshiAffinity = OshiAffinity,
                OshiResonanceBonusPct = stats.OshiResonanceBonusPct,
                SupportMaxHpBonusPct = SupportTransferHpPct + stats.SupportTransferBonusPct * 0.5f,
                SupportAttackBonusPct = SupportTransferAtkPct + stats.SupportTransferBonusPct * 0.5f,
                SupportDefenseBonusPct = SupportTransferDefPct + stats.SupportTransferBonusPct * 0.5f,
                SupportSpeedBonusPct = SupportTransferSpdPct + stats.SupportTransferBonusPct * 0.5f,
                SupportGrantedSkill = SupportGrantedSkill,
                PairAttackBonusPct = stats.PhysicalAttackBonusPct,
                PairSignalAttackBonusPct = stats.SignalAttackBonusPct,
                PairSpRegenPerTurn = stats.PerTurnSpRegen,
                PairHpRegenPctPerTurn = stats.PerTurnHpRegenPct
            };

            for (int i = 0; i < CombatSkills.Count; i++)
            {
                if (CombatSkills[i] != null && !unit.Skills.Contains(CombatSkills[i]))
                {
                    unit.Skills.Add(CombatSkills[i]);
                }
            }
            if (unit.Skills.Count == 0)
            {
                unit.Skills.Add(BattleSkillCatalog.StarlightShot);
                unit.Skills.Add(BattleSkillCatalog.GuardAction);
            }
            return unit;
        }
    }

    public static class FanMorphHelper
    {
        public static string GetFactionDisplayName(StreamerFaction faction, StreamerFaction? secondary = null)
        {
            string main = FactionShortName(faction);
            if (secondary.HasValue && secondary.Value != faction)
                return $"{main} / {FactionShortName(secondary.Value)}";
            return main;
        }

        public static string FactionShortName(StreamerFaction faction)
        {
            switch (faction)
            {
                case StreamerFaction.Chu2u:   return "羽啾阵营";
                case StreamerFaction.Viridis: return "小松绿阵营";
                case StreamerFaction.Sumire:  return "枝堇阵营";
                default:                      return "跨推联合";
            }
        }

        public static string StageDisplayName(GrowthStage stage)
        {
            switch (stage)
            {
                case GrowthStage.Streamer:       return "唯一主播";
                case GrowthStage.Baby:           return "幼年体";
                case GrowthStage.Adult:          return "成年体";
                case GrowthStage.SpecialVariant: return "变异种";
                default:                         return "粉丝";
            }
        }

        public static string SpeciesFamilyDisplayName(FanSpeciesFamily family)
        {
            switch (family)
            {
                case FanSpeciesFamily.CosmicCat:     return "宇宙猫";
                case FanSpeciesFamily.Chlorophyll:   return "叶绿素";
                case FanSpeciesFamily.PinkAxolotl:   return "小粉螈";
                case FanSpeciesFamily.HybridChimera: return "变异种";
                default:                             return "主播";
            }
        }

        public static string PersonalityDisplayName(FanPersonality personality)
        {
            switch (personality)
            {
                case FanPersonality.Electrowave:  return "电波亢奋";
                case FanPersonality.SlackOff:     return "摸鱼摆烂";
                case FanPersonality.ZealousOshi:  return "狂热单推";
                case FanPersonality.GentleCare:   return "温柔护航";
                case FanPersonality.AbyssalCalm:  return "深渊观测";
                case FanPersonality.ResearchNerd: return "科研笔记";
                default:                          return "元气应援";
            }
        }

        public static string PersonalityQuote(FanPersonality personality)
        {
            switch (personality)
            {
                case FanPersonality.Electrowave:  return "「哔哔！外星天线信号满格，随时待命！」";
                case FanPersonality.SlackOff:     return "「先摸鱼五分钟……好吧现在就去打call！」";
                case FanPersonality.ZealousOshi:  return "「今天也要全肯定！主推就是全世界第一！」";
                case FanPersonality.GentleCare:   return "「喝口星尘汽水补充能量再出发吧~」";
                case FanPersonality.AbyssalCalm:  return "「……已捕捉到深渊异常电波频率。」";
                case FanPersonality.ResearchNerd: return "「快记进实验日志！这波数据超级珍贵！」";
                default:                          return "「大家一起加油！」";
            }
        }

        public static FanMascotSpecies VariantToBattleSpecies(FanMorphVariant variant)
        {
            switch (variant)
            {
                case FanMorphVariant.StreamerChu2u:          return FanMascotSpecies.Chu2u;
                case FanMorphVariant.StreamerKomatsuMidori:  return FanMascotSpecies.KomatsuMidori;
                case FanMorphVariant.StreamerSumire:         return FanMascotSpecies.Sumire;
                case FanMorphVariant.CosmicCatGreen:         return FanMascotSpecies.CosmicCatGreen;
                case FanMorphVariant.CosmicCatBlue:          return FanMascotSpecies.CosmicCatBlue;
                case FanMorphVariant.CosmicCatPurple:        return FanMascotSpecies.CosmicCatPurple;
                case FanMorphVariant.CosmicCatRed:           return FanMascotSpecies.CosmicCatRed;
                case FanMorphVariant.CosmicCatYellow:        return FanMascotSpecies.CosmicCatYellow;
                case FanMorphVariant.CosmicCatGhostWave:     return FanMascotSpecies.CosmicCatGhostWave;
                case FanMorphVariant.ChlorophyllStandard:
                case FanMorphVariant.ChlorophyllEmoDark:
                case FanMorphVariant.ChlorophyllGoldenSprout:
                case FanMorphVariant.ChlorophyllMossBoss:
                    return FanMascotSpecies.ChlorophyllChicken;
                default:
                    return FanMascotSpecies.PinkAxolotl;
            }
        }

        public static string VariantToPrefabPath(FanMorphVariant variant)
        {
            switch (variant)
            {
                case FanMorphVariant.StreamerChu2u:               return "Assets/_Project/Prefabs/Characters/PF_Unit_Chu2u.prefab";
                case FanMorphVariant.StreamerKomatsuMidori:       return "Assets/_Project/Prefabs/Characters/PF_Unit_KomatsuMidori.prefab";
                case FanMorphVariant.StreamerSumire:              return "Assets/_Project/Prefabs/Characters/PF_Unit_Sumire.prefab";
                case FanMorphVariant.CosmicCatGreen:              return "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Green.prefab";
                case FanMorphVariant.CosmicCatBlue:               return "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Blue.prefab";
                case FanMorphVariant.CosmicCatPurple:             return "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Purple.prefab";
                case FanMorphVariant.CosmicCatRed:                return "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Red.prefab";
                case FanMorphVariant.CosmicCatYellow:             return "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Yellow.prefab";
                case FanMorphVariant.CosmicCatGhostWave:          return "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_GhostWave.prefab";
                case FanMorphVariant.ChlorophyllStandard:         return "Assets/_Project/Prefabs/Companions/PF_Mascot_Chlorophyll_Standard.prefab";
                case FanMorphVariant.ChlorophyllEmoDark:          return "Assets/_Project/Prefabs/Companions/PF_Mascot_Chlorophyll_EmoDark.prefab";
                case FanMorphVariant.ChlorophyllGoldenSprout:     return "Assets/_Project/Prefabs/Companions/PF_Mascot_Chlorophyll_GoldenSprout.prefab";
                case FanMorphVariant.ChlorophyllMossBoss:         return "Assets/_Project/Prefabs/Companions/PF_Mascot_Chlorophyll_MossBoss.prefab";
                case FanMorphVariant.PinkAxolotlHatchEggSakura:   return "Assets/_Project/Prefabs/Companions/PF_Mascot_PinkAxolotl_HatchEgg_SakuraPink.prefab";
                case FanMorphVariant.PinkAxolotlBabySakura:       return "Assets/_Project/Prefabs/Companions/PF_Mascot_PinkAxolotl_Baby_SakuraPink.prefab";
                case FanMorphVariant.PinkAxolotlBabyLavender:     return "Assets/_Project/Prefabs/Companions/PF_Mascot_PinkAxolotl_Baby_LavenderCave.prefab";
                case FanMorphVariant.PinkAxolotlAdultSakura:      return "Assets/_Project/Prefabs/Companions/PF_Mascot_PinkAxolotl_Adult_SakuraPink.prefab";
                case FanMorphVariant.PinkAxolotlAdultLavender:    return "Assets/_Project/Prefabs/Companions/PF_Mascot_PinkAxolotl_Adult_LavenderCave.prefab";
                case FanMorphVariant.PinkAxolotlAdultInkNight:    return "Assets/_Project/Prefabs/Companions/PF_Mascot_PinkAxolotl_Adult_InkNight.prefab";
                case FanMorphVariant.PinkAxolotlAdultCherryBoss:  return "Assets/_Project/Prefabs/Companions/PF_Mascot_PinkAxolotl_Adult_CherryBoss.prefab";
                default:                                          return "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Green.prefab";
            }
        }
    }
}
