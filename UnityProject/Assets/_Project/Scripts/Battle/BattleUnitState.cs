using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    /// <summary>
    /// Pure C# runtime combatant state for active units, hidden support fans, and queued next-wave enemies.
    /// </summary>
    public class BattleUnitState
    {
        public string UnitId { get; }
        public string DisplayName { get; }
        public BattleSide Side { get; }
        public FanMascotSpecies Species { get; }
        public BattleSlotCoord Slot { get; set; }
        public bool IsBossOrFoe { get; }
        public float VisualScale { get; }

        public int MaxHp { get; private set; }
        public int Hp { get; private set; }
        public int MaxSp { get; private set; }
        public int Sp { get; private set; }
        public int BaseAttack { get; }
        public int BaseDefense { get; }
        public int BaseSpeed { get; }
        public int ExpReward { get; }

        // Hidden Support passive bonuses (only active when Slot.Row == SupportHidden)
        public float SupportAttackBonusPct { get; set; }
        public float SupportMaxHpBonusPct { get; set; }
        public BattleSkillData SupportGrantedSkill { get; set; }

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
            MaxHp = Math.Max(1, maxHp);
            Hp = MaxHp;
            MaxSp = Math.Max(0, maxSp);
            Sp = MaxSp;
            BaseAttack = Math.Max(1, atk);
            BaseDefense = Math.Max(0, def);
            BaseSpeed = Math.Max(1, spd);
            VisualScale = visualScale;
            IsBossOrFoe = isBossOrFoe;
            ExpReward = expReward;
        }

        public void ApplySupportMaxHpBoost(float pct)
        {
            if (pct <= 0f || _supportHpBoostApplied) return;
            _supportHpBoostApplied = true;
            int bonus = Math.Max(1, (int)Math.Round(MaxHp * pct));
            MaxHp += bonus;
            Hp += bonus;
        }

        public float GetEffectiveSpeed(float formationSpeedMult)
        {
            float sideMult = Side == BattleSide.Player ? formationSpeedMult : 1f;
            return Math.Max(1f, BaseSpeed * SpeedBuffMultiplier * sideMult);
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
            if (IsActiveOnField && Hp <= 0)
            {
                Hp = Math.Max(1, MaxHp / 2);
            }
        }

        public void RestoreFull()
        {
            Hp = MaxHp;
            Sp = MaxSp;
            PrepareForNewBattle();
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
