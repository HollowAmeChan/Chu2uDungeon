using System;

namespace Chu2uDungeon.Dungeon
{
    [Serializable]
    public struct DungeonCellData
    {
        public DungeonFloorKind Floor;
        public DungeonEdgeKind NorthEdge;
        public DungeonEdgeKind EastEdge;
        public DungeonEdgeKind SouthEdge;
        public DungeonEdgeKind WestEdge;
        public DungeonPropKind Prop;
        public string PropNote;

        public bool IsWalkable => Floor is DungeonFloorKind.WarmStone or DungeonFloorKind.MintSignal
            or DungeonFloorKind.GardenSoil or DungeonFloorKind.GardenPath
            or DungeonFloorKind.LabEpoxy or DungeonFloorKind.LabAccent;
        public bool IsSightTransparent => Floor != DungeonFloorKind.Void;

        public DungeonEdgeKind GetEdge(CardinalDirection dir)
        {
            switch (dir)
            {
                case CardinalDirection.North: return NorthEdge;
                case CardinalDirection.East:  return EastEdge;
                case CardinalDirection.South: return SouthEdge;
                default:                      return WestEdge;
            }
        }

        public void SetEdge(CardinalDirection dir, DungeonEdgeKind kind)
        {
            switch (dir)
            {
                case CardinalDirection.North: NorthEdge = kind; break;
                case CardinalDirection.East:  EastEdge = kind; break;
                case CardinalDirection.South: SouthEdge = kind; break;
                default:                      WestEdge = kind; break;
            }
        }
    }
}
