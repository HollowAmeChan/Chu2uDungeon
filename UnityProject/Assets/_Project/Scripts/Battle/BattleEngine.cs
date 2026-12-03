using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    public class BattleActionRecord
    {
        public BattleUnitState Actor;
        public BattleSkillData Skill;
        public BattleSlotCoord PrimarySlot;
        public readonly List<BattleUnitState> AffectedUnits = new List<BattleUnitState>();
        public readonly List<int> Amounts = new List<int>(); // Positive = damage or heal amount
        public bool IsHeal;
        public bool IsBuffOrGuard;
        public bool TriggeredWaveAdvance;
        public string SummaryLog;
    }

    /// <summary>
    /// Pure C# turn-based battle engine supporting:
    /// - Player 4 Front + 4 Back + 4 hidden Support slots (stat passives + unlocked Support skills + EXP gain)
    /// - Dynamic Formation Synergy bonuses
    /// - Enemy 6x2 active rows + 6x2 ghosted next-wave queue with seamless zero-cut wave advancement
    /// - Grid-based target patterns (Single, EntireRow, ColumnPierce, CrossAdjacent, AllSide)
    /// </summary>
    public class BattleEngine
    {
        public string EncounterTitle { get; }
        public int CurrentWaveNumber { get; private set; } = 1;
        public int TotalWaves { get; }
        public int RoundNumber { get; private set; } = 1;
        public BattleOutcome Outcome { get; private set; } = BattleOutcome.InProgress;
        public int TotalExpEarned { get; private set; }

        private readonly List<BattleUnitState> _playerUnits = new List<BattleUnitState>();
        private readonly List<BattleUnitState> _enemyUnits = new List<BattleUnitState>();
        private readonly Queue<BattleUnitState> _roundTurnQueue = new Queue<BattleUnitState>();
        private readonly Func<int, int, int> _rngRange;

        public IReadOnlyList<BattleUnitState> PlayerUnits => _playerUnits;
        public IReadOnlyList<BattleUnitState> EnemyUnits => _enemyUnits;
        public BattleUnitState CurrentActor { get; private set; }
        public FormationSummary ActiveFormation { get; private set; }

        public event Action<BattleActionRecord> OnActionResolved;
        public event Action<int> OnWaveAdvanced;
        public event Action<BattleOutcome> OnBattleEnded;

        public BattleEngine(
            string encounterTitle,
            IEnumerable<BattleUnitState> playerRoster,
            IEnumerable<BattleUnitState> enemyWaves,
            Func<int, int, int> rngInclusive = null)
        {
            EncounterTitle = string.IsNullOrEmpty(encounterTitle) ? "异常信号遭遇战" : encounterTitle;
            if (rngInclusive != null)
            {
                _rngRange = (min, max) => Math.Clamp(rngInclusive(min, max), min, Math.Max(min, max));
            }
            else
            {
                var rng = new Random();
                _rngRange = (min, max) => rng.Next(min, Math.Max(min, max) + 1);
            }

            if (playerRoster != null) _playerUnits.AddRange(playerRoster);
            if (enemyWaves != null) _enemyUnits.AddRange(enemyWaves);

            bool hasNextWave = false;
            for (int i = 0; i < _enemyUnits.Count; i++)
            {
                if (_enemyUnits[i].IsQueuedNextWave) { hasNextWave = true; break; }
            }
            TotalWaves = hasNextWave ? 2 : 1;

            // Apply Labyrinth of Refrain hidden Support passive HP boosts + granted Support skills!
            ActiveFormation = BattleFormationResolver.Evaluate(_playerUnits);
            var grantedSupportSkills = new List<BattleSkillData>();
            for (int i = 0; i < _playerUnits.Count; i++)
            {
                var u = _playerUnits[i];
                if (u.IsHiddenSupport && u.SupportGrantedSkill != null)
                {
                    grantedSupportSkills.Add(u.SupportGrantedSkill);
                }
            }

            for (int i = 0; i < _playerUnits.Count; i++)
            {
                var u = _playerUnits[i];
                if (!u.IsActiveOnField) continue;
                u.ApplySupportMaxHpBoost(ActiveFormation.SupportMaxHpBonusPct);

                // Leader (or first active unit) receives unlocked Support Covenant skills!
                if (u.Species == FanMascotSpecies.Chu2u)
                {
                    for (int s = 0; s < grantedSupportSkills.Count; s++)
                    {
                        if (!u.Skills.Contains(grantedSupportSkills[s]))
                        {
                            u.Skills.Add(grantedSupportSkills[s]);
                        }
                    }
                }
            }

            BeginNewRound();
        }

        public bool IsWaitingForPlayerCommand =>
            Outcome == BattleOutcome.InProgress
            && CurrentActor != null
            && CurrentActor.Side == BattleSide.Player
            && CurrentActor.IsAlive;

        public List<BattleUnitState> GetActiveLivingUnits(BattleSide side)
        {
            var src = side == BattleSide.Player ? _playerUnits : _enemyUnits;
            var list = new List<BattleUnitState>();
            for (int i = 0; i < src.Count; i++)
            {
                if (src[i].IsActiveOnField && src[i].IsAlive) list.Add(src[i]);
            }
            return list;
        }

        public List<BattleUnitState> GetQueuedWaveEnemies()
        {
            var list = new List<BattleUnitState>();
            for (int i = 0; i < _enemyUnits.Count; i++)
            {
                if (_enemyUnits[i].IsQueuedNextWave && _enemyUnits[i].IsAlive) list.Add(_enemyUnits[i]);
            }
            return list;
        }

        public BattleUnitState GetActiveUnitAt(BattleSide side, BattleSlotCoord slot)
        {
            var src = side == BattleSide.Player ? _playerUnits : _enemyUnits;
            for (int i = 0; i < src.Count; i++)
            {
                if (src[i].IsActiveOnField && src[i].IsAlive && src[i].Slot == slot) return src[i];
            }
            return null;
        }

        public BattleSlotCoord GetDefaultTargetSlot(BattleSide targetSide)
        {
            var living = GetActiveLivingUnits(targetSide);
            for (int i = 0; i < living.Count; i++)
            {
                if (living[i].Slot.Row == BattleRowKind.Front) return living[i].Slot;
            }
            return living.Count > 0 ? living[0].Slot : new BattleSlotCoord(BattleRowKind.Front, 0);
        }

        public BattleActionRecord ExecutePlayerCommand(BattleSkillData skill, BattleSlotCoord primaryTargetSlot)
        {
            if (!IsWaitingForPlayerCommand || skill == null) return null;
            return ResolveAction(CurrentActor, skill, primaryTargetSlot);
        }

        public BattleActionRecord ExecuteCurrentEnemyTurn()
        {
            if (Outcome != BattleOutcome.InProgress || CurrentActor == null || CurrentActor.Side != BattleSide.Enemy)
            {
                return null;
            }

            var actor = CurrentActor;
            BattleSkillData chosenSkill = actor.Skills.Count > 0
                ? actor.Skills[_rngRange(0, actor.Skills.Count - 1)]
                : BattleSkillCatalog.EnemyGiantSlam;

            // Enemies weight toward targeting living Front row allies first (authentic DRPG front-line tanking!)
            var allies = GetActiveLivingUnits(BattleSide.Player);
            BattleSlotCoord targetSlot = new BattleSlotCoord(BattleRowKind.Front, 1);
            if (allies.Count > 0)
            {
                var frontAllies = new List<BattleUnitState>();
                for (int i = 0; i < allies.Count; i++)
                {
                    if (allies[i].Slot.Row == BattleRowKind.Front) frontAllies.Add(allies[i]);
                }

                bool pickFront = frontAllies.Count > 0 && (chosenSkill.IsMelee || _rngRange(0, 99) < 70);
                var pool = pickFront ? frontAllies : allies;
                targetSlot = pool[_rngRange(0, pool.Count - 1)].Slot;
            }

            return ResolveAction(actor, chosenSkill, targetSlot);
        }

        public bool TryFlee()
        {
            if (Outcome != BattleOutcome.InProgress) return false;
            Outcome = BattleOutcome.Fled;
            CurrentActor = null;
            OnBattleEnded?.Invoke(Outcome);
            return true;
        }

        private BattleActionRecord ResolveAction(BattleUnitState actor, BattleSkillData skill, BattleSlotCoord primarySlot)
        {
            // Fallback to basic attack if insufficient SP
            if (!actor.SpendSp(skill.SpCost))
            {
                skill = actor.Skills.Count > 0 ? actor.Skills[0] : BattleSkillCatalog.GuardAction;
                actor.SpendSp(skill.SpCost);
            }

            ActiveFormation = BattleFormationResolver.Evaluate(_playerUnits);

            var record = new BattleActionRecord
            {
                Actor = actor,
                Skill = skill,
                PrimarySlot = primarySlot
            };

            BattleSide targetSide = skill.TargetsAllies
                ? actor.Side
                : (actor.Side == BattleSide.Player ? BattleSide.Enemy : BattleSide.Player);

            if (skill.EffectKind == SkillEffectKind.Guard)
            {
                actor.IsGuarding = true;
                actor.RecoverSp(skill.FlatBonus);
                record.IsBuffOrGuard = true;
                record.AffectedUnits.Add(actor);
                record.Amounts.Add(skill.FlatBonus);
                record.SummaryLog = $"{actor.DisplayName} 进入防御蓄力，减伤并回复 {skill.FlatBonus} SP！";
            }
            else
            {
                var slots = BattleGridTargeting.ResolveTargetSlots(targetSide, skill.Pattern, primarySlot);
                var targets = new List<BattleUnitState>();
                for (int i = 0; i < slots.Count; i++)
                {
                    var u = GetActiveUnitAt(targetSide, slots[i]);
                    if (u != null && !targets.Contains(u)) targets.Add(u);
                }

                // If single target clicked an empty slot, snap cleanly to first living target on that side
                if (targets.Count == 0 && !skill.TargetsAllies)
                {
                    var living = GetActiveLivingUnits(targetSide);
                    if (living.Count > 0) targets.Add(living[0]);
                }

                if (skill.EffectKind == SkillEffectKind.Heal)
                {
                    record.IsHeal = true;
                    int totalHealed = 0;
                    for (int i = 0; i < targets.Count; i++)
                    {
                        int healAmt = (int)Math.Round(actor.BaseAttack * skill.PowerMultiplier) + skill.FlatBonus;
                        int actual = targets[i].Heal(healAmt);
                        record.AffectedUnits.Add(targets[i]);
                        record.Amounts.Add(actual);
                        totalHealed += actual;
                    }
                    record.SummaryLog = $"{actor.DisplayName} 发动「{skill.DisplayName}」，为 {targets.Count} 名队友回复合计 {totalHealed} HP！";
                }
                else if (skill.EffectKind == SkillEffectKind.BuffAttack || skill.EffectKind == SkillEffectKind.BuffDefense)
                {
                    record.IsBuffOrGuard = true;
                    int turns = Math.Max(1, skill.FlatBonus);
                    for (int i = 0; i < targets.Count; i++)
                    {
                        if (skill.EffectKind == SkillEffectKind.BuffAttack)
                            targets[i].ApplyAttackBuff(skill.PowerMultiplier, turns);
                        else
                            targets[i].ApplyDefenseBuff(skill.PowerMultiplier, turns);
                        record.AffectedUnits.Add(targets[i]);
                        record.Amounts.Add(turns);
                    }
                    string statName = skill.EffectKind == SkillEffectKind.BuffAttack ? "攻击力" : "防御力";
                    record.SummaryLog = $"{actor.DisplayName} 发动「{skill.DisplayName}」，提升 {targets.Count} 名队友{statName}（{turns}回合）！";
                }
                else
                {
                    // Physical or Signal Damage
                    int totalDmg = 0;
                    int defeats = 0;
                    bool playerHasFront = HasLivingInRow(BattleSide.Player, BattleRowKind.Front);
                    bool enemyHasFront = HasLivingInRow(BattleSide.Enemy, BattleRowKind.Front);

                    for (int i = 0; i < targets.Count; i++)
                    {
                        var tgt = targets[i];
                        int dmg = ComputeDamage(actor, tgt, skill, playerHasFront, enemyHasFront);
                        int dealt = tgt.TakeDamage(dmg);
                        record.AffectedUnits.Add(tgt);
                        record.Amounts.Add(dealt);
                        totalDmg += dealt;
                        if (!tgt.IsAlive) defeats++;
                    }

                    string defeatText = defeats > 0 ? $"（击破 {defeats} 体！）" : string.Empty;
                    record.SummaryLog = targets.Count == 1
                        ? $"{actor.DisplayName} 使用「{skill.DisplayName}」对 {targets[0].DisplayName} 造成 {totalDmg} 伤害！{defeatText}"
                        : $"{actor.DisplayName} 使用「{skill.DisplayName}」命中 {targets.Count} 个目标，总计 {totalDmg} 伤害！{defeatText}";
                }
            }

            // Check win / seamless multi-wave advance / defeat
            if (GetActiveLivingUnits(BattleSide.Player).Count == 0)
            {
                Outcome = BattleOutcome.Defeat;
                CurrentActor = null;
                OnActionResolved?.Invoke(record);
                OnBattleEnded?.Invoke(Outcome);
                return record;
            }

            if (GetActiveLivingUnits(BattleSide.Enemy).Count == 0)
            {
                if (PromoteNextWaveIfAny())
                {
                    record.TriggeredWaveAdvance = true;
                    record.SummaryLog += $" ★ 第 {CurrentWaveNumber} 波敌方从后排虚化格无缝压上！";
                    OnActionResolved?.Invoke(record);
                    OnWaveAdvanced?.Invoke(CurrentWaveNumber);
                    return record;
                }

                // All waves cleared -> Victory! Distribute EXP to BOTH active allies AND hidden Support fans!
                AwardVictoryExp();
                Outcome = BattleOutcome.Victory;
                CurrentActor = null;
                OnActionResolved?.Invoke(record);
                OnBattleEnded?.Invoke(Outcome);
                return record;
            }

            OnActionResolved?.Invoke(record);
            AdvanceTurnPointer();
            return record;
        }

        private int ComputeDamage(BattleUnitState actor, BattleUnitState target, BattleSkillData skill, bool playerHasFront, bool enemyHasFront)
        {
            float atk = actor.BaseAttack * actor.AttackBuffMultiplier;
            float def = target.BaseDefense * target.DefenseBuffMultiplier;

            if (actor.Side == BattleSide.Player)
            {
                if (skill.EffectKind == SkillEffectKind.PhysicalDamage)
                {
                    atk *= ActiveFormation.PhysicalAttackMult;
                }
                else if (skill.EffectKind == SkillEffectKind.SignalDamage)
                {
                    atk *= actor.Slot.Row == BattleRowKind.Back
                        ? ActiveFormation.BackSignalAttackMult
                        : (1f + ActiveFormation.SupportAttackBonusPct);
                }
            }

            // Classic DRPG Front/Back melee reach penalty
            float rowMod = 1f;
            if (skill.IsMelee)
            {
                if (actor.Slot.Row == BattleRowKind.Back) rowMod *= 0.75f;
                bool targetProtectedByFront = target.Slot.Row == BattleRowKind.Back
                    && (target.Side == BattleSide.Player ? playerHasFront : enemyHasFront);
                if (targetProtectedByFront) rowMod *= 0.72f;
            }

            float raw = Math.Max(4f, (atk * skill.PowerMultiplier + skill.FlatBonus) - def * 0.48f) * rowMod;

            // Player Front Row formation mitigation
            if (target.Side == BattleSide.Player && target.Slot.Row == BattleRowKind.Front)
            {
                raw *= ActiveFormation.FrontDamageTakenMult;
            }

            if (target.IsGuarding)
            {
                raw *= 0.55f;
            }

            // Small +/- 6% variance via injectable RNG
            float variance = _rngRange(94, 106) / 100f;
            return Math.Max(1, (int)Math.Round(raw * variance));
        }

        private bool HasLivingInRow(BattleSide side, BattleRowKind row)
        {
            var src = side == BattleSide.Player ? _playerUnits : _enemyUnits;
            for (int i = 0; i < src.Count; i++)
            {
                if (src[i].IsAlive && src[i].Slot.Row == row) return true;
            }
            return false;
        }

        private bool PromoteNextWaveIfAny()
        {
            var queued = GetQueuedWaveEnemies();
            if (queued.Count == 0) return false;

            CurrentWaveNumber++;
            for (int i = 0; i < queued.Count; i++)
            {
                var u = queued[i];
                BattleRowKind nextRow = u.Slot.Row == BattleRowKind.NextWaveFrontPreview
                    ? BattleRowKind.Front
                    : BattleRowKind.Back;
                u.Slot = new BattleSlotCoord(nextRow, u.Slot.Column);
            }

            // Refresh queue cleanly for the newly promoted wave without losing current round flow
            _roundTurnQueue.Clear();
            BeginNewRound(incrementRound: false);
            return true;
        }

        private void AwardVictoryExp()
        {
            int sum = 0;
            for (int i = 0; i < _enemyUnits.Count; i++)
            {
                sum += _enemyUnits[i].ExpReward;
            }
            TotalExpEarned = sum;

            // Labyrinth of Refrain rule: ALL living active allies AND ALL hidden Support fans gain full EXP!
            for (int i = 0; i < _playerUnits.Count; i++)
            {
                var u = _playerUnits[i];
                if (u.IsHiddenSupport || u.IsAlive)
                {
                    u.GrantExp(sum);
                }
            }
        }

        private void BeginNewRound(bool incrementRound = false)
        {
            if (incrementRound) RoundNumber++;
            ActiveFormation = BattleFormationResolver.Evaluate(_playerUnits);
            _roundTurnQueue.Clear();

            var participants = new List<BattleUnitState>();
            var activePlayers = GetActiveLivingUnits(BattleSide.Player);
            for (int i = 0; i < activePlayers.Count; i++)
            {
                var p = activePlayers[i];
                p.TickTurnStart();
                if (p.Slot.Row == BattleRowKind.Back && ActiveFormation.BackSpRegenPerTurn > 0)
                {
                    p.RecoverSp(ActiveFormation.BackSpRegenPerTurn);
                }
                participants.Add(p);
            }

            var activeEnemies = GetActiveLivingUnits(BattleSide.Enemy);
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                activeEnemies[i].TickTurnStart();
                participants.Add(activeEnemies[i]);
            }

            participants.Sort((a, b) =>
            {
                float spdA = a.BaseSpeed * (a.Side == BattleSide.Player ? ActiveFormation.SpeedMult : 1f);
                float spdB = b.BaseSpeed * (b.Side == BattleSide.Player ? ActiveFormation.SpeedMult : 1f);
                int cmp = spdB.CompareTo(spdA);
                if (cmp != 0) return cmp;
                return a.Side.CompareTo(b.Side); // Tie-break favors Player
            });

            for (int i = 0; i < participants.Count; i++)
            {
                _roundTurnQueue.Enqueue(participants[i]);
            }

            AdvanceTurnPointer();
        }

        private void AdvanceTurnPointer()
        {
            if (Outcome != BattleOutcome.InProgress)
            {
                CurrentActor = null;
                return;
            }

            while (_roundTurnQueue.Count > 0)
            {
                var next = _roundTurnQueue.Dequeue();
                if (next.IsAlive && next.IsActiveOnField)
                {
                    CurrentActor = next;
                    return;
                }
            }

            // Round exhausted -> start next round!
            BeginNewRound(incrementRound: true);
        }
    }
}
