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

    public struct CtbGaugeSnapshot
    {
        public BattleUnitState Unit;
        public float NormalizedGauge; // 0.0 -> 1.0 (ACT)
        public float EffectiveSpeed;
        public bool IsCurrentActor;
    }

    /// <summary>
    /// Pure C# True CTB (Conditional Turn-Based / Catch-Up & Overtake) battle engine supporting:
    /// - Continuous ActionGauge (0..100) driven by EffectiveSpeed so fast units genuinely overtake slow units
    /// - Guard quick-recovery (+25 CTB gauge boost) and speed/gauge modifiers
    /// - Player 4 Front + 4 Back + 4 hidden Support slots (stat passives + unlocked Support skills + EXP gain)
    /// - Dynamic Formation Synergy bonuses + in-battle Bag consumable usage
    /// - Enemy 6x2 active rows + 6x2 ghosted next-wave queue with seamless zero-cut wave advancement
    /// - Grid-based target patterns (Single, EntireRow, ColumnPierce, CrossAdjacent, AllSide)
    /// </summary>
    public class BattleEngine
    {
        public const float CtbThreshold = 100f;
        public const float GuardCtbBoost = 25f;

        public string EncounterTitle { get; }
        public int CurrentWaveNumber { get; private set; } = 1;
        public int TotalWaves { get; }
        public int TotalActionsTaken { get; private set; }
        public float LastCtbStepDuration { get; private set; }
        public int RoundNumber => 1 + (TotalActionsTaken / 4);
        public BattleOutcome Outcome { get; private set; } = BattleOutcome.InProgress;
        public int TotalExpEarned { get; private set; }

        private readonly List<BattleUnitState> _playerUnits = new List<BattleUnitState>();
        private readonly List<BattleUnitState> _enemyUnits = new List<BattleUnitState>();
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

            // Apply Labyrinth of Refrain 1-to-1 directed Support pairing + Oshi Resonance boosts!
            ActiveFormation = BattleFormationResolver.Evaluate(_playerUnits);
            var activePlayerList = new List<BattleUnitState>(4);
            var supportPlayerList = new List<BattleUnitState>(4);
            for (int i = 0; i < _playerUnits.Count; i++)
            {
                var u = _playerUnits[i];
                u.ActionGauge = 0f;
                if (u.Side != BattleSide.Player) continue;
                if (u.IsHiddenSupport) supportPlayerList.Add(u);
                else if (u.IsActiveOnField) activePlayerList.Add(u);
            }

            for (int s = 0; s < supportPlayerList.Count; s++)
            {
                var sup = supportPlayerList[s];
                var pairedActive = BattleFormationResolver.FindPairedActive(activePlayerList, sup, s);
                if (pairedActive == null) continue;
                int pairIdx = sup.PairSlotIndex >= 0 ? sup.PairSlotIndex : sup.Slot.Column;
                var pairBonus = OshiResonanceResolver.EvaluateBattleUnitPair(pairIdx, pairedActive, sup);
                pairedActive.ApplyDirectedSupportPair(pairBonus);
            }

            for (int i = 0; i < _enemyUnits.Count; i++)
            {
                _enemyUnits[i].ActionGauge = 0f;
            }

            AdvanceCtbToNextActor();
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

        /// <summary>
        /// Uses a consumable item from the shared PartyInventoryModel as the current CTB player actor's turn.
        /// </summary>
        public BattleActionRecord ExecutePlayerItem(PartyInventoryModel inventory, PartyItemKind itemKind, BattleUnitState targetAlly = null)
        {
            if (!IsWaitingForPlayerCommand || inventory == null) return null;
            var entry = inventory.GetItem(itemKind);
            if (entry == null || entry.Quantity <= 0) return null;

            var actor = CurrentActor;
            ActiveFormation = BattleFormationResolver.Evaluate(_playerUnits);

            var livingAllies = GetActiveLivingUnits(BattleSide.Player);
            if (targetAlly == null || !targetAlly.IsAlive || !targetAlly.IsActiveOnField)
            {
                targetAlly = actor;
            }

            var record = new BattleActionRecord
            {
                Actor = actor,
                Skill = new BattleSkillData
                {
                    Id = $"item_{itemKind}",
                    DisplayName = entry.DisplayName,
                    Description = entry.Description,
                    TargetsAllies = true,
                    Pattern = entry.TargetsAllAllies ? TargetPattern.AllSide : TargetPattern.SingleUnit,
                    EffectKind = itemKind == PartyItemKind.SmokeFlare ? SkillEffectKind.BuffDefense : SkillEffectKind.Heal
                },
                PrimarySlot = targetAlly.Slot
            };

            inventory.ConsumeItem(itemKind);

            if (itemKind == PartyItemKind.MintCandy)
            {
                int healed = targetAlly.Heal(45);
                record.IsHeal = true;
                record.AffectedUnits.Add(targetAlly);
                record.Amounts.Add(healed);
                record.SummaryLog = $"{actor.DisplayName} 递出「{entry.DisplayName}」，为 {targetAlly.DisplayName} 回复 {healed} HP！";
            }
            else if (itemKind == PartyItemKind.StardustSoda)
            {
                int before = targetAlly.Sp;
                targetAlly.RecoverSp(15);
                int gain = targetAlly.Sp - before;
                record.IsBuffOrGuard = true;
                record.AffectedUnits.Add(targetAlly);
                record.Amounts.Add(gain);
                record.SummaryLog = $"{actor.DisplayName} 使用「{entry.DisplayName}」，为 {targetAlly.DisplayName} 恢复 {gain} SP！";
            }
            else
            {
                record.IsBuffOrGuard = true;
                for (int i = 0; i < livingAllies.Count; i++)
                {
                    var ally = livingAllies[i];
                    ally.ApplyDefenseBuff(0.25f, 2);
                    if (ally != actor)
                    {
                        ally.ActionGauge = Math.Min(CtbThreshold - 1f, ally.ActionGauge + 15f);
                    }
                    record.AffectedUnits.Add(ally);
                    record.Amounts.Add(2);
                }
                record.SummaryLog = $"{actor.DisplayName} 投掷「{entry.DisplayName}」，全队防御 +25% 且行动进度提前 +15%！";
            }

            CompleteActorCtbTurn(actor, postActionGaugeBonus: 12f);
            OnActionResolved?.Invoke(record);
            AdvanceCtbToNextActor();
            return record;
        }

        /// <summary>
        /// Live CTB gauge snapshot for rendering every living unit along the top 0% -> 100% [ACT] race bar.
        /// </summary>
        public List<CtbGaugeSnapshot> GetLiveCtbSnapshot()
        {
            ActiveFormation = BattleFormationResolver.Evaluate(_playerUnits);
            var list = new List<CtbGaugeSnapshot>();

            void AddSide(List<BattleUnitState> units)
            {
                for (int i = 0; i < units.Count; i++)
                {
                    var u = units[i];
                    if (!u.IsActiveOnField || !u.IsAlive) continue;
                    list.Add(new CtbGaugeSnapshot
                    {
                        Unit = u,
                        NormalizedGauge = Math.Clamp(u.ActionGauge / CtbThreshold, 0f, 1f),
                        EffectiveSpeed = u.GetEffectiveSpeed(ActiveFormation.SpeedMult),
                        IsCurrentActor = u == CurrentActor
                    });
                }
            }

            AddSide(_playerUnits);
            AddSide(_enemyUnits);

            list.Sort((a, b) =>
            {
                if (a.IsCurrentActor != b.IsCurrentActor) return a.IsCurrentActor ? -1 : 1;
                int g = b.NormalizedGauge.CompareTo(a.NormalizedGauge);
                if (g != 0) return g;
                int s = b.EffectiveSpeed.CompareTo(a.EffectiveSpeed);
                if (s != 0) return s;
                return a.Unit.Side.CompareTo(b.Unit.Side);
            });
            return list;
        }

        /// <summary>
        /// Non-mutating CTB turn order lookahead simulating the next maxCount actions (including genuine speed overtakes!).
        /// </summary>
        public List<BattleUnitState> PredictUpcomingOrder(int maxCount = 6)
        {
            var result = new List<BattleUnitState>();
            if (Outcome != BattleOutcome.InProgress || maxCount <= 0) return result;

            ActiveFormation = BattleFormationResolver.Evaluate(_playerUnits);
            var active = GetAllActiveLivingUnits();
            if (active.Count == 0) return result;

            var simGauges = new float[active.Count];
            var simSpeeds = new float[active.Count];
            for (int i = 0; i < active.Count; i++)
            {
                simGauges[i] = active[i].ActionGauge;
                simSpeeds[i] = active[i].GetEffectiveSpeed(ActiveFormation.SpeedMult);
            }

            for (int step = 0; step < maxCount; step++)
            {
                int winnerIdx = -1;
                float minDt = float.MaxValue;

                for (int i = 0; i < active.Count; i++)
                {
                    float remaining = Math.Max(0f, CtbThreshold - simGauges[i]);
                    float dt = remaining / simSpeeds[i];
                    if (winnerIdx < 0 || dt < minDt - 0.0001f ||
                        (Math.Abs(dt - minDt) <= 0.0001f && CompareTieBreak(active[i], active[winnerIdx], ActiveFormation.SpeedMult) < 0))
                    {
                        minDt = dt;
                        winnerIdx = i;
                    }
                }

                if (winnerIdx < 0) break;
                if (minDt > 0f)
                {
                    for (int i = 0; i < active.Count; i++)
                    {
                        simGauges[i] += simSpeeds[i] * minDt;
                    }
                }

                result.Add(active[winnerIdx]);
                simGauges[winnerIdx] = Math.Max(0f, simGauges[winnerIdx] - CtbThreshold);
            }

            return result;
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

            float postActionBoost = 0f;
            if (skill.EffectKind == SkillEffectKind.Guard)
            {
                actor.IsGuarding = true;
                actor.RecoverSp(skill.FlatBonus);
                postActionBoost = GuardCtbBoost;
                record.IsBuffOrGuard = true;
                record.AffectedUnits.Add(actor);
                record.Amounts.Add(skill.FlatBonus);
                record.SummaryLog = $"{actor.DisplayName} 进入防御蓄力，减伤、回复 {skill.FlatBonus} SP 且行动条 +{(int)GuardCtbBoost}%！";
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
                        int healAmt = (int)Math.Round(actor.EffectiveAttack * skill.PowerMultiplier) + skill.FlatBonus;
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

            // Reset actor's CTB gauge (plus any Guard/quick-action boost) and count action!
            CompleteActorCtbTurn(actor, postActionBoost);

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
            AdvanceCtbToNextActor();
            return record;
        }

        private int ComputeDamage(BattleUnitState actor, BattleUnitState target, BattleSkillData skill, bool playerHasFront, bool enemyHasFront)
        {
            float atk = actor.EffectiveAttack * actor.AttackBuffMultiplier;
            float def = target.EffectiveDefense * target.DefenseBuffMultiplier;

            if (actor.Side == BattleSide.Player)
            {
                if (skill.EffectKind == SkillEffectKind.PhysicalDamage)
                {
                    atk *= ActiveFormation.PhysicalAttackMult * (1f + actor.PairAttackBonusPct);
                }
                else if (skill.EffectKind == SkillEffectKind.SignalDamage)
                {
                    float baseSignal = actor.Slot.Row == BattleRowKind.Back
                        ? ActiveFormation.BackSignalAttackMult
                        : (1f + ActiveFormation.SupportAttackBonusPct);
                    atk *= baseSignal * (1f + actor.PairSignalAttackBonusPct);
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
                // Newly promoted enemies enter the CTB track smoothly from 18..42% without wiping allies' gauges!
                u.ActionGauge = 18f + (i * 9f) % 27f;
            }

            AdvanceCtbToNextActor();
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

        private void CompleteActorCtbTurn(BattleUnitState actor, float postActionGaugeBonus)
        {
            TotalActionsTaken++;
            if (actor == null) return;
            float overflow = Math.Max(0f, actor.ActionGauge - CtbThreshold);
            actor.ActionGauge = Math.Clamp(overflow + postActionGaugeBonus, 0f, CtbThreshold - 1f);
        }

        private List<BattleUnitState> GetAllActiveLivingUnits()
        {
            var all = new List<BattleUnitState>();
            for (int i = 0; i < _playerUnits.Count; i++)
            {
                if (_playerUnits[i].IsActiveOnField && _playerUnits[i].IsAlive) all.Add(_playerUnits[i]);
            }
            for (int i = 0; i < _enemyUnits.Count; i++)
            {
                if (_enemyUnits[i].IsActiveOnField && _enemyUnits[i].IsAlive) all.Add(_enemyUnits[i]);
            }
            return all;
        }

        private static int CompareTieBreak(BattleUnitState a, BattleUnitState b, float formationSpeedMult)
        {
            int spd = b.GetEffectiveSpeed(formationSpeedMult).CompareTo(a.GetEffectiveSpeed(formationSpeedMult));
            if (spd != 0) return spd;
            int side = a.Side.CompareTo(b.Side); // Player wins ties
            if (side != 0) return side;
            int row = a.Slot.Row.CompareTo(b.Slot.Row);
            if (row != 0) return row;
            return a.Slot.Column.CompareTo(b.Slot.Column);
        }

        /// <summary>
        /// True Catch-Up & Overtake CTB stepper:
        /// Advances continuous time dt = min((100 - gauge) / EffectiveSpeed) across all living active combatants
        /// until the fastest-arriving unit hits 100%. Faster units genuinely overtake slower units!
        /// </summary>
        private void AdvanceCtbToNextActor()
        {
            if (Outcome != BattleOutcome.InProgress)
            {
                CurrentActor = null;
                return;
            }

            ActiveFormation = BattleFormationResolver.Evaluate(_playerUnits);
            var participants = GetAllActiveLivingUnits();
            for (int i = 0; i < participants.Count; i++)
                participants[i].PreviousActionGauge = participants[i].ActionGauge;
            if (participants.Count == 0)
            {
                CurrentActor = null;
                return;
            }

            BattleUnitState winner = null;
            float minDt = float.MaxValue;
            for (int i = 0; i < participants.Count; i++)
            {
                var u = participants[i];
                float spd = u.GetEffectiveSpeed(ActiveFormation.SpeedMult);
                float remaining = Math.Max(0f, CtbThreshold - u.ActionGauge);
                float dt = remaining / spd;

                if (winner == null || dt < minDt - 0.0001f ||
                    (Math.Abs(dt - minDt) <= 0.0001f && CompareTieBreak(u, winner, ActiveFormation.SpeedMult) < 0))
                {
                    minDt = dt;
                    winner = u;
                }
            }

            if (winner == null)
            {
                CurrentActor = null;
                return;
            }

            if (minDt > 0f)
            {
                LastCtbStepDuration = minDt;
                for (int i = 0; i < participants.Count; i++)
                {
                    var u = participants[i];
                    u.ActionGauge = Math.Min(CtbThreshold, u.ActionGauge + u.GetEffectiveSpeed(ActiveFormation.SpeedMult) * minDt);
                }
            }
            else
            {
                LastCtbStepDuration = 0f;
            }

            winner.ActionGauge = CtbThreshold;
            winner.TickTurnStart();
            if (winner.Side == BattleSide.Player)
            {
                if (winner.Slot.Row == BattleRowKind.Back && ActiveFormation.BackSpRegenPerTurn > 0)
                {
                    winner.RecoverSp(ActiveFormation.BackSpRegenPerTurn);
                }
                if (winner.PairSpRegenPerTurn > 0)
                {
                    winner.RecoverSp(winner.PairSpRegenPerTurn);
                }
                if (winner.PairHpRegenPctPerTurn > 0f && winner.IsAlive)
                {
                    int regenHp = Math.Max(1, (int)Math.Round(winner.MaxHp * winner.PairHpRegenPctPerTurn));
                    winner.Heal(regenHp);
                }
            }

            CurrentActor = winner;
        }
    }
}
