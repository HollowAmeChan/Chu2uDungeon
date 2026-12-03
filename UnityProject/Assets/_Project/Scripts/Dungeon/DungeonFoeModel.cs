using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Dungeon
{
    /// <summary>
    /// Pure C# runtime state for a patrolling dungeon FOE (e.g., giant 2.2x Red Cosmic Cat).
    /// Advances 1 tile per player turn (both steps and Space Wait-Turns) along its patrol waypoint loop.
    /// </summary>
    public class DungeonFoeModel
    {
        public string DisplayName { get; }
        public GridCoord Coord { get; private set; }
        public CardinalDirection Facing { get; private set; }

        private readonly List<GridCoord> _waypoints;
        private int _nextWaypointIndex;
        private int _escapeGraceThroughTurn = -1;

        public IReadOnlyList<GridCoord> Waypoints => _waypoints;

        public DungeonFoeModel(string displayName, IReadOnlyList<GridCoord> patrolWaypoints, GridCoord fallbackCoord)
        {
            DisplayName = string.IsNullOrEmpty(displayName) ? "暴走宇宙猫 FOE" : displayName;
            _waypoints = new List<GridCoord>();
            if (patrolWaypoints != null)
            {
                for (int i = 0; i < patrolWaypoints.Count; i++)
                {
                    _waypoints.Add(patrolWaypoints[i]);
                }
            }

            if (_waypoints.Count > 0)
            {
                Coord = _waypoints[0];
                _nextWaypointIndex = _waypoints.Count > 1 ? 1 : 0;
                Facing = ResolveStepDirection(Coord, _waypoints[_nextWaypointIndex], CardinalDirection.West);
            }
            else
            {
                Coord = fallbackCoord;
                _nextWaypointIndex = 0;
                Facing = CardinalDirection.West;
            }
        }

        public bool IsOccupying(GridCoord coord) => Coord == coord;

        public void GrantEscapeGrace(int currentTurn) =>
            _escapeGraceThroughTurn = currentTurn + DungeonFloorModel.EscapeGraceTurns;

        public bool HasEscapeGrace(int turn) => turn <= _escapeGraceThroughTurn;

        /// <summary>
        /// Moves the FOE 1 cardinal tile along its patrol loop on a player turn.
        /// Returns true if the FOE steps directly onto the player's tile.
        /// </summary>
        public bool StepOneTurn(DungeonFloorModel floor)
        {
            if (floor != null && HasEscapeGrace(floor.TurnCount)) return false;
            if (floor == null || _waypoints.Count <= 1)
            {
                return floor != null && Coord == floor.PlayerCoord;
            }

            GridCoord target = _waypoints[_nextWaypointIndex];
            if (Coord == target)
            {
                _nextWaypointIndex = (_nextWaypointIndex + 1) % _waypoints.Count;
                target = _waypoints[_nextWaypointIndex];
            }

            CardinalDirection desired = ResolveStepDirection(Coord, target, Facing);
            if (floor.CanMove(Coord, desired, out _))
            {
                Facing = desired;
                Coord = Coord.Step(desired);
            }
            else
            {
                // Try perpendicular axis toward target if primary axis hits an obstacle
                CardinalDirection alt = ResolveAlternateDirection(Coord, target, desired);
                if (alt != desired && floor.CanMove(Coord, alt, out _))
                {
                    Facing = alt;
                    Coord = Coord.Step(alt);
                }
            }

            if (Coord == target)
            {
                _nextWaypointIndex = (_nextWaypointIndex + 1) % _waypoints.Count;
                GridCoord upcoming = _waypoints[_nextWaypointIndex];
                Facing = ResolveStepDirection(Coord, upcoming, Facing);
            }

            return Coord == floor.PlayerCoord;
        }

        private static CardinalDirection ResolveStepDirection(GridCoord from, GridCoord to, CardinalDirection fallback)
        {
            int dx = to.X - from.X;
            int dy = to.Y - from.Y;
            if (dx == 0 && dy == 0) return fallback;

            if (Math.Abs(dx) >= Math.Abs(dy))
            {
                return dx > 0 ? CardinalDirection.East : CardinalDirection.West;
            }
            return dy > 0 ? CardinalDirection.North : CardinalDirection.South;
        }

        private static CardinalDirection ResolveAlternateDirection(GridCoord from, GridCoord to, CardinalDirection primary)
        {
            int dx = to.X - from.X;
            int dy = to.Y - from.Y;
            if (primary == CardinalDirection.East || primary == CardinalDirection.West)
            {
                if (dy > 0) return CardinalDirection.North;
                if (dy < 0) return CardinalDirection.South;
            }
            else
            {
                if (dx > 0) return CardinalDirection.East;
                if (dx < 0) return CardinalDirection.West;
            }
            return primary;
        }
    }
}
