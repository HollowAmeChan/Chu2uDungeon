using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Chu2uDungeon.Core;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.MapDrawing;
using Chu2uDungeon.Presentation;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// High-resolution uGUI exploration HUD decoupled from the 3D dungeon RenderTexture.
    /// Features Refrain-style collapsible top-right minimap (full-screen 3D exploration by default!)
    /// with a clean top-right icon action row (Floor Switch slot + Expand/Collapse toggle),
    /// expanding into an Etrian Odyssey pure icon-only cartography tablet with hover tooltips.
    /// </summary>
    public class DungeonExplorationHud : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private DungeonPlayerController playerController;
        [SerializeField] private FixedOriginPixelCamera pixelCamera;
        [SerializeField] private DungeonMapBoardController mapBoard;

        [Header("Refrain Collapsible Viewport & Minimap Chrome")]
        [SerializeField] private RectTransform pixelDungeonViewport;
        [SerializeField] private GameObject explorationViewportBezel;
        [SerializeField] private GameObject expandedMapDock;
        [SerializeField] private GameObject minimapFloatingDock;
        [SerializeField] private GameObject floatingToastBar;
        [SerializeField] private UnityEngine.UI.Text floatingToastLabel;
        [SerializeField] private UnityEngine.UI.Button minimapExpandBtn;
        [SerializeField] private UnityEngine.UI.Button minimapCanvasClickBtn;
        [SerializeField] private UnityEngine.UI.Button expandedCollapseBtn;
        [SerializeField] private UnityEngine.UI.Button minimapFloorBtn;
        [SerializeField] private UnityEngine.UI.Button expandedFloorBtn;
        [SerializeField] private UnityEngine.UI.Text minimapFloorLabel;
        [SerializeField] private UnityEngine.UI.Image minimapRadarOrb;
        [SerializeField] private UnityEngine.UI.Image minimapRadarFill;
        [SerializeField] private UnityEngine.UI.Text minimapRadarText;

        [Header("Header & Telemetry")]
        [SerializeField] private UnityEngine.UI.Text headerLabel;
        [SerializeField] private UnityEngine.UI.Text telemetryLabel;
        [SerializeField] private UnityEngine.UI.Text hoverInfoLabel;
        [SerializeField] private UnityEngine.UI.Text toastLabel;

        [Header("Classic 3-Stage Encounter Radar")]
        [SerializeField] private UnityEngine.UI.Image radarOrbImage;
        [SerializeField] private UnityEngine.UI.Image radarBarFillImage;
        [SerializeField] private UnityEngine.UI.Text radarTierLabel;

        [Header("Tool Mode Buttons")]
        [SerializeField] private UnityEngine.UI.Button toolBrushBtn;
        [SerializeField] private UnityEngine.UI.Button toolWallBtn;
        [SerializeField] private UnityEngine.UI.Button toolPinBtn;
        [SerializeField] private UnityEngine.UI.Button toolMemoBtn;

        [Header("Context Sub-Panels")]
        [SerializeField] private GameObject brushPalettePanel;
        [SerializeField] private GameObject wallTipPanel;
        [SerializeField] private GameObject pinPalettePanel;
        [SerializeField] private GameObject memoEditorPanel;

        [Header("Brush Swatch Buttons (Std, Safe, Hazard, Special, Eraser)")]
        [SerializeField] private UnityEngine.UI.Button[] brushButtons;

        [Header("Pin Stamp Buttons (8 Pin Types)")]
        [SerializeField] private UnityEngine.UI.Button[] pinButtons;

        [Header("Memo Editor Controls")]
        [SerializeField] private UnityEngine.UI.InputField memoInputField;
        [SerializeField] private UnityEngine.UI.Button memoSaveBtn;
        [SerializeField] private UnityEngine.UI.Button memoClearBtn;
        [SerializeField] private UnityEngine.UI.Button[] memoPresetButtons;
        [SerializeField] private string[] memoPresetTexts;

        [Header("Utility Buttons")]
        [SerializeField] private UnityEngine.UI.Button autoMapCycleBtn;
        [SerializeField] private UnityEngine.UI.Text autoMapCycleLabel;
        [SerializeField] private UnityEngine.UI.Button undoBtn;
        [SerializeField] private UnityEngine.UI.Button redoBtn;
        [SerializeField] private UnityEngine.UI.Button clearMapBtn;

        private float _radarFlashTimer;
        private GridCoord? _hoveredCell;
        private string _hoveredIconTooltip;
        private string _localOverrideToast;
        private float _localOverrideToastTimer;
        private bool _mapExpanded;
        private bool _suppressedForBattle;
        private bool _listenersWired;
        private UiHoverTooltipTrigger[] _tooltipTriggers;

        public bool IsMapExpanded => _mapExpanded;

        private static readonly Color BtnIdleColor       = new Color(0.17f, 0.21f, 0.29f, 1f);
        private static readonly Color BtnActiveColor     = new Color(0.83f, 0.85f, 0.48f, 1f); // Chu2u Lime #D4DA7B!
        private static readonly Color BtnDisabledColor   = new Color(0.11f, 0.14f, 0.19f, 0.72f);
        private static readonly Color InkDarkColor       = new Color(0.08f, 0.10f, 0.14f, 1f);
        private static readonly Color InkLightColor      = new Color(0.93f, 0.96f, 0.99f, 1f);
        private static readonly Color InkDisabledColor   = new Color(0.50f, 0.56f, 0.65f, 0.70f);

        public void ConfigureAll(
            DungeonPlayerController controller,
            FixedOriginPixelCamera cam,
            DungeonMapBoardController board,
            UnityEngine.UI.Text header,
            UnityEngine.UI.Text telemetry,
            UnityEngine.UI.Text hoverInfo,
            UnityEngine.UI.Text toast,
            UnityEngine.UI.Image radarOrb,
            UnityEngine.UI.Image radarFill,
            UnityEngine.UI.Text radarText,
            UnityEngine.UI.Button brushBtn,
            UnityEngine.UI.Button wallBtn,
            UnityEngine.UI.Button pinBtn,
            UnityEngine.UI.Button memoBtn,
            GameObject brushPanel,
            GameObject wallPanel,
            GameObject pinPanel,
            GameObject memoPanel,
            UnityEngine.UI.Button[] colorBtns,
            UnityEngine.UI.Button[] stampBtns,
            UnityEngine.UI.InputField memoInput,
            UnityEngine.UI.Button saveMemo,
            UnityEngine.UI.Button clearMemo,
            UnityEngine.UI.Button[] presetBtns,
            string[] presetStrings,
            UnityEngine.UI.Button autoMapBtn,
            UnityEngine.UI.Text autoMapLbl,
            UnityEngine.UI.Button undo,
            UnityEngine.UI.Button redo,
            UnityEngine.UI.Button clearMap)
        {
            playerController = controller;
            pixelCamera = cam;
            mapBoard = board;
            headerLabel = header;
            telemetryLabel = telemetry;
            hoverInfoLabel = hoverInfo;
            toastLabel = toast;
            radarOrbImage = radarOrb;
            radarBarFillImage = radarFill;
            radarTierLabel = radarText;
            toolBrushBtn = brushBtn;
            toolWallBtn = wallBtn;
            toolPinBtn = pinBtn;
            toolMemoBtn = memoBtn;
            brushPalettePanel = brushPanel;
            wallTipPanel = wallPanel;
            pinPalettePanel = pinPanel;
            memoEditorPanel = memoPanel;
            brushButtons = colorBtns;
            pinButtons = stampBtns;
            memoInputField = memoInput;
            memoSaveBtn = saveMemo;
            memoClearBtn = clearMemo;
            memoPresetButtons = presetBtns;
            memoPresetTexts = presetStrings;
            autoMapCycleBtn = autoMapBtn;
            autoMapCycleLabel = autoMapLbl;
            undoBtn = undo;
            redoBtn = redo;
            clearMapBtn = clearMap;
        }

        public void ConfigureCollapsibleMinimap(
            RectTransform viewportRt,
            GameObject viewportBezel,
            GameObject rightExpandedDock,
            GameObject miniDock,
            GameObject miniToastBar,
            UnityEngine.UI.Text miniToastLbl,
            UnityEngine.UI.Button miniExpandBtn,
            UnityEngine.UI.Button miniCanvasBtn,
            UnityEngine.UI.Button collapseBtn,
            UnityEngine.UI.Button miniFloorBtn,
            UnityEngine.UI.Button expFloorBtn,
            UnityEngine.UI.Text miniFloorLbl,
            UnityEngine.UI.Image miniRadarOrb,
            UnityEngine.UI.Image miniRadarFill,
            UnityEngine.UI.Text miniRadarTxt)
        {
            pixelDungeonViewport = viewportRt;
            explorationViewportBezel = viewportBezel;
            expandedMapDock = rightExpandedDock;
            minimapFloatingDock = miniDock;
            floatingToastBar = miniToastBar;
            floatingToastLabel = miniToastLbl;
            minimapExpandBtn = miniExpandBtn;
            minimapCanvasClickBtn = miniCanvasBtn;
            expandedCollapseBtn = collapseBtn;
            minimapFloorBtn = miniFloorBtn;
            expandedFloorBtn = expFloorBtn;
            minimapFloorLabel = miniFloorLbl;
            minimapRadarOrb = miniRadarOrb;
            minimapRadarFill = miniRadarFill;
            minimapRadarText = miniRadarTxt;
        }

        public void SetMapExpanded(bool expanded)
        {
            _mapExpanded = expanded;
            _hoveredIconTooltip = null;
            if (!expanded) _hoveredCell = null;
            ApplyExplorationLayout();
        }

        public void ToggleMapExpanded()
        {
            SetMapExpanded(!_mapExpanded);
        }

        public void SetSuppressedForBattle(bool suppressed)
        {
            _suppressedForBattle = suppressed;
            ApplyExplorationLayout();
        }

        private void ApplyExplorationLayout()
        {
            if (playerController != null) playerController.SuppressExploreZoomForMap = _mapExpanded;
            if (_suppressedForBattle)
            {
                if (expandedMapDock != null) expandedMapDock.SetActive(false);
                if (explorationViewportBezel != null) explorationViewportBezel.SetActive(false);
                if (minimapFloatingDock != null) minimapFloatingDock.SetActive(false);
                if (floatingToastBar != null) floatingToastBar.SetActive(false);
                if (pixelDungeonViewport != null)
                {
                    pixelDungeonViewport.anchorMin = Vector2.zero;
                    pixelDungeonViewport.anchorMax = Vector2.one;
                    pixelDungeonViewport.offsetMin = Vector2.zero;
                    pixelDungeonViewport.offsetMax = Vector2.zero;
                }
                return;
            }

            if (expandedMapDock != null) expandedMapDock.SetActive(_mapExpanded);
            // Floating map NEVER squeezes or hides the full-screen 3D viewport!
            if (explorationViewportBezel != null) explorationViewportBezel.SetActive(false);
            if (minimapFloatingDock != null) minimapFloatingDock.SetActive(!_mapExpanded);
            if (floatingToastBar != null) floatingToastBar.SetActive(!_mapExpanded);

            if (pixelDungeonViewport != null)
            {
                pixelDungeonViewport.anchorMin = Vector2.zero;
                pixelDungeonViewport.anchorMax = Vector2.one;
                pixelDungeonViewport.offsetMin = Vector2.zero;
                pixelDungeonViewport.offsetMax = Vector2.zero;
            }
        }

        private void OnEnable()
        {
            if (playerController != null)
            {
                playerController.OnStateChanged += HandleStateChanged;
                playerController.OnFloorChanged += HandleFloorChanged;
                playerController.OnRandomEncounterTriggered += HandleRandomEncounter;
            }
            if (mapBoard != null)
            {
                mapBoard.OnHoverChanged += HandleHoverChanged;
                mapBoard.OnMemoCellSelected += HandleMemoCellSelected;
                mapBoard.OnToolStateChanged += RefreshToolbarHighlights;
            }
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.OnStateChanged -= HandleStateChanged;
                playerController.OnFloorChanged -= HandleFloorChanged;
                playerController.OnRandomEncounterTriggered -= HandleRandomEncounter;
            }
            if (mapBoard != null)
            {
                mapBoard.OnHoverChanged -= HandleHoverChanged;
                mapBoard.OnMemoCellSelected -= HandleMemoCellSelected;
                mapBoard.OnToolStateChanged -= RefreshToolbarHighlights;
            }
        }

        private void Start()
        {
            WireButtonsOnce();
            WireTooltipTriggers();
            ApplyExplorationLayout();
            RefreshToolbarHighlights();
            RefreshAll(playerController != null ? playerController.LastToast : string.Empty);
        }

        private void LateUpdate()
        {
            if (playerController != null && memoInputField != null)
            {
                playerController.SuppressKeyboardInput = _mapExpanded && memoInputField.isFocused;
            }

            // M toggles cartography. Tab keeps its map shortcut in legacy single-floor scenes.
            if (!_suppressedForBattle && (playerController == null || !playerController.IsInputSuppressed))
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.mKey.wasPressedThisFrame || (kb.tabKey.wasPressedThisFrame && playerController?.CanSwitchFloors != true))
                    {
                        ToggleMapExpanded();
                    }
                    else if (_mapExpanded && kb.escapeKey.wasPressedThisFrame)
                    {
                        SetMapExpanded(false);
                    }
                }
            }

            if (_radarFlashTimer > 0f)
            {
                _radarFlashTimer = Mathf.Max(0f, _radarFlashTimer - Time.unscaledDeltaTime);
            }
            if (_localOverrideToastTimer > 0f)
            {
                _localOverrideToastTimer = Mathf.Max(0f, _localOverrideToastTimer - Time.unscaledDeltaTime);
                if (_localOverrideToastTimer <= 0f) _localOverrideToast = null;
            }

            // Drive live map texture + arrow/FOE blips even while expanded panel is collapsed!
            if (!_suppressedForBattle)
            {
                mapBoard?.ForceSyncOverlays();
            }

            string activeToast = !string.IsNullOrEmpty(_localOverrideToast)
                ? _localOverrideToast
                : (playerController != null ? playerController.LastToast : string.Empty);
            RefreshAll(activeToast);
        }

        private void WireTooltipTriggers()
        {
            if (_tooltipTriggers != null)
            {
                for (int i = 0; i < _tooltipTriggers.Length; i++)
                {
                    if (_tooltipTriggers[i] != null) _tooltipTriggers[i].OnHoverTooltip -= HandleIconTooltip;
                }
            }
            _tooltipTriggers = GetComponentsInChildren<UiHoverTooltipTrigger>(true);
            for (int i = 0; i < _tooltipTriggers.Length; i++)
            {
                _tooltipTriggers[i].OnHoverTooltip += HandleIconTooltip;
            }
        }

        private void HandleIconTooltip(string tip)
        {
            _hoveredIconTooltip = tip;
            RefreshHoverInfo();
        }

        private void ShowLocalToast(string msg, float duration = 3.2f)
        {
            _localOverrideToast = msg;
            _localOverrideToastTimer = duration;
        }

        private void WireButtonsOnce()
        {
            if (_listenersWired) return;
            _listenersWired = true;

            if (minimapExpandBtn != null)      minimapExpandBtn.onClick.AddListener(() => SetMapExpanded(true));
            if (minimapCanvasClickBtn != null) minimapCanvasClickBtn.onClick.AddListener(() => SetMapExpanded(true));
            if (expandedCollapseBtn != null)   expandedCollapseBtn.onClick.AddListener(() => SetMapExpanded(false));
            if (minimapFloorBtn != null)       minimapFloorBtn.onClick.AddListener(SwitchFloor);
            if (expandedFloorBtn != null)      expandedFloorBtn.onClick.AddListener(SwitchFloor);

            if (toolBrushBtn != null) toolBrushBtn.onClick.AddListener(() => { mapBoard?.SetTool(MapToolMode.FloorBrush); RefreshToolbarHighlights(); });
            if (toolWallBtn != null)  toolWallBtn.onClick.AddListener(() => { mapBoard?.SetTool(MapToolMode.WallPen); RefreshToolbarHighlights(); });
            if (toolPinBtn != null)   toolPinBtn.onClick.AddListener(() => { mapBoard?.SetTool(MapToolMode.PinStamp); RefreshToolbarHighlights(); });
            if (toolMemoBtn != null)  toolMemoBtn.onClick.AddListener(() =>
            {
                mapBoard?.SetTool(MapToolMode.MemoNote);
                if (mapBoard != null && !mapBoard.SelectedMemoCell.HasValue && playerController?.Model != null)
                {
                    mapBoard.SelectMemoCell(playerController.Model.PlayerCoord);
                }
                RefreshToolbarHighlights();
            });

            if (brushButtons != null)
            {
                MapPaintColor[] brushMap =
                {
                    MapPaintColor.FloorStandard,
                    MapPaintColor.FloorSafe,
                    MapPaintColor.FloorHazard,
                    MapPaintColor.FloorSpecial,
                    MapPaintColor.None
                };
                for (int i = 0; i < brushButtons.Length && i < brushMap.Length; i++)
                {
                    MapPaintColor col = brushMap[i];
                    if (brushButtons[i] != null)
                    {
                        brushButtons[i].onClick.AddListener(() =>
                        {
                            mapBoard?.SetPaintColor(col);
                            RefreshToolbarHighlights();
                        });
                    }
                }
            }

            if (pinButtons != null)
            {
                MapPinType[] pinMap =
                {
                    MapPinType.Door,
                    MapPinType.OneWayShortcut,
                    MapPinType.TreasureClosed,
                    MapPinType.TreasureOpened,
                    MapPinType.Stairs,
                    MapPinType.FoeMarker,
                    MapPinType.EventExclamation,
                    MapPinType.GatherPoint
                };
                for (int i = 0; i < pinButtons.Length && i < pinMap.Length; i++)
                {
                    MapPinType pin = pinMap[i];
                    if (pinButtons[i] != null)
                    {
                        pinButtons[i].onClick.AddListener(() =>
                        {
                            mapBoard?.SetPinType(pin);
                            RefreshToolbarHighlights();
                        });
                    }
                }
            }

            if (memoSaveBtn != null)  memoSaveBtn.onClick.AddListener(CommitCurrentMemo);
            if (memoClearBtn != null) memoClearBtn.onClick.AddListener(ClearCurrentMemo);
            if (memoInputField != null)
            {
                memoInputField.onSubmit.AddListener(_ => CommitCurrentMemo());
            }

            if (memoPresetButtons != null && memoPresetTexts != null)
            {
                for (int i = 0; i < memoPresetButtons.Length && i < memoPresetTexts.Length; i++)
                {
                    string preset = memoPresetTexts[i];
                    if (memoPresetButtons[i] != null)
                    {
                        memoPresetButtons[i].onClick.AddListener(() =>
                        {
                            if (memoInputField != null) memoInputField.text = preset;
                            CommitCurrentMemo();
                        });
                    }
                }
            }

            if (autoMapCycleBtn != null) autoMapCycleBtn.onClick.AddListener(CycleAutoMapMode);
            if (undoBtn != null)         undoBtn.onClick.AddListener(() => { playerController?.MapModel?.Undo(); RefreshToolbarHighlights(); });
            if (redoBtn != null)         redoBtn.onClick.AddListener(() => { playerController?.MapModel?.Redo(); RefreshToolbarHighlights(); });
            if (clearMapBtn != null)     clearMapBtn.onClick.AddListener(() =>
            {
                if (playerController?.MapModel != null)
                {
                    playerController.MapModel.ClearAllManualMarks(recordUndo: true);
                    playerController.MapModel.ApplyAutoMapUnderfoot(playerController.Model);
                    RefreshToolbarHighlights();
                }
            });
        }

        private void CommitCurrentMemo()
        {
            if (playerController?.MapModel == null || mapBoard == null) return;
            GridCoord target = mapBoard.SelectedMemoCell ?? playerController.Model.PlayerCoord;
            string text = memoInputField != null ? memoInputField.text : string.Empty;
            playerController.MapModel.SetMemo(target, text, recordUndo: true);
            RefreshHoverInfo();
        }

        private void ClearCurrentMemo()
        {
            if (memoInputField != null) memoInputField.text = string.Empty;
            CommitCurrentMemo();
        }

        private void CycleAutoMapMode()
        {
            var map = playerController?.MapModel;
            if (map == null) return;

            map.AutoMapMode = (AutoMapMode)(((int)map.AutoMapMode + 1) % 3);
            if (map.AutoMapMode != AutoMapMode.Off && playerController.Model != null)
            {
                map.ApplyAutoMapUnderfoot(playerController.Model);
            }
            RefreshToolbarHighlights();
        }

        private void SwitchFloor()
        {
            if (!_suppressedForBattle && memoInputField?.isFocused != true)
                playerController?.ToggleNextFloor();
        }

        private void HandleFloorChanged(int index)
        {
            _localOverrideToast = null;
            _localOverrideToastTimer = 0f;
            mapBoard?.ForceSyncOverlays();
            if (memoInputField != null)
            {
                GridCoord? selected = mapBoard?.SelectedMemoCell;
                memoInputField.SetTextWithoutNotify(selected.HasValue
                    ? playerController.MapModel.GetCell(selected.Value).Memo ?? string.Empty
                    : string.Empty);
            }
            RefreshToolbarHighlights();
            RefreshHoverInfo();
        }

        private void HandleStateChanged(string toast)
        {
            RefreshAll(toast);
        }

        private void HandleRandomEncounter(int encounterCount)
        {
            _radarFlashTimer = 1.4f;
        }

        private void HandleHoverChanged(GridCoord? coord)
        {
            _hoveredCell = coord;
            RefreshHoverInfo();
        }

        private void HandleMemoCellSelected(GridCoord coord)
        {
            if (playerController?.MapModel == null || memoInputField == null) return;
            memoInputField.text = playerController.MapModel.GetCell(coord).Memo ?? string.Empty;
            RefreshHoverInfo();
        }

        private void RefreshToolbarHighlights()
        {
            MapToolMode tool = mapBoard != null ? mapBoard.ActiveTool : MapToolMode.FloorBrush;

            SetToolTabVisual(toolBrushBtn, tool == MapToolMode.FloorBrush);
            SetToolTabVisual(toolWallBtn,  tool == MapToolMode.WallPen);
            SetToolTabVisual(toolPinBtn,   tool == MapToolMode.PinStamp);
            SetToolTabVisual(toolMemoBtn,  tool == MapToolMode.MemoNote);

            if (brushPalettePanel != null) brushPalettePanel.SetActive(tool == MapToolMode.FloorBrush);
            if (wallTipPanel != null)      wallTipPanel.SetActive(tool == MapToolMode.WallPen);
            if (pinPalettePanel != null)   pinPalettePanel.SetActive(tool == MapToolMode.PinStamp);
            if (memoEditorPanel != null)   memoEditorPanel.SetActive(tool == MapToolMode.MemoNote);

            if (brushButtons != null && mapBoard != null)
            {
                MapPaintColor[] brushMap =
                {
                    MapPaintColor.FloorStandard,
                    MapPaintColor.FloorSafe,
                    MapPaintColor.FloorHazard,
                    MapPaintColor.FloorSpecial,
                    MapPaintColor.None
                };
                for (int i = 0; i < brushButtons.Length && i < brushMap.Length; i++)
                {
                    bool active = tool == MapToolMode.FloorBrush && mapBoard.ActiveColor == brushMap[i];
                    SetOutlineActive(brushButtons[i], active);
                }
            }

            if (pinButtons != null && mapBoard != null)
            {
                MapPinType[] pinMap =
                {
                    MapPinType.Door,
                    MapPinType.OneWayShortcut,
                    MapPinType.TreasureClosed,
                    MapPinType.TreasureOpened,
                    MapPinType.Stairs,
                    MapPinType.FoeMarker,
                    MapPinType.EventExclamation,
                    MapPinType.GatherPoint
                };
                for (int i = 0; i < pinButtons.Length && i < pinMap.Length; i++)
                {
                    bool active = tool == MapToolMode.PinStamp && mapBoard.ActivePin == pinMap[i];
                    SetButtonTint(pinButtons[i], active ? new Color(0.28f, 0.36f, 0.26f, 1f) : BtnIdleColor);
                    SetOutlineActive(pinButtons[i], active);
                }
            }

            var map = playerController?.MapModel;
            if (map != null)
            {
                string autoModeDesc = map.AutoMapMode switch
                {
                    AutoMapMode.UnderfootFloorOnly     => "自动绘测：仅脚底地板（点击切换）",
                    AutoMapMode.UnderfootFloorAndWalls => "自动绘测：脚底地板 + 相邻墙（点击切换）",
                    _                                  => "自动绘测：已关闭（纯手绘模式 · 点击切换）"
                };

                if (autoMapCycleLabel != null)
                {
                    autoMapCycleLabel.text = map.AutoMapMode switch
                    {
                        AutoMapMode.UnderfootFloorOnly     => "自动: 仅脚底",
                        AutoMapMode.UnderfootFloorAndWalls => "自动: 脚底+墙",
                        _                                  => "自动: 关闭"
                    };
                }

                if (autoMapCycleBtn != null)
                {
                    Color bgCol = map.AutoMapMode switch
                    {
                        AutoMapMode.UnderfootFloorAndWalls => new Color(0.20f, 0.30f, 0.22f, 1f),
                        AutoMapMode.UnderfootFloorOnly     => new Color(0.16f, 0.26f, 0.36f, 1f),
                        _                                  => BtnIdleColor
                    };
                    Color iconCol = map.AutoMapMode switch
                    {
                        AutoMapMode.UnderfootFloorAndWalls => BtnActiveColor,
                        AutoMapMode.UnderfootFloorOnly     => new Color(0.46f, 0.86f, 1f, 1f),
                        _                                  => InkDisabledColor
                    };
                    SetButtonTint(autoMapCycleBtn, bgCol);
                    var iconT = autoMapCycleBtn.transform.Find("Icon");
                    if (iconT != null)
                    {
                        var iconImg = iconT.GetComponent<UnityEngine.UI.Image>();
                        if (iconImg != null) iconImg.color = iconCol;
                    }
                    var tipComp = autoMapCycleBtn.GetComponent<UiHoverTooltipTrigger>();
                    if (tipComp != null) tipComp.TooltipText = autoModeDesc;
                }
            }
        }

        private void RefreshAll(string toast)
        {
            if (playerController == null || playerController.Model == null) return;
            var m = playerController.Model;
            var radar = playerController.RadarModel;
            int dangerLv = radar != null ? radar.DangerLevel : 1;
            string gridTag = FormatRulerCoord(m.PlayerCoord, m.Height);

            var asset = playerController.ActiveFloorAsset;
            string floorName = asset != null && !string.IsNullOrEmpty(asset.FloorDisplayName)
                ? asset.FloorDisplayName
                : (playerController.ActiveFloorIndex == 1 ? "2A 温室/2B 实验室" : "0F 卧室 / 1F 公司");
            string safeTag = playerController.IsCurrentFloorSafe ? "安全·自由编队" : $"Lv.{dangerLv} 锁阵";
            string floorTitle = $"{floorName} [{safeTag}]";
            if (headerLabel != null) headerLabel.text = floorTitle;
            if (minimapFloorLabel != null) minimapFloorLabel.text = floorTitle;
            bool canSwitch = playerController.CanSwitchFloors && !playerController.IsInputSuppressed && !_suppressedForBattle;
            if (minimapFloorBtn != null) minimapFloorBtn.interactable = canSwitch;
            if (expandedFloorBtn != null) expandedFloorBtn.interactable = canSwitch;

            if (telemetryLabel != null)
            {
                string res = pixelCamera != null
                    ? ($"{pixelCamera.VisibleSize.x}×{pixelCamera.VisibleSize.y}")
                    : "---";
                telemetryLabel.text = $"{gridTag} ({m.PlayerCoord.X},{m.PlayerCoord.Y}) · {m.PlayerFacing.ToShortLabel()} · T:{m.TurnCount} · {res}";
            }

            // Classic 3-stage Encounter Radar refresh (synced to BOTH Expanded Dock AND Compact Top-Right Minimap!)
            if (radar != null)
            {
                EncounterDangerTier tier = radar.CurrentTier;
                Color tierColor = dangerLv <= 0
                    ? new Color(0.46f, 0.82f, 0.96f, 1f)
                    : tier switch
                    {
                        EncounterDangerTier.DangerRed     => Chu2uPalette.RadarDangerRed,
                        EncounterDangerTier.CautionYellow => Chu2uPalette.RadarWarnYellow,
                        _                                 => Chu2uPalette.RadarSafeGreen
                    };

                float pulseSpeed = tier switch
                {
                    EncounterDangerTier.DangerRed     => 9.0f,
                    EncounterDangerTier.CautionYellow => 4.2f,
                    _                                 => 1.6f
                };

                if (_radarFlashTimer > 0f)
                {
                    float flash = Mathf.Abs(Mathf.Sin(_radarFlashTimer * 18f));
                    tierColor = Color.Lerp(Chu2uPalette.RadarDangerRed, Color.white, flash);
                }

                float orbScale = 0.93f + 0.09f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
                float fill = _radarFlashTimer > 0f ? 1f : Mathf.Clamp01(radar.NormalizedFill);

                ApplyRadarVisuals(radarOrbImage, radarBarFillImage, tierColor, orbScale, fill);
                ApplyRadarVisuals(minimapRadarOrb, minimapRadarFill, tierColor, orbScale, fill);

                if (radarTierLabel != null)
                {
                    radarTierLabel.color = tierColor;
                    radarTierLabel.text = _radarFlashTimer > 0f
                        ? "[雷达] 附近刷出游荡怪!"
                        : dangerLv <= 0
                            ? "雷达: 安全区 (0%)"
                            : tier switch
                            {
                                EncounterDangerTier.DangerRed     => $"雷达: 危险 ({radar.DangerValue}%)",
                                EncounterDangerTier.CautionYellow => $"雷达: 警戒 ({radar.DangerValue}%)",
                                _                                 => $"雷达: 安全 ({radar.DangerValue}%)"
                            };
                }

                if (minimapRadarText != null)
                {
                    minimapRadarText.color = tierColor;
                    minimapRadarText.text = _radarFlashTimer > 0f
                        ? "刷怪!"
                        : $"{radar.DangerValue}% · {gridTag}";
                }
            }

            // History buttons enabled/disabled tint
            var map = playerController.MapModel;
            if (map != null)
            {
                if (undoBtn != null)
                {
                    undoBtn.interactable = map.CanUndo;
                    SetUtilityButtonState(undoBtn, map.CanUndo);
                }
                if (redoBtn != null)
                {
                    redoBtn.interactable = map.CanRedo;
                    SetUtilityButtonState(redoBtn, map.CanRedo);
                }
            }

            RefreshHoverInfo();

            if (toastLabel != null)
            {
                toastLabel.text = toast;
            }
            if (floatingToastLabel != null)
            {
                string modeSuffix = playerController.IsCurrentFloorSafe ? "0F 安全区 · [P] 4+4编队/融合" : "迷宫探索 · [1~4] 切领队 · [P] 队伍";
                floatingToastLabel.text = string.IsNullOrEmpty(toast)
                    ? $"{gridTag} · {m.PlayerFacing.ToShortLabel()} · {modeSuffix} · [M] 地图"
                    : toast;
            }
        }

        private static void ApplyRadarVisuals(UnityEngine.UI.Image orb, UnityEngine.UI.Image fillImg, Color col, float orbScale, float fill)
        {
            if (orb != null)
            {
                orb.color = col;
                orb.rectTransform.localScale = Vector3.one * orbScale;
            }
            if (fillImg != null)
            {
                fillImg.color = col;
                if (fillImg.type == UnityEngine.UI.Image.Type.Filled)
                {
                    fillImg.fillAmount = fill;
                }
                else
                {
                    var rt = fillImg.rectTransform;
                    rt.anchorMax = new Vector2(fill, 1f);
                }
            }
        }

        private void RefreshHoverInfo()
        {
            if (hoverInfoLabel == null || playerController?.MapModel == null) return;

            if (!string.IsNullOrEmpty(_hoveredIconTooltip))
            {
                hoverInfoLabel.text = _hoveredIconTooltip;
                return;
            }

            GridCoord? focus = _hoveredCell ?? mapBoard?.SelectedMemoCell;
            if (!focus.HasValue)
            {
                hoverInfoLabel.text = "左键绘制 · 右键擦除 · 悬停图标查看功能说明 · [M] 收起小地图";
                return;
            }

            var c = focus.Value;
            var cell = playerController.MapModel.GetCell(c);
            string rulerTag = FormatRulerCoord(c, playerController.Model != null ? playerController.Model.Height : 12);
            string pinTag = cell.Pin == MapPinType.None ? string.Empty : $" [{GetPinShortName(cell.Pin)}]";
            string memoPart = string.IsNullOrEmpty(cell.Memo) ? "（无备注）" : $" 备注：{cell.Memo}";
            hoverInfoLabel.text = $"格 {rulerTag} ({c.X},{c.Y}){pinTag}{memoPart}";
        }

        private static string FormatRulerCoord(GridCoord c, int mapHeight)
        {
            int rowIdx = Mathf.Clamp((mapHeight - 1) - c.Y, 0, 25);
            char rowLetter = (char)('A' + rowIdx);
            return $"{rowLetter}{c.X + 1}";
        }

        private static string GetPinShortName(MapPinType pin)
        {
            switch (pin)
            {
                case MapPinType.Door:             return "门";
                case MapPinType.OneWayShortcut:   return "单向捷径";
                case MapPinType.TreasureClosed:   return "宝箱";
                case MapPinType.TreasureOpened:   return "已开宝箱";
                case MapPinType.Stairs:           return "楼梯";
                case MapPinType.FoeMarker:        return "FOE";
                case MapPinType.EventExclamation: return "事件!";
                case MapPinType.GatherPoint:      return "信标";
                default:                          return string.Empty;
            }
        }

        private static void SetButtonTint(UnityEngine.UI.Button btn, Color col)
        {
            if (btn == null) return;
            var img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img != null) img.color = col;
        }

        private static void SetToolTabVisual(UnityEngine.UI.Button btn, bool active)
        {
            if (btn == null) return;
            SetButtonTint(btn, active ? BtnActiveColor : BtnIdleColor);
            Color fg = active ? InkDarkColor : InkLightColor;
            var txt = btn.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (txt != null) txt.color = fg;
            var iconTransform = btn.transform.Find("Icon");
            if (iconTransform != null)
            {
                var iconImg = iconTransform.GetComponent<UnityEngine.UI.Image>();
                if (iconImg != null) iconImg.color = fg;
            }
        }

        private static void SetUtilityButtonState(UnityEngine.UI.Button btn, bool enabled)
        {
            if (btn == null) return;
            SetButtonTint(btn, enabled ? BtnIdleColor : BtnDisabledColor);
            Color fg = enabled ? InkLightColor : InkDisabledColor;
            var txt = btn.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (txt != null) txt.color = fg;
            var iconTransform = btn.transform.Find("Icon");
            if (iconTransform != null)
            {
                var iconImg = iconTransform.GetComponent<UnityEngine.UI.Image>();
                if (iconImg != null) iconImg.color = fg;
            }
        }

        private static void SetOutlineActive(UnityEngine.UI.Button btn, bool active)
        {
            if (btn == null) return;
            var outline = btn.GetComponent<UnityEngine.UI.Outline>();
            if (outline != null) outline.enabled = active;
        }
    }
}
