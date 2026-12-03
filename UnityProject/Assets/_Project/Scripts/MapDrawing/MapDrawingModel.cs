using System;
using System.Collections.Generic;
using UnityEngine;
using Chu2uDungeon.Dungeon;

namespace Chu2uDungeon.MapDrawing
{
    /// <summary>
    /// Pure C# cartography model for Etrian Odyssey-style manual + underfoot-only auto-mapping.
    /// Zero MonoBehaviour dependencies so auto-map boundaries, wall mirroring, interaction refreshes,
    /// undo/redo, and JSON serialization are 100% unit-testable.
    /// </summary>
    public class MapDrawingModel
    {
        private const int MaxHistoryDepth = 64;

        public int Width { get; }
        public int Height { get; }
        public AutoMapMode AutoMapMode { get; set; } = AutoMapMode.UnderfootFloorAndWalls;

        private MapCellAnnotation[] _cells;
        private readonly List<MapCellAnnotation[]> _undoStack = new List<MapCellAnnotation[]>();
        private readonly List<MapCellAnnotation[]> _redoStack = new List<MapCellAnnotation[]>();
        private bool _batchActive;
        private MapCellAnnotation[] _batchStartSnapshot;
        private bool _batchModified;

        public event Action OnMapChanged;

        public bool CanUndo => _undoStack.Count > 0;
        public bool CanRedo => _redoStack.Count > 0;

        public MapDrawingModel(int width, int height, AutoMapMode initialAutoMap = AutoMapMode.UnderfootFloorAndWalls)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            AutoMapMode = initialAutoMap;
            _cells = new MapCellAnnotation[Width * Height];
        }

        public bool InBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;
        public bool InBounds(GridCoord c) => InBounds(c.X, c.Y);
        public int IndexOf(int x, int y) => y * Width + x;
        public int IndexOf(GridCoord c) => c.Y * Width + c.X;

        public MapCellAnnotation GetCell(int x, int y)
        {
            if (!InBounds(x, y)) return default;
            return _cells[IndexOf(x, y)];
        }

        public MapCellAnnotation GetCell(GridCoord c) => GetCell(c.X, c.Y);

        /// <summary>
        /// Groups a continuous mouse drag stroke into a single Undo step.
        /// </summary>
        public void BeginStroke()
        {
            if (_batchActive) return;
            _batchActive = true;
            _batchStartSnapshot = CloneCells(_cells);
            _batchModified = false;
        }

        public void EndStroke()
        {
            if (!_batchActive) return;
            _batchActive = false;
            if (_batchModified && _batchStartSnapshot != null)
            {
                PushUndoSnapshot(_batchStartSnapshot);
            }
            _batchStartSnapshot = null;
            _batchModified = false;
        }

        public bool SetFloorColor(GridCoord coord, MapPaintColor color, bool recordUndo = true)
        {
            if (!InBounds(coord)) return false;
            int idx = IndexOf(coord);
            if (_cells[idx].FloorColor == color) return false;

            RecordUndoBeforeMutation(recordUndo);
            _cells[idx].FloorColor = color;
            OnMapChanged?.Invoke();
            return true;
        }

        public bool SetPin(GridCoord coord, MapPinType pin, bool recordUndo = true)
        {
            if (!InBounds(coord)) return false;
            int idx = IndexOf(coord);
            if (_cells[idx].Pin == pin) return false;

            RecordUndoBeforeMutation(recordUndo);
            _cells[idx].Pin = pin;
            OnMapChanged?.Invoke();
            return true;
        }

