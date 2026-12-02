using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    /// <summary>
    /// Computes exact affected grid slots for all JRPG grid patterns on Player (4x2) or Enemy (6x2) boards.
    /// </summary>
    public static class BattleGridTargeting
    {
        public const int PlayerColumns = 4;
        public const int EnemyColumns = 6;

        public static int GetColumnCount(BattleSide side) => side == BattleSide.Player ? PlayerColumns : EnemyColumns;

        public static List<BattleSlotCoord> ResolveTargetSlots(BattleSide targetSide, TargetPattern pattern, BattleSlotCoord primarySlot)
        {
            var result = new List<BattleSlotCoord>();
            int cols = GetColumnCount(targetSide);
            BattleRowKind row = primarySlot.Row == BattleRowKind.Back ? BattleRowKind.Back : BattleRowKind.Front;
            int col = primarySlot.Column < 0 ? 0 : (primarySlot.Column >= cols ? cols - 1 : primarySlot.Column);

            switch (pattern)
            {
                case TargetPattern.SingleUnit:
                case TargetPattern.Self:
                    result.Add(new BattleSlotCoord(row, col));
                    break;

                case TargetPattern.EntireRow:
                    for (int c = 0; c < cols; c++)
                    {
                        result.Add(new BattleSlotCoord(row, c));
                    }
                    break;

                case TargetPattern.ColumnPierce:
                    result.Add(new BattleSlotCoord(BattleRowKind.Front, col));
                    result.Add(new BattleSlotCoord(BattleRowKind.Back, col));
                    break;

                case TargetPattern.CrossAdjacent:
                    result.Add(new BattleSlotCoord(row, col));
                    if (col - 1 >= 0) result.Add(new BattleSlotCoord(row, col - 1));
                    if (col + 1 < cols) result.Add(new BattleSlotCoord(row, col + 1));
                    BattleRowKind otherRow = row == BattleRowKind.Front ? BattleRowKind.Back : BattleRowKind.Front;
                    result.Add(new BattleSlotCoord(otherRow, col));
                    break;

                case TargetPattern.AllSide:
                    for (int c = 0; c < cols; c++) result.Add(new BattleSlotCoord(BattleRowKind.Front, c));
                    for (int c = 0; c < cols; c++) result.Add(new BattleSlotCoord(BattleRowKind.Back, c));
                    break;
            }

            return result;
        }
    }
}
