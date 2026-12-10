using System;

namespace Chu2uDungeon.Battle
{
    public enum OshiResonanceTier
    {
        None = 0,
        StandardSupport = 1,
        SameFactionFanCheer = 2,
        StreamerCollab = 3,
        OshiResonance = 4
    }

    public struct PairSynergySummary
    {
        public int PairIndex;
        public RosterCharacterEntry ActiveEntry;
        public RosterCharacterEntry SupportEntry;
        public OshiResonanceTier Tier;
        public string ResonanceLabel;
        public float ResonanceMultiplier;
        public int BonusHp;
        public int BonusAtk;
        public int BonusDef;
        public int BonusSpd;
        public float ExtraSignalAttackPct;
        public float ExtraPhysicalAttackPct;
        public int PerTurnSpRegen;
        public float PerTurnHpRegenPct;
        public BattleSkillData GrantedSkill;

        public bool IsOshiResonance => Tier == OshiResonanceTier.OshiResonance;
    }

    public struct UnitPairCombatBonus
    {
        public int PairSlotIndex;
        public OshiResonanceTier Tier;
        public string ResonanceLabel;
        public float ResonanceMultiplier;
        public int BonusMaxHp;
        public int BonusAtk;
        public int BonusDef;
        public int BonusSpd;
        public float ExtraSignalAttackPct;
        public float ExtraPhysicalAttackPct;
        public int PerTurnSpRegen;
        public float PerTurnHpRegenPct;
        public BattleSkillData GrantedSkill;
    }

    /// <summary>
    /// Evaluates Labyrinth-of-Refrain style 1-to-1 Active + Support pairs and computes
    /// Oshi Resonance (推活共鸣) multipliers scaled by Fan OshiAffinity and Fusion Tags.
    /// </summary>
    public static class OshiResonanceResolver
    {
        public static PairSynergySummary EvaluateRosterPair(int pairIndex, RosterCharacterEntry active, RosterCharacterEntry support)
        {
            var summary = new PairSynergySummary
            {
                PairIndex = pairIndex,
                ActiveEntry = active,
                SupportEntry = support,
                Tier = OshiResonanceTier.None,
                ResonanceLabel = "未配置助战",
                ResonanceMultiplier = 1f
            };

            if (active == null || support == null) return summary;

            var supStats = support.ComputeEffectiveStats();
            var activeStats = active.ComputeEffectiveStats();

            int affinity = active.Category == CharacterCategory.Fan
                ? (support.Category == CharacterCategory.Fan ? Math.Max(active.OshiAffinity, support.OshiAffinity) : active.OshiAffinity)
                : support.OshiAffinity;

            float tagResBonus = activeStats.OshiResonanceBonusPct + supStats.OshiResonanceBonusPct;

            ResolveResonanceTier(
                active.Category, active.Faction, active.SecondaryFaction,
                support.Category, support.Faction, support.SecondaryFaction,
                affinity, tagResBonus,
                out summary.Tier, out summary.ResonanceLabel, out summary.ResonanceMultiplier);

            float transferHpRate = 0.14f + support.SupportTransferHpPct + supStats.SupportTransferBonusPct * 0.5f;
            float transferAtkRate = 0.16f + support.SupportTransferAtkPct + supStats.SupportTransferBonusPct * 0.5f;
            float transferDefRate = 0.15f + support.SupportTransferDefPct + supStats.SupportTransferBonusPct * 0.5f;
            float transferSpdRate = 0.12f + support.SupportTransferSpdPct + supStats.SupportTransferBonusPct * 0.5f;

            summary.BonusHp = Math.Max(1, (int)Math.Round(supStats.MaxHp * transferHpRate * summary.ResonanceMultiplier));
            summary.BonusAtk = Math.Max(1, (int)Math.Round(supStats.Attack * transferAtkRate * summary.ResonanceMultiplier));
            summary.BonusDef = Math.Max(0, (int)Math.Round(supStats.Defense * transferDefRate * summary.ResonanceMultiplier));
            summary.BonusSpd = Math.Max(0, (int)Math.Round(supStats.Speed * transferSpdRate * summary.ResonanceMultiplier));
            summary.ExtraSignalAttackPct = supStats.SignalAttackBonusPct;
            summary.ExtraPhysicalAttackPct = supStats.PhysicalAttackBonusPct;
            summary.PerTurnSpRegen = supStats.PerTurnSpRegen;
            summary.PerTurnHpRegenPct = supStats.PerTurnHpRegenPct;
            summary.GrantedSkill = support.SupportGrantedSkill;

            return summary;
        }

