using System;
using System.Collections.Generic;
using Chu2uDungeon.Core.Database;
using Chu2uDungeon.PixelWorld.Sandbox;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld
{
    [DefaultExecutionOrder(110)]
    public sealed class PixelStabilityLabHud : MonoBehaviour
    {
        public PixelCameraDirector director;
        public DirectionalShadowSnapper shadow;
        public Font font;
        public CosmicCatPixelMotion[] cats;
        public PixelPolicyNode[] policies;
        public PixelTheaterStageController theaterController;
        public PixelLabDirectory labDirectory;
        public Vector3 characterZoneFocus = new Vector3(0.95f, 0.25f, 0.35f);
        public Vector3 characterCloseupFocus = new Vector3(-1.35f, 0.45f, 1.15f);
        public Vector3 fansZoneFocus = new Vector3(34.8f, 0.25f, 0.1f);
        public Vector3 envZoneFocus = new Vector3(70.8f, 0.25f, 0.0f);
        public Vector3 theaterZoneFocus = new Vector3(-32f, 0.35f, 0.0f);
        public Vector3 freeSandboxFocus = new Vector3(-76f, 0.35f, 0.0f);
        public SandboxWorldController sandboxWorld;
        public SandboxInteractionController sandboxInteraction;
        public PixelLabClickInspector clickInspector;

        static readonly string[] Presets = { "原版高清", "实验A 无对齐", "实验B 相机补偿", "实验C 物体策略", "实验D 主体抽帧", "实验E 完全体" };
        static readonly string[] Descriptions = {
            "原版高清透视 (Baseline)", "实验A 无对齐 · 蠕动对照",
            "实验B 相机吸附与亚像素补偿", "实验C 物体吸附、旋转量化与离散缩放",
            "实验D 12 FPS 离散抽帧", "实验E 完全体 · 4邻内描边+4阶光影"
        };

        readonly List<Action> refresh = new List<Action>();
        readonly List<IPixelChibiRig> chibiRigs = new List<IPixelChibiRig>();
        readonly List<PixelCharacterTurntable> turntables = new List<PixelCharacterTurntable>();
        readonly List<PixelPolicyNode> allPolicies = new List<PixelPolicyNode>();
        readonly List<CosmicCatPixelMotion> allCats = new List<CosmicCatPixelMotion>();
        readonly List<PixelSpringBone> springBones = new List<PixelSpringBone>();
        readonly List<GameObject> labStandardSections = new List<GameObject>();
        readonly List<GameObject> theaterRightSections = new List<GameObject>();
        readonly List<GameObject> desktopZoneNavObjects = new List<GameObject>();
        readonly List<(RectTransform rt, float desktopHeight)> scalableRows = new List<(RectTransform, float)>();
        readonly List<int> pickerFilteredIndices = new List<int>();
        readonly Text[] uniqueExprButtonTexts = new Text[8];

        CanvasScaler canvasScaler;
        RectTransform panel, theaterLeftPanel, canvasRect;
        RectTransform desktopTopBar, mobileTopBar, mobileTopHeaderRow, mobileTopZoneRow;
        RectTransform drawerShell, drawerContent, mobileTheaterTabRow;
        ScrollRect drawerScrollRect;
        RectTransform mobileBottomBar, mobileQuickCharRow, mobileQuickExploreRow, mobileQuickTheaterRow, mobileQuickSandboxRow;
        RectTransform characterPickerOverlay, characterPickerCard, characterPickerContent, characterPickerGroupRow;
        InputField characterPickerSearchInput;
        SandboxDebugUiView sandboxUiView;
        PixelLabEntityPopup entityPopup;
        float nextPopupLiveRefresh;
        Text telemetry, mobileTelemetry, theaterFrameLabel;
        Text desktopHideBtnLabel, mobileDrawerBtnLabel;
        Text theaterCharPickerTriggerLabel, zone1CharFocusTriggerLabel, characterPickerTitleLabel;
        Text zone1MetaInfoLabel, theaterMetaInfoLabel;
        Text mobileZone1CharLabel, mobileTheaterCharLabel, mobileExploreAngleLabel;
        readonly List<string> pickerGroupKeys = new List<string>();
        readonly List<string> pickerGroupLabels = new List<string>();
        readonly List<(string key, Image bg, Text lbl)> pickerGroupChipVisuals = new List<(string, Image, Text)>();
        readonly List<int> siblingScratch = new List<int>();
        readonly List<LabBayRecord> bayScratch = new List<LabBayRecord>();
        readonly List<MonsterDatabaseEntry> monsterScratch = new List<MonsterDatabaseEntry>();
        bool pickerGroupsBuilt;
        string characterPickerGroupFilter = string.Empty;
        string focusedFanEntityId = string.Empty;
        bool buildTheaterSections;
        bool hudVisible = true;
        bool mobileDrawerOpen;
        int mobileTheaterTab; // 0=动作库, 1=表情/挂件/物理
        bool characterPickerOpen;
        bool characterPickerForZone1;
        int characterPickerCategoryFilter = -1; // -1=全部, 0=主播, 1=SP隐藏, 2=粉丝
        int zone1FocusedCharIndex = -1; // -1=全员总览

        PixelLayoutModePreference layoutPreference = PixelLayoutModePreference.Auto;
        PixelResponsiveLayoutMode layoutMode = PixelResponsiveLayoutMode.Desktop;
        int lastLayoutScreenW = -1, lastLayoutScreenH = -1;
        bool lastLayoutHadTouch;

        int preset, fps = 12, zoneIndex, densityIndex = 3, poseOverride = -1, exprOverride = -1, inkPreset, internalMode = 1;
        int catMouthOverride = -1, catWaveOverride = -1;
        bool objects, solid, outerOutline;
        PixelRotationMode rotation;
        PixelScaleMode scale;
        float nextUpdate;

        // Action & Physics Theater state
        int theaterAnimId = 0;
        bool theaterLoop = true;
        int theaterExprOverride = -1;
        int theaterBubbleOverride = -1;
        bool theaterWeapon, theaterShield, theaterItem, theaterSlash;
        SkillCastTargetSide theaterCastSide = SkillCastTargetSide.AllyBuffBlue;
        bool theaterPaused;
        float theaterSpeed = 1f;

        static readonly Color Panel = new Color(.055f, .08f, .12f, .95f);
        static readonly Color Active = new Color(.09f, .44f, .39f);
        static readonly Color Inactive = new Color(.15f, .19f, .23f);

        public int ZoneIndex => zoneIndex;
        public PixelResponsiveLayoutMode LayoutMode => layoutMode;
        public bool IsMobileLayout => PixelResponsiveLayoutDetector.IsMobile(layoutMode);
        public bool IsEntityPopupOpen => entityPopup != null && entityPopup.IsOpen;
        public string InspectedEntityId => entityPopup != null ? entityPopup.BoundEntityId : string.Empty;

        public void SetLayoutModePreference(PixelLayoutModePreference pref)
        {
            layoutPreference = pref;
            UpdateResponsiveLayout(force: true);
        }

        void Awake()
        {
            ParseUrlLayoutPreference();

            var canvas = new GameObject("Native HD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvasRect = (RectTransform)canvas.transform;
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasScaler = canvas.GetComponent<CanvasScaler>();
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1280, 720);
            canvasScaler.matchWidthOrHeight = 1;

            var screen = new GameObject("Presentation camera", typeof(Camera));
            screen.transform.SetParent(transform, false);
            var presentation = screen.GetComponent<Camera>();
            presentation.clearFlags = CameraClearFlags.SolidColor;
            presentation.backgroundColor = Color.black;
            presentation.cullingMask = 0;

            var view = Rect("World viewport", canvasRect);
            view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
            view.offsetMin = view.offsetMax = Vector2.zero;
            director.displayTarget = view.gameObject.AddComponent<RawImage>();
            director.displayTarget.raycastTarget = false;
            var aspect = view.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 16f / 9f;

            if (!EventSystem.current)
            {
                var events = new GameObject("Lab input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }

            // Desktop Top Telemetry Bar (100% original visual look + clickable [收起 H] button on far right)
            desktopTopBar = Rect("Telemetry", canvasRect);
            desktopTopBar.anchorMin = new Vector2(0, 1); desktopTopBar.anchorMax = Vector2.one;
            desktopTopBar.pivot = Vector2.up; desktopTopBar.sizeDelta = new Vector2(0, 30);
            desktopTopBar.gameObject.AddComponent<Image>().color = Panel;
            telemetry = Label(desktopTopBar, "", 15);
            var hideBtnRt = Rect("HideHudBtn", desktopTopBar);
            hideBtnRt.anchorMin = hideBtnRt.anchorMax = hideBtnRt.pivot = new Vector2(1f, 0.5f);
            hideBtnRt.anchoredPosition = new Vector2(-6f, 0f);
            hideBtnRt.sizeDelta = new Vector2(56f, 22f);
            var hideBtnImg = hideBtnRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            hideBtnImg.color = Inactive;
            var hideBtn = hideBtnRt.gameObject.AddComponent<UnityEngine.UI.Button>();
            hideBtn.targetGraphic = hideBtnImg;
            hideBtn.onClick.AddListener(ToggleDesktopHudVisible);
            desktopHideBtnLabel = Label(hideBtnRt, "收起[H]", 10);

            // Scrollable Drawer Shell (Desktop top-right 316px | MobilePortrait bottom 45% sheet | MobileLandscape right 330px sheet)
            BuildDrawerShell();

            // Always-visible Desktop Zone Navigation inside panel (hidden in Mobile where dedicated Top Bar takes over)
            var navTitle = GroupReturn("导航 [V]角 [B]特 [C]粉 [N]景 [T]演 [F]自 [H]隐", trackVisibility: false);
            desktopZoneNavObjects.Add(navTitle);
            var zoneRow = Row(panel, trackVisibility: false);
            desktopZoneNavObjects.Add(zoneRow.gameObject);
            Button(zoneRow, "角色[V]", () => FocusZone(0), () => zoneIndex == 0, fontSize: 10);
            Button(zoneRow, "特写[B]", () => FocusZone(1), () => zoneIndex == 1, fontSize: 10);
            Button(zoneRow, "粉丝[C]", () => FocusZone(2), () => zoneIndex == 2, fontSize: 10);
            Button(zoneRow, "场景[N]", () => FocusZone(3), () => zoneIndex == 3, fontSize: 10);
            Button(zoneRow, "演播[T]", () => FocusZone(4), () => zoneIndex == 4, fontSize: 10);
            Button(zoneRow, "自由[F]", () => FocusZone(5), () => zoneIndex == 5, fontSize: 10);

            // Standard Lab Controls (Zones 0..3)
            buildTheaterSections = false;
            BuildStandardLabSections();

            // Action & Physics Theater Controls (Zone 4)
            buildTheaterSections = true;
            BuildTheaterSections();
            buildTheaterSections = false;

            // Mobile Dedicated Compact Top Nav & Bottom Thumb Bar
            BuildMobileTopBar();
            BuildMobileBottomBar();

            // Scalable Popup Character Picker Modal (shared by Theater & Zone 1 Character Focus)
            BuildCharacterPickerPopup();
            EnsureSandboxUiInitialized();
            EnsureEntityInspectorInitialized();

            if (director != null)
                director.OnResetViewRequested += ResetCurrentZoneCamera;

            DiscoverSceneActors();
            ApplyPreset(5);
            FocusZone(0);
            UpdateResponsiveLayout(force: true);
        }

        void OnDestroy()
        {
            if (director != null)
                director.OnResetViewRequested -= ResetCurrentZoneCamera;
            if (clickInspector != null)
            {
                clickInspector.OnEntityClicked -= HandleLabEntityClicked;
                clickInspector.OnEmptyGroundClicked -= HandleLabEmptyGroundClicked;
            }
        }

        void ParseUrlLayoutPreference()
        {
            string url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url)) return;
            if (url.IndexOf("mobile=1", StringComparison.OrdinalIgnoreCase) >= 0)
                layoutPreference = PixelLayoutModePreference.ForceMobile;
            else if (url.IndexOf("mobile=0", StringComparison.OrdinalIgnoreCase) >= 0)
                layoutPreference = PixelLayoutModePreference.ForceDesktop;
        }

        void BuildDrawerShell()
        {
            drawerShell = Rect("ControlsDrawerShell", canvasRect);
            drawerShell.anchorMin = drawerShell.anchorMax = drawerShell.pivot = Vector2.one;
            drawerShell.anchoredPosition = new Vector2(-8, -34);
            drawerShell.sizeDelta = new Vector2(316, 600);
            drawerShell.gameObject.AddComponent<UnityEngine.UI.Image>().color = Panel;

            drawerScrollRect = drawerShell.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            drawerScrollRect.horizontal = false;
            drawerScrollRect.vertical = true;
            drawerScrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            drawerScrollRect.scrollSensitivity = 28f;

            var vp = Rect("Viewport", drawerShell);
            vp.anchorMin = Vector2.zero;
            vp.anchorMax = Vector2.one;
            vp.offsetMin = Vector2.zero;
            vp.offsetMax = Vector2.zero;
            var vpImg = vp.gameObject.AddComponent<UnityEngine.UI.Image>();
            vpImg.color = Color.white;
            var vpMask = vp.gameObject.AddComponent<UnityEngine.UI.Mask>();
            vpMask.showMaskGraphic = false;

            drawerContent = Rect("DrawerContent", vp);
            drawerContent.anchorMin = new Vector2(0f, 1f);
            drawerContent.anchorMax = new Vector2(1f, 1f);
            drawerContent.pivot = new Vector2(0.5f, 1f);
            drawerContent.anchoredPosition = Vector2.zero;
            drawerContent.sizeDelta = Vector2.zero;
            var contentVlg = drawerContent.gameObject.AddComponent<VerticalLayoutGroup>();
            contentVlg.padding = new RectOffset(0, 0, 0, 0);
            contentVlg.spacing = 2f;
            contentVlg.childControlWidth = true;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childControlHeight = true;
            contentVlg.childForceExpandHeight = false;
            drawerContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Mobile-only Theater Drawer Tabs (merges left 21-anim panel and right expression/physics panel cleanly)
            mobileTheaterTabRow = Rect("MobileTheaterTabs", drawerContent);
            mobileTheaterTabRow.sizeDelta = new Vector2(0f, 34f);
            var tabLe = mobileTheaterTabRow.gameObject.AddComponent<LayoutElement>();
            tabLe.minHeight = 34f;
            tabLe.preferredHeight = 34f;
            var tabHlg = mobileTheaterTabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.padding = new RectOffset(6, 6, 4, 2);
            tabHlg.spacing = 4f;
            tabHlg.childControlWidth = true;
            tabHlg.childForceExpandWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandHeight = true;
            Button(mobileTheaterTabRow, "动作库 (21)", () => SetMobileTheaterTab(0), () => mobileTheaterTab == 0, fontSize: 12);
            Button(mobileTheaterTabRow, "表情 · 挂件 · 物理", () => SetMobileTheaterTab(1), () => mobileTheaterTab == 1, fontSize: 12);
            mobileTheaterTabRow.gameObject.SetActive(false);

            panel = Rect("Controls", drawerContent);
            panel.anchorMin = new Vector2(0f, 1f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(0.5f, 1f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = Vector2.zero;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 4, 5);
            layout.spacing = 2;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;

            drawerScrollRect.viewport = vp;
            drawerScrollRect.content = drawerContent;
        }

        void BuildMobileTopBar()
        {
            mobileTopBar = Rect("MobileTopBar", canvasRect);
            mobileTopBar.anchorMin = new Vector2(0f, 1f);
            mobileTopBar.anchorMax = new Vector2(1f, 1f);
            mobileTopBar.pivot = new Vector2(0.5f, 1f);
            mobileTopBar.anchoredPosition = Vector2.zero;
            mobileTopBar.sizeDelta = new Vector2(0f, 68f);
            mobileTopBar.gameObject.AddComponent<UnityEngine.UI.Image>().color = Panel;

            // Header Row: short telemetry + [归中] + [面板 ▾]
            mobileTopHeaderRow = Rect("MobileHeaderRow", mobileTopBar);
            mobileTopHeaderRow.anchorMin = new Vector2(0f, 1f);
            mobileTopHeaderRow.anchorMax = new Vector2(1f, 1f);
            mobileTopHeaderRow.pivot = new Vector2(0.5f, 1f);
            mobileTopHeaderRow.anchoredPosition = new Vector2(0f, -3f);
            mobileTopHeaderRow.sizeDelta = new Vector2(-10f, 28f);
            var hHlg = mobileTopHeaderRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hHlg.spacing = 4f;
            hHlg.childControlWidth = true;
            hHlg.childForceExpandWidth = false;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandHeight = true;

            var statusBox = Rect("MobileTelemetryBox", mobileTopHeaderRow);
            statusBox.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            mobileTelemetry = Label(statusBox, "53px/m · 12FPS", 12);
            mobileTelemetry.alignment = TextAnchor.MiddleLeft;
            mobileTelemetry.color = new Color(0.86f, 0.94f, 0.90f);

            AddCompactButton(mobileTopHeaderRow, "归中", 48f, ResetCurrentZoneCamera, fontSize: 12);
            mobileDrawerBtnLabel = AddCompactButton(mobileTopHeaderRow, "面板 ▼", 68f, ToggleMobileDrawer, fontSize: 12);
            var drawerBtnImg = mobileDrawerBtnLabel.transform.parent.GetComponent<UnityEngine.UI.Image>();
            refresh.Add(() =>
            {
                bool active = zoneIndex == 5
                    ? (sandboxUiView != null && sandboxUiView.IsSpawnDrawerOpen)
                    : mobileDrawerOpen;
                drawerBtnImg.color = active ? Active : Inactive;
                mobileDrawerBtnLabel.text = zoneIndex == 5
                    ? (active ? "生成 ▲" : "生成 ▼")
                    : (active ? "收起 ▲" : "面板 ▼");
            });

            // Zone Tab Row: 6 touch-friendly zone pills
            mobileTopZoneRow = Rect("MobileZoneTabs", mobileTopBar);
            mobileTopZoneRow.anchorMin = new Vector2(0f, 0f);
            mobileTopZoneRow.anchorMax = new Vector2(1f, 0f);
            mobileTopZoneRow.pivot = new Vector2(0.5f, 0f);
            mobileTopZoneRow.anchoredPosition = new Vector2(0f, 4f);
            mobileTopZoneRow.sizeDelta = new Vector2(-10f, 30f);
            var zHlg = mobileTopZoneRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            zHlg.spacing = 3f;
            zHlg.childControlWidth = true;
            zHlg.childForceExpandWidth = true;
            zHlg.childControlHeight = true;
            zHlg.childForceExpandHeight = true;

            Button(mobileTopZoneRow, "角色", () => FocusZone(0), () => zoneIndex == 0, fontSize: 12);
            Button(mobileTopZoneRow, "特写", () => FocusZone(1), () => zoneIndex == 1, fontSize: 12);
            Button(mobileTopZoneRow, "粉丝", () => FocusZone(2), () => zoneIndex == 2, fontSize: 12);
            Button(mobileTopZoneRow, "场景", () => FocusZone(3), () => zoneIndex == 3, fontSize: 12);
            Button(mobileTopZoneRow, "演播", () => FocusZone(4), () => zoneIndex == 4, fontSize: 12);
            Button(mobileTopZoneRow, "自由", () => FocusZone(5), () => zoneIndex == 5, fontSize: 12);

            mobileTopBar.gameObject.SetActive(false);
        }

        void BuildMobileBottomBar()
        {
            mobileBottomBar = Rect("MobileBottomBar", canvasRect);
            mobileBottomBar.anchorMin = new Vector2(0f, 0f);
            mobileBottomBar.anchorMax = new Vector2(1f, 0f);
            mobileBottomBar.pivot = new Vector2(0.5f, 0f);
            mobileBottomBar.anchoredPosition = new Vector2(0f, 6f);
            mobileBottomBar.sizeDelta = new Vector2(-12f, 44f);
            mobileBottomBar.gameObject.AddComponent<UnityEngine.UI.Image>().color = Panel;

            // Zone 0 / 1: Character quick browse + rotate
            mobileQuickCharRow = CreateBottomQuickRow("QuickCharRow");
            AddCompactButton(mobileQuickCharRow, "<", 34f, () => CycleZone1CharacterFocus(-1), fontSize: 15);
            mobileZone1CharLabel = AddFlexButton(mobileQuickCharRow, "聚焦: 全员总览  ▼", () => OpenCharacterPicker(forZone1: true),
                () => characterPickerOpen && characterPickerForZone1, fontSize: 12);
            AddCompactButton(mobileQuickCharRow, ">", 34f, () => CycleZone1CharacterFocus(1), fontSize: 15);
            AddCompactButton(mobileQuickCharRow, "左转", 42f, () => director?.Turn(-1), fontSize: 11);
            AddCompactButton(mobileQuickCharRow, "右转", 42f, () => director?.Turn(1), fontSize: 11);

            // Zone 2 / 3: Fans / Env quick rotate + angle + pixel density
            mobileQuickExploreRow = CreateBottomQuickRow("QuickExploreRow");
            AddFlexButton(mobileQuickExploreRow, "左转", () => director?.Turn(-1), fontSize: 12);
            AddFlexButton(mobileQuickExploreRow, "右转", () => director?.Turn(1), fontSize: 12);
            mobileExploreAngleLabel = AddFlexButton(mobileQuickExploreRow, "探索34°", CycleCameraAnglePreset, fontSize: 12);
            AddCompactButton(mobileQuickExploreRow, "53/HD", 58f, () =>
            {
                preset = -1;
                ApplyDensity(densityIndex == 4 ? 3 : 4);
                Apply();
            }, fontSize: 11);

            // Zone 4: Theater quick character + anim drawer + expr drawer + weapon + rotate
            mobileQuickTheaterRow = CreateBottomQuickRow("QuickTheaterRow");
            mobileTheaterCharLabel = AddFlexButton(mobileQuickTheaterRow, "羽啾 ▼", () => OpenCharacterPicker(forZone1: false),
                () => characterPickerOpen && !characterPickerForZone1, fontSize: 12);
            AddCompactButton(mobileQuickTheaterRow, "动作", 44f, () => OpenMobileTheaterDrawerTab(0), fontSize: 12);
            AddCompactButton(mobileQuickTheaterRow, "表情", 44f, () => OpenMobileTheaterDrawerTab(1), fontSize: 12);
            var wepLbl = AddCompactButton(mobileQuickTheaterRow, "武器", 42f, () => TheaterSetProps(!theaterWeapon, theaterShield, theaterItem, theaterSlash), fontSize: 12);
            var wepImg = wepLbl.transform.parent.GetComponent<UnityEngine.UI.Image>();
            refresh.Add(() => wepImg.color = theaterWeapon ? Active : Inactive);
            AddCompactButton(mobileQuickTheaterRow, "左转", 38f, () => director?.Turn(-1), fontSize: 11);
            AddCompactButton(mobileQuickTheaterRow, "右转", 38f, () => director?.Turn(1), fontSize: 11);

            // Zone 5: Free Sandbox quick spawn + rotate + delete + save + camera rotate
            mobileQuickSandboxRow = CreateBottomQuickRow("QuickSandboxRow");
            var spLbl = AddFlexButton(mobileQuickSandboxRow, "+ 生成", () => sandboxUiView?.ToggleSpawnDrawer(),
                () => sandboxUiView != null && sandboxUiView.IsSpawnDrawerOpen, fontSize: 12);
            AddCompactButton(mobileQuickSandboxRow, "转角", 48f, () =>
            {
                if (sandboxUiView != null && sandboxUiView.HasSelectedAgent)
                    sandboxUiView.RotateSelectedAgent(1);
                else
                    director?.Turn(1);
            }, fontSize: 12);
            var delLbl = AddCompactButton(mobileQuickSandboxRow, "删除", 44f, () => sandboxUiView?.DeleteSelectedAgent(), fontSize: 12);
            var delImg = delLbl.transform.parent.GetComponent<UnityEngine.UI.Image>();
            refresh.Add(() => delImg.color = (sandboxUiView != null && sandboxUiView.HasSelectedAgent)
                ? new Color(0.55f, 0.18f, 0.20f) : Inactive);
            AddCompactButton(mobileQuickSandboxRow, "存读", 44f, () => sandboxUiView?.OpenSaveModal(), fontSize: 12);
            AddCompactButton(mobileQuickSandboxRow, "左转", 38f, () => director?.Turn(-1), fontSize: 11);
            AddCompactButton(mobileQuickSandboxRow, "右转", 38f, () => director?.Turn(1), fontSize: 11);

            mobileBottomBar.gameObject.SetActive(false);
        }

        RectTransform CreateBottomQuickRow(string name)
        {
            var r = Rect(name, mobileBottomBar);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(5f, 4f);
            r.offsetMax = new Vector2(-5f, -4f);
            var hlg = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;
            r.gameObject.SetActive(false);
            return r;
        }

        void CycleCameraAnglePreset()
        {
            if (director == null) return;
            preset = -1;
            int next = ((int)director.angle + 1) % 4;
            director.angle = (PixelCameraAnglePreset)next;
            Apply();
        }

        void ToggleDesktopHudVisible()
        {
            hudVisible = !hudVisible;
            SyncPanelVisibility();
            if (desktopHideBtnLabel != null)
                desktopHideBtnLabel.text = hudVisible ? "收起[H]" : "展开[H]";
            if (!hudVisible)
            {
                CloseCharacterPicker();
                entityPopup?.Close(notify: true);
            }
        }

        void ToggleMobileDrawer()
        {
            if (zoneIndex == 5)
            {
                sandboxUiView?.ToggleSpawnDrawer();
                RefreshUi();
                return;
            }
            mobileDrawerOpen = !mobileDrawerOpen;
            SyncPanelVisibility();
            UpdateResponsiveLayout(force: true);
            RefreshUi();
        }

        void OpenMobileTheaterDrawerTab(int tab)
        {
            if (mobileDrawerOpen && mobileTheaterTab == tab)
            {
                mobileDrawerOpen = false;
            }
            else
            {
                mobileTheaterTab = tab;
                mobileDrawerOpen = true;
            }
            SyncPanelVisibility();
            UpdateResponsiveLayout(force: true);
            RefreshUi();
        }

        void SetMobileTheaterTab(int tab)
        {
            mobileTheaterTab = tab;
            SyncPanelVisibility();
            if (drawerScrollRect != null)
                drawerScrollRect.verticalNormalizedPosition = 1f;
            RefreshUi();
        }

        public void ResetCurrentZoneCamera()
        {
            if (director == null) return;
            director.ResetOrbit();
            director.ResetTouchGestures();
            if ((zoneIndex == 0 || zoneIndex == 1) && zone1FocusedCharIndex >= 0 &&
                theaterController != null && zone1FocusedCharIndex < theaterController.CharacterCount)
            {
                var entry = theaterController.GetCharacterEntry(zone1FocusedCharIndex);
                director.focus = entry.hasZone1Focus ? entry.zone1FocusPosition : characterZoneFocus;
                director.angle = zoneIndex == 1 ? PixelCameraAnglePreset.BattleCloseup : PixelCameraAnglePreset.ExploreOblique;
                director.SetZoom(zoneIndex == 1 ? PixelGrid.BattleZoom : 1.15f, instant: true);
                return;
            }

            if (zoneIndex == 1)
            {
                director.focus = characterCloseupFocus;
                director.angle = PixelCameraAnglePreset.BattleCloseup;
                director.SetZoom(PixelGrid.BattleZoom, instant: true);
            }
            else if (zoneIndex == 4)
            {
                director.focus = theaterZoneFocus;
                director.angle = PixelCameraAnglePreset.BattleCloseup;
                director.SetZoom(PixelGrid.BattleZoom, instant: true);
            }
            else if (zoneIndex == 5)
            {
                director.focus = freeSandboxFocus;
                director.angle = PixelCameraAnglePreset.ExploreOblique;
                director.SetZoom(1f, instant: true);
            }
            else
            {
                director.focus = zoneIndex == 0 ? characterZoneFocus : (zoneIndex == 2 ? fansZoneFocus : envZoneFocus);
                director.angle = PixelCameraAnglePreset.ExploreOblique;
                director.SetZoom(1f, instant: true);
            }
        }

        void EnsureSandboxUiInitialized()
        {
            if (sandboxWorld == null)
                sandboxWorld = FindFirstObjectByType<SandboxWorldController>(FindObjectsInactive.Include);
            if (sandboxInteraction == null)
                sandboxInteraction = FindFirstObjectByType<SandboxInteractionController>(FindObjectsInactive.Include);
            if (sandboxWorld != null && sandboxUiView == null && canvasRect != null)
            {
                sandboxWorld.director = sandboxWorld.director != null ? sandboxWorld.director : director;
                if (sandboxInteraction != null)
                {
                    sandboxInteraction.worldController = sandboxWorld;
                    sandboxInteraction.director = director;
                }
                sandboxUiView = new SandboxDebugUiView(canvasRect, font, sandboxWorld);
            }
        }

        void EnsureEntityInspectorInitialized()
        {
            if (labDirectory == null)
                labDirectory = FindFirstObjectByType<PixelLabDirectory>(FindObjectsInactive.Include);
            if (clickInspector == null)
                clickInspector = GetComponent<PixelLabClickInspector>() ?? gameObject.AddComponent<PixelLabClickInspector>();

            clickInspector.director = director;
            clickInspector.labDirectory = labDirectory;
            clickInspector.OnEntityClicked -= HandleLabEntityClicked;
            clickInspector.OnEntityClicked += HandleLabEntityClicked;
            clickInspector.OnEmptyGroundClicked -= HandleLabEmptyGroundClicked;
            clickInspector.OnEmptyGroundClicked += HandleLabEmptyGroundClicked;

            if (entityPopup == null && canvasRect != null)
            {
                entityPopup = new PixelLabEntityPopup(canvasRect, font, new PixelLabEntityPopup.Callbacks
                {
                    OnSendCharacterToTheater = SendEntityToTheaterById,
                    OnFocusBayEntity = id =>
                    {
                        FocusBayByEntityId(id);
                        InspectEntityById(id);
                    },
                    OnFocusCloseupEntity = FocusCloseupByEntityId,
                    OnJumpToAffiliatedFans = JumpPersonaToFanBay,
                    OnJumpToAffiliatedStreamer = JumpPersonaToStreamerBay,
                    OnSpawnInSandbox = SpawnEntityInSandboxById,
                    OnClosed = () => clickInspector?.SetHighlightedEntity(null)
                });
            }
        }

        void HandleLabEntityClicked(PixelLabClickableEntity clickable)
        {
            if (clickable == null) return;
            EnsureEntityInspectorInitialized();
            entityPopup?.Show(clickable, labDirectory);
            if (clickable.zoneKind == LabZoneKind.Characters && theaterController != null)
            {
                int idx = theaterController.FindIndexByEntityId(clickable.entityId);
                if (idx >= 0)
                {
                    zone1FocusedCharIndex = idx;
                    focusedFanEntityId = string.Empty;
                    UpdateCharacterTriggerLabels();
                }
            }
            else if (clickable.zoneKind == LabZoneKind.FansAndMonsters)
            {
                focusedFanEntityId = clickable.entityId;
                zone1FocusedCharIndex = -1;
                UpdateCharacterTriggerLabels();
            }
            RefreshUi();
        }

        void HandleLabEmptyGroundClicked()
        {
            entityPopup?.Close(notify: true);
        }

        public bool InspectEntityById(string entityId, bool preferCarousel = false)
        {
            EnsureEntityInspectorInitialized();
            if (labDirectory == null || string.IsNullOrWhiteSpace(entityId))
                return false;

            PixelLabClickableEntity best = null;
            var list = labDirectory.clickableEntities;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c == null || !string.Equals(c.entityId, entityId, StringComparison.Ordinal))
                    continue;
                if (best == null)
                    best = c;
                if (preferCarousel && c.mascotCarousel != null && c.mascotCarousel.IsCarousel)
                {
                    best = c;
                    break;
                }
                if (!preferCarousel && !c.isRawBaseline && (c.mascotCarousel == null || !c.mascotCarousel.IsCarousel))
                {
                    best = c;
                    break;
                }
            }

            if (best == null) return false;
            clickInspector?.SetHighlightedEntity(best);
            HandleLabEntityClicked(best);
            return true;
        }

        public void CloseEntityPopup()
        {
            entityPopup?.Close(notify: true);
        }

        void SendEntityToTheaterById(string entityId)
        {
            if (theaterController == null || string.IsNullOrWhiteSpace(entityId)) return;
            int idx = theaterController.FindIndexByEntityId(entityId);
            if (idx >= 0)
                EnterTheater(idx);
        }

        void FocusCloseupByEntityId(string entityId)
        {
            if (labDirectory == null || director == null || string.IsNullOrWhiteSpace(entityId))
                return;
            if (!labDirectory.TryGetBay(entityId, out var bay))
                return;

            director.ResetOrbit();
            director.focus = bay.closeupPosition;
            director.angle = PixelCameraAnglePreset.BattleCloseup;
            director.SetZoom(PixelGrid.BattleZoom, instant: true);
        }

        void JumpPersonaToStreamerBay(string personaId)
        {
            if (string.IsNullOrWhiteSpace(personaId))
            {
                FocusZone(0);
                return;
            }
            var db = labDirectory != null ? labDirectory.masterDatabase : theaterController?.masterDatabase;
            if (db != null)
            {
                var chars = new List<CharacterDatabaseEntry>();
                db.GetCharactersByPersona(personaId, chars);
                if (chars.Count > 0 && FocusBayByEntityId(chars[0].entityId))
                    return;
            }
            FocusZone(0);
        }

        void SpawnEntityInSandboxById(string entityId)
        {
            if (string.IsNullOrWhiteSpace(entityId)) return;
            FocusZone(5);
            EnsureSandboxUiInitialized();
            if (sandboxWorld != null)
            {
                var agent = sandboxWorld.SpawnActorNearFocus(entityId, selectAfterSpawn: true);
                if (agent != null)
                    sandboxWorld.FocusCameraOnAgent(agent);
            }
        }

        void BuildStandardLabSections()
        {
            Group("角色 / 粉丝展位聚焦（ID字典定位 + 横扩网格）");
            var focusRow = Row(panel, height: 22);
            focusRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            AddCompactButton(focusRow, "<", 26f, () => CycleZone1CharacterFocus(-1));
            zone1CharFocusTriggerLabel = AddFlexButton(focusRow, "聚焦: 全员总览  ▼", () => OpenCharacterPicker(forZone1: true),
                () => characterPickerOpen && characterPickerForZone1, fontSize: 11);
            AddCompactButton(focusRow, ">", 26f, () => CycleZone1CharacterFocus(1));

            zone1MetaInfoLabel = Label(Row(panel, height: 16), "总览 · 按企划/期数横向分列 (每列上限16)", 9);
            zone1MetaInfoLabel.color = new Color(0.64f, 0.90f, 0.82f);
            zone1MetaInfoLabel.alignment = TextAnchor.MiddleLeft;

            var linkRow = Row(panel, height: 20);
            Button(linkRow, "送演播台", SendFocusedCharacterToTheater, fontSize: 10);
            Button(linkRow, "同人衣装", CycleFocusedSiblingCostume, fontSize: 10);
            Button(linkRow, "关联粉丝", JumpToAffiliatedFanBay, fontSize: 10);
            Button(linkRow, "悬浮标牌", ToggleFloorPlaques, () => labDirectory == null || labDirectory.PlaquesVisible, fontSize: 10);

            Group("实验预设");
            for (int row = 0; row < 3; row++)
            {
                var line = Row(panel);
                for (int col = 0; col < 2; col++)
                {
                    int i = row * 2 + col;
                    Button(line, (i + 1) + " " + Presets[i], () => ApplyPreset(i), () => preset == i);
                }
            }

            Group("画布像素密度 (px/m) 与视角");
            Choices(new[] { "32 (640)", "40 (800)", "48 (960)", "53 (定档)", "HD" }, ApplyDensity, () => densityIndex);
            var projAngle = Row(panel);
            Button(projAngle, "正交", () => { preset = -1; director.projection = PixelProjectionMode.Orthographic; Apply(); }, () => director.projection == PixelProjectionMode.Orthographic);
            Button(projAngle, "透视", () => { preset = -1; director.projection = PixelProjectionMode.Perspective; Apply(); }, () => director.projection == PixelProjectionMode.Perspective);
            Button(projAngle, "Q 左转", () => director.Turn(-1));
            Button(projAngle, "E 右转", () => director.Turn(1));
            var angleRow = Row(panel);
            string[] views = { "探索34°", "特写26°", "等距35°", "正斜45°" };
            for (int n = 0; n < views.Length; n++)
            {
                var viewAngle = (PixelCameraAnglePreset)n;
                Button(angleRow, views[n], () => { preset = -1; director.angle = viewAngle; Apply(); }, () => director.angle == viewAngle);
            }
            Choices(new[] { "Sharp 亚像素", "Point 亚像素", "纯 Point" }, i => director.upscale = (PixelUpscaleMode)i, () => (int)director.upscale);

            Group("像素对齐与离散动画（[F7] 切表情）");
            var align = Row(panel);
            Toggle(align, "相机吸附", () => director.enableCameraSnap, v => director.enableCameraSnap = v);
            Toggle(align, "亚像素补偿", () => director.enableSubpixelCompensation, v => director.enableSubpixelCompensation = v);
            Toggle(align, "物体吸附", () => objects, v => objects = v);
            int[] rates = { 60, 15, 12, 10, 8 };
            Choices(new[] { "60", "15", "12", "10", "8 FPS" }, i => fps = rates[i], () => Array.IndexOf(rates, fps));
            var rotScale = Row(panel);
            Button(rotScale, "16向量化", () => { preset = -1; rotation = rotation == PixelRotationMode.Quantized16Dir ? PixelRotationMode.Continuous : PixelRotationMode.Quantized16Dir; Apply(); }, () => rotation == PixelRotationMode.Quantized16Dir);
            Button(rotScale, "猫实心", () => { preset = -1; solid = !solid; Apply(); }, () => solid);
            Toggle(rotScale, "自动慢移 [P]", () => director.autoPan, v => director.autoPan = v);

            Choices(new[] { "各自", "站立", "走步", "欢呼", "战姿" }, i => { poseOverride = i - 1; ApplyCharacterOverrides(); }, () => poseOverride + 1);
            var expA = Row(panel); var expB = Row(panel);
            string[] expLabels = { "原设", "眨眼", "开心", "战斗", "惊讶", "受伤", "困倦", "得意" };
            for (int n = 0; n < expLabels.Length; n++)
            {
                int idx = n;
                Button(n < 4 ? expA : expB, expLabels[n], () => { exprOverride = idx; ApplyCharacterOverrides(); }, () => exprOverride == idx);
            }
            Choices(new[] { "猫各自", "^ 倒V", "— 一字", "w 猫嘴", "o 电波" }, i => { catMouthOverride = i - 1; ApplyCatOverrides(); }, () => catMouthOverride + 1);
            Choices(new[] { "电波各自", "全员发电波", "关闭电波" }, i => { catWaveOverride = i == 0 ? -1 : (i == 1 ? 1 : 0); ApplyCatOverrides(); }, () => catWaveOverride < 0 ? 0 : (catWaveOverride == 1 ? 1 : 2));

            Group("统一屏幕描边（外轮廓 + 内折线）");
            Choices(new[] { "内描边4邻 (无变胖)", "外扩8邻 (旧版对照)" }, i => { outerOutline = i == 1; ApplyOutlineTuning(); }, () => outerOutline ? 1 : 0);
            Choices(new[] { "内线关", "柔和内线", "清晰内线", "强漫画" }, i => { internalMode = i; ApplyOutlineTuning(); }, () => internalMode);
            Choices(new[] { "轮廓关", "仅深度", "深度+折角" }, i => director.outline = (PixelOutlineMode)i, () => (int)director.outline);
            Choices(new[] { "深墨(推荐)", "柔墨", "极深黑墨" }, i => { inkPreset = i; ApplyOutlineTuning(); }, () => inkPreset);
            var toonRow = Row(panel);
            Button(toonRow, "Toon关", () => { preset = -1; director.shadowSteps = director.rampSteps = 0; Apply(); }, () => director.rampSteps == 0);
            Button(toonRow, "3阶", () => { preset = -1; director.shadowSteps = director.rampSteps = 3; Apply(); }, () => director.rampSteps == 3);
            Button(toonRow, "4阶", () => { preset = -1; director.shadowSteps = director.rampSteps = 4; Apply(); }, () => director.rampSteps == 4);
            Toggle(toonRow, "阴影吸附", () => shadow.snap, v => shadow.snap = v);
        }

        void BuildTheaterSections()
        {
            // Left Drawer: Character + Loop/OneShot + 20 Universal Animations
            theaterLeftPanel = Rect("TheaterControlsLeft", canvasRect);
            theaterLeftPanel.anchorMin = theaterLeftPanel.anchorMax = theaterLeftPanel.pivot = new Vector2(0, 1);
            theaterLeftPanel.anchoredPosition = new Vector2(8, -34);
            theaterLeftPanel.sizeDelta = new Vector2(236, 0);
            theaterLeftPanel.gameObject.AddComponent<Image>().color = Panel;
            var leftLayout = theaterLeftPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            leftLayout.padding = new RectOffset(6, 6, 4, 5);
            leftLayout.spacing = 2;
            leftLayout.childControlWidth = true;
            leftLayout.childForceExpandWidth = true;
            leftLayout.childControlHeight = false;
            leftLayout.childForceExpandHeight = false;
            theaterLeftPanel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Group("角色选择与播放模式 ([Tab] 选人)", theaterLeftPanel, trackVisibility: false);
            var charRow = Row(theaterLeftPanel, trackVisibility: false, height: 24);
            charRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            AddCompactButton(charRow, "<", 26f, () => TheaterCycleCharacter(-1));
            theaterCharPickerTriggerLabel = AddFlexButton(charRow, "当前: 羽啾  ▼", () => OpenCharacterPicker(forZone1: false),
                () => characterPickerOpen && !characterPickerForZone1, fontSize: 11);
            AddCompactButton(charRow, ">", 26f, () => TheaterCycleCharacter(1));

            theaterMetaInfoLabel = Label(Row(theaterLeftPanel, trackVisibility: false, height: 15), "ID: -", 9);
            theaterMetaInfoLabel.color = new Color(0.64f, 0.90f, 0.82f);
            theaterMetaInfoLabel.alignment = TextAnchor.MiddleLeft;

            var theaterLinkRow = Row(theaterLeftPanel, trackVisibility: false, height: 20);
            Button(theaterLinkRow, "同人衣装", CycleTheaterSiblingCostume, fontSize: 10);
            Button(theaterLinkRow, "回原展位", JumpTheaterActorToZone1Bay, fontSize: 10);
            Button(theaterLinkRow, "关联粉丝", JumpTheaterActorToFanBay, fontSize: 10);

            var loopRow = Row(theaterLeftPanel, trackVisibility: false);
            Button(loopRow, "循环 Loop", () => TheaterSetLoop(true), () => theaterLoop);
            Button(loopRow, "单次 OneShot", () => TheaterSetLoop(false), () => !theaterLoop);

            Group("21 套通用动作库 (12 FPS)", theaterLeftPanel, trackVisibility: false);
            int animCount = PixelTheaterCatalog.AnimNames.Length;
            for (int r = 0; r < (animCount + 1) / 2; r++)
            {
                var row = Row(theaterLeftPanel, trackVisibility: false, height: 20);
                for (int c = 0; c < 2; c++)
                {
                    int id = r * 2 + c;
                    if (id >= animCount) break;
                    Button(row, PixelTheaterCatalog.AnimNames[id], () => TheaterPlayAnim(id, theaterLoop),
                        () => theaterAnimId == id, fontSize: 10);
                }
            }

            // Right Panel Theater Sections
            Group("演播视角与像素基准", panel);
            var tRenderRow = Row(panel, height: 20);
            Button(tRenderRow, "53定档", () => { ApplyDensity(3); Apply(); }, () => densityIndex == 3, fontSize: 10);
            Button(tRenderRow, "HD", () => { ApplyDensity(4); Apply(); }, () => densityIndex == 4, fontSize: 10);
            Button(tRenderRow, "特写26°", () => { director.angle = PixelCameraAnglePreset.BattleCloseup; director.SetZoom(PixelGrid.BattleZoom, true); Apply(); },
                () => director.angle == PixelCameraAnglePreset.BattleCloseup, fontSize: 10);
            Button(tRenderRow, "探索34°", () => { director.angle = PixelCameraAnglePreset.ExploreOblique; director.SetZoom(1f, true); Apply(); },
                () => director.angle == PixelCameraAnglePreset.ExploreOblique, fontSize: 10);
            Button(tRenderRow, "Q转", () => director.Turn(-1), fontSize: 10);
            Button(tRenderRow, "E转", () => director.Turn(1), fontSize: 10);

            Group("双图表情 (通用 0..15 / 角色特化 16..23)", panel);
            var exprAutoRow = Row(panel, height: 20);
            Button(exprAutoRow, "表情自动 (跟随动作)", () => TheaterSetExpr(-1), () => theaterExprOverride < 0, fontSize: 10);
            for (int row = 0; row < 4; row++)
            {
                var er = Row(panel, height: 20);
                for (int col = 0; col < 4; col++)
                {
                    int idx = row * 4 + col;
                    Button(er, PixelTheaterCatalog.CommonExpressionNames[idx], () => TheaterSetExpr(idx),
                        () => theaterExprOverride == idx, fontSize: 10);
                }
            }
            for (int row = 0; row < 2; row++)
            {
                var ur = Row(panel, height: 20);
                for (int col = 0; col < 4; col++)
                {
                    int uIdx = row * 4 + col;
                    int slot = 16 + uIdx;
                    uniqueExprButtonTexts[uIdx] = Button(ur, $"{slot} 特化", () => TheaterSetExpr(slot),
                        () => theaterExprOverride == slot, fontSize: 10);
                }
            }

            Group("头顶情绪泡泡 (12 FPS 独立图集)", panel);
            for (int row = 0; row < 2; row++)
            {
                var br = Row(panel, height: 20);
                for (int col = 0; col < 5; col++)
                {
                    int i = row * 5 + col;
                    int bVal = i - 1; // -1=自动, 0=关, 1..8=BubbleType
                    Button(br, PixelTheaterCatalog.BubbleNames[i], () => TheaterSetBubble(bVal),
                        () => theaterBubbleOverride == bVal, fontSize: 10);
                }
            }

            Group("通用 Socket 挂件、刀光与施法语义", panel);
            var propRow = Row(panel, height: 20);
            Button(propRow, "武器(右)", () => TheaterSetProps(!theaterWeapon, theaterShield, theaterItem, theaterSlash), () => theaterWeapon, fontSize: 10);
            Button(propRow, "力场护盾", () => TheaterSetProps(theaterWeapon, !theaterShield, theaterItem, theaterSlash), () => theaterShield, fontSize: 10);
            Button(propRow, "头顶道具", () => TheaterSetProps(theaterWeapon, theaterShield, !theaterItem, theaterSlash), () => theaterItem, fontSize: 10);
            Button(propRow, "刀光常亮", () => TheaterSetProps(theaterWeapon, theaterShield, theaterItem, !theaterSlash), () => theaterSlash, fontSize: 10);
            var castRow = Row(panel, height: 20);
            Button(castRow, "施法:己方蓝(Buff)", () => TheaterSetCastSide(SkillCastTargetSide.AllyBuffBlue), () => theaterCastSide == SkillCastTargetSide.AllyBuffBlue, fontSize: 10);
            Button(castRow, "施法:敌方红(攻击)", () => TheaterSetCastSide(SkillCastTargetSide.EnemyAttackRed), () => theaterCastSide == SkillCastTargetSide.EnemyAttackRed, fontSize: 10);

            Group("PixelSpringBone 物理测试与叠加演出轨", panel);
            var trackRowA = Row(panel, height: 20);
            Button(trackRowA, "原地", () => TheaterSetTrack(TheaterPhysicsTrackMode.Stationary),
                () => theaterController != null && theaterController.TrackMode == TheaterPhysicsTrackMode.Stationary, fontSize: 10);
            Button(trackRowA, "急停冲刺", () => TheaterSetTrack(TheaterPhysicsTrackMode.ShuttleSprintStop),
                () => theaterController != null && theaterController.TrackMode == TheaterPhysicsTrackMode.ShuttleSprintStop, fontSize: 10);
            Button(trackRowA, "连续蹦跳", () => TheaterSetTrack(TheaterPhysicsTrackMode.ContinuousHop),
                () => theaterController != null && theaterController.TrackMode == TheaterPhysicsTrackMode.ContinuousHop, fontSize: 10);
            var trackRowB = Row(panel, height: 20);
            Button(trackRowB, "受击击退", () => TheaterSetTrack(TheaterPhysicsTrackMode.KnockbackImpulse),
                () => theaterController != null && theaterController.TrackMode == TheaterPhysicsTrackMode.KnockbackImpulse, fontSize: 10);
            Button(trackRowB, "16向急转", () => TheaterSetTrack(TheaterPhysicsTrackMode.Spin16Dir),
                () => theaterController != null && theaterController.TrackMode == TheaterPhysicsTrackMode.Spin16Dir, fontSize: 10);
            Button(trackRowB, "朋友的酒 120", () => TheaterSetTrack(TheaterPhysicsTrackMode.FriendsWineBounce),
                () => theaterController != null && theaterController.TrackMode == TheaterPhysicsTrackMode.FriendsWineBounce, fontSize: 10);

            Group("12 FPS 慢放与逐帧单步调试", panel);
            var speedRow = Row(panel, height: 20);
            Button(speedRow, "1.0x", () => TheaterSetSpeed(1.0f), () => Mathf.Approximately(theaterSpeed, 1.0f), fontSize: 10);
            Button(speedRow, "0.5x", () => TheaterSetSpeed(0.5f), () => Mathf.Approximately(theaterSpeed, 0.5f), fontSize: 10);
            Button(speedRow, "0.25x", () => TheaterSetSpeed(0.25f), () => Mathf.Approximately(theaterSpeed, 0.25f), fontSize: 10);
            Button(speedRow, "暂停/播", () => TheaterSetPaused(!theaterPaused), () => theaterPaused, fontSize: 10);
            var stepRow = Row(panel, height: 20);
            Button(stepRow, "< 上一帧", () => TheaterStepFrame(-1), fontSize: 10);
            Button(stepRow, "下一帧 >", () => TheaterStepFrame(1), fontSize: 10);
            theaterFrameLabel = Label(Row(panel, height: 18), "帧 00/01", 11);
            theaterFrameLabel.color = new Color(.84f, .95f, .86f);
        }

        public bool IsCharacterPickerOpen => characterPickerOpen;

        public void OpenCharacterPicker(bool forZone1)
        {
            if (characterPickerOverlay == null) return;
            if (characterPickerOpen && characterPickerForZone1 == forZone1)
            {
                CloseCharacterPicker();
                return;
            }
            characterPickerForZone1 = forZone1;
            if (!forZone1 && characterPickerCategoryFilter == 2)
                characterPickerCategoryFilter = -1;
            characterPickerOpen = true;
            entityPopup?.Close(notify: true);
            characterPickerOverlay.gameObject.SetActive(true);
            characterPickerOverlay.SetAsLastSibling();
            EnsurePickerGroupChips();
            RebuildCharacterPickerList();
            RefreshUi();
        }

        public void CloseCharacterPicker()
        {
            characterPickerOpen = false;
            if (characterPickerOverlay != null)
                characterPickerOverlay.gameObject.SetActive(false);
            RefreshUi();
        }

        public void SetCharacterPickerCategory(int categoryFilter)
        {
            characterPickerCategoryFilter = categoryFilter;
            RebuildCharacterPickerList();
            RefreshUi();
        }

        public void SetCharacterPickerProjectGroup(string groupKey)
        {
            characterPickerGroupFilter = groupKey ?? string.Empty;
            RebuildCharacterPickerList();
            RefreshUi();
        }

        public void ToggleFloorPlaques()
        {
            if (labDirectory == null)
                labDirectory = FindFirstObjectByType<PixelLabDirectory>(FindObjectsInactive.Include);
            if (labDirectory != null)
                labDirectory.SetPlaquesVisible(!labDirectory.PlaquesVisible);
            RefreshUi();
        }

        public void SendFocusedCharacterToTheater()
        {
            if (theaterController == null || theaterController.CharacterCount == 0) return;
            int targetIdx = zone1FocusedCharIndex >= 0 && zone1FocusedCharIndex < theaterController.CharacterCount
                ? zone1FocusedCharIndex
                : theaterController.ActiveCharacterIndex;
            EnterTheater(targetIdx);
        }

        public void CycleFocusedSiblingCostume()
        {
            if (theaterController == null || zone1FocusedCharIndex < 0) return;
            theaterController.GetSiblingCostumeIndices(zone1FocusedCharIndex, siblingScratch);
            if (siblingScratch.Count <= 1) return;
            int pos = siblingScratch.IndexOf(zone1FocusedCharIndex);
            int nextIdx = siblingScratch[(pos + 1) % siblingScratch.Count];
            FocusZone1Character(nextIdx);
        }

        public void CycleTheaterSiblingCostume()
        {
            if (theaterController == null) return;
            int cur = theaterController.ActiveCharacterIndex;
            theaterController.GetSiblingCostumeIndices(cur, siblingScratch);
            if (siblingScratch.Count <= 1) return;
            int pos = siblingScratch.IndexOf(cur);
            int nextIdx = siblingScratch[(pos + 1) % siblingScratch.Count];
            TheaterSelectCharacter(nextIdx);
        }

        public void JumpTheaterActorToZone1Bay()
        {
            if (theaterController == null || theaterController.CharacterCount == 0) return;
            FocusZone1Character(theaterController.ActiveCharacterIndex);
        }

        public void JumpToAffiliatedFanBay()
        {
            if (theaterController == null || zone1FocusedCharIndex < 0)
            {
                FocusZone(2);
                return;
            }
            var entry = theaterController.GetCharacterEntry(zone1FocusedCharIndex);
            JumpPersonaToFanBay(entry.personaId);
        }

        public void JumpTheaterActorToFanBay()
        {
            if (theaterController == null) { FocusZone(2); return; }
            JumpPersonaToFanBay(theaterController.ActivePersonaId);
        }

        void JumpPersonaToFanBay(string personaId)
        {
            if (labDirectory == null)
                labDirectory = FindFirstObjectByType<PixelLabDirectory>(FindObjectsInactive.Include);
            if (labDirectory != null && !string.IsNullOrWhiteSpace(personaId))
            {
                labDirectory.GetBaysByPersona(personaId, bayScratch);
                for (int i = 0; i < bayScratch.Count; i++)
                {
                    if (bayScratch[i].zoneKind == LabZoneKind.FansAndMonsters)
                    {
                        FocusFanBay(bayScratch[i]);
                        return;
                    }
                }
            }
            FocusZone(2);
        }

        public bool FocusBayByEntityId(string idOrLegacy)
        {
            if (labDirectory == null)
                labDirectory = FindFirstObjectByType<PixelLabDirectory>(FindObjectsInactive.Include);
            if (labDirectory == null || !labDirectory.TryGetBay(idOrLegacy, out var bay))
                return false;

            if (bay.zoneKind == LabZoneKind.FansAndMonsters)
            {
                FocusFanBay(bay);
                return true;
            }

            if (theaterController != null)
            {
                int idx = theaterController.FindIndexByEntityId(bay.entityId);
                if (idx >= 0)
                {
                    FocusZone1Character(idx);
                    return true;
                }
            }

            FocusZone(0);
            if (director != null)
            {
                director.ResetOrbit();
                director.focus = bay.focusPosition;
                director.angle = PixelCameraAnglePreset.ExploreOblique;
                director.SetZoom(1.15f, instant: true);
            }
            UpdateCharacterTriggerLabels();
            RefreshUi();
            return true;
        }

        void FocusFanBay(LabBayRecord bay)
        {
            if (bay == null) return;
            focusedFanEntityId = bay.entityId;
            zone1FocusedCharIndex = -1;
            FocusZone(2);
            if (director != null)
            {
                director.ResetOrbit();
                director.focus = bay.focusPosition;
                director.angle = PixelCameraAnglePreset.ExploreOblique;
                director.SetZoom(1.15f, instant: true);
            }
            UpdateCharacterTriggerLabels();
            RefreshUi();
        }

        void BuildCharacterPickerPopup()
        {
            characterPickerOverlay = Rect("CharacterPickerOverlay", canvasRect);
            characterPickerOverlay.anchorMin = Vector2.zero;
            characterPickerOverlay.anchorMax = Vector2.one;
            characterPickerOverlay.offsetMin = characterPickerOverlay.offsetMax = Vector2.zero;
            var backdropImg = characterPickerOverlay.gameObject.AddComponent<UnityEngine.UI.Image>();
            backdropImg.color = new Color(0.02f, 0.03f, 0.05f, 0.42f);
            var backdropBtn = characterPickerOverlay.gameObject.AddComponent<UnityEngine.UI.Button>();
            backdropBtn.targetGraphic = backdropImg;
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(CloseCharacterPicker);

            // Centered modal card (372 x 468 desktop; dynamically expanded on mobile)
            var modal = Rect("PickerCard", characterPickerOverlay);
            characterPickerCard = modal;
            modal.anchorMin = modal.anchorMax = modal.pivot = new Vector2(0.5f, 0.5f);
            modal.sizeDelta = new Vector2(372f, 468f);
            modal.anchoredPosition = Vector2.zero;
            var modalImg = modal.gameObject.AddComponent<UnityEngine.UI.Image>();
            modalImg.color = new Color(0.065f, 0.09f, 0.135f, 0.98f);
            modalImg.raycastTarget = true;

            // Header bar
            var header = Rect("Header", modal);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = new Vector2(0f, -6f);
            header.sizeDelta = new Vector2(-12f, 26f);
            var hGroup = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hGroup.spacing = 4f;
            hGroup.childControlWidth = true;
            hGroup.childForceExpandWidth = false;
            hGroup.childControlHeight = true;
            hGroup.childForceExpandHeight = true;

            var titleHolder = Rect("TitleHolder", header);
            titleHolder.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            characterPickerTitleLabel = Label(titleHolder, "选择角色 / 粉丝", 13);
            characterPickerTitleLabel.color = new Color(0.66f, 0.94f, 0.86f);
            characterPickerTitleLabel.alignment = TextAnchor.MiddleLeft;

            AddCompactButton(header, "× 关闭", 56f, CloseCharacterPicker, fontSize: 11);

            // Category filter tabs: 全部 | 主播 | SP隐藏 | 粉丝
            var tabRow = Rect("CategoryTabs", modal);
            tabRow.anchorMin = new Vector2(0f, 1f);
            tabRow.anchorMax = new Vector2(1f, 1f);
            tabRow.pivot = new Vector2(0.5f, 1f);
            tabRow.anchoredPosition = new Vector2(0f, -36f);
            tabRow.sizeDelta = new Vector2(-12f, 23f);
            var tabLayout = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 3f;
            tabLayout.childControlWidth = true;
            tabLayout.childForceExpandWidth = true;
            tabLayout.childControlHeight = true;
            tabLayout.childForceExpandHeight = true;

            Button(tabRow, "全部",   () => SetCharacterPickerCategory(-1), () => characterPickerCategoryFilter == -1, fontSize: 11);
            Button(tabRow, "主播",   () => SetCharacterPickerCategory(0),  () => characterPickerCategoryFilter == 0,  fontSize: 11);
            Button(tabRow, "SP隐藏", () => SetCharacterPickerCategory(1),  () => characterPickerCategoryFilter == 1,  fontSize: 11);
            Button(tabRow, "粉丝",   () => SetCharacterPickerCategory(2),  () => characterPickerCategoryFilter == 2,  fontSize: 11);

            // Project / Generation quick chips row
            characterPickerGroupRow = Rect("ProjectGroupChips", modal);
            characterPickerGroupRow.anchorMin = new Vector2(0f, 1f);
            characterPickerGroupRow.anchorMax = new Vector2(1f, 1f);
            characterPickerGroupRow.pivot = new Vector2(0.5f, 1f);
            characterPickerGroupRow.anchoredPosition = new Vector2(0f, -63f);
            characterPickerGroupRow.sizeDelta = new Vector2(-12f, 21f);
            var groupLayout = characterPickerGroupRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            groupLayout.spacing = 2f;
            groupLayout.childControlWidth = true;
            groupLayout.childForceExpandWidth = true;
            groupLayout.childControlHeight = true;
            groupLayout.childForceExpandHeight = true;

            // Live Search InputField (name / costume / entityId / legacyId / project / tags)
            characterPickerSearchInput = SandboxUiStyle.CreateInputField(modal, font, "搜索名称 / 永久ID / 企划 / Tag...", 11);
            var searchRt = (RectTransform)characterPickerSearchInput.transform;
            searchRt.anchorMin = new Vector2(0f, 1f);
            searchRt.anchorMax = new Vector2(1f, 1f);
            searchRt.pivot = new Vector2(0.5f, 1f);
            searchRt.anchoredPosition = new Vector2(0f, -88f);
            searchRt.sizeDelta = new Vector2(-12f, 24f);
            characterPickerSearchInput.onValueChanged.AddListener(_ => RebuildCharacterPickerList());

            // ScrollView (strict uGUI ScrollRect -> Viewport [Mask+Image] -> Content [VLG+CSF])
            var scrollGo = Rect("CharacterScrollView", modal);
            scrollGo.anchorMin = new Vector2(0f, 0f);
            scrollGo.anchorMax = new Vector2(1f, 1f);
            scrollGo.offsetMin = new Vector2(6f, 8f);
            scrollGo.offsetMax = new Vector2(-6f, -118f);
            var scrollBg = scrollGo.gameObject.AddComponent<UnityEngine.UI.Image>();
            scrollBg.color = new Color(0.04f, 0.055f, 0.085f, 0.96f);
            var scrollRect = scrollGo.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 24f;

            var viewport = Rect("Viewport", scrollGo);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(3f, 3f);
            viewport.offsetMax = new Vector2(-3f, -3f);
            var vpImg = viewport.gameObject.AddComponent<UnityEngine.UI.Image>();
            vpImg.color = Color.white;
            var vpMask = viewport.gameObject.AddComponent<UnityEngine.UI.Mask>();
            vpMask.showMaskGraphic = false;

            characterPickerContent = Rect("Content", viewport);
            characterPickerContent.anchorMin = new Vector2(0f, 1f);
            characterPickerContent.anchorMax = new Vector2(1f, 1f);
            characterPickerContent.pivot = new Vector2(0.5f, 1f);
            characterPickerContent.anchoredPosition = Vector2.zero;
            characterPickerContent.sizeDelta = new Vector2(0f, 0f);
            var contentVlg = characterPickerContent.gameObject.AddComponent<VerticalLayoutGroup>();
            contentVlg.padding = new RectOffset(2, 2, 2, 2);
            contentVlg.spacing = 4f;
            contentVlg.childControlWidth = true;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childControlHeight = false;
            contentVlg.childForceExpandHeight = false;
            var contentFitter = characterPickerContent.gameObject.AddComponent<ContentSizeFitter>();
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = characterPickerContent;

            characterPickerOverlay.gameObject.SetActive(false);
        }

        void EnsurePickerGroupChips()
        {
            if (pickerGroupsBuilt || characterPickerGroupRow == null || theaterController == null) return;
            pickerGroupsBuilt = true;
            pickerGroupChipVisuals.Clear();
            for (int i = characterPickerGroupRow.childCount - 1; i >= 0; i--)
                Destroy(characterPickerGroupRow.GetChild(i).gameObject);

            theaterController.GetDistinctProjectGroups(pickerGroupKeys, pickerGroupLabels);
            AddPickerGroupChip(string.Empty, "全期");
            for (int i = 0; i < pickerGroupKeys.Count; i++)
            {
                string lbl = pickerGroupLabels[i];
                if (lbl.StartsWith("VR ", StringComparison.OrdinalIgnoreCase)) lbl = lbl.Substring(3).Replace("期", "");
                else if (lbl.Contains("SP")) lbl = "SP";
                AddPickerGroupChip(pickerGroupKeys[i], lbl);
            }
        }

        void AddPickerGroupChip(string key, string label)
        {
            string captured = key;
            var go = Rect("Chip_" + label, characterPickerGroupRow);
            var img = go.gameObject.AddComponent<Image>();
            img.color = Inactive;
            var btn = go.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => SetCharacterPickerProjectGroup(captured));
            var txt = Label(go, label, 9);
            pickerGroupChipVisuals.Add((captured, img, txt));
        }

        void RefreshPickerGroupChipVisuals()
        {
            for (int i = 0; i < pickerGroupChipVisuals.Count; i++)
            {
                bool active = string.Equals(pickerGroupChipVisuals[i].key, characterPickerGroupFilter, StringComparison.Ordinal);
                pickerGroupChipVisuals[i].bg.color = active ? Active : Inactive;
                pickerGroupChipVisuals[i].lbl.color = active ? Color.white : new Color(0.84f, 0.88f, 0.92f);
            }
        }

        void RebuildCharacterPickerList()
        {
            if (characterPickerContent == null) return;
            EnsurePickerGroupChips();
            RefreshPickerGroupChipVisuals();
            for (int i = characterPickerContent.childCount - 1; i >= 0; i--)
                Destroy(characterPickerContent.GetChild(i).gameObject);

            string searchQuery = characterPickerSearchInput != null ? characterPickerSearchInput.text : string.Empty;
            bool includeCharacters = characterPickerCategoryFilter != 2;
            bool includeFans = characterPickerForZone1 && (characterPickerCategoryFilter == -1 || characterPickerCategoryFilter == 2);

            if (characterPickerForZone1 && string.IsNullOrWhiteSpace(searchQuery) && string.IsNullOrEmpty(characterPickerGroupFilter))
            {
                CreatePickerItemRow(
                    "[总览] 全员队列总览 (Zone 1)",
                    "回到默认全角色总览视角",
                    zone1FocusedCharIndex < 0 && string.IsNullOrEmpty(focusedFanEntityId),
                    () =>
                    {
                        focusedFanEntityId = string.Empty;
                        FocusZone1Character(-1);
                        CloseCharacterPicker();
                    });
            }

            int shownCount = 0;
            if (includeCharacters && theaterController != null)
            {
                theaterController.FilterIndices(characterPickerCategoryFilter, characterPickerGroupFilter, searchQuery, pickerFilteredIndices);
                var db = theaterController.masterDatabase != null ? theaterController.masterDatabase : labDirectory?.masterDatabase;
                for (int k = 0; k < pickerFilteredIndices.Count; k++)
                {
                    int charIdx = pickerFilteredIndices[k];
                    var entry = theaterController.GetCharacterEntry(charIdx);
                    string badge = !string.IsNullOrWhiteSpace(entry.projectGroupLabel)
                        ? entry.projectGroupLabel
                        : PixelTheaterStageController.GetCategoryLabel(entry.category);
                    bool isSelected = characterPickerForZone1
                        ? (zone1FocusedCharIndex == charIdx)
                        : (theaterController.ActiveCharacterIndex == charIdx);
                    string mark = isSelected ? "● " : "";

                    string weaponTag = string.Empty;
                    int fanCount = 0;
                    if (db != null)
                    {
                        if (!string.IsNullOrWhiteSpace(entry.defaultWeaponId) && db.TryGetWeapon(entry.defaultWeaponId, out var w) && !w.isPlaceholder)
                            weaponTag = $" · 专武:{w.displayName}";
                        db.GetMonstersByPersona(entry.personaId, monsterScratch);
                        fanCount = monsterScratch.Count;
                    }
                    string fanTag = fanCount > 0 ? $" · 粉丝:{fanCount}" : string.Empty;
                    string subLine = $"{entry.ResolvedEntityId}{weaponTag}{fanTag}";

                    CreatePickerItemRow(
                        $"{mark}[{badge}] {entry.displayName}",
                        subLine,
                        isSelected,
                        () =>
                        {
                            focusedFanEntityId = string.Empty;
                            if (characterPickerForZone1)
                                FocusZone1Character(charIdx);
                            else
                                TheaterSelectCharacter(charIdx);
                            CloseCharacterPicker();
                        });
                    shownCount++;
                }
            }

            if (includeFans)
            {
                if (labDirectory == null)
                    labDirectory = FindFirstObjectByType<PixelLabDirectory>(FindObjectsInactive.Include);
                var db = labDirectory != null ? labDirectory.masterDatabase : theaterController?.masterDatabase;
                if (labDirectory != null)
                {
                    labDirectory.GetBaysByZone(LabZoneKind.FansAndMonsters, bayScratch);
                    var seenSpecies = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < bayScratch.Count; i++)
                    {
                        var bay = bayScratch[i];
                        string speciesKey = !string.IsNullOrWhiteSpace(bay.costumeDisplayName) ? bay.costumeDisplayName : bay.entityId;
                        if (!seenSpecies.Add(speciesKey)) continue;
                        if (!string.IsNullOrEmpty(characterPickerGroupFilter) &&
                            !string.Equals(bay.columnGroupKey, characterPickerGroupFilter, StringComparison.Ordinal))
                            continue;

                        bool matchSearch = string.IsNullOrWhiteSpace(searchQuery) ||
                            EntitySearch.Contains(bay.displayName, searchQuery) ||
                            EntitySearch.Contains(bay.costumeDisplayName, searchQuery) ||
                            EntitySearch.Contains(bay.entityId, searchQuery) ||
                            EntitySearch.Contains(bay.personaId, searchQuery) ||
                            EntitySearch.Contains(bay.columnGroupLabel, searchQuery) ||
                            EntitySearch.ContainsAny(bay.legacyIds, searchQuery);
                        if (!matchSearch) continue;

                        string ownerName = "野生";
                        if (db != null && !string.IsNullOrWhiteSpace(bay.personaId))
                        {
                            var chars = new List<CharacterDatabaseEntry>();
                            db.GetCharactersByPersona(bay.personaId, chars);
                            if (chars.Count > 0) ownerName = chars[0].displayName;
                        }

                        var capturedBay = bay;
                        bool isSel = string.Equals(focusedFanEntityId, bay.entityId, StringComparison.Ordinal);
                        CreatePickerItemRow(
                            $"{(isSel ? "● " : "")}[粉丝 · {bay.columnGroupLabel}] {speciesKey}",
                            $"{bay.entityId} · 归属:{ownerName} ({bay.personaId})",
                            isSel,
                            () =>
                            {
                                FocusFanBay(capturedBay);
                                CloseCharacterPicker();
                            });
                        shownCount++;
                    }
                }
            }

            if (characterPickerTitleLabel != null)
            {
                string modeTag = characterPickerForZone1 ? "展位目录定位" : "演播台角色选择";
                characterPickerTitleLabel.text = $"{modeTag} ({shownCount})";
            }

            if (shownCount == 0)
            {
                var emptyRow = Rect("EmptyHint", characterPickerContent);
                emptyRow.sizeDelta = new Vector2(0f, 34f);
                var hint = Label(emptyRow, "当前筛选条件下无匹配条目", 11);
                hint.color = new Color(0.62f, 0.68f, 0.75f);
            }
        }

        void CreatePickerItemRow(string titleText, string subText, bool selected, Action onClick)
        {
            var row = Rect("PickerItem", characterPickerContent);
            row.sizeDelta = new Vector2(0f, IsMobileLayout ? 48f : 40f);
            var img = row.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = selected ? Active : Inactive;
            var btn = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick());

            var topRt = Rect("Top", row);
            topRt.anchorMin = new Vector2(0f, 0.44f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.offsetMin = new Vector2(8f, 0f);
            topRt.offsetMax = new Vector2(-6f, -2f);
            var lbl = Label(topRt, titleText, IsMobileLayout ? 13 : 11);
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.color = selected ? Color.white : new Color(0.92f, 0.96f, 0.98f);

            var subRt = Rect("Sub", row);
            subRt.anchorMin = new Vector2(0f, 0f);
            subRt.anchorMax = new Vector2(1f, 0.48f);
            subRt.offsetMin = new Vector2(8f, 1f);
            subRt.offsetMax = new Vector2(-6f, 0f);
            var subLbl = Label(subRt, subText, IsMobileLayout ? 10 : 9);
            subLbl.alignment = TextAnchor.MiddleLeft;
            subLbl.color = selected ? new Color(0.84f, 0.98f, 0.92f) : new Color(0.62f, 0.76f, 0.78f);
        }

        public void TheaterCycleCharacter(int delta)
        {
            if (theaterController == null) return;
            theaterController.SelectNextCharacter(delta);
            SyncTheaterStateToActiveRig();
            UpdateUniqueExpressionLabels();
            UpdateCharacterTriggerLabels();
            if (characterPickerOpen && !characterPickerForZone1) RebuildCharacterPickerList();
            RefreshUi();
        }

        public void FocusZone1Character(int charIndex)
        {
            zone1FocusedCharIndex = charIndex;
            focusedFanEntityId = string.Empty;
            if (zoneIndex != 0 && zoneIndex != 1)
                FocusZone(0);

            if (director != null)
            {
                director.ResetOrbit();
                if (charIndex < 0 || theaterController == null || charIndex >= theaterController.CharacterCount)
                {
                    zone1FocusedCharIndex = -1;
                    director.focus = zoneIndex == 1 ? characterCloseupFocus : characterZoneFocus;
                    director.angle = zoneIndex == 1 ? PixelCameraAnglePreset.BattleCloseup : PixelCameraAnglePreset.ExploreOblique;
                    director.SetZoom(zoneIndex == 1 ? PixelGrid.BattleZoom : 1f, instant: true);
                }
                else
                {
                    var entry = theaterController.GetCharacterEntry(charIndex);
                    Vector3 targetFocus = entry.hasZone1Focus ? entry.zone1FocusPosition : characterZoneFocus;
                    if (labDirectory != null && labDirectory.TryGetBay(entry.ResolvedEntityId, out var bay))
                        targetFocus = zoneIndex == 1 ? bay.closeupPosition : bay.focusPosition;

                    director.focus = targetFocus;
                    director.angle = zoneIndex == 1 ? PixelCameraAnglePreset.BattleCloseup : PixelCameraAnglePreset.ExploreOblique;
                    director.SetZoom(zoneIndex == 1 ? PixelGrid.BattleZoom : 1.15f, instant: true);
                }
            }
            UpdateCharacterTriggerLabels();
            RefreshUi();
        }

        void CycleZone1CharacterFocus(int delta)
        {
            int count = theaterController != null ? theaterController.CharacterCount : 0;
            if (count <= 0) return;
            int totalStates = count + 1;
            int curState = zone1FocusedCharIndex + 1;
            int nextState = ((curState + delta) % totalStates + totalStates) % totalStates;
            FocusZone1Character(nextState - 1);
        }

        void UpdateCharacterTriggerLabels()
        {
            if (theaterCharPickerTriggerLabel != null)
            {
                if (theaterController != null && theaterController.CharacterCount > 0)
                {
                    string cat = PixelTheaterStageController.GetCategoryLabel(theaterController.ActiveCharacterCategory);
                    theaterCharPickerTriggerLabel.text = $"{theaterController.ActiveCharacterDisplayName} ({cat})  ▼";
                }
                else
                {
                    theaterCharPickerTriggerLabel.text = "无演播角色  ▼";
                }
            }

            if (theaterMetaInfoLabel != null && theaterController != null && theaterController.CharacterCount > 0)
            {
                var entry = theaterController.GetCharacterEntry(theaterController.ActiveCharacterIndex);
                theaterMetaInfoLabel.text = $"{entry.ResolvedEntityId} · {entry.displayProjectLabel}";
            }

            if (mobileTheaterCharLabel != null)
            {
                mobileTheaterCharLabel.text = (theaterController != null && theaterController.CharacterCount > 0)
                    ? $"{theaterController.ActiveCharacterDisplayName} ▼"
                    : "选角色 ▼";
            }

            if (zone1CharFocusTriggerLabel != null)
            {
                if (zone1FocusedCharIndex >= 0 && theaterController != null && zone1FocusedCharIndex < theaterController.CharacterCount)
                {
                    var entry = theaterController.GetCharacterEntry(zone1FocusedCharIndex);
                    zone1CharFocusTriggerLabel.text = $"聚焦: {entry.displayName}  ▼";
                    if (zone1MetaInfoLabel != null)
                    {
                        string gridTag = labDirectory != null && labDirectory.TryGetBay(entry.ResolvedEntityId, out var bay)
                            ? $"列{bay.columnIndex:00}-行{bay.rowIndex:00}"
                            : entry.projectGroupLabel;
                        zone1MetaInfoLabel.text = $"{entry.ResolvedEntityId} | {gridTag}";
                    }
                }
                else if (!string.IsNullOrEmpty(focusedFanEntityId) && labDirectory != null && labDirectory.TryGetBay(focusedFanEntityId, out var fanBay))
                {
                    zone1CharFocusTriggerLabel.text = $"聚焦: {fanBay.costumeDisplayName}  ▼";
                    if (zone1MetaInfoLabel != null)
                        zone1MetaInfoLabel.text = $"{fanBay.entityId} | 粉丝列{fanBay.columnIndex:00}-行{fanBay.rowIndex:00}";
                }
                else
                {
                    zone1CharFocusTriggerLabel.text = "聚焦: 全员总览  ▼";
                    if (zone1MetaInfoLabel != null)
                    {
                        var db = labDirectory != null ? labDirectory.masterDatabase : theaterController?.masterDatabase;
                        zone1MetaInfoLabel.text = db != null
                            ? $"主库: {db.characters.Count}角色 · {db.monsters.Count}粉丝 · {db.weapons.Count}专武"
                            : "总览 · 横向分列网格 (单列上限16)";
                    }
                }
            }

            if (mobileZone1CharLabel != null)
            {
                if (zone1FocusedCharIndex >= 0 && theaterController != null && zone1FocusedCharIndex < theaterController.CharacterCount)
                {
                    var entry = theaterController.GetCharacterEntry(zone1FocusedCharIndex);
                    mobileZone1CharLabel.text = $"{entry.displayName}  ▼";
                }
                else
                {
                    mobileZone1CharLabel.text = "全员总览  ▼";
                }
            }
        }

        public void EnterTheater(int charIndex = 1)
        {
            FocusZone(4);
            TheaterSelectCharacter(charIndex);
        }

        public void TheaterSelectCharacter(int charIndex)
        {
            if (theaterController == null) return;
            theaterController.SelectCharacter(charIndex);
            SyncTheaterStateToActiveRig();
            UpdateUniqueExpressionLabels();
            UpdateCharacterTriggerLabels();
            if (characterPickerOpen && !characterPickerForZone1) RebuildCharacterPickerList();
            RefreshUi();
        }

        public void TheaterPlayAnim(int animId, bool loop)
        {
            int maxId = Mathf.Max(0, PixelTheaterCatalog.AnimNames.Length - 1);
            theaterAnimId = Mathf.Clamp(animId, 0, maxId);
            theaterLoop = loop;
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            if (rig != null)
            {
                rig.PlayAnimById(theaterAnimId, theaterLoop);
                rig.SetPlaybackPaused(theaterPaused);
                rig.SetPlaybackSpeed(theaterSpeed);
            }
            RefreshUi();
        }

        public void TheaterSetLoop(bool loop)
        {
            theaterLoop = loop;
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            rig?.SetLoopMode(loop);
            RefreshUi();
        }

        public void TheaterSetExpr(int exprSlot)
        {
            theaterExprOverride = exprSlot;
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            rig?.SetExpressionOverride(exprSlot);
            RefreshUi();
        }

        public void TheaterSetBubble(int bubbleId)
        {
            theaterBubbleOverride = bubbleId;
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            rig?.SetEmotionBubbleOverride(bubbleId);
            RefreshUi();
        }

        public void TheaterSetProps(bool weapon, bool shield, bool item, bool slash)
        {
            theaterWeapon = weapon;
            theaterShield = shield;
            theaterItem = item;
            theaterSlash = slash;
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            rig?.SetPropLoadoutOverride(weapon, shield, item, slash);
            RefreshUi();
        }

        public void TheaterSetCastSide(SkillCastTargetSide side)
        {
            theaterCastSide = side;
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            rig?.SetSkillCastTargetSide(side);
            RefreshUi();
        }

        public void TheaterSetTrack(TheaterPhysicsTrackMode mode)
        {
            if (theaterController != null) theaterController.SetTrackMode(mode);
            RefreshUi();
        }

        public void TheaterSetSpeed(float speed)
        {
            theaterSpeed = Mathf.Clamp(speed, 0.05f, 4f);
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            rig?.SetPlaybackSpeed(theaterSpeed);
            RefreshUi();
        }

        public void TheaterSetPaused(bool paused)
        {
            theaterPaused = paused;
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            rig?.SetPlaybackPaused(theaterPaused);
            RefreshUi();
        }

        public void TheaterStepFrame(int delta)
        {
            theaterPaused = true;
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            rig?.StepSingleFrame(delta);
            RefreshUi();
        }

        void SyncTheaterStateToActiveRig()
        {
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            if (rig == null) return;
            rig.SetClockFps(fps);
            rig.SetPlaybackSpeed(theaterSpeed);
            rig.SetPlaybackPaused(theaterPaused);
            rig.PlayAnimById(theaterAnimId, theaterLoop);
            rig.SetExpressionOverride(theaterExprOverride);
            rig.SetEmotionBubbleOverride(theaterBubbleOverride);
            rig.SetPropLoadoutOverride(theaterWeapon, theaterShield, theaterItem, theaterSlash);
            rig.SetSkillCastTargetSide(theaterCastSide);
            rig.SetAdditiveOverlay(theaterController != null && theaterController.TrackMode == TheaterPhysicsTrackMode.FriendsWineBounce
                ? (int)ChibiAdditiveOverlay.FriendsWineBounce
                : (int)ChibiAdditiveOverlay.None);
        }

        void UpdateUniqueExpressionLabels()
        {
            var rig = theaterController != null ? theaterController.ActiveRig : null;
            string[] labels = rig != null ? rig.GetUniqueExpressionLabels() : null;
            for (int i = 0; i < 8; i++)
            {
                if (uniqueExprButtonTexts[i] != null)
                {
                    uniqueExprButtonTexts[i].text = (labels != null && i < labels.Length && !string.IsNullOrEmpty(labels[i]))
                        ? labels[i]
                        : $"{16 + i} 特化";
                }
            }
        }

        void DiscoverSceneActors()
        {
            chibiRigs.Clear();
            turntables.Clear();
            allPolicies.Clear();
            allCats.Clear();
            springBones.Clear();
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb is IPixelChibiRig rig) chibiRigs.Add(rig);
                else if (mb is PixelCharacterTurntable tt) turntables.Add(tt);
                else if (mb is PixelPolicyNode pn) allPolicies.Add(pn);
                else if (mb is CosmicCatPixelMotion cat) allCats.Add(cat);
                else if (mb is PixelSpringBone sb) springBones.Add(sb);
            }
            if (theaterController == null)
                theaterController = FindFirstObjectByType<PixelTheaterStageController>(FindObjectsInactive.Include);
            if (director != null)
            {
                var mgr = director.GetComponent<PixelTransformManager>();
                if (mgr != null) mgr.includeSceneNodes = true;
            }
        }

        void ApplyDensity(int idx)
        {
            densityIndex = idx;
            if (director == null) return;
            switch (idx)
            {
                case 0:
                    director.resolutionPreset = PixelResolutionPreset.R640x360;
                    director.worldPixelsPerMeterOverride = 32f;
                    break;
                case 1:
                    director.resolutionPreset = PixelResolutionPreset.R800x450;
                    director.worldPixelsPerMeterOverride = 40f;
                    break;
                case 2:
                    director.resolutionPreset = PixelResolutionPreset.R1060x596;
                    director.worldPixelsPerMeterOverride = 48f;
                    break;
                case 3:
                    director.resolutionPreset = PixelResolutionPreset.R1060x596;
                    director.worldPixelsPerMeterOverride = 0f;
                    break;
                default:
                    director.resolutionPreset = PixelResolutionPreset.NativeHD;
                    director.worldPixelsPerMeterOverride = 0f;
                    break;
            }
        }

        public void FocusZone(int idx)
        {
            zoneIndex = idx;
            bool inTheater = idx == 4;
            bool inSandbox = idx == 5;
            CloseCharacterPicker();
            entityPopup?.Close(notify: true);
            EnsureSandboxUiInitialized();
            EnsureEntityInspectorInitialized();

            if (IsMobileLayout)
                mobileDrawerOpen = false;

            if (sandboxInteraction != null)
                sandboxInteraction.isSandboxActive = inSandbox;
            if (clickInspector != null)
            {
                clickInspector.isInspectionEnabled = (idx == 0 || idx == 1 || idx == 2) && !characterPickerOpen;
                clickInspector.restrictToZone = true;
                clickInspector.activeZoneFilter = idx == 2 ? LabZoneKind.FansAndMonsters : LabZoneKind.Characters;
            }

            if (inTheater)
            {
                SyncTheaterStateToActiveRig();
                UpdateUniqueExpressionLabels();
            }
            else if (idx == 0 || idx == 1)
            {
                zone1FocusedCharIndex = -1;
            }
            UpdateCharacterTriggerLabels();

            if (director != null)
            {
                director.touchSingleFingerAction = inTheater ? PixelSingleFingerAction.Orbit : PixelSingleFingerAction.Pan;
                director.ResetTouchGestures();
                ResetCurrentZoneCamera();
            }

            SyncPanelVisibility();
            UpdateResponsiveLayout(force: true);
            RefreshUi();
        }

        void SyncPanelVisibility()
        {
            bool isMobile = IsMobileLayout;
            bool inTheater = zoneIndex == 4;
            bool inSandbox = zoneIndex == 5;

            if (desktopTopBar != null)
                desktopTopBar.gameObject.SetActive(!isMobile);
            if (mobileTopBar != null)
                mobileTopBar.gameObject.SetActive(isMobile);
            if (mobileBottomBar != null)
                mobileBottomBar.gameObject.SetActive(isMobile && hudVisible);

            if (mobileQuickCharRow != null) mobileQuickCharRow.gameObject.SetActive(isMobile && (zoneIndex == 0 || zoneIndex == 1));
            if (mobileQuickExploreRow != null) mobileQuickExploreRow.gameObject.SetActive(isMobile && (zoneIndex == 2 || zoneIndex == 3));
            if (mobileQuickTheaterRow != null) mobileQuickTheaterRow.gameObject.SetActive(isMobile && inTheater);
            if (mobileQuickSandboxRow != null) mobileQuickSandboxRow.gameObject.SetActive(isMobile && inSandbox);

            for (int i = 0; i < desktopZoneNavObjects.Count; i++)
                if (desktopZoneNavObjects[i] != null) desktopZoneNavObjects[i].SetActive(!isMobile);

            bool showDrawer = isMobile
                ? (hudVisible && mobileDrawerOpen && !inSandbox)
                : hudVisible;
            if (drawerShell != null)
                drawerShell.gameObject.SetActive(showDrawer);

            if (mobileTheaterTabRow != null)
                mobileTheaterTabRow.gameObject.SetActive(isMobile && inTheater);

            bool showStandard = !inTheater && !inSandbox;
            bool showTheaterRight = inTheater && (!isMobile || mobileTheaterTab == 1);
            bool showTheaterLeft = inTheater && (isMobile ? (showDrawer && mobileTheaterTab == 0) : hudVisible);

            for (int i = 0; i < labStandardSections.Count; i++)
                if (labStandardSections[i] != null) labStandardSections[i].SetActive(showStandard);
            for (int i = 0; i < theaterRightSections.Count; i++)
                if (theaterRightSections[i] != null) theaterRightSections[i].SetActive(showTheaterRight);

            if (panel != null)
            {
                bool needPanel = !isMobile || !inTheater || mobileTheaterTab == 1;
                panel.gameObject.SetActive(needPanel);
            }

            if (theaterLeftPanel != null)
            {
                var leftCsf = theaterLeftPanel.GetComponent<ContentSizeFitter>();
                if (isMobile)
                {
                    if (leftCsf != null) leftCsf.enabled = false;
                    if (theaterLeftPanel.parent != drawerContent)
                    {
                        theaterLeftPanel.SetParent(drawerContent, false);
                        theaterLeftPanel.anchorMin = new Vector2(0f, 1f);
                        theaterLeftPanel.anchorMax = new Vector2(1f, 1f);
                        theaterLeftPanel.pivot = new Vector2(0.5f, 1f);
                        theaterLeftPanel.anchoredPosition = Vector2.zero;
                        theaterLeftPanel.sizeDelta = Vector2.zero;
                    }
                    var leftBg = theaterLeftPanel.GetComponent<UnityEngine.UI.Image>();
                    if (leftBg != null) leftBg.enabled = false;
                }
                else
                {
                    if (leftCsf != null) leftCsf.enabled = true;
                    if (theaterLeftPanel.parent != canvasRect)
                    {
                        theaterLeftPanel.SetParent(canvasRect, false);
                        theaterLeftPanel.anchorMin = theaterLeftPanel.anchorMax = theaterLeftPanel.pivot = new Vector2(0f, 1f);
                        theaterLeftPanel.anchoredPosition = new Vector2(8f, -34f);
                        theaterLeftPanel.sizeDelta = new Vector2(236f, 0f);
                    }
                    var leftBg = theaterLeftPanel.GetComponent<UnityEngine.UI.Image>();
                    if (leftBg != null) leftBg.enabled = true;
                }
                theaterLeftPanel.gameObject.SetActive(showTheaterLeft);
            }

            sandboxUiView?.SetActive(hudVisible && inSandbox);
        }

        void UpdateResponsiveLayout(bool force)
        {
            PixelWebViewportBridge.GetLogicalViewport(out int logicalW, out int logicalH, out bool coarsePointer);
            int sw = Mathf.Max(1, Screen.width);
            int sh = Mathf.Max(1, Screen.height);
            bool hasTouch = coarsePointer || (director != null && director.HasSeenTouchInput);
            var nextMode = PixelResponsiveLayoutDetector.Detect(logicalW, logicalH, Application.isMobilePlatform, hasTouch, layoutPreference);

            if (!force && nextMode == layoutMode && logicalW == lastLayoutScreenW && logicalH == lastLayoutScreenH && hasTouch == lastLayoutHadTouch)
                return;

            bool modeChanged = nextMode != layoutMode;
            layoutMode = nextMode;
            lastLayoutScreenW = logicalW;
            lastLayoutScreenH = logicalH;
            lastLayoutHadTouch = hasTouch;

            bool isMobile = PixelResponsiveLayoutDetector.IsMobile(layoutMode);
            if (modeChanged && isMobile)
                mobileDrawerOpen = false;

            // 1. Adaptive CanvasScaler reference resolution
            if (canvasScaler != null)
            {
                if (layoutMode == PixelResponsiveLayoutMode.Desktop)
                {
                    canvasScaler.referenceResolution = new Vector2(1280f, 720f);
                    canvasScaler.matchWidthOrHeight = 1f;
                }
                else if (layoutMode == PixelResponsiveLayoutMode.MobilePortrait)
                {
                    canvasScaler.referenceResolution = new Vector2(420f, 900f);
                    canvasScaler.matchWidthOrHeight = 0f;
                }
                else
                {
                    canvasScaler.referenceResolution = new Vector2(900f, 420f);
                    canvasScaler.matchWidthOrHeight = 1f;
                }
            }

            Canvas.ForceUpdateCanvases();
            Vector2 canvasSize = canvasRect != null && canvasRect.rect.width > 10f
                ? canvasRect.rect.size
                : (layoutMode == PixelResponsiveLayoutMode.MobilePortrait ? new Vector2(420f, 900f)
                   : layoutMode == PixelResponsiveLayoutMode.MobileLandscape ? new Vector2(900f, 420f)
                   : new Vector2(1280f, 720f));

            // 2. Safe area margins converted to Canvas units
            Rect safe = Screen.safeArea;
            float pxToCanvasY = canvasSize.y / sh;
            float safeTop = Mathf.Max(0f, (sh - (safe.y + safe.height)) * pxToCanvasY);
            float safeBottom = Mathf.Max(0f, safe.y * pxToCanvasY);

            // 3. Adaptive camera aspect & mobile zoom range (locks 53 px/m while eliminating black bars!)
            if (director != null)
            {
                director.adaptiveScreenAspect = isMobile;
                if (layoutMode == PixelResponsiveLayoutMode.MobilePortrait)
                {
                    director.minZoomOverride = 0.58f;
                    director.maxZoomOverride = 2.0f;
                }
                else if (layoutMode == PixelResponsiveLayoutMode.MobileLandscape)
                {
                    director.minZoomOverride = 0.65f;
                    director.maxZoomOverride = 2.0f;
                }
                else
                {
                    director.minZoomOverride = 0f;
                    director.maxZoomOverride = 0f;
                }
            }

            // 4. Touch-friendly row heights inside controls drawer
            for (int i = 0; i < scalableRows.Count; i++)
            {
                var (rt, desktopH) = scalableRows[i];
                if (rt == null) continue;
                float targetH = isMobile ? Mathf.Max(desktopH + 9f, 30f) : desktopH;
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, targetH);
            }

            // 5. Reposition Top Nav, Bottom Thumb Bar, and Collapsible Scroll Drawer
            float topBarTotalH = 30f;
            float bottomBarTotalH = 0f;

            if (layoutMode == PixelResponsiveLayoutMode.MobilePortrait)
            {
                topBarTotalH = safeTop + 68f;
                bottomBarTotalH = safeBottom + 50f;

                if (mobileTopBar != null)
                {
                    mobileTopBar.anchoredPosition = new Vector2(0f, -safeTop);
                    mobileTopBar.sizeDelta = new Vector2(0f, 68f);
                }
                if (mobileTopHeaderRow != null)
                {
                    mobileTopHeaderRow.anchorMin = new Vector2(0f, 1f);
                    mobileTopHeaderRow.anchorMax = new Vector2(1f, 1f);
                    mobileTopHeaderRow.pivot = new Vector2(0.5f, 1f);
                    mobileTopHeaderRow.anchoredPosition = new Vector2(0f, -3f);
                    mobileTopHeaderRow.sizeDelta = new Vector2(-10f, 28f);
                }
                if (mobileTopZoneRow != null)
                {
                    mobileTopZoneRow.anchorMin = new Vector2(0f, 0f);
                    mobileTopZoneRow.anchorMax = new Vector2(1f, 0f);
                    mobileTopZoneRow.pivot = new Vector2(0.5f, 0f);
                    mobileTopZoneRow.anchoredPosition = new Vector2(0f, 4f);
                    mobileTopZoneRow.sizeDelta = new Vector2(-10f, 30f);
                }
                if (mobileBottomBar != null)
                {
                    mobileBottomBar.anchorMin = new Vector2(0f, 0f);
                    mobileBottomBar.anchorMax = new Vector2(1f, 0f);
                    mobileBottomBar.pivot = new Vector2(0.5f, 0f);
                    mobileBottomBar.anchoredPosition = new Vector2(0f, safeBottom + 6f);
                    mobileBottomBar.sizeDelta = new Vector2(-12f, 44f);
                }
                if (drawerShell != null)
                {
                    float maxH = Mathf.Max(200f, canvasSize.y - topBarTotalH - bottomBarTotalH - 20f);
                    float drawerH = Mathf.Clamp(canvasSize.y * 0.42f, 210f, maxH);
                    drawerShell.anchorMin = new Vector2(0f, 0f);
                    drawerShell.anchorMax = new Vector2(1f, 0f);
                    drawerShell.pivot = new Vector2(0.5f, 0f);
                    drawerShell.anchoredPosition = new Vector2(0f, bottomBarTotalH + 6f);
                    drawerShell.sizeDelta = new Vector2(-12f, drawerH);
                }
            }
            else if (layoutMode == PixelResponsiveLayoutMode.MobileLandscape)
            {
                topBarTotalH = safeTop + 38f;
                bottomBarTotalH = safeBottom + 48f;

                if (mobileTopBar != null)
                {
                    mobileTopBar.anchoredPosition = new Vector2(0f, -safeTop);
                    mobileTopBar.sizeDelta = new Vector2(0f, 38f);
                }
                if (mobileTopZoneRow != null)
                {
                    float zoneW = Mathf.Clamp(canvasSize.x * 0.46f, 270f, 400f);
                    mobileTopZoneRow.anchorMin = new Vector2(0f, 0.5f);
                    mobileTopZoneRow.anchorMax = new Vector2(0f, 0.5f);
                    mobileTopZoneRow.pivot = new Vector2(0f, 0.5f);
                    mobileTopZoneRow.anchoredPosition = new Vector2(6f, 0f);
                    mobileTopZoneRow.sizeDelta = new Vector2(zoneW, 30f);
                }
                if (mobileTopHeaderRow != null)
                {
                    float zoneW = Mathf.Clamp(canvasSize.x * 0.46f, 270f, 400f);
                    float rightW = Mathf.Max(180f, canvasSize.x - zoneW - 18f);
                    mobileTopHeaderRow.anchorMin = new Vector2(1f, 0.5f);
                    mobileTopHeaderRow.anchorMax = new Vector2(1f, 0.5f);
                    mobileTopHeaderRow.pivot = new Vector2(1f, 0.5f);
                    mobileTopHeaderRow.anchoredPosition = new Vector2(-6f, 0f);
                    mobileTopHeaderRow.sizeDelta = new Vector2(rightW, 30f);
                }
                float rightDrawerW = Mathf.Clamp(canvasSize.x * 0.37f, 290f, 336f);
                if (mobileBottomBar != null)
                {
                    float barW = mobileDrawerOpen
                        ? Mathf.Clamp(canvasSize.x - rightDrawerW - 18f, 250f, 400f)
                        : Mathf.Clamp(canvasSize.x * 0.56f, 320f, 440f);
                    mobileBottomBar.anchorMin = new Vector2(0f, 0f);
                    mobileBottomBar.anchorMax = new Vector2(0f, 0f);
                    mobileBottomBar.pivot = new Vector2(0f, 0f);
                    mobileBottomBar.anchoredPosition = new Vector2(6f, safeBottom + 6f);
                    mobileBottomBar.sizeDelta = new Vector2(barW, 42f);
                }
                if (drawerShell != null)
                {
                    float drawerH = Mathf.Max(180f, canvasSize.y - topBarTotalH - safeBottom - 12f);
                    drawerShell.anchorMin = drawerShell.anchorMax = drawerShell.pivot = Vector2.one;
                    drawerShell.anchoredPosition = new Vector2(-6f, -(topBarTotalH + 6f));
                    drawerShell.sizeDelta = new Vector2(rightDrawerW, drawerH);
                }
            }
            else
            {
                if (drawerShell != null)
                {
                    drawerShell.anchorMin = drawerShell.anchorMax = drawerShell.pivot = Vector2.one;
                    drawerShell.anchoredPosition = new Vector2(-8f, -34f);
                    drawerShell.sizeDelta = new Vector2(316f, Mathf.Max(160f, canvasSize.y - 42f));
                }
            }

            // 6. Responsive Character Picker Modal sizing
            if (characterPickerCard != null)
            {
                if (layoutMode == PixelResponsiveLayoutMode.Desktop)
                    characterPickerCard.sizeDelta = new Vector2(372f, 468f);
                else if (layoutMode == PixelResponsiveLayoutMode.MobilePortrait)
                    characterPickerCard.sizeDelta = new Vector2(Mathf.Min(380f, canvasSize.x - 20f), Mathf.Min(540f, canvasSize.y - topBarTotalH - bottomBarTotalH - 24f));
                else
                    characterPickerCard.sizeDelta = new Vector2(Mathf.Min(380f, canvasSize.x - 40f), Mathf.Min(356f, canvasSize.y - topBarTotalH - safeBottom - 16f));
            }

            SyncPanelVisibility();
            if (director != null)
            {
                bool portraitBottomOpen = layoutMode == PixelResponsiveLayoutMode.MobilePortrait && mobileDrawerOpen && zoneIndex != 5;
                director.verticalScreenFramingBias = portraitBottomOpen && (zoneIndex == 4 || zoneIndex == 1) ? 0.21f : 0f;
            }
            sandboxUiView?.ApplyResponsiveLayout(layoutMode, canvasSize, topBarTotalH, bottomBarTotalH);
            entityPopup?.ApplyResponsiveLayout(layoutMode, canvasSize, topBarTotalH, bottomBarTotalH);
            UpdateDesktopDrawerHeight();
            if (characterPickerOpen)
                RebuildCharacterPickerList();
        }

        void UpdateDesktopDrawerHeight()
        {
            if (layoutMode != PixelResponsiveLayoutMode.Desktop || drawerShell == null || drawerContent == null || !drawerShell.gameObject.activeSelf)
                return;

            LayoutRebuilder.ForceRebuildLayoutImmediate(drawerContent);
            float prefH = Mathf.Max(48f, drawerContent.rect.height);
            float maxH = canvasRect != null && canvasRect.rect.height > 100f
                ? (canvasRect.rect.height - 42f)
                : 678f;
            drawerShell.sizeDelta = new Vector2(316f, Mathf.Min(prefH, maxH));
        }

        void ApplyCharacterOverrides()
        {
            for (int i = 0; i < chibiRigs.Count; i++)
            {
                if (chibiRigs[i] is MonoBehaviour mb && mb.GetComponent<PixelLabMascotCarousel>() != null)
                    continue;
                chibiRigs[i].SetPoseOverride(poseOverride);
                chibiRigs[i].SetExpressionOverride(exprOverride);
            }
            RefreshUi();
        }

        void ApplyCatOverrides()
        {
            for (int i = 0; i < allCats.Count; i++)
            {
                if (!allCats[i]) continue;
                allCats[i].SetExpressionOverride(catMouthOverride);
                allCats[i].SetRadioWaveOverride(catWaveOverride);
            }
            RefreshUi();
        }

        void ApplyOutlineTuning()
        {
            if (director == null) return;
            director.settings.outerDilateOutline = outerOutline;
            director.settings.internalLineStrength = internalMode == 0 ? 0f : (internalMode == 1 ? 0.65f : (internalMode == 2 ? 0.88f : 1.0f));
            director.settings.lineDarken = inkPreset == 0 ? 0.20f : (inkPreset == 1 ? 0.34f : 0.10f);
            director.settings.depthThreshold = outerOutline ? 0.18f : 0.14f;
            director.settings.angleZCutoff = outerOutline ? 0.30f : 0.62f;
            director.settings.angleZScale = outerOutline ? 4.0f : 1.6f;
            RefreshUi();
        }

        void ApplyPreset(int i)
        {
            preset = i;
            ApplyDensity(i == 0 ? 4 : 3);
            director.projection = i == 0 ? PixelProjectionMode.Perspective : PixelProjectionMode.Orthographic;
            director.angle = (zoneIndex == 1 || zoneIndex == 4) ? PixelCameraAnglePreset.BattleCloseup : PixelCameraAnglePreset.ExploreOblique;
            director.orbit = PixelOrbitMode.Smooth;
            director.upscale = PixelUpscaleMode.SharpSubpixel;
            director.enableCameraSnap = director.enableSubpixelCompensation = i >= 2;
            objects = i >= 3; rotation = objects ? PixelRotationMode.Quantized16Dir : PixelRotationMode.Continuous;
            scale = objects ? PixelScaleMode.DiscreteLevels : PixelScaleMode.Continuous;
            fps = i >= 4 ? 12 : 60; solid = i != 0;
            shadow.snap = i == 5;
            director.rampSteps = director.shadowSteps = i == 5 ? 4 : 0;
            director.outline = i == 5 ? PixelOutlineMode.DepthAndCrease : PixelOutlineMode.Off;
            outerOutline = false;
            internalMode = 1;
            ApplyOutlineTuning();
            Apply();
        }

        void Apply()
        {
            foreach (var p in allPolicies)
            {
                if (!p) continue;
                p.positionMode = objects ? PixelPositionMode.SnapToCameraGrid : PixelPositionMode.Continuous;
                p.rotationMode = rotation;
                p.scaleMode = p.scaleMode == PixelScaleMode.Fixed ? PixelScaleMode.Fixed : scale;
            }
            foreach (var cat in allCats)
            {
                if (!cat) continue;
                cat.clock.fps = fps; cat.clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
                cat.SetSolid(solid);
            }
            foreach (var rig in chibiRigs) rig.SetClockFps(fps);
            foreach (var sb in springBones) if (sb) sb.SetClockFps(fps);
            theaterController?.SetClockFpsAll(fps);
            sandboxWorld?.SetClockFps(fps);
            foreach (var tt in turntables)
            {
                tt.clock.fps = fps;
                tt.clock.timeMode = fps >= 60 ? PixelTimeMode.Continuous : PixelTimeMode.SampleHold;
            }
            RefreshUi();
            nextUpdate = 0;
        }

        void RefreshUi()
        {
            foreach (var update in refresh) update();
        }

        void Update()
        {
            UpdateResponsiveLayout(force: false);

            var es = EventSystem.current;
            bool typingInInput = es != null && es.currentSelectedGameObject != null &&
                                 es.currentSelectedGameObject.GetComponent<InputField>() != null;
            if (director != null)
                director.SuppressKeyboardAndScrollInput = typingInInput || characterPickerOpen || (sandboxUiView != null && sandboxUiView.IsAnyModalOpen);
            if (clickInspector != null)
            {
                clickInspector.isInspectionEnabled = (zoneIndex == 0 || zoneIndex == 1 || zoneIndex == 2) && !characterPickerOpen;
                clickInspector.restrictToZone = true;
                clickInspector.activeZoneFilter = zoneIndex == 2 ? LabZoneKind.FansAndMonsters : LabZoneKind.Characters;
            }
            if (typingInInput)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame && characterPickerOpen)
                    CloseCharacterPicker();
                return;
            }

            var k = Keyboard.current;
            if (k != null)
            {
                if (k.hKey.wasPressedThisFrame)
                {
                    ToggleDesktopHudVisible();
                }
                if (k.escapeKey.wasPressedThisFrame)
                {
                    if (characterPickerOpen) CloseCharacterPicker();
                    entityPopup?.Close(notify: true);
                    sandboxUiView?.CloseAllModals();
                }
                if (k.tabKey.wasPressedThisFrame && hudVisible && (zoneIndex == 0 || zoneIndex == 1 || zoneIndex == 4))
                {
                    OpenCharacterPicker(forZone1: zoneIndex != 4);
                }
                if (k.vKey.wasPressedThisFrame) FocusZone(0);
                if (k.bKey.wasPressedThisFrame) FocusZone(1);
                if (k.cKey.wasPressedThisFrame) FocusZone(2);
                if (k.nKey.wasPressedThisFrame) FocusZone(3);
                if (k.tKey.wasPressedThisFrame) FocusZone(4);
                if (k.fKey.wasPressedThisFrame) FocusZone(5);
                if (k.f7Key.wasPressedThisFrame)
                {
                    if (zoneIndex == 4)
                    {
                        theaterExprOverride = (theaterExprOverride + 1) % 24;
                        TheaterSetExpr(theaterExprOverride);
                    }
                    else
                    {
                        exprOverride = (exprOverride + 1) % 24;
                        ApplyCharacterOverrides();
                    }
                }
                for (int i = 0; i < 6; i++) if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) ApplyPreset(i);
            }
        }

        void LateUpdate()
        {
            if (zoneIndex == 4 && theaterFrameLabel != null && theaterController != null && theaterController.ActiveRig != null)
            {
                var r = theaterController.ActiveRig;
                string status = r.IsPlaybackPaused ? "暂停" : $"{r.PlaybackSpeed:0.##}x";
                theaterFrameLabel.text = $"帧 {r.CurrentAnimFrame + 1:00}/{r.CurrentAnimFrameCount:00} | 表{r.ActiveExpressionIndex:00} | {status}";
            }

            if (Time.unscaledTime >= nextPopupLiveRefresh && entityPopup != null && entityPopup.IsOpen)
            {
                nextPopupLiveRefresh = Time.unscaledTime + 0.22f;
                entityPopup.RefreshLiveStatus();
            }

            if (Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + .12f;
            var v = director.VisibleSize;
            float ppm = director.WorldUnitsPerPixel > 0.0001f ? (1f / director.WorldUnitsPerPixel) : 40f;
            string styleTag = outerOutline ? "外扩8邻(旧)" : "内描边4邻";
            string zoneTag = zoneIndex == 5 ? "自由沙盒" : (zoneIndex == 4 ? "演播台" : (preset < 0 ? "自定义" : Descriptions[preset]));
            if (telemetry != null)
                telemetry.text = $"{zoneTag}   {v.x}×{v.y} ({ppm:F0} px/m)   {styleTag}   抽帧 {fps} FPS   {director.transform.eulerAngles.x:F0}°/{director.transform.eulerAngles.y:F0}°   [H]";
            if (mobileTelemetry != null)
            {
                string shortZone = zoneIndex switch
                {
                    0 => "角色总览",
                    1 => "角色特写",
                    2 => "粉丝区",
                    3 => "场景区",
                    4 => "演播台(滑转)",
                    _ => "自由沙盒"
                };
                mobileTelemetry.text = $"{shortZone} · {ppm:F0}px/m · {fps}FPS · {director.CurrentZoom:0.##}x";
            }
            if (mobileExploreAngleLabel != null && director != null)
            {
                mobileExploreAngleLabel.text = director.angle switch
                {
                    PixelCameraAnglePreset.BattleCloseup => "特写26°",
                    PixelCameraAnglePreset.Isometric45 => "等距35°",
                    PixelCameraAnglePreset.Cardinal45 => "正斜45°",
                    _ => "探索34°"
                };
            }
            UpdateDesktopDrawerHeight();
            RefreshUi();
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var t = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            t.SetParent(parent, false); return t;
        }

        void TrackSection(GameObject go, bool trackVisibility)
        {
            if (!trackVisibility) return;
            if (buildTheaterSections) theaterRightSections.Add(go);
            else labStandardSections.Add(go);
        }

        Text Label(RectTransform parent, string value, int size)
        {
            var t = Rect("Label", parent);
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one; t.offsetMin = t.offsetMax = Vector2.zero;
            var label = t.gameObject.AddComponent<Text>();
            label.font = font; label.text = value; label.fontSize = size; label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false; return label;
        }

        void Group(string title, RectTransform targetPanel = null, bool trackVisibility = true)
        {
            GroupReturn(title, targetPanel, trackVisibility);
        }

        GameObject GroupReturn(string title, RectTransform targetPanel = null, bool trackVisibility = true)
        {
            var t = Rect(title, targetPanel != null ? targetPanel : panel);
            t.sizeDelta = new Vector2(0, 14);
            var text = Label(t, title, 11);
            text.color = new Color(.57f, .91f, .82f);
            text.alignment = TextAnchor.MiddleLeft;
            TrackSection(t.gameObject, trackVisibility);
            return t.gameObject;
        }

        RectTransform Row(RectTransform targetPanel, bool trackVisibility = true, int height = 21)
        {
            var t = Rect("Options", targetPanel);
            t.sizeDelta = new Vector2(0, height);
            var group = t.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = 2; group.childControlWidth = true; group.childForceExpandWidth = true;
            TrackSection(t.gameObject, trackVisibility);
            scalableRows.Add((t, height));
            return t;
        }

        Text Button(RectTransform row, string title, Action action, Func<bool> active = null, int fontSize = 11)
        {
            var t = Rect(title, row);
            var image = t.gameObject.AddComponent<UnityEngine.UI.Image>();
            var b = t.gameObject.AddComponent<UnityEngine.UI.Button>(); b.targetGraphic = image;
            b.onClick.AddListener(() => action());
            var lbl = Label(t, title, fontSize);
            refresh.Add(() => image.color = active != null && active() ? Active : Inactive);
            return lbl;
        }

        Text AddFlexButton(RectTransform row, string title, Action action, Func<bool> active = null, int fontSize = 11)
        {
            var lbl = Button(row, title, action, active, fontSize);
            var le = lbl.transform.parent.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minWidth = 80f;
            return lbl;
        }

        Text AddCompactButton(RectTransform row, string title, float fixedWidth, Action action, int fontSize = 11)
        {
            var t = Rect(title, row);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.minWidth = fixedWidth;
            le.preferredWidth = fixedWidth;
            le.flexibleWidth = 0f;
            var image = t.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = Inactive;
            var b = t.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic = image;
            b.onClick.AddListener(() => action());
            return Label(t, title, fontSize);
        }

        void Choices(string[] labels, Action<int> choose, Func<int> selected)
        {
            var row = Row(panel);
            for (int n = 0; n < labels.Length; n++)
            {
                int i = n;
                Button(row, labels[i], () => { preset = -1; choose(i); Apply(); }, () => selected() == i);
            }
        }

        void Toggle(RectTransform row, string title, Func<bool> read, Action<bool> set)
        {
            Button(row, title, () => { preset = -1; set(!read()); Apply(); }, read);
        }
    }
}
