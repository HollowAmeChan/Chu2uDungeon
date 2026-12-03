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

            // 1. Crisp 32x32 Point-Filtered Seamless Surface Textures (16 texels per meter on 2m tiles!)
            var texFloorWarm  = SavePixelTex("Tex_FloorWarm_32.png",  BuildFloorWarm32(),  repeat: true);
            var texFloorMint  = SavePixelTex("Tex_FloorMint_32.png",  BuildFloorMint32(),  repeat: true);
            var texWallLight  = SavePixelTex("Tex_WallLight_32.png",  BuildWallLight32(),  repeat: true);
            var texWallCap    = SavePixelTex("Tex_WallCapDark_32.png", BuildWallCapDark32(), repeat: true);
            var texChasmWater = SavePixelTex("Tex_ChasmWater_32.png", BuildChasmWater32(), repeat: true);
            var texChestWood  = SavePixelTex("Tex_ChestWood_32.png",  BuildChestWood32(),  repeat: true);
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
        // 1. Seamless 32x32 Hand-Crafted Pixel-Art Surface Textures
        // =====================================================================
        private static Texture2D BuildFloorWarm32()
        {
            // Warm sandstone dungeon flagstones (4 staggered 16x16 / 16x8 blocks with crisp 1px bevels & mortar!)
            var t = MakeBlank(32, 32);
            Color32 mortar   = Hex("#A89E8A");
            Color32 stoneA   = Hex("#DCD4C0");
            Color32 stoneB   = Hex("#D3C9B2");
            Color32 stoneC   = Hex("#E3DCC9");
            Color32 hiLight  = Hex("#EFE9DA");
            Color32 shade    = Hex("#C4BA9F");
            Color32 speck    = Hex("#B7AD96");
            Color32 mossDot  = Hex("#9CC98C");

            FillRect(t, 0, 0, 32, 32, mortar);

            void DrawSlab(int x0, int y0, int w, int h, Color32 baseC)
            {
                FillRect(t, x0 + 1, y0 + 1, w - 2, h - 2, baseC);
                // Top & left crisp sunlit bevel
                FillRect(t, x0 + 1, y0 + h - 2, w - 3, 1, hiLight);
                FillRect(t, x0 + 1, y0 + 2, 1, h - 3, hiLight);
                // Bottom & right soft shade bevel
                FillRect(t, x0 + 2, y0 + 1, w - 3, 1, shade);
                FillRect(t, x0 + w - 2, y0 + 1, 1, h - 3, shade);
            }

            // Staggered flagstone layout
            DrawSlab(0,  0,  16, 16, stoneA);
            DrawSlab(16, 0,  16, 16, stoneB);
            DrawSlab(0,  16, 10, 16, stoneC);
            DrawSlab(10, 16, 14, 16, stoneA);
            DrawSlab(24, 16, 8,  16, stoneB);

            // Subtle hand-placed stone texture pixels & tiny corner moss
            int[,] specks = { { 4, 5 }, { 11, 10 }, { 21, 6 }, { 27, 11 }, { 5, 22 }, { 15, 25 }, { 19, 20 }, { 28, 26 } };
            for (int i = 0; i < specks.GetLength(0); i++) Put(t, specks[i, 0], specks[i, 1], speck);
            Put(t, 1, 1, mossDot); Put(t, 2, 1, mossDot); Put(t, 16, 15, mossDot); Put(t, 24, 16, mossDot);

            t.Apply();
            return t;
        }

        private static Texture2D BuildFloorMint32()
        {
            // Pastel mint signal walkway tiles with delicate inlaid lime-white circuit corner pips!
            var t = MakeBlank(32, 32);
            Color32 seam     = Hex("#8EB597");
            Color32 baseMint = Hex("#C2E0C4");
            Color32 innerHi  = Hex("#D6EED7");
            Color32 shade    = Hex("#AAD0AE");
            Color32 groove   = Hex("#9AC2A0");
            Color32 limePip  = Hex("#E6F29A");

            FillRect(t, 0, 0, 32, 32, seam);
            FillRect(t, 1, 1, 30, 30, baseMint);
            FillRect(t, 1, 30, 30, 1, innerHi);
            FillRect(t, 1, 1, 1, 30, innerHi);
            FillRect(t, 2, 1, 29, 1, shade);
            FillRect(t, 30, 1, 1, 29, shade);

            // Inner framed signal runway inlay
            FillRect(t, 5, 5, 22, 1, groove);
            FillRect(t, 5, 26, 22, 1, groove);
            FillRect(t, 5, 5, 1, 22, groove);
            FillRect(t, 26, 5, 1, 22, groove);
            FillRect(t, 6, 6, 20, 20, innerHi);

            // Subtle cross micro-seams & glowing chartreuse corner pips
            FillRect(t, 15, 7, 2, 18, baseMint);
            FillRect(t, 7, 15, 18, 2, baseMint);
            FillRect(t, 7, 7, 2, 2, limePip);
            FillRect(t, 23, 7, 2, 2, limePip);
            FillRect(t, 7, 23, 2, 2, limePip);
            FillRect(t, 23, 23, 2, 2, limePip);

            t.Apply();
            return t;
        }

        private static Texture2D BuildWallLight32()
        {
            // Cozy bright atrium wall: crisp pixel-art laboratory stone blocks + clean slate wainscoting baseboard!
            var t = MakeBlank(32, 32);
            Color32 plaster  = Hex("#E6EAEE");
            Color32 plasterB = Hex("#DCE2E8");
            Color32 mortar   = Hex("#B5C0CC");
            Color32 hi       = Hex("#F6F8FA");
            Color32 wainscot = Hex("#606F84");
            Color32 wainHi   = Hex("#798BA3");
            Color32 wainDark = Hex("#455163");
            Color32 skyLine  = Hex("#88C8F2");

            FillRect(t, 0, 0, 32, 32, mortar);

            // Lower wainscoting band (y=0..8)
            FillRect(t, 0, 0, 32, 8, wainscot);
            FillRect(t, 0, 7, 32, 1, wainHi);
            FillRect(t, 0, 0, 32, 2, wainDark);
            FillRect(t, 0, 8, 32, 1, skyLine); // crisp cyan accent line!

            // Mid/upper clean pixel stone panels (y=10..31)
            for (int row = 0; row < 3; row++)
            {
                int y0 = 10 + row * 7;
                int offset = (row % 2) * 8;
                for (int col = -1; col <= 2; col++)
                {
                    int x0 = col * 16 + offset;
                    Color32 bc = ((row + col) & 1) == 0 ? plaster : plasterB;
                    for (int y = y0; y < y0 + 6 && y < 32; y++)
                    {
                        for (int x = x0 + 1; x < x0 + 15; x++)
                        {
                            int wx = ((x % 32) + 32) % 32;
                            Put(t, wx, y, y == y0 + 5 ? hi : bc);
                        }
                    }
                }
            }
            // Subtle architectural panel rivets
            Put(t, 3, 4, wainHi); Put(t, 19, 4, wainHi);

            t.Apply();
            return t;
        }

        private static Texture2D BuildWallCapDark32()
        {
            var t = MakeBlank(32, 32);
            Color32 dark = Hex("#242B3A");
            Color32 mid  = Hex("#2F384A");
            Color32 rim  = Hex("#46546E");
            FillRect(t, 0, 0, 32, 32, dark);
            FillRect(t, 1, 1, 30, 30, mid);
            FillRect(t, 2, 2, 28, 28, dark);
            FillRect(t, 0, 31, 32, 1, rim);
            FillRect(t, 15, 0, 1, 32, mid);
            t.Apply();
            return t;
        }

        private static Texture2D BuildChasmWater32()
        {
            // Vibrant turquoise-cyan pixel water with crisp white/aqua pixel sparkle ripples!
            var t = MakeBlank(32, 32);
            Color32 deep   = Hex("#46A7DC");
            Color32 mid    = Hex("#5CBCEB");
            Color32 bright = Hex("#8BD9FA");
            Color32 foam   = Hex("#E4FAFF");

            FillRect(t, 0, 0, 32, 32, mid);
            // Layered horizontal pixel ripples
            FillRect(t, 2, 4, 9, 2, deep);
            FillRect(t, 18, 9, 10, 2, deep);
            FillRect(t, 6, 17, 11, 2, deep);
            FillRect(t, 20, 25, 9, 2, deep);

            FillRect(t, 3, 7, 7, 1, bright);
            FillRect(t, 17, 13, 8, 1, bright);
            FillRect(t, 8, 21, 9, 1, bright);
            FillRect(t, 21, 28, 7, 1, bright);

            // Crisp pixel-art water sparkles
            Put(t, 5, 7, foam); Put(t, 6, 7, foam);
            Put(t, 21, 13, foam); Put(t, 22, 13, foam);
            Put(t, 12, 21, foam); Put(t, 24, 28, foam);
            Put(t, 14, 4, bright); Put(t, 28, 19, bright);

            t.Apply();
            return t;
        }

        private static Texture2D BuildChestWood32()
        {
            var t = MakeBlank(32, 32);
            Color32 darkWood = Hex("#7A4D30");
            Color32 midWood  = Hex("#9E6842");
            Color32 hiWood   = Hex("#BA8358");
            Color32 goldTrim = Hex("#E8BE52");

            FillRect(t, 0, 0, 32, 32, midWood);
            for (int y = 0; y < 32; y += 8)
            {
                FillRect(t, 0, y, 32, 1, darkWood);
                FillRect(t, 0, y + 6, 32, 1, hiWood);
            }
            FillRect(t, 0, 0, 3, 32, goldTrim);
            FillRect(t, 29, 0, 3, 32, goldTrim);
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