        public static UnitPairCombatBonus EvaluateBattleUnitPair(int pairIndex, BattleUnitState active, BattleUnitState support)
        {
            var bonus = new UnitPairCombatBonus
            {
                PairSlotIndex = pairIndex,
                Tier = OshiResonanceTier.None,
                ResonanceLabel = "未配置助战",
                ResonanceMultiplier = 1f
            };
            if (active == null || support == null) return bonus;

            int affinity = active.Category == CharacterCategory.Fan
                ? (support.Category == CharacterCategory.Fan ? Math.Max(active.OshiAffinity, support.OshiAffinity) : active.OshiAffinity)
                : support.OshiAffinity;

            float tagResBonus = active.OshiResonanceBonusPct + support.OshiResonanceBonusPct;

            ResolveResonanceTier(
                active.Category, active.Faction, active.SecondaryFaction,
                support.Category, support.Faction, support.SecondaryFaction,
                affinity, tagResBonus,
                out bonus.Tier, out bonus.ResonanceLabel, out bonus.ResonanceMultiplier);

            float transferHpRate = 0.14f + support.SupportMaxHpBonusPct;
            float transferAtkRate = 0.16f + support.SupportAttackBonusPct;
            float transferDefRate = 0.15f + support.SupportDefenseBonusPct;
            float transferSpdRate = 0.12f + support.SupportSpeedBonusPct;

            bonus.BonusMaxHp = Math.Max(1, (int)Math.Round(support.BaseMaxHpRaw * transferHpRate * bonus.ResonanceMultiplier));
            bonus.BonusAtk = Math.Max(1, (int)Math.Round(support.BaseAttack * transferAtkRate * bonus.ResonanceMultiplier));
            bonus.BonusDef = Math.Max(0, (int)Math.Round(support.BaseDefense * transferDefRate * bonus.ResonanceMultiplier));
            bonus.BonusSpd = Math.Max(0, (int)Math.Round(support.BaseSpeed * transferSpdRate * bonus.ResonanceMultiplier));
            bonus.ExtraSignalAttackPct = support.PairSignalAttackBonusPct;
            bonus.ExtraPhysicalAttackPct = support.PairAttackBonusPct;
            bonus.PerTurnSpRegen = support.PairSpRegenPerTurn;
            bonus.PerTurnHpRegenPct = support.PairHpRegenPctPerTurn;
            bonus.GrantedSkill = support.SupportGrantedSkill;
            return bonus;
        }

        public static void ResolveResonanceTier(
            CharacterCategory activeCat, StreamerFaction activeFaction, StreamerFaction? activeSec,
            CharacterCategory supCat, StreamerFaction supFaction, StreamerFaction? supSec,
            int affinity, float tagBonusPct,
            out OshiResonanceTier tier, out string label, out float multiplier)
        {
            bool shareFaction = FactionsOverlap(activeFaction, activeSec, supFaction, supSec);

            if (shareFaction && ((activeCat == CharacterCategory.Streamer && supCat == CharacterCategory.Fan) ||
                                 (activeCat == CharacterCategory.Fan && supCat == CharacterCategory.Streamer)))
            {
                tier = OshiResonanceTier.OshiResonance;
                multiplier = 1.50f + Math.Clamp(affinity, 0, 100) * 0.01f + Math.Max(0f, tagBonusPct);
                label = $"同推应援 ({multiplier:0.00}×)";
                return;
            }

            if (activeCat == CharacterCategory.Streamer && supCat == CharacterCategory.Streamer)
            {
                tier = OshiResonanceTier.StreamerCollab;
                multiplier = 1.35f + Math.Clamp(affinity, 0, 100) * 0.003f + Math.Max(0f, tagBonusPct * 0.5f);
                label = $"主播应援 ({multiplier:0.00}×)";
                return;
            }

            if (shareFaction)
            {
                tier = OshiResonanceTier.SameFactionFanCheer;
                multiplier = 1.22f + Math.Clamp(affinity, 0, 100) * 0.004f + Math.Max(0f, tagBonusPct * 0.65f);
                label = $"同阵应援 ({multiplier:0.00}×)";
                return;
            }

            tier = OshiResonanceTier.StandardSupport;
            multiplier = 1.00f;
            label = "常规应援 (1.00×)";
        }

        public static bool FactionsOverlap(
            StreamerFaction aMain, StreamerFaction? aSec,
            StreamerFaction bMain, StreamerFaction? bSec)
        {
            if (aMain == StreamerFaction.Hybrid || bMain == StreamerFaction.Hybrid) return true;
            if (aMain == bMain) return true;
            if (aSec.HasValue && (aSec.Value == bMain || (bSec.HasValue && aSec.Value == bSec.Value))) return true;
            if (bSec.HasValue && bSec.Value == aMain) return true;
            return false;
        }
    }
}
