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

    public enum FanMascotSpecies
    {
        Chu2u = 0,
        CosmicCatGreen = 1,
        CosmicCatBlue = 2,
        CosmicCatPurple = 3,
        CosmicCatRed = 4,
        CosmicCatYellow = 5,
        ChlorophyllChicken = 6,
        PinkAxolotl = 7
    }
}
