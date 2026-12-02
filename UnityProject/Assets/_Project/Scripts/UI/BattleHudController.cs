using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Core;
using Chu2uDungeon.Presentation;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// High-resolution right-side Battle Command Dock that seamlessly swaps with the M2 Map Dock on encounter.
    /// Displays:
    /// - Encounter title, wave progress, active Formation bonus, and hidden Support fan summary
    /// - Interactive 6x2 Enemy Grid selector synchronized 1:1 with 3D glowing floor highlights
    /// - 4 Active Party status cards (HP/SP bars + Front/Back badges + acting highlight)
    /// - Skill command buttons (with SP cost & grid target pattern), Confirm/Guard/Flee, and Victory EXP breakdown
    /// </summary>
    public class BattleHudController : MonoBehaviour
    {
        [Header("Dock Panels & Flow")]
        [SerializeField] private BattleFlowController battleFlow;
        [SerializeField] private GameObject explorationMapDock;
        [SerializeField] private GameObject battleCommandDock;

        [Header("Header & Formation")]
        [SerializeField] private UnityEngine.UI.Text titleLabel;
        [SerializeField] private UnityEngine.UI.Text formationLabel;
        [SerializeField] private UnityEngine.UI.Text enemyGridHeaderLabel;

        [Header("Interactive 6x2 Enemy Grid Buttons (0..5 = Back Row, 6..11 = Front Row)")]
        [SerializeField] private UnityEngine.UI.Button[] enemySlotButtons;
        [SerializeField] private UnityEngine.UI.Text[] enemySlotLabels;

        [Header("Party Status Cards (4 Active Allies) & Hidden Support Strip")]
        [SerializeField] private GameObject[] allyCardRoots;
        [SerializeField] private UnityEngine.UI.Text[] allyCardNameLabels;
        [SerializeField] private UnityEngine.UI.Text[] allyCardStatLabels;
        [SerializeField] private UnityEngine.UI.Image[] allyHpFillImages;
        [SerializeField] private UnityEngine.UI.Image[] allySpFillImages;
        [SerializeField] private UnityEngine.UI.Text hiddenSupportSummaryLabel;

        [Header("Command Deck & Outcome Panel")]
        [SerializeField] private GameObject commandDeckRoot;
        [SerializeField] private UnityEngine.UI.Text actorPromptLabel;
        [SerializeField] private UnityEngine.UI.Button[] skillButtons;
        [SerializeField] private UnityEngine.UI.Text[] skillButtonLabels;
        [SerializeField] private UnityEngine.UI.Button confirmBtn;
        [SerializeField] private UnityEngine.UI.Button guardBtn;
        [SerializeField] private UnityEngine.UI.Button fleeBtn;

        [SerializeField] private GameObject outcomePanelRoot;
        [SerializeField] private UnityEngine.UI.Text outcomeSummaryLabel;
        [SerializeField] private UnityEngine.UI.Button returnToDungeonBtn;

        [Header("Bottom Description & Combat Log")]
        [SerializeField] private UnityEngine.UI.Text skillDescLabel;
        [SerializeField] private UnityEngine.UI.Text battleLogLabel;

        private bool _listenersWired;

        private static readonly Color SlotEmptyColor    = new Color(0.11f, 0.14f, 0.20f, 1f);
        private static readonly Color SlotEnemyColor    = new Color(0.36f, 0.18f, 0.24f, 1f);
        private static readonly Color SlotBossColor     = new Color(0.52f, 0.16f, 0.22f, 1f);
        private static readonly Color SlotTargetedColor = new Color(0.46f, 0.44f, 0.20f, 1f);
        private static readonly Color SkillIdleColor    = new Color(0.17f, 0.21f, 0.29f, 1f);
        private static readonly Color SkillActiveColor  = new Color(0.30f, 0.37f, 0.24f, 1f);
        private static readonly Color SkillLockedColor  = new Color(0.12f, 0.14f, 0.18f, 0.70f);
        private static readonly Color CardIdleColor     = new Color(0.14f, 0.18f, 0.25f, 1f);
        private static readonly Color CardActingColor   = new Color(0.24f, 0.30f, 0.22f, 1f);

        public void ConfigureAll(
            BattleFlowController flow,
            GameObject mapDock,
            GameObject battleDock,
            UnityEngine.UI.Text title,
            UnityEngine.UI.Text formation,
            UnityEngine.UI.Text enemyHeader,
            UnityEngine.UI.Button[] eSlotBtns,
            UnityEngine.UI.Text[] eSlotLbls,
            GameObject[] cardRoots,
            UnityEngine.UI.Text[] cardNames,
            UnityEngine.UI.Text[] cardStats,
            UnityEngine.UI.Image[] hpFills,
            UnityEngine.UI.Image[] spFills,
            UnityEngine.UI.Text supportLbl,
            GameObject cmdRoot,
            UnityEngine.UI.Text actorLbl,
            UnityEngine.UI.Button[] skBtns,
            UnityEngine.UI.Text[] skLbls,
            UnityEngine.UI.Button confirm,
            UnityEngine.UI.Button guard,
            UnityEngine.UI.Button flee,
            GameObject outRoot,
            UnityEngine.UI.Text outSummary,
            UnityEngine.UI.Button returnBtn,
            UnityEngine.UI.Text descLbl,
            UnityEngine.UI.Text logLbl)
        {
            battleFlow = flow;
            explorationMapDock = mapDock;
            battleCommandDock = battleDock;
            titleLabel = title;
            formationLabel = formation;
            enemyGridHeaderLabel = enemyHeader;
            enemySlotButtons = eSlotBtns;
            enemySlotLabels = eSlotLbls;
            allyCardRoots = cardRoots;
            allyCardNameLabels = cardNames;
            allyCardStatLabels = cardStats;
            allyHpFillImages = hpFills;
            allySpFillImages = spFills;
            hiddenSupportSummaryLabel = supportLbl;
            commandDeckRoot = cmdRoot;
            actorPromptLabel = actorLbl;
            skillButtons = skBtns;
            skillButtonLabels = skLbls;
            confirmBtn = confirm;
            guardBtn = guard;
            fleeBtn = flee;
            outcomePanelRoot = outRoot;
            outcomeSummaryLabel = outSummary;
            returnToDungeonBtn = returnBtn;
            skillDescLabel = descLbl;
            battleLogLabel = logLbl;
        }

        private void OnEnable()
        {
            if (battleFlow != null)
            {
                battleFlow.OnBattleModeChanged += HandleBattleModeChanged;
                battleFlow.OnBattleStateUpdated += RefreshBattleUi;
            }
        }

        private void OnDisable()
        {
            if (battleFlow != null)
            {
                battleFlow.OnBattleModeChanged -= HandleBattleModeChanged;
                battleFlow.OnBattleStateUpdated -= RefreshBattleUi;
            }
        }

        private void Start()
        {
            WireButtonsOnce();
            HandleBattleModeChanged(battleFlow != null && battleFlow.InBattle);
        }

        private void WireButtonsOnce()
        {
            if (_listenersWired) return;
            _listenersWired = true;

            if (enemySlotButtons != null)
            {
                for (int i = 0; i < enemySlotButtons.Length && i < 12; i++)
                {
                    BattleRowKind row = i < 6 ? BattleRowKind.Back : BattleRowKind.Front;
                    int col = i % 6;
                    var slot = new BattleSlotCoord(row, col);
                    if (enemySlotButtons[i] != null)
                    {
                        enemySlotButtons[i].onClick.AddListener(() =>
                        {
                            if (battleFlow == null || !battleFlow.CanAcceptPlayerInput) return;
                            if (battleFlow.SelectedTargetSlot == slot)
                            {
                                battleFlow.ConfirmCurrentPlayerAction();
                            }
                            else
                            {
                                battleFlow.SelectTargetSlot(slot);
                            }
                        });
                    }
                }
            }

            if (skillButtons != null)
            {
                for (int i = 0; i < skillButtons.Length; i++)
                {
                    int idx = i;
                    if (skillButtons[i] != null)
                    {
                        skillButtons[i].onClick.AddListener(() => battleFlow?.SelectSkillIndex(idx));
                    }
                }
            }

            if (confirmBtn != null)         confirmBtn.onClick.AddListener(() => battleFlow?.ConfirmCurrentPlayerAction());
            if (guardBtn != null)           guardBtn.onClick.AddListener(() => battleFlow?.ExecuteGuardForCurrentActor());
            if (fleeBtn != null)            fleeBtn.onClick.AddListener(() => battleFlow?.FleeBattle());
            if (returnToDungeonBtn != null) returnToDungeonBtn.onClick.AddListener(() => battleFlow?.ExitBattleToDungeon());
        }

        private void HandleBattleModeChanged(bool inBattle)
        {
            if (explorationMapDock != null) explorationMapDock.SetActive(!inBattle);
            if (battleCommandDock != null)  battleCommandDock.SetActive(inBattle);
            if (inBattle) RefreshBattleUi();
        }

        public void RefreshBattleUi()
        {
            if (battleFlow == null || !battleFlow.InBattle || battleFlow.Engine == null) return;
            var engine = battleFlow.Engine;
            var form = engine.ActiveFormation;

            if (titleLabel != null)
            {
                titleLabel.text = $"{engine.EncounterTitle}   [波次 {engine.CurrentWaveNumber}/{engine.TotalWaves}]";
            }

            if (formationLabel != null)
            {
                formationLabel.text = $"阵型: {form.DisplayName} ({form.BonusSummary}) | 支援 {form.ActiveSupportCount}/4";
            }

            int ghostCount = engine.GetQueuedWaveEnemies().Count;
            if (enemyGridHeaderLabel != null)
            {
                string ghostText = ghostCount > 0
                    ? $"后排虚化连战波待命: {ghostCount} 体"
                    : "当前已是最终波次";
                enemyGridHeaderLabel.text = $"敌方 6×2 活跃格（点击选格/双击释放） · {ghostText}";
            }

            // Highlight affected enemy slots matching selected skill pattern
            List<BattleSlotCoord> previewEnemySlots = null;
            if (battleFlow.SelectedSkill != null && !battleFlow.SelectedSkill.TargetsAllies && engine.IsWaitingForPlayerCommand)
            {
                previewEnemySlots = BattleGridTargeting.ResolveTargetSlots(BattleSide.Enemy, battleFlow.SelectedSkill.Pattern, battleFlow.SelectedTargetSlot);
            }

            if (enemySlotButtons != null && enemySlotLabels != null)
            {
                for (int i = 0; i < enemySlotButtons.Length && i < 12; i++)
                {
                    BattleRowKind row = i < 6 ? BattleRowKind.Back : BattleRowKind.Front;
                    int col = i % 6;
                    var slot = new BattleSlotCoord(row, col);
                    var enemy = engine.GetActiveUnitAt(BattleSide.Enemy, slot);

                    bool isTargeted = previewEnemySlots != null && previewEnemySlots.Contains(slot);
                    var img = enemySlotButtons[i] != null ? enemySlotButtons[i].GetComponent<UnityEngine.UI.Image>() : null;
                    var outline = enemySlotButtons[i] != null ? enemySlotButtons[i].GetComponent<UnityEngine.UI.Outline>() : null;

                    if (img != null)
                    {
                        if (isTargeted) img.color = SlotTargetedColor;
                        else if (enemy == null) img.color = SlotEmptyColor;
                        else img.color = enemy.IsBossOrFoe ? SlotBossColor : SlotEnemyColor;
                    }
                    if (outline != null) outline.enabled = isTargeted;

                    if (enemySlotLabels[i] != null)
                    {
                        string rowPrefix = row == BattleRowKind.Front ? "前" : "后";
                        if (enemy != null)
                        {
                            string shortName = enemy.DisplayName.Length > 4 ? enemy.DisplayName.Substring(0, 4) : enemy.DisplayName;
                            enemySlotLabels[i].text = $"{shortName}\n{enemy.Hp}/{enemy.MaxHp}";
                            enemySlotLabels[i].color = Chu2uPalette.UiTextLight;
                        }
                        else
                        {
                            enemySlotLabels[i].text = $"{rowPrefix}{col + 1}\n·";
                            enemySlotLabels[i].color = new Color(0.45f, 0.50f, 0.60f, 0.75f);
                        }
                    }
                }
            }

            // Refresh 4 Active Party Status Cards + Hidden Support strip
            var activeAllies = new List<BattleUnitState>();
            var supportNames = new List<string>();
            for (int i = 0; i < engine.PlayerUnits.Count; i++)
            {
                var u = engine.PlayerUnits[i];
                if (u.IsHiddenSupport)
                {
                    string bonus = u.SupportAttackBonusPct > 0f ? $"+{Mathf.RoundToInt(u.SupportAttackBonusPct * 100)}%" + "攻" : $"+{Mathf.RoundToInt(u.SupportMaxHpBonusPct * 100)}%" + "HP";
                    supportNames.Add($"{u.DisplayName}({bonus})");
                }
                else
                {
                    activeAllies.Add(u);
                }
            }

            if (allyCardRoots != null)
            {
                for (int i = 0; i < allyCardRoots.Length; i++)
                {
                    bool hasAlly = i < activeAllies.Count;
                    if (allyCardRoots[i] != null) allyCardRoots[i].SetActive(hasAlly);
                    if (!hasAlly) continue;

                    var ally = activeAllies[i];
                    bool isActing = engine.CurrentActor == ally && engine.Outcome == BattleOutcome.InProgress;
                    var bg = allyCardRoots[i].GetComponent<UnityEngine.UI.Image>();
                    var outline = allyCardRoots[i].GetComponent<UnityEngine.UI.Outline>();
                    if (bg != null) bg.color = isActing ? CardActingColor : CardIdleColor;
                    if (outline != null) outline.enabled = isActing;

                    string rowTag = ally.Slot.Row == BattleRowKind.Front ? "前排" : "后排";
                    string buffTag = (ally.AttackBuffTurns > 0 ? " 攻↑" : string.Empty) + (ally.DefenseBuffTurns > 0 ? " 防↑" : string.Empty) + (ally.IsGuarding ? " 守" : string.Empty);
                    if (allyCardNameLabels != null && i < allyCardNameLabels.Length && allyCardNameLabels[i] != null)
                    {
                        allyCardNameLabels[i].text = $"{ally.DisplayName} [{rowTag}]{buffTag}";
                        allyCardNameLabels[i].color = ally.IsAlive ? (isActing ? Chu2uPalette.UiAccentLime : Chu2uPalette.UiTextLight) : Chu2uPalette.RadarDangerRed;
                    }
                    if (allyCardStatLabels != null && i < allyCardStatLabels.Length && allyCardStatLabels[i] != null)
                    {
                        allyCardStatLabels[i].text = $"HP {ally.Hp}/{ally.MaxHp}   SP {ally.Sp}/{ally.MaxSp}";
                    }
                    if (allyHpFillImages != null && i < allyHpFillImages.Length && allyHpFillImages[i] != null)
                    {
                        float ratio = Mathf.Clamp01(ally.Hp / (float)Mathf.Max(1, ally.MaxHp));
                        allyHpFillImages[i].rectTransform.anchorMax = new Vector2(ratio, 1f);
                        allyHpFillImages[i].color = ratio < 0.35f ? Chu2uPalette.RadarDangerRed : Chu2uPalette.RadarSafeGreen;
                    }
                    if (allySpFillImages != null && i < allySpFillImages.Length && allySpFillImages[i] != null)
                    {
                        float spRatio = ally.MaxSp > 0 ? Mathf.Clamp01(ally.Sp / (float)ally.MaxSp) : 0f;
                        allySpFillImages[i].rectTransform.anchorMax = new Vector2(spRatio, 1f);
                    }
                }
            }

            if (hiddenSupportSummaryLabel != null)
            {
                string supText = supportNames.Count > 0 ? string.Join(" · ", supportNames) : "无";
                hiddenSupportSummaryLabel.text = $"隐藏支援位 (不占场·同获经验): {supText}";
            }

            // Outcome vs Active Command Deck
            bool finished = engine.Outcome != BattleOutcome.InProgress;
            if (commandDeckRoot != null)  commandDeckRoot.SetActive(!finished);
            if (outcomePanelRoot != null) outcomePanelRoot.SetActive(finished);

            if (finished)
            {
                if (outcomeSummaryLabel != null)
                {
                    if (engine.Outcome == BattleOutcome.Victory)
                    {
                        outcomeSummaryLabel.text =
                            $"★ 战斗胜利！清除了全部 {engine.TotalWaves} 波异常宇宙猫！\n" +
                            $"出战小队与 {form.ActiveSupportCount} 名隐藏支援粉丝均获得 +{engine.TotalExpEarned} EXP！";
                        outcomeSummaryLabel.color = Chu2uPalette.UiAccentLime;
                    }
                    else
                    {
                        outcomeSummaryLabel.text = "小队信号中断……点击下方按钮返回迷宫重整队形。";
                        outcomeSummaryLabel.color = Chu2uPalette.RadarDangerRed;
                    }
                }
            }
            else
            {
                bool playerTurn = battleFlow.CanAcceptPlayerInput;
                var actor = engine.CurrentActor;
                if (actorPromptLabel != null)
                {
                    actorPromptLabel.text = playerTurn && actor != null
                        ? $"当前行动：【{actor.DisplayName}】  (1-5选技 · A/D换格 · Space释放)"
                        : (actor != null ? $"敌方行动中：【{actor.DisplayName}】..." : "连战波次进场中...");
                }

                if (skillButtons != null && skillButtonLabels != null)
                {
                    var skills = (actor != null && actor.Side == BattleSide.Player) ? actor.Skills : null;
                    for (int i = 0; i < skillButtons.Length; i++)
                    {
                        bool hasSkill = skills != null && i < skills.Count;
                        if (skillButtons[i] != null) skillButtons[i].gameObject.SetActive(hasSkill);
                        if (!hasSkill) continue;

                        var sk = skills[i];
                        bool canAfford = actor.Sp >= sk.SpCost;
                        bool isSel = battleFlow.SelectedSkill == sk;
                        skillButtons[i].interactable = playerTurn && canAfford;

                        var bg = skillButtons[i].GetComponent<UnityEngine.UI.Image>();
                        var ol = skillButtons[i].GetComponent<UnityEngine.UI.Outline>();
                        if (bg != null) bg.color = !canAfford ? SkillLockedColor : (isSel ? SkillActiveColor : SkillIdleColor);
                        if (ol != null) ol.enabled = isSel;

                        string spTag = sk.SpCost > 0 ? $"{sk.SpCost}SP" : "0SP";
                        skillButtonLabels[i].text = $"[{i + 1}] {sk.DisplayName}\n{sk.PatternShortLabel()} · {spTag}";
                        skillButtonLabels[i].color = canAfford ? Chu2uPalette.UiTextLight : new Color(0.55f, 0.58f, 0.65f, 1f);
                    }
                }

                if (confirmBtn != null) confirmBtn.interactable = playerTurn && battleFlow.SelectedSkill != null;
                if (guardBtn != null)   guardBtn.interactable = playerTurn;
                if (fleeBtn != null)    fleeBtn.interactable = true;
            }

            if (skillDescLabel != null)
            {
                skillDescLabel.text = battleFlow.SelectedSkill != null && !finished
                    ? $"技能说明：{battleFlow.SelectedSkill.DisplayName} — {battleFlow.SelectedSkill.Description}"
                    : "提示：可按 [B] 测试2波连战，[Shift+B] 测试巨型 FOE 强敌战！";
            }

            if (battleLogLabel != null)
            {
                battleLogLabel.text = battleFlow.LatestBattleLog;
            }
        }
    }
}
