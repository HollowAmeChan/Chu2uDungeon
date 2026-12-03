using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Core;
using Chu2uDungeon.Presentation;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// Shared Party & Bag Modal accessible from both Exploration (top-left [队伍] button / [P] key)
    /// and Battle (top-right [队伍] button / bottom Action Bar [背包道具] button):
    /// - Roster tab: Full (256x256) portraits, live HP/SP/ATK/DEF/SPD/EXP, and Exploration Lead Hero 3D visual swap!
    /// - Bag tab: Use Mint Candy (+45 HP), Stardust Soda (+15 SP), and Smoke Flare (Battle buff+CTB boost / Explore radar clear).
    /// </summary>
    public class PartyMenuController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private DungeonPlayerController playerController;
        [SerializeField] private BattleFlowController battleFlow;

        [Header("External Open Trigger (Exploration Top-Left)")]
        [SerializeField] private GameObject explorePartyDockRoot;
        [SerializeField] private UnityEngine.UI.Button explorePartyOpenBtn;
        [SerializeField] private UnityEngine.UI.Image exploreLeadSmallPortrait;
        [SerializeField] private UnityEngine.UI.Text exploreLeadNameLabel;
        [SerializeField] private UnityEngine.UI.Text exploreBagCountLabel;

        [Header("Modal Root & Navigation")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private UnityEngine.UI.Button tabRosterBtn;
        [SerializeField] private UnityEngine.UI.Button tabBagBtn;
        [SerializeField] private UnityEngine.UI.Button closeBtn;
        [SerializeField] private UnityEngine.UI.Text modalContextLabel;
        [SerializeField] private UnityEngine.UI.Text modalFeedbackLabel;
        [SerializeField] private GameObject rosterTabRoot;
        [SerializeField] private GameObject bagTabRoot;

        [Header("Roster Tab (4 Active Cards with Full 256x256 Portraits + Support Strip)")]
        [SerializeField] private UnityEngine.UI.Image[] rosterFullPortraits;
        [SerializeField] private UnityEngine.UI.Text[] rosterNameLabels;
        [SerializeField] private UnityEngine.UI.Text[] rosterStatsLabels;
        [SerializeField] private UnityEngine.UI.Image[] rosterHpFills;
        [SerializeField] private UnityEngine.UI.Image[] rosterSpFills;
        [SerializeField] private UnityEngine.UI.Button[] rosterSetLeadButtons;
        [SerializeField] private UnityEngine.UI.Text[] rosterSetLeadLabels;
        [SerializeField] private UnityEngine.UI.Image[] rosterCardBorders;
        [SerializeField] private UnityEngine.UI.Text rosterSupportFooterLabel;

        [Header("Bag Tab (Target Selector + 3 Consumable Rows)")]
        [SerializeField] private UnityEngine.UI.Button[] bagTargetButtons;
        [SerializeField] private UnityEngine.UI.Text[] bagTargetLabels;
        [SerializeField] private UnityEngine.UI.Text[] bagItemNameLabels;
        [SerializeField] private UnityEngine.UI.Text[] bagItemDescLabels;
        [SerializeField] private UnityEngine.UI.Button[] bagItemUseButtons;
        [SerializeField] private UnityEngine.UI.Text[] bagItemUseLabels;

        [Header("Full (256x256) & Small (48x48) Portrait Banks")]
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

        private bool _isOpen;
        private bool _onBagTab;
        private int _selectedBagTargetIdx;
        private bool _listenersWired;

        public bool IsOpen => _isOpen;

        private static readonly Color TabActiveBg   = new Color(0.83f, 0.85f, 0.48f, 1.00f);
        private static readonly Color TabIdleBg     = new Color(0.14f, 0.19f, 0.27f, 0.96f);
        private static readonly Color InkDark       = new Color(0.07f, 0.09f, 0.13f, 1.00f);
        private static readonly Color BorderIdle    = new Color(0.32f, 0.42f, 0.58f, 0.90f);
        private static readonly Color BorderLead    = new Color(0.83f, 0.85f, 0.48f, 1.00f);

        public void Configure(
            DungeonPlayerController playerCtrl,
            BattleFlowController flow,
            GameObject expDockRoot,
            UnityEngine.UI.Button expOpenBtn,
            UnityEngine.UI.Image expLeadIcon,
            UnityEngine.UI.Text expLeadName,
            UnityEngine.UI.Text expBagCnt,
            GameObject root,
            UnityEngine.UI.Button rosterTab,
            UnityEngine.UI.Button bagTab,
            UnityEngine.UI.Button closeButton,
            UnityEngine.UI.Text contextLbl,
            UnityEngine.UI.Text feedbackLbl,
            GameObject rosterRoot,
            GameObject bagRoot,
            UnityEngine.UI.Image[] fullPorts,
            UnityEngine.UI.Text[] rNames,
            UnityEngine.UI.Text[] rStats,
            UnityEngine.UI.Image[] rHpFills,
            UnityEngine.UI.Image[] rSpFills,
            UnityEngine.UI.Button[] leadBtns,
            UnityEngine.UI.Text[] leadLbls,
            UnityEngine.UI.Image[] cardBorders,
            UnityEngine.UI.Text supportFooter,
            UnityEngine.UI.Button[] bagTgtBtns,
            UnityEngine.UI.Text[] bagTgtLbls,
            UnityEngine.UI.Text[] itemNameLbls,
            UnityEngine.UI.Text[] itemDescLbls,
            UnityEngine.UI.Button[] itemUseBtns,
            UnityEngine.UI.Text[] itemUseLbls,
            Sprite[] fullSprites,
            Sprite[] smallSprites)
        {
            playerController = playerCtrl;
            battleFlow = flow;
            explorePartyDockRoot = expDockRoot;
            explorePartyOpenBtn = expOpenBtn;
            exploreLeadSmallPortrait = expLeadIcon;
            exploreLeadNameLabel = expLeadName;
            exploreBagCountLabel = expBagCnt;
            modalRoot = root;
            tabRosterBtn = rosterTab;
            tabBagBtn = bagTab;
            closeBtn = closeButton;
            modalContextLabel = contextLbl;
            modalFeedbackLabel = feedbackLbl;
            rosterTabRoot = rosterRoot;
            bagTabRoot = bagRoot;
            rosterFullPortraits = fullPorts;
            rosterNameLabels = rNames;
            rosterStatsLabels = rStats;
            rosterHpFills = rHpFills;
            rosterSpFills = rSpFills;
            rosterSetLeadButtons = leadBtns;
            rosterSetLeadLabels = leadLbls;
            rosterCardBorders = cardBorders;
            rosterSupportFooterLabel = supportFooter;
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
            SyncLeadVisualToDungeon();
            RefreshAll();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            bool typingMemo = !_isOpen && playerController != null && playerController.SuppressKeyboardInput;
            if (typingMemo) return;

            if (kb.pKey.wasPressedThisFrame)
            {
                if (_isOpen) CloseMenu();
                else OpenMenu(initialBagTab: false);
            }
            else if (_isOpen && kb.escapeKey.wasPressedThisFrame)
            {
                CloseMenu();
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
            _isOpen = true;
            _onBagTab = initialBagTab;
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
            if (modalRoot != null) modalRoot.SetActive(false);
            if (battleFlow != null) battleFlow.SuppressBattleInput = false;
            if (playerController != null)
            {
                playerController.SuppressForPartyMenu = false;
            }
        }

        private void WireButtonsOnce()
        {
            if (_listenersWired) return;
            _listenersWired = true;

            if (explorePartyOpenBtn != null) explorePartyOpenBtn.onClick.AddListener(() => OpenMenu(false));
            if (tabRosterBtn != null) tabRosterBtn.onClick.AddListener(() => { _onBagTab = false; RefreshAll(); });
            if (tabBagBtn != null) tabBagBtn.onClick.AddListener(() => { _onBagTab = true; RefreshAll(); });
            if (closeBtn != null) closeBtn.onClick.AddListener(CloseMenu);

            if (rosterSetLeadButtons != null)
            {
                for (int i = 0; i < rosterSetLeadButtons.Length; i++)
                {
                    int idx = i;
                    if (rosterSetLeadButtons[i] != null)
                    {
                        rosterSetLeadButtons[i].onClick.AddListener(() => HandleSetLeadClicked(idx));
                    }
                }
            }

            if (bagTargetButtons != null)
            {
                for (int i = 0; i < bagTargetButtons.Length; i++)
                {
                    int idx = i;
                    if (bagTargetButtons[i] != null)
                    {
                        bagTargetButtons[i].onClick.AddListener(() => { _selectedBagTargetIdx = idx; RefreshAll(); });
                    }
                }
            }

            if (bagItemUseButtons != null)
            {
                PartyItemKind[] kinds = { PartyItemKind.MintCandy, PartyItemKind.StardustSoda, PartyItemKind.SmokeFlare };
                for (int i = 0; i < bagItemUseButtons.Length && i < kinds.Length; i++)
                {
                    PartyItemKind k = kinds[i];
                    if (bagItemUseButtons[i] != null)
                    {
                        bagItemUseButtons[i].onClick.AddListener(() => HandleUseItemClicked(k));
                    }
                }
            }
        }

        private void HandleSetLeadClicked(int memberIndex)
        {
            if (battleFlow == null) return;
            if (battleFlow.InBattle)
            {
                SetFeedback("战斗中无法更换迷宫行走主控角色，请战后在探索界面切换。");
                return;
            }

            var inv = battleFlow.PartyInventory;
            if (inv.SetLeadHero(memberIndex))
            {
                SyncLeadVisualToDungeon();
                var lead = inv.LeadHero;
                SetFeedback($"已切换迷宫主控角色为【{lead?.DisplayName}】！（不改变战斗速度与出手顺序）");
                RefreshAll();
            }
        }

        private void SyncLeadVisualToDungeon()
        {
            if (battleFlow == null || playerController == null) return;
            var lead = battleFlow.PartyInventory.LeadHero;
            if (lead != null)
            {
                playerController.SetLeadHeroSpecies(lead.Species);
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
            var active = inv.GetActiveMembers();
            bool inBattle = battleFlow.InBattle;

            // 1. Update Exploration Top-Left Party Pill
            if (explorePartyDockRoot != null) explorePartyDockRoot.SetActive(!inBattle);
            var lead = inv.LeadHero;
            if (exploreLeadSmallPortrait != null && lead != null)
            {
                exploreLeadSmallPortrait.sprite = ResolveSmallPortrait(lead.Species);
            }
            if (exploreLeadNameLabel != null && lead != null)
            {
                exploreLeadNameLabel.text = $"队伍 · {lead.DisplayName}";
            }
            if (exploreBagCountLabel != null)
            {
                int totalItems = 0;
                for (int i = 0; i < inv.Items.Count; i++) totalItems += inv.Items[i].Quantity;
                exploreBagCountLabel.text = $"[P] 道具 ×{totalItems}";
            }

            if (!_isOpen) return;

            // 2. Modal Header & Tabs
            if (modalContextLabel != null)
            {
                modalContextLabel.text = inBattle
                    ? $"战斗中 · 当前行动：【{battleFlow.Engine?.CurrentActor?.DisplayName ?? "---"}】· 可直接使用背包消耗品"
                    : (_onBagTab
                        ? "背包整备 · 选定目标队友后点击「使用」消耗道具（探索中烟雾信号弹可重置雷达）"
                        : "探索整备 · 点击「设为主控」可即时切换 3D 迷宫带队角色");
            }

            if (rosterTabRoot != null) rosterTabRoot.SetActive(!_onBagTab);
            if (bagTabRoot != null) bagTabRoot.SetActive(_onBagTab);
            StyleTabButton(tabRosterBtn, !_onBagTab);
            StyleTabButton(tabBagBtn, _onBagTab);

            // 3. Roster Tab (4 Full-Portrait Cards)
            if (rosterFullPortraits != null)
            {
                for (int i = 0; i < rosterFullPortraits.Length; i++)
                {
                    bool has = i < active.Count;
                    if (!has) continue;
                    var u = active[i];
                    bool isLead = i == inv.LeadHeroActiveIndex;

                    if (rosterFullPortraits[i] != null) rosterFullPortraits[i].sprite = ResolveFullPortrait(u.Species);
                    if (rosterNameLabels != null && i < rosterNameLabels.Length && rosterNameLabels[i] != null)
                    {
                        string rowTag = u.Slot.Row == BattleRowKind.Front ? "前排" : "后排";
                        rosterNameLabels[i].text = $"{u.DisplayName}  [{rowTag}]";
                        rosterNameLabels[i].color = isLead ? Chu2uPalette.UiAccentLime : Chu2uPalette.UiTextLight;
                    }
                    if (rosterStatsLabels != null && i < rosterStatsLabels.Length && rosterStatsLabels[i] != null)
                    {
                        rosterStatsLabels[i].text = $"HP {u.Hp}/{u.MaxHp} · SP {u.Sp}/{u.MaxSp}\n攻 {u.BaseAttack} · 防 {u.BaseDefense} · 速 {u.BaseSpeed} · EXP {u.TotalExp}";
                    }
                    if (rosterHpFills != null && i < rosterHpFills.Length && rosterHpFills[i] != null)
                    {
                        float hpR = Mathf.Clamp01(u.Hp / (float)Mathf.Max(1, u.MaxHp));
                        rosterHpFills[i].fillAmount = hpR;
                        rosterHpFills[i].color = hpR < 0.35f ? Chu2uPalette.RadarDangerRed : Chu2uPalette.RadarSafeGreen;
                    }
                    if (rosterSpFills != null && i < rosterSpFills.Length && rosterSpFills[i] != null)
                    {
                        rosterSpFills[i].fillAmount = u.MaxSp > 0 ? Mathf.Clamp01(u.Sp / (float)u.MaxSp) : 0f;
                    }
                    if (rosterCardBorders != null && i < rosterCardBorders.Length && rosterCardBorders[i] != null)
                    {
                        rosterCardBorders[i].color = isLead ? BorderLead : BorderIdle;
                    }
                    if (rosterSetLeadButtons != null && i < rosterSetLeadButtons.Length && rosterSetLeadButtons[i] != null)
                    {
                        rosterSetLeadButtons[i].interactable = !isLead && !inBattle;
                        var bg = rosterSetLeadButtons[i].GetComponent<UnityEngine.UI.Image>();
                        if (bg != null)
                        {
                            bg.color = isLead
                                ? new Color(0.24f, 0.34f, 0.22f, 0.96f)
                                : (inBattle ? new Color(0.14f, 0.16f, 0.22f, 0.72f) : new Color(0.20f, 0.28f, 0.38f, 0.98f));
                        }
                    }
                    if (rosterSetLeadLabels != null && i < rosterSetLeadLabels.Length && rosterSetLeadLabels[i] != null)
                    {
                        rosterSetLeadLabels[i].text = isLead ? "★ 当前主控" : (inBattle ? "战后可切主控" : "设为主控角色");
                        rosterSetLeadLabels[i].color = isLead ? Chu2uPalette.UiAccentLime : Chu2uPalette.UiTextLight;
                    }
                }
            }

            if (rosterSupportFooterLabel != null)
            {
                var supports = inv.GetHiddenSupportMembers();
                var parts = new List<string>();
                for (int i = 0; i < supports.Count; i++)
                {
                    var s = supports[i];
                    string effect = s.SupportAttackBonusPct > 0f
                        ? $"全队攻+{Mathf.RoundToInt(s.SupportAttackBonusPct * 100)}%"
                        : $"全队HP+{Mathf.RoundToInt(s.SupportMaxHpBonusPct * 100)}%";
                    parts.Add($"{s.DisplayName}（{effect} · EXP {s.TotalExp}）");
                }
                rosterSupportFooterLabel.text = $"隐藏支援位 ({supports.Count}/4 · 自动共享全额 EXP)：" + (parts.Count > 0 ? string.Join("   |   ", parts) : "无");
            }

            // 4. Bag Tab (Target Selector + 3 Items)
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
                    var img = bagTargetButtons[i].GetComponent<UnityEngine.UI.Image>();
                    if (img != null) img.color = sel ? TabActiveBg : TabIdleBg;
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
                    {
                        bagItemNameLabels[i].text = $"{item.DisplayName}  ×{item.Quantity}   [{item.ShortEffect}]";
                    }
                    if (bagItemDescLabels != null && i < bagItemDescLabels.Length && bagItemDescLabels[i] != null)
                    {
                        bagItemDescLabels[i].text = item.Description;
                    }
                    if (bagItemUseButtons[i] != null)
                    {
                        bool usable = canUseInCurrentMode && item.Quantity > 0;
                        bagItemUseButtons[i].interactable = usable;
                        var bg = bagItemUseButtons[i].GetComponent<UnityEngine.UI.Image>();
                        if (bg != null) bg.color = usable ? new Color(0.28f, 0.46f, 0.24f, 0.98f) : new Color(0.14f, 0.16f, 0.22f, 0.65f);
                    }
                    if (bagItemUseLabels != null && i < bagItemUseLabels.Length && bagItemUseLabels[i] != null)
                    {
                        bagItemUseLabels[i].text = item.Quantity <= 0 ? "已用尽" : (inBattle ? "战斗使用" : "使用");
                    }
                }
            }
        }

        private static void StyleTabButton(UnityEngine.UI.Button btn, bool active)
        {
            if (btn == null) return;
            var img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img != null) img.color = active ? TabActiveBg : TabIdleBg;
            var lbl = btn.GetComponentInChildren<UnityEngine.UI.Text>();
            if (lbl != null) lbl.color = active ? InkDark : Chu2uPalette.UiTextLight;
        }

        private Sprite ResolveFullPortrait(FanMascotSpecies s)
        {
            switch (s)
            {
                case FanMascotSpecies.Chu2u:           return fullChu2u;
                case FanMascotSpecies.CosmicCatGreen:  return fullCatGreen;
                case FanMascotSpecies.CosmicCatBlue:   return fullCatBlue;
                case FanMascotSpecies.CosmicCatYellow: return fullCatYellow;
                case FanMascotSpecies.CosmicCatPurple: return fullCatPurple;
                case FanMascotSpecies.CosmicCatRed:    return fullCatRed;
                default:                               return fullCatGreen;
            }
        }

        private Sprite ResolveSmallPortrait(FanMascotSpecies s)
        {
            switch (s)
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
