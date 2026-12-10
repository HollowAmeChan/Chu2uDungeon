using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Core;
using Chu2uDungeon.Presentation;

namespace Chu2uDungeon.UI
{
    public enum PartyModalTab
    {
        Squad4x4 = 0,
        RosterOverview = 1,
        FusionLab = 2,
        Bag = 3
    }

    public enum OverviewCategoryFilter
    {
        All = 0,
        StreamersOnly = 1,
        FansOnly = 2
    }

    public enum OverviewFactionFilter
    {
        All = 0,
        Chu2u = 1,
        Viridis = 2,
        Sumire = 3,
        FusionTagOnly = 4,
        LockedOnly = 5
    }

    public enum OverviewSortMode
    {
        Power = 0,
        Level = 1,
        Affinity = 2
    }

    /// <summary>
    /// Unified Party, 4+4 Paired Formation, Streamer/Fan Roster Overview, Live 3D Turntable Preview,
    /// Fan Fusion Tag Laboratory, and Consumable Bag Modal.
    /// Automatically enforces Safe-Floor vs Maze-Lock rules from PartyInventoryModel.
    /// </summary>
    public class PartyMenuController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private DungeonPlayerController playerController;
        [SerializeField] private BattleFlowController battleFlow;
        [SerializeField] private RosterStudioPreviewController studioPreview;
        [SerializeField] private Font uiFont;

        [Header("UI Skin Sprites & Portrait Bank")]
        [SerializeField] private Sprite sprSlantedCardBody;
        [SerializeField] private Sprite sprSlantedCardBorder;
        [SerializeField] private Sprite sprSlantedButton;
        [SerializeField] private Sprite sprSlantedTag;
        [SerializeField] private Sprite sprBadgePill;
        [SerializeField] private Sprite sprBarSmoothTrack;
        [SerializeField] private Sprite sprBarFill;
        [SerializeField] private RosterPortraitBank portraitBank = new RosterPortraitBank();

        [Header("External Open Trigger (Exploration Top-Left)")]
        [SerializeField] private GameObject explorePartyDockRoot;
        [SerializeField] private UnityEngine.UI.Button explorePartyOpenBtn;
        [SerializeField] private UnityEngine.UI.Image exploreLeadSmallPortrait;
        [SerializeField] private UnityEngine.UI.Text exploreLeadNameLabel;
        [SerializeField] private UnityEngine.UI.Text exploreBagCountLabel;

