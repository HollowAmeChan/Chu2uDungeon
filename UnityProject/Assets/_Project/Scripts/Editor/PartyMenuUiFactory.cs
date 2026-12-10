using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Core;
using Chu2uDungeon.Presentation;
using Chu2uDungeon.UI;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Builds the slanted broken-frame pixel UI hierarchy for the unified 4+4 Party Formation,
    /// Streamer/Fan Roster Overview + 3D Turntable Inspector, Fan Fusion Lab, and Bag Modal,
    /// as well as the full 20-variant RosterPortraitBank and ChibiMorphPrefabBank.
    /// </summary>
    public static class PartyMenuUiFactory
    {
        public static ChibiMorphPrefabBank LoadFullMorphPrefabBank()
        {
            return new ChibiMorphPrefabBank
            {
                chu2u = LoadPrefab(FanMorphVariant.StreamerChu2u),
                komatsuMidori = LoadPrefab(FanMorphVariant.StreamerKomatsuMidori),
                sumire = LoadPrefab(FanMorphVariant.StreamerSumire),
                cosmicCatGreen = LoadPrefab(FanMorphVariant.CosmicCatGreen),
                cosmicCatBlue = LoadPrefab(FanMorphVariant.CosmicCatBlue),
                cosmicCatPurple = LoadPrefab(FanMorphVariant.CosmicCatPurple),
                cosmicCatRed = LoadPrefab(FanMorphVariant.CosmicCatRed),
                cosmicCatYellow = LoadPrefab(FanMorphVariant.CosmicCatYellow),
                cosmicCatGhostWave = LoadPrefab(FanMorphVariant.CosmicCatGhostWave),
                chlorophyllStandard = LoadPrefab(FanMorphVariant.ChlorophyllStandard),
                chlorophyllEmoDark = LoadPrefab(FanMorphVariant.ChlorophyllEmoDark),
                chlorophyllGoldenSprout = LoadPrefab(FanMorphVariant.ChlorophyllGoldenSprout),
                chlorophyllMossBoss = LoadPrefab(FanMorphVariant.ChlorophyllMossBoss),
                pinkAxolotlHatchEggSakura = LoadPrefab(FanMorphVariant.PinkAxolotlHatchEggSakura),
                pinkAxolotlBabySakura = LoadPrefab(FanMorphVariant.PinkAxolotlBabySakura),
                pinkAxolotlBabyLavender = LoadPrefab(FanMorphVariant.PinkAxolotlBabyLavender),
                pinkAxolotlAdultSakura = LoadPrefab(FanMorphVariant.PinkAxolotlAdultSakura),
                pinkAxolotlAdultLavender = LoadPrefab(FanMorphVariant.PinkAxolotlAdultLavender),
                pinkAxolotlAdultInkNight = LoadPrefab(FanMorphVariant.PinkAxolotlAdultInkNight),
                pinkAxolotlAdultCherryBoss = LoadPrefab(FanMorphVariant.PinkAxolotlAdultCherryBoss)
            };

            static GameObject LoadPrefab(FanMorphVariant v)
                => AssetDatabase.LoadAssetAtPath<GameObject>(FanMorphHelper.VariantToPrefabPath(v));
        }

        public static RosterPortraitBank BuildFullPortraitBank(Sprite[] legacyFull, Sprite[] legacyBreakout, Sprite[] legacySmall)
        {
            Chu2uPortraitStudioGenerator.EnsureAllGenerated();

            var list = new System.Collections.Generic.List<VariantPortraitEntry>
            {
                new VariantPortraitEntry { Variant = FanMorphVariant.StreamerChu2u,   Full = legacyFull[0], Breakout = legacyBreakout[0], Small = legacySmall[0] },
                new VariantPortraitEntry { Variant = FanMorphVariant.CosmicCatGreen,  Full = legacyFull[1], Breakout = legacyBreakout[1], Small = legacySmall[1] },
                new VariantPortraitEntry { Variant = FanMorphVariant.CosmicCatBlue,   Full = legacyFull[2], Breakout = legacyBreakout[2], Small = legacySmall[2] },
                new VariantPortraitEntry { Variant = FanMorphVariant.CosmicCatYellow, Full = legacyFull[3], Breakout = legacyBreakout[3], Small = legacySmall[3] },
                new VariantPortraitEntry { Variant = FanMorphVariant.CosmicCatPurple, Full = legacyFull[4], Breakout = legacyBreakout[4], Small = legacySmall[4] },
                new VariantPortraitEntry { Variant = FanMorphVariant.CosmicCatRed,    Full = legacyFull[5], Breakout = legacyBreakout[5], Small = legacySmall[5] }
            };

            foreach (FanMorphVariant variant in Enum.GetValues(typeof(FanMorphVariant)))
            {
                string suffix = Chu2uPortraitStudioGenerator.GetVariantSuffix(variant);
                if (string.IsNullOrEmpty(suffix)) continue;
                string dir = Chu2uPortraitStudioGenerator.PortraitDir;
                list.Add(new VariantPortraitEntry
                {
                    Variant = variant,
                    Full = AssetDatabase.LoadAssetAtPath<Sprite>($"{dir}/Portrait_{suffix}.png"),
                    Breakout = AssetDatabase.LoadAssetAtPath<Sprite>($"{dir}/Portrait_Breakout_{suffix}.png"),
                    Small = AssetDatabase.LoadAssetAtPath<Sprite>($"{dir}/Portrait_Small_{suffix}.png")
                });
            }

            return new RosterPortraitBank { entries = list.ToArray() };
        }

        public static PartyMenuController BuildPartyModalAndWire(
            Transform canvasTransform,
            Font uiFont,
            DungeonPlayerController playerCtrl,
            BattleFlowController battleFlow,
            RosterStudioPreviewController studioPreview,
            GameObject expPartyDock,
            UnityEngine.UI.Button expPartyBtn,
            UnityEngine.UI.Image expLeadIcon,
            UnityEngine.UI.Text expLeadName,
            UnityEngine.UI.Text expBagCnt,
            RosterPortraitBank portraitBank,
            Sprite[] fullPortraits,
            Sprite[] smallPortraits)
        {
            // Phase 1 UI Rule (Docs/Design/UI_Architecture_And_DebugFallback_Spec.md):
            // Clean logic shell + Minimal Gray-Box Debug Fallback visuals + Blank icon placeholders.
            // Final decorative UI art skin will be iterated last without touching logic!
            Color bgWin        = new Color(0.118f, 0.125f, 0.141f, 0.97f); // #1E2024
            Color bgBar        = new Color(0.165f, 0.176f, 0.200f, 1.00f); // #2A2D33
            Color bgCard       = new Color(0.149f, 0.161f, 0.184f, 0.97f); // #26292F
            Color bgSubWell    = new Color(0.125f, 0.135f, 0.155f, 0.96f); // #202227
            Color bgBtn        = new Color(0.220f, 0.239f, 0.275f, 1.00f); // #383D46
            Color bgBtnClose   = new Color(0.320f, 0.200f, 0.215f, 1.00f); // muted danger gray-red
            Color bgIconBlank  = new Color(0.200f, 0.215f, 0.245f, 1.00f); // blank icon slot fallback
            Color borderGray   = new Color(0.310f, 0.335f, 0.380f, 1.00f); // 1px subtle gray border
            Color borderHi     = new Color(0.560f, 0.590f, 0.640f, 1.00f); // neutral highlight border
            Color textPrimary  = new Color(0.920f, 0.935f, 0.955f, 1.00f);
            Color textMuted    = new Color(0.710f, 0.745f, 0.795f, 1.00f);
            Color hpGreen      = new Color(0.353f, 0.659f, 0.431f, 1.00f); // low-saturation semantic HP
            Color spBlue       = new Color(0.357f, 0.608f, 0.835f, 1.00f); // low-saturation semantic SP

            var modalDimmer = MakePanel(canvasTransform, "SharedPartyBagModal", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.03f, 0.035f, 0.045f, 0.72f));
            modalDimmer.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            var partyWin = MakeGrayBox(modalDimmer, "PartyModalWindow", new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f),
                bgWin, borderHi, out _);
            SetFixedRect(partyWin, new Vector2(0.5f, 0.5f), new Vector2(1580f, 900f), Vector2.zero);

            // Top Bar + 5 Clean Flat Nav Buttons
            var partyTopBar = MakeGrayBox(partyWin, "PartyTopBar", new Vector2(0f, 0.916f), new Vector2(1f, 1f),
                bgBar, borderGray, out _);
            MakeLabel(partyTopBar, "PartyTitle", new Vector2(0.018f, 0f), new Vector2(0.42f, 1f),
                "小队编成 · 角色总览 · 融合 · 背包  [调试灰框]", 16, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            var navRow = MakePanel(partyTopBar, "PartyModalTabs", new Vector2(0.44f, 0.14f), new Vector2(0.988f, 0.86f), Vector2.zero, Vector2.zero, Color.clear);
            var navHl = navRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            navHl.spacing = 6f;
            navHl.childControlWidth = true; navHl.childControlHeight = true;
            navHl.childForceExpandWidth = true; navHl.childForceExpandHeight = true;

            var tabSquadBtn    = MakeFlatBtn(navRow, "TabSquad4x4",  "4+4 编队",  bgBtn,      textPrimary, 13, 1.10f, uiFont);
            var tabOverviewBtn = MakeFlatBtn(navRow, "TabOverview",  "角色总览",  bgBtn,      textPrimary, 13, 1.10f, uiFont);
            var tabFusionBtn   = MakeFlatBtn(navRow, "TabFusion",    "融合",      bgBtn,      textPrimary, 13, 0.95f, uiFont);
            var tabBagBtn      = MakeFlatBtn(navRow, "TabBag",       "背包",      bgBtn,      textPrimary, 13, 0.95f, uiFont);
            var closeBtn       = MakeFlatBtn(navRow, "BtnModalClose","关闭 (Esc)",bgBtnClose, textPrimary, 13, 0.95f, uiFont);

            var modalContextLbl  = MakeLabel(partyWin, "ModalContextText",  new Vector2(0.018f, 0.862f), new Vector2(0.982f, 0.908f), "[安全楼层] 自由编队中", 13, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var modalFeedbackLbl = MakeLabel(partyWin, "ModalFeedbackText", new Vector2(0.018f, 0.010f), new Vector2(0.982f, 0.052f), string.Empty, 13, textMuted, TextAnchor.MiddleLeft, FontStyle.Normal);

            // =========================================================================
            // TAB 1: 4+4 PAIRED FORMATION BOARD (Clean Flat Gray-Box Cards)
            // =========================================================================
            var squadTabRoot = MakePanel(partyWin, "SquadTabRoot", new Vector2(0.016f, 0.058f), new Vector2(0.984f, 0.858f), Vector2.zero, Vector2.zero, Color.clear);

            var squadTopStrip = MakeGrayBox(squadTabRoot, "SquadHeaderStrip", new Vector2(0f, 0.920f), new Vector2(1f, 0.996f),
                bgSubWell, borderGray, out _);
            var squadFormHdrLbl = MakeLabel(squadTopStrip, "FormationHdr", new Vector2(0.016f, 0f), new Vector2(0.54f, 1f), "阵型：星猫护卫阵", 13, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var squadResSumLbl  = MakeLabel(squadTopStrip, "ResSummary",   new Vector2(0.55f, 0f),  new Vector2(0.984f, 1f), "出战 4/4 · 助战 4/4", 13, textMuted, TextAnchor.MiddleRight, FontStyle.Bold);

            var pairRow = MakePanel(squadTabRoot, "PairColumnsRow", new Vector2(0f, 0.008f), new Vector2(1f, 0.904f), Vector2.zero, Vector2.zero, Color.clear);
            var pairHl = pairRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            pairHl.spacing = 10f;
            pairHl.childControlWidth = true; pairHl.childControlHeight = true;
            pairHl.childForceExpandWidth = true; pairHl.childForceExpandHeight = true;

            var actBorders     = new UnityEngine.UI.Image[4];
            var actPortraits   = new UnityEngine.UI.Image[4];
            var actRowBadges   = new UnityEngine.UI.Text[4];
            var actCatBadges   = new UnityEngine.UI.Text[4];
            var actNames       = new UnityEngine.UI.Text[4];
            var actStats       = new UnityEngine.UI.Text[4];
            var actHpFills     = new UnityEngine.UI.Image[4];
            var actSpFills     = new UnityEngine.UI.Image[4];
            var leadBtns       = new UnityEngine.UI.Button[4];
            var leadLbls       = new UnityEngine.UI.Text[4];
            var rowBtns        = new UnityEngine.UI.Button[4];
            var rowLbls        = new UnityEngine.UI.Text[4];
            var swapActBtns    = new UnityEngine.UI.Button[4];
            var swapActLbls    = new UnityEngine.UI.Text[4];
            var resBadgeBgs    = new UnityEngine.UI.Image[4];
            var resLabels      = new UnityEngine.UI.Text[4];
            var supPortraits   = new UnityEngine.UI.Image[4];
            var supNames       = new UnityEngine.UI.Text[4];
            var supInfos       = new UnityEngine.UI.Text[4];
            var supLocks       = new UnityEngine.UI.Text[4];
            var supInspectBtns = new UnityEngine.UI.Button[4];
            var supSwapBtns    = new UnityEngine.UI.Button[4];
            var supSwapLbls    = new UnityEngine.UI.Text[4];
            var supClearBtns   = new UnityEngine.UI.Button[4];

            for (int i = 0; i < 4; i++)
            {
                var colGo = new GameObject($"SquadPairCol_{i}");
                colGo.transform.SetParent(pairRow, false);
                colGo.AddComponent<RectTransform>();
                var cle = colGo.AddComponent<UnityEngine.UI.LayoutElement>();
                cle.flexibleWidth = 1f; cle.flexibleHeight = 1f;

                // Top Half: Flat Gray-Box Active Unit Card
                var actCard = MakeGrayBox(colGo.transform, $"ActiveSlotCard_{i}", new Vector2(0f, 0.435f), new Vector2(1f, 0.992f),
                    bgCard, borderGray, out actBorders[i]);

                // Reserved Blank Large Icon Slot (future portrait / icon drops straight in!)
                var portBox = MakePanel(actCard, "PortraitBox", new Vector2(0.06f, 0.54f), new Vector2(0.50f, 0.95f), Vector2.zero, Vector2.zero, Color.clear);
                actPortraits[i] = MakeBlankIconSlot(portBox, "ActivePortrait", Vector2.zero, Vector2.one, bgIconBlank);

                var rowPill = MakePanel(actCard, "RowPill", new Vector2(0.54f, 0.80f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero, bgSubWell);
                actRowBadges[i] = MakeLabel(rowPill, "RowTxt", Vector2.zero, Vector2.one, "[前排]", 12, textPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
                actCatBadges[i] = MakeLabel(actCard, "CatTxt", new Vector2(0.54f, 0.62f), new Vector2(0.94f, 0.78f), "主播·唯一", 12, textMuted, TextAnchor.MiddleCenter);

                actNames[i] = MakeLabel(actCard, "ActiveName", new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.52f), "羽啾 Lv.3", 15, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                actHpFills[i] = MakeFlatBar(actCard, "ActHpBar", new Vector2(0.06f, 0.355f), new Vector2(0.94f, 0.400f), hpGreen);
                actSpFills[i] = MakeFlatBar(actCard, "ActSpBar", new Vector2(0.06f, 0.295f), new Vector2(0.94f, 0.338f), spBlue);
                actStats[i]   = MakeLabel(actCard, "ActStats", new Vector2(0.06f, 0.155f), new Vector2(0.94f, 0.285f), "HP · SP · 攻/防/速", 12, textMuted, TextAnchor.MiddleLeft);

                var actBtnRow = MakePanel(actCard, "ActBtnRow", new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.135f), Vector2.zero, Vector2.zero, Color.clear);
                var abHl = actBtnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                abHl.spacing = 4f; abHl.childControlWidth = true; abHl.childControlHeight = true; abHl.childForceExpandWidth = true; abHl.childForceExpandHeight = true;
                leadBtns[i]    = MakeFlatBtn(actBtnRow, $"BtnLead_{i}",    "设领队", bgBtn, textPrimary, 11, 1.0f, uiFont);
                leadLbls[i]    = leadBtns[i].GetComponentInChildren<UnityEngine.UI.Text>();
                rowBtns[i]     = MakeFlatBtn(actBtnRow, $"BtnRow_{i}",     "切后排", bgBtn, textPrimary, 11, 0.9f, uiFont);
                rowLbls[i]     = rowBtns[i].GetComponentInChildren<UnityEngine.UI.Text>();
                swapActBtns[i] = MakeFlatBtn(actBtnRow, $"BtnSwapAct_{i}", "换人",   bgBtn, textPrimary, 11, 0.8f, uiFont);
                swapActLbls[i] = swapActBtns[i].GetComponentInChildren<UnityEngine.UI.Text>();

                // Middle Cheer Link Strip (Flat Gray)
                var resBridge = MakeGrayBox(colGo.transform, $"ResonanceBridge_{i}", new Vector2(0f, 0.338f), new Vector2(1f, 0.425f),
                    bgSubWell, borderGray, out _);
                resBadgeBgs[i] = resBridge.GetComponent<UnityEngine.UI.Image>();
                resLabels[i] = MakeLabel(resBridge, "ResTxt", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), "应援加成", 11, textPrimary, TextAnchor.MiddleCenter, FontStyle.Normal);

                // Bottom Half: Paired Support Card
                var supCard = MakeGrayBox(colGo.transform, $"SupportSlotCard_{i}", new Vector2(0f, 0f), new Vector2(1f, 0.328f),
                    bgCard, borderGray, out _);

                supPortraits[i]  = MakeBlankIconSlot(supCard, "SupPortrait", new Vector2(0.05f, 0.50f), new Vector2(0.27f, 0.92f), bgIconBlank);
                supLocks[i]      = MakeLabel(supCard, "SupLockTag", new Vector2(0.30f, 0.76f), new Vector2(0.95f, 0.94f), "自由绑定", 11, textMuted, TextAnchor.MiddleRight, FontStyle.Normal);
                supNames[i]      = MakeLabel(supCard, "SupName",    new Vector2(0.30f, 0.50f), new Vector2(0.95f, 0.76f), "助战：---", 13, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                supInfos[i]      = MakeLabel(supCard, "SupInfo",    new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.48f), "Lv.2 · 亲密 40 · 共享技", 11, textMuted, TextAnchor.MiddleLeft);

                var supBtnRow = MakePanel(supCard, "SupBtnRow", new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.20f), Vector2.zero, Vector2.zero, Color.clear);
                var sbHl = supBtnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                sbHl.spacing = 4f; sbHl.childControlWidth = true; sbHl.childControlHeight = true; sbHl.childForceExpandWidth = true; sbHl.childForceExpandHeight = true;
                supInspectBtns[i] = MakeFlatBtn(supBtnRow, $"BtnSupInspect_{i}", "详情",   bgBtn,      textPrimary, 11, 0.9f, uiFont);
                supSwapBtns[i]    = MakeFlatBtn(supBtnRow, $"BtnSupSwap_{i}",    "换助战", bgBtn,      textPrimary, 11, 1.0f, uiFont);
                supSwapLbls[i]    = supSwapBtns[i].GetComponentInChildren<UnityEngine.UI.Text>();
                supClearBtns[i]   = MakeFlatBtn(supBtnRow, $"BtnSupClear_{i}",   "卸下",   bgBtnClose, textPrimary, 11, 0.7f, uiFont);
            }

            // Inline Slot Picker Overlay inside SquadTabRoot
            var pickerOverlay = MakeGrayBox(squadTabRoot, "SlotPickerOverlay", new Vector2(0.16f, 0.08f), new Vector2(0.84f, 0.92f),
                bgWin, borderHi, out _);
            pickerOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var pickerTitleLbl = MakeLabel(pickerOverlay, "PickerTitle", new Vector2(0.03f, 0.90f), new Vector2(0.80f, 0.98f), "选择角色上阵", 14, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var pickerCloseHost = MakePanel(pickerOverlay, "PickerCloseHost", new Vector2(0.82f, 0.905f), new Vector2(0.97f, 0.975f), Vector2.zero, Vector2.zero, Color.clear);
            var pcHl = pickerCloseHost.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            pcHl.childControlWidth = true; pcHl.childControlHeight = true; pcHl.childForceExpandWidth = true; pcHl.childForceExpandHeight = true;
            var pickerCloseBtn = MakeFlatBtn(pickerCloseHost, "BtnClosePicker", "取消", bgBtnClose, textPrimary, 13, 1f, uiFont);
            var pickerContent = MakeScrollList(pickerOverlay, "SlotPickerScroll", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.88f));
            pickerOverlay.gameObject.SetActive(false);

            // =========================================================================
            // TAB 2: CHARACTER OVERVIEW (Clean Gray-Box Filters + High-Density Pixel 3D Preview)
            // =========================================================================
            var overviewTabRoot = MakePanel(partyWin, "OverviewTabRoot", new Vector2(0.016f, 0.058f), new Vector2(0.984f, 0.858f), Vector2.zero, Vector2.zero, Color.clear);

            // Left Column: Filters + ScrollRect
            var ovLeft = MakeGrayBox(overviewTabRoot, "OverviewLeftListPane", new Vector2(0f, 0f), new Vector2(0.43f, 1f),
                bgCard, borderGray, out _);

            var catRow = MakePanel(ovLeft, "CategoryFilterRow", new Vector2(0.02f, 0.915f), new Vector2(0.98f, 0.982f), Vector2.zero, Vector2.zero, Color.clear);
            var catHl = catRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            catHl.spacing = 6f; catHl.childControlWidth = true; catHl.childControlHeight = true; catHl.childForceExpandWidth = true; catHl.childForceExpandHeight = true;
            var ovCatBtns = new[]
            {
                MakeFlatBtn(catRow, "CatAll",      "全部",        bgBtn, textPrimary, 12, 0.8f, uiFont),
                MakeFlatBtn(catRow, "CatStreamer", "主播 (唯一)", bgBtn, textPrimary, 12, 1.1f, uiFont),
                MakeFlatBtn(catRow, "CatFan",      "粉丝 (复数)", bgBtn, textPrimary, 12, 1.1f, uiFont)
            };

            var facRow = MakePanel(ovLeft, "FactionFilterRow", new Vector2(0.02f, 0.840f), new Vector2(0.98f, 0.904f), Vector2.zero, Vector2.zero, Color.clear);
            var facHl = facRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            facHl.spacing = 4f; facHl.childControlWidth = true; facHl.childControlHeight = true; facHl.childForceExpandWidth = true; facHl.childForceExpandHeight = true;
            var ovFactionBtns = new[]
            {
                MakeFlatBtn(facRow, "FacAll",    "全阵营",  bgBtn, textPrimary, 11, 1.00f, uiFont),
                MakeFlatBtn(facRow, "FacChu2u",  "羽啾",    bgBtn, textPrimary, 11, 0.85f, uiFont),
                MakeFlatBtn(facRow, "FacVir",    "小松绿",  bgBtn, textPrimary, 11, 0.95f, uiFont),
                MakeFlatBtn(facRow, "FacSum",    "枝堇",    bgBtn, textPrimary, 11, 0.85f, uiFont),
                MakeFlatBtn(facRow, "FacTag",    "变异Tag", bgBtn, textPrimary, 11, 1.05f, uiFont),
                MakeFlatBtn(facRow, "FacLock",   "加锁",    bgBtn, textPrimary, 11, 0.85f, uiFont)
            };

            var sortStrip = MakePanel(ovLeft, "SortAndCountRow", new Vector2(0.025f, 0.778f), new Vector2(0.975f, 0.830f), Vector2.zero, Vector2.zero, Color.clear);
            var ovCountLbl = MakeLabel(sortStrip, "CountTxt", new Vector2(0f, 0f), new Vector2(0.58f, 1f), "显示 13 / 13", 12, textMuted, TextAnchor.MiddleLeft);
            var sortBtnHost = MakePanel(sortStrip, "SortBtnHost", new Vector2(0.60f, 0.04f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, Color.clear);
            var sbHostHl = sortBtnHost.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            sbHostHl.childControlWidth = true; sbHostHl.childControlHeight = true; sbHostHl.childForceExpandWidth = true; sbHostHl.childForceExpandHeight = true;
            var ovSortBtn = MakeFlatBtn(sortBtnHost, "BtnSortMode", "排序: 战力 ▼", bgBtn, textPrimary, 11, 1f, uiFont);
            var ovSortLbl = ovSortBtn.GetComponentInChildren<UnityEngine.UI.Text>();

            var overviewListContent = MakeScrollList(ovLeft, "OverviewListScroll", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.768f));

            // Right Column: Clean Gray-Box Character Inspector + High-Density Pixel 3D Preview
            var ovRight = MakeGrayBox(overviewTabRoot, "OverviewRightInspector", new Vector2(0.445f, 0f), new Vector2(1f, 1f),
                bgCard, borderGray, out _);

            // Pixel 3D Preview Showcase (Left Top)
            var visBox = MakeGrayBox(ovRight, "VisualShowcaseBox", new Vector2(0.028f, 0.43f), new Vector2(0.415f, 0.965f),
                bgSubWell, borderGray, out _);
            var insPortraitImg = MakeBlankIconSlot(visBox, "Inspector2DPortrait", new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.91f), bgIconBlank);
            insPortraitImg.gameObject.SetActive(false);

            var raw3DGo = new GameObject("Inspector3DTurntableRaw");
            raw3DGo.transform.SetParent(visBox, false);
            var raw3DRt = raw3DGo.AddComponent<RectTransform>();
            raw3DRt.anchorMin = new Vector2(0.04f, 0.13f); raw3DRt.anchorMax = new Vector2(0.96f, 0.92f);
            raw3DRt.offsetMin = Vector2.zero; raw3DRt.offsetMax = Vector2.zero;
            var ins3DRaw = raw3DGo.AddComponent<UnityEngine.UI.RawImage>();
            ins3DRaw.color = Color.white;
            ins3DRaw.raycastTarget = true;
            var dragSurf = raw3DGo.AddComponent<RosterPreviewDragSurface>();
            MakeLabel(visBox, "DragHintTxt", new Vector2(0.04f, 0.92f), new Vector2(0.96f, 0.995f), "像素 3D 预览 (拖拽旋转)", 11, textMuted, TextAnchor.MiddleCenter);

            var visBtnRow = MakePanel(visBox, "VisToggleBtns", new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.115f), Vector2.zero, Vector2.zero, Color.clear);
            var vbHl = visBtnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            vbHl.spacing = 4f; vbHl.childControlWidth = true; vbHl.childControlHeight = true; vbHl.childForceExpandWidth = true; vbHl.childForceExpandHeight = true;
            var insToggle3DBtn = MakeFlatBtn(visBtnRow, "BtnToggle3D", "立绘占位", bgBtn, textPrimary, 11, 1.2f, uiFont);
            var insToggle3DLbl = insToggle3DBtn.GetComponentInChildren<UnityEngine.UI.Text>();
            var insResetOrbitBtn = MakeFlatBtn(visBtnRow, "BtnResetOrbit", "回正", bgBtn, textPrimary, 11, 0.7f, uiFont);

            // Identity, Nickname, Lock & Stats (Right Top)
            var insTitleLbl  = MakeLabel(ovRight, "InspectorTitle",  new Vector2(0.435f, 0.895f), new Vector2(0.97f, 0.970f), "羽啾 Lv.3", 18, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var insBadgesLbl = MakeLabel(ovRight, "InspectorBadges", new Vector2(0.435f, 0.825f), new Vector2(0.97f, 0.892f), "【主播·唯一】· 羽啾阵营", 12, textMuted, TextAnchor.MiddleLeft);
            var insQuoteLbl  = MakeLabel(ovRight, "InspectorQuote",  new Vector2(0.435f, 0.755f), new Vector2(0.97f, 0.822f), "「外星天线信号满格！」", 12, textMuted, TextAnchor.MiddleLeft);

            // Nickname + Lock Bar
            var nickRow = MakePanel(ovRight, "NicknameAndLockRow", new Vector2(0.435f, 0.665f), new Vector2(0.97f, 0.742f), Vector2.zero, Vector2.zero, Color.clear);
            var nickInputGo = new GameObject("NicknameInputField");
            nickInputGo.transform.SetParent(nickRow, false);
            var nirt = nickInputGo.AddComponent<RectTransform>();
            nirt.anchorMin = new Vector2(0f, 0.06f); nirt.anchorMax = new Vector2(0.48f, 0.94f);
            nirt.offsetMin = Vector2.zero; nirt.offsetMax = Vector2.zero;
            var nibg = nickInputGo.AddComponent<UnityEngine.UI.Image>();
            nibg.color = bgSubWell; nibg.raycastTarget = true;
            var nickPh = MakeLabel(nickInputGo.transform, "Placeholder", Vector2.zero, Vector2.one, "粉丝自定义昵称...", 12, textMuted, TextAnchor.MiddleLeft);
            var nickTxt = MakeLabel(nickInputGo.transform, "Text", Vector2.zero, Vector2.one, string.Empty, 12, textPrimary, TextAnchor.MiddleLeft);
            nickPh.rectTransform.offsetMin = nickTxt.rectTransform.offsetMin = new Vector2(8f, 2f);
            nickPh.rectTransform.offsetMax = nickTxt.rectTransform.offsetMax = new Vector2(-6f, -2f);
            var insNickInput = nickInputGo.AddComponent<UnityEngine.UI.InputField>();
            insNickInput.textComponent = nickTxt; insNickInput.placeholder = nickPh; insNickInput.targetGraphic = nibg; insNickInput.characterLimit = 12;

            var nickBtnHost = MakePanel(nickRow, "NickActionBtns", new Vector2(0.50f, 0.06f), new Vector2(1f, 0.94f), Vector2.zero, Vector2.zero, Color.clear);
            var nbHl = nickBtnHost.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            nbHl.spacing = 6f; nbHl.childControlWidth = true; nbHl.childControlHeight = true; nbHl.childForceExpandWidth = true; nbHl.childForceExpandHeight = true;
            var insNickApplyBtn = MakeFlatBtn(nickBtnHost, "BtnApplyNick", "改名", bgBtn, textPrimary, 12, 0.8f, uiFont);
            var insLockBtn = MakeFlatBtn(nickBtnHost, "BtnLockToggle", "已加锁", bgBtn, textPrimary, 12, 1.1f, uiFont);
            var insLockLbl = insLockBtn.GetComponentInChildren<UnityEngine.UI.Text>();

            var statsWell = MakeGrayBox(ovRight, "InspectorStatsWell", new Vector2(0.435f, 0.43f), new Vector2(0.97f, 0.650f),
                bgSubWell, borderGray, out _);
            var insStatsLbl = MakeLabel(statsWell, "StatsTxt", new Vector2(0.03f, 0.44f), new Vector2(0.97f, 0.96f), "HP · SP · 攻防速", 12, textPrimary, TextAnchor.MiddleLeft);
            var insSupPrevLbl = MakeLabel(statsWell, "SupPreviewTxt", new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.44f), "助战转嫁预览", 12, textMuted, TextAnchor.MiddleLeft);

            // Middle: Traits & Mutation Tags + Accessory
            var tagsWell = MakeGrayBox(ovRight, "InspectorTagsWell", new Vector2(0.028f, 0.140f), new Vector2(0.97f, 0.415f),
                bgSubWell, borderGray, out _);
            var insTraitsTagsLbl = MakeLabel(tagsWell, "TraitsAndTagsTxt", new Vector2(0.025f, 0.22f), new Vector2(0.975f, 0.95f), "变异Tag 与词条", 12, textPrimary, TextAnchor.UpperLeft);
            var insAccLbl        = MakeLabel(tagsWell, "AccessoryTxt",     new Vector2(0.025f, 0.03f), new Vector2(0.975f, 0.21f), "饰品槽", 12, textMuted, TextAnchor.MiddleLeft);

            // Bottom Action Row
            var ovActRow = MakePanel(ovRight, "InspectorActionRow", new Vector2(0.028f, 0.025f), new Vector2(0.97f, 0.120f), Vector2.zero, Vector2.zero, Color.clear);
            var oarHl = ovActRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            oarHl.spacing = 10f; oarHl.childControlWidth = true; oarHl.childControlHeight = true; oarHl.childForceExpandWidth = true; oarHl.childForceExpandHeight = true;
            var insGoSquadBtn     = MakeFlatBtn(ovActRow, "BtnGoSquad",      "前往 4+4 编队", bgBtn, textPrimary, 13, 1.0f, uiFont);
            var insReincarnateBtn = MakeFlatBtn(ovActRow, "BtnReincarnate",  "转生 (提升资质)", bgBtn, textPrimary, 13, 1.0f, uiFont);
            var insOpenFusionBtn  = MakeFlatBtn(ovActRow, "BtnOpenFusion",   "作为素材融合",   bgBtn, textPrimary, 13, 1.1f, uiFont);

            overviewTabRoot.gameObject.SetActive(false);

            // =========================================================================
            // TAB 3: FAN FUSION (Clean Gray-Box Layout)
            // =========================================================================
            var fusionTabRoot = MakePanel(partyWin, "FusionTabRoot", new Vector2(0.016f, 0.058f), new Vector2(0.984f, 0.858f), Vector2.zero, Vector2.zero, Color.clear);

            var fusLeft = MakeGrayBox(fusionTabRoot, "FusionCandidatesPane", new Vector2(0f, 0f), new Vector2(0.47f, 1f),
                bgCard, borderGray, out _);
            var fusSlotRow = MakePanel(fusLeft, "FusionSlotPickers", new Vector2(0.02f, 0.885f), new Vector2(0.98f, 0.982f), Vector2.zero, Vector2.zero, Color.clear);
            var fsHl = fusSlotRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            fsHl.spacing = 8f; fsHl.childControlWidth = true; fsHl.childControlHeight = true; fsHl.childForceExpandWidth = true; fsHl.childForceExpandHeight = true;
            var fusPickABtn = MakeFlatBtn(fusSlotRow, "BtnPickParentA", "素材 A：...", bgBtn, textPrimary, 12, 1f, uiFont);
            var fusPickALbl = fusPickABtn.GetComponentInChildren<UnityEngine.UI.Text>();
            var fusPickBBtn = MakeFlatBtn(fusSlotRow, "BtnPickParentB", "素材 B：...", bgBtn, textPrimary, 12, 1f, uiFont);
            var fusPickBLbl = fusPickBBtn.GetComponentInChildren<UnityEngine.UI.Text>();
            MakeLabel(fusLeft, "FusionPickHint", new Vector2(0.025f, 0.820f), new Vector2(0.975f, 0.878f), "点击下方未上阵且未加锁的粉丝填入素材槽：", 12, textMuted, TextAnchor.MiddleLeft);
            var fusCandContent = MakeScrollList(fusLeft, "FusionCandidateScroll", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.812f));

            var fusRight = MakeGrayBox(fusionTabRoot, "FusionPreviewCard", new Vector2(0.485f, 0f), new Vector2(1f, 1f),
                bgCard, borderGray, out _);

            var fusPortBox = MakeGrayBox(fusRight, "FusionResultPortraitWell", new Vector2(0.035f, 0.50f), new Vector2(0.35f, 0.95f),
                bgSubWell, borderGray, out _);
            var fusResPort = MakeBlankIconSlot(fusPortBox, "ResultPortrait", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), bgIconBlank);

            var fusRecipeLbl = MakeLabel(fusRight, "RecipeTitle", new Vector2(0.38f, 0.84f), new Vector2(0.96f, 0.95f), "配方命中：...", 14, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var fusNameLbl   = MakeLabel(fusRight, "ResultName",  new Vector2(0.38f, 0.72f), new Vector2(0.96f, 0.84f), "---", 17, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var fusStatsLbl  = MakeLabel(fusRight, "ResultStats", new Vector2(0.38f, 0.50f), new Vector2(0.96f, 0.71f), "预计六维与资质", 12, textMuted, TextAnchor.UpperLeft);

            var fusTagsWell = MakeGrayBox(fusRight, "FusionResultTagsWell", new Vector2(0.035f, 0.145f), new Vector2(0.965f, 0.475f),
                bgSubWell, borderGray, out _);
            var fusTagsLbl = MakeLabel(fusTagsWell, "ResultTagsTxt", new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), "变异Tag 预览", 12, textPrimary, TextAnchor.UpperLeft);

            var fusBtnRow = MakePanel(fusRight, "FusionActionRow", new Vector2(0.035f, 0.025f), new Vector2(0.965f, 0.120f), Vector2.zero, Vector2.zero, Color.clear);
            var fbrHl = fusBtnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            fbrHl.spacing = 12f; fbrHl.childControlWidth = true; fbrHl.childControlHeight = true; fbrHl.childForceExpandWidth = true; fbrHl.childForceExpandHeight = true;
            var fusSwapParentsBtn = MakeFlatBtn(fusBtnRow, "BtnSwapParents",   "交换亲代 A / B", bgBtn, textPrimary, 13, 0.85f, uiFont);
            var fusExecBtn        = MakeFlatBtn(fusBtnRow, "BtnExecuteFusion", "确认融合",       bgBtn, textPrimary, 14, 1.35f, uiFont);
            var fusExecLbl        = fusExecBtn.GetComponentInChildren<UnityEngine.UI.Text>();

            fusionTabRoot.gameObject.SetActive(false);

            // =========================================================================
            // TAB 4: BAG TAB (Clean Gray-Box Target Selector + 3 Consumables)
            // =========================================================================
            var bagTabRoot = MakePanel(partyWin, "BagTabRoot", new Vector2(0.016f, 0.058f), new Vector2(0.984f, 0.858f), Vector2.zero, Vector2.zero, Color.clear);
            MakeLabel(bagTabRoot, "BagTargetTitle", new Vector2(0f, 0.91f), new Vector2(1f, 0.99f), "1. 选择道具作用目标队友（群体道具对全队生效）：", 13, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var bagTgtRow = MakePanel(bagTabRoot, "BagTargetRow", new Vector2(0f, 0.74f), new Vector2(1f, 0.90f), Vector2.zero, Vector2.zero, Color.clear);
            var btHl = bagTgtRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            btHl.spacing = 10f; btHl.childControlWidth = true; btHl.childControlHeight = true; btHl.childForceExpandWidth = true; btHl.childForceExpandHeight = true;
            var bagTgtBtns = new UnityEngine.UI.Button[4];
            var bagTgtLbls = new UnityEngine.UI.Text[4];
            for (int i = 0; i < 4; i++)
            {
                bagTgtBtns[i] = MakeFlatBtn(bagTgtRow, $"BagTgtBtn_{i}", $"队友 {i + 1}", bgBtn, textPrimary, 13, 1f, uiFont);
                bagTgtLbls[i] = bagTgtBtns[i].GetComponentInChildren<UnityEngine.UI.Text>();
            }

            MakeLabel(bagTabRoot, "BagItemListTitle", new Vector2(0f, 0.64f), new Vector2(1f, 0.72f), "2. 点击「使用」消耗背包道具：", 13, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var bagItemNames   = new UnityEngine.UI.Text[3];
            var bagItemDescs   = new UnityEngine.UI.Text[3];
            var bagItemUseBtns = new UnityEngine.UI.Button[3];
            var bagItemUseLbls = new UnityEngine.UI.Text[3];
            for (int i = 0; i < 3; i++)
            {
                float y1 = 0.62f - i * 0.205f;
                float y0 = y1 - 0.180f;
                var rowWell = MakeGrayBox(bagTabRoot, $"BagItemRow_{i}", new Vector2(0f, y0), new Vector2(1f, y1),
                    bgCard, borderGray, out _);
                bagItemNames[i] = MakeLabel(rowWell, "ItemName", new Vector2(0.025f, 0.50f), new Vector2(0.76f, 0.94f), "荧光薄荷糖 ×3", 15, textPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                bagItemDescs[i] = MakeLabel(rowWell, "ItemDesc", new Vector2(0.025f, 0.08f), new Vector2(0.76f, 0.50f), "回复目标队友 45 HP", 13, textMuted, TextAnchor.MiddleLeft);
                var useHost = MakePanel(rowWell, "UseBtnHost", new Vector2(0.79f, 0.18f), new Vector2(0.975f, 0.82f), Vector2.zero, Vector2.zero, Color.clear);
                var uHl = useHost.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                uHl.childControlWidth = true; uHl.childControlHeight = true; uHl.childForceExpandWidth = true; uHl.childForceExpandHeight = true;
                bagItemUseBtns[i] = MakeFlatBtn(useHost, $"BtnUseItem_{i}", "使用", bgBtn, textPrimary, 14, 1f, uiFont);
                bagItemUseLbls[i] = bagItemUseBtns[i].GetComponentInChildren<UnityEngine.UI.Text>();
            }
            bagTabRoot.gameObject.SetActive(false);
            modalDimmer.gameObject.SetActive(false);

            var partyMenu = canvasTransform.gameObject.AddComponent<PartyMenuController>();
            partyMenu.ConfigureCore(playerCtrl, battleFlow, studioPreview, uiFont,
                null, null, null, null, null, null, null, portraitBank);
            partyMenu.ConfigureExternalAndNavigation(
                expPartyDock, expPartyBtn, expLeadIcon, expLeadName, expBagCnt,
                modalDimmer.gameObject, tabSquadBtn, tabOverviewBtn, tabFusionBtn, tabBagBtn, closeBtn,
                modalContextLbl, modalFeedbackLbl,
                squadTabRoot.gameObject, overviewTabRoot.gameObject, fusionTabRoot.gameObject, bagTabRoot.gameObject);
            partyMenu.ConfigureSquadTab(
                squadFormHdrLbl, squadResSumLbl,
                actBorders, actPortraits, actRowBadges, actCatBadges, actNames, actStats, actHpFills, actSpFills,
                leadBtns, leadLbls, rowBtns, rowLbls, swapActBtns, swapActLbls,
                resBadgeBgs, resLabels,
                supPortraits, supNames, supInfos, supLocks, supInspectBtns, supSwapBtns, supSwapLbls, supClearBtns,
                pickerOverlay.gameObject, pickerTitleLbl, pickerContent, pickerCloseBtn);
            partyMenu.ConfigureOverviewTab(
                ovCatBtns, ovFactionBtns, ovSortBtn, ovSortLbl, ovCountLbl, overviewListContent,
                insPortraitImg, ins3DRaw, dragSurf, insToggle3DBtn, insToggle3DLbl, insResetOrbitBtn,
                insTitleLbl, insBadgesLbl, insQuoteLbl, insNickInput, insNickApplyBtn, insLockBtn, insLockLbl,
                insStatsLbl, insSupPrevLbl, insTraitsTagsLbl, insAccLbl, insReincarnateBtn, insOpenFusionBtn, insGoSquadBtn);
            partyMenu.ConfigureFusionTab(
                fusPickABtn, fusPickALbl, fusPickBBtn, fusPickBLbl, fusCandContent,
                fusResPort, fusRecipeLbl, fusNameLbl, fusStatsLbl, fusTagsLbl, fusSwapParentsBtn, fusExecBtn, fusExecLbl);
            partyMenu.ConfigureBagTab(bagTgtBtns, bagTgtLbls, bagItemNames, bagItemDescs, bagItemUseBtns, bagItemUseLbls, fullPortraits, smallPortraits);

            return partyMenu;

            // --- Minimal Gray-Box Debug Fallback UI Helpers (Zero Decorative Chrome) ---
            RectTransform MakePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color bgColor)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = aMin; rt.anchorMax = aMax;
                rt.offsetMin = oMin; rt.offsetMax = oMax;
                if (bgColor.a > 0f)
                {
                    var img = go.AddComponent<UnityEngine.UI.Image>();
                    img.color = bgColor;
                    img.raycastTarget = false;
                }
                return rt;
            }

            RectTransform MakeGrayBox(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color fillCol, Color borderCol, out UnityEngine.UI.Image outBorderImg)
            {
                var outer = new GameObject(name);
                outer.transform.SetParent(parent, false);
                var rt = outer.AddComponent<RectTransform>();
                rt.anchorMin = aMin; rt.anchorMax = aMax;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                outBorderImg = outer.AddComponent<UnityEngine.UI.Image>();
                outBorderImg.color = borderCol;
                outBorderImg.raycastTarget = false;

                var inner = new GameObject("Fill");
                inner.transform.SetParent(rt, false);
                var irt = inner.AddComponent<RectTransform>();
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                irt.offsetMin = new Vector2(1f, 1f); irt.offsetMax = new Vector2(-1f, -1f);
                var iimg = inner.AddComponent<UnityEngine.UI.Image>();
                iimg.color = fillCol;
                iimg.raycastTarget = false;
                return rt;
            }

            void SetFixedRect(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 position)
            {
                rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
                rt.sizeDelta = size; rt.anchoredPosition = position;
            }

            UnityEngine.UI.Image MakeBlankIconSlot(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color slotGray)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = aMin; rt.anchorMax = aMax;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.sprite = null; // Intentionally blank gray placeholder until late-stage dedicated icon pass!
                img.color = slotGray;
                img.preserveAspect = false;
                img.raycastTarget = false;
                return img;
            }

            UnityEngine.UI.Text MakeLabel(Transform parent, string name, Vector2 aMin, Vector2 aMax, string text, int fontSize, Color col, TextAnchor align, FontStyle style = FontStyle.Normal)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = aMin; rt.anchorMax = aMax;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                var lbl = go.AddComponent<UnityEngine.UI.Text>();
                lbl.font = uiFont; lbl.fontStyle = style; lbl.text = text;
                lbl.fontSize = Mathf.Max(11, fontSize); lbl.color = col;
                lbl.alignment = align; lbl.raycastTarget = false;
                return lbl;
            }

            UnityEngine.UI.Button MakeFlatBtn(Transform parent, string name, string text, Color bgColor, Color textColor, int fontSize, float flexWeight, Font font)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<RectTransform>();
                var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
                le.flexibleWidth = flexWeight; le.flexibleHeight = 1f;
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.color = bgColor; img.raycastTarget = true;
                var btn = go.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = img;
                var lbl = MakeLabel(go.transform, "Label", Vector2.zero, Vector2.one, text, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Normal);
                lbl.font = font;
                return btn;
            }

            UnityEngine.UI.Image MakeFlatBar(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color fillCol)
            {
                var tGo = new GameObject(name + "_Track");
                tGo.transform.SetParent(parent, false);
                var trt = tGo.AddComponent<RectTransform>();
                trt.anchorMin = aMin; trt.anchorMax = aMax;
                trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                var tImg = tGo.AddComponent<UnityEngine.UI.Image>();
                tImg.color = new Color(0.10f, 0.11f, 0.13f, 1f); tImg.raycastTarget = false;

                var fGo = new GameObject(name + "_Fill");
                fGo.transform.SetParent(tGo.transform, false);
                var frt = fGo.AddComponent<RectTransform>();
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
                frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
                var fImg = fGo.AddComponent<UnityEngine.UI.Image>();
                fImg.type = UnityEngine.UI.Image.Type.Filled;
                fImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                fImg.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
                fImg.fillAmount = 1f; fImg.color = fillCol; fImg.raycastTarget = false;
                return fImg;
            }

            RectTransform MakeScrollList(Transform parent, string name, Vector2 aMin, Vector2 aMax)
            {
                var scrollGo = new GameObject(name);
                scrollGo.transform.SetParent(parent, false);
                var scrollRt = scrollGo.AddComponent<RectTransform>();
                scrollRt.anchorMin = aMin; scrollRt.anchorMax = aMax;
                scrollRt.offsetMin = Vector2.zero; scrollRt.offsetMax = Vector2.zero;
                var scrollRect = scrollGo.AddComponent<UnityEngine.UI.ScrollRect>();
                scrollRect.horizontal = false;
                scrollRect.vertical = true;
                scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
                scrollRect.scrollSensitivity = 28f;

                var vpGo = new GameObject("Viewport");
                vpGo.transform.SetParent(scrollGo.transform, false);
                var vpRt = vpGo.AddComponent<RectTransform>();
                vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
                vpRt.offsetMin = Vector2.zero; vpRt.offsetMax = Vector2.zero;
                var vpImg = vpGo.AddComponent<UnityEngine.UI.Image>();
                vpImg.color = new Color(1f, 1f, 1f, 0.01f);
                vpImg.raycastTarget = true;
                var mask = vpGo.AddComponent<UnityEngine.UI.Mask>();
                mask.showMaskGraphic = false;

                var contentGo = new GameObject("Content");
                contentGo.transform.SetParent(vpGo.transform, false);
                var contentRt = contentGo.AddComponent<RectTransform>();
                contentRt.anchorMin = new Vector2(0f, 1f);
                contentRt.anchorMax = new Vector2(1f, 1f);
                contentRt.pivot = new Vector2(0.5f, 1f);
                contentRt.offsetMin = Vector2.zero; contentRt.offsetMax = Vector2.zero;
                var vl = contentGo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
                vl.spacing = 6f;
                vl.padding = new RectOffset(4, 4, 4, 4);
                vl.childControlWidth = true; vl.childControlHeight = true;
                vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
                var csf = contentGo.AddComponent<UnityEngine.UI.ContentSizeFitter>();
                csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

                scrollRect.viewport = vpRt;
                scrollRect.content = contentRt;
                return contentRt;
            }
        }
    }
}
