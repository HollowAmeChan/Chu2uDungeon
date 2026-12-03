using UnityEngine;
using UnityEngine.UI;
using Chu2uDungeon.Core;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.MapDrawing;
using Chu2uDungeon.Presentation;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// High-resolution uGUI exploration HUD decoupled from the low-res 3D pixel dungeon RenderTexture.
    /// Hosts:
    /// - Floor header & compact telemetry
    /// - Classic Etrian Odyssey 3-stage Encounter Radar (SafeGreen -> CautionYellow -> DangerRed)
    /// - Full Etrian Odyssey cartography toolbar (4 floor brushes + eraser, wall pen, 8 pins, memo editor, auto-map mode, undo/redo)
    /// - Hover memo preview & event toast bar
    /// </summary>
    public class DungeonExplorationHud : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private DungeonPlayerController playerController;
        [SerializeField] private FixedOriginPixelCamera pixelCamera;
        [SerializeField] private DungeonMapBoardController mapBoard;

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
        private bool _listenersWired;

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

        private void OnEnable()
        {
            if (playerController != null)
            {
                playerController.OnStateChanged += HandleStateChanged;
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
            RefreshToolbarHighlights();
            RefreshAll(playerController != null ? playerController.LastToast : string.Empty);
        }

        private void LateUpdate()
        {
            if (playerController != null && memoInputField != null)
            {
                playerController.SuppressKeyboardInput = memoInputField.isFocused;
            }

            if (_radarFlashTimer > 0f)
            {
                _radarFlashTimer = Mathf.Max(0f, _radarFlashTimer - Time.unscaledDeltaTime);
            }

            RefreshAll(playerController != null ? playerController.LastToast : string.Empty);
        }

        private void WireButtonsOnce()
        {
            if (_listenersWired) return;
            _listenersWired = true;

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
            if (autoMapCycleLabel != null && map != null)
            {
                autoMapCycleLabel.text = map.AutoMapMode switch
                {
                    AutoMapMode.UnderfootFloorOnly     => "自动: 仅脚底",
                    AutoMapMode.UnderfootFloorAndWalls => "自动: 脚底+墙",
                    _                                  => "自动: 关闭"
                };
            }
        }

        private void RefreshAll(string toast)
        {
            if (playerController == null || playerController.Model == null) return;
            var m = playerController.Model;

            if (headerLabel != null)
            {
                headerLabel.text = "CHU2U OS · 1F 异常信号中庭";
            }

            if (telemetryLabel != null)
            {
                string res = pixelCamera != null
                    ? (pixelCamera.IsNativeHdMode ? $"HD {pixelCamera.PixelWidth}x{pixelCamera.PixelHeight}" : $"PX {pixelCamera.PixelWidth}x{pixelCamera.PixelHeight}")
                    : "---";
                string gridTag = FormatRulerCoord(m.PlayerCoord, m.Height);
                telemetryLabel.text = $"{gridTag} ({m.PlayerCoord.X},{m.PlayerCoord.Y}) · {m.PlayerFacing.ToShortLabel()} · T:{m.TurnCount} · {res}";
            }

            // Classic 3-stage Encounter Radar refresh
            var radar = playerController.RadarModel;
            if (radar != null)
            {
                EncounterDangerTier tier = radar.CurrentTier;
                Color tierColor = tier switch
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
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * pulseSpeed);

                if (_radarFlashTimer > 0f)
                {
                    float flash = Mathf.Abs(Mathf.Sin(_radarFlashTimer * 18f));
                    tierColor = Color.Lerp(Chu2uPalette.RadarDangerRed, Color.white, flash);
                    pulse = 1.15f;
                }

                if (radarOrbImage != null)
                {
                    radarOrbImage.color = tierColor;
                    radarOrbImage.rectTransform.localScale = Vector3.one * (0.93f + 0.09f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
                }

                if (radarBarFillImage != null)
                {
                    radarBarFillImage.color = tierColor;
                    float fill = _radarFlashTimer > 0f ? 1f : Mathf.Clamp01(radar.NormalizedFill);
                    if (radarBarFillImage.type == UnityEngine.UI.Image.Type.Filled)
                    {
                        radarBarFillImage.fillAmount = fill;
                    }
                    else
                    {
                        var rt = radarBarFillImage.rectTransform;
                        rt.anchorMax = new Vector2(fill, 1f);
                    }
                }

                if (radarTierLabel != null)
                {
                    radarTierLabel.color = tierColor;
                    radarTierLabel.text = _radarFlashTimer > 0f
                        ? "[雷达] 附近刷出游荡怪!"
                        : tier switch
                        {
                            EncounterDangerTier.DangerRed     => $"雷达: 危险 ({radar.DangerValue}%)",
                            EncounterDangerTier.CautionYellow => $"雷达: 警戒 ({radar.DangerValue}%)",
                            _                                 => $"雷达: 安全 ({radar.DangerValue}%)"
                        };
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
        }

        private void RefreshHoverInfo()
        {
            if (hoverInfoLabel == null || playerController?.MapModel == null) return;

            GridCoord? focus = _hoveredCell ?? mapBoard?.SelectedMemoCell;
            if (!focus.HasValue)
            {
                hoverInfoLabel.text = "地图提示：左键涂色/画墙/放图钉，右键擦除（远方宝箱需手动标记！）";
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
