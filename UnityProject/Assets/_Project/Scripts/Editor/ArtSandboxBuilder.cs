using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Chu2uDungeon.Core;
using Chu2uDungeon.Presentation;
using Chu2uDungeon.Rendering;
using Chu2uDungeon.UI;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Generates Palette_Master.png, core stock-URP materials, Volume profile, modular Root->Visuals
    /// placeholder prefabs, and the ArtSandbox.unity pixel-canvas verification scene.
    /// </summary>
    public static class ArtSandboxBuilder
    {
        private const string PaletteTexPath = "Assets/_Project/Art/Palettes/Palette_Master.png";
        private const string PaletteMatDir  = "Assets/_Project/Art/Palettes";
        private const string PrefabRootDir  = "Assets/_Project/Prefabs";
        private const string ScenePath      = "Assets/_Project/Scenes/ArtSandbox.unity";
        private const string VolumePath     = "Assets/_Project/Data/VP_ArtSandbox_Global.asset";

        [MenuItem("Chu2uDungeon/M0/Rebuild Palette & ArtSandbox")]
        public static void BuildAll()
        {
            GeneratePaletteTexture();
            var mats = CreateCoreMaterials();
            var volumeProfile = CreateGlobalVolumeProfile();
            var prefabs = CreatePlaceholderPrefabs(mats);
            BuildArtSandboxScene(mats, volumeProfile, prefabs);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArtSandboxBuilder] Palette_Master, materials, prefabs, and ArtSandbox.unity built successfully.");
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
            public Material SkyGradient;
        }

        private static MaterialSet CreateCoreMaterials()
        {
            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            Shader jellyShader = Shader.Find("Chu2u/CosmicJelly");
            Shader skyShader = Shader.Find("Chu2u/GradientSky");

            if (toonShader == null || jellyShader == null || skyShader == null)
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

            Material MakeSky()
            {
                string path = $"{PaletteMatDir}/M_Chu2u_SkyGradient.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(skyShader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = skyShader;
                }
                mat.SetColor("_TopColor", Chu2uPalette.SkyTop);
                mat.SetColor("_HorizonColor", Chu2uPalette.SkyHorizon);
                mat.SetColor("_BottomColor", Chu2uPalette.SkyGround);
                mat.SetFloat("_Exponent", 1.25f);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            return new MaterialSet
            {
                PaletteToon         = MakeToon("M_Chu2u_PaletteMaster", Color.white, paletteTex),
                FloorWarm           = MakeToon("M_Env_FloorWarm", Chu2uPalette.EnvFloorWarm, null, 0f, null, 1f, 2.0f, 0.13f, 0f),
                FloorMint           = MakeToon("M_Env_FloorMint", Chu2uPalette.EnvFloorMint, null, 0f, null, 1f, 2.0f, 0.13f, 0f),
                WallLight           = MakeToon("M_Env_WallLight", Chu2uPalette.EnvWallLight, null, 0f, null, 2f, 2.5f, 0.12f, 0f),
                WallTrimBlue        = MakeToon("M_Env_WallTrimBlue", Chu2uPalette.EnvWallTrimBlue),
                WallCapDark         = MakeToon("M_Env_WallCapDark", Chu2uPalette.UiPanelDark),
                ChasmWater          = MakeToon("M_Env_ChasmWater", Chu2uPalette.CatBlue, null, 0f, Chu2uPalette.CatBlue * 0.25f, 1f, 3.0f, 0.15f, 0f),
                SignalGreenEmissive = MakeToon("M_Env_SignalGreen", Chu2uPalette.EnvSignalGreen, null, 0f, Chu2uPalette.EnvSignalGreen * 0.6f),
                ChestGold           = MakeToon("M_Prop_ChestGold", Chu2uPalette.EnvChestGold, null, 0f, Chu2uPalette.EnvChestGold * 0.2f, 0f, 2f, 0f, 0.022f),
                ChestWood           = MakeToon("M_Prop_ChestWood", Chu2uPalette.EnvChestWood, null, 0f, null, 0f, 2f, 0f, 0.022f),
                DoorBlue            = MakeToon("M_Prop_DoorBlue", Chu2uPalette.EnvShortcutBlue, null, 0f, Chu2uPalette.EnvShortcutBlue * 0.2f, 0f, 2f, 0f, 0.022f),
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
                SkyGradient         = MakeSky()
            };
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

        private struct PrefabSet
        {
            public GameObject Chu2u;
            public GameObject CatGreen;
            public GameObject CatBlue;
            public GameObject CatPurple;
            public GameObject CatRed;
            public GameObject CatYellow;
            public GameObject CatGhost;
        }

        private static PrefabSet CreatePlaceholderPrefabs(MaterialSet mats)
        {
            GameObject SavePrefab(GameObject root, string relativePath)
            {
                string fullPath = $"{PrefabRootDir}/{relativePath}";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(fullPath)));
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, fullPath);
                Object.DestroyImmediate(root);
                return saved;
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
            var chu2uPrefab = SavePrefab(chu2uRoot, "Characters/PF_Unit_Chu2u.prefab");

            // 2. Cosmic Cat Prefabs (5 colors + Ghost Wave preview — shared by allies & enemies via scale!)
            GameObject MakeCatPrefab(string name, Material jellyMat, float phase)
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
                return SavePrefab(root, $"Companions/{name}.prefab");
            }

            return new PrefabSet
            {
                Chu2u     = chu2uPrefab,
                CatGreen  = MakeCatPrefab("PF_Mascot_CosmicCat_Green",  mats.CatGreen, 0.0f),
                CatBlue   = MakeCatPrefab("PF_Mascot_CosmicCat_Blue",   mats.CatBlue,  0.9f),
                CatPurple = MakeCatPrefab("PF_Mascot_CosmicCat_Purple", mats.CatPurple,1.8f),
                CatRed    = MakeCatPrefab("PF_Mascot_CosmicCat_Red",    mats.CatRed,   2.7f),
                CatYellow = MakeCatPrefab("PF_Mascot_CosmicCat_Yellow", mats.CatYellow,3.6f),
                CatGhost  = MakeCatPrefab("PF_Mascot_CosmicCat_GhostWave", mats.CatGhostWave, 4.5f),
            };
        }

        private static void BuildArtSandboxScene(MaterialSet mats, VolumeProfile volumeProfile, PrefabSet prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Skybox & Gradient Ambient Lighting (per craft-game-floors/scene-lighting.md)
            RenderSettings.skybox = mats.SkyGradient;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Chu2uPalette.AmbientSky;
            RenderSettings.ambientEquatorColor = Chu2uPalette.AmbientEquator;
            RenderSettings.ambientGroundColor = Chu2uPalette.AmbientGround;
            RenderSettings.fog = false;

            // Main Warm Key Light + Shadow Snapper
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Chu2uPalette.SunWarmLight;
            sun.intensity = 1.18f;
            var snapper = sunGo.AddComponent<DirectionalShadowSnapper>();
            snapper.ApplyStableShadowSettings();

            // Global Volume (URP Post-Processing)
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            // 1. Modular 2m x 2m Dungeon Grid Floor + Subfloor Grout + Bright Atrium Walls (South kept open!)
            var envRoot = new GameObject("Environment_2mGrid");
            const float cellSize = 2f;
            CreateScenePrimitive("GridMortarBase", PrimitiveType.Cube,
                new Vector3(0f, -0.26f, 0f),
                new Vector3(7 * cellSize + 0.1f, 0.12f, 5 * cellSize + 0.1f),
                Vector3.zero, mats.TechBlack, envRoot.transform);
            for (int gx = -3; gx <= 3; gx++)
            {
                for (int gz = -2; gz <= 2; gz++)
                {
                    bool isFogDemo = gx == 3; // Rightmost column demonstrates explored-out-of-FOV neutral grey!
                    Material floorMat = isFogDemo
                        ? mats.FogGrey
                        : (((gx + gz) & 1) == 0 ? mats.FloorWarm : mats.FloorMint);

                    CreateScenePrimitive($"Floor_{gx}_{gz}", PrimitiveType.Cube,
                        new Vector3(gx * cellSize, -0.1f, gz * cellSize),
                        new Vector3(cellSize - 0.08f, 0.2f, cellSize - 0.08f),
                        Vector3.zero, floorMat, envRoot.transform);
                }

                // North Walls (z = +2.5 cell edge) with blue trim + glowing green signal strip
                bool fogWall = gx == 3;
                CreateScenePrimitive($"NorthWall_{gx}", PrimitiveType.Cube,
                    new Vector3(gx * cellSize, 1.0f, 2 * cellSize + 1.0f),
                    new Vector3(cellSize, 2.0f, 0.3f), Vector3.zero,
                    fogWall ? mats.FogGrey : mats.WallLight, envRoot.transform);
                if (!fogWall)
                {
                    CreateScenePrimitive($"NorthWallTrim_{gx}", PrimitiveType.Cube,
                        new Vector3(gx * cellSize, 1.92f, 2 * cellSize + 0.94f),
                        new Vector3(cellSize, 0.16f, 0.34f), Vector3.zero,
                        mats.WallTrimBlue, envRoot.transform);
                    CreateScenePrimitive($"NorthSignalLine_{gx}", PrimitiveType.Cube,
                        new Vector3(gx * cellSize, 0.45f, 2 * cellSize + 0.84f),
                        new Vector3(cellSize - 0.1f, 0.08f, 0.05f), Vector3.zero,
                        mats.SignalGreenEmissive, envRoot.transform);
                }
            }

            // 2. Character & Shared-Variant Scale Showcase (Allies small, Enemies 1.9x large, Ghost Wave behind!)
            var showcaseRoot = new GameObject("ArtShowcase_Chu2u_And_Cats");
            SpawnAt(prefabs.Chu2u, new Vector3(0f, 0f, 0f), Vector3.zero, Vector3.one, showcaseRoot.transform);

            // 5-Color Ally Cosmic Cats (small & agile)
            SpawnAt(prefabs.CatGreen,  new Vector3(-2.4f, 0.05f, -1.2f), new Vector3(0f, 18f, 0f), Vector3.one, showcaseRoot.transform);
            SpawnAt(prefabs.CatBlue,   new Vector3(-1.2f, 0.05f, -1.5f), new Vector3(0f, 8f, 0f),  Vector3.one, showcaseRoot.transform);
            SpawnAt(prefabs.CatPurple, new Vector3( 1.2f, 0.05f, -1.5f), new Vector3(0f, -8f, 0f), Vector3.one, showcaseRoot.transform);
            SpawnAt(prefabs.CatRed,    new Vector3( 2.4f, 0.05f, -1.2f), new Vector3(0f, -18f, 0f),Vector3.one, showcaseRoot.transform);
            SpawnAt(prefabs.CatYellow, new Vector3( 0.0f, 0.05f, -1.8f), Vector3.zero,             Vector3.one, showcaseRoot.transform);

            // Enemy Scale Demo (same Cosmic Cat variants scaled 1.9x for DRPG looming oppression!)
            var bigEnemyGreen = SpawnAt(prefabs.CatGreen, new Vector3(-2.0f, 0.05f, 2.0f), new Vector3(0f, 165f, 0f), Vector3.one * 1.9f, showcaseRoot.transform);
            bigEnemyGreen.name = "EnemyDemo_LargeCosmicCat_Green_1.9x";
            var bigEnemyRed = SpawnAt(prefabs.CatRed, new Vector3(2.0f, 0.05f, 2.0f), new Vector3(0f, 195f, 0f), Vector3.one * 1.9f, showcaseRoot.transform);
            bigEnemyRed.name = "EnemyDemo_LargeCosmicCat_Red_1.9x";

            // Next-Wave Ghost Preview Demo standing behind the active enemies!
            var ghostWave = SpawnAt(prefabs.CatGhost, new Vector3(0f, 0.08f, 3.2f), new Vector3(0f, 180f, 0f), Vector3.one * 2.1f, showcaseRoot.transform);
            ghostWave.name = "NextWaveDemo_GhostCosmicCat_2.1x";

            // 3. Display Camera + High-Res uGUI Canvas + Fixed-Origin Pixel World Camera
            var presentCamGo = new GameObject("ScreenPresentCamera");
            presentCamGo.tag = "Untagged";
            var presentCam = presentCamGo.AddComponent<Camera>();
            presentCam.clearFlags = CameraClearFlags.SolidColor;
            presentCam.backgroundColor = Chu2uPalette.UiPanelDark;
            presentCam.cullingMask = 0; // Renders nothing; prevents "No cameras rendering" and clears backdrop
            presentCam.depth = 0;
            var presentUrp = presentCam.GetUniversalAdditionalCameraData();
            if (presentUrp != null) presentUrp.renderPostProcessing = false;

            var canvasGo = new GameObject("HighRes_UI_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Fullscreen pixel canvas display RawImage
            var pixelViewGo = new GameObject("PixelWorldDisplay");
            pixelViewGo.transform.SetParent(canvasGo.transform, false);
            var pixelViewRect = pixelViewGo.AddComponent<RectTransform>();
            pixelViewRect.anchorMin = Vector2.zero;
            pixelViewRect.anchorMax = Vector2.one;
            pixelViewRect.offsetMin = Vector2.zero;
            pixelViewRect.offsetMax = Vector2.zero;
            var rawImg = pixelViewGo.AddComponent<RawImage>();
            rawImg.color = Color.white;

            // Crisp High-Res HUD Top Bar (proves UI stays native HD while 3D world is 480x270 pixel art)
            var hudBarGo = new GameObject("TopHudBar");
            hudBarGo.transform.SetParent(canvasGo.transform, false);
            var hudBarRect = hudBarGo.AddComponent<RectTransform>();
            hudBarRect.anchorMin = new Vector2(0f, 1f);
            hudBarRect.anchorMax = new Vector2(1f, 1f);
            hudBarRect.pivot = new Vector2(0.5f, 1f);
            hudBarRect.sizeDelta = new Vector2(0f, 78f);
            var hudBg = hudBarGo.AddComponent<Image>();
            hudBg.color = new Color(Chu2uPalette.UiPanelDark.r, Chu2uPalette.UiPanelDark.g, Chu2uPalette.UiPanelDark.b, 0.86f);

            var hudTextGo = new GameObject("StatusLabel");
            hudTextGo.transform.SetParent(hudBarGo.transform, false);
            var hudTextRect = hudTextGo.AddComponent<RectTransform>();
            hudTextRect.anchorMin = Vector2.zero;
            hudTextRect.anchorMax = Vector2.one;
            hudTextRect.offsetMin = new Vector2(20f, 8f);
            hudTextRect.offsetMax = new Vector2(-20f, -8f);
            var hudText = hudTextGo.AddComponent<Text>();
            hudText.font = DungeonFloor01Builder.LoadBundledUiFont();
            hudText.fontSize = 22;
            hudText.color = Chu2uPalette.UiTextLight;
            hudText.alignment = TextAnchor.MiddleLeft;

            // Camera Target Anchor (panned with WASD in PlayMode)
            var camTargetGo = new GameObject("CameraFollowAnchor");
            camTargetGo.transform.position = new Vector3(0f, 0.5f, 0.3f);

            var pixelCamGo = new GameObject("Main Camera (FixedOriginPixel)");
            pixelCamGo.tag = "MainCamera";
            var cam = pixelCamGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.depth = -1;
            var pixelCam = pixelCamGo.AddComponent<FixedOriginPixelCamera>();
            pixelCam.Configure(camTargetGo.transform, rawImg, FixedOriginPixelCamera.ResolutionPreset.Refined480x270, 4.6f);

            var mover = camTargetGo.AddComponent<ArtSandboxCameraMover>();
            mover.Configure(pixelCam);

            var hud = canvasGo.AddComponent<ArtSandboxHud>();
            hud.Configure(pixelCam, hudText);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ScenePath)));
            EditorSceneManager.SaveScene(scene, ScenePath);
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

        private static GameObject CreateScenePrimitive(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat, Transform parent)
        {
            return AddPart(parent, name, type, pos, scale, euler, mat);
        }

        private static GameObject SpawnAt(GameObject prefab, Vector3 pos, Vector3 euler, Vector3 scale, Transform parent)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = pos;
            inst.transform.localEulerAngles = euler;
            inst.transform.localScale = scale;
            return inst;
        }
    }
}
