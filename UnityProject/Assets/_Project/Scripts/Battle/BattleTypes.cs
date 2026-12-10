using System;

namespace Chu2uDungeon.Battle
{
    public enum BattleSide
    {
        Player = 0,
        Enemy = 1
    }

    /// <summary>
    /// Player side: 4 Front + 4 Back + 4 hidden Support slots (Labyrinth of Refrain style).
    /// Enemy side: 6 Front + 6 Back active slots (+ 6x2 ghosted next-wave preview rows behind).
    /// </summary>
    public enum BattleRowKind
    {
        Front = 0,
        Back = 1,
        SupportHidden = 2,
        NextWaveFrontPreview = 3,
        NextWaveBackPreview = 4
    }

    public enum TargetPattern
    {
        SingleUnit = 0,
        EntireRow = 1,
        ColumnPierce = 2,
        CrossAdjacent = 3,
        AllSide = 4,
        Self = 5
    }

    public enum SkillEffectKind
    {
        PhysicalDamage = 0,
        SignalDamage = 1,
        Heal = 2,
        BuffAttack = 3,
        BuffDefense = 4,
        Guard = 5
    }

    public enum FormationId
    {
        FreeFormation = 0,
        SignalSpearhead = 1, // 1+ Front & 2+ Back: Back signal DMG +18%, Party SPD +15%
        CosmicAegis = 2,     // 2+ Front & 1+ Back: Front mitigation +20%, Back +2 SP/turn
        AllOutRush = 3,      // 3+ Front: Party Physical ATK +22%
        LoneSpyResonance = 4 // Only 1 active unit: +25% All stats
    }

    public enum BattleOutcome
    {
        InProgress = 0,
        Victory = 1,
        Defeat = 2,
        Fled = 3
    }

    public enum FanMascotSpecies
    {
        Chu2u = 0,
        CosmicCatGreen = 1,
        CosmicCatBlue = 2,
        CosmicCatPurple = 3,
        CosmicCatRed = 4,
        CosmicCatYellow = 5,
        ChlorophyllChicken = 6,
        PinkAxolotl = 7,
        KomatsuMidori = 8,
        Sumire = 9,
        CosmicCatGhostWave = 10
    }

    [Serializable]
    public struct BattleSlotCoord : IEquatable<BattleSlotCoord>
    {
        public BattleRowKind Row;
        public int Column;

        public BattleSlotCoord(BattleRowKind row, int column)
        {
            Row = row;
            Column = column;
        }

        public bool Equals(BattleSlotCoord other) => Row == other.Row && Column == other.Column;
        public override bool Equals(object obj) => obj is BattleSlotCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((int)Row, Column);
        public static bool operator ==(BattleSlotCoord a, BattleSlotCoord b) => a.Equals(b);
        public static bool operator !=(BattleSlotCoord a, BattleSlotCoord b) => !a.Equals(b);
        public override string ToString() => $"{Row}[{Column}]";
    }
}
