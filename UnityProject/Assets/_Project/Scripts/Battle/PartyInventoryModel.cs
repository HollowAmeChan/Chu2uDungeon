using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    public enum PartyItemKind
    {
        MintCandy = 0,
        StardustSoda = 1,
        SmokeFlare = 2
    }

    [Serializable]
    public class PartyItemEntry
    {
        public PartyItemKind Kind;
        public string DisplayName;
        public string ShortEffect;
        public string Description;
        public int Quantity;
        public bool TargetsAllAllies;
    }

    /// <summary>
    /// Shared pure-C# Party Roster, Lead-Hero selection, and Consumable Bag state used seamlessly
    /// across Exploration (3D lead hero swap + camp healing) and Battle (in-turn item usage).
    /// </summary>
    public class PartyInventoryModel
    {
        public readonly List<BattleUnitState> Roster = new List<BattleUnitState>();
        public readonly List<PartyItemEntry> Items = new List<PartyItemEntry>();

        private int _leadHeroActiveIndex;

        public event Action OnChanged;

        public int LeadHeroActiveIndex => _leadHeroActiveIndex;

        public PartyInventoryModel(IEnumerable<BattleUnitState> initialRoster = null)
        {
            if (initialRoster != null)
            {
                Roster.AddRange(initialRoster);
            }
            else
            {
                Roster.AddRange(BattleEncounterFactory.CreateDefaultPlayerSquad());
            }

            Items.Add(new PartyItemEntry
            {
                Kind = PartyItemKind.MintCandy,
                DisplayName = "荧光薄荷糖",
                ShortEffect = "单体 +45 HP",
                Description = "清凉微甜的应援薄荷糖，回复一名队友 45 点生命值。",
                Quantity = 3,
                TargetsAllAllies = false
            });
            Items.Add(new PartyItemEntry
            {
                Kind = PartyItemKind.StardustSoda,
                DisplayName = "星尘电波水",
                ShortEffect = "单体 +15 SP",
                Description = "气泡十足的星尘汽水，回复一名队友 15 点电波能量 (SP)。",
                Quantity = 2,
                TargetsAllAllies = false
            });
            Items.Add(new PartyItemEntry
            {
                Kind = PartyItemKind.SmokeFlare,
                DisplayName = "烟雾信号弹",
                ShortEffect = "全队防+25%/加速",
                Description = "战斗中提升全队防御 25% 并推进 CTB 进度 +15%；探索中驱散雷达警报。",
                Quantity = 2,
                TargetsAllAllies = true
            });
        }

        public List<BattleUnitState> GetActiveMembers()
        {
            var list = new List<BattleUnitState>();
            for (int i = 0; i < Roster.Count; i++)
            {
                if (Roster[i].IsActiveOnField) list.Add(Roster[i]);
            }
            return list;
        }

        public List<BattleUnitState> GetHiddenSupportMembers()
        {
            var list = new List<BattleUnitState>();
            for (int i = 0; i < Roster.Count; i++)
            {
                if (Roster[i].IsHiddenSupport) list.Add(Roster[i]);
            }
            return list;
        }

        public BattleUnitState LeadHero
        {
            get
            {
                var active = GetActiveMembers();
                if (active.Count == 0) return null;
                int idx = Math.Clamp(_leadHeroActiveIndex, 0, active.Count - 1);
                return active[idx];
            }
        }

        /// <summary>
        /// Switches which party member leads the 3D exploration avatar without mutating battle turn order or stats.
        /// </summary>
        public bool SetLeadHero(int activeMemberIndex)
        {
            var active = GetActiveMembers();
            if (activeMemberIndex < 0 || activeMemberIndex >= active.Count) return false;
            if (_leadHeroActiveIndex == activeMemberIndex) return false;
            _leadHeroActiveIndex = activeMemberIndex;
            OnChanged?.Invoke();
            return true;
        }

        public PartyItemEntry GetItem(PartyItemKind kind)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].Kind == kind) return Items[i];
            }
            return null;
        }

        public int GetQuantity(PartyItemKind kind)
        {
            var entry = GetItem(kind);
            return entry != null ? entry.Quantity : 0;
        }

        public bool ConsumeItem(PartyItemKind kind)
        {
            var entry = GetItem(kind);
            if (entry == null || entry.Quantity <= 0) return false;
            entry.Quantity--;
            OnChanged?.Invoke();
            return true;
        }

        public bool TryUseItemOutOfBattle(PartyItemKind kind, BattleUnitState target, out string message, Action onClearRadar = null)
        {
            var entry = GetItem(kind);
            if (entry == null || entry.Quantity <= 0)
            {
                message = "该道具数量不足。";
                return false;
            }

            if (kind == PartyItemKind.MintCandy)
            {
                if (target == null) { message = "请选择一名目标队友。"; return false; }
                if (target.Hp >= target.MaxHp)
                {
                    message = $"{target.DisplayName} 当前生命值已满，无需使用荧光薄荷糖。";
                    return false;
                }
                int healed = target.Heal(45);
                entry.Quantity--;
                message = $"使用「{entry.DisplayName}」，{target.DisplayName} 回复 {healed} HP！";
                OnChanged?.Invoke();
                return true;
            }

            if (kind == PartyItemKind.StardustSoda)
            {
                if (target == null) { message = "请选择一名目标队友。"; return false; }
                if (target.Sp >= target.MaxSp)
                {
                    message = $"{target.DisplayName} 当前 SP 已满，无需使用星尘电波水。";
                    return false;
                }
                int before = target.Sp;
                target.RecoverSp(15);
                int gain = target.Sp - before;
                entry.Quantity--;
                message = $"使用「{entry.DisplayName}」，{target.DisplayName} 回复 {gain} SP！";
                OnChanged?.Invoke();
                return true;
            }

            // SmokeFlare in exploration clears radar danger buildup
            entry.Quantity--;
            onClearRadar?.Invoke();
            message = $"投掷「{entry.DisplayName}」，周围异常电波干扰消散，雷达警戒已重置！";
            OnChanged?.Invoke();
            return true;
        }

        public void PrepareRosterForBattle()
        {
            for (int i = 0; i < Roster.Count; i++)
            {
                Roster[i].PrepareForNewBattle();
            }
        }

        public void RecoverAfterDefeat()
        {
            for (int i = 0; i < Roster.Count; i++)
            {
                Roster[i].RestoreFull();
            }
            OnChanged?.Invoke();
        }

        public void NotifyChanged()
        {
            OnChanged?.Invoke();
        }
    }
}
