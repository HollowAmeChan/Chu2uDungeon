using System.Collections.Generic;

namespace Chu2uDungeon.Dungeon
{
    /// <summary>
    /// Pure C# Breadth-First Search shortest-path solver for click-to-move floor navigation.
    /// Strictly respects solid walls, sight-through chasms, void tiles, locked one-way shortcuts,
    /// and explored-tile visibility (never routes through unexplored darkness!).
    /// </summary>
    public static class DungeonPathfinder
    {
        private static readonly CardinalDirection[] AllDirs =
        {
            CardinalDirection.North,
            CardinalDirection.East,
            CardinalDirection.South,
            CardinalDirection.West
        };

        public static List<CardinalDirection> FindPath(
            DungeonFloorModel model,
            GridCoord start,
            GridCoord goal,
            bool requireExplored = true)
        {
            var result = new List<CardinalDirection>();
            if (model == null || !model.InBounds(start) || !model.InBounds(goal)) return result;
            if (start == goal) return result;
            if (!model.GetCell(goal).IsWalkable) return result;
            if (requireExplored && !model.IsExplored(goal.X, goal.Y)) return result;

            var queue = new Queue<GridCoord>();
            var cameFrom = new Dictionary<GridCoord, (GridCoord Prev, CardinalDirection Dir)>();
            var visited = new HashSet<GridCoord>();

            queue.Enqueue(start);
            visited.Add(start);

            bool found = false;
            while (queue.Count > 0)
            {
                GridCoord cur = queue.Dequeue();
                if (cur == goal)
                {
                    found = true;
                    break;
                }

                for (int i = 0; i < AllDirs.Length; i++)
                {
                    CardinalDirection dir = AllDirs[i];
                    if (!model.CanMove(cur, dir, out _)) continue;
                    GridCoord next = cur.Step(dir);
                    if (visited.Contains(next)) continue;
                    if (requireExplored && !model.IsExplored(next.X, next.Y)) continue;

                    visited.Add(next);
                    cameFrom[next] = (cur, dir);
                    queue.Enqueue(next);
                }
            }

            if (!found) return result;

            GridCoord trace = goal;
            while (trace != start && cameFrom.TryGetValue(trace, out var step))
            {
                result.Add(step.Dir);
                trace = step.Prev;
            }
            result.Reverse();
            return result;
        }
    }
}
