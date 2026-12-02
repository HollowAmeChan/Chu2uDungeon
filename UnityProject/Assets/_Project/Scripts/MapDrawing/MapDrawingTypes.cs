using System;
using Chu2uDungeon.Dungeon;

namespace Chu2uDungeon.MapDrawing
{
    public enum MapPaintColor
    {
        None = 0,
        FloorStandard = 1,
        FloorSafe = 2,
        FloorHazard = 3,
        FloorSpecial = 4
    }

    public enum MapPinType
    {
        None = 0,
        Door = 1,
        OneWayShortcut = 2,
        TreasureClosed = 3,
        TreasureOpened = 4,
        Stairs = 5,
        FoeMarker = 6,
        EventExclamation = 7,
        GatherPoint = 8
    }

    [Flags]
    public enum WallEdgeMask
    {
        None  = 0,
        North = 1 << 0,
        East  = 1 << 1,
        South = 1 << 2,
        West  = 1 << 3
    }

    public enum AutoMapMode
    {
        /// <summary>
        /// Classic Etrian Odyssey default: ONLY auto-paints the single floor tile directly underfoot
        /// (+ auto-refreshes interacted tiles). Never maps distant visible tiles so manual cartography shines!
        /// </summary>
        UnderfootFloorOnly = 0,

        /// <summary>
        /// Auto-paints the underfoot tile AND traces walls immediately adjacent to the underfoot tile.
        /// </summary>
        UnderfootFloorAndWalls = 1,

        /// <summary>
        /// Full manual cartography — zero automatic floor drawing.
        /// </summary>
        Off = 2
    }

    public enum MapToolMode
    {
        FloorBrush = 0,
        WallPen = 1,
        PinStamp = 2,
        MemoNote = 3
    }

    [Serializable]
    public struct MapCellAnnotation : IEquatable<MapCellAnnotation>
    {
        public MapPaintColor FloorColor;
        public WallEdgeMask Walls;
        public MapPinType Pin;
        public string Memo;

        public bool Equals(MapCellAnnotation other)
        {
            return FloorColor == other.FloorColor
                && Walls == other.Walls
                && Pin == other.Pin
                && string.Equals(Memo ?? string.Empty, other.Memo ?? string.Empty, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => obj is MapCellAnnotation other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(FloorColor, Walls, Pin, Memo ?? string.Empty);
        public static bool operator ==(MapCellAnnotation a, MapCellAnnotation b) => a.Equals(b);
        public static bool operator !=(MapCellAnnotation a, MapCellAnnotation b) => !a.Equals(b);
    }

    public static class WallEdgeMaskExtensions
    {
        public static WallEdgeMask ToWallMask(this CardinalDirection dir)
        {
            switch (dir)
            {
                case CardinalDirection.North: return WallEdgeMask.North;
                case CardinalDirection.East:  return WallEdgeMask.East;
                case CardinalDirection.South: return WallEdgeMask.South;
                default:                      return WallEdgeMask.West;
            }
        }
    }
}
