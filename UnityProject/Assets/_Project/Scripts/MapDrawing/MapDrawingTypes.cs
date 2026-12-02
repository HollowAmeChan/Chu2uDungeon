using System;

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
}
