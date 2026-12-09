using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Dungeon
{
    public readonly struct BattleFillFloorSpec
    {
        public readonly GridCoord Coord;
        public readonly int RingDistance;

        public BattleFillFloorSpec(GridCoord coord, int ringDistance)
        {
            Coord = coord;
            RingDistance = ringDistance;
        }
    }

    public readonly struct BattlePerimeterWallSpec
    {
        public readonly GridCoord OwnerCell;
        public readonly CardinalDirection Direction;
        public readonly int RingDistance;

        public BattlePerimeterWallSpec(GridCoord ownerCell, CardinalDirection direction, int ringDistance)
        {
            OwnerCell = ownerCell;
            Direction = direction;
            RingDistance = ringDistance;
        }
    }

    public readonly struct DungeonWallKey : IEquatable<DungeonWallKey>
    {
        public readonly GridCoord OwnerCell;
        public readonly CardinalDirection Direction;

        public DungeonWallKey(GridCoord ownerCell, CardinalDirection direction)
        {
            OwnerCell = ownerCell;
            Direction = direction;
        }

        public bool Equals(DungeonWallKey other) => OwnerCell == other.OwnerCell && Direction == other.Direction;
        public override bool Equals(object obj) => obj is DungeonWallKey other && Equals(other);
        public override int GetHashCode() => (OwnerCell.GetHashCode() * 397) ^ (int)Direction;
    }

    /// <summary>
    /// Deterministic integer-grid spatial expansion plan for in-place battle arenas.
    /// Aligns a compact 4x4 (8m x 8m) footprint along the encounter cardinal direction,
    /// fills only necessary non-walkable cells with rising biome floors, pushes interior walls out,
    /// and folds enclosing biome walls around every non-corridor perimeter edge.
    /// </summary>
    public sealed class BattleArenaExpansionPlan
    {
        public GridCoord AnchorCell { get; }
        public CardinalDirection Facing { get; }
        public float FacingYawDegrees { get; }
        public float LateralCenterOffsetCells { get; }
        public HashSet<GridCoord> ArenaCells { get; } = new HashSet<GridCoord>();
        public List<BattleFillFloorSpec> FillFloorCells { get; } = new List<BattleFillFloorSpec>();
        public List<BattlePerimeterWallSpec> PushedPerimeterWalls { get; } = new List<BattlePerimeterWallSpec>();
        public HashSet<DungeonWallKey> HiddenOriginalWalls { get; } = new HashSet<DungeonWallKey>();
        public List<BattlePerimeterWallSpec> AllEnclosedPerimeterEdges { get; } = new List<BattlePerimeterWallSpec>();

        public BattleArenaExpansionPlan(GridCoord anchorCell, CardinalDirection facing, float lateralCenterOffsetCells)
        {
            AnchorCell = anchorCell;
            Facing = facing;
            FacingYawDegrees = facing.ToYawDegrees();
            LateralCenterOffsetCells = lateralCenterOffsetCells;
        }
    }

    public static class BattleArenaExpansionSolver
    {
        public const int DefaultWidthCells = 4;
        public const int DefaultDepthCells = 4;
        public const int DefaultBackDepth = 1; // v in [-1 .. +2] => 4 deep (8m x 8m)

        private static readonly CardinalDirection[] AllDirs =
        {
            CardinalDirection.North,
            CardinalDirection.East,
            CardinalDirection.South,
            CardinalDirection.West
        };

        public static CardinalDirection YawToNearestCardinal(float yawDegrees)
        {
            int q = ((int)Math.Floor(((yawDegrees % 360f + 360f) % 360f + 45f) / 90f)) % 4;
            return q switch
            {
                1 => CardinalDirection.East,
                2 => CardinalDirection.South,
                3 => CardinalDirection.West,
                _ => CardinalDirection.North
            };
        }

        public static BattleArenaExpansionPlan Solve(
            DungeonFloorModel floor,
            GridCoord anchorCell,
            CardinalDirection facing,
            int widthCells = DefaultWidthCells,
            int depthCells = DefaultDepthCells)
        {
            if (widthCells < 2) widthCells = 2;
            if (depthCells < 3) depthCells = 3;

            facing.ToDelta(out int fdx, out int fdy);
            facing.TurnRight().ToDelta(out int rdx, out int rdy);
            GridCoord fwd = new GridCoord(fdx, fdy);
            GridCoord right = new GridCoord(rdx, rdy);
            int vMin = -DefaultBackDepth;
            int vMax = vMin + depthCells - 1;

            // Pick the lateral integer alignment (uStart in {-2, -1} for width 4) that maximizes reuse of existing
            // walkable dungeon cells, breaking ties by minimizing broken interior dungeon walls.
            int uMinCandidateA = -(widthCells / 2);
            int uMinCandidateB = uMinCandidateA + 1;
            int bestUStart = uMinCandidateA;
            if (floor != null && widthCells % 2 == 0)
            {
                int scoreA = CountExistingWalkable(floor, anchorCell, right, fwd, uMinCandidateA, widthCells, vMin, vMax);
                int scoreB = CountExistingWalkable(floor, anchorCell, right, fwd, uMinCandidateB, widthCells, vMin, vMax);
                if (scoreB > scoreA)
                {
                    bestUStart = uMinCandidateB;
                }
                else if (scoreB == scoreA)
                {
                    int brokenA = CountBrokenInteriorWalls(floor, anchorCell, right, fwd, uMinCandidateA, widthCells, vMin, vMax);
                    int brokenB = CountBrokenInteriorWalls(floor, anchorCell, right, fwd, uMinCandidateB, widthCells, vMin, vMax);
                    bestUStart = brokenB < brokenA ? uMinCandidateB : uMinCandidateA;
                }
            }

            float lateralCenterOffsetCells = bestUStart + (widthCells - 1) * 0.5f;
            var plan = new BattleArenaExpansionPlan(anchorCell, facing, lateralCenterOffsetCells);

            for (int v = vMin; v <= vMax; v++)
            {
                for (int i = 0; i < widthCells; i++)
                {
                    int u = bestUStart + i;
                    var coord = new GridCoord(
                        anchorCell.X + right.X * u + fwd.X * v,
                        anchorCell.Y + right.Y * u + fwd.Y * v);
                    plan.ArenaCells.Add(coord);

                    bool walkable = IsWalkable(floor, coord);
                    if (!walkable)
                    {
                        int ring = Math.Abs(u) + Math.Abs(v);
                        plan.FillFloorCells.Add(new BattleFillFloorSpec(coord, ring));
                    }
                }
            }

            // 1. Hide every original dungeon wall that sits strictly inside the expanded arena A.
            foreach (GridCoord cell in plan.ArenaCells)
            {
                for (int d = 0; d < AllDirs.Length; d++)
                {
                    CardinalDirection dir = AllDirs[d];
                    GridCoord neighbor = cell.Step(dir);
                    if (plan.ArenaCells.Contains(neighbor))
                    {
                        plan.HiddenOriginalWalls.Add(new DungeonWallKey(cell, dir));
                        plan.HiddenOriginalWalls.Add(new DungeonWallKey(neighbor, dir.Opposite()));
                    }
                }
            }

            // 2. Fold/enclose every outer perimeter edge of A that does not open naturally into a walkable corridor/room.
            foreach (GridCoord cell in plan.ArenaCells)
            {
                int cellRing = Math.Abs(cell.X - anchorCell.X) + Math.Abs(cell.Y - anchorCell.Y);
                bool cellOriginallyWalkable = IsWalkable(floor, cell);

                for (int d = 0; d < AllDirs.Length; d++)
                {
                    CardinalDirection dir = AllDirs[d];
                    GridCoord outside = cell.Step(dir);
                    if (plan.ArenaCells.Contains(outside)) continue;

                    bool outsideWalkable = IsWalkable(floor, outside);
                    bool openToCorridor = cellOriginallyWalkable
                        && outsideWalkable
                        && floor.GetSharedEdge(cell, dir) == DungeonEdgeKind.Open;

                    if (openToCorridor) continue;

                    var edgeSpec = new BattlePerimeterWallSpec(cell, dir, cellRing);
                    plan.AllEnclosedPerimeterEdges.Add(edgeSpec);

                    // Check whether an original dungeon wall already exists facing INWARD on (cell, dir).
                    bool cellOwnsIntactInwardWall = cellOriginallyWalkable && CellOwnsBuiltWall(floor, cell, dir);
                    if (cellOwnsIntactInwardWall)
                    {
                        continue;
                    }

                    // If the outside walkable cell owned a wall on (outside, dir.Opposite()) facing away from the arena,
                    // hide that back-facing wall during battle so our inward-facing biome wall replaces it with zero Z-fighting!
                    if (outsideWalkable && CellOwnsBuiltWall(floor, outside, dir.Opposite()))
                    {
                        plan.HiddenOriginalWalls.Add(new DungeonWallKey(outside, dir.Opposite()));
                    }

                    plan.PushedPerimeterWalls.Add(edgeSpec);
                }
            }

            return plan;
        }

        private static int CountExistingWalkable(
            DungeonFloorModel floor,
            GridCoord anchor,
            GridCoord right,
            GridCoord fwd,
            int uStart,
            int width,
            int vMin,
            int vMax)
        {
            int count = 0;
            for (int v = vMin; v <= vMax; v++)
            {
                for (int i = 0; i < width; i++)
                {
                    int u = uStart + i;
                    var coord = new GridCoord(
                        anchor.X + right.X * u + fwd.X * v,
                        anchor.Y + right.Y * u + fwd.Y * v);
                    if (IsWalkable(floor, coord)) count++;
                }
            }
            return count;
        }

        private static int CountBrokenInteriorWalls(
            DungeonFloorModel floor,
            GridCoord anchor,
            GridCoord right,
            GridCoord fwd,
            int uStart,
            int width,
            int vMin,
            int vMax)
        {
            var set = new HashSet<GridCoord>();
            for (int v = vMin; v <= vMax; v++)
            {
                for (int i = 0; i < width; i++)
                {
                    int u = uStart + i;
                    set.Add(new GridCoord(
                        anchor.X + right.X * u + fwd.X * v,
                        anchor.Y + right.Y * u + fwd.Y * v));
                }
            }

            int broken = 0;
            foreach (GridCoord cell in set)
            {
                for (int d = 0; d < AllDirs.Length; d++)
                {
                    CardinalDirection dir = AllDirs[d];
                    GridCoord neighbor = cell.Step(dir);
                    if (set.Contains(neighbor) && CellOwnsBuiltWall(floor, cell, dir))
                        broken++;
                }
            }
            return broken;
        }

        private static bool IsWalkable(DungeonFloorModel floor, GridCoord coord)
        {
            return floor != null && floor.InBounds(coord) && floor.GetCell(coord).IsWalkable;
        }

        /// <summary>
        /// Mirrors DungeonScenePresenter.BuildEdge ownership rules:
        /// - Any edge bordering Void/OOB is owned by the valid cell on every direction (N/E/S/W).
        /// - Shared non-Open edges between two non-Void cells are owned only by North & East.
        /// </summary>
        private static bool CellOwnsBuiltWall(DungeonFloorModel floor, GridCoord coord, CardinalDirection dir)
        {
            if (floor == null || !floor.InBounds(coord)) return false;
            if (floor.GetCell(coord).Floor == DungeonFloorKind.Void) return false;

            DungeonEdgeKind edge = floor.GetSharedEdge(coord, dir);
            GridCoord neighbor = coord.Step(dir);
            bool neighborIsVoid = !floor.InBounds(neighbor) || floor.GetCell(neighbor).Floor == DungeonFloorKind.Void;
            if (edge == DungeonEdgeKind.Open && !neighborIsVoid) return false;
            if (!neighborIsVoid && (dir == CardinalDirection.West || dir == CardinalDirection.South)) return false;
            return true;
        }
    }
}
