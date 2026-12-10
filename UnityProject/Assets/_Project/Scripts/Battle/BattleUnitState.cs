using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    /// <summary>
    /// Pure C# runtime combatant state for active units, hidden support fans, and queued next-wave enemies.
    /// Supports Labyrinth-of-Refrain 1-to-1 directed support pairing and Oshi Resonance boosts.
    /// </summary>
    public class BattleUnitState
    {
        public string UnitId { get; }
        public string DisplayName { get; set; }
        public BattleSide Side { get; }
        public FanMascotSpecies Species { get; }
        public BattleSlotCoord Slot { get; set; }
        public bool IsBossOrFoe { get; }
        public float VisualScale { get; }

        // Roster & 1-to-1 Pairing Metadata
        public string SourceInstanceUid { get; set; }
        public CharacterCategory Category { get; set; } = CharacterCategory.Fan;
        public StreamerFaction Faction { get; set; } = StreamerFaction.Chu2u;
        public StreamerFaction? SecondaryFaction { get; set; }
        public FanMorphVariant MorphVariant { get; set; }
        public int PairSlotIndex { get; set; } = -1;
        public int OshiAffinity { get; set; }
        public float OshiResonanceBonusPct { get; set; }

        public int BaseMaxHpRaw { get; }
        public int MaxHp { get; private set; }
        public int Hp { get; private set; }
        public int MaxSp { get; private set; }
        public int Sp { get; private set; }
        public int BaseAttack { get; }
        public int BaseDefense { get; }
        public int BaseSpeed { get; }
        public int ExpReward { get; }

        // Hidden Support passive bonuses (when Slot.Row == SupportHidden)
        public float SupportAttackBonusPct { get; set; }
        public float SupportMaxHpBonusPct { get; set; }
        public float SupportDefenseBonusPct { get; set; }
        public float SupportSpeedBonusPct { get; set; }
        public BattleSkillData SupportGrantedSkill { get; set; }

        // Directed 1-to-1 Paired Support Combat Injections (applied on active unit at battle start)
        public int PairedBonusMaxHp { get; private set; }
        public int PairedBonusAtk { get; private set; }
        public int PairedBonusDef { get; private set; }
        public int PairedBonusSpd { get; private set; }
        public float PairAttackBonusPct { get; set; }
        public float PairSignalAttackBonusPct { get; set; }
        public int PairSpRegenPerTurn { get; set; }
        public float PairHpRegenPctPerTurn { get; set; }
        public OshiResonanceTier ActiveResonanceTier { get; private set; } = OshiResonanceTier.None;
        public string ActiveOshiResonanceLabel { get; private set; } = string.Empty;
        public float ActiveOshiResonanceMult { get; private set; } = 1f;

        public int EffectiveAttack => BaseAttack + PairedBonusAtk;
        public int EffectiveDefense => BaseDefense + PairedBonusDef;
        public int EffectiveSpeedBase => BaseSpeed + PairedBonusSpd;

        // Transient in-battle buffs, CTB Action Gauge & EXP gain tracking
        public float ActionGauge { get; set; }
        public float PreviousActionGauge { get; set; }
        public float AttackBuffMultiplier { get; private set; } = 1f;
        public int AttackBuffTurns { get; private set; }
        public float DefenseBuffMultiplier { get; private set; } = 1f;
        public int DefenseBuffTurns { get; private set; }
        public float SpeedBuffMultiplier { get; private set; } = 1f;
        public int SpeedBuffTurns { get; private set; }
        public bool IsGuarding { get; set; }
        public int TotalExp { get; private set; }
        public int LastBattleExpGained { get; private set; }
        private bool _supportHpBoostApplied;
        private bool _directedPairApplied;

        public List<BattleSkillData> Skills { get; } = new List<BattleSkillData>();

        public bool IsAlive => Hp > 0;
        public bool IsActiveOnField => Slot.Row == BattleRowKind.Front || Slot.Row == BattleRowKind.Back;
        public bool IsHiddenSupport => Slot.Row == BattleRowKind.SupportHidden;
        public bool IsQueuedNextWave => Slot.Row == BattleRowKind.NextWaveFrontPreview || Slot.Row == BattleRowKind.NextWaveBackPreview;

        public BattleUnitState(
            string unitId,
            string displayName,
            BattleSide side,
            FanMascotSpecies species,
            BattleSlotCoord slot,
            int maxHp,
            int maxSp,
            int atk,
            int def,
            int spd,
            float visualScale = 1f,
            bool isBossOrFoe = false,
            int expReward = 24)
        {
            UnitId = unitId;
            DisplayName = displayName;
            Side = side;
            Species = species;
            Slot = slot;
            BaseMaxHpRaw = Math.Max(1, maxHp);
            MaxHp = BaseMaxHpRaw;
            Hp = MaxHp;
            MaxSp = Math.Max(0, maxSp);
            Sp = MaxSp;
            BaseAttack = Math.Max(1, atk);
            BaseDefense = Math.Max(0, def);
            BaseSpeed = Math.Max(1, spd);
            VisualScale = visualScale;
            IsBossOrFoe = isBossOrFoe;
            ExpReward = expReward;
            MorphVariant = DefaultMorphForSpecies(species);
        }

        private static FanMorphVariant DefaultMorphForSpecies(FanMascotSpecies s)
        {
            switch (s)
            {
                case FanMascotSpecies.Chu2u:              return FanMorphVariant.StreamerChu2u;
                case FanMascotSpecies.KomatsuMidori:      return FanMorphVariant.StreamerKomatsuMidori;
                case FanMascotSpecies.Sumire:             return FanMorphVariant.StreamerSumire;
                case FanMascotSpecies.CosmicCatGreen:     return FanMorphVariant.CosmicCatGreen;
                case FanMascotSpecies.CosmicCatBlue:      return FanMorphVariant.CosmicCatBlue;
                case FanMascotSpecies.CosmicCatPurple:    return FanMorphVariant.CosmicCatPurple;
                case FanMascotSpecies.CosmicCatRed:       return FanMorphVariant.CosmicCatRed;
                case FanMascotSpecies.CosmicCatYellow:    return FanMorphVariant.CosmicCatYellow;
                case FanMascotSpecies.CosmicCatGhostWave: return FanMorphVariant.CosmicCatGhostWave;
                case FanMascotSpecies.ChlorophyllChicken: return FanMorphVariant.ChlorophyllStandard;
                case FanMascotSpecies.PinkAxolotl:        return FanMorphVariant.PinkAxolotlAdultSakura;
                default:                                  return FanMorphVariant.CosmicCatGreen;
            }
        }

        public void ApplyDirectedSupportPair(UnitPairCombatBonus bonus)
        {
            if (_directedPairApplied || bonus.Tier == OshiResonanceTier.None) return;
            _directedPairApplied = true;
            PairedBonusMaxHp = Math.Max(0, bonus.BonusMaxHp);
            PairedBonusAtk = Math.Max(0, bonus.BonusAtk);
            PairedBonusDef = Math.Max(0, bonus.BonusDef);
            PairedBonusSpd = Math.Max(0, bonus.BonusSpd);
            PairAttackBonusPct += bonus.ExtraPhysicalAttackPct;
            PairSignalAttackBonusPct += bonus.ExtraSignalAttackPct;
            PairSpRegenPerTurn += bonus.PerTurnSpRegen;
            PairHpRegenPctPerTurn += bonus.PerTurnHpRegenPct;
            ActiveResonanceTier = bonus.Tier;
            ActiveOshiResonanceLabel = bonus.ResonanceLabel ?? string.Empty;
            ActiveOshiResonanceMult = bonus.ResonanceMultiplier;

            if (PairedBonusMaxHp > 0)
            {
                MaxHp += PairedBonusMaxHp;
                Hp += PairedBonusMaxHp;
            }
            if (bonus.GrantedSkill != null && !Skills.Contains(bonus.GrantedSkill))
            {
                Skills.Add(bonus.GrantedSkill);
            }
        }

        public void ApplySupportMaxHpBoost(float pct)
        {
            if (pct <= 0f || _supportHpBoostApplied) return;
            _supportHpBoostApplied = true;
            int bonus = Math.Max(1, (int)Math.Round(BaseMaxHpRaw * pct));
            MaxHp += bonus;
            Hp += bonus;
        }

        public float GetEffectiveSpeed(float formationSpeedMult)
        {
            float sideMult = Side == BattleSide.Player ? formationSpeedMult : 1f;
            return Math.Max(1f, EffectiveSpeedBase * SpeedBuffMultiplier * sideMult);
        }

        public void PrepareForNewBattle()
        {
            ActionGauge = 0f;
            PreviousActionGauge = 0f;
            IsGuarding = false;
            AttackBuffMultiplier = 1f;
            AttackBuffTurns = 0;
            DefenseBuffMultiplier = 1f;
            DefenseBuffTurns = 0;
            SpeedBuffMultiplier = 1f;
            SpeedBuffTurns = 0;
            LastBattleExpGained = 0;

            if (_directedPairApplied || _supportHpBoostApplied)
            {
                _directedPairApplied = false;
                _supportHpBoostApplied = false;
                PairedBonusMaxHp = 0;
                PairedBonusAtk = 0;
                PairedBonusDef = 0;
                PairedBonusSpd = 0;
                ActiveResonanceTier = OshiResonanceTier.None;
                ActiveOshiResonanceLabel = string.Empty;
                ActiveOshiResonanceMult = 1f;
                MaxHp = BaseMaxHpRaw;
                Hp = Math.Min(Hp, MaxHp);
            }

            if (IsActiveOnField && Hp <= 0)
            {
                Hp = Math.Max(1, MaxHp / 2);
            }
        }

        public void RestoreFull()
        {
            PrepareForNewBattle();
            Hp = MaxHp;
            Sp = MaxSp;
        }

        public int TakeDamage(int rawDamage)
        {
            if (!IsAlive) return 0;
            int dealt = Math.Max(1, rawDamage);
            Hp = Math.Max(0, Hp - dealt);
            return dealt;
        }

        public int Heal(int amount)
        {
            if (!IsAlive || amount <= 0) return 0;
            int before = Hp;
            Hp = Math.Min(MaxHp, Hp + amount);
            return Hp - before;
        }

        public bool SpendSp(int cost)
        {
            if (cost <= 0) return true;
            if (Sp < cost) return false;
            Sp -= cost;
            return true;
        }

        public void RecoverSp(int amount)
        {
            if (amount <= 0) return;
            Sp = Math.Min(MaxSp, Sp + amount);
        }

        public void ApplyAttackBuff(float bonusPct, int turns)
        {
            AttackBuffMultiplier = Math.Max(AttackBuffMultiplier, 1f + bonusPct);
            AttackBuffTurns = Math.Max(AttackBuffTurns, turns);
        }

        public void ApplyDefenseBuff(float bonusPct, int turns)
        {
            DefenseBuffMultiplier = Math.Max(DefenseBuffMultiplier, 1f + bonusPct);
            DefenseBuffTurns = Math.Max(DefenseBuffTurns, turns);
        }

        public void ApplySpeedBuff(float bonusPct, int turns)
        {
            SpeedBuffMultiplier = Math.Max(SpeedBuffMultiplier, 1f + bonusPct);
            SpeedBuffTurns = Math.Max(SpeedBuffTurns, turns);
        }

        public void TickTurnStart()
        {
            IsGuarding = false;
            if (AttackBuffTurns > 0)
            {
                AttackBuffTurns--;
                if (AttackBuffTurns == 0) AttackBuffMultiplier = 1f;
            }
            if (DefenseBuffTurns > 0)
            {
                DefenseBuffTurns--;
                if (DefenseBuffTurns == 0) DefenseBuffMultiplier = 1f;
            }
            if (SpeedBuffTurns > 0)
            {
                SpeedBuffTurns--;
                if (SpeedBuffTurns == 0) SpeedBuffMultiplier = 1f;
            }
        }

        public void GrantExp(int exp)
        {
            if (exp <= 0) return;
            TotalExp += exp;
            LastBattleExpGained += exp;
        }
    }
}
