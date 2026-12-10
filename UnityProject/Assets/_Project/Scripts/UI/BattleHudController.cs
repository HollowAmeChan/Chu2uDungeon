using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Core;
using Chu2uDungeon.Presentation;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// Next-Gen Full-Viewport CTB Battle HUD (Zero permanent left skill wall!):
    /// - Top-Center: Horizontal CTB Speed Race Bar with Small (48x48) circular unit icons gliding from 0% -> 100% [ACT]!
    /// - Top-Left: Minimalist transparent Log Icon (click for full History Drawer) + 10-line borderless horizontal 3s auto-fading feed!
    /// - Top-Right: Compact Wave & CTB Action Counter + Click-to-Expand Battle Details Drawer + Party Menu button!
    /// - Bottom Full-Width (0.015..0.985): 4 compact Party Status Cards with Middle (128x128) portraits that transform in-place
    ///   into the On-Demand Action Command Bar when clicked, plus a slim floating Targeting Ribbon during 3D target selection!
    /// </summary>
    public class BattleHudController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private BattleFlowController battleFlow;
        [SerializeField] private DungeonExplorationHud explorationHud;
        [SerializeField] private PartyMenuController partyMenu;
        [SerializeField] private RectTransform pixelDungeonViewport;
        [SerializeField] private GameObject explorationViewportFrame;
        [SerializeField] private GameObject explorationMapDock;
        [SerializeField] private GameObject battleOverlayRoot;

        [Header("Top-Center Horizontal CTB Speed Race Bar (12 Small 48x48 Chips)")]
        [SerializeField] private RectTransform[] ctbChipRects;
        [SerializeField] private UnityEngine.UI.Image[] ctbChipRimImages;
        [SerializeField] private UnityEngine.UI.Image[] ctbChipPortraitImages;

        [Header("Top-Left Transparent Log Icon & 10-Line 3s Borderless Feed")]
        [SerializeField] private UnityEngine.UI.Button logToggleButton;
        [SerializeField] private UnityEngine.UI.Text logBadgeCountLabel;
        [SerializeField] private UnityEngine.UI.Text[] fadingQueueLabels;
        [SerializeField] private CanvasGroup[] fadingQueueGroups;
        [SerializeField] private GameObject historyDrawerRoot;
        [SerializeField] private UnityEngine.UI.Text historyDrawerText;
        [SerializeField] private UnityEngine.UI.Button historyCloseBtn;

        [Header("Top-Right Compact Wave/CTB Pill & Click-to-Expand Details Drawer")]
        [SerializeField] private UnityEngine.UI.Text compactWaveActionLabel;
        [SerializeField] private UnityEngine.UI.Button detailsToggleBtn;
        [SerializeField] private UnityEngine.UI.Text detailsToggleLabel;
        [SerializeField] private UnityEngine.UI.Button battlePartyMenuBtn;
        [SerializeField] private GameObject detailsDrawerRoot;
        [SerializeField] private UnityEngine.UI.Text titleLabel;
        [SerializeField] private UnityEngine.UI.Text formationLabel;
        [SerializeField] private UnityEngine.UI.Text hiddenSupportSummaryLabel;
        [SerializeField] private UnityEngine.UI.Text enemyWaveSummaryLabel;

        [Header("Bottom Full-Width 4-Card Party Bar (Breakout Portraits)")]
        [SerializeField] private GameObject bottomPartyBarRoot;
        [SerializeField] private UnityEngine.UI.Button bottomPartyBarTriggerBtn;
        [SerializeField] private RectTransform[] allyCardRects;
        [SerializeField] private RectTransform[] allyCardLiftRects;
        [SerializeField] private RectTransform[] allyCommandPointers;
        [SerializeField] private UnityEngine.UI.Button[] allyCardButtons;
        [SerializeField] private UnityEngine.UI.Image[] allyCardBorderImages;
        [SerializeField] private UnityEngine.UI.Image[] allyStatusPillImages;
        [SerializeField] private UnityEngine.UI.Text[] allyStatusPillLabels;
        [SerializeField] private UnityEngine.UI.Image[] allyPortraitImages;
        [SerializeField] private UnityEngine.UI.Text[] allyCardNameLabels;
        [SerializeField] private UnityEngine.UI.Text[] allyCardStatLabels;
        [SerializeField] private UnityEngine.UI.Text[] allyCardSpStatLabels;
        [SerializeField] private UnityEngine.UI.Image[] allyHpFillImages;
        [SerializeField] private UnityEngine.UI.Image[] allySpFillImages;
        [SerializeField] private UnityEngine.UI.Image[] allyCtbFillImages;
        [SerializeField] private UnityEngine.UI.Image[] allyActBadges;
        [SerializeField] private UnityEngine.UI.Image[] allyAttackBuffBadges;
        [SerializeField] private UnityEngine.UI.Image[] allyDefenseBuffBadges;
        [SerializeField] private UnityEngine.UI.Image[] allyGuardBadges;
        [SerializeField] private UnityEngine.UI.Text[] allyAttackBuffLabels;
        [SerializeField] private UnityEngine.UI.Text[] allyDefenseBuffLabels;
        [SerializeField] private UnityEngine.UI.Text[] allyGuardLabels;

        [Header("Bottom On-Demand Action Command Bar (Replaces 4 Cards In-Place!)")]
        [SerializeField] private GameObject bottomActionBarRoot;
        [SerializeField] private UnityEngine.UI.Image actionActorSmallPortrait;
        [SerializeField] private UnityEngine.UI.Text actorPromptLabel;
        [SerializeField] private UnityEngine.UI.Text skillDescLabel;
        [SerializeField] private UnityEngine.UI.Button[] skillButtons;
        [SerializeField] private UnityEngine.UI.Text[] skillButtonLabels;
        [SerializeField] private UnityEngine.UI.Button guardBtn;
        [SerializeField] private UnityEngine.UI.Button bagItemBtn;
        [SerializeField] private UnityEngine.UI.Button fleeBtn;
        [SerializeField] private UnityEngine.UI.Button actionCancelBtn;

        [Header("Floating Targeting Ribbon (Visible ONLY during TargetPick)")]
        [SerializeField] private GameObject targetPromptStripRoot;
        [SerializeField] private UnityEngine.UI.Text targetPromptLabel;
        [SerializeField] private UnityEngine.UI.Button confirmBtn;
        [SerializeField] private UnityEngine.UI.Button targetCancelBtn;

        [Header("Center-Screen Victory / Defeat Overlay")]
        [SerializeField] private GameObject outcomePanelRoot;
        [SerializeField] private UnityEngine.UI.Text outcomeSummaryLabel;
        [SerializeField] private UnityEngine.UI.Button returnToDungeonBtn;

        [Header("Standardized Middle (128x128) & Small (48x48) Portraits")]
        [SerializeField] private Sprite midChu2u;
        [SerializeField] private Sprite midCatGreen;
        [SerializeField] private Sprite midCatBlue;
        [SerializeField] private Sprite midCatYellow;
        [SerializeField] private Sprite midCatPurple;
        [SerializeField] private Sprite midCatRed;
        [SerializeField] private Sprite breakoutChu2u;
        [SerializeField] private Sprite breakoutCatGreen;
        [SerializeField] private Sprite breakoutCatBlue;
        [SerializeField] private Sprite breakoutCatYellow;
        [SerializeField] private Sprite breakoutCatPurple;
        [SerializeField] private Sprite breakoutCatRed;
        [SerializeField] private Sprite smallChu2u;
        [SerializeField] private Sprite smallCatGreen;
        [SerializeField] private Sprite smallCatBlue;
        [SerializeField] private Sprite smallCatYellow;
        [SerializeField] private Sprite smallCatPurple;
        [SerializeField] private Sprite smallCatRed;
        [SerializeField] private RosterPortraitBank extendedPortraits;

        public void ConfigureExtendedPortraits(RosterPortraitBank bank) => extendedPortraits = bank;

        private struct FadingLogEntry
        {
            public string Text;
            public float Age;
        }

        private readonly List<FadingLogEntry> _fadingQueue = new List<FadingLogEntry>();
        private int _lastCtbActionCount = -1;
        private float _ctbAnimationTimer;
        private float _ctbAnimationDuration = 0.34f;
        private bool _historyExpanded;
        private bool _detailsExpanded;
        private bool _listenersWired;
        private readonly bool[] _allyActingFlags = new bool[4];
        private readonly bool[] _allyLowHpFlags = new bool[4];
        private readonly float[] _allyLiftY = new float[4];

        // Exact 3.0s auto-fade per spec (2.4s crisp hold + 0.6s smooth fade)
        private const float LogHoldSeconds = 2.4f;
        private const float LogFadeSeconds = 0.6f;

        private static readonly Color SkillIdleColor      = new Color(0.14f, 0.19f, 0.28f, 0.96f);
        private static readonly Color SkillActiveColor    = new Color(0.83f, 0.85f, 0.48f, 1.00f);
        private static readonly Color SkillLockedColor    = new Color(0.10f, 0.12f, 0.17f, 0.68f);
        private static readonly Color CardIdleColor       = new Color(0.075f, 0.095f, 0.145f, 0.94f);
        private static readonly Color CardActingColor     = new Color(0.110f, 0.155f, 0.165f, 0.98f);
        private static readonly Color BorderIdleColor     = new Color(0.30f, 0.427f, 0.557f, 0.92f);
        private static readonly Color BorderActingColor   = new Color(0.831f, 0.859f, 0.478f, 1.00f);
        private static readonly Color CtbAllyIdleRim      = new Color(0.42f, 0.88f, 0.62f, 1.00f);
        private static readonly Color CtbAllyActRim       = new Color(0.86f, 0.94f, 0.50f, 1.00f);
        private static readonly Color CtbEnemyIdleRim     = new Color(0.92f, 0.46f, 0.40f, 1.00f);
        private static readonly Color CtbEnemyBossRim     = new Color(1.00f, 0.28f, 0.42f, 1.00f);
        private static readonly Color PillKoColor         = new Color(0.35f, 0.14f, 0.18f, 0.95f);
        private static readonly Color InkDarkColor        = new Color(0.07f, 0.09f, 0.13f, 1.00f);

        public void ConfigureModernBattleHud(
            BattleFlowController flow,
            DungeonExplorationHud expHud,
            PartyMenuController pMenu,
            RectTransform viewportRect,
            GameObject viewportFrame,
            GameObject mapDock,
            GameObject battleRoot,
            // Top CTB Bar
            RectTransform[] chipRects,
            UnityEngine.UI.Image[] chipRims,
            UnityEngine.UI.Image[] chipPorts,
            // Top-Left Log Icon & 10-line Feed
            UnityEngine.UI.Button logBtn,
            UnityEngine.UI.Text logBadgeLbl,
            UnityEngine.UI.Text[] queueLabels,
            CanvasGroup[] queueGroups,
            GameObject historyRoot,
            UnityEngine.UI.Text historyTxt,
            UnityEngine.UI.Button historyClose,
            // Top-Right Compact Wave + Details Drawer + Party
            UnityEngine.UI.Text waveActionLbl,
            UnityEngine.UI.Button detailsBtn,
            UnityEngine.UI.Text detailsBtnLbl,
            UnityEngine.UI.Button partyBtn,
            GameObject detailsRoot,
            UnityEngine.UI.Text titleLbl,
            UnityEngine.UI.Text formationLbl,
            UnityEngine.UI.Text supportLbl,
            UnityEngine.UI.Text enemySummaryLbl,
            // Bottom Full-Width 4-Card Bar
            GameObject partyBarRoot,
            UnityEngine.UI.Button partyBarTrigger,
            RectTransform[] cardRects,
            RectTransform[] cardLifts,
            RectTransform[] cmdPtrs,
            UnityEngine.UI.Button[] cardBtns,
            UnityEngine.UI.Image[] cardBorders,
            UnityEngine.UI.Image[] rolePillImgs,
            UnityEngine.UI.Text[] rolePillLbls,
            UnityEngine.UI.Image[] portraits,
            UnityEngine.UI.Text[] names,
            UnityEngine.UI.Text[] hpStats,
            UnityEngine.UI.Text[] spStats,
            UnityEngine.UI.Image[] hpFills,
            UnityEngine.UI.Image[] spFills,
            UnityEngine.UI.Image[] ctbFills,
            UnityEngine.UI.Image[] actBadges,
            UnityEngine.UI.Image[] attackBadges,
            UnityEngine.UI.Image[] defenseBadges,
            UnityEngine.UI.Image[] guardBadges,
            UnityEngine.UI.Text[] attackLabels,
            UnityEngine.UI.Text[] defenseLabels,
            UnityEngine.UI.Text[] guardLabels,
            // Bottom On-Demand Action Bar
            GameObject actionBarRoot,
            UnityEngine.UI.Image actSmallPort,
            UnityEngine.UI.Text actPromptLbl,
            UnityEngine.UI.Text descLbl,
            UnityEngine.UI.Button[] skBtns,
            UnityEngine.UI.Text[] skLbls,
            UnityEngine.UI.Button guard,
            UnityEngine.UI.Button bagBtn,
            UnityEngine.UI.Button flee,
            UnityEngine.UI.Button actCancel,
            // Target Prompt Strip & Outcome
            GameObject tgtStripRoot,
            UnityEngine.UI.Text tgtPromptLbl,
            UnityEngine.UI.Button confirm,
            UnityEngine.UI.Button tgtCancel,
            GameObject outRoot,
            UnityEngine.UI.Text outSummary,
            UnityEngine.UI.Button returnBtn,
            // Standardized Portraits (6 Mid + 6 Small) and 6 Breakout Portraits
            Sprite[] midSprites,
            Sprite[] smallSprites,
            Sprite[] breakoutSprites)
        {
            battleFlow = flow;
            explorationHud = expHud;
            partyMenu = pMenu;
            pixelDungeonViewport = viewportRect;
            explorationViewportFrame = viewportFrame;
            explorationMapDock = mapDock;
            battleOverlayRoot = battleRoot;

            ctbChipRects = chipRects;
            ctbChipRimImages = chipRims;
            ctbChipPortraitImages = chipPorts;

            logToggleButton = logBtn;
            logBadgeCountLabel = logBadgeLbl;
            fadingQueueLabels = queueLabels;
            fadingQueueGroups = queueGroups;
            historyDrawerRoot = historyRoot;
            historyDrawerText = historyTxt;
            historyCloseBtn = historyClose;

            compactWaveActionLabel = waveActionLbl;
            detailsToggleBtn = detailsBtn;
            detailsToggleLabel = detailsBtnLbl;
            battlePartyMenuBtn = partyBtn;
            detailsDrawerRoot = detailsRoot;
            titleLabel = titleLbl;
            formationLabel = formationLbl;
            hiddenSupportSummaryLabel = supportLbl;
            enemyWaveSummaryLabel = enemySummaryLbl;

            bottomPartyBarRoot = partyBarRoot;
            bottomPartyBarTriggerBtn = partyBarTrigger;
            allyCardRects = cardRects;
            allyCardLiftRects = cardLifts;
            allyCommandPointers = cmdPtrs;
            allyCardButtons = cardBtns;
            allyCardBorderImages = cardBorders;
            allyStatusPillImages = rolePillImgs;
            allyStatusPillLabels = rolePillLbls;
            allyPortraitImages = portraits;
            allyCardNameLabels = names;
            allyCardStatLabels = hpStats;
            allyCardSpStatLabels = spStats;
            allyHpFillImages = hpFills;
            allySpFillImages = spFills;
            allyCtbFillImages = ctbFills;
            allyActBadges = actBadges;
            allyAttackBuffBadges = attackBadges;
            allyDefenseBuffBadges = defenseBadges;
            allyGuardBadges = guardBadges;
            allyAttackBuffLabels = attackLabels;
            allyDefenseBuffLabels = defenseLabels;
            allyGuardLabels = guardLabels;

            bottomActionBarRoot = actionBarRoot;
            actionActorSmallPortrait = actSmallPort;
            actorPromptLabel = actPromptLbl;
            skillDescLabel = descLbl;
            skillButtons = skBtns;
            skillButtonLabels = skLbls;
            guardBtn = guard;
            bagItemBtn = bagBtn;
            fleeBtn = flee;
            actionCancelBtn = actCancel;

            targetPromptStripRoot = tgtStripRoot;
            targetPromptLabel = tgtPromptLbl;
            confirmBtn = confirm;
            targetCancelBtn = tgtCancel;

            outcomePanelRoot = outRoot;
            outcomeSummaryLabel = outSummary;
            returnToDungeonBtn = returnBtn;

            if (midSprites != null && midSprites.Length >= 6)
            {
                midChu2u = midSprites[0];
                midCatGreen = midSprites[1];
                midCatBlue = midSprites[2];
                midCatYellow = midSprites[3];
                midCatPurple = midSprites[4];
                midCatRed = midSprites[5];
            }
            if (smallSprites != null && smallSprites.Length >= 6)
            {
                smallChu2u = smallSprites[0];
                smallCatGreen = smallSprites[1];
                smallCatBlue = smallSprites[2];
                smallCatYellow = smallSprites[3];
                smallCatPurple = smallSprites[4];
                smallCatRed = smallSprites[5];
            }
            if (breakoutSprites != null && breakoutSprites.Length >= 6)
            {
                breakoutChu2u = breakoutSprites[0];
                breakoutCatGreen = breakoutSprites[1];
                breakoutCatBlue = breakoutSprites[2];
                breakoutCatYellow = breakoutSprites[3];
                breakoutCatPurple = breakoutSprites[4];
                breakoutCatRed = breakoutSprites[5];
            }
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
            UpdateCtbRaceTrack(dt);
        }

        private void UpdateCtbRaceTrack(float dt)
        {
            if (battleFlow == null || battleFlow.Engine == null || ctbChipRects == null) return;
            var engine = battleFlow.Engine;
            var snapshot = engine.GetLiveCtbSnapshot();
            if (_lastCtbActionCount != engine.TotalActionsTaken)
            {
                _lastCtbActionCount = engine.TotalActionsTaken;
                _ctbAnimationTimer = 0f;
                _ctbAnimationDuration = Mathf.Clamp(0.28f + engine.LastCtbStepDuration * 0.006f, 0.28f, 0.42f);
            }
            _ctbAnimationTimer = Mathf.Min(_ctbAnimationDuration, _ctbAnimationTimer + dt);
            float progress = _ctbAnimationDuration > 0f ? _ctbAnimationTimer / _ctbAnimationDuration : 1f;
            progress = progress * progress * (3f - 2f * progress);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);

            for (int i = 0; i < ctbChipRects.Length; i++)
            {
                var rt = ctbChipRects[i];
                if (rt == null) continue;

                bool has = i < snapshot.Count;
                rt.gameObject.SetActive(has);
                if (!has) continue;

                var entry = snapshot[i];
                var u = entry.Unit;
                float previous = Mathf.Clamp01(u.PreviousActionGauge / BattleEngine.CtbThreshold);
                float curNorm = Mathf.Lerp(previous, entry.NormalizedGauge, progress);

                float xAnchor = Mathf.Lerp(0.04f, 0.86f, curNorm);
                bool isAlly = u.Side == BattleSide.Player;
                float yAnchor = isAlly ? 0.54f : 0.46f;

                rt.anchorMin = new Vector2(xAnchor, yAnchor);
                rt.anchorMax = new Vector2(xAnchor, yAnchor);
                rt.anchoredPosition = Vector2.zero;

                float scale = entry.IsCurrentActor ? (1.12f + 0.08f * pulse) : 1f;
                rt.localScale = Vector3.one * scale;
                if (entry.IsCurrentActor) rt.SetAsLastSibling();

                if (ctbChipPortraitImages != null && i < ctbChipPortraitImages.Length && ctbChipPortraitImages[i] != null)
                {
                    ctbChipPortraitImages[i].sprite = ResolveUnitSmallPortrait(u);
                }
                if (ctbChipRimImages != null && i < ctbChipRimImages.Length && ctbChipRimImages[i] != null)
                {
                    ctbChipRimImages[i].color = isAlly
                        ? (entry.IsCurrentActor ? Color.Lerp(CtbAllyActRim, Color.white, 0.25f * pulse) : CtbAllyIdleRim)
                        : (u.IsBossOrFoe || entry.IsCurrentActor ? CtbEnemyBossRim : CtbEnemyIdleRim);
                }
            }
        }

        private void UpdateChannelCardAnimations(float dt)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
            float bob = Mathf.Sin(Time.unscaledTime * 6.0f) * 3.5f;

            for (int i = 0; i < 4; i++)
            {
                float targetY = _allyActingFlags[i] ? 10f : 0f;
                _allyLiftY[i] = Mathf.Lerp(_allyLiftY[i], targetY, 1f - Mathf.Exp(-15f * dt));
                if (allyCardLiftRects != null && i < allyCardLiftRects.Length && allyCardLiftRects[i] != null)
                {
                    allyCardLiftRects[i].anchoredPosition = new Vector2(0f, _allyLiftY[i]);
                }
                if (allyPortraitImages != null && i < allyPortraitImages.Length && allyPortraitImages[i] != null)
                {
                    float targetScale = _allyActingFlags[i] ? 1.07f : 1f;
                    float blend = 1f - Mathf.Exp(-12f * dt);
                    allyPortraitImages[i].rectTransform.localScale = Vector3.Lerp(
                        allyPortraitImages[i].rectTransform.localScale,
                        Vector3.one * targetScale,
                        blend);
                }

                if (allyCommandPointers != null && i < allyCommandPointers.Length && allyCommandPointers[i] != null)
                {
                    bool showPtr = _allyActingFlags[i] && battleFlow.CanAcceptPlayerInput && battleFlow.CommandPhase == BattleCommandPhase.PartyOverview;
                    allyCommandPointers[i].gameObject.SetActive(showPtr);
                    if (showPtr)
                    {
                        allyCommandPointers[i].anchoredPosition = new Vector2(0f, 30f + bob);
                    }
                }

                if (allyCardBorderImages != null && i < allyCardBorderImages.Length && allyCardBorderImages[i] != null)
                {
                    if (_allyActingFlags[i])
                    {
                        allyCardBorderImages[i].color = Color.Lerp(BorderActingColor, Color.white, 0.18f * pulse);
                    }
                    else if (_allyLowHpFlags[i])
                    {
                        allyCardBorderImages[i].color = Color.Lerp(BorderIdleColor, Chu2uPalette.RadarDangerRed, 0.35f + 0.65f * pulse);
                    }
                    else
                    {
                        allyCardBorderImages[i].color = BorderIdleColor;
                    }
                }
            }
        }

        public void ToggleHistoryDrawer()
        {
            _historyExpanded = !_historyExpanded;
            if (historyDrawerRoot != null) historyDrawerRoot.SetActive(_historyExpanded);
            RefreshHistoryDrawerText();
        }

        public void ToggleDetailsDrawer()
        {
            _detailsExpanded = !_detailsExpanded;
            if (detailsDrawerRoot != null) detailsDrawerRoot.SetActive(_detailsExpanded);
            if (detailsToggleLabel != null) detailsToggleLabel.text = _detailsExpanded ? "详情 ▲" : "详情 ▼";
        }

        private void WireButtonsOnce()
        {
            if (_listenersWired) return;
            _listenersWired = true;

            if (logToggleButton != null) logToggleButton.onClick.AddListener(ToggleHistoryDrawer);
            if (historyCloseBtn != null) historyCloseBtn.onClick.AddListener(() => { _historyExpanded = false; if (historyDrawerRoot != null) historyDrawerRoot.SetActive(false); });
            if (detailsToggleBtn != null) detailsToggleBtn.onClick.AddListener(ToggleDetailsDrawer);
            if (battlePartyMenuBtn != null) battlePartyMenuBtn.onClick.AddListener(() => partyMenu?.OpenMenu(initialBagTab: false));

            if (bottomPartyBarTriggerBtn != null)
            {
                bottomPartyBarTriggerBtn.onClick.AddListener(() => battleFlow?.OpenActionMenu());
            }

            if (allyCardButtons != null)
            {
                for (int i = 0; i < allyCardButtons.Length; i++)
                {
                    if (allyCardButtons[i] != null)
                    {
                        allyCardButtons[i].onClick.AddListener(() =>
                        {
                            if (battleFlow == null || !battleFlow.CanAcceptPlayerInput) return;
                            if (battleFlow.CommandPhase == BattleCommandPhase.PartyOverview)
                            {
                                battleFlow.OpenActionMenu();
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
                        skillButtons[i].onClick.AddListener(() => battleFlow?.SelectSkillIndex(idx, enterTargetPick: true));
                    }
                }
            }

            if (guardBtn != null)        guardBtn.onClick.AddListener(() => battleFlow?.ExecuteGuardForCurrentActor());
            if (bagItemBtn != null)      bagItemBtn.onClick.AddListener(() => partyMenu?.OpenMenu(initialBagTab: true));
            if (fleeBtn != null)         fleeBtn.onClick.AddListener(() => battleFlow?.FleeBattle());
            if (actionCancelBtn != null) actionCancelBtn.onClick.AddListener(() => battleFlow?.CancelToPartyOverview());

            if (confirmBtn != null)         confirmBtn.onClick.AddListener(() => battleFlow?.ConfirmCurrentPlayerAction());
            if (targetCancelBtn != null)    targetCancelBtn.onClick.AddListener(() => battleFlow?.CancelTargetPickToActionMenu());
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
                    pixelDungeonViewport.anchorMin = Vector2.zero;
                    pixelDungeonViewport.anchorMax = Vector2.one;
                    pixelDungeonViewport.offsetMin = Vector2.zero;
                    pixelDungeonViewport.offsetMax = Vector2.zero;
                }
            }
            if (battleOverlayRoot != null) battleOverlayRoot.SetActive(inBattle);

            if (inBattle)
            {
                _fadingQueue.Clear();
                _historyExpanded = false;
                _detailsExpanded = false;
                if (historyDrawerRoot != null) historyDrawerRoot.SetActive(false);
                if (detailsDrawerRoot != null) detailsDrawerRoot.SetActive(false);
                if (detailsToggleLabel != null) detailsToggleLabel.text = "详情 ▼";
                RefreshBattleUi();
                UpdateFadingLogQueue(0f);
                UpdateCtbRaceTrack(1f);
            }
        }

        private void HandleCombatLogPushed(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            _fadingQueue.Add(new FadingLogEntry { Text = line, Age = 0f });
            int cap = fadingQueueLabels != null ? fadingQueueLabels.Length : 10;
            while (_fadingQueue.Count > Mathf.Max(1, cap))
            {
                _fadingQueue.RemoveAt(0);
            }
            if (logBadgeCountLabel != null && battleFlow != null)
            {
                logBadgeCountLabel.text = battleFlow.CombatLogHistory.Count.ToString();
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
            int start = Mathf.Max(0, hist.Count - 18);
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
            bool finished = engine.Outcome != BattleOutcome.InProgress;
            bool playerTurn = battleFlow.CanAcceptPlayerInput;
            var actor = engine.CurrentActor;
            var phase = battleFlow.CommandPhase;

            // 1. Top-Right Compact Wave & CTB Counter + Details Drawer Contents
            if (compactWaveActionLabel != null)
            {
                compactWaveActionLabel.text = $"W{engine.CurrentWaveNumber}/{engine.TotalWaves} · 行动 #{engine.TotalActionsTaken + 1}";
            }
            if (titleLabel != null) titleLabel.text = engine.EncounterTitle;
            if (formationLabel != null) formationLabel.text = $"阵型：{form.DisplayName}（{form.BonusSummary}）";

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
                string resStr = form.OshiResonanceCount > 0 ? $" · 推活共鸣×{form.OshiResonanceCount}" : string.Empty;
                hiddenSupportSummaryLabel.text = $"隐藏助战 {form.ActiveSupportCount}/4{resStr}（全额EXP）：{sup}";
            }
            if (enemyWaveSummaryLabel != null)
            {
                var livingEnemies = engine.GetActiveLivingUnits(BattleSide.Enemy);
                var queued = engine.GetQueuedWaveEnemies();
                var sb = new System.Text.StringBuilder();
                sb.Append($"敌方当前 ({livingEnemies.Count})：");
                for (int i = 0; i < livingEnemies.Count; i++)
                {
                    if (i > 0) sb.Append(" / ");
                    var e = livingEnemies[i];
                    sb.Append($"{e.DisplayName} {e.Hp}/{e.MaxHp}");
                }
                if (queued.Count > 0) sb.Append($"\n后排虚化增援：{queued.Count} 体待命");
                enemyWaveSummaryLabel.text = sb.ToString();
            }

            // 2. Bottom Full-Width Panel Mode Switch (PartyOverview / ActionSelect / TargetPick / Finished)
            bool showActionBar = !finished && playerTurn && phase == BattleCommandPhase.ActionSelect;
            bool showPartyBar  = !finished;
            bool showTargetBar = !finished && playerTurn && phase == BattleCommandPhase.TargetPick && battleFlow.SelectedSkill != null;

            if (bottomPartyBarRoot != null)    bottomPartyBarRoot.SetActive(showPartyBar);
            if (bottomActionBarRoot != null)   bottomActionBarRoot.SetActive(showActionBar);
            if (targetPromptStripRoot != null) targetPromptStripRoot.SetActive(showTargetBar);
            if (outcomePanelRoot != null)      outcomePanelRoot.SetActive(finished);

            // 3. Refresh Bottom 4 Breakout Party Cards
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
                    bool isActing = actor == ally && !finished;
                    float hpRatio = Mathf.Clamp01(ally.Hp / (float)Mathf.Max(1, ally.MaxHp));
                    float spRatio = ally.MaxSp > 0 ? Mathf.Clamp01(ally.Sp / (float)ally.MaxSp) : 0f;
                    float ctbRatio = Mathf.Clamp01(ally.ActionGauge / BattleEngine.CtbThreshold);

                    if (i < 4)
                    {
                        _allyActingFlags[i] = isActing;
                        _allyLowHpFlags[i] = ally.IsAlive && hpRatio < 0.35f;
                    }

                    var bgTarget = (allyCardLiftRects != null && i < allyCardLiftRects.Length && allyCardLiftRects[i] != null)
                        ? allyCardLiftRects[i].gameObject
                        : cardRt.gameObject;
                    var bg = bgTarget.GetComponent<UnityEngine.UI.Image>();
                    if (bg != null) bg.color = isActing ? CardActingColor : CardIdleColor;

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
                            allyStatusPillLabels[i].text = "离线";
                            allyStatusPillLabels[i].color = Chu2uPalette.UiTextLight;
                        }
                        else
                        {
                            bool isFront = ally.Slot.Row == BattleRowKind.Front;
                            allyStatusPillImages[i].color = isFront
                                ? new Color(0.84f, 0.64f, 0.22f, 0.98f)
                                : new Color(0.32f, 0.56f, 0.84f, 0.98f);
                            allyStatusPillLabels[i].text = isFront ? "前" : "后";
                            allyStatusPillLabels[i].color = isFront ? InkDarkColor : Color.white;
                        }
                    }

                    if (allyPortraitImages != null && i < allyPortraitImages.Length && allyPortraitImages[i] != null)
                    {
                        allyPortraitImages[i].sprite = ResolveUnitBreakoutPortrait(ally);
                        allyPortraitImages[i].color = ally.IsAlive ? Color.white : new Color(0.42f, 0.44f, 0.50f, 1f);
                    }

                    bool hasAttackBuff = ally.AttackBuffTurns > 0;
                    bool hasDefenseBuff = ally.DefenseBuffTurns > 0;
                    bool isGuarding = ally.IsGuarding;
                    if (allyActBadges != null && i < allyActBadges.Length && allyActBadges[i] != null)
                    {
                        allyActBadges[i].gameObject.SetActive(isActing);
                    }
                    if (allyAttackBuffBadges != null && i < allyAttackBuffBadges.Length && allyAttackBuffBadges[i] != null)
                    {
                        allyAttackBuffBadges[i].gameObject.SetActive(hasAttackBuff);
                    }
                    if (allyAttackBuffLabels != null && i < allyAttackBuffLabels.Length && allyAttackBuffLabels[i] != null)
                    {
                        allyAttackBuffLabels[i].text = hasAttackBuff ? $"攻↑{ally.AttackBuffTurns}" : "攻↑";
                    }
                    if (allyDefenseBuffBadges != null && i < allyDefenseBuffBadges.Length && allyDefenseBuffBadges[i] != null)
                    {
                        allyDefenseBuffBadges[i].gameObject.SetActive(hasDefenseBuff);
                    }
                    if (allyDefenseBuffLabels != null && i < allyDefenseBuffLabels.Length && allyDefenseBuffLabels[i] != null)
                    {
                        allyDefenseBuffLabels[i].text = hasDefenseBuff ? $"防↑{ally.DefenseBuffTurns}" : "防↑";
                    }
                    if (allyGuardBadges != null && i < allyGuardBadges.Length && allyGuardBadges[i] != null)
                    {
                        allyGuardBadges[i].gameObject.SetActive(isGuarding);
                    }

                    if (allyCardNameLabels != null && i < allyCardNameLabels.Length && allyCardNameLabels[i] != null)
                    {
                        allyCardNameLabels[i].text = ally.DisplayName;
                        allyCardNameLabels[i].color = ally.IsAlive
                            ? (isActing ? Chu2uPalette.UiAccentLime : Chu2uPalette.UiTextLight)
                            : Chu2uPalette.RadarDangerRed;
                    }
                    if (allyCardStatLabels != null && i < allyCardStatLabels.Length && allyCardStatLabels[i] != null)
                    {
                        allyCardStatLabels[i].text = $"{ally.Hp}/{ally.MaxHp}";
                    }
                    if (allyCardSpStatLabels != null && i < allyCardSpStatLabels.Length && allyCardSpStatLabels[i] != null)
                    {
                        allyCardSpStatLabels[i].text = $"{ally.Sp}/{ally.MaxSp}";
                    }
                    if (allyHpFillImages != null && i < allyHpFillImages.Length && allyHpFillImages[i] != null)
                    {
                        allyHpFillImages[i].fillAmount = hpRatio;
                        allyHpFillImages[i].color = hpRatio < 0.35f ? Chu2uPalette.RadarDangerRed : Chu2uPalette.RadarSafeGreen;
                    }
                    if (allySpFillImages != null && i < allySpFillImages.Length && allySpFillImages[i] != null)
                    {
                        allySpFillImages[i].fillAmount = spRatio;
                    }
                    if (allyCtbFillImages != null && i < allyCtbFillImages.Length && allyCtbFillImages[i] != null)
                    {
                        allyCtbFillImages[i].fillAmount = ctbRatio;
                    }
                }
            }

            // 4. Refresh On-Demand Action Bar
            if (showActionBar && actor != null)
            {
                if (actionActorSmallPortrait != null) actionActorSmallPortrait.sprite = ResolveUnitSmallPortrait(actor);
                if (actorPromptLabel != null)
                {
                    actorPromptLabel.text = $"【{actor.DisplayName}】行动指令";
                }
                if (skillDescLabel != null)
                {
                    var selectedSkill = battleFlow.SelectedSkill;
                    skillDescLabel.text = selectedSkill != null && !string.IsNullOrEmpty(selectedSkill.Description)
                        ? selectedSkill.Description
                        : "数字键 1–5 选技 · G 防御 · 右键/Esc 返回";
                }

                if (skillButtons != null && skillButtonLabels != null)
                {
                    var skills = actor.Skills;
                    for (int i = 0; i < skillButtons.Length; i++)
                    {
                        bool hasSkill = skills != null && i < skills.Count;
                        if (skillButtons[i] != null) skillButtons[i].gameObject.SetActive(hasSkill);
                        if (!hasSkill) continue;

                        var sk = skills[i];
                        bool canAfford = actor.Sp >= sk.SpCost;
                        bool isSel = battleFlow.SelectedSkill == sk;
                        skillButtons[i].interactable = canAfford;

                        var bg = skillButtons[i].GetComponent<UnityEngine.UI.Image>();
                        if (bg != null) bg.color = !canAfford ? SkillLockedColor : (isSel ? SkillActiveColor : SkillIdleColor);

                        string spTag = sk.SpCost > 0 ? $"{sk.SpCost}SP" : "0SP";
                        skillButtonLabels[i].text = $"[{i + 1}] {sk.DisplayName} · {spTag}";
                        skillButtonLabels[i].color = !canAfford
                            ? new Color(0.55f, 0.58f, 0.65f, 1f)
                            : (isSel ? InkDarkColor : Chu2uPalette.UiTextLight);
                    }
                }

                if (guardBtn != null) guardBtn.interactable = playerTurn;
                if (bagItemBtn != null) bagItemBtn.interactable = playerTurn;
                if (fleeBtn != null) fleeBtn.interactable = true;
            }

            // 5. Refresh Floating Target Selection Strip
            if (showTargetBar && battleFlow.SelectedSkill != null)
            {
                var sk = battleFlow.SelectedSkill;
                string targetName = sk.TargetsAllies ? "我方队友" : "敌方目标";
                if (!sk.TargetsAllies)
                {
                    var aimed = engine.GetActiveUnitAt(BattleSide.Enemy, battleFlow.SelectedTargetSlot);
                    if (aimed != null) targetName = $"{aimed.DisplayName} (HP {aimed.Hp}/{aimed.MaxHp})";
                }
                if (targetPromptLabel != null)
                {
                    targetPromptLabel.text = $"点击 3D 目标释放「{sk.DisplayName}」({sk.PatternShortLabel()}) · 当前锁定：{targetName} · 右键/Esc 返回";
                }
                if (confirmBtn != null) confirmBtn.interactable = playerTurn;
            }

            // 6. Outcome Banner
            if (finished && outcomeSummaryLabel != null)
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
                    outcomeSummaryLabel.text = "小队信号中断……点击返回迷宫重整队形（HP/SP 将自动恢复）。";
                    outcomeSummaryLabel.color = Chu2uPalette.RadarDangerRed;
                }
            }
        }

        private Sprite ResolveMiddlePortrait(FanMascotSpecies species)
        {
            switch (species)
            {
                case FanMascotSpecies.Chu2u:           return midChu2u;
                case FanMascotSpecies.CosmicCatGreen:  return midCatGreen;
                case FanMascotSpecies.CosmicCatBlue:   return midCatBlue;
                case FanMascotSpecies.CosmicCatYellow: return midCatYellow;
                case FanMascotSpecies.CosmicCatPurple: return midCatPurple;
                case FanMascotSpecies.CosmicCatRed:    return midCatRed;
                default:                               return midCatGreen;
            }
        }

        private Sprite ResolveBreakoutPortrait(FanMascotSpecies species)
        {
            switch (species)
            {
                case FanMascotSpecies.Chu2u:           return breakoutChu2u;
                case FanMascotSpecies.CosmicCatGreen:  return breakoutCatGreen;
                case FanMascotSpecies.CosmicCatBlue:   return breakoutCatBlue;
                case FanMascotSpecies.CosmicCatYellow: return breakoutCatYellow;
                case FanMascotSpecies.CosmicCatPurple: return breakoutCatPurple;
                case FanMascotSpecies.CosmicCatRed:    return breakoutCatRed;
                default:                               return breakoutCatGreen;
            }
        }

        private Sprite ResolveUnitBreakoutPortrait(BattleUnitState unit)
        {
            if (unit != null && extendedPortraits != null)
            {
                var p = extendedPortraits.ResolveBreakout(unit.MorphVariant, unit.Species);
                if (p != null) return p;
            }
            return ResolveBreakoutPortrait(unit != null ? unit.Species : FanMascotSpecies.Chu2u);
        }

        private Sprite ResolveUnitSmallPortrait(BattleUnitState unit)
        {
            if (unit != null && extendedPortraits != null)
            {
                var p = extendedPortraits.ResolveSmall(unit.MorphVariant, unit.Species);
                if (p != null) return p;
            }
            return ResolveSmallPortrait(unit != null ? unit.Species : FanMascotSpecies.Chu2u);
        }

        private Sprite ResolveSmallPortrait(FanMascotSpecies species)
        {
            switch (species)
            {
                case FanMascotSpecies.Chu2u:           return smallChu2u;
                case FanMascotSpecies.CosmicCatGreen:  return smallCatGreen;
                case FanMascotSpecies.CosmicCatBlue:   return smallCatBlue;
                case FanMascotSpecies.CosmicCatYellow: return smallCatYellow;
                case FanMascotSpecies.CosmicCatPurple: return smallCatPurple;
                case FanMascotSpecies.CosmicCatRed:    return smallCatRed;
                default:                               return smallCatGreen;
            }
        }
    }
}
