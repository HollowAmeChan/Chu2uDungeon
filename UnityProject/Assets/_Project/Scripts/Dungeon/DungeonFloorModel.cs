using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Dungeon
{
    /// <summary>
    /// Pure C# runtime state for a single grid-based dungeon floor.
    /// Zero MonoBehaviour dependencies so movement, edge blocking, FOV, and turn counters are 100% unit-testable.
    /// </summary>
    public class DungeonFloorModel
    {
        public int Width { get; }
        public int Height { get; }
        public bool IsSafeFloor { get; }
        public GridCoord PlayerCoord { get; private set; }
        public CardinalDirection PlayerFacing { get; private set; }
        public int TurnCount { get; private set; }
        internal const int EscapeGraceTurns = 2;

        private readonly DungeonCellData[] _cells;
        private readonly TileVisibilityState[] _visibility;
        private readonly float[] _visibilityWeight;
        private readonly bool[] _explored;
        private readonly bool[] _propInteracted;
        private readonly HashSet<(GridCoord, CardinalDirection)> _unlockedShortcuts = new HashSet<(GridCoord, CardinalDirection)>();

        public DungeonFloorModel(int width, int height, DungeonCellData[] sourceCells, GridCoord startCoord, CardinalDirection startFacing, bool isSafeFloor = false)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            IsSafeFloor = isSafeFloor;
            int total = Width * Height;

            _cells = new DungeonCellData[total];
            if (sourceCells != null)
            {
                int copyLen = Math.Min(total, sourceCells.Length);
                Array.Copy(sourceCells, _cells, copyLen);
            }

            _visibility = new TileVisibilityState[total];
            _visibilityWeight = new float[total];
            _explored = new bool[total];
            _propInteracted = new bool[total];

            PlayerCoord = ClampCoord(startCoord);
            PlayerFacing = startFacing;
            TurnCount = 0;
        }

        public bool InBounds(GridCoord c) => c.X >= 0 && c.X < Width && c.Y >= 0 && c.Y < Height;
        public bool InBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;
        public int IndexOf(int x, int y) => y * Width + x;
        public int IndexOf(GridCoord c) => c.Y * Width + c.X;

        public DungeonCellData GetCell(int x, int y)
        {
            if (!InBounds(x, y)) return default;
            return _cells[IndexOf(x, y)];
        }

        public DungeonCellData GetCell(GridCoord c) => GetCell(c.X, c.Y);

        public void SetCell(int x, int y, DungeonCellData data)
        {
            if (!InBounds(x, y)) return;
            _cells[IndexOf(x, y)] = data;
        }

        public TileVisibilityState GetVisibility(int x, int y) => InBounds(x, y) ? _visibility[IndexOf(x, y)] : TileVisibilityState.Unexplored;
        public TileVisibilityState GetVisibility(GridCoord c) => GetVisibility(c.X, c.Y);
        public float GetVisibilityWeight(int x, int y) => InBounds(x, y) ? _visibilityWeight[IndexOf(x, y)] : 0f;
        public float GetVisibilityWeight(GridCoord c) => GetVisibilityWeight(c.X, c.Y);
        public bool IsExplored(int x, int y) => InBounds(x, y) && _explored[IndexOf(x, y)];
        public bool IsPropInteracted(GridCoord c) => InBounds(c) && _propInteracted[IndexOf(c)];

        public void SetVisibilityInternal(int x, int y, TileVisibilityState state, float weight = -1f)
        {
            if (!InBounds(x, y)) return;
            int idx = IndexOf(x, y);
            _visibility[idx] = state;
            if (weight >= 0f)
            {
                _visibilityWeight[idx] = weight < 0f ? 0f : (weight > 1f ? 1f : weight);
            }
            else
            {
                _visibilityWeight[idx] = state == TileVisibilityState.VisibleInFacingFov ? 1f : 0f;
            }
            if (state == TileVisibilityState.VisibleInFacingFov)
            {
                _explored[idx] = true;
            }
        }

        /// <summary>
        /// Resolves the authoritative edge between cell c and its neighbor in direction dir.
        /// Mirrors both sides so a wall placed on either cell blocks cleanly.
        /// </summary>
        public DungeonEdgeKind GetSharedEdge(GridCoord c, CardinalDirection dir)
        {
            DungeonEdgeKind a = InBounds(c) ? GetCell(c).GetEdge(dir) : DungeonEdgeKind.SolidWall;
            GridCoord n = c.Step(dir);
            DungeonEdgeKind b = InBounds(n) ? GetCell(n).GetEdge(dir.Opposite()) : DungeonEdgeKind.SolidWall;

            if (a == DungeonEdgeKind.OneWayShortcut || b == DungeonEdgeKind.OneWayShortcut) return DungeonEdgeKind.OneWayShortcut;
            if (a == DungeonEdgeKind.Door || b == DungeonEdgeKind.Door) return DungeonEdgeKind.Door;
            if (a == DungeonEdgeKind.SolidWall || b == DungeonEdgeKind.SolidWall) return DungeonEdgeKind.SolidWall;
            return DungeonEdgeKind.Open;
        }

        public bool IsEdgeOpaque(GridCoord from, CardinalDirection dir)
        {
            DungeonEdgeKind edge = GetSharedEdge(from, dir);
            if (edge == DungeonEdgeKind.SolidWall) return true;
            if (edge == DungeonEdgeKind.OneWayShortcut) return !IsShortcutUnlocked(from, dir);
            if (edge == DungeonEdgeKind.Door) return true; // Doors obscure rooms behind until stepped through
            return false;
        }

        public bool IsShortcutUnlocked(GridCoord c, CardinalDirection dir)
        {
            GridCoord n = c.Step(dir);
            return _unlockedShortcuts.Contains((c, dir)) || _unlockedShortcuts.Contains((n, dir.Opposite()));
        }

        public bool CanMove(GridCoord from, CardinalDirection moveDir, out string blockReason)
        {
            GridCoord target = from.Step(moveDir);
            if (!InBounds(target))
            {
                blockReason = "OutOfBounds";
                return false;
            }

            DungeonCellData targetCell = GetCell(target);
            if (!targetCell.IsWalkable)
            {
                blockReason = targetCell.Floor == DungeonFloorKind.SightThroughChasm ? "Chasm" : "Void";
                return false;
            }

            DungeonEdgeKind edge = GetSharedEdge(from, moveDir);
            if (edge == DungeonEdgeKind.SolidWall)
            {
                blockReason = "Wall";
                return false;
            }

            if (edge == DungeonEdgeKind.OneWayShortcut && !IsShortcutUnlocked(from, moveDir))
            {
                // One-way shortcut only opens from the cell that explicitly declares OneWayShortcut on that edge
                bool isEntrySide = GetCell(from).GetEdge(moveDir) == DungeonEdgeKind.OneWayShortcut;
                if (!isEntrySide)
                {
                    blockReason = "LockedShortcutBackside";
                    return false;
                }
            }

            blockReason = string.Empty;
            return true;
        }

        public static bool TryFindFleeEscapeCoord(DungeonFloorModel floor, GridCoord? engagedEnemyCoord, GridCoord? foeCoord,
            IReadOnlyList<WanderingEnemyState> wanderingEnemies, out GridCoord escapeCoord)
        {
            escapeCoord = floor != null ? floor.PlayerCoord : default;
            if (floor == null) return false;
            GridCoord threat = engagedEnemyCoord ?? floor.PlayerCoord;
            CardinalDirection back = floor.PlayerFacing.Opposite();
            int bestDistance = -1;
            int bestBacktrack = -1;

            for (int i = 0; i < 4; i++)
            {
                var direction = (CardinalDirection)(((int)back + i) & 3);
                GridCoord candidate = floor.PlayerCoord.Step(direction);
                if (candidate == foeCoord || candidate == engagedEnemyCoord || !floor.CanMove(floor.PlayerCoord, direction, out _))
                    continue;

                bool occupied = false;
                for (int j = 0; wanderingEnemies != null && j < wanderingEnemies.Count; j++)
                {
                    if (wanderingEnemies[j] == null || wanderingEnemies[j].Coord != candidate) continue;
                    occupied = true;
                    break;
                }
                if (occupied) continue;

                int distance = Math.Abs(candidate.X - threat.X) + Math.Abs(candidate.Y - threat.Y);
                int backtrack = direction == back ? 1 : 0;
                if (distance < bestDistance || (distance == bestDistance && backtrack <= bestBacktrack)) continue;
                bestDistance = distance;
                bestBacktrack = backtrack;
                escapeCoord = candidate;
            }

            return bestDistance >= 0;
        }

        public bool TryPlacePlayer(GridCoord coord)
        {
            if (!InBounds(coord) || !GetCell(coord).IsWalkable) return false;
            PlayerCoord = coord;
            return true;
        }

        public bool TryMove(CardinalDirection moveDir, out string blockReason)
        {
            if (!CanMove(PlayerCoord, moveDir, out blockReason))
            {
                return false;
            }

            DungeonEdgeKind edge = GetSharedEdge(PlayerCoord, moveDir);
            if (edge == DungeonEdgeKind.OneWayShortcut && !IsShortcutUnlocked(PlayerCoord, moveDir))
            {
                _unlockedShortcuts.Add((PlayerCoord, moveDir));
            }

            PlayerCoord = PlayerCoord.Step(moveDir);
            TurnCount++;
            return true;
        }

        /// <summary>
        /// In-place 90-degree rotation (Q/E) does NOT consume a dungeon turn — encourages peeking around corners.
        /// </summary>
        public void RotateLeft() => PlayerFacing = PlayerFacing.TurnLeft();
        public void RotateRight() => PlayerFacing = PlayerFacing.TurnRight();
        public void SetFacing(CardinalDirection dir) => PlayerFacing = dir;

        /// <summary>
        /// Passes 1 dungeon turn in place without moving or changing facing (used to time patrolling FOEs).
        /// </summary>
        public void WaitOneTurn() => TurnCount++;

        public bool TryInteractInFrontOrUnderfoot(out GridCoord interactedCoord, out DungeonPropKind propKind, out string message, bool allowFrontStairs = true)
        {
            // Priority 1: Check locked/entry one-way shortcut directly in front
            if (GetSharedEdge(PlayerCoord, PlayerFacing) == DungeonEdgeKind.OneWayShortcut && !IsShortcutUnlocked(PlayerCoord, PlayerFacing))
            {
                bool isEntrySide = GetCell(PlayerCoord).GetEdge(PlayerFacing) == DungeonEdgeKind.OneWayShortcut;
                interactedCoord = PlayerCoord.Step(PlayerFacing);
                propKind = DungeonPropKind.Switch;
                if (isEntrySide)
                {
                    _unlockedShortcuts.Add((PlayerCoord, PlayerFacing));
                    message = "单向捷径已解锁！现在可双向通行。";
                    return true;
                }
                message = "似乎可以从另一侧打通的隐蔽捷径……";
                return false;
            }

            // Priority 2: Prop on current tile or tile directly in front (if edge is open)
            if (TryInteractCell(PlayerCoord, out propKind, out message))
            {
                interactedCoord = PlayerCoord;
                return true;
            }

            GridCoord front = PlayerCoord.Step(PlayerFacing);
            DungeonPropKind frontProp = GetCell(front).Prop;
            bool canInteractFromFront = allowFrontStairs || frontProp is not (DungeonPropKind.StairsDown or DungeonPropKind.StairsUp);
            if (canInteractFromFront && InBounds(front) && GetSharedEdge(PlayerCoord, PlayerFacing) == DungeonEdgeKind.Open)
            {
                if (TryInteractCell(front, out propKind, out message))
                {
                    interactedCoord = front;
                    return true;
                }
            }

            interactedCoord = PlayerCoord;
            propKind = DungeonPropKind.None;
            message = string.Empty;
            return false;
        }

        private bool TryInteractCell(GridCoord coord, out DungeonPropKind propKind, out string message)
        {
            DungeonCellData cell = GetCell(coord);
            propKind = cell.Prop;
            if (cell.Prop == DungeonPropKind.None)
            {
                message = string.Empty;
                return false;
            }

            int idx = IndexOf(coord);
            bool already = _propInteracted[idx];
            switch (cell.Prop)
            {
                case DungeonPropKind.TreasureChest:
                    if (already)
                    {
                        message = "宝箱已经打开过了。";
                        return false;
                    }
                    _propInteracted[idx] = true;
                    message = string.IsNullOrEmpty(cell.PropNote) ? "打开了信号宝箱！获得「应援棒原型」！" : $"打开了宝箱：{cell.PropNote}";
                    return true;
                case DungeonPropKind.StairsDown:
                    _propInteracted[idx] = true;
                    message = "抵达第一层屋顶信号核心阶梯！(Vertical Slice 探索目标达成)";
                    return true;
                case DungeonPropKind.StairsUp:
                    _propInteracted[idx] = true;
                    message = cell.PropNote;
                    return true;
                case DungeonPropKind.SignalBeacon:
                    _propInteracted[idx] = true;
                    message = string.IsNullOrEmpty(cell.PropNote) ? "校准了屋顶电波信标！" : cell.PropNote;
                    return true;
                default:
                    _propInteracted[idx] = true;
                    message = string.IsNullOrEmpty(cell.PropNote) ? "触发了迷宫机关！" : cell.PropNote;
                    return true;
            }
        }

        private GridCoord ClampCoord(GridCoord c)
        {
            return new GridCoord(
                Math.Max(0, Math.Min(Width - 1, c.X)),
                Math.Max(0, Math.Min(Height - 1, c.Y))
            );
        }
    }
}