        public bool SetMemo(GridCoord coord, string memo, bool recordUndo = true)
        {
            if (!InBounds(coord)) return false;
            string cleaned = string.IsNullOrWhiteSpace(memo) ? string.Empty : memo.Trim();
            int idx = IndexOf(coord);
            if (string.Equals(_cells[idx].Memo ?? string.Empty, cleaned, StringComparison.Ordinal)) return false;

            RecordUndoBeforeMutation(recordUndo);
            _cells[idx].Memo = cleaned;
            OnMapChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Draws or erases a wall line along an edge symmetrically on both adjacent cells.
        /// </summary>
        public bool SetWallEdge(GridCoord coord, CardinalDirection dir, bool present, bool recordUndo = true)
        {
            if (!InBounds(coord)) return false;
            int idx = IndexOf(coord);
            WallEdgeMask mask = dir.ToWallMask();
            bool hasHere = (_cells[idx].Walls & mask) != 0;

            GridCoord neighbor = coord.Step(dir);
            bool hasNeighbor = InBounds(neighbor);
            WallEdgeMask oppMask = dir.Opposite().ToWallMask();
            bool hasThere = hasNeighbor && (_cells[IndexOf(neighbor)].Walls & oppMask) != 0;

            if (hasHere == present && (!hasNeighbor || hasThere == present)) return false;

            RecordUndoBeforeMutation(recordUndo);
            if (present)
            {
                _cells[idx].Walls |= mask;
                if (hasNeighbor) _cells[IndexOf(neighbor)].Walls |= oppMask;
            }
            else
            {
                _cells[idx].Walls &= ~mask;
                if (hasNeighbor) _cells[IndexOf(neighbor)].Walls &= ~oppMask;
            }

            OnMapChanged?.Invoke();
            return true;
        }

        public bool HasWallEdge(GridCoord coord, CardinalDirection dir)
        {
            if (!InBounds(coord)) return false;
            return (_cells[IndexOf(coord)].Walls & dir.ToWallMask()) != 0;
        }

        /// <summary>
        /// Strictly auto-maps ONLY the single tile directly underfoot — NEVER distant visible tiles
        /// (even if a chest or corridor across a chasm is visible in 3D!).
        /// Never overwrites a player's intentional non-empty floor color.
        /// </summary>
        public bool ApplyAutoMapUnderfoot(DungeonFloorModel floor)
        {
            if (floor == null || AutoMapMode == AutoMapMode.Off) return false;
            GridCoord c = floor.PlayerCoord;
            if (!InBounds(c)) return false;

            bool changed = false;
            DungeonCellData dungeonCell = floor.GetCell(c);
            int idx = IndexOf(c);

            if (_cells[idx].FloorColor == MapPaintColor.None && dungeonCell.IsWalkable)
            {
                _cells[idx].FloorColor = dungeonCell.Floor is DungeonFloorKind.MintSignal or DungeonFloorKind.GardenPath or DungeonFloorKind.LabAccent
                    ? MapPaintColor.FloorSafe
                    : MapPaintColor.FloorStandard;
                changed = true;
            }

            if (AutoMapMode == AutoMapMode.UnderfootFloorAndWalls)
            {
                for (int d = 0; d < 4; d++)
                {
                    var dir = (CardinalDirection)d;
                    DungeonEdgeKind edge = floor.GetSharedEdge(c, dir);
                    GridCoord n = c.Step(dir);
                    bool neighborIsVoid = !floor.InBounds(n) || floor.GetCell(n).Floor == DungeonFloorKind.Void;

                    if (edge == DungeonEdgeKind.SolidWall || edge == DungeonEdgeKind.Door || edge == DungeonEdgeKind.OneWayShortcut || neighborIsVoid)
                    {
                        if (!HasWallEdge(c, dir))
                        {
                            SetWallEdge(c, dir, true, recordUndo: false);
                            changed = true;
                        }
                    }
                }
            }

            if (changed)
            {
                OnMapChanged?.Invoke();
            }
            return changed;
        }

        /// <summary>
        /// Auto-refreshes a specific tile when the player directly interacts with a prop or shortcut there
        /// (e.g., upgrades a closed chest pin to opened chest, records unlocked shortcuts/beacons/stairs).
        /// </summary>
        public bool ApplyInteractionRefresh(DungeonFloorModel floor, GridCoord coord, DungeonPropKind propKind)
        {
            if (floor == null || !InBounds(coord)) return false;

            int idx = IndexOf(coord);
            bool changed = false;

            // Ensure interacted walkable cell is at least lightly mapped
            DungeonCellData cell = floor.GetCell(coord);
            if (_cells[idx].FloorColor == MapPaintColor.None && cell.IsWalkable)
            {
                _cells[idx].FloorColor = cell.Floor is DungeonFloorKind.MintSignal or DungeonFloorKind.GardenPath or DungeonFloorKind.LabAccent
                    ? MapPaintColor.FloorSafe
                    : MapPaintColor.FloorStandard;
                changed = true;
            }

            MapPinType desiredPin = _cells[idx].Pin;
            switch (propKind)
            {
                case DungeonPropKind.TreasureChest:
                    desiredPin = floor.IsPropInteracted(coord) ? MapPinType.TreasureOpened : MapPinType.TreasureClosed;
                    break;
                case DungeonPropKind.StairsDown:
                case DungeonPropKind.StairsUp:
                    desiredPin = MapPinType.Stairs;
                    break;
                case DungeonPropKind.SignalBeacon:
                    desiredPin = MapPinType.EventExclamation;
                    if (string.IsNullOrEmpty(_cells[idx].Memo) && !string.IsNullOrEmpty(cell.PropNote))
                    {
                        _cells[idx].Memo = cell.PropNote;
                        changed = true;
                    }
                    break;
                case DungeonPropKind.Switch:
                    desiredPin = MapPinType.OneWayShortcut;
                    break;
            }

            if (desiredPin != _cells[idx].Pin)
            {
                _cells[idx].Pin = desiredPin;
                changed = true;
            }

            if (changed)
            {
                OnMapChanged?.Invoke();
            }
            return changed;
        }

        public bool Undo()
        {
            if (_undoStack.Count == 0) return false;
            _redoStack.Add(CloneCells(_cells));
            _cells = _undoStack[_undoStack.Count - 1];
            _undoStack.RemoveAt(_undoStack.Count - 1);
            OnMapChanged?.Invoke();
            return true;
        }

        public bool Redo()
        {
            if (_redoStack.Count == 0) return false;
            _undoStack.Add(CloneCells(_cells));
            _cells = _redoStack[_redoStack.Count - 1];
            _redoStack.RemoveAt(_redoStack.Count - 1);
            OnMapChanged?.Invoke();
            return true;
        }

        public void ClearAllManualMarks(bool recordUndo = true)
        {
            RecordUndoBeforeMutation(recordUndo);
            _cells = new MapCellAnnotation[Width * Height];
            OnMapChanged?.Invoke();
        }

        [Serializable]
        private struct SerializedMapState
        {
            public int width;
            public int height;
            public int autoMapMode;
            public MapCellAnnotation[] cells;
        }

        public string ToJson()
        {
            var payload = new SerializedMapState
            {
                width = Width,
                height = Height,
                autoMapMode = (int)AutoMapMode,
                cells = _cells
            };
            return JsonUtility.ToJson(payload);
        }

        public bool LoadFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                var payload = JsonUtility.FromJson<SerializedMapState>(json);
                if (payload.cells == null || payload.width != Width || payload.height != Height || payload.cells.Length != _cells.Length)
                {
                    return false;
                }
                _cells = CloneCells(payload.cells);
                AutoMapMode = (AutoMapMode)Math.Clamp(payload.autoMapMode, 0, 2);
                _undoStack.Clear();
                _redoStack.Clear();
                OnMapChanged?.Invoke();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void RecordUndoBeforeMutation(bool recordUndo)
        {
            if (!recordUndo) return;
            if (_batchActive)
            {
                _batchModified = true;
                return;
            }
            PushUndoSnapshot(CloneCells(_cells));
        }

        private void PushUndoSnapshot(MapCellAnnotation[] snapshot)
        {
            _undoStack.Add(snapshot);
            if (_undoStack.Count > MaxHistoryDepth)
            {
                _undoStack.RemoveAt(0);
            }
            _redoStack.Clear();
        }

        private static MapCellAnnotation[] CloneCells(MapCellAnnotation[] src)
        {
            var copy = new MapCellAnnotation[src.Length];
            Array.Copy(src, copy, src.Length);
            return copy;
        }
    }
}
