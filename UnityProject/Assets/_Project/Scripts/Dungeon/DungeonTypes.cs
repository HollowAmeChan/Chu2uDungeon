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

    public enum DungeonFloorKind
    {
        Void = 0,
        WarmStone = 1,
        MintSignal = 2,
        SightThroughChasm = 3, // Non-walkable, with line of sight across the gap
        GardenSoil = 4,
        GardenPath = 5,
        LabEpoxy = 6,
        LabAccent = 7
    }

    public enum DungeonEdgeKind
    {
        Open = 0,
        SolidWall = 1,
        Door = 2,
        OneWayShortcut = 3 // Passable from entry side; unlocks bidirectional after interaction
    }

    public enum DungeonPropKind
    {
        None = 0,
        TreasureChest = 1,
        StairsDown = 2,
        SignalBeacon = 3,
        Switch = 4,
        FoeMarker = 5,
        StairsUp = 6
    }

    public enum DungeonBiomeTheme
    {
        OfficeSignalAtrium = 0,
        BedroomSafe = 1,
        ViridisBioWing = 2,
        CavernSanctum = 3,
        RelayLounge = 4
    }

    public static class CardinalDirectionExtensions
    {
        public static CardinalDirection TurnLeft(this CardinalDirection dir) => (CardinalDirection)(((int)dir + 3) & 3);
        public static CardinalDirection TurnRight(this CardinalDirection dir) => (CardinalDirection)(((int)dir + 1) & 3);
        public static CardinalDirection Opposite(this CardinalDirection dir) => (CardinalDirection)(((int)dir + 2) & 3);

        public static float ToYawDegrees(this CardinalDirection dir)
        {
            switch (dir)
            {
                case CardinalDirection.North: return 0f;
                case CardinalDirection.East:  return 90f;
                case CardinalDirection.South: return 180f;
                default:                      return 270f;
            }
        }

        public static string ToShortLabel(this CardinalDirection dir)
        {
            switch (dir)
            {
                case CardinalDirection.North: return "N (北)";
                case CardinalDirection.East:  return "E (东)";
                case CardinalDirection.South: return "S (南)";
                default:                      return "W (西)";
            }
        }

        public static void ToDelta(this CardinalDirection dir, out int dx, out int dy)
        {
            switch (dir)
            {
                case CardinalDirection.North: dx = 0;  dy = 1;  break;
                case CardinalDirection.East:  dx = 1;  dy = 0;  break;
                case CardinalDirection.South: dx = 0;  dy = -1; break;
                default:                      dx = -1; dy = 0;  break;
            }
        }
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
            dir.ToDelta(out int dx, out int dy);
            return new GridCoord(X + dx, Y + dy);
        }

        public bool Equals(GridCoord other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public static bool operator ==(GridCoord a, GridCoord b) => a.Equals(b);
        public static bool operator !=(GridCoord a, GridCoord b) => !a.Equals(b);
        public override string ToString() => $"({X}, {Y})";
    }
}
