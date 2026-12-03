using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Chu2uDungeon.Dungeon;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Modern UI Toolkit (CreateGUI) 2D grid dungeon editor for painting floors, sight-through chasms,
    /// N/E/S/W thin wall edges, one-way shortcuts, doors, chests, stairs, and start coordinates.
    /// </summary>
    public class DungeonFloorEditorWindow : EditorWindow
    {
        private enum PaintTool
        {
            FloorWarm,
            FloorMint,
            FloorChasm,
            FloorVoid,
            WallNorth,
            WallEast,
            WallSouth,
            WallWest,
            ShortcutNorth,
            DoorNorth,
            PropChest,
            PropBeacon,
            PropStairs,
            PropFoe,
            PropClear,
            SetStart
        }

        private const string StyleSheetPath = "Assets/_Project/Scripts/Editor/DungeonFloorEditorWindow.uss";
        private const string DefaultFloorPath = "Assets/_Project/Data/Floor01_SignalAtrium.asset";

        private DungeonFloorAsset _asset;
        private PaintTool _activeTool = PaintTool.FloorWarm;
        private VisualElement _gridContainer;
        private VisualElement _toolBar;

        [MenuItem("Chu2uDungeon/M1/2D Dungeon Floor Editor")]
        public static void ShowWindow()
        {
            var win = GetWindow<DungeonFloorEditorWindow>();
            win.titleContent = new GUIContent("Chu2u 2D Floor Editor");
            win.minSize = new Vector2(620f, 560f);
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            root.AddToClassList("editor-root");

            var uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);
            if (uss != null) root.styleSheets.Add(uss);

            if (_asset == null)
            {
                _asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(DefaultFloorPath);
            }

            var title = new Label("Chu2uDungeon :: 2D 网格迷宫编辑器 (UI Toolkit)");
            title.AddToClassList("section-title");
            root.Add(title);

            var topBar = new VisualElement();
            topBar.AddToClassList("toolbar-row");

            var assetField = new ObjectField("Floor Asset")
            {
                objectType = typeof(DungeonFloorAsset),
                value = _asset
            };
            assetField.AddToClassList("toolbar-item");
            assetField.RegisterValueChangedCallback(evt =>
            {
                _asset = evt.newValue as DungeonFloorAsset;
                RebuildGrid();
            });
            topBar.Add(assetField);

            var rebuildBtn = new Button(() =>
            {
                if (_asset != null)
                {
                    EditorUtility.SetDirty(_asset);
                    AssetDatabase.SaveAssets();
                }
                DungeonFloor01Builder.RebuildSceneFromExistingAsset();
            })
            {
                text = "Save & Rebuild 3D Scene"
            };
            rebuildBtn.AddToClassList("toolbar-item");
            topBar.Add(rebuildBtn);
            root.Add(topBar);

            var hint = new Label("点击格子即可刷地板/裂隙/切换薄墙与道具；N 朝上（北），S 朝下（南侧自动切矮不挡主角）。");
            hint.AddToClassList("hint-label");
            root.Add(hint);

            _toolBar = new VisualElement();
            _toolBar.AddToClassList("toolbar-row");
            root.Add(_toolBar);
            RebuildToolButtons();

            var scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            scroll.AddToClassList("grid-scroll");
            _gridContainer = new VisualElement();
            scroll.Add(_gridContainer);
            root.Add(scroll);

            RebuildGrid();
        }

        private void RebuildToolButtons()
        {
            if (_toolBar == null) return;
            _toolBar.Clear();

            void AddToolBtn(string label, PaintTool tool)
            {
                var btn = new Button(() =>
                {
                    _activeTool = tool;
                    RebuildToolButtons();
                })
                {
                    text = label
                };
                btn.AddToClassList("toolbar-item");
                if (_activeTool == tool) btn.AddToClassList("tool-active");
                _toolBar.Add(btn);
            }

            AddToolBtn("暖砖", PaintTool.FloorWarm);
            AddToolBtn("薄荷砖", PaintTool.FloorMint);
            AddToolBtn("透视裂隙", PaintTool.FloorChasm);
            AddToolBtn("擦空Void", PaintTool.FloorVoid);
            AddToolBtn("北墙", PaintTool.WallNorth);
            AddToolBtn("东墙", PaintTool.WallEast);
            AddToolBtn("南墙", PaintTool.WallSouth);
            AddToolBtn("西墙", PaintTool.WallWest);
            AddToolBtn("北单向捷径", PaintTool.ShortcutNorth);
            AddToolBtn("北门", PaintTool.DoorNorth);
            AddToolBtn("宝箱", PaintTool.PropChest);
            AddToolBtn("信标", PaintTool.PropBeacon);
            AddToolBtn("楼梯", PaintTool.PropStairs);
            AddToolBtn("FOE点", PaintTool.PropFoe);
            AddToolBtn("清道具", PaintTool.PropClear);
            AddToolBtn("设起点", PaintTool.SetStart);
        }

        private void RebuildGrid()
        {
            if (_gridContainer == null) return;
            _gridContainer.Clear();

            if (_asset == null)
            {
                _gridContainer.Add(new Label("请选择或生成 Floor01_SignalAtrium.asset"));
                return;
            }

            _asset.EnsureSize(_asset.Width, _asset.Height);

            // Render North (Y = Height - 1) at top, South (Y = 0) at bottom
            for (int y = _asset.Height - 1; y >= 0; y--)
            {
                var row = new VisualElement();
                row.AddToClassList("grid-row");
                for (int x = 0; x < _asset.Width; x++)
                {
                    int cx = x;
                    int cy = y;
                    DungeonCellData cell = _asset.GetCell(cx, cy);
                    var btn = new Button(() => OnCellClicked(cx, cy))
                    {
                        text = FormatCellLabel(cx, cy, cell)
                    };
                    btn.AddToClassList("grid-cell");

                    switch (cell.Floor)
                    {
                        case DungeonFloorKind.GardenSoil:
                        case DungeonFloorKind.LabEpoxy:
                        case DungeonFloorKind.WarmStone:         btn.AddToClassList("cell-warm"); break;
                        case DungeonFloorKind.GardenPath:
                        case DungeonFloorKind.LabAccent:
                        case DungeonFloorKind.MintSignal:        btn.AddToClassList("cell-mint"); break;
                        case DungeonFloorKind.SightThroughChasm: btn.AddToClassList("cell-chasm"); break;
                        default:                                 btn.AddToClassList("cell-void"); break;
                    }

                    ApplyEdgeClass(btn, cell.NorthEdge, "n");
                    ApplyEdgeClass(btn, cell.EastEdge,  "e");
                    ApplyEdgeClass(btn, cell.SouthEdge, "s");
                    ApplyEdgeClass(btn, cell.WestEdge,  "w");

                    row.Add(btn);
                }
                _gridContainer.Add(row);
            }
        }

        private void OnCellClicked(int x, int y)
        {
            if (_asset == null) return;
            Undo.RecordObject(_asset, "Edit Dungeon Cell");
            DungeonCellData cell = _asset.GetCell(x, y);

            switch (_activeTool)
            {
                case PaintTool.FloorWarm:  cell.Floor = DungeonFloorKind.WarmStone; _asset.SetCell(x, y, cell); break;
                case PaintTool.FloorMint:  cell.Floor = DungeonFloorKind.MintSignal; _asset.SetCell(x, y, cell); break;
                case PaintTool.FloorChasm: cell.Floor = DungeonFloorKind.SightThroughChasm; _asset.SetCell(x, y, cell); break;
                case PaintTool.FloorVoid:  cell.Floor = DungeonFloorKind.Void; cell.Prop = DungeonPropKind.None; _asset.SetCell(x, y, cell); break;
                case PaintTool.WallNorth:  ToggleEdge(x, y, CardinalDirection.North, DungeonEdgeKind.SolidWall); break;
                case PaintTool.WallEast:   ToggleEdge(x, y, CardinalDirection.East,  DungeonEdgeKind.SolidWall); break;
                case PaintTool.WallSouth:  ToggleEdge(x, y, CardinalDirection.South, DungeonEdgeKind.SolidWall); break;
                case PaintTool.WallWest:   ToggleEdge(x, y, CardinalDirection.West,  DungeonEdgeKind.SolidWall); break;
                case PaintTool.ShortcutNorth: ToggleEdge(x, y, CardinalDirection.North, DungeonEdgeKind.OneWayShortcut); break;
                case PaintTool.DoorNorth:  ToggleEdge(x, y, CardinalDirection.North, DungeonEdgeKind.Door); break;
                case PaintTool.PropChest:  cell.Prop = DungeonPropKind.TreasureChest; _asset.SetCell(x, y, cell); break;
                case PaintTool.PropBeacon: cell.Prop = DungeonPropKind.SignalBeacon; _asset.SetCell(x, y, cell); break;
                case PaintTool.PropStairs: cell.Prop = DungeonPropKind.StairsDown; _asset.SetCell(x, y, cell); break;
                case PaintTool.PropFoe:    cell.Prop = DungeonPropKind.FoeMarker; _asset.SetCell(x, y, cell); break;
                case PaintTool.PropClear:  cell.Prop = DungeonPropKind.None; _asset.SetCell(x, y, cell); break;
                case PaintTool.SetStart:   _asset.StartCoord = new GridCoord(x, y); break;
            }

            EditorUtility.SetDirty(_asset);
            RebuildGrid();
        }

        private void ToggleEdge(int x, int y, CardinalDirection dir, DungeonEdgeKind kind)
        {
            DungeonEdgeKind curr = _asset.GetCell(x, y).GetEdge(dir);
            _asset.SetSymmetricEdge(x, y, dir, curr == kind ? DungeonEdgeKind.Open : kind);
        }

        private string FormatCellLabel(int x, int y, DungeonCellData cell)
        {
            if (_asset.StartCoord.X == x && _asset.StartCoord.Y == y) return "S";
            switch (cell.Prop)
            {
                case DungeonPropKind.TreasureChest: return "箱";
                case DungeonPropKind.StairsUp:
                case DungeonPropKind.StairsDown:    return "梯";
                case DungeonPropKind.SignalBeacon:  return "标";
                case DungeonPropKind.FoeMarker:     return "F";
                default: return cell.Floor == DungeonFloorKind.SightThroughChasm ? "~" : "";
            }
        }

        private static void ApplyEdgeClass(VisualElement el, DungeonEdgeKind kind, string suffix)
        {
            if (kind == DungeonEdgeKind.SolidWall) el.AddToClassList($"wall-{suffix}");
            else if (kind == DungeonEdgeKind.Door) el.AddToClassList($"door-{suffix}");
            else if (kind == DungeonEdgeKind.OneWayShortcut) el.AddToClassList($"shortcut-{suffix}");
        }
    }
}
