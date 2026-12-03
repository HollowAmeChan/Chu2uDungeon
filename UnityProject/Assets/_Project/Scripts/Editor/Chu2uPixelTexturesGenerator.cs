using System.IO;
using UnityEditor;
using UnityEngine;
using Chu2uDungeon.Core;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Generates crisp Point-filtered 32x32 pixel-art surface tile textures (Minecraft / Disgaea HD-Texel craft)
    /// and 8 Minecraft-style alpha-cutout diorama card textures & materials (vines, corner ferns, chasm reeds,
    /// Chu2u alien-cat wall pennant, dangling plug cable, floor moss pebbles, floating sparkles & holo radio rings)
    /// to eliminate boxy 3D edges while running at silky-smooth shimmer-free Native HD resolution.
    /// </summary>
    public static class Chu2uPixelTexturesGenerator
    {
        public const string TexDir = "Assets/_Project/Art/Textures/PixelWorld";
        public const string CutoutMatDir = "Assets/_Project/Art/Palettes/Cutouts";

        [MenuItem("Chu2uDungeon/Visual/Generate HD-Texel Surface & Alpha-Cutout Diorama Pack")]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(Path.GetFullPath(TexDir));
            Directory.CreateDirectory(Path.GetFullPath(CutoutMatDir));

            // 1. Crisp 64x64 Fine-Pixel Point-Filtered Seamless Surface Textures (32 texels/m on 2m tiles — Nippon Ichi / Square Enix crisp detail!)
            var texFloorWarm  = SavePixelTex("Tex_FloorWarm_64.png",  BuildFloorWarm64(),  repeat: true);
            var texFloorMint  = SavePixelTex("Tex_FloorMint_64.png",  BuildFloorMint64(),  repeat: true);
            var texWallLight  = SavePixelTex("Tex_WallLight_64.png",  BuildWallLight64(),  repeat: true);
            var texWallCap    = SavePixelTex("Tex_WallCapDark_64.png", BuildWallCapDark64(), repeat: true);
            var texChasmWater = SavePixelTex("Tex_ChasmWater_64.png", BuildChasmWater64(), repeat: true);
            var texChestWood  = SavePixelTex("Tex_ChestWood_64.png",  BuildChestWood64(),  repeat: true);
            var texMacroStone = SavePixelTex("Tex_WorldMacroStone_64.png", BuildWorldMacroStone64(), repeat: true, filterMode: FilterMode.Bilinear);

            // 2. Wire Multi-Scale Pixel-Art Surface Textures + Spherical Bayer Dither flags into Environment Materials!
            //    Floors/Water: _EnableSphereDither = 0 (never fade!), subtle macro weathering breaks large-room repetition!
            //    Walls/Trims/Caps/Doors: _EnableSphereDither = 1 (smooth spherical Bayer 4x4 cutaway around Chu2u in ALL 4 camera angles!)
            ApplySurfaceToMaterial("Assets/_Project/Art/Palettes/M_Env_FloorWarm.mat",  texFloorWarm,  Color.white, worldScale: 0.5f, patternStrength: 0f,
                macroTex: texMacroStone, macroScale: 0.125f, macroStrength: 0.24f, enableSphereDither: false);
            ApplySurfaceToMaterial("Assets/_Project/Art/Palettes/M_Env_FloorMint.mat",  texFloorMint,  Color.white, worldScale: 0.5f, patternStrength: 0f,
                macroTex: texMacroStone, macroScale: 0.125f, macroStrength: 0.16f, enableSphereDither: false);
            ApplySurfaceToMaterial("Assets/_Project/Art/Palettes/M_Env_WallLight.mat",  texWallLight,  Color.white, worldScale: 0.5f, patternStrength: 0f,
                macroTex: texMacroStone, macroScale: 0.14f,  macroStrength: 0.20f, enableSphereDither: true);
            ApplySurfaceToMaterial("Assets/_Project/Art/Palettes/M_Env_WallCapDark.mat", texWallCap,   Color.white, worldScale: 0.5f, patternStrength: 0f,
                enableSphereDither: true);
            ApplySurfaceToMaterial("Assets/_Project/Art/Palettes/M_Env_ChasmWater.mat", texChasmWater, Color.white, worldScale: 0.5f, patternStrength: 0f,
                scrollSpeed: new Vector2(0.08f, 0.05f), emission: new Color(0.06f, 0.22f, 0.30f, 1f), enableSphereDither: false);
            ApplySurfaceToMaterial("Assets/_Project/Art/Palettes/M_Prop_ChestWood.mat", texChestWood,  Color.white, worldScale: 1.0f, patternStrength: 0f,
                enableSphereDither: false);

            // Also enable smooth spherical Bayer dither on wall trim, wall signal rails, and door frames!
            SetSphereDitherFlag("Assets/_Project/Art/Palettes/M_Env_WallTrimBlue.mat", true);
            SetSphereDitherFlag("Assets/_Project/Art/Palettes/M_Env_SignalGreen.mat",  true);
            SetSphereDitherFlag("Assets/_Project/Art/Palettes/M_Prop_DoorBlue.mat",    true);

            // 3. Crisp 32x32 Alpha-Cutout Transparent Diorama Card Textures (Minecraft edge-softening craft!)
            var texVineHang   = SavePixelTex("Cutout_VineHang_32.png",    BuildCutoutVineHang32(),   repeat: false);
            var texCornerFern = SavePixelTex("Cutout_CornerFern_32.png",  BuildCutoutCornerFern32(), repeat: false);
            var texChasmReed  = SavePixelTex("Cutout_ChasmReed_32.png",   BuildCutoutChasmReed32(),  repeat: false);
            var texWallPoster = SavePixelTex("Cutout_WallPoster_32.png",  BuildCutoutWallPoster32(), repeat: false);
            var texCableLoop  = SavePixelTex("Cutout_CableLoop_32.png",   BuildCutoutCableLoop32(),  repeat: false);
            var texFloorMoss  = SavePixelTex("Cutout_FloorMoss_32.png",   BuildCutoutFloorMoss32(),  repeat: false);
            var texSparkle    = SavePixelTex("Cutout_SparkleStar_32.png", BuildCutoutSparkle32(),    repeat: false);
            var texHoloRing   = SavePixelTex("Cutout_BeaconHolo_32.png",  BuildCutoutHoloRing32(),   repeat: false);

            // 4. Create WebGL2-safe Chu2u/PixelCutoutLit Materials (wall-mounted cutouts fade smoothly with walls!)
            MakeCutoutMat("M_Cutout_VineHang",    texVineHang,   windSway: 0.032f, emission: Color.black,                           enableSphereDither: true);
            MakeCutoutMat("M_Cutout_CornerFern",  texCornerFern, windSway: 0.038f, emission: new Color(0.04f, 0.12f, 0.05f, 1f),    enableSphereDither: true);
            MakeCutoutMat("M_Cutout_ChasmReed",   texChasmReed,  windSway: 0.042f, emission: new Color(0.05f, 0.16f, 0.20f, 1f),    enableSphereDither: false);
            MakeCutoutMat("M_Cutout_WallPoster",  texWallPoster, windSway: 0.0f,   emission: new Color(0.05f, 0.06f, 0.03f, 1f),    enableSphereDither: true);
            MakeCutoutMat("M_Cutout_CableLoop",   texCableLoop,  windSway: 0.012f, emission: new Color(0.04f, 0.10f, 0.04f, 1f),    enableSphereDither: true);
            MakeCutoutMat("M_Cutout_FloorMoss",   texFloorMoss,  windSway: 0.0f,   emission: Color.black,                           enableSphereDither: false);
            MakeCutoutMat("M_Cutout_SparkleStar", texSparkle,    windSway: 0.020f, emission: new Color(0.45f, 0.42f, 0.14f, 1f),    enableSphereDither: false);
            MakeCutoutMat("M_Cutout_BeaconHolo",  texHoloRing,   windSway: 0.010f, emission: new Color(0.18f, 0.55f, 0.28f, 1f),    enableSphereDither: false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Chu2uPixelTexturesGenerator] Generated 6 HD-texel surface textures & 8 alpha-cutout diorama materials.");
        }

        private static Texture2D SavePixelTex(string fileName, Texture2D tex, bool repeat, FilterMode filterMode = FilterMode.Point)
        {
            string assetPath = $"{TexDir}/{fileName}";
            string fullPath = Path.GetFullPath(assetPath);
            byte[] pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            bool needsWrite = true;
            if (File.Exists(fullPath))
            {
                byte[] existing = File.ReadAllBytes(fullPath);
                if (existing.Length == pngBytes.Length)
                {
                    needsWrite = false;
                    for (int i = 0; i < existing.Length; i++)
                    {
                        if (existing[i] != pngBytes[i]) { needsWrite = true; break; }
                    }
                }
            }

            if (needsWrite)
            {
                File.WriteAllBytes(fullPath, pngBytes);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            }
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                TextureWrapMode desiredWrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                bool dirty =
                    imp.textureType != TextureImporterType.Default ||
                    imp.mipmapEnabled ||
                    imp.filterMode != filterMode ||
                    imp.wrapMode != desiredWrap ||
                    imp.alphaIsTransparency != !repeat ||
                    imp.textureCompression != TextureImporterCompression.Uncompressed;

                if (needsWrite || dirty)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.mipmapEnabled = false;
                    imp.filterMode = filterMode;
                    imp.wrapMode = desiredWrap;
                    imp.alphaIsTransparency = !repeat;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.anisoLevel = 0;
                    imp.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void ApplySurfaceToMaterial(
            string matPath, Texture2D tex, Color tint, float worldScale, float patternStrength,
            Vector2? scrollSpeed = null, Color? emission = null,
            Texture2D macroTex = null, float macroScale = 0.125f, float macroStrength = 0f,
            bool enableSphereDither = false)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) return;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_UseWorldPixelUV", 1f);
            mat.SetFloat("_WorldTileScale", worldScale);
            mat.SetFloat("_PatternStrength", patternStrength);
            mat.SetVector("_ScrollSpeed", scrollSpeed.HasValue ? new Vector4(scrollSpeed.Value.x, scrollSpeed.Value.y, 0f, 0f) : Vector4.zero);
            if (macroTex != null)
            {
                mat.SetTexture("_MacroMap", macroTex);
                mat.SetFloat("_MacroTileScale", macroScale);
                mat.SetFloat("_MacroStrength", macroStrength);
                mat.SetColor("_MacroTint", Color.white);
            }
            else
            {
                mat.SetFloat("_MacroStrength", 0f);
            }
            mat.SetFloat("_EnableSphereDither", enableSphereDither ? 1f : 0f);
            if (emission.HasValue) mat.SetColor("_EmissionColor", emission.Value);
            EditorUtility.SetDirty(mat);
        }

        private static void SetSphereDitherFlag(string matPath, bool enabled)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) return;
            mat.SetFloat("_EnableSphereDither", enabled ? 1f : 0f);
            EditorUtility.SetDirty(mat);
        }

        private static Material MakeCutoutMat(string name, Texture2D tex, float windSway, Color emission, bool enableSphereDither = false)
        {
            Shader cutoutShader = Shader.Find("Chu2u/PixelCutoutLit");
            if (cutoutShader == null)
            {
                Debug.LogError("[Chu2uPixelTexturesGenerator] Shader 'Chu2u/PixelCutoutLit' not found.");
                return null;
            }
            string path = $"{CutoutMatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(cutoutShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = cutoutShader;
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Cutoff", 0.45f);
            mat.SetColor("_ShadowTint", Chu2uPalette.CoolShadowTint);
            mat.SetFloat("_WindSway", windSway);
            mat.SetFloat("_WindSpeed", 2.2f);
            mat.SetColor("_EmissionColor", emission);
            mat.SetFloat("_Visibility", 1f);
            mat.SetFloat("_UnseenBrightness", 0.34f);
            mat.SetFloat("_UnseenDesaturate", 0.62f);
            mat.SetColor("_UnseenTint", new Color(0.54f, 0.63f, 0.84f, 1f));
            mat.SetFloat("_EnableSphereDither", enableSphereDither ? 1f : 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D BuildWorldMacroStone64()
        {
            // Seamless tileable 64x64 multi-scale world weathering & warm/cool tonal zoning overlay!
            // Repeats cleanly over 8m x 8m spans so 20x20 rooms look organic and handcrafted instead of tiled.
            const int s = 64;
            var t = MakeBlank(s, s);
            const float twoPi = Mathf.PI * 2f;
            for (int y = 0; y < s; y++)
            {
                float ny = y / (float)s;
                for (int x = 0; x < s; x++)
                {
                    float nx = x / (float)s;
                    // Seamless periodic multi-octave waves
                    float w1 = Mathf.Sin(nx * twoPi) * Mathf.Cos(ny * twoPi);
                    float w2 = Mathf.Sin((nx * 2f + ny) * twoPi + 1.1f) * 0.55f;
                    float w3 = Mathf.Cos((nx - ny * 3f) * twoPi + 2.4f) * 0.30f;
                    float v = Mathf.Clamp01(0.5f + (w1 + w2 + w3) * 0.28f);

                    // Subtle organic stone tonal variation (cool limestone patches <-> warm sunlit sandstone patches)
                    float r = Mathf.Lerp(0.84f, 1.06f, v);
                    float g = Mathf.Lerp(0.87f, 1.05f, v);
                    float b = Mathf.Lerp(0.92f, 1.01f, v);
                    t.SetPixel(x, y, new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), 1f));
                }
            }
            t.Apply();
            return t;
        }

        private static Color32 Hex(string hex, byte a = 255)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return new Color32((byte)Mathf.RoundToInt(c.r * 255), (byte)Mathf.RoundToInt(c.g * 255), (byte)Mathf.RoundToInt(c.b * 255), a);
        }

        private static Texture2D MakeBlank(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color32[w * h];
            tex.SetPixels32(clear);
            return tex;
        }

        private static void Put(Texture2D t, int x, int y, Color32 c)
        {
            if (x >= 0 && x < t.width && y >= 0 && y < t.height) t.SetPixel(x, y, c);
        }

        private static void FillRect(Texture2D t, int x0, int y0, int w, int h, Color32 c)
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    Put(t, x, y, c);
        }

        // =====================================================================
        // 1. Seamless 64x64 Fine-Pixel Hand-Crafted Surface Textures (32 px/m)
        // =====================================================================
        private static Texture2D BuildFloorWarm64()
        {
            // Fine-pixel 64x64 warm atrium sandstone flagstones: multi-sized staggered slabs, double bevel highlights,
            // hairline cracks, stone grain speckles, and delicate mint moss sprigs tucked along mortar seams!
            var t = MakeBlank(64, 64);
            Color32 mortar   = Hex("#9F9582");
            Color32 mortarDk = Hex("#8C8270");
            Color32 stoneA   = Hex("#DED6C3");
            Color32 stoneB   = Hex("#D5CBB5");
            Color32 stoneC   = Hex("#E5DEC9");
            Color32 stoneD   = Hex("#CFC4AC");
            Color32 hiLight  = Hex("#F2ECE0");
            Color32 hiSoft   = Hex("#E9E2D2");
            Color32 shade    = Hex("#C3B89E");
            Color32 speck    = Hex("#B5AA92");
            Color32 mossA    = Hex("#7FC080");
            Color32 mossB    = Hex("#B0E498");

            FillRect(t, 0, 0, 64, 64, mortar);

            void DrawSlab(int x0, int y0, int w, int h, Color32 baseC)
            {
                // 1px deep shadow mortar line + crisp slab fill
                FillRect(t, x0, y0, w, 1, mortarDk);
                FillRect(t, x0, y0, 1, h, mortarDk);
                FillRect(t, x0 + 1, y0 + 1, w - 2, h - 2, baseC);
                // Top & left crisp sunlit double bevel
                FillRect(t, x0 + 1, y0 + h - 2, w - 3, 1, hiLight);
                FillRect(t, x0 + 2, y0 + h - 3, w - 5, 1, hiSoft);
                FillRect(t, x0 + 1, y0 + 2, 1, h - 3, hiLight);
                // Bottom & right soft shade bevel
                FillRect(t, x0 + 2, y0 + 1, w - 3, 1, shade);
                FillRect(t, x0 + w - 2, y0 + 1, 1, h - 3, shade);
                // Corner chamfer dots for organic hand-dressed stone feel
                Put(t, x0 + 1, y0 + 1, mortar);
                Put(t, x0 + w - 2, y0 + h - 2, shade);
            }

            // Rich staggered 4-row ashlar masonry pattern across 64x64 (zero repetitive checkerboard!)
            DrawSlab(0,  0,  22, 16, stoneA);
            DrawSlab(22, 0,  18, 16, stoneB);
            DrawSlab(40, 0,  24, 16, stoneC);

            DrawSlab(0,  16, 14, 16, stoneC);
            DrawSlab(14, 16, 26, 16, stoneA);
            DrawSlab(40, 16, 14, 16, stoneD);
            DrawSlab(54, 16, 10, 16, stoneB);

            DrawSlab(0,  32, 24, 16, stoneB);
            DrawSlab(24, 32, 20, 16, stoneC);
            DrawSlab(44, 32, 20, 16, stoneA);

            DrawSlab(0,  48, 16, 16, stoneD);
            DrawSlab(16, 48, 22, 16, stoneA);
            DrawSlab(38, 48, 26, 16, stoneB);

            // Fine mineral speckles & delicate hairline weathering scratches
            int[,] specks =
            {
                { 6, 5 }, { 14, 11 }, { 29, 7 }, { 34, 12 }, { 48, 6 }, { 56, 10 },
                { 7, 23 }, { 21, 26 }, { 33, 21 }, { 47, 25 }, { 59, 22 },
                { 10, 39 }, { 18, 42 }, { 30, 37 }, { 39, 43 }, { 52, 38 },
                { 6, 54 }, { 24, 57 }, { 31, 52 }, { 46, 58 }, { 58, 53 }
            };
            for (int i = 0; i < specks.GetLength(0); i++)
            {
                int sx = specks[i, 0], sy = specks[i, 1];
                Put(t, sx, sy, speck);
                if ((i & 1) == 0) Put(t, sx + 1, sy, hiSoft);
            }

            // Hairline chiseled cracks on two stones
            Put(t, 18, 24, mortar); Put(t, 19, 24, mortar); Put(t, 20, 23, shade);
            Put(t, 49, 55, mortar); Put(t, 50, 56, mortar); Put(t, 51, 56, shade);

            // Tiny pixel-art moss clusters tucked into stone mortar intersections
            Put(t, 22, 16, mossA); Put(t, 23, 16, mossB); Put(t, 22, 17, mossA);
            Put(t, 40, 32, mossA); Put(t, 41, 31, mossB); Put(t, 39, 32, mossA);
            Put(t, 14, 48, mossA); Put(t, 15, 49, mossB);

            t.Apply();
            return t;
        }

        private static Texture2D BuildFloorMint64()
        {
            // Fine-pixel 64x64 mint signal walkway: etched geometric laboratory borders, fine circuit trace lines,
            // beveled inner porcelain-mint tiles, and glowing lime-gold corner indicator nodes!
            var t = MakeBlank(64, 64);
            Color32 seam     = Hex("#84AD8E");
            Color32 baseMint = Hex("#C4E2C6");
            Color32 innerHi  = Hex("#D9F1DA");
            Color32 bright   = Hex("#EAF8EB");
            Color32 shade    = Hex("#A6CCA9");
            Color32 groove   = Hex("#92BC99");
            Color32 limePip  = Hex("#E8F498");
            Color32 cyanPip  = Hex("#A6E4FA");

            FillRect(t, 0, 0, 64, 64, seam);
            FillRect(t, 1, 1, 62, 62, baseMint);
            // Outer crisp bevel
            FillRect(t, 1, 62, 62, 1, bright);
            FillRect(t, 1, 1, 1, 62, bright);
            FillRect(t, 2, 1, 61, 1, shade);
            FillRect(t, 62, 1, 1, 61, shade);

            // Fine recessed outer circuit groove frame
            FillRect(t, 6, 6, 52, 1, groove);
            FillRect(t, 6, 57, 52, 1, groove);
            FillRect(t, 6, 6, 1, 52, groove);
            FillRect(t, 57, 6, 1, 52, groove);

            // Inner bright ceramic deck with 4 subtle sub-quadrants
            FillRect(t, 8, 8, 48, 48, innerHi);
            FillRect(t, 8, 55, 48, 1, bright);
            FillRect(t, 8, 8, 1, 48, bright);
            FillRect(t, 31, 10, 2, 44, baseMint);
            FillRect(t, 10, 31, 44, 2, baseMint);
            // Delicate recessed micro-groove inside center cross
            FillRect(t, 32, 12, 1, 40, groove);
            FillRect(t, 12, 32, 40, 1, groove);

            // Center alien-diamond star motif
            FillRect(t, 28, 28, 8, 8, baseMint);
            FillRect(t, 29, 29, 6, 6, bright);
            FillRect(t, 30, 30, 4, 4, limePip);
            Put(t, 31, 31, bright); Put(t, 32, 32, bright);

            // Glowing corner circuit pips + tiny cyan terminal ticks
            int[,] corners = { { 10, 10 }, { 50, 10 }, { 10, 50 }, { 50, 50 } };
            for (int i = 0; i < corners.GetLength(0); i++)
            {
                int cx = corners[i, 0], cy = corners[i, 1];
                FillRect(t, cx, cy, 4, 4, groove);
                FillRect(t, cx + 1, cy + 1, 2, 2, limePip);
            }
            FillRect(t, 30, 3, 4, 2, cyanPip);
            FillRect(t, 30, 59, 4, 2, cyanPip);
            FillRect(t, 3, 30, 2, 4, cyanPip);
            FillRect(t, 59, 30, 2, 4, cyanPip);

            t.Apply();
            return t;
        }

        private static Texture2D BuildWallLight64()
        {
            // Fine-pixel 64x64 cozy bright atrium wall: crisp laboratory stone ashlar courses, beveled mortar,
            // slate wainscoting panels with brass/cyan accent trim, and delicate panel rivets!
            var t = MakeBlank(64, 64);
            Color32 plasterA = Hex("#EAEFF4");
            Color32 plasterB = Hex("#DFE5EC");
            Color32 plasterC = Hex("#E4EAF0");
            Color32 mortar   = Hex("#B2BECA");
            Color32 mortarDk = Hex("#9CAAB8");
            Color32 hi       = Hex("#FAFCFE");
            Color32 shade    = Hex("#CBD4DF");
            Color32 wainscot = Hex("#5D6D82");
            Color32 wainMid  = Hex("#6A7B92");
            Color32 wainHi   = Hex("#8497B0");
            Color32 wainDark = Hex("#424E61");
            Color32 skyLine  = Hex("#88CBF6");
            Color32 limeLed  = Hex("#D8F088");

            FillRect(t, 0, 0, 64, 64, mortar);

            // Lower wainscoting paneling (y = 0..17)
            FillRect(t, 0, 0, 64, 16, wainscot);
            FillRect(t, 0, 0, 64, 3, wainDark);
            FillRect(t, 0, 14, 64, 2, wainHi);
            FillRect(t, 0, 16, 64, 2, skyLine);
            FillRect(t, 0, 18, 64, 1, mortarDk);

            // Inset beveled panels on wainscoting
            for (int p = 0; p < 2; p++)
            {
                int px = p * 32 + 3;
                FillRect(t, px, 4, 26, 9, wainDark);
                FillRect(t, px + 1, 5, 24, 7, wainMid);
                FillRect(t, px + 1, 11, 24, 1, wainHi);
                Put(t, px + 3, 8, wainHi);
                Put(t, px + 22, 8, wainHi);
            }
            // Tiny glowing signal indicator dot on right wainscot panel
            FillRect(t, 56, 8, 2, 2, limeLed);

            // Upper 4 fine stone courses (y = 19..63)
            int[] rowH = { 11, 11, 11, 12 };
            int curY = 19;
            for (int row = 0; row < rowH.Length; row++)
            {
                int h = rowH[row];
                int offset = (row % 2) * 16;
                for (int col = -1; col <= 2; col++)
                {
                    int x0 = col * 32 + offset;
                    Color32 bc = ((row + col) % 3) == 0 ? plasterA : (((row + col) & 1) == 0 ? plasterB : plasterC);
                    for (int y = curY + 1; y < curY + h && y < 64; y++)
                    {
                        for (int x = x0 + 1; x < x0 + 31; x++)
                        {
                            int wx = ((x % 64) + 64) % 64;
                            Color32 c = bc;
                            if (y == curY + h - 1) c = hi;
                            else if (y == curY + 1) c = shade;
                            else if (x == x0 + 1) c = hi;
                            else if (x == x0 + 30) c = shade;
                            Put(t, wx, y, c);
                        }
                    }
                }
                curY += h;
            }

            // Subtle top crown molding shadow line
            FillRect(t, 0, 62, 64, 1, shade);
            FillRect(t, 0, 63, 64, 1, hi);

            t.Apply();
            return t;
        }

        private static Texture2D BuildWallCapDark64()
        {
            var t = MakeBlank(64, 64);
            Color32 dark = Hex("#222938");
            Color32 mid  = Hex("#2E374A");
            Color32 hi   = Hex("#3C4860");
            Color32 rim  = Hex("#4E5D7A");

            FillRect(t, 0, 0, 64, 64, dark);
            FillRect(t, 2, 2, 60, 60, mid);
            FillRect(t, 4, 4, 56, 56, dark);
            FillRect(t, 0, 62, 64, 2, rim);
            FillRect(t, 0, 0, 64, 1, hi);
            FillRect(t, 31, 2, 2, 60, mid);
            FillRect(t, 2, 31, 60, 2, mid);
            Put(t, 8, 8, hi); Put(t, 55, 8, hi); Put(t, 8, 55, hi); Put(t, 55, 55, hi);
            t.Apply();
            return t;
        }

        private static Texture2D BuildChasmWater64()
        {
            // Fine-pixel 64x64 luminous turquoise-cyan water with layered caustic arcs & crisp white sparkle glints!
            var t = MakeBlank(64, 64);
            Color32 deep   = Hex("#3C9ED6");
            Color32 mid    = Hex("#56B8EA");
            Color32 bright = Hex("#84D8FA");
            Color32 crest  = Hex("#B8EEFF");
            Color32 foam   = Hex("#ECFCFF");

            FillRect(t, 0, 0, 64, 64, mid);

            // Seamless layered pixel wave troughs & bright caustic crests
            int[,] troughs =
            {
                { 4, 6, 16 }, { 34, 10, 18 }, { 12, 20, 20 }, { 42, 26, 16 },
                { 6, 36, 18 }, { 32, 42, 22 }, { 14, 52, 18 }, { 46, 58, 14 }
            };
            for (int i = 0; i < troughs.GetLength(0); i++)
            {
                int wx = troughs[i, 0], wy = troughs[i, 1], wl = troughs[i, 2];
                for (int k = 0; k < wl; k++)
                {
                    int x = (wx + k) % 64;
                    int yOff = (k < 3 || k >= wl - 3) ? 1 : 0;
                    Put(t, x, (wy + yOff) % 64, deep);
                    Put(t, x, (wy + yOff + 1) % 64, deep);
                    // Bright highlight ripple right above trough
                    Put(t, (x + 2) % 64, (wy + yOff + 3) % 64, bright);
                    if (k > 3 && k < wl - 4)
                    {
                        Put(t, (x + 3) % 64, (wy + yOff + 4) % 64, crest);
                    }
                }
            }

            // Crisp pixel-art water diamond sparkles
            int[,] glints = { { 11, 10 }, { 43, 14 }, { 21, 24 }, { 50, 30 }, { 15, 40 }, { 41, 46 }, { 24, 56 }, { 54, 61 } };
            for (int i = 0; i < glints.GetLength(0); i++)
            {
                int gx = glints[i, 0], gy = glints[i, 1];
                Put(t, gx, gy, foam);
                Put(t, (gx + 1) % 64, gy, foam);
                Put(t, gx, (gy + 1) % 64, crest);
                Put(t, (gx + 63) % 64, gy, crest);
            }

            t.Apply();
            return t;
        }

        private static Texture2D BuildChestWood64()
        {
            var t = MakeBlank(64, 64);
            Color32 darkWood = Hex("#72462B");
            Color32 midWood  = Hex("#9A643F");
            Color32 grain    = Hex("#885534");
            Color32 hiWood   = Hex("#BA8256");
            Color32 goldDark = Hex("#B68A2E");
            Color32 goldTrim = Hex("#ECC45A");
            Color32 goldHi   = Hex("#FFF0A6");

            FillRect(t, 0, 0, 64, 64, midWood);
            for (int y = 0; y < 64; y += 12)
            {
                FillRect(t, 0, y, 64, 2, darkWood);
                FillRect(t, 0, y + 4, 64, 1, grain);
                FillRect(t, 0, y + 9, 64, 2, hiWood);
            }
            // Left & right brass straps with rivets
            FillRect(t, 0, 0, 6, 64, goldTrim);
            FillRect(t, 0, 0, 1, 64, goldHi);
            FillRect(t, 5, 0, 1, 64, goldDark);
            FillRect(t, 58, 0, 6, 64, goldTrim);
            FillRect(t, 58, 0, 1, 64, goldDark);
            FillRect(t, 63, 0, 1, 64, goldHi);
            for (int y = 6; y < 64; y += 14)
            {
                FillRect(t, 2, y, 2, 2, goldHi);
                FillRect(t, 60, y, 2, 2, goldHi);
            }
            t.Apply();
            return t;
        }

        // =====================================================================
        // 2. Minecraft-Style 32x32 Alpha-Cutout Transparent Diorama Cards
        // =====================================================================
        private static Texture2D BuildCutoutVineHang32()
        {
            // Cascading mint-green pixel vines hanging down from wall top edge (y=31 down to y=4) + tiny chartreuse blooms!
            var t = MakeBlank(32, 32);
            Color32 darkLeaf  = Hex("#3F7D4E");
            Color32 midLeaf   = Hex("#6BC276");
            Color32 hiLeaf    = Hex("#A6EA8E");
            Color32 blossom   = Hex("#EEF58C");

            void Strand(int sx, int bottomY, int swayDir)
            {
                for (int y = 31; y >= bottomY; y--)
                {
                    int x = sx + Mathf.RoundToInt(Mathf.Sin((31 - y) * 0.35f) * swayDir);
                    Put(t, x, y, darkLeaf);
                    Put(t, x + 1, y, midLeaf);
                    if ((y % 4) == 0)
                    {
                        Put(t, x - 1, y, midLeaf); Put(t, x - 2, y - 1, hiLeaf);
                        Put(t, x + 2, y - 1, midLeaf); Put(t, x + 2, y, hiLeaf);
                    }
                    if ((y % 7) == 2)
                    {
                        Put(t, x + (swayDir > 0 ? 2 : -1), y, blossom);
                    }
                }
            }

            // Top dense fringe gripping wall cap
            FillRect(t, 2, 29, 28, 3, darkLeaf);
            FillRect(t, 4, 30, 24, 2, midLeaf);
            FillRect(t, 6, 31, 18, 1, hiLeaf);

            Strand(6,  11, 1);
            Strand(13, 5, -1);
            Strand(20, 14, 1);
            Strand(26, 8, -1);

            t.Apply();
            return t;
        }

        private static Texture2D BuildCutoutCornerFern32()
        {
            // Lush Minecraft crossed-plane glowing mint fern & soft clover cluster anchored at bottom (y=0)!
            var t = MakeBlank(32, 32);
            Color32 dark  = Hex("#36724C");
            Color32 mid   = Hex("#68C87A");
            Color32 lime  = Hex("#B5EE86");
            Color32 tip   = Hex("#EAF69B");
            Color32 petal = Hex("#C8A8FF"); // subtle Chu2u lavender bud!

            void DrawFrond(int baseX, float angleDeg, int length)
            {
                float rad = angleDeg * Mathf.Deg2Rad;
                for (int i = 0; i < length; i++)
                {
                    int x = baseX + Mathf.RoundToInt(Mathf.Cos(rad) * i);
                    int y = 1 + Mathf.RoundToInt(Mathf.Sin(rad) * i);
                    Color32 c = i < length * 0.35f ? dark : (i < length * 0.78f ? mid : lime);
                    Put(t, x, y, c);
                    Put(t, x + 1, y, c);
                    if (i > 3 && i < length - 2 && (i % 3 == 0))
                    {
                        Put(t, x - 1, y + 1, lime);
                        Put(t, x + 2, y + 1, mid);
                    }
                    if (i == length - 1) Put(t, x, y + 1, tip);
                }
            }

            DrawFrond(15, 132f, 16);
            DrawFrond(15, 110f, 22);
            DrawFrond(16, 88f,  25);
            DrawFrond(16, 66f,  21);
            DrawFrond(17, 45f,  15);

            // Base clump + two tiny pastel lavender-lime buds
            FillRect(t, 11, 0, 10, 4, dark);
            FillRect(t, 12, 2, 8, 3, mid);
            Put(t, 9, 14, petal); Put(t, 10, 15, tip);
            Put(t, 23, 12, petal); Put(t, 22, 13, tip);

            t.Apply();
            return t;
        }

        private static Texture2D BuildCutoutChasmReed32()
        {
            // Delicate glowing cyan-mint pixel water reeds & glowing turquoise droplets for chasm edges!
            var t = MakeBlank(32, 32);
            Color32 stem  = Hex("#3A888E");
            Color32 aqua  = Hex("#68D8E8");
            Color32 glow  = Hex("#C4FCFF");
            Color32 lime  = Hex("#D4DA7B");

            void Reed(int x0, int h, int lean)
            {
                for (int y = 0; y < h; y++)
                {
                    int x = x0 + Mathf.RoundToInt((y / (float)h) * lean);
                    Put(t, x, y, y < h * 0.45f ? stem : aqua);
                    if (y < h * 0.7f) Put(t, x + 1, y, stem);
                }
                int tx = x0 + lean;
                Put(t, tx, h, glow); Put(t, tx + 1, h, glow); Put(t, tx, h + 1, lime);
            }

            Reed(7,  18, -3);
            Reed(12, 25, -1);
            Reed(17, 22,  2);
            Reed(22, 15,  4);
            // Floating water-sparkle dots
            Put(t, 6, 22, glow); Put(t, 25, 21, glow); Put(t, 15, 28, lime);
            t.Apply();
            return t;
        }

        private static Texture2D BuildCutoutWallPoster32()
        {
            // Cute Y2K Chu2u Alien-Cat Signal Pennant / Warning Sticker pinned on atrium walls!
            var t = MakeBlank(32, 32);
            Color32 ink   = Hex("#1A202E");
            Color32 paper = Hex("#F2F6FA");
            Color32 lime  = Hex("#D4DA7B");
            Color32 cyan  = Hex("#7CC4F8");
            Color32 tape  = Hex("#8AE68E");

            // Slightly crooked poster sheet with crisp 1px dark ink border + tape strip on top!
            FillRect(t, 5, 4, 22, 23, ink);
            FillRect(t, 6, 5, 20, 21, paper);
            FillRect(t, 6, 21, 20, 5, lime);
            // Top masking tape holding the poster
            FillRect(t, 12, 25, 8, 4, tape);
            FillRect(t, 13, 26, 6, 2, paper);

            // Mini pixel alien-cat face inside poster!
            FillRect(t, 10, 9, 12, 8, ink);
            FillRect(t, 10, 17, 3, 2, ink); // left cat ear
            FillRect(t, 19, 17, 3, 2, ink); // right cat ear
            // Glowing lime oval alien eyes
            FillRect(t, 11, 12, 3, 3, lime);
            FillRect(t, 18, 12, 3, 3, lime);
            // Cyan signal bar below
            FillRect(t, 9, 6, 14, 2, cyan);
            // Tiny retro window dots in header
            Put(t, 23, 23, ink); Put(t, 21, 23, ink);

            t.Apply();
            return t;
        }

        private static Texture2D BuildCutoutCableLoop32()
        {
            // Hanging black pixel tech-cable swag with a cute glowing lime Chu2u plug dangling at the center!
            var t = MakeBlank(32, 32);
            Color32 cable   = Hex("#232A3A");
            Color32 cableHi = Hex("#4B5975");
            Color32 lime    = Hex("#B8EE7C");
            Color32 plugEye = Hex("#1A202E");

            // Parabolic catenary cable hanging from top-left (0,28) to top-right (31,28)
            for (int x = 0; x < 32; x++)
            {
                float nx = (x - 15.5f) / 15.5f;
                int y = Mathf.RoundToInt(18f + nx * nx * 11f);
                Put(t, x, y, cable);
                Put(t, x, y + 1, cable);
                if (x % 3 == 0) Put(t, x, y + 1, cableHi);
            }
            // Dangling mini Chu2u plug tail charm in center!
            for (int y = 11; y <= 18; y++) Put(t, 16, y, cable);
            FillRect(t, 13, 6, 7, 6, lime);
            Put(t, 14, 9, plugEye); Put(t, 18, 9, plugEye); // cute little plug face!
            Put(t, 14, 4, cableHi); Put(t, 14, 5, cableHi); // prongs
            Put(t, 18, 4, cableHi); Put(t, 18, 5, cableHi);

            t.Apply();
            return t;
        }

        private static Texture2D BuildCutoutFloorMoss32()
        {
            // Flat floor decal: scattered pixel pebbles, tiny crack lines & mint-clover edge cluster
            var t = MakeBlank(32, 32);
            Color32 pebDark = Hex("#8C8578");
            Color32 pebHi   = Hex("#CFC8B8");
            Color32 mossA   = Hex("#6CBF72");
            Color32 mossB   = Hex("#A6E88A");

            FillRect(t, 4, 6, 4, 3, pebDark); FillRect(t, 4, 8, 3, 1, pebHi);
            FillRect(t, 11, 4, 3, 2, pebDark); Put(t, 11, 5, pebHi);
            FillRect(t, 22, 18, 4, 3, pebDark); FillRect(t, 22, 20, 3, 1, pebHi);
            // Tiny mint clover cluster
            FillRect(t, 7, 13, 5, 4, mossA);
            Put(t, 8, 16, mossB); Put(t, 10, 15, mossB);
            FillRect(t, 18, 9, 4, 3, mossA);
            Put(t, 19, 11, mossB);
            FillRect(t, 14, 23, 5, 3, mossA);
            Put(t, 16, 25, mossB);
            t.Apply();
            return t;
        }

        private static Texture2D BuildCutoutSparkle32()
        {
            // Crisp floating pixel-art 4-point golden-lime treasure glint stars!
            var t = MakeBlank(32, 32);
            Color32 gold  = Hex("#F6D668");
            Color32 white = Hex("#FFFDE8");
            Color32 lime  = Hex("#D4DA7B");

            void DrawStar(int cx, int cy, int r, Color32 outer, Color32 core)
            {
                for (int i = -r; i <= r; i++)
                {
                    Put(t, cx + i, cy, outer);
                    Put(t, cx, cy + i, outer);
                }
                FillRect(t, cx - 1, cy - 1, 3, 3, core);
            }

            DrawStar(16, 19, 7, gold, white);
            DrawStar(7,  10, 4, lime, white);
            DrawStar(25, 12, 3, gold, white);
            Put(t, 22, 25, white);
            Put(t, 9,  24, lime);

            t.Apply();
            return t;
        }

        private static Texture2D BuildCutoutHoloRing32()
        {
            // Pixel-art holographic signal wave arcs & tiny alien star above Signal Beacons!
            var t = MakeBlank(32, 32);
            Color32 mint = Hex("#7CEB88");
            Color32 cyan = Hex("#7EE0FF");
            Color32 glow = Hex("#F2FFCA");

            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = x - 15.5f;
                    float dy = y - 15.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(r - 12.5f) < 0.9f && (Mathf.Abs(dx) > 4f || dy > 3f))
                        Put(t, x, y, cyan);
                    else if (Mathf.Abs(r - 8.2f) < 0.85f && dy > -6f)
                        Put(t, x, y, mint);
                }
            }
            // Center pixel star
            FillRect(t, 14, 15, 4, 2, glow);
            FillRect(t, 15, 14, 2, 4, glow);
            t.Apply();
            return t;
        }
    }
}