        [Header("Modal Root & Top Navigation")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private UnityEngine.UI.Button tabSquadBtn;
        [SerializeField] private UnityEngine.UI.Button tabOverviewBtn;
        [SerializeField] private UnityEngine.UI.Button tabFusionBtn;
        [SerializeField] private UnityEngine.UI.Button tabBagBtn;
        [SerializeField] private UnityEngine.UI.Button closeBtn;
        [SerializeField] private UnityEngine.UI.Text modalContextLabel;
        [SerializeField] private UnityEngine.UI.Text modalFeedbackLabel;
        [SerializeField] private GameObject squadTabRoot;
        [SerializeField] private GameObject overviewTabRoot;
        [SerializeField] private GameObject fusionTabRoot;
        [SerializeField] private GameObject bagTabRoot;

        [Header("Tab 1: 4+4 Paired Formation Board")]
        [SerializeField] private UnityEngine.UI.Text squadFormationHeaderLabel;
        [SerializeField] private UnityEngine.UI.Text squadResonanceSummaryLabel;
        [SerializeField] private UnityEngine.UI.Image[] pairActiveBorders;
        [SerializeField] private UnityEngine.UI.Image[] pairActivePortraits;
        [SerializeField] private UnityEngine.UI.Text[] pairActiveRowBadges;
        [SerializeField] private UnityEngine.UI.Text[] pairActiveCategoryBadges;
        [SerializeField] private UnityEngine.UI.Text[] pairActiveNameLabels;
        [SerializeField] private UnityEngine.UI.Text[] pairActiveStatsLabels;
        [SerializeField] private UnityEngine.UI.Image[] pairActiveHpFills;
        [SerializeField] private UnityEngine.UI.Image[] pairActiveSpFills;
        [SerializeField] private UnityEngine.UI.Button[] pairSetLeadButtons;
        [SerializeField] private UnityEngine.UI.Text[] pairSetLeadLabels;
        [SerializeField] private UnityEngine.UI.Button[] pairToggleRowButtons;
        [SerializeField] private UnityEngine.UI.Text[] pairToggleRowLabels;
        [SerializeField] private UnityEngine.UI.Button[] pairSwapActiveButtons;
        [SerializeField] private UnityEngine.UI.Text[] pairSwapActiveLabels;

        [SerializeField] private UnityEngine.UI.Image[] pairResonanceBadgeBgs;
        [SerializeField] private UnityEngine.UI.Text[] pairResonanceLabels;

        [SerializeField] private UnityEngine.UI.Image[] pairSupportPortraits;
        [SerializeField] private UnityEngine.UI.Text[] pairSupportNameLabels;
        [SerializeField] private UnityEngine.UI.Text[] pairSupportInfoLabels;
        [SerializeField] private UnityEngine.UI.Text[] pairSupportLockLabels;
        [SerializeField] private UnityEngine.UI.Button[] pairInspectSupportButtons;
        [SerializeField] private UnityEngine.UI.Button[] pairSwapSupportButtons;
        [SerializeField] private UnityEngine.UI.Text[] pairSwapSupportLabels;
        [SerializeField] private UnityEngine.UI.Button[] pairClearSupportButtons;

        [Header("Tab 1: Inline Slot Picker Drawer")]
        [SerializeField] private GameObject slotPickerRoot;
        [SerializeField] private UnityEngine.UI.Text slotPickerTitleLabel;
        [SerializeField] private RectTransform slotPickerContent;
        [SerializeField] private UnityEngine.UI.Button slotPickerCloseBtn;

        [Header("Tab 2: Roster Overview & Inspector")]
        [SerializeField] private UnityEngine.UI.Button[] overviewCatButtons; // All, Streamer, Fan
        [SerializeField] private UnityEngine.UI.Button[] overviewFactionButtons; // All, Chu2u, Viridis, Sumire, FusionTag, Locked
        [SerializeField] private UnityEngine.UI.Button overviewSortBtn;
        [SerializeField] private UnityEngine.UI.Text overviewSortLabel;
        [SerializeField] private UnityEngine.UI.Text overviewCountLabel;
        [SerializeField] private RectTransform overviewListContent;

        [SerializeField] private UnityEngine.UI.Image inspectorPortraitImage;
        [SerializeField] private UnityEngine.UI.RawImage inspector3DRawImage;
        [SerializeField] private RosterPreviewDragSurface inspector3DDragSurface;
        [SerializeField] private UnityEngine.UI.Button inspectorToggle3DBtn;
        [SerializeField] private UnityEngine.UI.Text inspectorToggle3DLabel;
        [SerializeField] private UnityEngine.UI.Button inspectorResetOrbitBtn;
        [SerializeField] private UnityEngine.UI.Text inspectorTitleLabel;
        [SerializeField] private UnityEngine.UI.Text inspectorBadgesLabel;
        [SerializeField] private UnityEngine.UI.Text inspectorQuoteLabel;
        [SerializeField] private UnityEngine.UI.InputField inspectorNicknameInput;
        [SerializeField] private UnityEngine.UI.Button inspectorNicknameApplyBtn;
        [SerializeField] private UnityEngine.UI.Button inspectorLockToggleBtn;
        [SerializeField] private UnityEngine.UI.Text inspectorLockToggleLabel;
        [SerializeField] private UnityEngine.UI.Text inspectorStatsLabel;
        [SerializeField] private UnityEngine.UI.Text inspectorSupportPreviewLabel;
        [SerializeField] private UnityEngine.UI.Text inspectorTraitsAndTagsLabel;
        [SerializeField] private UnityEngine.UI.Text inspectorAccessoryLabel;
        [SerializeField] private UnityEngine.UI.Button inspectorReincarnateBtn;
        [SerializeField] private UnityEngine.UI.Button inspectorOpenFusionBtn;
        [SerializeField] private UnityEngine.UI.Button inspectorGoSquadBtn;

        [Header("Tab 3: Fan Fusion Lab")]
        [SerializeField] private UnityEngine.UI.Button fusionPickSlotABtn;
        [SerializeField] private UnityEngine.UI.Text fusionPickSlotALabel;
        [SerializeField] private UnityEngine.UI.Button fusionPickSlotBBtn;
        [SerializeField] private UnityEngine.UI.Text fusionPickSlotBLabel;
        [SerializeField] private RectTransform fusionCandidateContent;
        [SerializeField] private UnityEngine.UI.Image fusionResultPortrait;
        [SerializeField] private UnityEngine.UI.Text fusionRecipeTitleLabel;
        [SerializeField] private UnityEngine.UI.Text fusionResultNameLabel;
        [SerializeField] private UnityEngine.UI.Text fusionResultStatsLabel;
        [SerializeField] private UnityEngine.UI.Text fusionResultTagsLabel;
        [SerializeField] private UnityEngine.UI.Button fusionSwapParentsBtn;
        [SerializeField] private UnityEngine.UI.Button fusionExecuteBtn;
        [SerializeField] private UnityEngine.UI.Text fusionExecuteLabel;

        [Header("Tab 4: Bag Tab (Target Selector + 3 Consumables)")]
        [SerializeField] private UnityEngine.UI.Button[] bagTargetButtons;
        [SerializeField] private UnityEngine.UI.Text[] bagTargetLabels;
        [SerializeField] private UnityEngine.UI.Text[] bagItemNameLabels;
        [SerializeField] private UnityEngine.UI.Text[] bagItemDescLabels;
        [SerializeField] private UnityEngine.UI.Button[] bagItemUseButtons;
        [SerializeField] private UnityEngine.UI.Text[] bagItemUseLabels;

        // Legacy fallback portraits (for backwards compatibility)
        [SerializeField] private Sprite fullChu2u;
        [SerializeField] private Sprite fullCatGreen;
        [SerializeField] private Sprite fullCatBlue;
        [SerializeField] private Sprite fullCatYellow;
        [SerializeField] private Sprite fullCatPurple;
        [SerializeField] private Sprite fullCatRed;
        [SerializeField] private Sprite smallChu2u;
        [SerializeField] private Sprite smallCatGreen;
        [SerializeField] private Sprite smallCatBlue;
        [SerializeField] private Sprite smallCatYellow;
        [SerializeField] private Sprite smallCatPurple;
        [SerializeField] private Sprite smallCatRed;

        [SerializeField] private bool useBlankIconPlaceholders = true;

        private bool _isOpen;
        private PartyModalTab _activeTab = PartyModalTab.Squad4x4;
        private OverviewCategoryFilter _catFilter = OverviewCategoryFilter.All;
        private OverviewFactionFilter _factionFilter = OverviewFactionFilter.All;
        private OverviewSortMode _sortMode = OverviewSortMode.Power;
        private string _selectedUid = "streamer_chu2u";
        private bool _show3DPreview = true;

        private bool _pickingSlotOpen;
        private bool _pickingSlotIsSupport;
        private int _pickingSlotIndex;

        private bool _pickingFusionParentB;
        private string _fusionParentAUid = "fan_cat_purple_02";
        private string _fusionParentBUid = "fan_chloro_emo_01";

        private int _selectedBagTargetIdx;
        private bool _listenersWired;

        public bool IsOpen => _isOpen;
        public PartyModalTab ActiveTab => _activeTab;

        // Minimal Gray-Box Debug Fallback Palette (Docs/Design/UI_Architecture_And_DebugFallback_Spec.md)
        private static readonly Color TabActiveBg   = new Color(0.78f, 0.80f, 0.83f, 1.00f);
        private static readonly Color TabIdleBg     = new Color(0.22f, 0.24f, 0.27f, 1.00f);
        private static readonly Color InkDark       = new Color(0.08f, 0.09f, 0.11f, 1.00f);
        private static readonly Color TextPrimary   = new Color(0.92f, 0.935f, 0.955f, 1.00f);
        private static readonly Color TextMuted     = new Color(0.70f, 0.74f, 0.79f, 1.00f);
        private static readonly Color BorderIdle    = new Color(0.31f, 0.34f, 0.38f, 1.00f);
        private static readonly Color BorderLead    = new Color(0.78f, 0.81f, 0.86f, 1.00f);
        private static readonly Color LockAmber     = new Color(0.84f, 0.74f, 0.56f, 1.00f);
        private static readonly Color OshiPink      = new Color(0.56f, 0.60f, 0.66f, 1.00f);
        private static readonly Color BtnDisabledBg = new Color(0.13f, 0.14f, 0.17f, 0.92f);
        private static readonly Color BtnActionBg   = new Color(0.22f, 0.24f, 0.27f, 1.00f);
        private static readonly Color BtnDangerBg   = new Color(0.32f, 0.20f, 0.22f, 1.00f);
        private static readonly Color IconBlankBg   = new Color(0.20f, 0.22f, 0.25f, 1.00f);
        private static readonly Color IconEmptyBg   = new Color(0.14f, 0.15f, 0.18f, 0.70f);

        public void ConfigureCore(
            DungeonPlayerController playerCtrl,
            BattleFlowController flow,
            RosterStudioPreviewController previewCtrl,
            Font font,
            Sprite slantedBody,
            Sprite slantedBorder,
            Sprite slantedBtn,
            Sprite slantedTag,
            Sprite badgePill,
            Sprite barTrack,
            Sprite barFill,
            RosterPortraitBank bank)
        {
            playerController = playerCtrl;
            battleFlow = flow;
            studioPreview = previewCtrl;
            uiFont = font;
            sprSlantedCardBody = slantedBody;
            sprSlantedCardBorder = slantedBorder;
            sprSlantedButton = slantedBtn;
            sprSlantedTag = slantedTag;
            sprBadgePill = badgePill;
            sprBarSmoothTrack = barTrack;
            sprBarFill = barFill;
            portraitBank = bank;
        }

        public void ConfigureExternalAndNavigation(
            GameObject expDockRoot,
            UnityEngine.UI.Button expOpenBtn,
            UnityEngine.UI.Image expLeadIcon,
            UnityEngine.UI.Text expLeadName,
            UnityEngine.UI.Text expBagCnt,
            GameObject root,
            UnityEngine.UI.Button squadTab,
            UnityEngine.UI.Button overviewTab,
            UnityEngine.UI.Button fusionTab,
            UnityEngine.UI.Button bagTab,
            UnityEngine.UI.Button closeButton,
            UnityEngine.UI.Text contextLbl,
            UnityEngine.UI.Text feedbackLbl,
            GameObject squadRoot,
            GameObject overviewRoot,
            GameObject fusionRoot,
            GameObject bagRoot)
        {
            explorePartyDockRoot = expDockRoot;
            explorePartyOpenBtn = expOpenBtn;
            exploreLeadSmallPortrait = expLeadIcon;
            exploreLeadNameLabel = expLeadName;
            exploreBagCountLabel = expBagCnt;
            modalRoot = root;
            tabSquadBtn = squadTab;
            tabOverviewBtn = overviewTab;
            tabFusionBtn = fusionTab;
            tabBagBtn = bagTab;
            closeBtn = closeButton;
            modalContextLabel = contextLbl;
            modalFeedbackLabel = feedbackLbl;
            squadTabRoot = squadRoot;
            overviewTabRoot = overviewRoot;
            fusionTabRoot = fusionRoot;
            bagTabRoot = bagRoot;
        }

        public void ConfigureSquadTab(
            UnityEngine.UI.Text formHeader,
            UnityEngine.UI.Text resSummary,
            UnityEngine.UI.Image[] actBorders,
            UnityEngine.UI.Image[] actPortraits,
            UnityEngine.UI.Text[] actRowBadges,
            UnityEngine.UI.Text[] actCatBadges,
            UnityEngine.UI.Text[] actNames,
            UnityEngine.UI.Text[] actStats,
            UnityEngine.UI.Image[] actHpFills,
            UnityEngine.UI.Image[] actSpFills,
            UnityEngine.UI.Button[] leadBtns,
            UnityEngine.UI.Text[] leadLbls,
            UnityEngine.UI.Button[] rowBtns,
            UnityEngine.UI.Text[] rowLbls,
            UnityEngine.UI.Button[] swapActBtns,
            UnityEngine.UI.Text[] swapActLbls,
            UnityEngine.UI.Image[] resBadgeBgs,
            UnityEngine.UI.Text[] resLabels,
            UnityEngine.UI.Image[] supPortraits,
            UnityEngine.UI.Text[] supNames,
            UnityEngine.UI.Text[] supInfos,
            UnityEngine.UI.Text[] supLocks,
            UnityEngine.UI.Button[] supInspectBtns,
            UnityEngine.UI.Button[] supSwapBtns,
            UnityEngine.UI.Text[] supSwapLbls,
            UnityEngine.UI.Button[] supClearBtns,
            GameObject pickerRoot,
            UnityEngine.UI.Text pickerTitle,
            RectTransform pickerContent,
            UnityEngine.UI.Button pickerClose)
        {
            squadFormationHeaderLabel = formHeader;
            squadResonanceSummaryLabel = resSummary;
            pairActiveBorders = actBorders;
            pairActivePortraits = actPortraits;
            pairActiveRowBadges = actRowBadges;
            pairActiveCategoryBadges = actCatBadges;
            pairActiveNameLabels = actNames;
            pairActiveStatsLabels = actStats;
            pairActiveHpFills = actHpFills;
            pairActiveSpFills = actSpFills;
            pairSetLeadButtons = leadBtns;
            pairSetLeadLabels = leadLbls;
            pairToggleRowButtons = rowBtns;
            pairToggleRowLabels = rowLbls;
            pairSwapActiveButtons = swapActBtns;
            pairSwapActiveLabels = swapActLbls;
            pairResonanceBadgeBgs = resBadgeBgs;
            pairResonanceLabels = resLabels;
            pairSupportPortraits = supPortraits;
            pairSupportNameLabels = supNames;
            pairSupportInfoLabels = supInfos;
            pairSupportLockLabels = supLocks;
            pairInspectSupportButtons = supInspectBtns;
            pairSwapSupportButtons = supSwapBtns;
            pairSwapSupportLabels = supSwapLbls;
            pairClearSupportButtons = supClearBtns;
            slotPickerRoot = pickerRoot;
            slotPickerTitleLabel = pickerTitle;
            slotPickerContent = pickerContent;
            slotPickerCloseBtn = pickerClose;
        }

        public void ConfigureOverviewTab(
            UnityEngine.UI.Button[] catBtns,
            UnityEngine.UI.Button[] factionBtns,
            UnityEngine.UI.Button sortBtn,
            UnityEngine.UI.Text sortLbl,
            UnityEngine.UI.Text countLbl,
            RectTransform listContent,
            UnityEngine.UI.Image portraitImg,
            UnityEngine.UI.RawImage preview3DRaw,
            RosterPreviewDragSurface dragSurface,
            UnityEngine.UI.Button toggle3DBtn,
            UnityEngine.UI.Text toggle3DLbl,
            UnityEngine.UI.Button resetOrbitBtn,
            UnityEngine.UI.Text titleLbl,
            UnityEngine.UI.Text badgesLbl,
            UnityEngine.UI.Text quoteLbl,
            UnityEngine.UI.InputField nickInput,
            UnityEngine.UI.Button nickApplyBtn,
            UnityEngine.UI.Button lockBtn,
            UnityEngine.UI.Text lockLbl,
            UnityEngine.UI.Text statsLbl,
            UnityEngine.UI.Text supPreviewLbl,
            UnityEngine.UI.Text traitsTagsLbl,
            UnityEngine.UI.Text accLbl,
            UnityEngine.UI.Button reincarnateBtn,
            UnityEngine.UI.Button openFusionBtn,
            UnityEngine.UI.Button goSquadBtn)
        {
            overviewCatButtons = catBtns;
            overviewFactionButtons = factionBtns;
            overviewSortBtn = sortBtn;
            overviewSortLabel = sortLbl;
            overviewCountLabel = countLbl;
            overviewListContent = listContent;
            inspectorPortraitImage = portraitImg;
            inspector3DRawImage = preview3DRaw;
            inspector3DDragSurface = dragSurface;
            inspectorToggle3DBtn = toggle3DBtn;
            inspectorToggle3DLabel = toggle3DLbl;
            inspectorResetOrbitBtn = resetOrbitBtn;
            inspectorTitleLabel = titleLbl;
            inspectorBadgesLabel = badgesLbl;
            inspectorQuoteLabel = quoteLbl;
            inspectorNicknameInput = nickInput;
            inspectorNicknameApplyBtn = nickApplyBtn;
            inspectorLockToggleBtn = lockBtn;
            inspectorLockToggleLabel = lockLbl;
            inspectorStatsLabel = statsLbl;
            inspectorSupportPreviewLabel = supPreviewLbl;
            inspectorTraitsAndTagsLabel = traitsTagsLbl;
            inspectorAccessoryLabel = accLbl;
            inspectorReincarnateBtn = reincarnateBtn;
            inspectorOpenFusionBtn = openFusionBtn;
            inspectorGoSquadBtn = goSquadBtn;
        }

        public void ConfigureFusionTab(
            UnityEngine.UI.Button pickABtn,
            UnityEngine.UI.Text pickALbl,
            UnityEngine.UI.Button pickBBtn,
            UnityEngine.UI.Text pickBLbl,
            RectTransform candContent,
            UnityEngine.UI.Image resPortrait,
            UnityEngine.UI.Text recipeTitleLbl,
            UnityEngine.UI.Text resNameLbl,
            UnityEngine.UI.Text resStatsLbl,
            UnityEngine.UI.Text resTagsLbl,
            UnityEngine.UI.Button swapParentsBtn,
            UnityEngine.UI.Button execFusionBtn,
            UnityEngine.UI.Text execFusionLbl)
        {
            fusionPickSlotABtn = pickABtn;
            fusionPickSlotALabel = pickALbl;
            fusionPickSlotBBtn = pickBBtn;
            fusionPickSlotBLabel = pickBLbl;
            fusionCandidateContent = candContent;
            fusionResultPortrait = resPortrait;
            fusionRecipeTitleLabel = recipeTitleLbl;
            fusionResultNameLabel = resNameLbl;
            fusionResultStatsLabel = resStatsLbl;
            fusionResultTagsLabel = resTagsLbl;
            fusionSwapParentsBtn = swapParentsBtn;
            fusionExecuteBtn = execFusionBtn;
            fusionExecuteLabel = execFusionLbl;
        }

        public void ConfigureBagTab(
            UnityEngine.UI.Button[] bagTgtBtns,
            UnityEngine.UI.Text[] bagTgtLbls,
            UnityEngine.UI.Text[] itemNameLbls,
            UnityEngine.UI.Text[] itemDescLbls,
            UnityEngine.UI.Button[] itemUseBtns,
            UnityEngine.UI.Text[] itemUseLbls,
            Sprite[] fullSprites = null,
            Sprite[] smallSprites = null)
        {
            bagTargetButtons = bagTgtBtns;
            bagTargetLabels = bagTgtLbls;
            bagItemNameLabels = itemNameLbls;
            bagItemDescLabels = itemDescLbls;
            bagItemUseButtons = itemUseBtns;
            bagItemUseLabels = itemUseLbls;
            if (fullSprites != null && fullSprites.Length >= 6)
            {
                fullChu2u = fullSprites[0];
                fullCatGreen = fullSprites[1];
                fullCatBlue = fullSprites[2];
                fullCatYellow = fullSprites[3];
                fullCatPurple = fullSprites[4];
                fullCatRed = fullSprites[5];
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
        }

        private void OnEnable()
        {
            if (battleFlow != null)
            {
                battleFlow.OnBattleModeChanged += HandleBattleModeChanged;
                battleFlow.OnBattleStateUpdated += RefreshAll;
                battleFlow.PartyInventory.OnChanged += RefreshAll;
            }
        }

        private void OnDisable()
        {
            if (battleFlow != null)
            {
                battleFlow.OnBattleModeChanged -= HandleBattleModeChanged;
                battleFlow.OnBattleStateUpdated -= RefreshAll;
                if (battleFlow.PartyInventory != null) battleFlow.PartyInventory.OnChanged -= RefreshAll;
            }
        }

        private void Start()
        {
            WireButtonsOnce();
            if (modalRoot != null) modalRoot.SetActive(false);
            if (slotPickerRoot != null) slotPickerRoot.SetActive(false);
            SyncLeadVisualToDungeon();
            RefreshAll();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool typingMemo = !_isOpen && playerController != null && playerController.SuppressKeyboardInput;
                bool typingNick = _isOpen && inspectorNicknameInput != null && inspectorNicknameInput.isFocused;
                if (!typingMemo && !typingNick)
                {
                    if (kb.pKey.wasPressedThisFrame)
                    {
                        if (_isOpen) CloseMenu();
                        else OpenMenu(initialBagTab: false);
                    }
                    else if (_isOpen && kb.escapeKey.wasPressedThisFrame)
                    {
                        if (_pickingSlotOpen) { _pickingSlotOpen = false; RefreshAll(); }
                        else CloseMenu();
                    }
                }
            }

            if (_isOpen && _activeTab == PartyModalTab.RosterOverview && _show3DPreview && studioPreview != null)
            {
                studioPreview.TickAndRender(Time.unscaledDeltaTime);
                if (inspector3DRawImage != null && studioPreview.Texture != null && inspector3DRawImage.texture != studioPreview.Texture)
                {
                    inspector3DRawImage.texture = studioPreview.Texture;
                }
            }
        }

        private void HandleBattleModeChanged(bool inBattle)
        {
            if (_isOpen) CloseMenu();
            if (explorePartyDockRoot != null) explorePartyDockRoot.SetActive(!inBattle);
            RefreshAll();
        }

        public void OpenMenu(bool initialBagTab = false)
        {
            OpenTab(initialBagTab ? PartyModalTab.Bag : PartyModalTab.Squad4x4);
        }

        public void OpenTab(PartyModalTab tab, string focusUid = null)
        {
            _isOpen = true;
            _activeTab = tab;
            _pickingSlotOpen = false;
            if (!string.IsNullOrEmpty(focusUid)) _selectedUid = focusUid;
            if (modalRoot != null) modalRoot.SetActive(true);
            if (modalFeedbackLabel != null) modalFeedbackLabel.text = string.Empty;

            if (battleFlow != null && battleFlow.InBattle)
            {
                battleFlow.SuppressBattleInput = true;
                var actor = battleFlow.Engine?.CurrentActor;
                var active = battleFlow.PartyInventory.GetActiveMembers();
                if (actor != null)
                {
                    int idx = active.IndexOf(actor);
                    if (idx >= 0) _selectedBagTargetIdx = idx;
                }
            }
            else if (playerController != null)
            {
                playerController.SuppressForPartyMenu = true;
            }

            RefreshAll();
        }

        public void CloseMenu()
        {
            _isOpen = false;
            _pickingSlotOpen = false;
            if (modalRoot != null) modalRoot.SetActive(false);
            if (battleFlow != null) battleFlow.SuppressBattleInput = false;
            if (playerController != null) playerController.SuppressForPartyMenu = false;
        }

        private void WireButtonsOnce()
        {
            if (_listenersWired) return;
            _listenersWired = true;

            if (explorePartyOpenBtn != null) explorePartyOpenBtn.onClick.AddListener(() => OpenMenu(false));
            if (tabSquadBtn != null) tabSquadBtn.onClick.AddListener(() => SwitchTab(PartyModalTab.Squad4x4));
            if (tabOverviewBtn != null) tabOverviewBtn.onClick.AddListener(() => SwitchTab(PartyModalTab.RosterOverview));
            if (tabFusionBtn != null) tabFusionBtn.onClick.AddListener(() => SwitchTab(PartyModalTab.FusionLab));
            if (tabBagBtn != null) tabBagBtn.onClick.AddListener(() => SwitchTab(PartyModalTab.Bag));
            if (closeBtn != null) closeBtn.onClick.AddListener(CloseMenu);

            for (int i = 0; i < PartyInventoryModel.SquadSlotCount; i++)
            {
                int slot = i;
                if (pairSetLeadButtons != null && i < pairSetLeadButtons.Length && pairSetLeadButtons[i] != null)
                    pairSetLeadButtons[i].onClick.AddListener(() => HandleSetLeadClicked(slot));
                if (pairToggleRowButtons != null && i < pairToggleRowButtons.Length && pairToggleRowButtons[i] != null)
                    pairToggleRowButtons[i].onClick.AddListener(() => HandleToggleRowClicked(slot));
                if (pairSwapActiveButtons != null && i < pairSwapActiveButtons.Length && pairSwapActiveButtons[i] != null)
                    pairSwapActiveButtons[i].onClick.AddListener(() => OpenSlotPicker(isSupport: false, slot));

                if (pairInspectSupportButtons != null && i < pairInspectSupportButtons.Length && pairInspectSupportButtons[i] != null)
                    pairInspectSupportButtons[i].onClick.AddListener(() => HandleInspectPairSupport(slot));
                if (pairSwapSupportButtons != null && i < pairSwapSupportButtons.Length && pairSwapSupportButtons[i] != null)
                    pairSwapSupportButtons[i].onClick.AddListener(() => OpenSlotPicker(isSupport: true, slot));
                if (pairClearSupportButtons != null && i < pairClearSupportButtons.Length && pairClearSupportButtons[i] != null)
                    pairClearSupportButtons[i].onClick.AddListener(() => HandleClearSupportClicked(slot));
            }

            if (slotPickerCloseBtn != null)
                slotPickerCloseBtn.onClick.AddListener(() => { _pickingSlotOpen = false; RefreshAll(); });

            if (overviewCatButtons != null)
            {
                for (int i = 0; i < overviewCatButtons.Length; i++)
                {
                    var cat = (OverviewCategoryFilter)i;
                    if (overviewCatButtons[i] != null)
                        overviewCatButtons[i].onClick.AddListener(() => { _catFilter = cat; RefreshAll(); });
                }
            }

            if (overviewFactionButtons != null)
            {
                for (int i = 0; i < overviewFactionButtons.Length; i++)
                {
                    var fac = (OverviewFactionFilter)i;
                    if (overviewFactionButtons[i] != null)
                        overviewFactionButtons[i].onClick.AddListener(() => { _factionFilter = fac; RefreshAll(); });
                }
            }

            if (overviewSortBtn != null)
            {
                overviewSortBtn.onClick.AddListener(() =>
                {
                    _sortMode = (OverviewSortMode)(((int)_sortMode + 1) % 3);
                    RefreshAll();
                });
            }

            if (inspectorToggle3DBtn != null)
            {
                inspectorToggle3DBtn.onClick.AddListener(() =>
                {
                    _show3DPreview = !_show3DPreview;
                    RefreshOverviewInspector();
                });
            }
            if (inspectorResetOrbitBtn != null)
            {
                inspectorResetOrbitBtn.onClick.AddListener(() => studioPreview?.ResetOrbit());
            }
            if (inspector3DDragSurface != null)
            {
                inspector3DDragSurface.OnDragDeltaX += deltaX => studioPreview?.RotateByDrag(deltaX);
            }
            if (inspectorNicknameApplyBtn != null)
            {
                inspectorNicknameApplyBtn.onClick.AddListener(HandleApplyNickname);
            }
            if (inspectorLockToggleBtn != null)
            {
                inspectorLockToggleBtn.onClick.AddListener(HandleToggleSelectedLock);
            }
            if (inspectorReincarnateBtn != null)
            {
                inspectorReincarnateBtn.onClick.AddListener(HandleReincarnateSelected);
            }
            if (inspectorOpenFusionBtn != null)
            {
                inspectorOpenFusionBtn.onClick.AddListener(HandleOpenFusionFromInspector);
            }
            if (inspectorGoSquadBtn != null)
            {
                inspectorGoSquadBtn.onClick.AddListener(() => SwitchTab(PartyModalTab.Squad4x4));
            }

            if (fusionPickSlotABtn != null)
                fusionPickSlotABtn.onClick.AddListener(() => { _pickingFusionParentB = false; RefreshFusionTab(); });
            if (fusionPickSlotBBtn != null)
                fusionPickSlotBBtn.onClick.AddListener(() => { _pickingFusionParentB = true; RefreshFusionTab(); });
            if (fusionSwapParentsBtn != null)
            {
                fusionSwapParentsBtn.onClick.AddListener(() =>
                {
                    (_fusionParentAUid, _fusionParentBUid) = (_fusionParentBUid, _fusionParentAUid);
                    RefreshFusionTab();
                });
            }
            if (fusionExecuteBtn != null)
            {
                fusionExecuteBtn.onClick.AddListener(HandleExecuteFusion);
            }

            if (bagTargetButtons != null)
            {
                for (int i = 0; i < bagTargetButtons.Length; i++)
                {
                    int idx = i;
                    if (bagTargetButtons[i] != null)
                        bagTargetButtons[i].onClick.AddListener(() => { _selectedBagTargetIdx = idx; RefreshBagTab(); });
                }
            }

            if (bagItemUseButtons != null)
            {
                PartyItemKind[] kinds = { PartyItemKind.MintCandy, PartyItemKind.StardustSoda, PartyItemKind.SmokeFlare };
                for (int i = 0; i < bagItemUseButtons.Length && i < kinds.Length; i++)
                {
                    PartyItemKind k = kinds[i];
                    if (bagItemUseButtons[i] != null)
                        bagItemUseButtons[i].onClick.AddListener(() => HandleUseItemClicked(k));
                }
            }
        }

        private void SwitchTab(PartyModalTab tab)
        {
            _activeTab = tab;
            _pickingSlotOpen = false;
            RefreshAll();
        }

        private void HandleSetLeadClicked(int slotIndex)
        {
            if (battleFlow == null) return;
            if (battleFlow.InBattle)
            {
                SetFeedback("战斗中无法更换迷宫行走主控角色，请战后在探索界面切换。");
                return;
            }
            var inv = battleFlow.PartyInventory;
            if (inv.SetLeadHeroBySlot(slotIndex))
            {
                SyncLeadVisualToDungeon();
                var lead = inv.LeadHero;
                SetFeedback($"已切换 3D 探索领队为【{lead?.DisplayName}】！（不改变助战锁定与战斗速度）");
                RefreshAll();
            }
        }

        private void HandleToggleRowClicked(int slotIndex)
        {
            if (battleFlow == null) return;
            if (battleFlow.PartyInventory.TryToggleActiveRow(slotIndex, out string msg))
            {
                SetFeedback(msg);
                RefreshAll();
            }
            else
            {
                SetFeedback(msg);
            }
        }

        private void OpenSlotPicker(bool isSupport, int slotIndex)
        {
            if (battleFlow == null) return;
            var inv = battleFlow.PartyInventory;
            if (inv.IsInBattle)
            {
                SetFeedback("战斗中禁止更换队员！");
                return;
            }
            if (inv.IsExpeditionLocked)
            {
                SetFeedback("迷宫探索锁定中禁止更换主战/助战队员，请返回安全楼层（0F 羽啾卧室）！");
                return;
            }

            _pickingSlotOpen = true;
            _pickingSlotIsSupport = isSupport;
            _pickingSlotIndex = slotIndex;
            RefreshSlotPicker();
        }

        private void HandleClearSupportClicked(int slotIndex)
        {
            if (battleFlow == null) return;
            if (battleFlow.PartyInventory.TryClearSupportSlot(slotIndex, out string msg))
            {
                SetFeedback(msg);
                RefreshAll();
            }
            else
            {
                SetFeedback(msg);
            }
        }

        private void HandleInspectPairSupport(int slotIndex)
        {
            if (battleFlow == null) return;
            var sup = battleFlow.PartyInventory.SupportSlots[slotIndex];
            var target = sup ?? battleFlow.PartyInventory.ActiveSlots[slotIndex];
            if (target == null) return;
            OpenTab(PartyModalTab.RosterOverview, target.InstanceUid);
        }

        private void HandleApplyNickname()
        {
            if (battleFlow == null || inspectorNicknameInput == null) return;
            if (battleFlow.PartyInventory.TrySetNickname(_selectedUid, inspectorNicknameInput.text, out string msg))
            {
                SetFeedback(msg);
                RefreshAll();
            }
            else
            {
                SetFeedback(msg);
            }
        }

        private void HandleToggleSelectedLock()
        {
            if (battleFlow == null) return;
            if (battleFlow.PartyInventory.TryToggleCharacterLock(_selectedUid, out _, out string msg))
            {
                SetFeedback(msg);
                RefreshAll();
            }
        }

        private void HandleReincarnateSelected()
        {
            if (battleFlow == null) return;
            if (battleFlow.PartyInventory.TryReincarnateFan(_selectedUid, out string msg))
            {
                SetFeedback(msg);
                RefreshAll();
            }
            else
            {
                SetFeedback(msg);
            }
        }

        private void HandleOpenFusionFromInspector()
        {
            if (battleFlow == null) return;
            var inv = battleFlow.PartyInventory;
            if (inv.IsExpeditionLocked)
            {
                SetFeedback("仅安全楼层（如 0F 羽啾卧室）可进行粉丝融合！");
                return;
            }
            var selected = inv.FindCharacterByUid(_selectedUid);
            if (selected != null && selected.Category == CharacterCategory.Fan && !selected.IsLocked && !inv.IsDeployed(selected.InstanceUid))
            {
                _fusionParentAUid = selected.InstanceUid;
                if (_fusionParentBUid == _fusionParentAUid) _fusionParentBUid = string.Empty;
            }
            SwitchTab(PartyModalTab.FusionLab);
        }

        private void HandleExecuteFusion()
        {
            if (battleFlow == null) return;
            var inv = battleFlow.PartyInventory;
            if (inv.TryFuseFans(_fusionParentAUid, _fusionParentBUid, out var newborn, out string msg))
            {
                _fusionParentAUid = newborn.InstanceUid;
                _fusionParentBUid = string.Empty;
                _selectedUid = newborn.InstanceUid;
                SetFeedback(msg);
                SwitchTab(PartyModalTab.RosterOverview);
            }
            else
            {
                SetFeedback(msg);
            }
        }

        private void SyncLeadVisualToDungeon()
        {
            if (battleFlow == null || playerController == null) return;
            var lead = battleFlow.PartyInventory.LeadHero;
            if (lead != null)
            {
                playerController.SetLeadMorphVariant(lead.MorphVariant, lead.Species);
            }
        }

        private void HandleUseItemClicked(PartyItemKind kind)
        {
            if (battleFlow == null) return;
            var inv = battleFlow.PartyInventory;
            var active = inv.GetActiveMembers();
            BattleUnitState target = (_selectedBagTargetIdx >= 0 && _selectedBagTargetIdx < active.Count)
                ? active[_selectedBagTargetIdx]
                : (active.Count > 0 ? active[0] : null);

            if (battleFlow.InBattle)
            {
                if (battleFlow.Engine == null || !battleFlow.Engine.IsWaitingForPlayerCommand)
                {
                    SetFeedback("当前非我方行动回合，请稍候。");
                    return;
                }
                if (battleFlow.ExecutePlayerItem(kind, target))
                {
                    CloseMenu();
                }
                else
                {
                    SetFeedback("该道具数量不足或当前无法使用。");
                }
            }
            else
            {
                bool ok = inv.TryUseItemOutOfBattle(kind, target, out string msg, onClearRadar: () =>
                {
                    playerController?.RadarModel?.Reset();
                });
                SetFeedback(msg);
                if (ok) RefreshAll();
            }
        }

        private void SetFeedback(string msg)
        {
            if (modalFeedbackLabel != null) modalFeedbackLabel.text = msg ?? string.Empty;
        }

        public void RefreshAll()
        {
            if (battleFlow == null) return;
            var inv = battleFlow.PartyInventory;
            bool inBattle = battleFlow.InBattle;

            // 1. Always update Exploration Top-Left Quick Pill
            if (explorePartyDockRoot != null) explorePartyDockRoot.SetActive(!inBattle);
            var lead = inv.LeadHero;
            if (exploreLeadSmallPortrait != null && lead != null)
            {
                ApplyIconSlot(exploreLeadSmallPortrait, ResolvePortraitSmall(lead.MorphVariant, lead.Species), true);
            }
            if (exploreLeadNameLabel != null && lead != null)
            {
                string lockTag = inv.IsSafeFloor ? "安全楼层" : "迷宫锁定";
                exploreLeadNameLabel.text = $"[{lockTag}] {lead.DisplayName}";
            }
            if (exploreBagCountLabel != null)
            {
                int totalItems = 0;
                for (int i = 0; i < inv.Items.Count; i++) totalItems += inv.Items[i].Quantity;
                exploreBagCountLabel.text = inv.IsSafeFloor
                    ? $"[P] 编队/总览/融合 · 道具×{totalItems}"
                    : $"[1~4] 切领队 · [P] 队伍/道具×{totalItems}";
            }

            SyncLeadVisualToDungeon();

            if (!_isOpen) return;

            // 2. Modal Header Context & Tabs
            if (modalContextLabel != null)
            {
                if (inBattle)
                {
                    modalContextLabel.text = $"[战斗中] 当前行动：{battleFlow.Engine?.CurrentActor?.DisplayName ?? "---"} · 仅可查看 8 人详情与使用背包道具";
                    modalContextLabel.color = LockAmber;
                }
                else if (inv.IsSafeFloor)
                {
                    modalContextLabel.text = "[安全楼层] 4+4 出战/助战编队 · 角色总览 · 转生 · 融合 已开放";
                    modalContextLabel.color = TextPrimary;
                }
                else
                {
                    modalContextLabel.text = "[迷宫锁定] 8 人阵容已锁定（禁止助战与仓库换人）· 允许 1~4 切领队、调出战位前后排、查看全队详情";
                    modalContextLabel.color = LockAmber;
                }
            }

            if (squadTabRoot != null) squadTabRoot.SetActive(_activeTab == PartyModalTab.Squad4x4);
            if (overviewTabRoot != null) overviewTabRoot.SetActive(_activeTab == PartyModalTab.RosterOverview);
            if (fusionTabRoot != null) fusionTabRoot.SetActive(_activeTab == PartyModalTab.FusionLab);
            if (bagTabRoot != null) bagTabRoot.SetActive(_activeTab == PartyModalTab.Bag);

            StyleTabButton(tabSquadBtn, _activeTab == PartyModalTab.Squad4x4);
            StyleTabButton(tabOverviewBtn, _activeTab == PartyModalTab.RosterOverview);
            StyleTabButton(tabFusionBtn, _activeTab == PartyModalTab.FusionLab);
            StyleTabButton(tabBagBtn, _activeTab == PartyModalTab.Bag);

            switch (_activeTab)
            {
                case PartyModalTab.Squad4x4:       RefreshSquadTab(); break;
                case PartyModalTab.RosterOverview: RefreshOverviewTab(); break;
                case PartyModalTab.FusionLab:      RefreshFusionTab(); break;
                case PartyModalTab.Bag:            RefreshBagTab(); break;
            }
        }

        private void RefreshSquadTab()
        {
            var inv = battleFlow.PartyInventory;
            var form = inv.GetCurrentFormationSummary();
            bool safe = inv.IsSafeFloor && !inv.IsInBattle;
            bool inBattle = inv.IsInBattle;

            if (squadFormationHeaderLabel != null)
            {
                squadFormationHeaderLabel.text = $"阵型：{form.DisplayName}（{form.BonusSummary}）";
            }
            if (squadResonanceSummaryLabel != null)
            {
                string lockNote = safe ? "安全楼层" : "迷宫锁定";
                squadResonanceSummaryLabel.text = $"出战 {inv.CountActiveOccupiedSlots()}/4 · 助战 {inv.CountSupportOccupiedSlots()}/4 · 同推应援 ×{form.OshiResonanceCount} · {lockNote}";
                squadResonanceSummaryLabel.color = safe ? TextPrimary : LockAmber;
            }

            var leadEntry = inv.GetLeadRosterEntry();
            for (int i = 0; i < PartyInventoryModel.SquadSlotCount; i++)
            {
                var act = inv.ActiveSlots[i];
                var sup = inv.SupportSlots[i];
                var pair = inv.GetPairSummary(i);
                var row = inv.ActiveRows[i];
                bool hasAct = act != null;
                bool isLead = hasAct && act == leadEntry;

                BattleUnitState battleUnit = null;
                if (hasAct)
                {
                    for (int r = 0; r < inv.Roster.Count; r++)
                    {
                        if (!inv.Roster[r].IsHiddenSupport && inv.Roster[r].PairSlotIndex == i)
                        {
                            battleUnit = inv.Roster[r];
                            break;
                        }
                    }
                }

                if (pairActiveBorders != null && i < pairActiveBorders.Length && pairActiveBorders[i] != null)
                {
                    pairActiveBorders[i].color = isLead ? BorderLead : BorderIdle;
                }
                if (pairActivePortraits != null && i < pairActivePortraits.Length && pairActivePortraits[i] != null)
                {
                    ApplyIconSlot(pairActivePortraits[i], hasAct ? ResolvePortraitFull(act.MorphVariant, act.BattleSpecies) : null, hasAct);
                }
                if (pairActiveRowBadges != null && i < pairActiveRowBadges.Length && pairActiveRowBadges[i] != null)
                {
                    pairActiveRowBadges[i].text = hasAct ? (row == BattleRowKind.Front ? "[前排]" : "[后排]") : "[空槽]";
                    pairActiveRowBadges[i].color = !hasAct ? TextMuted : TextPrimary;
                }
                if (pairActiveCategoryBadges != null && i < pairActiveCategoryBadges.Length && pairActiveCategoryBadges[i] != null)
                {
                    if (!hasAct) pairActiveCategoryBadges[i].text = "";
                    else pairActiveCategoryBadges[i].text = act.Category == CharacterCategory.Streamer ? "主播·唯一" : "粉丝";
                }
                if (pairActiveNameLabels != null && i < pairActiveNameLabels.Length && pairActiveNameLabels[i] != null)
                {
                    pairActiveNameLabels[i].text = hasAct ? $"{act.DisplayName} Lv.{act.Level}" : "空出战位";
                    pairActiveNameLabels[i].color = TextPrimary;
                }
                if (pairActiveStatsLabels != null && i < pairActiveStatsLabels.Length && pairActiveStatsLabels[i] != null)
                {
                    if (hasAct)
                    {
                        var st = act.ComputeEffectiveStats();
                        int rawMaxHp = battleUnit != null ? battleUnit.MaxHp : st.MaxHp;
                        int rawCurHp = battleUnit != null ? battleUnit.Hp : st.MaxHp;
                        int maxHp = rawMaxHp + pair.BonusHp;
                        int curHp = rawCurHp >= rawMaxHp ? maxHp : rawCurHp;
                        int curSp = battleUnit != null ? battleUnit.Sp : st.MaxSp;
                        int maxSp = battleUnit != null ? battleUnit.MaxSp : st.MaxSp;
                        pairActiveStatsLabels[i].text = $"HP {curHp}/{maxHp} · SP {curSp}/{maxSp}\n攻{st.Attack + pair.BonusAtk} 防{st.Defense + pair.BonusDef} 速{st.Speed + pair.BonusSpd}";
                    }
                    else
                    {
                        pairActiveStatsLabels[i].text = "未配置出战角色\n请点击下方「上阵」";
                    }
                }
                if (pairActiveHpFills != null && i < pairActiveHpFills.Length && pairActiveHpFills[i] != null)
                {
                    float hpRatio = hasAct && battleUnit != null
                        ? Mathf.Clamp01(battleUnit.Hp / (float)Mathf.Max(1, battleUnit.MaxHp))
                        : (hasAct ? 1f : 0f);
                    pairActiveHpFills[i].fillAmount = hpRatio;
                    pairActiveHpFills[i].color = hpRatio < 0.35f ? new Color(0.76f, 0.35f, 0.38f, 1f) : new Color(0.353f, 0.659f, 0.431f, 1f);
                }
                if (pairActiveSpFills != null && i < pairActiveSpFills.Length && pairActiveSpFills[i] != null)
                {
                    float spRatio = hasAct && battleUnit != null && battleUnit.MaxSp > 0
                        ? Mathf.Clamp01(battleUnit.Sp / (float)battleUnit.MaxSp)
                        : (hasAct ? 1f : 0f);
                    pairActiveSpFills[i].fillAmount = spRatio;
                }

                if (pairSetLeadButtons != null && i < pairSetLeadButtons.Length && pairSetLeadButtons[i] != null)
                {
                    pairSetLeadButtons[i].interactable = hasAct && !isLead && !inBattle;
                    SetBtnBg(pairSetLeadButtons[i], isLead ? TabActiveBg : (pairSetLeadButtons[i].interactable ? BtnActionBg : BtnDisabledBg));
                }
                if (pairSetLeadLabels != null && i < pairSetLeadLabels.Length && pairSetLeadLabels[i] != null)
                {
                    pairSetLeadLabels[i].text = isLead ? "领队" : $"[{i + 1}] 设领队";
                    pairSetLeadLabels[i].color = isLead ? InkDark : TextPrimary;
                }

                if (pairToggleRowButtons != null && i < pairToggleRowButtons.Length && pairToggleRowButtons[i] != null)
                {
                    pairToggleRowButtons[i].interactable = hasAct && !inBattle;
                    SetBtnBg(pairToggleRowButtons[i], pairToggleRowButtons[i].interactable ? BtnActionBg : BtnDisabledBg);
                }
                if (pairToggleRowLabels != null && i < pairToggleRowLabels.Length && pairToggleRowLabels[i] != null)
                {
                    pairToggleRowLabels[i].text = row == BattleRowKind.Front ? "切后排" : "切前排";
                }

                if (pairSwapActiveButtons != null && i < pairSwapActiveButtons.Length && pairSwapActiveButtons[i] != null)
                {
                    pairSwapActiveButtons[i].interactable = safe;
                    SetBtnBg(pairSwapActiveButtons[i], safe ? BtnActionBg : BtnDisabledBg);
                }
                if (pairSwapActiveLabels != null && i < pairSwapActiveLabels.Length && pairSwapActiveLabels[i] != null)
                {
                    pairSwapActiveLabels[i].text = safe ? (hasAct ? "换人" : "上阵") : "锁定";
                }

                // Cheer Link Strip (Clean Gray-Box)
                if (pairResonanceBadgeBgs != null && i < pairResonanceBadgeBgs.Length && pairResonanceBadgeBgs[i] != null)
                {
                    pairResonanceBadgeBgs[i].color = pair.IsOshiResonance ? BorderLead : BorderIdle;
                }
                if (pairResonanceLabels != null && i < pairResonanceLabels.Length && pairResonanceLabels[i] != null)
                {
                    pairResonanceLabels[i].text = sup == null
                        ? "— 未绑定助战 —"
                        : $"{pair.ResonanceLabel}\n+HP{pair.BonusHp} +攻{pair.BonusAtk} +防{pair.BonusDef} +速{pair.BonusSpd}";
                    pairResonanceLabels[i].color = pair.IsOshiResonance ? TextPrimary : TextMuted;
                }

                // Support Half
                bool hasSup = sup != null;
                if (pairSupportPortraits != null && i < pairSupportPortraits.Length && pairSupportPortraits[i] != null)
                {
                    ApplyIconSlot(pairSupportPortraits[i], hasSup ? ResolvePortraitSmall(sup.MorphVariant, sup.BattleSpecies) : null, hasSup);
                }
                if (pairSupportNameLabels != null && i < pairSupportNameLabels.Length && pairSupportNameLabels[i] != null)
                {
                    pairSupportNameLabels[i].text = hasSup ? $"助战：{sup.DisplayName}" : "空助战位 (0/1)";
                    pairSupportNameLabels[i].color = hasSup ? TextPrimary : TextMuted;
                }
                if (pairSupportInfoLabels != null && i < pairSupportInfoLabels.Length && pairSupportInfoLabels[i] != null)
                {
                    if (hasSup)
                    {
                        string skillName = sup.SupportGrantedSkill != null ? sup.SupportGrantedSkill.DisplayName : "属性转嫁";
                        pairSupportInfoLabels[i].text = $"Lv.{sup.Level} · 亲密 {sup.OshiAffinity} · EXP {sup.TotalExp}\n共享：{skillName}";
                    }
                    else
                    {
                        pairSupportInfoLabels[i].text = "未分配助战位\n（安全楼层可编入）";
                    }
                }
                if (pairSupportLockLabels != null && i < pairSupportLockLabels.Length && pairSupportLockLabels[i] != null)
                {
                    pairSupportLockLabels[i].text = inv.IsExpeditionLocked ? "[迷宫锁定]" : "[自由绑定]";
                    pairSupportLockLabels[i].color = inv.IsExpeditionLocked ? LockAmber : TextMuted;
                }
                if (pairInspectSupportButtons != null && i < pairInspectSupportButtons.Length && pairInspectSupportButtons[i] != null)
                {
                    pairInspectSupportButtons[i].interactable = hasSup || hasAct;
                }
                if (pairSwapSupportButtons != null && i < pairSwapSupportButtons.Length && pairSwapSupportButtons[i] != null)
                {
                    pairSwapSupportButtons[i].interactable = safe;
                    SetBtnBg(pairSwapSupportButtons[i], safe ? BtnActionBg : BtnDisabledBg);
                }
                if (pairSwapSupportLabels != null && i < pairSwapSupportLabels.Length && pairSwapSupportLabels[i] != null)
                {
                    pairSwapSupportLabels[i].text = safe ? (hasSup ? "换助战" : "选助战") : "锁定";
                }
                if (pairClearSupportButtons != null && i < pairClearSupportButtons.Length && pairClearSupportButtons[i] != null)
                {
                    pairClearSupportButtons[i].interactable = safe && hasSup;
                    SetBtnBg(pairClearSupportButtons[i], (safe && hasSup) ? BtnDangerBg : BtnDisabledBg);
                }
            }

            if (slotPickerRoot != null) slotPickerRoot.SetActive(_pickingSlotOpen);
            if (_pickingSlotOpen) RefreshSlotPicker();
        }

        private void RefreshSlotPicker()
        {
            if (slotPickerRoot == null || slotPickerContent == null) return;
            slotPickerRoot.SetActive(true);
            var inv = battleFlow.PartyInventory;
            if (slotPickerTitleLabel != null)
            {
                string kindText = _pickingSlotIsSupport ? "助战位" : "出战位";
                slotPickerTitleLabel.text = $"选择角色编入 {kindText} #{_pickingSlotIndex + 1}（主播全队唯一 · 粉丝可复数上阵）";
            }

            ClearChildren(slotPickerContent);
            for (int i = 0; i < inv.AllCharacters.Count; i++)
            {
                var c = inv.AllCharacters[i];
                bool dupStreamer = c.Category == CharacterCategory.Streamer &&
                    inv.IsStreamerArchetypeDeployedElsewhere(c.StreamerArchetypeId, _pickingSlotIsSupport, _pickingSlotIndex, c.InstanceUid);
                string loc = DescribeDeploymentLocation(inv, c.InstanceUid);
                string subtitle = $"{(c.Category == CharacterCategory.Streamer ? "主播·唯一" : FanMorphHelper.StageDisplayName(c.Stage))} · Lv.{c.Level} · {loc}";

                CreateDynamicPickerRow(slotPickerContent, c, subtitle, dupStreamer ? "唯一冲突" : "选择上阵", !dupStreamer, () =>
                {
                    bool ok = _pickingSlotIsSupport
                        ? inv.TryAssignToSupportSlot(_pickingSlotIndex, c.InstanceUid, out string msg)
                        : inv.TryAssignToActiveSlot(_pickingSlotIndex, c.InstanceUid, out msg);
                    SetFeedback(msg);
                    if (ok) _pickingSlotOpen = false;
                    RefreshAll();
                });
            }
            ForceRebuildLayout(slotPickerContent);
        }

        private void RefreshOverviewTab()
        {
            var inv = battleFlow.PartyInventory;
            for (int i = 0; overviewCatButtons != null && i < overviewCatButtons.Length; i++)
                StyleTabButton(overviewCatButtons[i], (int)_catFilter == i);
            for (int i = 0; overviewFactionButtons != null && i < overviewFactionButtons.Length; i++)
                StyleTabButton(overviewFactionButtons[i], (int)_factionFilter == i);

            if (overviewSortLabel != null)
            {
                overviewSortLabel.text = _sortMode switch
                {
                    OverviewSortMode.Power    => "排序: 战力 ▼",
                    OverviewSortMode.Level    => "排序: 等级 ▼",
                    _                         => "排序: 亲密 ▼"
                };
            }

            var filtered = new List<RosterCharacterEntry>();
            for (int i = 0; i < inv.AllCharacters.Count; i++)
            {
                var c = inv.AllCharacters[i];
                if (_catFilter == OverviewCategoryFilter.StreamersOnly && c.Category != CharacterCategory.Streamer) continue;
                if (_catFilter == OverviewCategoryFilter.FansOnly && c.Category != CharacterCategory.Fan) continue;

                switch (_factionFilter)
                {
                    case OverviewFactionFilter.Chu2u:         if (!c.MatchesFaction(StreamerFaction.Chu2u)) continue; break;
                    case OverviewFactionFilter.Viridis:       if (!c.MatchesFaction(StreamerFaction.Viridis)) continue; break;
                    case OverviewFactionFilter.Sumire:        if (!c.MatchesFaction(StreamerFaction.Sumire)) continue; break;
                    case OverviewFactionFilter.FusionTagOnly: if (c.FusionTags.Count == 0) continue; break;
                    case OverviewFactionFilter.LockedOnly:    if (!c.IsLocked) continue; break;
                }
                filtered.Add(c);
            }

            filtered.Sort((a, b) =>
            {
                if (_sortMode == OverviewSortMode.Power)
                    return b.ComputeEffectiveStats().PowerRating.CompareTo(a.ComputeEffectiveStats().PowerRating);
                if (_sortMode == OverviewSortMode.Level)
                    return b.Level.CompareTo(a.Level);
                return b.OshiAffinity.CompareTo(a.OshiAffinity);
            });

            if (overviewCountLabel != null)
            {
                overviewCountLabel.text = $"显示 {filtered.Count} / 共 {inv.AllCharacters.Count} 名角色";
            }

            if (inv.FindCharacterByUid(_selectedUid) == null && filtered.Count > 0)
            {
                _selectedUid = filtered[0].InstanceUid;
            }

            if (overviewListContent != null)
            {
                ClearChildren(overviewListContent);
                for (int i = 0; i < filtered.Count; i++)
                {
                    var c = filtered[i];
                    var st = c.ComputeEffectiveStats();
                    bool selected = c.InstanceUid == _selectedUid;
                    string loc = DescribeDeploymentLocation(inv, c.InstanceUid);
                    string lockTag = c.IsLocked ? "🔒" : "";
                    string tagStr = c.FusionTags.Count > 0 ? $" · Tag×{c.FusionTags.Count}" : "";
                    string sub = $"{(c.Category == CharacterCategory.Streamer ? "主播·唯一" : FanMorphHelper.StageDisplayName(c.Stage))} · Lv.{c.Level} · {loc}{tagStr}";
                    CreateOverviewListRow(overviewListContent, c, $"{lockTag}{c.DisplayName}", sub, $"战力 {st.PowerRating}", selected, () =>
                    {
                        _selectedUid = c.InstanceUid;
                        RefreshOverviewTab();
                    });
                }
                ForceRebuildLayout(overviewListContent);
            }

            RefreshOverviewInspector();
        }

        private void RefreshOverviewInspector()
        {
            var inv = battleFlow.PartyInventory;
            var entry = inv.FindCharacterByUid(_selectedUid) ?? (inv.AllCharacters.Count > 0 ? inv.AllCharacters[0] : null);
            if (entry == null) return;
            _selectedUid = entry.InstanceUid;

            bool show3d = _show3DPreview && studioPreview != null && inspector3DRawImage != null;
            if (inspectorPortraitImage != null)
            {
                inspectorPortraitImage.gameObject.SetActive(!show3d);
                ApplyIconSlot(inspectorPortraitImage, ResolvePortraitFull(entry.MorphVariant, entry.BattleSpecies), true);
            }
            if (inspector3DRawImage != null)
            {
                inspector3DRawImage.gameObject.SetActive(show3d);
                if (show3d && studioPreview != null)
                {
                    studioPreview.ShowVariant(entry.MorphVariant, entry.BattleSpecies, resetYaw: false);
                    inspector3DRawImage.texture = studioPreview.Texture;
                }
            }
            if (inspectorToggle3DLabel != null)
            {
                inspectorToggle3DLabel.text = show3d ? "立绘占位" : "像素 3D";
            }

            if (inspectorTitleLabel != null)
            {
                inspectorTitleLabel.text = $"{entry.DisplayName}   Lv.{entry.Level}";
            }
            if (inspectorBadgesLabel != null)
            {
                string catLabel = entry.Category == CharacterCategory.Streamer ? "【主播 · 全局唯一】" : $"【粉丝 · {FanMorphHelper.SpeciesFamilyDisplayName(entry.SpeciesFamily)}】";
                string facLabel = FanMorphHelper.GetFactionDisplayName(entry.Faction, entry.SecondaryFaction);
                string stageLabel = FanMorphHelper.StageDisplayName(entry.Stage);
                string persLabel = FanMorphHelper.PersonalityDisplayName(entry.Personality);
                inspectorBadgesLabel.text = $"{catLabel} · {facLabel} · {stageLabel} · {persLabel}";
            }
            if (inspectorQuoteLabel != null)
            {
                inspectorQuoteLabel.text = FanMorphHelper.PersonalityQuote(entry.Personality);
            }

            if (inspectorNicknameInput != null)
            {
                inspectorNicknameInput.interactable = entry.Category == CharacterCategory.Fan;
                if (!inspectorNicknameInput.isFocused)
                {
                    inspectorNicknameInput.SetTextWithoutNotify(entry.CustomNickname ?? string.Empty);
                }
            }
            if (inspectorNicknameApplyBtn != null)
            {
                inspectorNicknameApplyBtn.interactable = entry.Category == CharacterCategory.Fan;
            }
            if (inspectorLockToggleLabel != null)
            {
                inspectorLockToggleLabel.text = entry.IsLocked ? "🔒 已加锁" : "🔓 未加锁";
                inspectorLockToggleLabel.color = entry.IsLocked ? LockAmber : Chu2uPalette.UiTextLight;
            }

            var st = entry.ComputeEffectiveStats();
            if (inspectorStatsLabel != null)
            {
                int nextExp = RosterCharacterEntry.ExpRequiredForNextLevel(entry.Level);
                inspectorStatsLabel.text =
                    $"HP {st.MaxHp}  ·  SP {st.MaxSp}  ·  攻 {st.Attack}  ·  防 {st.Defense}  ·  速 {st.Speed}  ·  战力 {st.PowerRating}\n" +
                    $"资质 {entry.Aptitude:0.00}×  ·  转生 {entry.ReincarnationCount} 次  ·  应援亲密度 {entry.OshiAffinity}/100  ·  EXP {entry.ExpTowardNextLevel}/{nextExp}";
            }

            if (inspectorSupportPreviewLabel != null)
            {
                var dummyActive = entry;
                var previewPair = OshiResonanceResolver.EvaluateRosterPair(0, dummyActive, entry);
                string skillLabel = entry.SupportGrantedSkill != null ? entry.SupportGrantedSkill.DisplayName : "无";
                inspectorSupportPreviewLabel.text =
                    $"助战转嫁预览：+HP {previewPair.BonusHp} · +攻 {previewPair.BonusAtk} · +防 {previewPair.BonusDef} · +速 {previewPair.BonusSpd}\n" +
                    $"共享助战技：{skillLabel}";
            }

            if (inspectorTraitsAndTagsLabel != null)
            {
                var sb = new System.Text.StringBuilder();
                if (entry.FusionTags.Count > 0)
                {
                    sb.Append("变异Tag：\n");
                    for (int i = 0; i < entry.FusionTags.Count; i++)
                    {
                        var tag = entry.FusionTags[i];
                        sb.Append($"  [{tag.DisplayName}] {tag.EffectSummary}  {tag.FlavorQuote}\n");
                    }
                }
                else
                {
                    sb.Append("变异Tag：暂无（在安全楼层进行融合可解锁）\n");
                }

                sb.Append("词条：");
                if (entry.Traits.Count == 0) sb.Append("无");
                for (int i = 0; i < entry.Traits.Count; i++)
                {
                    if (i > 0) sb.Append("  |  ");
                    sb.Append($"[{entry.Traits[i].DisplayName}] {entry.Traits[i].Description}");
                }
                inspectorTraitsAndTagsLabel.text = sb.ToString();
            }

            if (inspectorAccessoryLabel != null)
            {
                inspectorAccessoryLabel.text = entry.EquippedAccessory != null
                    ? $"饰品槽：[{entry.EquippedAccessory.DisplayName}] — {entry.EquippedAccessory.Description}"
                    : "饰品槽：预留装备位（未装备饰品）";
            }

            bool safe = inv.IsSafeFloor && !inv.IsInBattle;
            bool isFan = entry.Category == CharacterCategory.Fan;
            if (inspectorReincarnateBtn != null)
            {
                inspectorReincarnateBtn.interactable = safe && isFan && !entry.IsLocked;
                SetBtnBg(inspectorReincarnateBtn, inspectorReincarnateBtn.interactable ? BtnActionBg : BtnDisabledBg);
            }
            if (inspectorOpenFusionBtn != null)
            {
                inspectorOpenFusionBtn.interactable = safe && isFan;
                SetBtnBg(inspectorOpenFusionBtn, inspectorOpenFusionBtn.interactable ? BtnActionBg : BtnDisabledBg);
            }
            if (inspectorGoSquadBtn != null)
            {
                inspectorGoSquadBtn.interactable = true;
            }
        }

        private void RefreshFusionTab()
        {
            var inv = battleFlow.PartyInventory;
            bool safe = inv.IsSafeFloor && !inv.IsInBattle;

            var parentA = inv.FindCharacterByUid(_fusionParentAUid);
            var parentB = inv.FindCharacterByUid(_fusionParentBUid);
            if (parentA == null || parentA.Category != CharacterCategory.Fan)
            {
                parentA = FindFirstEligibleFusionFan(inv, excludeUid: _fusionParentBUid);
                _fusionParentAUid = parentA != null ? parentA.InstanceUid : string.Empty;
            }
            if (parentB == null || parentB.Category != CharacterCategory.Fan || parentB == parentA)
            {
                parentB = FindFirstEligibleFusionFan(inv, excludeUid: _fusionParentAUid);
                _fusionParentBUid = parentB != null ? parentB.InstanceUid : string.Empty;
            }

            if (fusionPickSlotALabel != null)
                fusionPickSlotALabel.text = parentA != null ? $"素材 A：{parentA.DisplayName} (Lv.{parentA.Level})" : "点击选择素材 A";
            if (fusionPickSlotBLabel != null)
                fusionPickSlotBLabel.text = parentB != null ? $"素材 B：{parentB.DisplayName} (Lv.{parentB.Level})" : "点击选择素材 B";
            StyleTabButton(fusionPickSlotABtn, !_pickingFusionParentB);
            StyleTabButton(fusionPickSlotBBtn, _pickingFusionParentB);

            if (fusionCandidateContent != null)
            {
                ClearChildren(fusionCandidateContent);
                for (int i = 0; i < inv.AllCharacters.Count; i++)
                {
                    var c = inv.AllCharacters[i];
                    if (c.Category != CharacterCategory.Fan) continue;

                    bool deployed = inv.IsDeployed(c.InstanceUid);
                    bool locked = c.IsLocked;
                    bool sameSlot = c.InstanceUid == (_pickingFusionParentB ? _fusionParentAUid : _fusionParentBUid);
                    bool eligible = safe && !deployed && !locked && !sameSlot;
                    bool isSelected = c.InstanceUid == (_pickingFusionParentB ? _fusionParentBUid : _fusionParentAUid);

                    string status = locked ? "🔒加锁" : (deployed ? "已上阵" : (sameSlot ? "已作另一亲代" : "可选素材"));
                    string sub = $"{FanMorphHelper.SpeciesFamilyDisplayName(c.SpeciesFamily)} · Lv.{c.Level} · 亲密 {c.OshiAffinity} · {status}";

                    CreateOverviewListRow(fusionCandidateContent, c, c.DisplayName, sub, eligible ? "选用" : status, isSelected, () =>
                    {
                        if (!eligible)
                        {
                            SetFeedback(locked ? $"【{c.DisplayName}】已加锁，请先在总览解锁。" :
                                deployed ? $"【{c.DisplayName}】已在 4+4 队列中，请先在编队台卸下。" :
                                !safe ? "仅安全楼层可执行粉丝融合！" : "请选择另一只粉丝。");
                            return;
                        }
                        if (_pickingFusionParentB) _fusionParentBUid = c.InstanceUid;
                        else _fusionParentAUid = c.InstanceUid;
                        RefreshFusionTab();
                    });
                }
                ForceRebuildLayout(fusionCandidateContent);
            }

            // Live Recipe Preview
            bool canFuse = inv.TryPreviewFusion(_fusionParentAUid, _fusionParentBUid, out var preview, out string reason);
            if (preview == null && parentA != null && parentB != null)
            {
                preview = FanFusionCatalog.PreviewFusion(parentA, parentB);
            }

            if (preview != null)
            {
                if (fusionResultPortrait != null)
                {
                    ApplyIconSlot(fusionResultPortrait, ResolvePortraitFull(preview.ResultingVariant, FanMorphHelper.VariantToBattleSpecies(preview.ResultingVariant)), true);
                }
                if (fusionRecipeTitleLabel != null)
                {
                    fusionRecipeTitleLabel.text = $"配方命中：[{preview.RecipeTitle}] · {FanMorphHelper.StageDisplayName(preview.ResultingStage)}";
                }
                if (fusionResultNameLabel != null)
                {
                    fusionResultNameLabel.text = $"{preview.ResultingBaseTitle}  Lv.{preview.ResultingLevel}  [{FanMorphHelper.GetFactionDisplayName(preview.ResultingFaction, preview.ResultingSecondaryFaction)}]";
                }
                if (fusionResultStatsLabel != null)
                {
                    var st = preview.PredictedStats;
                    fusionResultStatsLabel.text =
                        $"预计六维：HP {st.MaxHp} · SP {st.MaxSp} · 攻 {st.Attack} · 防 {st.Defense} · 速 {st.Speed}\n" +
                        $"继承资质 {preview.ResultingAptitude:0.00}× · 继承亲密度 {preview.ResultingAffinity}/100 · 继承技能 {preview.InheritedSkills.Count} 个";
                }
                if (fusionResultTagsLabel != null)
                {
                    var sb = new System.Text.StringBuilder();
                    sb.Append("诞生变异Tag：\n");
                    for (int i = 0; i < preview.GeneratedTags.Count; i++)
                    {
                        var t = preview.GeneratedTags[i];
                        sb.Append($"  [{t.DisplayName}] {t.EffectSummary}\n   {t.FlavorQuote}\n");
                    }
                    fusionResultTagsLabel.text = sb.ToString();
                }
            }
            else
            {
                if (fusionResultPortrait != null) ApplyIconSlot(fusionResultPortrait, null, false);
                if (fusionRecipeTitleLabel != null) fusionRecipeTitleLabel.text = "请选择两只未上阵且未加锁的粉丝预览融合配方";
                if (fusionResultNameLabel != null) fusionResultNameLabel.text = "---";
                if (fusionResultStatsLabel != null) fusionResultStatsLabel.text = reason ?? string.Empty;
                if (fusionResultTagsLabel != null) fusionResultTagsLabel.text = string.Empty;
            }

            if (fusionExecuteBtn != null)
            {
                fusionExecuteBtn.interactable = canFuse;
                SetBtnBg(fusionExecuteBtn, canFuse ? TabActiveBg : BtnDisabledBg);
            }
            if (fusionExecuteLabel != null)
            {
                fusionExecuteLabel.text = canFuse ? "确认融合" : (!safe ? "[仅安全楼层开放]" : "需两只未锁/未上阵粉丝");
                fusionExecuteLabel.color = canFuse ? InkDark : TextMuted;
            }
        }

        private static RosterCharacterEntry FindFirstEligibleFusionFan(PartyInventoryModel inv, string excludeUid)
        {
            for (int i = 0; i < inv.AllCharacters.Count; i++)
            {
                var c = inv.AllCharacters[i];
                if (c.Category == CharacterCategory.Fan && !c.IsLocked && !inv.IsDeployed(c.InstanceUid) && c.InstanceUid != excludeUid)
                    return c;
            }
            return null;
        }

        private void RefreshBagTab()
        {
            var inv = battleFlow.PartyInventory;
            var active = inv.GetActiveMembers();
            bool inBattle = battleFlow.InBattle;

            _selectedBagTargetIdx = Mathf.Clamp(_selectedBagTargetIdx, 0, Mathf.Max(0, active.Count - 1));
            if (bagTargetButtons != null && bagTargetLabels != null)
            {
                for (int i = 0; i < bagTargetButtons.Length; i++)
                {
                    bool has = i < active.Count;
                    if (bagTargetButtons[i] != null) bagTargetButtons[i].gameObject.SetActive(has);
                    if (!has) continue;
                    var u = active[i];
                    bool sel = i == _selectedBagTargetIdx;
                    SetBtnBg(bagTargetButtons[i], sel ? TabActiveBg : TabIdleBg);
                    if (bagTargetLabels[i] != null)
                    {
                        bagTargetLabels[i].text = $"{u.DisplayName}\nHP {u.Hp}/{u.MaxHp} · SP {u.Sp}/{u.MaxSp}";
                        bagTargetLabels[i].color = sel ? InkDark : Chu2uPalette.UiTextLight;
                    }
                }
            }

            bool canUseInCurrentMode = !inBattle || (battleFlow.Engine != null && battleFlow.Engine.IsWaitingForPlayerCommand);
            if (bagItemNameLabels != null && bagItemUseButtons != null)
            {
                for (int i = 0; i < inv.Items.Count && i < bagItemNameLabels.Length; i++)
                {
                    var item = inv.Items[i];
                    if (bagItemNameLabels[i] != null)
                        bagItemNameLabels[i].text = $"{item.DisplayName}  ×{item.Quantity}   [{item.ShortEffect}]";
                    if (bagItemDescLabels != null && i < bagItemDescLabels.Length && bagItemDescLabels[i] != null)
                        bagItemDescLabels[i].text = item.Description;
                    if (bagItemUseButtons[i] != null)
                    {
                        bool usable = canUseInCurrentMode && item.Quantity > 0;
                        bagItemUseButtons[i].interactable = usable;
                        SetBtnBg(bagItemUseButtons[i], usable ? new Color(0.28f, 0.46f, 0.24f, 0.98f) : BtnDisabledBg);
                    }
                    if (bagItemUseLabels != null && i < bagItemUseLabels.Length && bagItemUseLabels[i] != null)
                    {
                        bagItemUseLabels[i].text = item.Quantity <= 0 ? "已用尽" : (inBattle ? "战斗使用" : "使用");
                    }
                }
            }
        }

        private static string DescribeDeploymentLocation(PartyInventoryModel inv, string uid)
        {
            if (inv.FindDeployedLocation(uid, out bool isSupport, out int slotIndex))
            {
                return isSupport ? $"助战#{slotIndex + 1}" : $"出战#{slotIndex + 1}";
            }
            return "仓库";
        }

        private void ApplyIconSlot(UnityEngine.UI.Image img, Sprite sprite, bool hasSubject)
        {
            if (img == null) return;
            img.enabled = true;
            if (useBlankIconPlaceholders || sprite == null)
            {
                img.sprite = null;
                img.preserveAspect = false;
                img.color = hasSubject ? IconBlankBg : IconEmptyBg;
            }
            else
            {
                img.sprite = sprite;
                img.preserveAspect = true;
                img.color = Color.white;
            }
        }

        private void CreateDynamicPickerRow(RectTransform parent, RosterCharacterEntry entry, string subtitle, string btnText, bool interactable, Action onClick)
        {
            CreateOverviewListRow(parent, entry, entry.DisplayName, subtitle, btnText, false, onClick, interactable);
        }

        private void CreateOverviewListRow(
            RectTransform parent,
            RosterCharacterEntry entry,
            string title,
            string subtitle,
            string rightBadge,
            bool isSelected,
            Action onClick,
            bool interactable = true)
        {
            var go = new GameObject($"RosterRow_{entry.InstanceUid}");
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = 62f;
            le.preferredHeight = 62f;
            le.flexibleWidth = 1f;

            // Clean flat gray-box row with 1px neutral border (no decorative skewed sprite)
            var borderImg = go.AddComponent<UnityEngine.UI.Image>();
            borderImg.color = isSelected ? BorderLead : BorderIdle;
            borderImg.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = borderImg;
            btn.interactable = interactable;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(go.transform, false);
            var frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(1f, 1f); frt.offsetMax = new Vector2(-1f, -1f);
            var fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
            fillImg.color = isSelected ? new Color(0.24f, 0.26f, 0.30f, 1f) : new Color(0.145f, 0.157f, 0.180f, 1f);
            fillImg.raycastTarget = false;

            var portGo = new GameObject("Portrait");
            portGo.transform.SetParent(go.transform, false);
            var prt = portGo.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.025f, 0.12f);
            prt.anchorMax = new Vector2(0.145f, 0.88f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            var pImg = portGo.AddComponent<UnityEngine.UI.Image>();
            pImg.raycastTarget = false;
            ApplyIconSlot(pImg, ResolvePortraitSmall(entry.MorphVariant, entry.BattleSpecies), true);

            CreateRowText(go.transform, "Title", new Vector2(0.17f, 0.48f), new Vector2(0.75f, 0.92f), title, 14,
                TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateRowText(go.transform, "Sub", new Vector2(0.17f, 0.08f), new Vector2(0.75f, 0.48f), subtitle, 11,
                TextMuted, TextAnchor.MiddleLeft, FontStyle.Normal);
            CreateRowText(go.transform, "Right", new Vector2(0.75f, 0.14f), new Vector2(0.96f, 0.86f), rightBadge, 12,
                interactable ? TextPrimary : LockAmber, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        private void CreateRowText(Transform parent, string name, Vector2 aMin, Vector2 aMax, string text, int size, Color color, TextAnchor align, FontStyle style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var lbl = go.AddComponent<UnityEngine.UI.Text>();
            lbl.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            lbl.fontSize = size;
            lbl.fontStyle = style;
            lbl.text = text;
            lbl.color = color;
            lbl.alignment = align;
            lbl.raycastTarget = false;
        }

        private static void ClearChildren(RectTransform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        private static void ForceRebuildLayout(RectTransform rt)
        {
            if (rt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        private static void SetBtnBg(UnityEngine.UI.Button btn, Color col)
        {
            if (btn == null) return;
            var img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img != null) img.color = col;
        }

        private static void StyleTabButton(UnityEngine.UI.Button btn, bool active)
        {
            if (btn == null) return;
            SetBtnBg(btn, active ? TabActiveBg : TabIdleBg);
            var lbl = btn.GetComponentInChildren<UnityEngine.UI.Text>();
            if (lbl != null) lbl.color = active ? InkDark : TextPrimary;
        }

        private Sprite ResolvePortraitFull(FanMorphVariant variant, FanMascotSpecies fallback)
        {
            if (portraitBank != null)
            {
                var p = portraitBank.ResolveFull(variant, fallback);
                if (p != null) return p;
            }
            return ResolveLegacyFull(fallback);
        }

        private Sprite ResolvePortraitSmall(FanMorphVariant variant, FanMascotSpecies fallback)
        {
            if (portraitBank != null)
            {
                var p = portraitBank.ResolveSmall(variant, fallback);
                if (p != null) return p;
            }
            return ResolveLegacySmall(fallback);
        }

        private Sprite ResolveLegacyFull(FanMascotSpecies s) => s switch
        {
            FanMascotSpecies.Chu2u           => fullChu2u,
            FanMascotSpecies.CosmicCatGreen  => fullCatGreen,
            FanMascotSpecies.CosmicCatBlue   => fullCatBlue,
            FanMascotSpecies.CosmicCatYellow => fullCatYellow,
            FanMascotSpecies.CosmicCatPurple => fullCatPurple,
            FanMascotSpecies.CosmicCatRed    => fullCatRed,
            _                                => fullCatGreen
        };

        private Sprite ResolveLegacySmall(FanMascotSpecies s) => s switch
        {
            FanMascotSpecies.Chu2u           => smallChu2u,
            FanMascotSpecies.CosmicCatGreen  => smallCatGreen,
            FanMascotSpecies.CosmicCatBlue   => smallCatBlue,
            FanMascotSpecies.CosmicCatYellow => smallCatYellow,
            FanMascotSpecies.CosmicCatPurple => smallCatPurple,
            FanMascotSpecies.CosmicCatRed    => smallCatRed,
            _                                => smallCatGreen
        };
    }
}
