using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Core;
using Chu2uDungeon.Presentation;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// Full-Viewport Etrian Odyssey / Labyrinth of Refrain style Battle HUD:
    /// - Expands PixelDungeonViewport from 66% split-screen -> 100% full widescreen battle view!
    /// - Bottom-Center: 4-member Party Status Bar with generated chibi head portraits, HP/SP bars & active-turn lift!
    /// - Top-Center: compact fading combat-log queue (entries fade naturally after ~4.5s) + click-to-expand full History Drawer!
    /// - Bottom-Left: sleek compact JRPG skill command column; Bottom-Right: compact 6x2 Enemy Target mini-grid synced 1:1 with 3D floor glow!
    /// </summary>
    public class BattleHudController : MonoBehaviour
    {
        [Header("Viewport & Root Panels")]
        [SerializeField] private BattleFlowController battleFlow;
        [SerializeField] private DungeonExplorationHud explorationHud;
        [SerializeField] private RectTransform pixelDungeonViewport;
        [SerializeField] private GameObject explorationViewportFrame;
        [SerializeField] private GameObject explorationMapDock;
        [SerializeField] private GameObject battleOverlayRoot;

        [Header("Top-Left Wave Medallion & Formation Banner")]
        [SerializeField] private UnityEngine.UI.Text waveMedallionLabel;
        [SerializeField] private UnityEngine.UI.Text titleLabel;
        [SerializeField] private UnityEngine.UI.Text formationLabel;
        [SerializeField] private UnityEngine.UI.Text hiddenSupportSummaryLabel;

        [Header("Top-Center Fading Combat Log Queue & Expandable History Drawer")]
        [SerializeField] private UnityEngine.UI.Button logToggleButton;
        [SerializeField] private UnityEngine.UI.Text logToggleIndicatorLabel;
        [SerializeField] private UnityEngine.UI.Text[] fadingQueueLabels;
        [SerializeField] private CanvasGroup[] fadingQueueGroups;
        [SerializeField] private GameObject historyDrawerRoot;
        [SerializeField] private UnityEngine.UI.Text historyDrawerText;

        [Header("Bottom-Center Party Hero Cards (Galleria x Chu2u)")]
        [SerializeField] private RectTransform[] allyCardRects;
        [SerializeField] private RectTransform[] allyCardLiftRects;
        [SerializeField] private RectTransform[] allyCommandPointers;
        [SerializeField] private UnityEngine.UI.Image[] allyCardBorderImages;
        [SerializeField] private UnityEngine.UI.Image[] allyStatusPillImages;
        [SerializeField] private UnityEngine.UI.Text[] allyStatusPillLabels;
        [SerializeField] private UnityEngine.UI.Image[] allyPortraitImages;
        [SerializeField] private UnityEngine.UI.Text[] allyCardNameLabels;
        [SerializeField] private UnityEngine.UI.Text[] allyCardStatLabels;
        [SerializeField] private UnityEngine.UI.Text[] allyCardSpStatLabels;
        [SerializeField] private UnityEngine.UI.Image[] allyHpFillImages;
        [SerializeField] private UnityEngine.UI.Image[] allySpFillImages;
        [SerializeField] private Sprite portraitChu2u;
        [SerializeField] private Sprite portraitCatGreen;
        [SerializeField] private Sprite portraitCatBlue;
        [SerializeField] private Sprite portraitCatYellow;
        [SerializeField] private Sprite portraitCatPurple;

        [Header("Bottom-Left Compact Command Menu")]
        [SerializeField] private GameObject commandDeckRoot;
        [SerializeField] private UnityEngine.UI.Text actorPromptLabel;
        [SerializeField] private UnityEngine.UI.Button[] skillButtons;
        [SerializeField] private UnityEngine.UI.Text[] skillButtonLabels;
        [SerializeField] private UnityEngine.UI.Button confirmBtn;
        [SerializeField] private UnityEngine.UI.Button guardBtn;
        [SerializeField] private UnityEngine.UI.Button fleeBtn;
        [SerializeField] private UnityEngine.UI.Text skillDescLabel;

        [Header("Bottom-Right Compact 6x2 Enemy Target Selector")]
        [SerializeField] private GameObject enemyGridRoot;
        [SerializeField] private UnityEngine.UI.Text enemyGridHeaderLabel;
        [SerializeField] private UnityEngine.UI.Button[] enemySlotButtons;
        [SerializeField] private UnityEngine.UI.Text[] enemySlotLabels;

        [Header("Center-Screen Victory / Defeat Overlay")]
        [SerializeField] private GameObject outcomePanelRoot;
        [SerializeField] private UnityEngine.UI.Text outcomeSummaryLabel;
        [SerializeField] private UnityEngine.UI.Button returnToDungeonBtn;

        private struct FadingLogEntry
        {
            public string Text;
            public float Age;
        }

        private readonly List<FadingLogEntry> _fadingQueue = new List<FadingLogEntry>();
        private bool _historyExpanded;
        private bool _listenersWired;
        private readonly bool[] _allyActingFlags = new bool[4];
        private readonly bool[] _allyLowHpFlags = new bool[4];
        private readonly float[] _allyLiftY = new float[4];
        private int _selectedSkillIndex = -1;
        private readonly float[] _skillSlideX = new float[5];

        private const float LogHoldSeconds = 4.2f;
        private const float LogFadeSeconds = 1.4f;

        private static readonly Color SlotEmptyColor       = new Color(0.10f, 0.13f, 0.19f, 0.85f);
        private static readonly Color SlotEnemyColor       = new Color(0.36f, 0.16f, 0.24f, 0.94f);
        private static readonly Color SlotBossColor        = new Color(0.56f, 0.16f, 0.24f, 0.96f);
        private static readonly Color SlotTargetedColor    = new Color(0.83f, 0.85f, 0.48f, 0.98f);
        private static readonly Color SkillIdleColor       = new Color(0.14f, 0.18f, 0.26f, 0.94f);
        private static readonly Color SkillActiveColor     = new Color(0.83f, 0.85f, 0.48f, 1.00f); // High-contrast Chu2u Lime!
        private static readonly Color SkillLockedColor     = new Color(0.10f, 0.12f, 0.16f, 0.68f);
        private static readonly Color CardIdleColor        = new Color(0.08f, 0.10f, 0.15f, 0.94f);
        private static readonly Color CardActingColor      = new Color(0.11f, 0.15f, 0.16f, 0.98f);
        private static readonly Color BorderIdleColor      = new Color(0.30f, 0.39f, 0.54f, 0.90f);
        private static readonly Color BorderActingColor    = new Color(0.83f, 0.85f, 0.48f, 1.00f);
        private static readonly Color PillOnAirColor       = new Color(0.92f, 0.36f, 0.54f, 1.00f); // Hot-pink ON AIR badge!
        private static readonly Color PillFrontColor       = new Color(0.22f, 0.32f, 0.46f, 0.95f);
        private static readonly Color PillBackColor        = new Color(0.26f, 0.24f, 0.42f, 0.95f);
        private static readonly Color PillKoColor          = new Color(0.35f, 0.14f, 0.18f, 0.95f);
        private static readonly Color InkDarkColor         = new Color(0.07f, 0.09f, 0.13f, 1.00f);

        public void ConfigureAll(
            BattleFlowController flow,
            RectTransform viewportRect,
            GameObject mapDock,
            GameObject battleRoot,
            UnityEngine.UI.Text title,
            UnityEngine.UI.Text formation,
            UnityEngine.UI.Text supportLbl,
            UnityEngine.UI.Button logToggle,
            UnityEngine.UI.Text logToggleLbl,
            UnityEngine.UI.Text[] queueLabels,
            CanvasGroup[] queueGroups,
            GameObject historyRoot,
            UnityEngine.UI.Text historyTxt,
            RectTransform[] cardRects,
            UnityEngine.UI.Image[] portraits,
            UnityEngine.UI.Text[] cardNames,
            UnityEngine.UI.Text[] cardStats,
            UnityEngine.UI.Image[] hpFills,
            UnityEngine.UI.Image[] spFills,
            Sprite sprChu2u, Sprite sprGreen, Sprite sprBlue, Sprite sprYellow, Sprite sprPurple,
            GameObject cmdRoot,
            UnityEngine.UI.Text actorLbl,
            UnityEngine.UI.Button[] skBtns,
            UnityEngine.UI.Text[] skLbls,
            UnityEngine.UI.Button confirm,
            UnityEngine.UI.Button guard,
            UnityEngine.UI.Button flee,
            UnityEngine.UI.Text descLbl,
            GameObject eGridRoot,
            UnityEngine.UI.Text enemyHeader,
            UnityEngine.UI.Button[] eSlotBtns,
            UnityEngine.UI.Text[] eSlotLbls,
            GameObject outRoot,
            UnityEngine.UI.Text outSummary,
            UnityEngine.UI.Button returnBtn)
        {
            battleFlow = flow;
            pixelDungeonViewport = viewportRect;
            explorationMapDock = mapDock;
            battleOverlayRoot = battleRoot;
            titleLabel = title;
            formationLabel = formation;
            hiddenSupportSummaryLabel = supportLbl;
            logToggleButton = logToggle;
            logToggleIndicatorLabel = logToggleLbl;
            fadingQueueLabels = queueLabels;
            fadingQueueGroups = queueGroups;
            historyDrawerRoot = historyRoot;
            historyDrawerText = historyTxt;
            allyCardRects = cardRects;
            allyPortraitImages = portraits;
            allyCardNameLabels = cardNames;
            allyCardStatLabels = cardStats;
            allyHpFillImages = hpFills;
            allySpFillImages = spFills;
            portraitChu2u = sprChu2u;
            portraitCatGreen = sprGreen;
            portraitCatBlue = sprBlue;
            portraitCatYellow = sprYellow;
            portraitCatPurple = sprPurple;
            commandDeckRoot = cmdRoot;
            actorPromptLabel = actorLbl;
            skillButtons = skBtns;
            skillButtonLabels = skLbls;
            confirmBtn = confirm;
            guardBtn = guard;
            fleeBtn = flee;
            skillDescLabel = descLbl;
            enemyGridRoot = eGridRoot;
            enemyGridHeaderLabel = enemyHeader;
            enemySlotButtons = eSlotBtns;
            enemySlotLabels = eSlotLbls;
            outcomePanelRoot = outRoot;
            outcomeSummaryLabel = outSummary;
            returnToDungeonBtn = returnBtn;
        }

        public void ConfigureChannelPolish(
            GameObject viewportFrame,
            RectTransform[] cardLiftRects,
            UnityEngine.UI.Image[] cardBorders,
            UnityEngine.UI.Image[] statusPillImgs,
            UnityEngine.UI.Text[] statusPillLbls,
            UnityEngine.UI.Text[] spStatLbls,
            RectTransform[] commandPointers = null,
            UnityEngine.UI.Text waveMedallion = null,
            DungeonExplorationHud expHud = null)
        {
            explorationViewportFrame = viewportFrame;
            allyCardLiftRects = cardLiftRects;
            allyCardBorderImages = cardBorders;
            allyStatusPillImages = statusPillImgs;
            allyStatusPillLabels = statusPillLbls;
            allyCardSpStatLabels = spStatLbls;
            allyCommandPointers = commandPointers;
            waveMedallionLabel = waveMedallion;
            if (expHud != null) explorationHud = expHud;
        }

        private void OnEnable()
        {
            if (battleFlow != null)
            {
                battleFlow.OnBattleModeChanged += HandleBattleModeChanged;
                battleFlow.OnBattleStateUpdated += RefreshBattleUi;
                battleFlow.OnCombatLogPushed += HandleCombatLogPushed;
            }
        }

        private void OnDisable()
        {
            if (battleFlow != null)
            {
                battleFlow.OnBattleModeChanged -= HandleBattleModeChanged;
                battleFlow.OnBattleStateUpdated -= RefreshBattleUi;
                battleFlow.OnCombatLogPushed -= HandleCombatLogPushed;
            }
        }

        private void Start()
        {
            WireButtonsOnce();
            HandleBattleModeChanged(battleFlow != null && battleFlow.InBattle);
        }

        private void Update()
        {
            if (battleFlow == null || !battleFlow.InBattle) return;
            float dt = Time.unscaledDeltaTime;
            UpdateFadingLogQueue(dt);
            UpdateChannelCardAnimations(dt);
        }

        private void UpdateChannelCardAnimations(float dt)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
            float bob = Mathf.Sin(Time.unscaledTime * 6.0f) * 3.5f;

            for (int i = 0; i < 4; i++)
            {
                float targetY = _allyActingFlags[i] ? 12f : 0f;
                _allyLiftY[i] = Mathf.Lerp(_allyLiftY[i], targetY, 1f - Mathf.Exp(-15f * dt));
                if (allyCardLiftRects != null && i < allyCardLiftRects.Length && allyCardLiftRects[i] != null)
                {
                    allyCardLiftRects[i].anchoredPosition = new Vector2(0f, _allyLiftY[i]);
                }

                if (allyCommandPointers != null && i < allyCommandPointers.Length && allyCommandPointers[i] != null)
                {
                    allyCommandPointers[i].gameObject.SetActive(_allyActingFlags[i]);
                    if (_allyActingFlags[i])
                    {
                        allyCommandPointers[i].anchoredPosition = new Vector2(0f, 16f + bob);
                    }
                }

                if (allyCardBorderImages != null && i < allyCardBorderImages.Length && allyCardBorderImages[i] != null)
                {
                    if (_allyActingFlags[i])
                    {
                        allyCardBorderImages[i].color = Color.Lerp(BorderActingColor, Color.white, 0.16f * pulse);
                    }
                    else if (_allyLowHpFlags[i])
                    {
                        // Localized hot-pink pulse on threatened card only (never full-screen flash!)
                        allyCardBorderImages[i].color = Color.Lerp(BorderIdleColor, Chu2uPalette.RadarDangerRed, 0.35f + 0.65f * pulse);
                    }
                    else
                    {
                        allyCardBorderImages[i].color = BorderIdleColor;
                    }
                }
            }

            // Refrain / Galleria floating command blade horizontal slide on selected skill!
            if (skillButtons != null)
            {
                for (int i = 0; i < skillButtons.Length && i < _skillSlideX.Length; i++)
                {
                    if (skillButtons[i] == null) continue;
                    float targetX = (i == _selectedSkillIndex) ? 14f : 0f;
                    _skillSlideX[i] = Mathf.Lerp(_skillSlideX[i], targetX, 1f - Mathf.Exp(-18f * dt));
                    var bladeVisual = skillButtons[i].transform.Find("BladeSlide") as RectTransform;
                    if (bladeVisual != null)
                    {
                        bladeVisual.anchoredPosition = new Vector2(_skillSlideX[i], 0f);
                    }
                }
            }
        }

        public void ToggleHistoryDrawer()
        {
            _historyExpanded = !_historyExpanded;
            if (historyDrawerRoot != null) historyDrawerRoot.SetActive(_historyExpanded);
            if (logToggleIndicatorLabel != null)
            {
                logToggleIndicatorLabel.text = _historyExpanded ? "历史 ▲" : "历史 ▼";
            }
            RefreshHistoryDrawerText();
        }

        private void WireButtonsOnce()
        {
            if (_listenersWired) return;
            _listenersWired = true;

            if (logToggleButton != null) logToggleButton.onClick.AddListener(ToggleHistoryDrawer);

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
                            if (battleFlow.SelectedTargetSlot == slot) battleFlow.ConfirmCurrentPlayerAction();
                            else battleFlow.SelectTargetSlot(slot);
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
            if (explorationHud != null)
            {
                explorationHud.SetSuppressedForBattle(inBattle);
            }
            else
            {
                if (explorationMapDock != null) explorationMapDock.SetActive(!inBattle);
                if (explorationViewportFrame != null) explorationViewportFrame.SetActive(!inBattle);
                if (pixelDungeonViewport != null)
                {
                    if (inBattle)
                    {
                        pixelDungeonViewport.anchorMin = Vector2.zero;
                        pixelDungeonViewport.anchorMax = Vector2.one;
                        pixelDungeonViewport.offsetMin = Vector2.zero;
                        pixelDungeonViewport.offsetMax = Vector2.zero;
                    }
                    else
                    {
                        pixelDungeonViewport.anchorMin = new Vector2(0f, 0f);
                        pixelDungeonViewport.anchorMax = new Vector2(0.66f, 1f);
                        pixelDungeonViewport.offsetMin = new Vector2(14f, 14f);
                        pixelDungeonViewport.offsetMax = new Vector2(-8f, -14f);
                    }
                }
            }
            if (battleOverlayRoot != null) battleOverlayRoot.SetActive(inBattle);

            if (inBattle)
            {
                _fadingQueue.Clear();
                _historyExpanded = false;
                if (historyDrawerRoot != null) historyDrawerRoot.SetActive(false);
                if (logToggleIndicatorLabel != null) logToggleIndicatorLabel.text = "历史 ▼";
                RefreshBattleUi();
                UpdateFadingLogQueue(0f);
            }
        }

        private void HandleCombatLogPushed(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            _fadingQueue.Add(new FadingLogEntry { Text = line, Age = 0f });
            int cap = fadingQueueLabels != null ? fadingQueueLabels.Length : 3;
            while (_fadingQueue.Count > Mathf.Max(1, cap))
            {
                _fadingQueue.RemoveAt(0);
            }
            UpdateFadingLogQueue(0f);
            RefreshHistoryDrawerText();
        }

        private void UpdateFadingLogQueue(float dt)
        {
            for (int i = _fadingQueue.Count - 1; i >= 0; i--)
            {
                var e = _fadingQueue[i];
                e.Age += dt;
                if (e.Age >= LogHoldSeconds + LogFadeSeconds)
                {
                    _fadingQueue.RemoveAt(i);
                }
                else
                {
                    _fadingQueue[i] = e;
                }
            }

            if (fadingQueueLabels == null || fadingQueueGroups == null) return;
            for (int i = 0; i < fadingQueueLabels.Length && i < fadingQueueGroups.Length; i++)
            {
                bool has = i < _fadingQueue.Count;
                if (fadingQueueLabels[i] != null)
                {
                    fadingQueueLabels[i].text = has ? _fadingQueue[i].Text : string.Empty;
                }
                if (fadingQueueGroups[i] != null)
                {
                    if (!has)
                    {
                        fadingQueueGroups[i].alpha = 0f;
                    }
                    else
                    {
                        float age = _fadingQueue[i].Age;
                        float alpha = age <= LogHoldSeconds
                            ? 1f
                            : Mathf.Clamp01(1f - (age - LogHoldSeconds) / LogFadeSeconds);
                        // Keep newest entry crisp white-lime; older queue lines slightly gentler
                        fadingQueueGroups[i].alpha = alpha;
                    }
                }
            }
        }

        private void RefreshHistoryDrawerText()
        {
            if (historyDrawerText == null || battleFlow == null) return;
            var hist = battleFlow.CombatLogHistory;
            if (hist == null || hist.Count == 0)
            {
                historyDrawerText.text = "暂无战斗记录。";
                return;
            }
            int start = Mathf.Max(0, hist.Count - 14);
            var sb = new System.Text.StringBuilder();
            for (int i = start; i < hist.Count; i++)
            {
                if (i > start) sb.Append('\n');
                sb.Append(hist[i]);
            }
            historyDrawerText.text = sb.ToString();
        }

        public void RefreshBattleUi()
        {
            if (battleFlow == null || !battleFlow.InBattle || battleFlow.Engine == null) return;
            var engine = battleFlow.Engine;
            var form = engine.ActiveFormation;

            if (waveMedallionLabel != null)
            {
                waveMedallionLabel.text = $"{engine.CurrentWaveNumber}/{engine.TotalWaves}";
            }

            if (titleLabel != null)
            {
                titleLabel.text = engine.EncounterTitle;
            }

            if (formationLabel != null)
            {
                formationLabel.text = $"阵型：{form.DisplayName}（{form.BonusSummary}）";
            }

            // Collect active allies & hidden supports
            var activeAllies = new List<BattleUnitState>();
            var supportNames = new List<string>();
            for (int i = 0; i < engine.PlayerUnits.Count; i++)
            {
                var u = engine.PlayerUnits[i];
                if (u.IsHiddenSupport)
                {
                    string bonus = u.SupportAttackBonusPct > 0f
                        ? $"+{Mathf.RoundToInt(u.SupportAttackBonusPct * 100)}%攻"
                        : $"+{Mathf.RoundToInt(u.SupportMaxHpBonusPct * 100)}%HP";
                    supportNames.Add($"{u.DisplayName}({bonus})");
                }
                else
                {
                    activeAllies.Add(u);
                }
            }

            if (hiddenSupportSummaryLabel != null)
            {
                string sup = supportNames.Count > 0 ? string.Join(" · ", supportNames) : "无";
                hiddenSupportSummaryLabel.text = $"隐藏支援 {form.ActiveSupportCount}/4（同获经验）：{sup}";
            }

            // Refresh Bottom-Center 4 Chibi Portrait Party Cards (with active-turn lift!)
            if (allyCardRects != null)
            {
                for (int i = 0; i < allyCardRects.Length; i++)
                {
                    var cardRt = allyCardRects[i];
                    if (cardRt == null) continue;
                    bool hasAlly = i < activeAllies.Count;
                    cardRt.gameObject.SetActive(hasAlly);
                    if (!hasAlly) continue;

                    var ally = activeAllies[i];
                    bool isActing = engine.CurrentActor == ally && engine.Outcome == BattleOutcome.InProgress;
                    float hpRatio = Mathf.Clamp01(ally.Hp / (float)Mathf.Max(1, ally.MaxHp));
                    float spRatio = ally.MaxSp > 0 ? Mathf.Clamp01(ally.Sp / (float)ally.MaxSp) : 0f;

                    if (i < 4)
                    {
                        _allyActingFlags[i] = isActing;
                        _allyLowHpFlags[i] = ally.IsAlive && hpRatio < 0.35f;
                    }

                    // Highlight card background & outer channel glow frame
                    var bgTarget = (allyCardLiftRects != null && i < allyCardLiftRects.Length && allyCardLiftRects[i] != null)
                        ? allyCardLiftRects[i].gameObject
                        : cardRt.gameObject;
                    var bg = bgTarget.GetComponent<UnityEngine.UI.Image>();
                    if (bg != null) bg.color = isActing ? CardActingColor : CardIdleColor;
                    var outline = cardRt.GetComponent<UnityEngine.UI.Outline>();
                    if (outline != null) outline.enabled = isActing && (allyCardBorderImages == null || i >= allyCardBorderImages.Length || allyCardBorderImages[i] == null);

                    if (allyCardBorderImages != null && i < allyCardBorderImages.Length && allyCardBorderImages[i] != null)
                    {
                        allyCardBorderImages[i].color = isActing
                            ? BorderActingColor
                            : (ally.IsAlive && hpRatio < 0.35f ? Chu2uPalette.RadarDangerRed : BorderIdleColor);
                    }

                    if (allyStatusPillImages != null && i < allyStatusPillImages.Length && allyStatusPillImages[i] != null &&
                        allyStatusPillLabels != null && i < allyStatusPillLabels.Length && allyStatusPillLabels[i] != null)
                    {
                        if (!ally.IsAlive)
                        {
                            allyStatusPillImages[i].color = PillKoColor;
                            allyStatusPillLabels[i].text = "× 离线";
                            allyStatusPillLabels[i].color = Chu2uPalette.UiTextLight;
                        }
                        else
                        {
                            bool isFront = ally.Slot.Row == BattleRowKind.Front;
                            allyStatusPillImages[i].color = isFront
                                ? new Color(0.84f, 0.64f, 0.22f, 0.98f)   // Warm Galleria Vanguard Gold!
                                : new Color(0.32f, 0.56f, 0.84f, 0.98f);  // Cool Rearguard Signal Blue!
                            allyStatusPillLabels[i].text = isFront ? "前排 VANGUARD" : "后排 REARGUARD";
                            allyStatusPillLabels[i].color = isFront ? InkDarkColor : Color.white;
                        }
                    }

                    if (allyPortraitImages != null && i < allyPortraitImages.Length && allyPortraitImages[i] != null)
                    {
                        allyPortraitImages[i].sprite = ResolvePortrait(ally.Species);
                        allyPortraitImages[i].color = ally.IsAlive ? Color.white : new Color(0.45f, 0.45f, 0.50f, 1f);
                    }

                    string buffTag = (ally.AttackBuffTurns > 0 ? " 攻↑" : string.Empty)
                        + (ally.DefenseBuffTurns > 0 ? " 防↑" : string.Empty)
                        + (ally.IsGuarding ? " 守" : string.Empty);

                    if (allyCardNameLabels != null && i < allyCardNameLabels.Length && allyCardNameLabels[i] != null)
                    {
                        allyCardNameLabels[i].text = $"{ally.DisplayName}{buffTag}";
                        allyCardNameLabels[i].color = ally.IsAlive
                            ? (isActing ? Chu2uPalette.UiAccentLime : Chu2uPalette.UiTextLight)
                            : Chu2uPalette.RadarDangerRed;
                    }
                    if (allyCardStatLabels != null && i < allyCardStatLabels.Length && allyCardStatLabels[i] != null)
                    {
                        bool splitSp = allyCardSpStatLabels != null && i < allyCardSpStatLabels.Length && allyCardSpStatLabels[i] != null;
                        allyCardStatLabels[i].text = splitSp ? $"{ally.Hp}/{ally.MaxHp}" : $"HP {ally.Hp}/{ally.MaxHp}  SP {ally.Sp}/{ally.MaxSp}";
                        if (splitSp) allyCardSpStatLabels[i].text = $"{ally.Sp}/{ally.MaxSp}";
                    }
                    if (allyHpFillImages != null && i < allyHpFillImages.Length && allyHpFillImages[i] != null)
                    {
                        if (allyHpFillImages[i].type == UnityEngine.UI.Image.Type.Filled)
                            allyHpFillImages[i].fillAmount = hpRatio;
                        else
                            allyHpFillImages[i].rectTransform.anchorMax = new Vector2(hpRatio, 1f);

                        allyHpFillImages[i].color = hpRatio < 0.35f ? Chu2uPalette.RadarDangerRed : Chu2uPalette.RadarSafeGreen;
                    }
                    if (allySpFillImages != null && i < allySpFillImages.Length && allySpFillImages[i] != null)
                    {
                        if (allySpFillImages[i].type == UnityEngine.UI.Image.Type.Filled)
                            allySpFillImages[i].fillAmount = spRatio;
                        else
                            allySpFillImages[i].rectTransform.anchorMax = new Vector2(spRatio, 1f);
                    }
                }
            }

            // Refresh Bottom-Right Compact 6x2 Enemy Selector
            int ghostCount = engine.GetQueuedWaveEnemies().Count;
            if (enemyGridHeaderLabel != null)
            {
                enemyGridHeaderLabel.text = ghostCount > 0
                    ? $"敌 6×2 站位 · 虚化待命 {ghostCount} 体"
                    : "敌 6×2 站位 · 最终波次";
            }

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
                        if (enemy != null)
                        {
                            string shortTag = enemy.IsBossOrFoe ? "FOE" : (enemy.DisplayName.Length > 3 ? enemy.DisplayName.Substring(enemy.DisplayName.Length - 3) : enemy.DisplayName);
                            enemySlotLabels[i].text = isTargeted ? $"▶{shortTag}\n{enemy.Hp}" : $"{shortTag}\n{enemy.Hp}";
                            enemySlotLabels[i].color = isTargeted ? InkDarkColor : Chu2uPalette.UiTextLight;
                        }
                        else
                        {
                            enemySlotLabels[i].text = isTargeted ? "◎" : "·";
                            enemySlotLabels[i].color = isTargeted ? InkDarkColor : new Color(0.45f, 0.50f, 0.60f, 0.65f);
                        }
                    }
                }
            }

            // Outcome vs Command Deck
            bool finished = engine.Outcome != BattleOutcome.InProgress;
            if (commandDeckRoot != null)  commandDeckRoot.SetActive(!finished);
            if (enemyGridRoot != null)    enemyGridRoot.SetActive(!finished);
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
                        outcomeSummaryLabel.text = "小队信号中断……点击返回迷宫重整队形。";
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
                        ? $"【{actor.DisplayName}】回合"
                        : (actor != null ? $"敌方【{actor.DisplayName}】行动中..." : "连战进场中...");
                }

                _selectedSkillIndex = -1;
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
                        if (isSel) _selectedSkillIndex = i;
                        skillButtons[i].interactable = playerTurn && canAfford;

                        var bladeSlide = skillButtons[i].transform.Find("BladeSlide");
                        var bg = bladeSlide != null
                            ? bladeSlide.GetComponent<UnityEngine.UI.Image>()
                            : skillButtons[i].GetComponent<UnityEngine.UI.Image>();
                        var ol = skillButtons[i].GetComponent<UnityEngine.UI.Outline>();
                        if (bg != null) bg.color = !canAfford ? SkillLockedColor : (isSel ? SkillActiveColor : SkillIdleColor);
                        if (ol != null) ol.enabled = isSel;

                        string spTag = sk.SpCost > 0 ? $"{sk.SpCost}SP" : "0SP";
                        string prefix = isSel ? "◆ " : $"[{i + 1}] ";
                        skillButtonLabels[i].text = $"{prefix}{sk.DisplayName}  ({sk.PatternShortLabel()}·{spTag})";
                        skillButtonLabels[i].color = !canAfford
                            ? new Color(0.55f, 0.58f, 0.65f, 1f)
                            : (isSel ? InkDarkColor : Chu2uPalette.UiTextLight);
                    }
                }

                if (confirmBtn != null) confirmBtn.interactable = playerTurn && battleFlow.SelectedSkill != null;
                if (guardBtn != null)   guardBtn.interactable = playerTurn;
                if (fleeBtn != null)    fleeBtn.interactable = true;

                if (skillDescLabel != null)
                {
                    if (battleFlow.SelectedSkill != null)
                    {
                        var selSkill = battleFlow.SelectedSkill;
                        string targetHint = string.Empty;
                        if (!selSkill.TargetsAllies)
                        {
                            var aimed = engine.GetActiveUnitAt(BattleSide.Enemy, battleFlow.SelectedTargetSlot);
                            targetHint = aimed != null
                                ? $"\n锁定：{aimed.DisplayName} (HP {aimed.Hp}/{aimed.MaxHp}) · 点击释放"
                                : "\n移鼠点击 3D 怪物或地板框释放";
                        }
                        skillDescLabel.text = $"{selSkill.Description}{targetHint}";
                    }
                    else
                    {
                        skillDescLabel.text = "1-5 选技 · 鼠标点击3D怪物/地板框释放";
                    }
                }
            }
        }

        private Sprite ResolvePortrait(FanMascotSpecies species)
        {
            switch (species)
            {
                case FanMascotSpecies.Chu2u:           return portraitChu2u;
                case FanMascotSpecies.CosmicCatGreen:  return portraitCatGreen;
                case FanMascotSpecies.CosmicCatBlue:   return portraitCatBlue;
                case FanMascotSpecies.CosmicCatYellow: return portraitCatYellow;
                case FanMascotSpecies.CosmicCatPurple: return portraitCatPurple;
                default:                               return portraitCatGreen;
            }
        }
    }
}
