using UnityEngine;

namespace Chu2uDungeon.Core
{
    /// <summary>
    /// Single source of truth for all colors across materials, lighting, fog, and UI.
    /// Exact mirror of Palette_Master.png (16x16 swatch grid, 8x8 px per cell) and Tools/BlenderAddon.
    /// </summary>
    public static class Chu2uPalette
    {
        public const int GridCols = 16;
        public const int GridRows = 16;
        public const int CellPixels = 8;

        // --- Row 0: Chu2u (羽啾) ---
        public static readonly Color Chu2uHair       = Hex("#F1F4F8");
        public static readonly Color Chu2uHairShadow = Hex("#C8CFE0");
        public static readonly Color Chu2uLime       = Hex("#D4DA7B"); // Official theme color
        public static readonly Color Chu2uTechBlack  = Hex("#252A30");
        public static readonly Color Chu2uStrapGreen = Hex("#7CE875");
        public static readonly Color Chu2uSockOrange = Hex("#DF924D");
        public static readonly Color Chu2uEyePurple  = Hex("#A488E8");
        public static readonly Color Chu2uEyeBlue    = Hex("#6CC8F5");
        public static readonly Color Chu2uSkin       = Hex("#FFE9DC");
        public static readonly Color Chu2uCollarPink = Hex("#F7B9CE");
        public static readonly Color Chu2uWirePurple = Hex("#979BE0");
        public static readonly Color Chu2uStarYellow = Hex("#FCE468");

        // --- Row 1: Cosmic Cats (5 variants, shared by allies & enemies) & Props ---
        public static readonly Color CatGreen        = Hex("#7CE875");
        public static readonly Color CatGreenHi      = Hex("#C7F8C2");
        public static readonly Color CatBlue         = Hex("#6AB8F7");
        public static readonly Color CatBlueHi       = Hex("#C4E4FD");
        public static readonly Color CatPurple       = Hex("#B57BF5");
        public static readonly Color CatRed          = Hex("#F06A78");
        public static readonly Color CatYellow       = Hex("#F5DC6E");
        public static readonly Color StickerWhite    = Hex("#FFFFFF");
        public static readonly Color PropMicPurple   = Hex("#B4AEF2");
        public static readonly Color PropGlowOrange  = Hex("#FF9D3B");
        public static readonly Color PropGlowYellow  = Hex("#FFF07A");
        public static readonly Color PropSilver      = Hex("#DCE3EC");

        // --- Row 2: Viridis (小松绿) & Chlorophyll (叶绿素) ---
        public static readonly Color ViridisHair     = Hex("#8EB056");
        public static readonly Color ViridisEye      = Hex("#D95F76");
        public static readonly Color ViridisEgg      = Hex("#F6C84C");
        public static readonly Color ViridisBrown    = Hex("#7D6352");
        public static readonly Color ChickenBody     = Hex("#E2ECC8");
        public static readonly Color ChickenLeaf     = Hex("#9CC46B");
        public static readonly Color ChickenBelly    = Hex("#F9F4DF");
        public static readonly Color ChickenEmoDark  = Hex("#46757D");

        // --- Row 3: Sumire (枝堇) & Pink Axolotl (小粉螈) ---
        public static readonly Color SumireHair      = Hex("#B4A6BF");
        public static readonly Color SumireDress     = Hex("#26232C");
        public static readonly Color SumireLace      = Hex("#F6F4FA");
        public static readonly Color SumireVine      = Hex("#4E3170");
        public static readonly Color AxolotlPink     = Hex("#F8C9D8");
        public static readonly Color AxolotlGill     = Hex("#EA98B5");

        // --- Row 4: Dungeon 1F Bright Signal Atrium ---
        public static readonly Color EnvFloorWarm    = Hex("#ECEAE0");
        public static readonly Color EnvFloorMint    = Hex("#CFE8D2");
        public static readonly Color EnvWallLight    = Hex("#D8E0E8");
        public static readonly Color EnvWallTrimBlue = Hex("#6EA9D8");
        public static readonly Color EnvSignalGreen  = Hex("#7CE875");
        public static readonly Color EnvChestGold    = Hex("#F3C44E");
        public static readonly Color EnvChestWood    = Hex("#B37B54");
        public static readonly Color EnvShortcutBlue = Hex("#5B7BC0");
        public static readonly Color CoolShadowTint  = Hex("#586382");
        public static readonly Color ExploredFogGrey = Hex("#7A8294");

        // --- Lighting & Sky ---
        public static readonly Color SunWarmLight    = Hex("#FFF3DE");
        public static readonly Color SkyTop          = Hex("#7EC6F2");
        public static readonly Color SkyHorizon      = Hex("#E9F6FA");
        public static readonly Color SkyGround       = Hex("#C5D4DE");
        public static readonly Color AmbientSky      = Hex("#BBDDF5");
        public static readonly Color AmbientEquator  = Hex("#E8ECEF");
        public static readonly Color AmbientGround   = Hex("#8C95A8");

        // --- UI Accents ---
        public static readonly Color UiPanelDark     = Hex("#1E2430");
        public static readonly Color UiPanelBorder   = Hex("#46536E");
        public static readonly Color UiTextLight     = Hex("#F4F7FA");
        public static readonly Color UiAccentLime    = Hex("#D4DA7B");
        public static readonly Color RadarSafeGreen  = Hex("#68E385");
        public static readonly Color RadarWarnYellow = Hex("#F5D050");
        public static readonly Color RadarDangerRed  = Hex("#F05B6C");

        public static Vector2 SwatchUV(int rowFromTop, int colFromLeft)
        {
            float u = (colFromLeft + 0.5f) / GridCols;
            float v = 1f - (rowFromTop + 0.5f) / GridRows;
            return new Vector2(u, v);
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }
    }
}
