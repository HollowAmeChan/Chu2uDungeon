using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Deterministically generates crisp, anti-aliased SDF 9-slice UI frames, slanted segmented bars,
    /// glowing encounter radar scope, Y2K Alien-Signal OS chrome, and crisp tool/combat icons.
    /// Zero external dependencies; guarantees razor-sharp scaling in both WebGL and Desktop players.
    /// </summary>
    public static class Chu2uUiSkinGenerator
    {
        public const string SkinDir = "Assets/_Project/Art/UI/Skin";

        [MenuItem("Chu2uDungeon/UI/Generate Y2K Alien-Signal UI Skin Atlas")]
        public static void GenerateAll()
        {
            string fullDir = Path.GetFullPath(SkinDir);
            Directory.CreateDirectory(fullDir);

            // 1. 9-Slice Window, Panel, Button & Badge Frames
            SaveSprite("UI_Frame_TerminalWindow.png", BuildRoundedFrame(128, 128, 16f, 3.0f,
                new Color(0.082f, 0.102f, 0.145f, 0.98f), new Color(1f, 1f, 1f, 1f), innerRimAlpha: 0.14f, topGloss: 0.05f),
                new Vector4(24, 24, 24, 24), FilterMode.Bilinear);

            SaveSprite("UI_Frame_RecessedWell.png", BuildRoundedFrame(128, 128, 12f, 2.0f,
                new Color(0.050f, 0.066f, 0.102f, 0.96f), new Color(1f, 1f, 1f, 0.85f), innerRimAlpha: 0.0f, topGloss: -0.04f),
                new Vector4(20, 20, 20, 20), FilterMode.Bilinear);

            SaveSprite("UI_Frame_ChamferPanel.png", BuildChamferFrame(128, 128, 16f, 2.5f,
                new Color(0.078f, 0.098f, 0.145f, 0.92f), new Color(1f, 1f, 1f, 1f)),
                new Vector4(24, 24, 24, 24), FilterMode.Bilinear);

            SaveSprite("UI_Frame_ButtonPill.png", BuildTintableButton(96, 64, 10f, 2.0f,
                fillBase: 0.88f, borderBright: 1.0f, borderAlpha: 0.55f, glossAmount: 0.10f),
                new Vector4(16, 16, 16, 16), FilterMode.Bilinear);

            SaveSprite("UI_Frame_ButtonSelected.png", BuildTintableButton(96, 64, 10f, 2.5f,
                fillBase: 0.98f, borderBright: 1.0f, borderAlpha: 1.0f, glossAmount: 0.08f),
                new Vector4(16, 16, 16, 16), FilterMode.Bilinear);

            SaveSprite("UI_Frame_CardChannel.png", BuildChannelCardFrame(128, 128, 13f, 2.8f),
                new Vector4(22, 22, 22, 22), FilterMode.Bilinear);

            SaveSprite("UI_Frame_PortraitBox.png", BuildRoundedFrame(96, 96, 11f, 2.5f,
                new Color(0.075f, 0.095f, 0.135f, 1f), new Color(1f, 1f, 1f, 0.95f), innerRimAlpha: 0.18f, topGloss: 0.04f),
                new Vector4(16, 16, 16, 16), FilterMode.Bilinear);

            SaveSprite("UI_Frame_BadgePill.png", BuildSolidPill(96, 36, 14f),
                new Vector4(18, 10, 18, 10), FilterMode.Bilinear);

            SaveSprite("UI_Frame_TopTitlebar.png", BuildTopRoundedBar(128, 48, 14f),
                new Vector4(20, 4, 20, 20), FilterMode.Bilinear);

            // 1b. Nippon Ichi (Labyrinth of Galleria / Disgaea 7) Battle HUD Primitives
            SaveSprite("UI_Ribbon_CommandBlade.png", BuildPointedCommandBlade(224, 60, 26f, 2.6f),
                new Vector4(24, 12, 34, 12), FilterMode.Bilinear);
            SaveSprite("UI_Badge_WaveMedallion.png", BuildWaveMedallion(128),
                Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Frame_GalleriaScrim.png", BuildBottomScrimGradient(16, 64),
                Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Badge_RoleTab.png", BuildRoleTab(144, 34, 12f),
                new Vector4(20, 6, 20, 6), FilterMode.Bilinear);

            GenerateSlantedBattleHud();

            // 2. Slanted Segmented Energy / Signal Bars (10 crisp slanted cells)
            SaveSprite("UI_Bar_SlantedTrack.png", BuildSlantedSegmentedBar(260, 28, 10, isFill: false),
                Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Bar_SlantedFill.png", BuildSlantedSegmentedBar(260, 28, 10, isFill: true),
                Vector4.zero, FilterMode.Bilinear);

            // 3. Glowing Encounter Radar Scope & Y2K Alien-Signal OS Chrome
            SaveSprite("UI_Radar_ScopeRing.png", BuildRadarScope(128), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Decor_CheckerStrip.png", BuildCheckerStrip(96, 24, 6), Vector4.zero, FilterMode.Point);
            SaveSprite("UI_Decor_WindowControls.png", BuildWindowControls(108, 30), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Decor_AlienCatIcon.png", BuildAlienCatBadge(64), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Decor_Equalizer.png", BuildEqualizerIcon(72, 20), Vector4.zero, FilterMode.Point);

            // 4. Crisp 64x64 White-Tintable UI Icons (Tool Tabs + Utilities + Combat)
            SaveSprite("UI_Icon_Brush.png", BuildIconBrush(64), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Wall.png", BuildIconWall(64), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Pin.png", BuildIconPin(64), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Memo.png", BuildIconMemo(64), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Undo.png", BuildIconUndoRedo(64, flipX: false), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Redo.png", BuildIconUndoRedo(64, flipX: true), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Clear.png", BuildIconTrash(64), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_AutoMap.png", BuildIconSignalAuto(64), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Sword.png", BuildIconSword(64), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Shield.png", BuildIconShield(64), Vector4.zero, FilterMode.Bilinear);

            // 5. Refrain-Style Minimap Bar & Pure Icon-Only Etrian Cartography Icons
            SaveSprite("UI_Icon_Expand.png",         BuildIconExpandCollapse(64, expand: true),  Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Collapse.png",       BuildIconExpandCollapse(64, expand: false), Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_FloorLayers.png",    BuildIconFloorLayers(64),                   Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_Eraser.png",         BuildIconEraser(64),                        Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_PinDoor.png",        BuildIconPinDoor(64),                       Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_PinShortcut.png",    BuildIconPinShortcut(64),                   Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_PinChestClosed.png", BuildIconPinChest(64, opened: false),       Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_PinChestOpen.png",   BuildIconPinChest(64, opened: true),        Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_PinStairs.png",      BuildIconPinStairs(64),                     Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_PinFoe.png",         BuildIconPinFoe(64),                        Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_PinEvent.png",       BuildIconPinEvent(64),                      Vector4.zero, FilterMode.Bilinear);
            SaveSprite("UI_Icon_PinBeacon.png",      BuildIconPinBeacon(64),                     Vector4.zero, FilterMode.Bilinear);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Chu2uUiSkinGenerator] Generated Y2K Alien-Signal UI frames, icons, and slanted battle HUD sprites.");
        }

        private static void GenerateSlantedBattleHud()
        {
            SaveSprite("UI_Card_SlantedBody.png", BuildSlantedPrimitive(256, 128, 14f, (_, _, x, y) =>
            {
                // White-tintable translucent slanted glass + subtle diagonal halftone stripe watermark
                // so Image.color cleanly tints idle dark-navy vs active lime-teal without double-darkening!
                float stripe = (x + y) % 16 == 0 ? 0.14f : 0f;
                float grad = Mathf.Lerp(0.84f, 1.00f, y / 127f);
                float c = Mathf.Clamp01(grad + stripe);
                return new Color(c, c, c, 0.94f);
            }), Vector4.zero, FilterMode.Bilinear);

            SaveSprite("UI_Card_SlantedBorder.png", BuildSlantedPrimitive(256, 128, 14f, (inset, _, _, _) =>
            {
                float outer = 1f - SmoothCoverage(2.5f - inset);
                float inner = SmoothCoverage(5f - inset) - SmoothCoverage(6f - inset);
                return new Color(1f, 1f, 1f, Mathf.Max(outer, inner));
            }), Vector4.zero, FilterMode.Bilinear);

            SaveSprite("UI_Cmd_SlantedButton.png", BuildSlantedPrimitive(224, 52, 12f, (_, left, _, y) =>
            {
                float accent = SmoothCoverage(left - 4f);
                float body = Mathf.Lerp(0.72f, 0.88f, y / 51f);
                return new Color(1f, 1f, 1f, Mathf.Lerp(body, 1f, accent));
            }), Vector4.zero, FilterMode.Bilinear);

            SaveSprite("UI_Bar_SmoothTrack.png", BuildSlantedPrimitive(256, 20, 6f, (inset, _, _, _) =>
            {
                float rim = (1f - SmoothCoverage(1.5f - inset)) * 0.08f;
                return new Color(0.10f + rim, 0.14f + rim, 0.21f + rim, 0.96f);
            }), Vector4.zero, FilterMode.Bilinear);

            SaveSprite("UI_Bar_SmoothFill.png", BuildSlantedPrimitive(256, 20, 6f, (_, _, _, y) =>
            {
                float fromHighlight = (y - 15f) / 4f;
                float sheen = Mathf.Exp(-fromHighlight * fromHighlight);
                return new Color(1f, 1f, 1f, 0.78f + 0.22f * sheen);
            }), Vector4.zero, FilterMode.Bilinear);

            SaveSprite("UI_Tag_SlantedMicro.png", BuildSlantedPrimitive(96, 28, 6f, (_, _, _, _) => Color.white),
                Vector4.zero, FilterMode.Bilinear);
        }

        private static Texture2D BuildSlantedPrimitive(int width, int height, float skew, Func<float, float, int, int, Color> shade)
        {
            const float padding = 1f;
            float slope = skew / (height - 2f * padding);
            float normalize = 1f / Mathf.Sqrt(1f + slope * slope);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                float vertical = Mathf.Min(py - padding, height - padding - py);
                float shift = (py - padding) * slope;
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float left = (px - padding - shift) * normalize;
                    float right = (width - padding - skew + shift - px) * normalize;
                    float inset = Mathf.Min(vertical, Mathf.Min(left, right));
                    Color color = shade(inset, left, x, y);
                    color.a *= SmoothCoverage(-inset);
                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        public static Sprite LoadSkinSprite(string fileName)
        {
            string path = $"{SkinDir}/{fileName}";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null)
            {
                GenerateAll();
                s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return s;
        }

        private static void SaveSprite(string fileName, Texture2D tex, Vector4 border, FilterMode filterMode)
        {
            string assetPath = $"{SkinDir}/{fileName}";
            string fullPath = Path.GetFullPath(assetPath);
            byte[] pngBytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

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
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool importerDirty =
                    importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    importer.spriteBorder != border ||
                    importer.filterMode != filterMode ||
                    importer.mipmapEnabled ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed;

                if (needsWrite || importerDirty)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spriteBorder = border;
                    importer.spritePixelsPerUnit = 100f;
                    importer.mipmapEnabled = false;
                    importer.filterMode = filterMode;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            }
        }

        // =====================================================================
        // SDF Primitives
        // =====================================================================
        private static float SdfRoundedBox(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (halfSize - new Vector2(radius, radius));
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static float SdfChamferBox(Vector2 p, Vector2 halfSize, float chamfer)
        {
            // Cut top-left (x < 0, y > 0) and bottom-right (x > 0, y < 0) corners diagonally!
            float dx = Mathf.Abs(p.x) - halfSize.x;
            float dy = Mathf.Abs(p.y) - halfSize.y;
            float box = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f);
            float diagTL = (-p.x + p.y - (halfSize.x + halfSize.y - chamfer)) * 0.70710678f;
            float diagBR = (p.x - p.y - (halfSize.x + halfSize.y - chamfer)) * 0.70710678f;
            return Mathf.Max(box, Mathf.Max(diagTL, diagBR));
        }

        private static float SdfSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float SmoothCoverage(float dist) => Mathf.Clamp01(0.5f - dist);

        // =====================================================================
        // 9-Slice Frames & Chrome Builders
        // =====================================================================
        private static Texture2D BuildRoundedFrame(int w, int h, float radius, float borderThickness, Color fillCol, Color borderCol, float innerRimAlpha, float topGloss)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 1.5f, h * 0.5f - 1.5f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdfRoundedBox(p, half, radius);
                    float outerMask = SmoothCoverage(d);
                    if (outerMask <= 0.001f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    float innerMask = SmoothCoverage(d + borderThickness);
                    Color f = fillCol;
                    float gloss = (v - 0.5f) * topGloss;
                    f.r = Mathf.Clamp01(f.r + gloss);
                    f.g = Mathf.Clamp01(f.g + gloss);
                    f.b = Mathf.Clamp01(f.b + gloss);

                    // Subtle crisp inner highlight seam just inside the border
                    if (innerRimAlpha > 0f && d < -borderThickness && d > -(borderThickness + 1.5f))
                    {
                        f = Color.Lerp(f, Color.white, innerRimAlpha * (v * 0.7f + 0.3f));
                    }

                    Color c = Color.Lerp(borderCol, f, innerMask);
                    c.a *= outerMask;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildChamferFrame(int w, int h, float chamfer, float borderThickness, Color fillCol, Color borderCol)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 1.5f, h * 0.5f - 1.5f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdfChamferBox(p, half, chamfer);
                    float outerMask = SmoothCoverage(d);
                    if (outerMask <= 0.001f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    float innerMask = SmoothCoverage(d + borderThickness);
                    Color f = fillCol;
                    float sheen = (v - 0.5f) * 0.06f;
                    f.r = Mathf.Clamp01(f.r + sheen);
                    f.g = Mathf.Clamp01(f.g + sheen);
                    f.b = Mathf.Clamp01(f.b + sheen);

                    Color c = Color.Lerp(borderCol, f, innerMask);
                    c.a *= outerMask;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildChannelCardFrame(int w, int h, float radius, float borderThickness)
        {
            // Pure white-tintable border with neutral dark-slate tinted fill?
            // Wait: Image.color multiplies the whole sprite! So we build a crisp white-tintable OUTER BORDER frame
            // (transparent inside!) OR a white-tintable rounded card where border is bright (1.0) and fill is white-based!
            // Actually, having a PURE WHITE BORDER-ONLY 9-slice sprite lets us layer a dark card fill underneath and tint
            // ONLY the border to steel / glowing lime / alert hot-pink cleanly without tinting the dark background!
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 2.0f, h * 0.5f - 2.0f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdfRoundedBox(p, half, radius);
                    float outerMask = SmoothCoverage(d);
                    float innerMask = SmoothCoverage(d + borderThickness);
                    float ring = Mathf.Clamp01(outerMask - innerMask);
                    // Subtle soft outer halo (1.5px outside)
                    float halo = d > 0f ? Mathf.Clamp01(1f - d / 2.2f) * 0.25f : 0f;
                    float a = Mathf.Clamp01(ring + halo);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildTintableButton(int w, int h, float radius, float borderThickness, float fillBase, float borderBright, float borderAlpha, float glossAmount)
        {
            // White-based tintable button so Image.color tints smoothly with bevel + bright top rim!
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 1.5f, h * 0.5f - 1.5f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdfRoundedBox(p, half, radius);
                    float outerMask = SmoothCoverage(d);
                    if (outerMask <= 0.001f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }
                    float innerMask = SmoothCoverage(d + borderThickness);
                    float shade = Mathf.Clamp01(fillBase + (v - 0.5f) * glossAmount);
                    float rim = Mathf.Lerp(borderBright * 0.85f, borderBright, v);
                    float lum = Mathf.Lerp(rim, shade, innerMask);
                    float alpha = Mathf.Lerp(borderAlpha, 1f, innerMask) * outerMask;
                    // Actually for solid tintable buttons keep alpha = outerMask and encode rim in luminance!
                    lum = Mathf.Lerp(Mathf.Min(1f, shade + 0.22f * borderAlpha), shade, innerMask);
                    px[y * w + x] = new Color(lum, lum, lum, outerMask);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSolidPill(int w, int h, float radius)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                float lum = Mathf.Lerp(0.92f, 1.0f, v);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float a = SmoothCoverage(SdfRoundedBox(p, half, radius));
                    px[y * w + x] = new Color(lum, lum, lum, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildTopRoundedBar(int w, int h, float radius)
        {
            // Rounded top-left & top-right corners, flat bottom edge (Y2K OS window titlebar!)
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f + radius); // shift box down so bottom is flat!
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                float lum = Mathf.Lerp(0.93f, 1.0f, v);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - (h * 0.5f - radius));
                    float a = SmoothCoverage(SdfRoundedBox(p, half, radius));
                    px[y * w + x] = new Color(lum, lum, lum, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSlantedSegmentedBar(int w, int h, int segments, bool isFill)
        {
            // 10 sleek Y2K slanted parallelogram energy segments!
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            float padX = 6f;
            float padY = 3f;
            float usableW = w - padX * 2f;
            float segStride = usableW / segments;
            float gap = 4.2f;
            float skew = 5.0f; // slant lean to the right

            for (int y = 0; y < h; y++)
            {
                float ny = (y - padY) / Mathf.Max(1f, h - padY * 2f);
                for (int x = 0; x < w; x++)
                {
                    if (y < padY - 1f || y > h - padY + 1f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    // Un-skew x coordinate based on vertical position
                    float ux = x - padX - (ny - 0.5f) * skew;
                    int idx = Mathf.FloorToInt(ux / segStride);
                    if (idx < 0 || idx >= segments)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    float localX = ux - idx * segStride;
                    float segW = segStride - gap;
                    float cx = localX - segW * 0.5f;
                    float cy = y - h * 0.5f;
                    float d = SdfRoundedBox(new Vector2(cx, cy), new Vector2(segW * 0.5f, (h - padY * 2f) * 0.5f), 2.0f);
                    float a = SmoothCoverage(d);
                    if (a <= 0.001f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    if (isFill)
                    {
                        // Bright glossy white-tintable cell with crisp upper specular band
                        float spec = ny > 0.62f ? 1.0f : Mathf.Lerp(0.84f, 0.96f, ny);
                        px[y * w + x] = new Color(spec, spec, spec, a);
                    }
                    else
                    {
                        // Recessed empty segment slot
                        float inner = SmoothCoverage(d + 1.4f);
                        Color rim = new Color(0.26f, 0.33f, 0.45f, 0.80f);
                        Color hollow = new Color(0.10f, 0.13f, 0.19f, 0.90f);
                        Color c = Color.Lerp(rim, hollow, inner);
                        c.a *= a;
                        px[y * w + x] = c;
                    }
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildRadarScope(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float half = size * 0.5f;
            float maxR = half - 4f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float r = p.magnitude;

                    // Soft radial beacon aura
                    float glow = Mathf.Exp(-(r * r) / (maxR * maxR * 0.24f)) * 0.65f;

                    // Crisp outer scope ring + inner concentric ring
                    float outerRing = SmoothCoverage(Mathf.Abs(r - maxR * 0.88f) - 1.4f) * 0.90f;
                    float innerRing = SmoothCoverage(Mathf.Abs(r - maxR * 0.54f) - 0.9f) * 0.45f;

                    // Cardinal crosshair ticks (N/E/S/W)
                    float crossH = SmoothCoverage(Mathf.Abs(p.y) - 1.0f) * (r < maxR * 0.96f && r > maxR * 0.26f ? 0.55f : 0f);
                    float crossV = SmoothCoverage(Mathf.Abs(p.x) - 1.0f) * (r < maxR * 0.96f && r > maxR * 0.26f ? 0.55f : 0f);

                    // Bright crisp central 4-point diamond crystal
                    float diamondDist = (Mathf.Abs(p.x) + Mathf.Abs(p.y)) - maxR * 0.34f;
                    float diamond = SmoothCoverage(diamondDist);
                    float core = SmoothCoverage(diamondDist + 4.5f);

                    float alpha = Mathf.Clamp01(glow + outerRing + innerRing + Mathf.Max(crossH, crossV) + diamond);
                    float lum = Mathf.Clamp01(0.82f + 0.18f * Mathf.Max(diamond, outerRing) + 0.15f * core);
                    // Pure white-tintable so Image.color smoothly shifts Emerald -> Amber -> Hot-Pink!
                    px[y * size + x] = new Color(lum, lum, lum, alpha);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCheckerStrip(int w, int h, int cell)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            Color dark = new Color(0.08f, 0.10f, 0.14f, 0.92f);
            for (int y = 0; y < h; y++)
            {
                int cy = y / cell;
                for (int x = 0; x < w; x++)
                {
                    int cx = x / cell;
                    // Diagonal fade-in from left so checkerboard sweeps gracefully into the right side!
                    float progress = (float)x / w;
                    bool on = ((cx + cy) % 2 == 0) && (progress > (1f - (float)y / h) * 0.35f);
                    px[y * w + x] = on ? dark : Color.clear;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildWindowControls(int w, int h)
        {
            // Retro Y2K OS window glyphs: [ - ] [ □ ] [ × ] in crisp dark ink (#141923)
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            Color ink = new Color(0.08f, 0.10f, 0.14f, 1f);
            float boxHalf = 11.5f;
            float[] centers = { 18f, 54f, 90f };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float a = 0f;
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 p = new Vector2(x + 0.5f - centers[i], y + 0.5f - h * 0.5f);
                        float bd = SdfRoundedBox(p, new Vector2(boxHalf, boxHalf), 2.5f);
                        float border = SmoothCoverage(bd) - SmoothCoverage(bd + 2.2f);
                        a = Mathf.Max(a, border);

                        if (i == 0) // Minimize '-'
                        {
                            float dash = SdfSegment(p, new Vector2(-5.5f, -3.5f), new Vector2(5.5f, -3.5f)) - 1.3f;
                            a = Mathf.Max(a, SmoothCoverage(dash));
                        }
                        else if (i == 1) // Maximize '□'
                        {
                            float sq = SdfRoundedBox(p, new Vector2(5.5f, 5.0f), 0.5f);
                            float sqLine = SmoothCoverage(sq) - SmoothCoverage(sq + 1.8f);
                            float topBar = SmoothCoverage(SdfSegment(p, new Vector2(-5.5f, 3.8f), new Vector2(5.5f, 3.8f)) - 1.4f);
                            a = Mathf.Max(a, Mathf.Max(sqLine, topBar));
                        }
                        else // Close '×'
                        {
                            float d1 = SdfSegment(p, new Vector2(-5f, -5f), new Vector2(5f, 5f)) - 1.3f;
                            float d2 = SdfSegment(p, new Vector2(-5f, 5f), new Vector2(5f, -5f)) - 1.3f;
                            a = Mathf.Max(a, Mathf.Max(SmoothCoverage(d1), SmoothCoverage(d2)));
                        }
                    }
                    px[y * w + x] = new Color(ink.r, ink.g, ink.b, Mathf.Clamp01(a));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildAlienCatBadge(int size)
        {
            // Minimalist dark-ink Chu2u Alien-Cat Radio head icon (ears + dual antennae + big alien oval eyes!)
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            Color ink = new Color(0.08f, 0.10f, 0.14f, 1f);
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);

                    // Head ellipse
                    Vector2 hp = new Vector2(p.x / 20f, (p.y + 5f) / 14f);
                    float head = SmoothCoverage((hp.magnitude - 1f) * 14f);

                    // Cute cat ears (triangles approximated via tapered segments)
                    float earL = SmoothCoverage(SdfSegment(p, new Vector2(-13f, 2f), new Vector2(-17f, 16f)) - Mathf.Lerp(5.5f, 1.5f, Mathf.Clamp01((p.y - 2f) / 14f)));
                    float earR = SmoothCoverage(SdfSegment(p, new Vector2(13f, 2f), new Vector2(17f, 16f)) - Mathf.Lerp(5.5f, 1.5f, Mathf.Clamp01((p.y - 2f) / 14f)));

                    // Dual alien antennae
                    float antL = SmoothCoverage(SdfSegment(p, new Vector2(-7f, 8f), new Vector2(-16f, 23f)) - 1.6f);
                    float antR = SmoothCoverage(SdfSegment(p, new Vector2(7f, 8f), new Vector2(16f, 23f)) - 1.6f);
                    float tipL = SmoothCoverage((p - new Vector2(-17f, 24f)).magnitude - 3.6f);
                    float tipR = SmoothCoverage((p - new Vector2(17f, 24f)).magnitude - 3.6f);

                    float silhouette = Mathf.Clamp01(Mathf.Max(Mathf.Max(head, Mathf.Max(earL, earR)), Mathf.Max(Mathf.Max(antL, antR), Mathf.Max(tipL, tipR))));

                    // Cut out huge tilted alien oval eyes (transparent so the bright lime titlebar shines through!)
                    Vector2 eL = p - new Vector2(-8.2f, -5.5f);
                    Vector2 eLRot = new Vector2(eL.x * 0.92f + eL.y * 0.38f, -eL.x * 0.38f + eL.y * 0.92f);
                    float eyeL = SmoothCoverage((new Vector2(eLRot.x / 5.4f, eLRot.y / 3.8f).magnitude - 1f) * 4f);

                    Vector2 eR = p - new Vector2(8.2f, -5.5f);
                    Vector2 eRRot = new Vector2(eR.x * 0.92f - eR.y * 0.38f, eR.x * 0.38f + eR.y * 0.92f);
                    float eyeR = SmoothCoverage((new Vector2(eRRot.x / 5.4f, eRRot.y / 3.8f).magnitude - 1f) * 4f);

                    float finalA = Mathf.Clamp01(silhouette - Mathf.Max(eyeL, eyeR));
                    px[y * size + x] = new Color(ink.r, ink.g, ink.b, finalA);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildEqualizerIcon(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            int[] heights = { 6, 13, 18, 9, 15, 11, 19, 8, 12 };
            int barW = 4;
            int stride = 7;
            int startX = 4;
            for (int i = 0; i < heights.Length; i++)
            {
                int bx = startX + i * stride;
                int bh = Mathf.Min(h - 2, heights[i]);
                for (int y = 2; y < 2 + bh; y++)
                {
                    if ((y - 2) % 4 == 3) continue; // segmented equalizer ticks!
                    for (int x = bx; x < bx + barW && x < w; x++)
                    {
                        px[y * w + x] = Color.white;
                    }
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // =====================================================================
        // Crisp 64x64 White-Tintable UI Icons
        // =====================================================================
        private static Texture2D BuildIconBrush(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    // Angled stylus body + crisp nib tip at bottom-left
                    float shaft = SdfSegment(p, new Vector2(-10f, -10f), new Vector2(16f, 16f)) - 5.5f;
                    float tip = SdfSegment(p, new Vector2(-20f, -20f), new Vector2(-10f, -10f)) - Mathf.Lerp(1.2f, 5.2f, Mathf.Clamp01((p.x + p.y + 40f) / 20f));
                    float underline = SdfSegment(p, new Vector2(-21f, -22f), new Vector2(18f, -22f)) - 2.0f;
                    float a = Mathf.Max(SmoothCoverage(Mathf.Min(shaft, tip)), SmoothCoverage(underline) * 0.75f);
                    // Crisp collar cut on stylus
                    float cut = SmoothCoverage(Mathf.Abs((p.x + p.y) - 18f) - 1.2f);
                    a = Mathf.Clamp01(a - cut * 0.85f);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconWall(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float d = 999f;
                    // 3 neat brick rows
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2(-10f, 13f), new Vector2(8.5f, 4.5f), 1.5f));
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2(10f, 13f), new Vector2(8.5f, 4.5f), 1.5f));
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2(0f, 0f), new Vector2(10f, 4.5f), 1.5f));
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2(-16f, 0f), new Vector2(3.5f, 4.5f), 1.5f));
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2(16f, 0f), new Vector2(3.5f, 4.5f), 1.5f));
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2(-10f, -13f), new Vector2(8.5f, 4.5f), 1.5f));
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2(10f, -13f), new Vector2(8.5f, 4.5f), 1.5f));
                    px[y * s + x] = new Color(1f, 1f, 1f, SmoothCoverage(d));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconPin(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float head = (p - new Vector2(0f, 6f)).magnitude - 15f;
                    float tail = SdfSegment(p, new Vector2(0f, -21f), new Vector2(0f, 6f)) - Mathf.Lerp(1.2f, 14.5f, Mathf.Clamp01((p.y + 21f) / 27f));
                    float pinBody = SmoothCoverage(Mathf.Min(head, tail));
                    float hole = SmoothCoverage((p - new Vector2(0f, 6f)).magnitude - 6.0f);
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(pinBody - hole));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconMemo(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float page = SdfRoundedBox(p, new Vector2(16f, 20f), 3.5f);
                    float outline = SmoothCoverage(page) - SmoothCoverage(page + 3.2f);
                    float l1 = SmoothCoverage(SdfSegment(p, new Vector2(-9f, 9f), new Vector2(9f, 9f)) - 2.0f);
                    float l2 = SmoothCoverage(SdfSegment(p, new Vector2(-9f, 0f), new Vector2(9f, 0f)) - 2.0f);
                    float l3 = SmoothCoverage(SdfSegment(p, new Vector2(-9f, -9f), new Vector2(3f, -9f)) - 2.0f);
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(outline, Mathf.Max(l1, Mathf.Max(l2, l3)))));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconUndoRedo(int s, bool flipX)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    if (flipX) p.x = -p.x;

                    // Curved U-turn arrow pointing left on top
                    float topBar = SdfSegment(p, new Vector2(-14f, 8f), new Vector2(6f, 8f)) - 3.0f;
                    float arcCenter = (p - new Vector2(6f, -3f)).magnitude;
                    float arc = (p.x >= 6f) ? Mathf.Abs(arcCenter - 11f) - 3.0f : 999f;
                    float botBar = SdfSegment(p, new Vector2(-8f, -14f), new Vector2(6f, -14f)) - 3.0f;
                    float head1 = SdfSegment(p, new Vector2(-16f, 8f), new Vector2(-6f, 18f)) - 2.8f;
                    float head2 = SdfSegment(p, new Vector2(-16f, 8f), new Vector2(-6f, -2f)) - 2.8f;
                    float d = Mathf.Min(Mathf.Min(topBar, arc), Mathf.Min(botBar, Mathf.Min(head1, head2)));
                    px[y * s + x] = new Color(1f, 1f, 1f, SmoothCoverage(d));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconTrash(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float lid = SdfSegment(p, new Vector2(-16f, 13f), new Vector2(16f, 13f)) - 2.6f;
                    float handle = SdfRoundedBox(p - new Vector2(0f, 17f), new Vector2(6f, 3f), 1.5f);
                    float bin = SdfRoundedBox(p - new Vector2(0f, -5f), new Vector2(13f, 15f), 2.5f);
                    float binLine = SmoothCoverage(bin) - SmoothCoverage(bin + 3.0f);
                    float s1 = SmoothCoverage(SdfSegment(p, new Vector2(-5f, 3f), new Vector2(-5f, -12f)) - 1.8f);
                    float s2 = SmoothCoverage(SdfSegment(p, new Vector2(5f, 3f), new Vector2(5f, -12f)) - 1.8f);
                    float a = Mathf.Max(Mathf.Max(SmoothCoverage(lid), SmoothCoverage(handle)), Mathf.Max(binLine, Mathf.Max(s1, s2)));
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconSignalAuto(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float dot = SmoothCoverage((p - new Vector2(0f, -6f)).magnitude - 4.8f);
                    float r = (p - new Vector2(0f, -6f)).magnitude;
                    float angle = Mathf.Atan2(p.y + 6f, p.x);
                    bool upperCone = angle > 0.35f && angle < (Mathf.PI - 0.35f);
                    float wave1 = upperCone ? SmoothCoverage(Mathf.Abs(r - 12f) - 2.3f) : 0f;
                    float wave2 = upperCone ? SmoothCoverage(Mathf.Abs(r - 20f) - 2.3f) : 0f;
                    float stand = SmoothCoverage(SdfSegment(p, new Vector2(0f, -10f), new Vector2(0f, -20f)) - 2.2f);
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(Mathf.Max(dot, stand), Mathf.Max(wave1, wave2))));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconSword(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float blade = SdfSegment(p, new Vector2(-8f, -8f), new Vector2(18f, 18f)) - 3.6f;
                    float guard = SdfSegment(p, new Vector2(-15f, -1f), new Vector2(-1f, -15f)) - 2.8f;
                    float grip = SdfSegment(p, new Vector2(-18f, -18f), new Vector2(-8f, -8f)) - 2.5f;
                    px[y * s + x] = new Color(1f, 1f, 1f, SmoothCoverage(Mathf.Min(blade, Mathf.Min(guard, grip))));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconShield(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float topW = 16f;
                    float taper = Mathf.Lerp(1.5f, topW, Mathf.Clamp01((p.y + 20f) / 36f));
                    float d = Mathf.Max(Mathf.Abs(p.x) - taper, Mathf.Max(p.y - 17f, -20f - p.y));
                    float outline = SmoothCoverage(d) - SmoothCoverage(d + 3.6f);
                    float centerCross = Mathf.Max(
                        SmoothCoverage(SdfSegment(p, new Vector2(0f, 10f), new Vector2(0f, -10f)) - 2.0f),
                        SmoothCoverage(SdfSegment(p, new Vector2(-7f, 2f), new Vector2(7f, 2f)) - 2.0f)
                    );
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(outline, centerCross * 0.85f)));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // =====================================================================
        // Nippon Ichi (Labyrinth of Galleria / Disgaea 7) Battle HUD Shapes
        // =====================================================================
        private static Texture2D BuildPointedCommandBlade(int w, int h, float tipLen, float borderThickness)
        {
            // Sleek white-tintable pointed horizontal ribbon blade (Refrain/Galleria COVEN COMMAND style!)
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            float halfH = h * 0.5f - 2f;
            float leftEdge = 4f;
            float rightBase = w - tipLen - 3f;

            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) - h * 0.5f);
                float v = (float)y / (h - 1);
                // Taper right end cleanly into a crisp chevron point!
                float rightEdge = rightBase + tipLen * Mathf.Clamp01(1f - dy / halfH);
                // Subtle inward left bevel notch
                float leftNotch = leftEdge + Mathf.Clamp01((dy - halfH * 0.65f) / (halfH * 0.35f)) * 6f;

                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f;
                    float dTopBot = dy - halfH;
                    float dLeft = leftNotch - fx;
                    float dRight = (fx - rightEdge) * 0.72f;
                    float d = Mathf.Max(dTopBot, Mathf.Max(dLeft, dRight));

                    float outer = SmoothCoverage(d);
                    if (outer <= 0.001f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }
                    float inner = SmoothCoverage(d + borderThickness);
                    float grad = Mathf.Lerp(0.84f, 0.98f, v);
                    float lum = Mathf.Lerp(1.0f, grad, inner);
                    // Crisp horizontal specular sheen near top edge
                    if (inner > 0.5f && v > 0.76f && v < 0.88f) lum = Mathf.Min(1f, lum + 0.06f);
                    px[y * w + x] = new Color(lum, lum, lum, outer);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildWaveMedallion(int size)
        {
            // Circular dark-core ornate medallion with double luminous ring & 4 compass notches (Refrain Reinforce emblem!)
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float half = size * 0.5f;
            float rOuter = half - 4f;

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float r = p.magnitude;
                    float disc = SmoothCoverage(r - rOuter);
                    if (disc <= 0.001f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }
                    float outerRing = SmoothCoverage(Mathf.Abs(r - (rOuter - 2.5f)) - 2.4f);
                    float innerRing = SmoothCoverage(Mathf.Abs(r - (rOuter - 9.5f)) - 1.2f) * 0.65f;
                    float ring = Mathf.Clamp01(Mathf.Max(outerRing, innerRing));

                    Color bg = Color.Lerp(new Color(0.06f, 0.08f, 0.13f, 0.96f), new Color(0.13f, 0.17f, 0.25f, 0.96f), v);
                    Color rim = new Color(1f, 1f, 1f, 1f);
                    Color c = Color.Lerp(bg, rim, ring);
                    c.a *= disc;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildBottomScrimGradient(int w, int h)
        {
            // Vertical dark gradient scrim for Galleria full-bleed portrait cards (transparent top -> rich dark bottom)
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0 = bottom, 1 = top
                float a = Mathf.Pow(1f - v, 1.35f) * 0.94f;
                Color c = new Color(0.055f, 0.072f, 0.115f, a);
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildRoleTab(int w, int h, float slope)
        {
            // Hanging Vanguard / Rearguard trapezoidal pill tab (tapers gently at bottom corners!)
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0 = bottom, 1 = top
                float inset = (1f - v) * slope + 2f;
                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f;
                    float dX = Mathf.Max(inset - fx, fx - (w - inset));
                    float dY = Mathf.Max(2f - (y + 0.5f), (y + 0.5f) - (h - 2f));
                    float d = Mathf.Max(dX, dY);
                    float outer = SmoothCoverage(d);
                    if (outer <= 0.001f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }
                    float inner = SmoothCoverage(d + 2.0f);
                    float shade = Mathf.Lerp(0.84f, 1.0f, v);
                    float lum = Mathf.Lerp(1.0f, shade, inner);
                    px[y * w + x] = new Color(lum, lum, lum, outer);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // =====================================================================
        // Refrain Minimap Action Bar & Pure Icon-Only Cartography SDF Icons
        // =====================================================================
        private static Texture2D BuildIconExpandCollapse(int s, bool expand)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float d = 999f;
                    if (expand)
                    {
                        // Outward diagonal arrows (top-right & bottom-left)
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(4f, 4f), new Vector2(18f, 18f)) - 2.8f);
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(18f, 18f), new Vector2(8f, 18f)) - 2.6f);
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(18f, 18f), new Vector2(18f, 8f)) - 2.6f);

                        d = Mathf.Min(d, SdfSegment(p, new Vector2(-4f, -4f), new Vector2(-18f, -18f)) - 2.8f);
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(-18f, -18f), new Vector2(-8f, -18f)) - 2.6f);
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(-18f, -18f), new Vector2(-18f, -8f)) - 2.6f);
                    }
                    else
                    {
                        // Inward diagonal collapse arrows pointing toward center
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(19f, 19f), new Vector2(5f, 5f)) - 2.8f);
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(5f, 5f), new Vector2(15f, 5f)) - 2.6f);
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(5f, 5f), new Vector2(5f, 15f)) - 2.6f);

                        d = Mathf.Min(d, SdfSegment(p, new Vector2(-19f, -19f), new Vector2(-5f, -5f)) - 2.8f);
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(-5f, -5f), new Vector2(-15f, -5f)) - 2.6f);
                        d = Mathf.Min(d, SdfSegment(p, new Vector2(-5f, -5f), new Vector2(-5f, -15f)) - 2.6f);
                    }
                    px[y * s + x] = new Color(1f, 1f, 1f, SmoothCoverage(d));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconFloorLayers(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    // Top filled isometric diamond floor + two stacked chevron lines underneath
                    Vector2 tp = p - new Vector2(0f, 9f);
                    float topDiamond = (Mathf.Abs(tp.x) / 19f + Mathf.Abs(tp.y) / 9.5f - 1f) * 11f;
                    float midL = SdfSegment(p, new Vector2(-17f, 0f), new Vector2(0f, -8.5f)) - 2.3f;
                    float midR = SdfSegment(p, new Vector2( 17f, 0f), new Vector2(0f, -8.5f)) - 2.3f;
                    float botL = SdfSegment(p, new Vector2(-17f, -9f), new Vector2(0f, -17.5f)) - 2.3f;
                    float botR = SdfSegment(p, new Vector2( 17f, -9f), new Vector2(0f, -17.5f)) - 2.3f;
                    float d = Mathf.Min(topDiamond, Mathf.Min(Mathf.Min(midL, midR), Mathf.Min(botL, botR)));
                    px[y * s + x] = new Color(1f, 1f, 1f, SmoothCoverage(d));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconEraser(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            const float c = 0.70710678f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    // Tilted rubber eraser block + clean sweep baseline
                    Vector2 rp = new Vector2((p.x + p.y) * c, (-p.x + p.y) * c);
                    float block = SdfRoundedBox(rp - new Vector2(2f, 2f), new Vector2(15f, 9.5f), 2.5f);
                    float body = SmoothCoverage(block);
                    // Hollow lower half to make classic dual-sleeve eraser silhouette unmistakable!
                    float lowerHollow = rp.x < 1f ? SmoothCoverage(block + 3.0f) : 0f;
                    float baseLine = SmoothCoverage(SdfSegment(p, new Vector2(-18f, -18f), new Vector2(19f, -18f)) - 2.2f);
                    float a = Mathf.Clamp01(Mathf.Max(body - lowerHollow * 0.85f, baseLine));
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconPinDoor(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float frame = SdfRoundedBox(p - new Vector2(0f, -1f), new Vector2(13.5f, 18.5f), 3.0f);
                    float outer = SmoothCoverage(frame);
                    float inner = SmoothCoverage(frame + 3.6f);
                    float knob = SmoothCoverage((p - new Vector2(6.2f, -2f)).magnitude - 2.8f);
                    float sill = SmoothCoverage(SdfSegment(p, new Vector2(-18f, -19.5f), new Vector2(18f, -19.5f)) - 2.2f);
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(outer - inner, knob), sill));
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconPinShortcut(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    // Bold right-pointing one-way arrow passing a vertical barrier bar!
                    float bar = SdfSegment(p, new Vector2(-15f, -15f), new Vector2(-15f, 15f)) - 2.8f;
                    float shaft = SdfSegment(p, new Vector2(-9f, 0f), new Vector2(16f, 0f)) - 3.2f;
                    float head1 = SdfSegment(p, new Vector2(17f, 0f), new Vector2(4f, 12f)) - 3.0f;
                    float head2 = SdfSegment(p, new Vector2(17f, 0f), new Vector2(4f, -12f)) - 3.0f;
                    float d = Mathf.Min(bar, Mathf.Min(shaft, Mathf.Min(head1, head2)));
                    px[y * s + x] = new Color(1f, 1f, 1f, SmoothCoverage(d));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconPinChest(int s, bool opened)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float body = SdfRoundedBox(p - new Vector2(0f, -6f), new Vector2(16.5f, 10.5f), 2.5f);
                    float a;
                    if (!opened)
                    {
                        float lid = SdfRoundedBox(p - new Vector2(0f, 9f), new Vector2(17.5f, 6.5f), 4.5f);
                        float seam = SmoothCoverage(Mathf.Abs(p.y - 3.5f) - 1.5f);
                        float clasp = SmoothCoverage(SdfRoundedBox(p - new Vector2(0f, 3.0f), new Vector2(4.2f, 4.8f), 1.2f));
                        a = Mathf.Clamp01(Mathf.Max(Mathf.Max(SmoothCoverage(body), SmoothCoverage(lid)) - seam * 0.85f, clasp));
                    }
                    else
                    {
                        // Hollow open chest base + tilted open lid above!
                        float bodyRing = SmoothCoverage(body) - SmoothCoverage(body + 3.4f);
                        float openLid = SmoothCoverage(SdfSegment(p, new Vector2(-16f, 8f), new Vector2(15f, 17f)) - 3.4f);
                        float sparkV = SmoothCoverage(SdfSegment(p, new Vector2(0f, 1f), new Vector2(0f, 9f)) - 1.6f);
                        float sparkH = SmoothCoverage(SdfSegment(p, new Vector2(-4f, 5f), new Vector2(4f, 5f)) - 1.6f);
                        a = Mathf.Clamp01(Mathf.Max(Mathf.Max(bodyRing, openLid), Mathf.Max(sparkV, sparkH)));
                    }
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconPinStairs(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    float d = 999f;
                    // 4 crisp stepped blocks climbing bottom-left to top-right
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2(-13.5f, -13.5f), new Vector2(5.5f, 4.5f), 1.0f));
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2( -4.5f,  -9.0f), new Vector2(5.5f, 9.0f), 1.0f));
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2(  4.5f,  -4.5f), new Vector2(5.5f, 13.5f), 1.0f));
                    d = Mathf.Min(d, SdfRoundedBox(p - new Vector2( 13.5f,   0.0f), new Vector2(5.5f, 18.0f), 1.0f));
                    px[y * s + x] = new Color(1f, 1f, 1f, SmoothCoverage(d));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconPinFoe(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    // Menacing horned Cosmic-Cat FOE emblem with angry slanted eyes!
                    float head = (p - new Vector2(0f, -3f)).magnitude - 15.5f;
                    float hornL = SdfSegment(p, new Vector2(-11f, 5f), new Vector2(-17f, 19f)) - Mathf.Lerp(5.2f, 1.4f, Mathf.Clamp01((p.y - 5f) / 14f));
                    float hornR = SdfSegment(p, new Vector2( 11f, 5f), new Vector2( 17f, 19f)) - Mathf.Lerp(5.2f, 1.4f, Mathf.Clamp01((p.y - 5f) / 14f));
                    float body = SmoothCoverage(Mathf.Min(head, Mathf.Min(hornL, hornR)));
                    float eyeL = SmoothCoverage(SdfSegment(p, new Vector2(-9f, 1f), new Vector2(-3f, -2.5f)) - 2.2f);
                    float eyeR = SmoothCoverage(SdfSegment(p, new Vector2( 9f, 1f), new Vector2( 3f, -2.5f)) - 2.2f);
                    float mouth = SmoothCoverage(SdfSegment(p, new Vector2(-6f, -10f), new Vector2(6f, -10f)) - 1.8f);
                    float a = Mathf.Clamp01(body - Mathf.Max(mouth, Mathf.Max(eyeL, eyeR)));
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconPinEvent(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    // Diamond badge border + bold '!' exclamation mark
                    float dia = (Mathf.Abs(p.x) + Mathf.Abs(p.y)) * 0.70710678f - 16.5f;
                    float ring = SmoothCoverage(dia) - SmoothCoverage(dia + 3.0f);
                    float bar = SmoothCoverage(SdfSegment(p, new Vector2(0f, 10f), new Vector2(0f, -2f)) - 3.0f);
                    float dot = SmoothCoverage((p - new Vector2(0f, -9.5f)).magnitude - 3.0f);
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(ring, Mathf.Max(bar, dot))));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconPinBeacon(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float h = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - h, y + 0.5f - h);
                    // Crisp 4-point celestial radio beacon star + halo ring
                    float ax = Mathf.Abs(p.x);
                    float ay = Mathf.Abs(p.y);
                    float starH = SdfSegment(new Vector2(ax, ay), new Vector2(0f, 0f), new Vector2(18f, 0f)) - Mathf.Lerp(5.5f, 0.8f, Mathf.Clamp01(ax / 18f));
                    float starV = SdfSegment(new Vector2(ax, ay), new Vector2(0f, 0f), new Vector2(0f, 18f)) - Mathf.Lerp(5.5f, 0.8f, Mathf.Clamp01(ay / 18f));
                    float ring = Mathf.Abs(p.magnitude - 13.5f) - 1.6f;
                    float a = Mathf.Clamp01(Mathf.Max(SmoothCoverage(Mathf.Min(starH, starV)), SmoothCoverage(ring) * 0.65f));
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
