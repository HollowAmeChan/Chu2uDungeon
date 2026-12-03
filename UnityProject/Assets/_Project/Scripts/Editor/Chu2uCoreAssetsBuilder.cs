using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Chu2uDungeon.Core;
using Chu2uDungeon.Presentation;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Generates the shared palette, materials, volume profile and character prefabs.
    /// </summary>
    public static class Chu2uCoreAssetsBuilder
    {
        private const string PaletteTexPath = "Assets/_Project/Art/Palettes/Palette_Master.png";
        private const string PaletteMatDir  = "Assets/_Project/Art/Palettes";
        private const string PrefabRootDir  = "Assets/_Project/Prefabs";
        internal const string VolumePath = "Assets/_Project/Data/VP_Dungeon_Global.asset";

        public static void BuildCoreAssets()
        {
            GeneratePaletteTexture();
            CreatePlaceholderPrefabs(CreateCoreMaterials());
            CreateGlobalVolumeProfile();
            AssetDatabase.SaveAssets();
        }

        public static void GeneratePaletteTexture()
        {
            int size = Chu2uPalette.GridCols * Chu2uPalette.CellPixels; // 128x128
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);

            // Fill background with cool neutral shadow so unmapped cells stay clean
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Chu2uPalette.ExploredFogGrey;

            void PaintCell(int rowFromTop, int colFromLeft, Color color)
            {
                int startX = colFromLeft * Chu2uPalette.CellPixels;
                int startY = (Chu2uPalette.GridRows - 1 - rowFromTop) * Chu2uPalette.CellPixels;
                for (int dy = 0; dy < Chu2uPalette.CellPixels; dy++)
                {
                    for (int dx = 0; dx < Chu2uPalette.CellPixels; dx++)
                    {
                        pixels[(startY + dy) * size + (startX + dx)] = color;
                    }
                }
            }

            // Row 0: Chu2u (羽啾)
            PaintCell(0, 0, Chu2uPalette.Chu2uHair);
            PaintCell(0, 1, Chu2uPalette.Chu2uHairShadow);
            PaintCell(0, 2, Chu2uPalette.Chu2uLime);
            PaintCell(0, 3, Chu2uPalette.Chu2uTechBlack);
            PaintCell(0, 4, Chu2uPalette.Chu2uStrapGreen);
            PaintCell(0, 5, Chu2uPalette.Chu2uSockOrange);
            PaintCell(0, 6, Chu2uPalette.Chu2uEyePurple);
            PaintCell(0, 7, Chu2uPalette.Chu2uEyeBlue);
            PaintCell(0, 8, Chu2uPalette.Chu2uSkin);
            PaintCell(0, 9, Chu2uPalette.Chu2uCollarPink);
            PaintCell(0, 10, Chu2uPalette.Chu2uWirePurple);
            PaintCell(0, 11, Chu2uPalette.Chu2uStarYellow);

            // Row 1: Cosmic Cats & Props
            PaintCell(1, 0, Chu2uPalette.CatGreen);
            PaintCell(1, 1, Chu2uPalette.CatGreenHi);
            PaintCell(1, 2, Chu2uPalette.CatBlue);
            PaintCell(1, 3, Chu2uPalette.CatBlueHi);
            PaintCell(1, 4, Chu2uPalette.CatPurple);
            PaintCell(1, 5, Chu2uPalette.CatRed);
            PaintCell(1, 6, Chu2uPalette.CatYellow);
            PaintCell(1, 7, Chu2uPalette.StickerWhite);
            PaintCell(1, 8, Chu2uPalette.PropMicPurple);
            PaintCell(1, 9, Chu2uPalette.PropGlowOrange);
            PaintCell(1, 10, Chu2uPalette.PropGlowYellow);
            PaintCell(1, 11, Chu2uPalette.PropSilver);

            // Row 2: Viridis & Chlorophyll
            PaintCell(2, 0, Chu2uPalette.ViridisHair);
            PaintCell(2, 1, Chu2uPalette.ViridisEye);
            PaintCell(2, 2, Chu2uPalette.ViridisEgg);
            PaintCell(2, 3, Chu2uPalette.ViridisBrown);
            PaintCell(2, 4, Chu2uPalette.ChickenBody);
            PaintCell(2, 5, Chu2uPalette.ChickenLeaf);
            PaintCell(2, 6, Chu2uPalette.ChickenBelly);
            PaintCell(2, 7, Chu2uPalette.ChickenEmoDark);

            // Row 3: Sumire & Pink Axolotl
            PaintCell(3, 0, Chu2uPalette.SumireHair);
            PaintCell(3, 1, Chu2uPalette.SumireDress);
            PaintCell(3, 2, Chu2uPalette.SumireLace);
            PaintCell(3, 3, Chu2uPalette.SumireVine);
            PaintCell(3, 4, Chu2uPalette.AxolotlPink);
            PaintCell(3, 5, Chu2uPalette.AxolotlGill);

            // Row 4: Dungeon 1F Bright Signal Atrium
            PaintCell(4, 0, Chu2uPalette.EnvFloorWarm);
            PaintCell(4, 1, Chu2uPalette.EnvFloorMint);
            PaintCell(4, 2, Chu2uPalette.EnvWallLight);
            PaintCell(4, 3, Chu2uPalette.EnvWallTrimBlue);
            PaintCell(4, 4, Chu2uPalette.EnvSignalGreen);
            PaintCell(4, 5, Chu2uPalette.EnvChestGold);
            PaintCell(4, 6, Chu2uPalette.EnvChestWood);
            PaintCell(4, 7, Chu2uPalette.EnvShortcutBlue);
            PaintCell(4, 8, Chu2uPalette.CoolShadowTint);
            PaintCell(4, 9, Chu2uPalette.ExploredFogGrey);

            tex.SetPixels(pixels);
            tex.Apply();

            string fullPath = Path.GetFullPath(PaletteTexPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(PaletteTexPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(PaletteTexPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        private struct MaterialSet
        {
            public Material PaletteToon;
            public Material FloorWarm;
            public Material FloorMint;
            public Material WallLight;
            public Material WallTrimBlue;
            public Material WallCapDark;
            public Material ChasmWater;
            public Material SignalGreenEmissive;
            public Material ChestGold;
            public Material ChestWood;
            public Material DoorBlue;
            public Material FogGrey;
            public Material FootShadow;
            public Material HairWhite;
            public Material TechBlack;
            public Material LimeAccent;
            public Material SockOrange;
            public Material Skin;
            public Material StarYellow;
            public Material EyeBluePurple;
            public Material CatGreen;
            public Material CatBlue;
            public Material CatPurple;
            public Material CatRed;
            public Material CatYellow;
            public Material CatGhostWave;
        }

        private static MaterialSet CreateCoreMaterials()
        {
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            Shader wallShader = Shader.Find("Chu2u/PixelToonWallLit") ?? toonShader;
            Shader jellyShader = Shader.Find("Chu2u/CosmicJelly");

            if (toonShader == null || jellyShader == null)
            {
                throw new System.Exception("Custom Chu2u URP shaders failed to compile or could not be found.");
            }

            Texture2D paletteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexPath);

            Material MakeToon(string name, Color color, Texture2D map = null, float fogGrey = 0f, Color? emission = null,
                              float patternType = 0f, float patternScale = 2f, float patternStrength = 0f, float outlineWidth = 0f)
            {
                string path = $"{PaletteMatDir}/{name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(toonShader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = toonShader;
                }
                mat.SetTexture("_BaseMap", map);
                mat.SetColor("_BaseColor", color);
                mat.SetColor("_ShadowTint", Chu2uPalette.CoolShadowTint);
                mat.SetFloat("_ShadowThreshold", 0.08f);
                mat.SetFloat("_ShadowFeather", 0.025f);
                mat.SetFloat("_AmbientStrength", 0.34f);
                mat.SetFloat("_PatternType", patternType);
                mat.SetFloat("_PatternScale", patternScale);
                mat.SetFloat("_PatternStrength", patternStrength);
                mat.SetFloat("_OutlineWidth", outlineWidth);
                mat.SetColor("_OutlineColor", Chu2uPalette.Chu2uTechBlack);
                mat.SetFloat("_Visibility", 1f - fogGrey);
                mat.SetFloat("_UnseenBrightness", 0.36f);
                mat.SetFloat("_UnseenDesaturate", 0.58f);
                mat.SetColor("_UnseenTint", new Color(0.56f, 0.65f, 0.86f, 1f));
                mat.SetColor("_EmissionColor", emission ?? Color.black);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            Material MakeJelly(string name, Color primary, Color highlight, float ghost = 0f)
            {
                string path = $"{PaletteMatDir}/{name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(jellyShader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = jellyShader;
                }
                mat.SetColor("_BaseColor", primary);
                mat.SetColor("_CoreColor", highlight);
                mat.SetColor("_RimColor", Chu2uPalette.StickerWhite);
                mat.SetFloat("_Alpha", 0.86f);
                mat.SetFloat("_GhostAmount", ghost);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            return new MaterialSet
            {
                PaletteToon         = MakeToon("M_Chu2u_PaletteMaster", Color.white, paletteTex),
                FloorWarm           = MakeToon("M_Env_FloorWarm", Chu2uPalette.EnvFloorWarm, null, 0f, null, 1f, 2.0f, 0.13f, 0f),
                FloorMint           = MakeToon("M_Env_FloorMint", Chu2uPalette.EnvFloorMint, null, 0f, null, 1f, 2.0f, 0.13f, 0f),
                WallLight           = MakeWall("M_Env_WallLight", Chu2uPalette.EnvWallLight, 2f, 2.5f, 0.12f),
                WallTrimBlue        = MakeWall("M_Env_WallTrimBlue", Chu2uPalette.EnvWallTrimBlue),
                WallCapDark         = MakeWall("M_Env_WallCapDark", Chu2uPalette.UiPanelDark),
                ChasmWater          = MakeToon("M_Env_ChasmWater", Chu2uPalette.CatBlue, null, 0f, Chu2uPalette.CatBlue * 0.25f, 1f, 3.0f, 0.15f, 0f),
                SignalGreenEmissive = MakeWall("M_Env_SignalGreen", Chu2uPalette.EnvSignalGreen),
                ChestGold           = MakeToon("M_Prop_ChestGold", Chu2uPalette.EnvChestGold, null, 0f, Chu2uPalette.EnvChestGold * 0.2f, 0f, 2f, 0f, 0.022f),
                ChestWood           = MakeToon("M_Prop_ChestWood", Chu2uPalette.EnvChestWood, null, 0f, null, 0f, 2f, 0f, 0.022f),
                DoorBlue            = MakeWall("M_Prop_DoorBlue", Chu2uPalette.EnvShortcutBlue),
                FogGrey             = MakeToon("M_Env_ExploredFogGrey", Chu2uPalette.ExploredFogGrey, null, 1f),
                FootShadow          = MakeToon("M_Chu2u_FootShadow", Chu2uPalette.UiPanelDark),
                HairWhite           = MakeToon("M_Chu2u_HairWhite", Chu2uPalette.Chu2uHair, null, 0f, null, 0f, 2f, 0f, 0.032f),
                TechBlack           = MakeToon("M_Chu2u_TechBlack", Chu2uPalette.Chu2uTechBlack, null, 0f, null, 0f, 2f, 0f, 0.022f),
                LimeAccent          = MakeToon("M_Chu2u_LimeAccent", Chu2uPalette.Chu2uLime, null, 0f, Chu2uPalette.Chu2uLime * 0.25f, 0f, 2f, 0f, 0.024f),
                SockOrange          = MakeToon("M_Chu2u_SockOrange", Chu2uPalette.Chu2uSockOrange, null, 0f, null, 0f, 2f, 0f, 0.022f),
                Skin                = MakeToon("M_Chu2u_Skin", Chu2uPalette.Chu2uSkin, null, 0f, null, 0f, 2f, 0f, 0.025f),
                StarYellow          = MakeToon("M_Chu2u_StarYellow", Chu2uPalette.Chu2uStarYellow, null, 0f, Chu2uPalette.Chu2uStarYellow * 0.55f, 0f, 2f, 0f, 0.02f),
                EyeBluePurple       = MakeToon("M_Chu2u_EyeGrad", Chu2uPalette.Chu2uEyePurple),
                CatGreen            = MakeJelly("M_CosmicCat_Green", Chu2uPalette.CatGreen, Chu2uPalette.CatGreenHi, 0f),
                CatBlue             = MakeJelly("M_CosmicCat_Blue", Chu2uPalette.CatBlue, Chu2uPalette.CatBlueHi, 0f),
                CatPurple           = MakeJelly("M_CosmicCat_Purple", Chu2uPalette.CatPurple, Color.Lerp(Chu2uPalette.CatPurple, Color.white, 0.55f), 0f),
                CatRed              = MakeJelly("M_CosmicCat_Red", Chu2uPalette.CatRed, Color.Lerp(Chu2uPalette.CatRed, Color.white, 0.55f), 0f),
                CatYellow           = MakeJelly("M_CosmicCat_Yellow", Chu2uPalette.CatYellow, Color.Lerp(Chu2uPalette.CatYellow, Color.white, 0.55f), 0f),
                CatGhostWave        = MakeJelly("M_CosmicCat_GhostWave", Chu2uPalette.CatBlue, Chu2uPalette.StickerWhite, 0.92f),
            };

            Material MakeWall(string name, Color color, float patternType = 0f, float patternScale = 2f, float patternStrength = 0f)
            {
                var material = MakeToon(name, color, null, 0f, null, patternType, patternScale, patternStrength, 0f);
                if (material != null && wallShader != null) material.shader = wallShader;
                if (material != null) material.SetFloat("_EnableSphereDither", 1f);
                return material;
            }
        }

        private static VolumeProfile CreateGlobalVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }

            T EnsureOverride<T>() where T : VolumeComponent
            {
                if (!profile.TryGet<T>(out var comp))
                {
                    comp = profile.Add<T>(true);
                }
                if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(comp)))
                {
                    comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                    AssetDatabase.AddObjectToAsset(comp, profile);
                }
                return comp;
            }

            var tone = EnsureOverride<Tonemapping>();
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.Neutral;

            var bloom = EnsureOverride<Bloom>();
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.32f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.62f;

            var vig = EnsureOverride<Vignette>();
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.18f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.35f;

            var ca = EnsureOverride<ColorAdjustments>();
            ca.saturation.overrideState = true;
            ca.saturation.value = 12f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 10f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void CreatePlaceholderPrefabs(MaterialSet mats)
        {
            void SavePrefab(GameObject root, string relativePath)
            {
                string fullPath = $"{PrefabRootDir}/{relativePath}";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(fullPath)));
                try
                {
                    PrefabUtility.SaveAsPrefabAsset(root, fullPath);
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }

            // 1. PF_Unit_Chu2u — Cute ~1.8-head Big-Head Chibi proportions (inspired by Rdytgy videos) with crisp ink outline!
            var chu2uRoot = new GameObject("PF_Unit_Chu2u");
            // Grounded oval drop-shadow disc under feet (doesn't bounce with Visuals)
            AddPart(chu2uRoot.transform, "FootDropShadow", PrimitiveType.Cylinder, new Vector3(0f, 0.012f, 0f), new Vector3(0.68f, 0.008f, 0.58f), Vector3.zero, mats.FootShadow);

            var chu2uVisuals = new GameObject("Visuals");
            chu2uVisuals.transform.SetParent(chu2uRoot.transform, false);

            // Compact chibi orange-sock legs
            AddPart(chu2uVisuals.transform, "Leg_L", PrimitiveType.Capsule, new Vector3(-0.12f, 0.16f, 0f), new Vector3(0.14f, 0.16f, 0.14f), Vector3.zero, mats.SockOrange);
            AddPart(chu2uVisuals.transform, "Leg_R", PrimitiveType.Capsule, new Vector3(0.12f, 0.16f, 0f), new Vector3(0.14f, 0.16f, 0.14f), Vector3.zero, mats.SockOrange);
            // Compact oversized white techwear coat + black/lime hem + collar ring
            AddPart(chu2uVisuals.transform, "JacketTorso", PrimitiveType.Cylinder, new Vector3(0f, 0.44f, 0f), new Vector3(0.54f, 0.21f, 0.42f), Vector3.zero, mats.HairWhite);
            AddPart(chu2uVisuals.transform, "JacketHemBlack", PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.58f, 0.06f, 0.45f), Vector3.zero, mats.TechBlack);
            AddPart(chu2uVisuals.transform, "JacketHemLime", PrimitiveType.Cylinder, new Vector3(0f, 0.23f, 0f), new Vector3(0.60f, 0.022f, 0.46f), Vector3.zero, mats.LimeAccent);
            AddPart(chu2uVisuals.transform, "CollarRing", PrimitiveType.Cylinder, new Vector3(0f, 0.64f, 0f), new Vector3(0.56f, 0.055f, 0.44f), Vector3.zero, mats.TechBlack);
            AddPart(chu2uVisuals.transform, "CollarLine", PrimitiveType.Cylinder, new Vector3(0f, 0.65f, 0f), new Vector3(0.58f, 0.016f, 0.46f), Vector3.zero, mats.SignalGreenEmissive);
            // Wide flared cute chibi sleeves + green cuff straps
            AddPart(chu2uVisuals.transform, "Sleeve_L", PrimitiveType.Cube, new Vector3(-0.38f, 0.45f, 0f), new Vector3(0.24f, 0.34f, 0.24f), new Vector3(0f, 0f, -22f), mats.HairWhite);
            AddPart(chu2uVisuals.transform, "SleeveStrap_L", PrimitiveType.Cube, new Vector3(-0.43f, 0.35f, 0f), new Vector3(0.26f, 0.055f, 0.26f), new Vector3(0f, 0f, -22f), mats.SignalGreenEmissive);
            AddPart(chu2uVisuals.transform, "Sleeve_R", PrimitiveType.Cube, new Vector3(0.38f, 0.45f, 0f), new Vector3(0.24f, 0.34f, 0.24f), new Vector3(0f, 0f, 22f), mats.HairWhite);
            AddPart(chu2uVisuals.transform, "SleeveStrap_R", PrimitiveType.Cube, new Vector3(0.43f, 0.35f, 0f), new Vector3(0.26f, 0.055f, 0.26f), new Vector3(0f, 0f, 22f), mats.SignalGreenEmissive);

            // BIG EXPRESSIVE CHIBI HEAD (~55% of total height, instantly adorable from top-down!)
            AddPart(chu2uVisuals.transform, "HeadFace", PrimitiveType.Sphere, new Vector3(0f, 0.99f, 0.03f), new Vector3(0.68f, 0.62f, 0.62f), Vector3.zero, mats.Skin);
            AddPart(chu2uVisuals.transform, "HairCrown", PrimitiveType.Sphere, new Vector3(0f, 1.07f, -0.02f), new Vector3(0.76f, 0.64f, 0.72f), Vector3.zero, mats.HairWhite);
            // Side bangs framing the big chibi face
            AddPart(chu2uVisuals.transform, "Bang_L", PrimitiveType.Cube, new Vector3(-0.30f, 0.96f, 0.22f), new Vector3(0.16f, 0.34f, 0.16f), new Vector3(0f, 12f, 8f), mats.HairWhite);
            AddPart(chu2uVisuals.transform, "Bang_R", PrimitiveType.Cube, new Vector3( 0.30f, 0.96f, 0.22f), new Vector3(0.16f, 0.34f, 0.16f), new Vector3(0f, -12f, -8f), mats.HairWhite);
            // Big vibrant purple-blue eyes + cute glasses rim accents
            AddPart(chu2uVisuals.transform, "Eye_L", PrimitiveType.Cube, new Vector3(-0.14f, 0.95f, 0.32f), new Vector3(0.12f, 0.12f, 0.04f), Vector3.zero, mats.EyeBluePurple);
            AddPart(chu2uVisuals.transform, "Eye_R", PrimitiveType.Cube, new Vector3( 0.14f, 0.95f, 0.32f), new Vector3(0.12f, 0.12f, 0.04f), Vector3.zero, mats.EyeBluePurple);
            AddPart(chu2uVisuals.transform, "GlassesBridge", PrimitiveType.Cube, new Vector3(0f, 0.99f, 0.34f), new Vector3(0.46f, 0.035f, 0.03f), Vector3.zero, mats.TechBlack);
            // Twin silver tails with lime-green tips & green/blue mini cosmic cat hair ties!
            AddPart(chu2uVisuals.transform, "HairTie_Green", PrimitiveType.Sphere, new Vector3(-0.32f, 0.92f, -0.26f), new Vector3(0.18f, 0.16f, 0.16f), Vector3.zero, mats.CatGreen);
            AddPart(chu2uVisuals.transform, "HairTie_Blue",  PrimitiveType.Sphere, new Vector3( 0.32f, 0.92f, -0.26f), new Vector3(0.18f, 0.16f, 0.16f), Vector3.zero, mats.CatBlue);
            AddPart(chu2uVisuals.transform, "TwinTail_L", PrimitiveType.Capsule, new Vector3(-0.30f, 0.62f, -0.34f), new Vector3(0.15f, 0.32f, 0.14f), new Vector3(16f, 0f, -12f), mats.HairWhite);
            AddPart(chu2uVisuals.transform, "TwinTailTip_L", PrimitiveType.Cube, new Vector3(-0.36f, 0.32f, -0.42f), new Vector3(0.16f, 0.11f, 0.14f), new Vector3(16f, 0f, -12f), mats.LimeAccent);
            AddPart(chu2uVisuals.transform, "TwinTail_R", PrimitiveType.Capsule, new Vector3( 0.30f, 0.62f, -0.34f), new Vector3(0.15f, 0.32f, 0.14f), new Vector3(16f, 0f, 12f), mats.HairWhite);
            AddPart(chu2uVisuals.transform, "TwinTailTip_R", PrimitiveType.Cube, new Vector3( 0.36f, 0.32f, -0.42f), new Vector3(0.16f, 0.11f, 0.14f), new Vector3(16f, 0f, 12f), mats.LimeAccent);
            // Asymmetric antennas (left yellow star + right lime beacon) + plug tail!
            AddPart(chu2uVisuals.transform, "Antenna_L", PrimitiveType.Cylinder, new Vector3(-0.20f, 1.46f, 0f), new Vector3(0.035f, 0.15f, 0.035f), new Vector3(0f, 0f, 34f), mats.LimeAccent);
            AddPart(chu2uVisuals.transform, "AntennaStar_L", PrimitiveType.Cube, new Vector3(-0.32f, 1.59f, 0f), new Vector3(0.14f, 0.14f, 0.14f), new Vector3(0f, 0f, 45f), mats.StarYellow);
            AddPart(chu2uVisuals.transform, "Antenna_R", PrimitiveType.Cylinder, new Vector3(0.20f, 1.47f, 0f), new Vector3(0.035f, 0.16f, 0.035f), new Vector3(0f, 0f, -30f), mats.SignalGreenEmissive);
            AddPart(chu2uVisuals.transform, "PlugTail", PrimitiveType.Cube, new Vector3(0.22f, 0.22f, -0.44f), new Vector3(0.10f, 0.12f, 0.08f), new Vector3(25f, 15f, -20f), mats.LimeAccent);

            var chu2uMotion = chu2uRoot.AddComponent<ProceduralBounceMotion>();
            chu2uMotion.Configure(chu2uVisuals.transform, 2.4f, 0.03f, 0.02f, 2.0f, 0f);
            SavePrefab(chu2uRoot, "Characters/PF_Unit_Chu2u.prefab");

            // 2. Cosmic Cat Prefabs (5 colors + Ghost Wave preview — shared by allies & enemies via scale!)
            void MakeCatPrefab(string name, Material jellyMat, float phase)
            {
                var root = new GameObject(name);
                var vis = new GameObject("Visuals");
                vis.transform.SetParent(root.transform, false);

                // Plump UFO-jellyfish dome + flared wavy rim + cat ears + big translucent eyes
                AddPart(vis.transform, "Dome", PrimitiveType.Sphere, new Vector3(0f, 0.27f, 0f), new Vector3(0.46f, 0.38f, 0.44f), Vector3.zero, jellyMat);
                AddPart(vis.transform, "UfoSkirt", PrimitiveType.Cylinder, new Vector3(0f, 0.13f, 0f), new Vector3(0.54f, 0.055f, 0.52f), Vector3.zero, jellyMat);
                AddPart(vis.transform, "Ear_L", PrimitiveType.Cube, new Vector3(-0.14f, 0.44f, 0f), new Vector3(0.11f, 0.12f, 0.10f), new Vector3(0f, 0f, 22f), jellyMat);
                AddPart(vis.transform, "Ear_R", PrimitiveType.Cube, new Vector3(0.14f, 0.44f, 0f), new Vector3(0.11f, 0.12f, 0.10f), new Vector3(0f, 0f, -22f), jellyMat);
                AddPart(vis.transform, "Eye_L", PrimitiveType.Sphere, new Vector3(-0.12f, 0.27f, 0.18f), new Vector3(0.12f, 0.09f, 0.05f), new Vector3(0f, -18f, -12f), mats.HairWhite);
                AddPart(vis.transform, "Eye_R", PrimitiveType.Sphere, new Vector3(0.12f, 0.27f, 0.18f), new Vector3(0.12f, 0.09f, 0.05f), new Vector3(0f, 18f, 12f), mats.HairWhite);

                var motion = root.AddComponent<ProceduralBounceMotion>();
                motion.Configure(vis.transform, 3.0f, 0.08f, 0.06f, 4.5f, phase);
                SavePrefab(root, $"Companions/{name}.prefab");
            }

            MakeCatPrefab("PF_Mascot_CosmicCat_Green", mats.CatGreen, 0.0f);
            MakeCatPrefab("PF_Mascot_CosmicCat_Blue", mats.CatBlue, 0.9f);
            MakeCatPrefab("PF_Mascot_CosmicCat_Purple", mats.CatPurple, 1.8f);
            MakeCatPrefab("PF_Mascot_CosmicCat_Red", mats.CatRed, 2.7f);
            MakeCatPrefab("PF_Mascot_CosmicCat_Yellow", mats.CatYellow, 3.6f);
            MakeCatPrefab("PF_Mascot_CosmicCat_GhostWave", mats.CatGhostWave, 4.5f);
        }

        private static GameObject AddPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }
    }
}
