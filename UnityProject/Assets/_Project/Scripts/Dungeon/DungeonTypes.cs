using System;

namespace Chu2uDungeon.Dungeon
{
    public enum CardinalDirection
    {
        North = 0, // +Z
        East  = 1, // +X
        South = 2, // -Z
        West  = 3  // -X
    }

    public enum TileVisibilityState
    {
        Unexplored = 0,
        ExploredOutOfSight = 1, // Stripped grey geometry only (no props/enemies/traps)
        VisibleInFacingFov = 2  // Full color + all dynamic entities
    }

    public enum EncounterDangerTier
    {
        SafeGreen = 0,
        CautionYellow = 1,
        DangerRed = 2
    }

    [Serializable]
    public struct GridCoord : IEquatable<GridCoord>
    {
        public int X;
        public int Y;

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public GridCoord Step(CardinalDirection dir)
        {
            switch (dir)
            {
                case CardinalDirection.North: return new GridCoord(X, Y + 1);
                case CardinalDirection.East:  return new GridCoord(X + 1, Y);
                case CardinalDirection.South: return new GridCoord(X, Y - 1);
                default:                      return new GridCoord(X - 1, Y);
            }
        }

        public bool Equals(GridCoord other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public static bool operator ==(GridCoord a, GridCoord b) => a.Equals(b);
        public static bool operator !=(GridCoord a, GridCoord b) => !a.Equals(b);
        public override string ToString() => $"({X}, {Y})";
    }
}
