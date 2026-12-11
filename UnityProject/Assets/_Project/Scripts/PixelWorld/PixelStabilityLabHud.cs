using System;
using System.Collections.Generic;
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
        public Vector3 characterZoneFocus = new Vector3(0.95f, 0.25f, 0.35f);
        public Vector3 characterCloseupFocus = new Vector3(-1.35f, 0.45f, 1.15f);
        public Vector3 fansZoneFocus = new Vector3(34.8f, 0.25f, 0.1f);
        public Vector3 envZoneFocus = new Vector3(70.8f, 0.25f, 0.0f);
        public Vector3 theaterZoneFocus = new Vector3(-32f, 0.35f, 0.0f);
        public Vector3 freeSandboxFocus = new Vector3(-76f, 0.35f, 0.0f);
        public SandboxWorldController sandboxWorld;
        public SandboxInteractionController sandboxInteraction;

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
        readonly List<int> pickerFilteredIndices = new List<int>();
        readonly Text[] uniqueExprButtonTexts = new Text[8];

        RectTransform panel, theaterLeftPanel, canvasRect;
        RectTransform characterPickerOverlay, characterPickerContent;
        SandboxDebugUiView sandboxUiView;
        Text telemetry, theaterFrameLabel;
        Text theaterCharPickerTriggerLabel, zone1CharFocusTriggerLabel, characterPickerTitleLabel;
        bool buildTheaterSections;
        bool hudVisible = true;
        bool characterPickerOpen;
        bool characterPickerForZone1;
        int characterPickerCategoryFilter = -1; // -1=全部, 0=主播, 1=SP隐藏, 2=粉丝
        int zone1FocusedCharIndex = -1; // -1=全员总览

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

        void Awake()
        {
            var canvas = new GameObject("Native HD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvasRect = (RectTransform)canvas.transform;
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1;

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

            var bar = Rect("Telemetry", canvasRect);
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = Vector2.one;
            bar.pivot = Vector2.up; bar.sizeDelta = new Vector2(0, 30);
            bar.gameObject.AddComponent<Image>().color = Panel;
            telemetry = Label(bar, "", 15);

            panel = Rect("Controls", canvasRect);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-8, -34);
            panel.sizeDelta = new Vector2(316, 0);
            panel.gameObject.AddComponent<Image>().color = Panel;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 4, 5);
            layout.spacing = 2; layout.childControlHeight = false; layout.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Always-visible top Zone Navigation
            Group("导航 [V]角 [B]特 [C]粉 [N]景 [T]演 [F]自 [H]隐", trackVisibility: false);
            var zoneRow = Row(panel, trackVisibility: false);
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

            // Scalable Popup Character Picker Modal (shared by Theater & Zone 1 Character Focus)
            BuildCharacterPickerPopup();
            EnsureSandboxUiInitialized();

            DiscoverSceneActors();
            ApplyPreset(5);
            FocusZone(0);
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

        void BuildStandardLabSections()
        {
            Group("角色聚焦（支持大量 SP 角色快速定位）");
            var focusRow = Row(panel, height: 22);
            focusRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            AddCompactButton(focusRow, "<", 26f, () => CycleZone1CharacterFocus(-1));
            zone1CharFocusTriggerLabel = AddFlexButton(focusRow, "聚焦: 全员总览  ▼", () => OpenCharacterPicker(forZone1: true),
                () => characterPickerOpen && characterPickerForZone1, fontSize: 11);
            AddCompactButton(focusRow, ">", 26f, () => CycleZone1CharacterFocus(1));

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
            leftLayout.spacing = 2; leftLayout.childControlHeight = false; leftLayout.childForceExpandHeight = false;
            theaterLeftPanel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Group("角色选择与播放模式 ([Tab] 选人)", theaterLeftPanel, trackVisibility: false);
            var charRow = Row(theaterLeftPanel, trackVisibility: false, height: 24);
            charRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            AddCompactButton(charRow, "<", 26f, () => TheaterCycleCharacter(-1));
            theaterCharPickerTriggerLabel = AddFlexButton(charRow, "当前: 羽啾  ▼", () => OpenCharacterPicker(forZone1: false),
                () => characterPickerOpen && !characterPickerForZone1, fontSize: 11);
            AddCompactButton(charRow, ">", 26f, () => TheaterCycleCharacter(1));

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
            characterPickerOpen = true;
            characterPickerOverlay.gameObject.SetActive(true);
            characterPickerOverlay.SetAsLastSibling();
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

        void BuildCharacterPickerPopup()
        {
            // Fullscreen semi-transparent backdrop that dismisses the popup when clicked outside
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

            // Centered modal card (286 x 376, crisp gray-slate Lab theme)
            var modal = Rect("PickerCard", characterPickerOverlay);
            modal.anchorMin = modal.anchorMax = modal.pivot = new Vector2(0.5f, 0.5f);
            modal.sizeDelta = new Vector2(286f, 376f);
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
            var titleLe = titleHolder.gameObject.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;
            characterPickerTitleLabel = Label(titleHolder, "选择角色", 13);
            characterPickerTitleLabel.color = new Color(0.66f, 0.94f, 0.86f);
            characterPickerTitleLabel.alignment = TextAnchor.MiddleLeft;

            AddCompactButton(header, "× 关闭", 56f, CloseCharacterPicker, fontSize: 11);

            // Category filter tabs: 全部 | 主播 | SP隐藏 | 粉丝
            var tabRow = Rect("CategoryTabs", modal);
            tabRow.anchorMin = new Vector2(0f, 1f);
            tabRow.anchorMax = new Vector2(1f, 1f);
            tabRow.pivot = new Vector2(0.5f, 1f);
            tabRow.anchoredPosition = new Vector2(0f, -36f);
            tabRow.sizeDelta = new Vector2(-12f, 24f);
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

            // ScrollView (strict uGUI ScrollRect -> Viewport [Mask+Image] -> Content [VLG+CSF])
            var scrollGo = Rect("CharacterScrollView", modal);
            scrollGo.anchorMin = new Vector2(0f, 0f);
            scrollGo.anchorMax = new Vector2(1f, 1f);
            scrollGo.offsetMin = new Vector2(6f, 8f);
            scrollGo.offsetMax = new Vector2(-6f, -66f);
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

        void RebuildCharacterPickerList()
        {
            if (characterPickerContent == null) return;
            for (int i = characterPickerContent.childCount - 1; i >= 0; i--)
                Destroy(characterPickerContent.GetChild(i).gameObject);

            int totalCount = theaterController != null ? theaterController.CharacterCount : 0;
            if (characterPickerTitleLabel != null)
            {
                string modeTag = characterPickerForZone1 ? "角色区快速聚焦" : "演播台角色选择";
                characterPickerTitleLabel.text = $"{modeTag} ({totalCount})";
            }

            if (characterPickerForZone1)
            {
                CreatePickerItemRow(
                    "[总览] 全员队列总览",
                    zone1FocusedCharIndex < 0,
                    () =>
                    {
                        FocusZone1Character(-1);
                        CloseCharacterPicker();
                    });
            }

            pickerFilteredIndices.Clear();
            if (theaterController != null)
                theaterController.GetIndicesByCategory(characterPickerCategoryFilter, pickerFilteredIndices);

            if (pickerFilteredIndices.Count == 0)
            {
                var emptyRow = Rect("EmptyHint", characterPickerContent);
                emptyRow.sizeDelta = new Vector2(0f, 34f);
                var hint = Label(emptyRow, "当前分组暂无已登记角色", 11);
                hint.color = new Color(0.62f, 0.68f, 0.75f);
                return;
            }

            for (int k = 0; k < pickerFilteredIndices.Count; k++)
            {
                int charIdx = pickerFilteredIndices[k];
                var entry = theaterController.GetCharacterEntry(charIdx);
                string catTag = PixelTheaterStageController.GetCategoryLabel(entry.category);
                bool isSelected = characterPickerForZone1
                    ? (zone1FocusedCharIndex == charIdx)
                    : (theaterController.ActiveCharacterIndex == charIdx);
                string mark = isSelected ? "● " : "";
                CreatePickerItemRow(
                    $"{mark}[{catTag}] {entry.displayName}",
                    isSelected,
                    () =>
                    {
                        if (characterPickerForZone1)
                            FocusZone1Character(charIdx);
                        else
                            TheaterSelectCharacter(charIdx);
                        CloseCharacterPicker();
                    });
            }
        }

        void CreatePickerItemRow(string text, bool selected, Action onClick)
        {
            var row = Rect("PickerItem", characterPickerContent);
            row.sizeDelta = new Vector2(0f, 28f);
            var img = row.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = selected ? Active : Inactive;
            var btn = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick());
            var lbl = Label(row, "  " + text, 12);
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.color = selected ? Color.white : new Color(0.88f, 0.92f, 0.96f);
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
                    director.focus = entry.hasZone1Focus ? entry.zone1FocusPosition : characterZoneFocus;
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
            // Cycle across [-1 (Overview), 0 .. count-1]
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

            if (zone1CharFocusTriggerLabel != null)
            {
                if (zone1FocusedCharIndex >= 0 && theaterController != null && zone1FocusedCharIndex < theaterController.CharacterCount)
                {
                    var entry = theaterController.GetCharacterEntry(zone1FocusedCharIndex);
                    zone1CharFocusTriggerLabel.text = $"聚焦: {entry.displayName}  ▼";
                }
                else
                {
                    zone1CharFocusTriggerLabel.text = "聚焦: 全员总览  ▼";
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
            EnsureSandboxUiInitialized();

            for (int i = 0; i < labStandardSections.Count; i++)
                if (labStandardSections[i] != null) labStandardSections[i].SetActive(!inTheater && !inSandbox);
            for (int i = 0; i < theaterRightSections.Count; i++)
                if (theaterRightSections[i] != null) theaterRightSections[i].SetActive(inTheater);
            if (theaterLeftPanel != null)
                theaterLeftPanel.gameObject.SetActive(hudVisible && inTheater);

            if (sandboxInteraction != null)
                sandboxInteraction.isSandboxActive = inSandbox;
            sandboxUiView?.SetActive(hudVisible && inSandbox);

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
                director.ResetOrbit();
                if (idx == 1)
                {
                    director.focus = characterCloseupFocus;
                    director.angle = PixelCameraAnglePreset.BattleCloseup;
                    director.SetZoom(PixelGrid.BattleZoom, instant: true);
                }
                else if (idx == 4)
                {
                    director.focus = theaterZoneFocus;
                    director.angle = PixelCameraAnglePreset.BattleCloseup;
                    director.SetZoom(PixelGrid.BattleZoom, instant: true);
                }
                else if (idx == 5)
                {
                    director.focus = freeSandboxFocus;
                    director.angle = PixelCameraAnglePreset.ExploreOblique;
                    director.SetZoom(1f, instant: true);
                }
                else
                {
                    director.focus = idx == 0 ? characterZoneFocus : (idx == 2 ? fansZoneFocus : envZoneFocus);
                    director.angle = PixelCameraAnglePreset.ExploreOblique;
                    director.SetZoom(1f, instant: true);
                }
            }
            RefreshUi();
        }

        void ApplyCharacterOverrides()
        {
            for (int i = 0; i < chibiRigs.Count; i++)
            {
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
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null &&
                es.currentSelectedGameObject.GetComponent<InputField>() != null)
            {
                return;
            }

            var k = Keyboard.current;
            if (k != null)
            {
                if (k.hKey.wasPressedThisFrame)
                {
                    hudVisible = !hudVisible;
                    panel.gameObject.SetActive(hudVisible);
                    if (theaterLeftPanel != null) theaterLeftPanel.gameObject.SetActive(hudVisible && zoneIndex == 4);
                    sandboxUiView?.SetActive(hudVisible && zoneIndex == 5);
                    if (!hudVisible) CloseCharacterPicker();
                }
                if (k.escapeKey.wasPressedThisFrame)
                {
                    if (characterPickerOpen) CloseCharacterPicker();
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

            if (Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + .12f;
            var v = director.VisibleSize;
            float ppm = director.WorldUnitsPerPixel > 0.0001f ? (1f / director.WorldUnitsPerPixel) : 40f;
            string styleTag = outerOutline ? "外扩8邻(旧)" : "内描边4邻";
            string zoneTag = zoneIndex == 5 ? "自由沙盒" : (zoneIndex == 4 ? "演播台" : (preset < 0 ? "自定义" : Descriptions[preset]));
            telemetry.text = $"{zoneTag}   {v.x}×{v.y} ({ppm:F0} px/m)   {styleTag}   抽帧 {fps} FPS   {director.transform.eulerAngles.x:F0}°/{director.transform.eulerAngles.y:F0}°   [H]";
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
            var t = Rect(title, targetPanel != null ? targetPanel : panel);
            t.sizeDelta = new Vector2(0, 14);
            var text = Label(t, title, 11);
            text.color = new Color(.57f, .91f, .82f);
            text.alignment = TextAnchor.MiddleLeft;
            TrackSection(t.gameObject, trackVisibility);
        }

        RectTransform Row(RectTransform targetPanel, bool trackVisibility = true, int height = 21)
        {
            var t = Rect("Options", targetPanel);
            t.sizeDelta = new Vector2(0, height);
            var group = t.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = 2; group.childControlWidth = true; group.childForceExpandWidth = true;
            TrackSection(t.gameObject, trackVisibility);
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
