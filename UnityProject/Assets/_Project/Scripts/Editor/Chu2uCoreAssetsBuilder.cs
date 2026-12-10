using System.IO;
using UnityEditor;
using Chu2uDungeon.PixelWorld;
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
        private const string CharacterArtDir = "Assets/_Project/Art/Models/Characters";
        internal const string VolumePath = "Assets/_Project/Data/VP_Dungeon_Global.asset";

        public static void BuildCoreAssets()
        {
            GeneratePaletteTexture();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildCharacterPrefabs(CreateCoreMaterials());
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
                mat.SetFloat("_UseBaseMap", 0f);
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
                FootShadow          = MakeSoftContactShadow("M_Chu2u_FootShadow"),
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

            Material MakeSoftContactShadow(string name)
            {
                Shader decalShader = Shader.Find("Chu2u/PixelDecalTransparent") ?? toonShader;
                string path = $"{PaletteMatDir}/{name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(decalShader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = decalShader;
                }
                Texture2D shadowTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Biomes/F0_F1/Decal_Prop_ContactShadow.png");
                mat.SetTexture("_BaseMap", shadowTex);
                // Subtle cool-tinted translucent grounding halo (~22% alpha, ZWrite Off -> zero depth-outline black ring, blends seamlessly with real cast shadow!)
                mat.SetColor("_BaseColor", new Color(0.18f, 0.22f, 0.34f, 0.22f));
                if (mat.HasProperty("_Visibility")) mat.SetFloat("_Visibility", 1f);
                if (mat.HasProperty("_DitherFade")) mat.SetFloat("_DitherFade", 1f);
                if (mat.HasProperty("_EnableSphereDither")) mat.SetFloat("_EnableSphereDither", 0f);
                EditorUtility.SetDirty(mat);
                return mat;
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

        private static void BuildCharacterPrefabs(MaterialSet mats)
        {
            GameObject heroModel = ImportCharacterModel("Mesh_Chu2u_Chibi");
            Material heroMaterial = CharacterMaterial("M_Chu2u_Chibi_V2", "Chu2u/PixelToonLit", "Tex_Chu2u_Chibi");
            heroMaterial.SetColor("_ShadowTint", new Color(0.76f, 0.78f, 0.90f, 1f));
            heroMaterial.SetColor("_OutlineColor", new Color(0.22f, 0.20f, 0.31f, 1f));
            heroMaterial.SetFloat("_OutlineWidth", 0.008f);
            if (heroMaterial.HasProperty("_InternalOutlineMask")) heroMaterial.SetFloat("_InternalOutlineMask", 1f);
            EditorUtility.SetDirty(heroMaterial);
            string chu2uManifest = Path.GetFullPath($"{CharacterArtDir}/Chu2u/rig_manifest.json");
            if (File.Exists(chu2uManifest))
            {
                BuildChu2uArticulatedPrefab(mats.FootShadow);
            }
            else
            {
                UpdateCharacterPrefab("Characters", "PF_Unit_Chu2u", heroModel, heroMaterial, mats.FootShadow, true, 0f);
            }

            BuildCosmicCatSolidJellyPrefabs(mats.FootShadow);
            BuildKomatsuMidoriArticulatedPrefab(mats.FootShadow);
            BuildSumireArticulatedPrefab(mats.FootShadow);
            BuildDiudiuArticulatedPrefab(mats.FootShadow);
            BuildBuxianghuolaArticulatedPrefab(mats.FootShadow);
            BuildChu2uAlienArticulatedPrefab(mats.FootShadow);
            BuildBuxianghuolaSwimsuitArticulatedPrefab(mats.FootShadow);
        }

        public static void RebuildCosmicCatPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildCosmicCatSolidJellyPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct CosmicCatPalettePreset
        {
            public readonly string Variant;
            public readonly bool Ghost;
            public readonly Color Top, Mid, Bottom, EyeTop, EyeBot, MouthInk, WaveTint;
            public readonly CosmicCatExpression DefaultMouth;

            public CosmicCatPalettePreset(string variant, bool ghost, Color top, Color mid, Color bot,
                Color eyeTop, Color eyeBot, Color mouthInk, Color waveTint, CosmicCatExpression defaultMouth)
            {
                Variant = variant; Ghost = ghost; Top = top; Mid = mid; Bottom = bot;
                EyeTop = eyeTop; EyeBot = eyeBot; MouthInk = mouthInk; WaveTint = waveTint; DefaultMouth = defaultMouth;
            }
        }

        private static void BuildCosmicCatSolidJellyPrefabs(Material shadowMaterial)
        {
            const string dir = CharacterArtDir + "/CosmicCat";
            string manifestFullPath = Path.GetFullPath(dir + "/rig_manifest.json");
            if (!File.Exists(manifestFullPath))
            {
                // Fallback to legacy procedural CosmicCat if Tripo assets not present
                GameObject fallbackModel = ImportCharacterModel("Mesh_CosmicCat_Chibi");
                string[] fallbackVariants = { "Green", "Blue", "Purple", "Red", "Yellow", "GhostWave" };
                for (int i = 0; i < fallbackVariants.Length; i++)
                {
                    string v = fallbackVariants[i];
                    bool g = v == "GhostWave";
                    var m = CharacterMaterial($"M_CosmicCat_V2_{v}", g ? "Chu2u/CosmicJelly" : "Chu2u/CosmicCatPixelLab", $"Tex_CosmicCat_{(g ? "Blue" : v)}");
                    EditorUtility.SetDirty(m);
                    UpdateCharacterPrefab("Companions", $"PF_Mascot_CosmicCat_{v}", fallbackModel, m, shadowMaterial, false, i * 0.9f);
                }
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Import MatCap (Bilinear, Clamp) + Mouth Atlas (Point, Alpha) + SignalWave Strip (Point, Alpha)
            Texture2D ImportSmoothTexture(string path)
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp))
                    throw new System.InvalidOperationException("Missing texture importer: " + path);
                imp.textureType = TextureImporterType.Default;
                imp.filterMode = FilterMode.Bilinear;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.sRGBTexture = true;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            Texture2D matCapTex = ImportSmoothTexture($"{dir}/Tex_MatCap_SolidJelly.png");
            Texture2D mouthTex  = ImportPixelTexture($"{dir}/Tex_Face_CosmicCat_Mouths.png", TextureWrapMode.Clamp, true);
            Texture2D waveTex   = ImportPixelTexture($"{dir}/Tex_CosmicCat_SignalWave.png", TextureWrapMode.Clamp, true);

            GameObject ImportCatPart(string partName)
            {
                string partPath = $"{dir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(partPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing CosmicCat part OBJ: {partPath}");
                imp.importAnimation = false;
                imp.importBlendShapes = false;
                imp.importCameras = false;
                imp.importLights = false;
                imp.generateSecondaryUV = false;
                imp.isReadable = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.globalScale = 1f;
                imp.useFileScale = false;
                imp.importNormals = ModelImporterNormals.Import;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<GameObject>(partPath)
                    ?? throw new System.InvalidOperationException($"Failed to load CosmicCat part OBJ: {partPath}");
            }

            GameObject bodyPart  = ImportCatPart("Body");
            GameObject eyesPart  = ImportCatPart("Eyes");
            GameObject mouthPart = ImportCatPart("MouthPlate");
            GameObject wavePart  = ImportCatPart("SignalWave");

            Shader solidJellyShader = Shader.Find("Chu2u/CosmicCatSolidJelly");
            Shader ghostJellyShader = Shader.Find("Chu2u/CosmicJelly");
            Shader facePlateShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader spriteStripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (solidJellyShader == null || facePlateShader == null || spriteStripShader == null)
                throw new System.InvalidOperationException("Missing CosmicCat shaders (CosmicCatSolidJelly / PixelFacePlate / PixelSpriteStripUnlit).");

            var presets = new[]
            {
                // Tuned 1:1 to BREAK_URP 06_cosmic_cat_5_colors_lineup.png: luminous pastel jelly body + fresh slightly-deeper candy eye (NOT too dark)!
                new CosmicCatPalettePreset("Green", false,
                    new Color(0.50f, 0.84f, 0.48f), new Color(0.64f, 0.90f, 0.60f), new Color(0.93f, 0.98f, 0.89f),
                    new Color(0.30f, 0.72f, 0.36f), new Color(0.30f, 0.72f, 0.36f), new Color(0.14f, 0.28f, 0.14f),
                    new Color(0.70f, 1.00f, 0.74f), CosmicCatExpression.InvertedV),
                new CosmicCatPalettePreset("Blue", false,
                    new Color(0.48f, 0.73f, 0.98f), new Color(0.62f, 0.83f, 0.99f), new Color(0.90f, 0.96f, 1.00f),
                    new Color(0.28f, 0.58f, 0.92f), new Color(0.28f, 0.58f, 0.92f), new Color(0.12f, 0.22f, 0.38f),
                    new Color(0.68f, 0.92f, 1.00f), CosmicCatExpression.FlatDash),
                new CosmicCatPalettePreset("Purple", false,
                    new Color(0.70f, 0.48f, 0.98f), new Color(0.80f, 0.62f, 0.99f), new Color(0.95f, 0.90f, 1.00f),
                    new Color(0.58f, 0.32f, 0.92f), new Color(0.58f, 0.32f, 0.92f), new Color(0.24f, 0.12f, 0.36f),
                    new Color(0.88f, 0.74f, 1.00f), CosmicCatExpression.CatSmileW),
                new CosmicCatPalettePreset("Red", false,
                    new Color(0.94f, 0.42f, 0.50f), new Color(0.97f, 0.56f, 0.64f), new Color(1.00f, 0.90f, 0.90f),
                    new Color(0.86f, 0.28f, 0.38f), new Color(0.86f, 0.28f, 0.38f), new Color(0.36f, 0.10f, 0.16f),
                    new Color(1.00f, 0.70f, 0.76f), CosmicCatExpression.InvertedV),
                new CosmicCatPalettePreset("Yellow", false,
                    new Color(0.94f, 0.86f, 0.44f), new Color(0.97f, 0.91f, 0.60f), new Color(1.00f, 0.98f, 0.88f),
                    new Color(0.84f, 0.68f, 0.22f), new Color(0.84f, 0.68f, 0.22f), new Color(0.34f, 0.26f, 0.08f),
                    new Color(1.00f, 0.96f, 0.64f), CosmicCatExpression.CatSmileW),
                new CosmicCatPalettePreset("GhostWave", true,
                    new Color(0.46f, 0.78f, 0.98f), new Color(0.62f, 0.86f, 1.00f), new Color(0.92f, 0.98f, 1.00f),
                    new Color(0.28f, 0.58f, 0.92f), new Color(0.28f, 0.58f, 0.92f), new Color(0.12f, 0.22f, 0.38f),
                    new Color(0.72f, 0.95f, 1.00f), CosmicCatExpression.InvertedV),
            };

            Material LoadOrCreateMat(string matName, Shader sh)
            {
                string p = $"{PaletteMatDir}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = sh; }
                return m;
            }

            for (int i = 0; i < presets.Length; i++)
            {
                var p = presets[i];
                Material bodyMat;
                if (p.Ghost && ghostJellyShader != null)
                {
                    bodyMat = LoadOrCreateMat($"M_CosmicCat_V2_{p.Variant}", ghostJellyShader);
                    bodyMat.SetColor("_BaseColor", new Color(0.56f, 0.90f, 1.00f, 1f));
                    bodyMat.SetFloat("_UseBaseMap", 0f);
                    bodyMat.SetFloat("_Alpha", 0.72f);
                    bodyMat.SetFloat("_RimPower", 2.1f);
                    bodyMat.SetFloat("_RimStrength", 1.35f);
                    bodyMat.SetFloat("_GhostAmount", 1f);
                    bodyMat.SetColor("_RimColor", new Color(0.86f, 0.98f, 1.00f, 1f));
                }
                else
                {
                    bodyMat = LoadOrCreateMat($"M_CosmicCat_V2_{p.Variant}", solidJellyShader);
                    bodyMat.SetTexture("_MatCapTex", matCapTex);
                    bodyMat.SetColor("_TopColor", p.Top);
                    bodyMat.SetColor("_MidColor", p.Mid);
                    bodyMat.SetColor("_BottomColor", p.Bottom);
                    bodyMat.SetColor("_DiamondColor", Color.Lerp(p.Bottom, Color.white, 0.88f));
                    bodyMat.SetColor("_RimColor", Color.white);
                    bodyMat.SetColor("_ShadowTint", new Color(0.76f, 0.84f, 0.92f, 1f));
                    bodyMat.SetFloat("_HeightMin", 0f);
                    bodyMat.SetFloat("_HeightMax", 0.64f);
                    bodyMat.SetFloat("_DiamondStrength", 0.86f);
                    bodyMat.SetFloat("_DiamondBandTop", 0.54f);
                    bodyMat.SetFloat("_DiamondScale", 5.6f);
                    bodyMat.SetFloat("_DotStrength", 0.34f);
                    bodyMat.SetFloat("_DotScale", 14.0f);
                    bodyMat.SetFloat("_MatCapStrength", 0.78f);
                    bodyMat.SetColor("_MatCapColor", new Color(0.95f, 0.99f, 0.97f, 1f));
                    bodyMat.SetFloat("_RimPower", 2.9f);
                    bodyMat.SetFloat("_RimStrength", 0.38f);
                    bodyMat.SetFloat("_IsEye", 0f);
                    bodyMat.SetFloat("_Visibility", 1f);
                    bodyMat.SetFloat("_InternalOutlineMask", 0.50f); // Profile 0.50: Luminous White Jelly Outer Silhouette + Internal Normal Lines OFF!
                    bodyMat.SetFloat("_StencilRef", 0f);
                }
                EditorUtility.SetDirty(bodyMat);

                Material eyeMat = LoadOrCreateMat($"M_CosmicCat_V2_{p.Variant}_Eye", solidJellyShader);
                eyeMat.SetTexture("_MatCapTex", matCapTex);
                eyeMat.SetFloat("_HeightMin", 0f);
                eyeMat.SetFloat("_HeightMax", 0.64f);
                eyeMat.SetFloat("_IsEye", 1f);
                eyeMat.SetColor("_EyeColor", p.EyeTop);
                eyeMat.SetColor("_EyeRimColor", new Color(0.99f, 1.00f, 0.99f, 1f));
                eyeMat.SetColor("_MatCapColor", new Color(0.96f, 1.00f, 0.98f, 1f));
                eyeMat.SetFloat("_EyeMatCapStrength", 0.52f);
                eyeMat.SetFloat("_Visibility", 1f);
                eyeMat.SetFloat("_InternalOutlineMask", 0.50f); // Profile 0.50: Crisp White Silhouette + Zero Dark Eye-Rim Circle!
                eyeMat.SetFloat("_StencilRef", 0f);
                EditorUtility.SetDirty(eyeMat);

                Material mouthMat = LoadOrCreateMat($"M_CosmicCat_V2_{p.Variant}_Mouth", facePlateShader);
                mouthMat.SetTexture("_BaseMap", mouthTex);
                mouthMat.SetColor("_BaseColor", p.MouthInk);
                mouthMat.SetFloat("_Cols", 4f);
                mouthMat.SetFloat("_Rows", 2f);
                mouthMat.SetFloat("_CommonCount", 16f);
                mouthMat.SetFloat("_HasUniqueMap", 0f);
                mouthMat.SetFloat("_ExprIndex", (float)p.DefaultMouth);
                mouthMat.SetFloat("_EyeMaskMinY", 1f);
                mouthMat.SetFloat("_OverHairAlpha", 0f);
                mouthMat.SetFloat("_AlphaCutoff", 0.20f);
                EditorUtility.SetDirty(mouthMat);

                Material waveMat = LoadOrCreateMat($"M_CosmicCat_V2_{p.Variant}_Wave", spriteStripShader);
                waveMat.SetTexture("_BaseMap", waveTex);
                waveMat.SetColor("_BaseColor", p.WaveTint);
                waveMat.SetFloat("_Cols", 6f);
                waveMat.SetFloat("_FrameIndex", 0f);
                waveMat.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(waveMat);

                // Also keep a translucent jelly fallback material for Lab [猫实心] comparison toggle
                Material jellyFallbackMat = AssetDatabase.LoadAssetAtPath<Material>($"{PaletteMatDir}/M_CosmicCat_V2_GhostWave.mat") ?? bodyMat;

                string prefabPath = $"{PrefabRootDir}/Companions/PF_Mascot_CosmicCat_{p.Variant}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject($"PF_Mascot_CosmicCat_{p.Variant}");
                try
                {
                    Transform visuals = root.transform.Find("Visuals");
                    if (visuals == null)
                    {
                        visuals = new GameObject("Visuals").transform;
                        visuals.SetParent(root.transform, false);
                    }
                    if (!visuals.TryGetComponent<PixelPolicyNode>(out var policy))
                        policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                    policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                    policy.rotationMode = PixelRotationMode.Quantized16Dir;
                    policy.scaleMode = PixelScaleMode.DiscreteLevels;
                    policy.scaleLevels = new[] { .92f, 1f, 1.08f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    Renderer MountCatPart(GameObject partAsset, string childName, Material mat, Vector3 localPos, bool castShadows)
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(partAsset, visuals);
                        go.name = childName;
                        go.transform.SetLocalPositionAndRotation(localPos, Quaternion.identity);
                        go.transform.localScale = Vector3.one;
                        Renderer first = null;
                        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            var mf = mr.GetComponent<MeshFilter>();
                            int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                            var slots = new Material[cnt];
                            for (int s = 0; s < cnt; s++) slots[s] = mat;
                            mr.sharedMaterials = slots;
                            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                            mr.receiveShadows = castShadows;
                            if (first == null) first = mr;
                        }
                        return first;
                    }

                    MountCatPart(bodyPart,  "Part_Body",       bodyMat,  Vector3.zero, !p.Ghost);
                    MountCatPart(eyesPart,  "Part_Eyes",       eyeMat,   Vector3.zero, false);
                    Renderer mouthR = MountCatPart(mouthPart, "Part_MouthPlate", mouthMat, Vector3.zero, false);
                    Renderer waveR  = MountCatPart(wavePart,  "Part_SignalWave", waveMat,  new Vector3(0f, 0.56f, 0f), false);
                    if (waveR != null) waveR.enabled = false;

                    // Preserve ProceduralBounceMotion for dungeon exploration/battle, while exposing CosmicCatPixelMotion for Expressions & Radio-Wave!
                    if (root.GetComponent<ProceduralBounceMotion>() == null)
                    {
                        var bounce = root.AddComponent<ProceduralBounceMotion>();
                        bounce.Configure(visuals, 3f, 0.08f, 0.06f, 4.5f, i * 0.9f);
                    }
                    var catMotion = root.GetComponent<CosmicCatPixelMotion>() ?? root.AddComponent<CosmicCatPixelMotion>();
                    catMotion.motion = CosmicCatPixelMotion.MotionType.ExpressionOnly;
                    catMotion.visualRoot = visuals;
                    catMotion.mouthRenderer = mouthR;
                    catMotion.signalWaveRenderer = waveR;
                    catMotion.defaultExpression = p.DefaultMouth;
                    catMotion.enableRadioWave = false;
                    catMotion.solid = bodyMat;
                    catMotion.live = bodyMat;
                    catMotion.jelly = jellyFallbackMat;
                    catMotion.comparison = p.Ghost;
                    catMotion.phaseOffset = i * 0.35f;

                    // Clean contact shadow quad
                    foreach (Transform parentT in new[] { root.transform, visuals })
                    {
                        for (int c = parentT.childCount - 1; c >= 0; c--)
                        {
                            var child = parentT.GetChild(c);
                            if (child.name == "ContactShadow" || child.name == "FootDropShadow")
                                Object.DestroyImmediate(child.gameObject);
                        }
                    }
                    var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    shadow.name = "ContactShadow";
                    shadow.transform.SetParent(root.transform, false);
                    shadow.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                    shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    shadow.transform.localScale = new Vector3(0.58f, 0.52f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save CosmicCat prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        public static void RebuildChu2uPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildChu2uArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildKomatsuMidoriPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildKomatsuMidoriArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Chu2u/Art/Rebuild Chlorophyll Mascot Prefabs")]
        public static void RebuildChlorophyllPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildChlorophyllPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct ChlorophyllVariantPreset
        {
            public readonly string Variant;
            public readonly bool HasEmoHair;
            public readonly Color ShadowTint;
            public readonly ChlorophyllExpression DefaultExpr;

            public ChlorophyllVariantPreset(string variant, bool hasEmoHair, Color shadowTint, ChlorophyllExpression defaultExpr)
            {
                Variant = variant;
                HasEmoHair = hasEmoHair;
                ShadowTint = shadowTint;
                DefaultExpr = defaultExpr;
            }
        }

        private static void BuildChlorophyllPrefabs(Material shadowMaterial)
        {
            string dir = $"{CharacterArtDir}/Chlorophyll";
            string manifestPath = Path.GetFullPath($"{dir}/rig_manifest.json");
            if (!File.Exists(manifestPath))
                throw new System.InvalidOperationException($"Missing Chlorophyll rig_manifest.json: {manifestPath}");

            GameObject ImportPart(string partName)
            {
                string partPath = $"{dir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(partPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Chlorophyll part OBJ: {partPath}");
                imp.importAnimation = false;
                imp.importBlendShapes = false;
                imp.importCameras = false;
                imp.importLights = false;
                imp.generateSecondaryUV = false;
                imp.isReadable = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.globalScale = 1f;
                imp.useFileScale = false;
                imp.importNormals = ModelImporterNormals.Import;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<GameObject>(partPath)
                    ?? throw new System.InvalidOperationException($"Failed to load Chlorophyll part OBJ: {partPath}");
            }

            GameObject bodyPart   = ImportPart("Body");
            GameObject wingLPart  = ImportPart("WingL");
            GameObject wingRPart  = ImportPart("WingR");
            GameObject emoHairPart = ImportPart("EmoHair");
            GameObject facePart   = ImportPart("FacePlate");
            GameObject fxPart     = ImportPart("EmotionFX");

            Texture2D gloomFxTex = ImportPixelTexture($"{dir}/Tex_Chlorophyll_GloomFX.png", TextureWrapMode.Clamp, true);

            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Chlorophyll shaders (PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

            // Parse exact Unity LH pivots from rig_manifest.json
            string json = File.ReadAllText(manifestPath);
            Vector3 ReadPivot(string key, Vector3 fallback)
            {
                string pat = $"\"{key}\"";
                int idx = json.IndexOf(pat, System.StringComparison.Ordinal);
                if (idx < 0) return fallback;
                int lb = json.IndexOf('[', idx);
                int rb = json.IndexOf(']', lb + 1);
                if (lb < 0 || rb < 0) return fallback;
                string[] parts = json.Substring(lb + 1, rb - lb - 1).Split(',');
                if (parts.Length < 3) return fallback;
                return new Vector3(
                    float.Parse(parts[0].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(parts[1].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(parts[2].Trim(), System.Globalization.CultureInfo.InvariantCulture));
            }

            Vector3 wingLPivotPos = ReadPivot("WingL", new Vector3(-0.18198f, 0.27864f, 0.00811f));
            Vector3 wingRPivotPos = ReadPivot("WingR", new Vector3( 0.18198f, 0.27864f, 0.00811f));
            Vector3 fxPivotPos    = ReadPivot("EmotionFX", new Vector3(0f, 0.6016f, 0f));

            Material LoadOrCreateMat(string matName, Shader sh)
            {
                string p = $"{PaletteMatDir}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = sh; }
                return m;
            }

            Material fxMat = LoadOrCreateMat("M_Chlorophyll_GloomFX", stripShader);
            fxMat.SetTexture("_BaseMap", gloomFxTex);
            fxMat.SetColor("_BaseColor", Color.white);
            fxMat.SetFloat("_Cols", 6f);
            fxMat.SetFloat("_FrameIndex", 0f);
            fxMat.SetFloat("_AlphaCutoff", 0.15f);
            EditorUtility.SetDirty(fxMat);

            var presets = new[]
            {
                new ChlorophyllVariantPreset("Standard",     false, new Color(0.68f, 0.72f, 0.80f, 1f), ChlorophyllExpression.GloomyShy),
                new ChlorophyllVariantPreset("EmoDark",      true,  new Color(0.56f, 0.64f, 0.74f, 1f), ChlorophyllExpression.EmoDeadpan),
                new ChlorophyllVariantPreset("GoldenSprout", false, new Color(0.72f, 0.68f, 0.74f, 1f), ChlorophyllExpression.Neutral),
                new ChlorophyllVariantPreset("MossBoss",     false, new Color(0.56f, 0.64f, 0.74f, 1f), ChlorophyllExpression.Battle),
            };

            for (int i = 0; i < presets.Length; i++)
            {
                var p = presets[i];
                Texture2D paletteTex = ImportPixelTexture($"{dir}/Tex_Chlorophyll_{p.Variant}_Palette.png", TextureWrapMode.Clamp, false);
                Texture2D faceTex    = ImportPixelTexture($"{dir}/Tex_Face_Chlorophyll_{p.Variant}_Sheet.png", TextureWrapMode.Clamp, true);

                // Profile 0.25 (SoftChromaticActor): soft chromatic deeper-hue outer outline + ZERO internal black rings + ZERO floor halo!
                Material bodyMat = LoadOrCreateMat($"M_Chlorophyll_{p.Variant}_Palette", toonShader);
                bodyMat.SetTexture("_BaseMap", paletteTex);
                bodyMat.SetColor("_BaseColor", Color.white);
                bodyMat.SetColor("_ShadowTint", p.ShadowTint);
                bodyMat.SetColor("_OutlineColor", new Color(0.22f, 0.20f, 0.31f, 1f));
                bodyMat.SetFloat("_OutlineWidth", 0f);
                bodyMat.SetFloat("_Visibility", 1f);
                bodyMat.SetFloat("_StencilRef", 0f);
                bodyMat.SetFloat("_InternalOutlineMask", 0.25f);
                EditorUtility.SetDirty(bodyMat);

                // Also maintain a Profile 0.00 (deep-ink outer silhouette, no internal lines) comparison material for Lab verification!
                if (p.Variant == "Standard")
                {
                    Material cmpMat = LoadOrCreateMat("M_Chlorophyll_Standard_Outline00", toonShader);
                    cmpMat.SetTexture("_BaseMap", paletteTex);
                    cmpMat.SetColor("_BaseColor", Color.white);
                    cmpMat.SetColor("_ShadowTint", p.ShadowTint);
                    cmpMat.SetColor("_OutlineColor", new Color(0.22f, 0.20f, 0.31f, 1f));
                    cmpMat.SetFloat("_OutlineWidth", 0f);
                    cmpMat.SetFloat("_Visibility", 1f);
                    cmpMat.SetFloat("_StencilRef", 0f);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                Material faceMat = LoadOrCreateMat($"M_Chlorophyll_{p.Variant}_FacePlate", faceShader);
                faceMat.SetTexture("_BaseMap", faceTex);
                faceMat.SetColor("_BaseColor", Color.white);
                faceMat.SetFloat("_Cols", 4f);
                faceMat.SetFloat("_Rows", 2f);
                faceMat.SetFloat("_CommonCount", 16f);
                faceMat.SetFloat("_HasUniqueMap", 0f);
                faceMat.SetFloat("_ExprIndex", (float)p.DefaultExpr);
                faceMat.SetFloat("_EyeMaskMinY", 1f);
                faceMat.SetFloat("_OverHairAlpha", 0f);
                faceMat.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(faceMat);

                string prefabPath = $"{PrefabRootDir}/Companions/PF_Mascot_Chlorophyll_{p.Variant}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject($"PF_Mascot_Chlorophyll_{p.Variant}");
                try
                {
                    Transform visuals = root.transform.Find("Visuals");
                    if (visuals == null)
                    {
                        visuals = new GameObject("Visuals").transform;
                        visuals.SetParent(root.transform, false);
                    }
                    if (!visuals.TryGetComponent<PixelPolicyNode>(out var policy))
                        policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                    policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                    policy.rotationMode = PixelRotationMode.Quantized16Dir;
                    policy.scaleMode = PixelScaleMode.DiscreteLevels;
                    policy.scaleLevels = new[] { 0.92f, 1f, 1.08f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    Renderer MountPart(GameObject partAsset, string childName, Transform parentT, Material mat, Vector3 localPos, bool castShadows)
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(partAsset, parentT);
                        go.name = childName;
                        go.transform.SetLocalPositionAndRotation(localPos, Quaternion.identity);
                        go.transform.localScale = Vector3.one;
                        Renderer first = null;
                        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            var mf = mr.GetComponent<MeshFilter>();
                            int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                            var slots = new Material[cnt];
                            for (int s = 0; s < cnt; s++) slots[s] = mat;
                            mr.sharedMaterials = slots;
                            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                            mr.receiveShadows = castShadows;
                            if (first == null) first = mr;
                        }
                        return first;
                    }

                    MountPart(bodyPart, "Part_Body", visuals, bodyMat, Vector3.zero, true);

                    var wingLPivot = new GameObject("WingLPivot").transform;
                    wingLPivot.SetParent(visuals, false);
                    wingLPivot.SetLocalPositionAndRotation(wingLPivotPos, Quaternion.identity);
                    MountPart(wingLPart, "Part_WingL", wingLPivot, bodyMat, Vector3.zero, true);

                    var wingRPivot = new GameObject("WingRPivot").transform;
                    wingRPivot.SetParent(visuals, false);
                    wingRPivot.SetLocalPositionAndRotation(wingRPivotPos, Quaternion.identity);
                    MountPart(wingRPart, "Part_WingR", wingRPivot, bodyMat, Vector3.zero, true);

                    if (p.HasEmoHair)
                        MountPart(emoHairPart, "Part_EmoHair", visuals, bodyMat, Vector3.zero, true);

                    Renderer faceR = MountPart(facePart, "Part_FacePlate", visuals, faceMat, Vector3.zero, false);
                    Renderer fxR   = MountPart(fxPart,   "Part_EmotionFX", visuals, fxMat,   fxPivotPos,   false);
                    if (fxR != null) fxR.enabled = false;

                    if (root.GetComponent<ProceduralBounceMotion>() == null)
                    {
                        var bounce = root.AddComponent<ProceduralBounceMotion>();
                        bounce.Configure(visuals, 2.6f, 0.06f, 0.05f, 3.8f, i * 0.8f);
                    }

                    var chloroMotion = root.GetComponent<ChlorophyllPixelMotion>() ?? root.AddComponent<ChlorophyllPixelMotion>();
                    chloroMotion.motion = ChlorophyllPixelMotion.MotionType.ExpressionOnly;
                    chloroMotion.visualRoot = visuals;
                    chloroMotion.wingLPivot = wingLPivot;
                    chloroMotion.wingRPivot = wingRPivot;
                    chloroMotion.facePlateRenderer = faceR;
                    chloroMotion.emotionFxRenderer = fxR;
                    chloroMotion.defaultExpression = p.DefaultExpr;
                    chloroMotion.autoBlink = true;
                    chloroMotion.enableGloomFx = false;
                    chloroMotion.phaseOffset = i * 0.4f;

                    foreach (Transform parentT in new[] { root.transform, visuals })
                    {
                        for (int c = parentT.childCount - 1; c >= 0; c--)
                        {
                            var child = parentT.GetChild(c);
                            if (child.name == "ContactShadow" || child.name == "FootDropShadow")
                                Object.DestroyImmediate(child.gameObject);
                        }
                    }
                    var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    shadow.name = "ContactShadow";
                    shadow.transform.SetParent(root.transform, false);
                    shadow.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                    shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    shadow.transform.localScale = new Vector3(0.56f, 0.48f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Chlorophyll prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        [MenuItem("Chu2u/Art/Rebuild PinkAxolotl Mascot Prefabs")]
        public static void RebuildPinkAxolotlPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildPinkAxolotlPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct PinkAxolotlVariantPreset
        {
            public readonly string Variant;
            public readonly Color ShadowTint;
            public readonly PinkAxolotlExpression DefaultExpr;
            public readonly bool BuildBaby;
            public readonly bool BuildHatchEgg;

            public PinkAxolotlVariantPreset(string variant, Color shadowTint, PinkAxolotlExpression defaultExpr, bool buildBaby, bool buildHatchEgg)
            {
                Variant = variant;
                ShadowTint = shadowTint;
                DefaultExpr = defaultExpr;
                BuildBaby = buildBaby;
                BuildHatchEgg = buildHatchEgg;
            }
        }

        private static void BuildPinkAxolotlPrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/PinkAxolotl";
            string adultDir = $"{rootDir}/Adult";
            string babyDir = $"{rootDir}/Baby";
            string eggDir = $"{rootDir}/Egg";

            string adultManifestPath = Path.GetFullPath($"{adultDir}/rig_manifest.json");
            string babyManifestPath  = Path.GetFullPath($"{babyDir}/rig_manifest.json");
            string eggManifestPath   = Path.GetFullPath($"{eggDir}/egg_manifest.json");
            if (!File.Exists(adultManifestPath) || !File.Exists(babyManifestPath) || !File.Exists(eggManifestPath))
                throw new System.InvalidOperationException("Missing PinkAxolotl Adult/Baby/Egg manifest JSON.");

            GameObject ImportPart(string assetPath)
            {
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing PinkAxolotl part OBJ: {assetPath}");
                imp.importAnimation = false;
                imp.importBlendShapes = false;
                imp.importCameras = false;
                imp.importLights = false;
                imp.generateSecondaryUV = false;
                imp.isReadable = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.globalScale = 1f;
                imp.useFileScale = false;
                imp.importNormals = ModelImporterNormals.Import;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath)
                    ?? throw new System.InvalidOperationException($"Failed to load PinkAxolotl part OBJ: {assetPath}");
            }

            // Adult parts
            GameObject adultBody  = ImportPart($"{adultDir}/Part_Body.obj");
            GameObject adultGillL = ImportPart($"{adultDir}/Part_GillL.obj");
            GameObject adultGillR = ImportPart($"{adultDir}/Part_GillR.obj");
            GameObject adultArmL  = ImportPart($"{adultDir}/Part_ArmL.obj");
            GameObject adultArmR  = ImportPart($"{adultDir}/Part_ArmR.obj");
            GameObject adultTail  = ImportPart($"{adultDir}/Part_Tail.obj");
            GameObject adultFace  = ImportPart($"{adultDir}/Part_FacePlate.obj");
            GameObject adultFx    = ImportPart($"{adultDir}/Part_EmotionFX.obj");

            // Baby parts
            GameObject babyBody   = ImportPart($"{babyDir}/Part_Body.obj");
            GameObject babyHead   = ImportPart($"{babyDir}/Part_Head.obj");
            GameObject babyGillL  = ImportPart($"{babyDir}/Part_GillL.obj");
            GameObject babyGillR  = ImportPart($"{babyDir}/Part_GillR.obj");
            GameObject babyTail   = ImportPart($"{babyDir}/Part_Tail.obj");
            GameObject babyFace   = ImportPart($"{babyDir}/Part_FacePlate.obj");
            GameObject babyFx     = ImportPart($"{babyDir}/Part_EmotionFX.obj");

            // Egg parts
            GameObject eggBottom  = ImportPart($"{eggDir}/Part_EggBottom.obj");
            GameObject eggTopLid  = ImportPart($"{eggDir}/Part_EggTopLid.obj");

            Texture2D heartsFxTex = ImportPixelTexture($"{rootDir}/Tex_PinkAxolotl_HeartsPetalsFX.png", TextureWrapMode.Clamp, true);
            Texture2D sleepFxTex  = ImportPixelTexture($"{rootDir}/Tex_PinkAxolotl_SleepZzzFX.png", TextureWrapMode.Clamp, true);
            Texture2D hatchFxTex  = ImportPixelTexture($"{rootDir}/Tex_PinkAxolotl_HatchPopFX.png", TextureWrapMode.Clamp, true);

            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing PinkAxolotl shaders (PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

            Vector3 ReadVec3(string json, string key, Vector3 fallback)
            {
                string pat = $"\"{key}\"";
                int idx = json.IndexOf(pat, System.StringComparison.Ordinal);
                if (idx < 0) return fallback;
                int lb = json.IndexOf('[', idx);
                int rb = json.IndexOf(']', lb + 1);
                if (lb < 0 || rb < 0) return fallback;
                string[] parts = json.Substring(lb + 1, rb - lb - 1).Split(',');
                if (parts.Length < 3) return fallback;
                return new Vector3(
                    float.Parse(parts[0].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(parts[1].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(parts[2].Trim(), System.Globalization.CultureInfo.InvariantCulture));
            }

            string aJson = File.ReadAllText(adultManifestPath);
            Vector3 aGillLPos = ReadVec3(aJson, "GillL", new Vector3(-0.16f, 0.46f, 0.0f));
            Vector3 aGillRPos = ReadVec3(aJson, "GillR", new Vector3( 0.16f, 0.46f, 0.0f));
            Vector3 aArmLPos  = ReadVec3(aJson, "ArmL",  new Vector3(-0.13f, 0.28f, 0.01f));
            Vector3 aArmRPos  = ReadVec3(aJson, "ArmR",  new Vector3( 0.13f, 0.28f, 0.01f));
            Vector3 aTailPos  = ReadVec3(aJson, "Tail",  new Vector3( 0.00f, 0.11f, -0.18f));
            Vector3 aFxPos    = ReadVec3(aJson, "emotion_fx_anchor_unity_lh", new Vector3(0f, 0.70f, 0f));

            string bJson = File.ReadAllText(babyManifestPath);
            Vector3 bHeadPos  = ReadVec3(bJson, "Head", new Vector3(0f, 0.15f, 0.0f));
            Vector3 bGillLRel = ReadVec3(bJson, "GillL_UnderHead", new Vector3(-0.15f, 0.11f, 0.12f));
            Vector3 bGillRRel = ReadVec3(bJson, "GillR_UnderHead", new Vector3( 0.15f, 0.11f, 0.12f));
            Vector3 bTailPos  = ReadVec3(bJson, "Tail", new Vector3(0f, 0.09f, -0.18f));
            Vector3 bFxPos    = ReadVec3(bJson, "emotion_fx_anchor_unity_lh", new Vector3(0f, 0.48f, 0.07f));

            string eJson = File.ReadAllText(eggManifestPath);
            Vector3 eHingePos = ReadVec3(eJson, "EggTopLid", new Vector3(0f, 0.318f, -0.262f));
            Vector3 eNestPos  = ReadVec3(eJson, "BabyNestInside", new Vector3(0f, 0.085f, 0.03f));

            Material LoadOrCreateMat(string matName, Shader sh)
            {
                string p = $"{PaletteMatDir}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = sh; }
                return m;
            }

            Material MakeFxMat(string matName, Texture2D tex, Color tint)
            {
                Material m = LoadOrCreateMat(matName, stripShader);
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", tint);
                m.SetFloat("_Cols", 6f);
                m.SetFloat("_FrameIndex", 0f);
                m.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(m);
                return m;
            }

            Material heartsFxMat = MakeFxMat("M_PinkAxolotl_HeartsPetalsFX", heartsFxTex, new Color(1.00f, 0.72f, 0.88f, 1f));
            Material sleepFxMat  = MakeFxMat("M_PinkAxolotl_SleepZzzFX",     sleepFxTex,  new Color(0.84f, 0.74f, 1.00f, 1f));
            Material hatchFxMat  = MakeFxMat("M_PinkAxolotl_HatchPopFX",     hatchFxTex,  new Color(1.00f, 0.90f, 0.74f, 1f));

            Renderer MountPart(GameObject partAsset, string childName, Transform parentT, Material mat, Vector3 localPos, bool castShadows)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(partAsset, parentT);
                go.name = childName;
                go.transform.SetLocalPositionAndRotation(localPos, Quaternion.identity);
                go.transform.localScale = Vector3.one;
                Renderer first = null;
                foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    int cnt = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var slots = new Material[cnt];
                    for (int s = 0; s < cnt; s++) slots[s] = mat;
                    mr.sharedMaterials = slots;
                    mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = castShadows;
                    if (first == null) first = mr;
                }
                return first;
            }

            void AttachContactShadow(GameObject root, Transform visuals, Vector3 shadowScale)
            {
                foreach (Transform parentT in new[] { root.transform, visuals })
                {
                    for (int c = parentT.childCount - 1; c >= 0; c--)
                    {
                        var child = parentT.GetChild(c);
                        if (child.name == "ContactShadow" || child.name == "FootDropShadow")
                            Object.DestroyImmediate(child.gameObject);
                    }
                }
                var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
                shadow.name = "ContactShadow";
                shadow.transform.SetParent(root.transform, false);
                shadow.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shadow.transform.localScale = shadowScale;
                Object.DestroyImmediate(shadow.GetComponent<Collider>());
                var sr = shadow.GetComponent<Renderer>();
                sr.sharedMaterial = shadowMaterial;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                sr.receiveShadows = false;
            }

            Transform PrepareVisualRoot(GameObject root)
            {
                Transform visuals = root.transform.Find("Visuals");
                if (visuals == null)
                {
                    visuals = new GameObject("Visuals").transform;
                    visuals.SetParent(root.transform, false);
                }
                if (!visuals.TryGetComponent<PixelPolicyNode>(out var policy))
                    policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.DiscreteLevels;
                policy.scaleLevels = new[] { 0.92f, 1f, 1.08f };

                for (int c = visuals.childCount - 1; c >= 0; c--)
                    Object.DestroyImmediate(visuals.GetChild(c).gameObject);
                return visuals;
            }

            var presets = new[]
            {
                new PinkAxolotlVariantPreset("SakuraPink",   new Color(0.84f, 0.76f, 0.86f, 1f), PinkAxolotlExpression.Idle,   true,  true),
                new PinkAxolotlVariantPreset("LavenderCave", new Color(0.76f, 0.72f, 0.88f, 1f), PinkAxolotlExpression.Idle,   true,  false),
                new PinkAxolotlVariantPreset("InkNight",     new Color(0.56f, 0.56f, 0.74f, 1f), PinkAxolotlExpression.Battle, false, false),
                new PinkAxolotlVariantPreset("CherryBoss",   new Color(0.80f, 0.68f, 0.80f, 1f), PinkAxolotlExpression.Battle, false, false),
            };

            for (int i = 0; i < presets.Length; i++)
            {
                var p = presets[i];
                Texture2D paletteTex = ImportPixelTexture($"{rootDir}/Tex_PinkAxolotl_{p.Variant}_Palette.png", TextureWrapMode.Clamp, false);
                Texture2D faceTex    = ImportPixelTexture($"{rootDir}/Tex_Face_PinkAxolotl_{p.Variant}_Sheet.png", TextureWrapMode.Clamp, true);

                // Profile 0.25 (SoftChromaticActor): gentle plum-pink chromatic outer outline, ZERO internal black rings, ZERO floor halo!
                Material bodyMat = LoadOrCreateMat($"M_PinkAxolotl_{p.Variant}_Palette", toonShader);
                bodyMat.SetTexture("_BaseMap", paletteTex);
                bodyMat.SetColor("_BaseColor", Color.white);
                bodyMat.SetColor("_ShadowTint", p.ShadowTint);
                bodyMat.SetColor("_OutlineColor", new Color(0.28f, 0.20f, 0.30f, 1f));
                bodyMat.SetFloat("_OutlineWidth", 0f);
                bodyMat.SetFloat("_Visibility", 1f);
                bodyMat.SetFloat("_StencilRef", 0f);
                bodyMat.SetFloat("_InternalOutlineMask", 0.25f);
                EditorUtility.SetDirty(bodyMat);

                if (p.Variant == "SakuraPink")
                {
                    Material cmpMat = LoadOrCreateMat("M_PinkAxolotl_SakuraPink_Outline00", toonShader);
                    cmpMat.SetTexture("_BaseMap", paletteTex);
                    cmpMat.SetColor("_BaseColor", Color.white);
                    cmpMat.SetColor("_ShadowTint", p.ShadowTint);
                    cmpMat.SetColor("_OutlineColor", new Color(0.28f, 0.20f, 0.30f, 1f));
                    cmpMat.SetFloat("_OutlineWidth", 0f);
                    cmpMat.SetFloat("_Visibility", 1f);
                    cmpMat.SetFloat("_StencilRef", 0f);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                Material faceMat = LoadOrCreateMat($"M_PinkAxolotl_{p.Variant}_FacePlate", faceShader);
                faceMat.SetTexture("_BaseMap", faceTex);
                faceMat.SetColor("_BaseColor", Color.white);
                faceMat.SetFloat("_Cols", 4f);
                faceMat.SetFloat("_Rows", 2f);
                faceMat.SetFloat("_CommonCount", 16f);
                faceMat.SetFloat("_HasUniqueMap", 0f);
                faceMat.SetFloat("_ExprIndex", (float)p.DefaultExpr);
                faceMat.SetFloat("_EyeMaskMinY", 1f);
                faceMat.SetFloat("_OverHairAlpha", 0f);
                faceMat.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(faceMat);

                // --- 1. Adult Standing Prefab ---
                {
                    string prefabPath = $"{PrefabRootDir}/Companions/PF_Mascot_PinkAxolotl_Adult_{p.Variant}.prefab";
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                    bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                    var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject($"PF_Mascot_PinkAxolotl_Adult_{p.Variant}");
                    try
                    {
                        Transform visuals = PrepareVisualRoot(root);
                        MountPart(adultBody, "Part_Body", visuals, bodyMat, Vector3.zero, true);

                        var gillLPivot = new GameObject("GillLPivot").transform;
                        gillLPivot.SetParent(visuals, false);
                        gillLPivot.SetLocalPositionAndRotation(aGillLPos, Quaternion.identity);
                        MountPart(adultGillL, "Part_GillL", gillLPivot, bodyMat, Vector3.zero, true);

                        var gillRPivot = new GameObject("GillRPivot").transform;
                        gillRPivot.SetParent(visuals, false);
                        gillRPivot.SetLocalPositionAndRotation(aGillRPos, Quaternion.identity);
                        MountPart(adultGillR, "Part_GillR", gillRPivot, bodyMat, Vector3.zero, true);

                        var armLPivot = new GameObject("ArmLPivot").transform;
                        armLPivot.SetParent(visuals, false);
                        armLPivot.SetLocalPositionAndRotation(aArmLPos, Quaternion.identity);
                        MountPart(adultArmL, "Part_ArmL", armLPivot, bodyMat, Vector3.zero, true);

                        var armRPivot = new GameObject("ArmRPivot").transform;
                        armRPivot.SetParent(visuals, false);
                        armRPivot.SetLocalPositionAndRotation(aArmRPos, Quaternion.identity);
                        MountPart(adultArmR, "Part_ArmR", armRPivot, bodyMat, Vector3.zero, true);

                        var tailPivot = new GameObject("TailPivot").transform;
                        tailPivot.SetParent(visuals, false);
                        tailPivot.SetLocalPositionAndRotation(aTailPos, Quaternion.identity);
                        MountPart(adultTail, "Part_Tail", tailPivot, bodyMat, Vector3.zero, true);

                        Renderer faceR = MountPart(adultFace, "Part_FacePlate", visuals, faceMat, Vector3.zero, false);
                        Renderer fxR   = MountPart(adultFx,   "Part_EmotionFX", visuals, heartsFxMat, aFxPos, false);
                        if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.18f; fxR.enabled = false; }

                        if (root.GetComponent<ProceduralBounceMotion>() == null)
                        {
                            var bounce = root.AddComponent<ProceduralBounceMotion>();
                            bounce.Configure(visuals, 2.8f, 0.06f, 0.05f, 4.0f, i * 0.7f);
                        }

                        var pm = root.GetComponent<PinkAxolotlPixelMotion>() ?? root.AddComponent<PinkAxolotlPixelMotion>();
                        pm.motion = PinkAxolotlPixelMotion.MotionType.ExpressionOnly;
                        pm.visualRoot = visuals;
                        pm.headPivot = null;
                        pm.gillLPivot = gillLPivot;
                        pm.gillRPivot = gillRPivot;
                        pm.armLPivot = armLPivot;
                        pm.armRPivot = armRPivot;
                        pm.tailPivot = tailPivot;
                        pm.eggRoot = null;
                        pm.eggTopLidPivot = null;
                        pm.babyNestPivot = null;
                        pm.facePlateRenderer = faceR;
                        pm.emotionFxRenderer = fxR;
                        pm.defaultExpression = p.DefaultExpr;
                        pm.autoBlink = true;
                        pm.enableEmotionFx = false;
                        pm.phaseOffset = i * 0.35f;

                        AttachContactShadow(root, visuals, new Vector3(0.56f, 0.50f, 1f));
                        if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                            throw new System.InvalidOperationException($"Failed to save PinkAxolotl Adult prefab: {prefabPath}");
                    }
                    finally
                    {
                        if (existing) PrefabUtility.UnloadPrefabContents(root);
                        else Object.DestroyImmediate(root);
                    }
                }

                // --- 2. Baby Prone Prefab ---
                if (p.BuildBaby)
                {
                    string prefabPath = $"{PrefabRootDir}/Companions/PF_Mascot_PinkAxolotl_Baby_{p.Variant}.prefab";
                    bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                    var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject($"PF_Mascot_PinkAxolotl_Baby_{p.Variant}");
                    try
                    {
                        Transform visuals = PrepareVisualRoot(root);
                        MountPart(babyBody, "Part_Body", visuals, bodyMat, Vector3.zero, true);

                        var headPivot = new GameObject("HeadPivot").transform;
                        headPivot.SetParent(visuals, false);
                        headPivot.SetLocalPositionAndRotation(bHeadPos, Quaternion.identity);
                        MountPart(babyHead, "Part_Head", headPivot, bodyMat, Vector3.zero, true);

                        var gillLPivot = new GameObject("GillLPivot").transform;
                        gillLPivot.SetParent(headPivot, false);
                        gillLPivot.SetLocalPositionAndRotation(bGillLRel, Quaternion.identity);
                        MountPart(babyGillL, "Part_GillL", gillLPivot, bodyMat, Vector3.zero, true);

                        var gillRPivot = new GameObject("GillRPivot").transform;
                        gillRPivot.SetParent(headPivot, false);
                        gillRPivot.SetLocalPositionAndRotation(bGillRRel, Quaternion.identity);
                        MountPart(babyGillR, "Part_GillR", gillRPivot, bodyMat, Vector3.zero, true);

                        Renderer faceR = MountPart(babyFace, "Part_FacePlate", headPivot, faceMat, Vector3.zero, false);

                        var tailPivot = new GameObject("TailPivot").transform;
                        tailPivot.SetParent(visuals, false);
                        tailPivot.SetLocalPositionAndRotation(bTailPos, Quaternion.identity);
                        MountPart(babyTail, "Part_Tail", tailPivot, bodyMat, Vector3.zero, true);

                        Renderer fxR = MountPart(babyFx, "Part_EmotionFX", visuals, sleepFxMat, bFxPos, false);
                        if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.18f; fxR.enabled = false; }

                        if (root.GetComponent<ProceduralBounceMotion>() == null)
                        {
                            var bounce = root.AddComponent<ProceduralBounceMotion>();
                            bounce.Configure(visuals, 2.4f, 0.04f, 0.04f, 3.2f, i * 0.6f);
                        }

                        var pm = root.GetComponent<PinkAxolotlPixelMotion>() ?? root.AddComponent<PinkAxolotlPixelMotion>();
                        pm.motion = PinkAxolotlPixelMotion.MotionType.ExpressionOnly;
                        pm.visualRoot = visuals;
                        pm.headPivot = headPivot;
                        pm.gillLPivot = gillLPivot;
                        pm.gillRPivot = gillRPivot;
                        pm.armLPivot = null;
                        pm.armRPivot = null;
                        pm.tailPivot = tailPivot;
                        pm.eggRoot = null;
                        pm.eggTopLidPivot = null;
                        pm.babyNestPivot = null;
                        pm.facePlateRenderer = faceR;
                        pm.emotionFxRenderer = fxR;
                        pm.defaultExpression = PinkAxolotlExpression.Idle;
                        pm.autoBlink = true;
                        pm.enableEmotionFx = false;
                        pm.phaseOffset = i * 0.45f;

                        AttachContactShadow(root, visuals, new Vector3(0.56f, 0.68f, 1f));
                        if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                            throw new System.InvalidOperationException($"Failed to save PinkAxolotl Baby prefab: {prefabPath}");
                    }
                    finally
                    {
                        if (existing) PrefabUtility.UnloadPrefabContents(root);
                        else Object.DestroyImmediate(root);
                    }
                }

                // --- 3. Hatched Spotted Egg + Baby Nest Prefab (12 FPS HatchingEgg Animation!) ---
                if (p.BuildHatchEgg)
                {
                    string prefabPath = $"{PrefabRootDir}/Companions/PF_Mascot_PinkAxolotl_HatchEgg_{p.Variant}.prefab";
                    bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                    var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject($"PF_Mascot_PinkAxolotl_HatchEgg_{p.Variant}");
                    try
                    {
                        Transform visuals = PrepareVisualRoot(root);

                        var eggRoot = new GameObject("EggRoot").transform;
                        eggRoot.SetParent(visuals, false);
                        MountPart(eggBottom, "Part_EggBottom", eggRoot, bodyMat, Vector3.zero, true);

                        var lidPivot = new GameObject("EggTopLidPivot").transform;
                        lidPivot.SetParent(eggRoot, false);
                        lidPivot.SetLocalPositionAndRotation(eHingePos, Quaternion.identity);
                        MountPart(eggTopLid, "Part_EggTopLid", lidPivot, bodyMat, Vector3.zero, true);

                        // Full articulated Baby PinkAxolotl cradled inside the egg shell!
                        var nestPivot = new GameObject("BabyNestPivot").transform;
                        nestPivot.SetParent(eggRoot, false);
                        nestPivot.SetLocalPositionAndRotation(eNestPos, Quaternion.identity);
                        nestPivot.localScale = Vector3.one * 0.84f;

                        MountPart(babyBody, "Part_Body", nestPivot, bodyMat, Vector3.zero, true);

                        var headPivot = new GameObject("HeadPivot").transform;
                        headPivot.SetParent(nestPivot, false);
                        headPivot.SetLocalPositionAndRotation(bHeadPos, Quaternion.identity);
                        MountPart(babyHead, "Part_Head", headPivot, bodyMat, Vector3.zero, true);

                        var gillLPivot = new GameObject("GillLPivot").transform;
                        gillLPivot.SetParent(headPivot, false);
                        gillLPivot.SetLocalPositionAndRotation(bGillLRel, Quaternion.identity);
                        MountPart(babyGillL, "Part_GillL", gillLPivot, bodyMat, Vector3.zero, true);

                        var gillRPivot = new GameObject("GillRPivot").transform;
                        gillRPivot.SetParent(headPivot, false);
                        gillRPivot.SetLocalPositionAndRotation(bGillRRel, Quaternion.identity);
                        MountPart(babyGillR, "Part_GillR", gillRPivot, bodyMat, Vector3.zero, true);

                        Renderer faceR = MountPart(babyFace, "Part_FacePlate", headPivot, faceMat, Vector3.zero, false);

                        var tailPivot = new GameObject("TailPivot").transform;
                        tailPivot.SetParent(nestPivot, false);
                        tailPivot.SetLocalPositionAndRotation(bTailPos, Quaternion.identity);
                        MountPart(babyTail, "Part_Tail", tailPivot, bodyMat, Vector3.zero, true);

                        Renderer fxR = MountPart(babyFx, "Part_EmotionFX", visuals, hatchFxMat, new Vector3(0f, 0.78f, 0.06f), false);
                        if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.25f; fxR.enabled = false; }

                        var pm = root.GetComponent<PinkAxolotlPixelMotion>() ?? root.AddComponent<PinkAxolotlPixelMotion>();
                        pm.motion = PinkAxolotlPixelMotion.MotionType.HatchingEgg;
                        pm.visualRoot = visuals;
                        pm.headPivot = headPivot;
                        pm.gillLPivot = gillLPivot;
                        pm.gillRPivot = gillRPivot;
                        pm.armLPivot = null;
                        pm.armRPivot = null;
                        pm.tailPivot = tailPivot;
                        pm.eggRoot = eggRoot;
                        pm.eggTopLidPivot = lidPivot;
                        pm.babyNestPivot = nestPivot;
                        pm.babyNestRestLocalPos = eNestPos;
                        pm.facePlateRenderer = faceR;
                        pm.emotionFxRenderer = fxR;
                        pm.defaultExpression = PinkAxolotlExpression.Happy;
                        pm.autoBlink = false;
                        pm.enableEmotionFx = true;
                        pm.phaseOffset = 0f;

                        AttachContactShadow(root, visuals, new Vector3(0.62f, 0.62f, 1f));
                        if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                            throw new System.InvalidOperationException($"Failed to save PinkAxolotl HatchEgg prefab: {prefabPath}");
                    }
                    finally
                    {
                        if (existing) PrefabUtility.UnloadPrefabContents(root);
                        else Object.DestroyImmediate(root);
                    }
                }
            }
        }

        public static void RebuildSumirePrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildSumireArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildDiudiuPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildDiudiuArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildBuxianghuolaPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildBuxianghuolaArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildChu2uAlienPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildChu2uAlienArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildBuxianghuolaSwimsuitPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildBuxianghuolaSwimsuitArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private static void BuildChu2uArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Chu2u", shadowMaterial, hasTail: true, rigPhase: 0.0f);
        }

        private static void BuildKomatsuMidoriArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("KomatsuMidori", shadowMaterial, hasTail: false, rigPhase: 0.4f);
        }

        private static void BuildSumireArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Sumire", shadowMaterial, hasTail: true, rigPhase: 0.7f);
        }

        private static void BuildDiudiuArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Diudiu", shadowMaterial, hasTail: true, rigPhase: 0.25f);
        }

        private static void BuildBuxianghuolaArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Buxianghuola", shadowMaterial, hasTail: true, rigPhase: 0.55f, tailAsBackHair: true);
        }

        private static void BuildChu2uAlienArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Chu2uAlien", shadowMaterial, hasTail: true, rigPhase: 0.15f, faceAndOverrideSource: "Chu2u");
        }

        private static void BuildBuxianghuolaSwimsuitArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("BuxianghuolaSwimsuit", shadowMaterial, hasTail: true, rigPhase: 0.72f, faceAndOverrideSource: "Buxianghuola", tailAsBackHair: true);
        }

        private static void BuildArticulatedChibiPrefab(string charName, Material shadowMaterial, bool hasTail, float rigPhase, string faceAndOverrideSource = null, bool tailAsBackHair = false)
        {
            string dir = $"{CharacterArtDir}/{charName}";
            string manifestFullPath = Path.GetFullPath(dir + "/rig_manifest.json");
            if (!File.Exists(manifestFullPath)) return;

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string srcChar = string.IsNullOrEmpty(faceAndOverrideSource) ? charName : faceAndOverrideSource;
            string srcDir = $"{CharacterArtDir}/{srcChar}";

            ChibiAnimLibrary sharedAnimLibrary = Chu2uAnimationAssetsBuilder.BuildAllAnimationAssets();
            ChibiAnimOverrideSet charOverrides = Chu2uAnimationAssetsBuilder.LoadOverrideSet(srcChar);

            Texture2D paletteTex = ImportPixelTexture($"{dir}/Tex_{charName}_Palette.png", TextureWrapMode.Clamp, false);

            // Dual Face Atlas Protocol: Common (4x4 = 0..15) + Character Unique (4x2 = 16..23)
            string commonFacePath = $"{srcDir}/Tex_Face_{srcChar}_Common_Sheet.png";
            string uniqueFacePath = $"{srcDir}/Tex_Face_{srcChar}_Unique_Sheet.png";
            bool hasDualAtlas = File.Exists(Path.GetFullPath(commonFacePath)) && File.Exists(Path.GetFullPath(uniqueFacePath));
            Texture2D faceCommonTex = hasDualAtlas
                ? ImportPixelTexture(commonFacePath, TextureWrapMode.Clamp, true)
                : ImportPixelTexture($"{srcDir}/Tex_Face_{srcChar}_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D faceUniqueTex = hasDualAtlas
                ? ImportPixelTexture(uniqueFacePath, TextureWrapMode.Clamp, true)
                : null;

            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException($"Missing Chu2u shaders for {charName} prefab.");

            Material EnsureSharedStripMaterial(string matName, string texAssetPath, int cols, int rows)
            {
                Texture2D tex = ImportPixelTexture(texAssetPath, TextureWrapMode.Clamp, true);
                string matPath = $"{PaletteMatDir}/{matName}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(stripShader); AssetDatabase.CreateAsset(mat, matPath); }
                else { mat.shader = stripShader; }
                mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Cols", cols);
                mat.SetFloat("_Rows", rows);
                mat.SetFloat("_FrameIndex", 0f);
                mat.SetFloat("_RowIndex", 0f);
                mat.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            Material bubbleMat = EnsureSharedStripMaterial("M_Chu2u_EmotionBubbles", "Assets/_Project/Art/Textures/VFX/Tex_EmotionBubbles_Sheet.png", 6, 8);
            Material slashMat  = EnsureSharedStripMaterial("M_Chu2u_VfxSlash", "Assets/_Project/Art/Textures/VFX/Tex_Vfx_Slash_Strip.png", 6, 1);
            Material actionVfxMat = EnsureSharedStripMaterial("M_Chu2u_VfxAction", "Assets/_Project/Art/Textures/VFX/Tex_Vfx_Action_Strip.png", 6, 3);
            Material groundMagicMat = EnsureSharedStripMaterial("M_Chu2u_VfxGroundMagic", "Assets/_Project/Art/Textures/VFX/Tex_Vfx_GroundMagic_Strip.png", 6, 3);
            groundMagicMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.84f));
            EditorUtility.SetDirty(groundMagicMat);

            // Dedicated 2-pass procedural translucent pixel-noise flame & staggered light-pillar shader for Aura Cylinder
            Shader auraNoiseShader = Shader.Find("Chu2u/PixelAuraNoiseVfx");
            Material auraCylinderMat;
            if (auraNoiseShader != null)
            {
                string auraMatPath = $"{PaletteMatDir}/M_Chu2u_VfxAuraCylinder.mat";
                auraCylinderMat = AssetDatabase.LoadAssetAtPath<Material>(auraMatPath);
                if (auraCylinderMat == null) { auraCylinderMat = new Material(auraNoiseShader); AssetDatabase.CreateAsset(auraCylinderMat, auraMatPath); }
                else { auraCylinderMat.shader = auraNoiseShader; }
                auraCylinderMat.SetColor("_BaseColor", Color.white);
                auraCylinderMat.SetFloat("_Cols", 6f);
                auraCylinderMat.SetFloat("_Rows", 3f);
                auraCylinderMat.SetFloat("_FrameIndex", 0f);
                auraCylinderMat.SetFloat("_RowIndex", 0f);
                auraCylinderMat.SetFloat("_AnimTick", 0f);
                auraCylinderMat.SetFloat("_PixelGridU", 96f);
                auraCylinderMat.SetFloat("_PixelGridV", 72f);
                auraCylinderMat.SetFloat("_PillarAlpha", 0.62f);
                auraCylinderMat.SetFloat("_FlameAlpha", 0.64f);
                auraCylinderMat.SetFloat("_FrontAlphaScale", 0.72f);
                auraCylinderMat.SetFloat("_GlowLift", 0.22f);
                EditorUtility.SetDirty(auraCylinderMat);
            }
            else
            {
                auraCylinderMat = EnsureSharedStripMaterial("M_Chu2u_VfxAuraCylinder", "Assets/_Project/Art/Textures/VFX/Tex_Vfx_AuraCylinder_Strip.png", 6, 3);
            }

            // Dedicated translucent digital hex force-field barrier shader for two-handed Guard stance (replaces physical left-hand shield!)
            Shader guardBarrierShader = Shader.Find("Chu2u/PixelGuardBarrierVfx");
            Material guardBarrierMat = null;
            if (guardBarrierShader != null)
            {
                string guardMatPath = $"{PaletteMatDir}/M_Chu2u_VfxGuardBarrier.mat";
                guardBarrierMat = AssetDatabase.LoadAssetAtPath<Material>(guardMatPath);
                if (guardBarrierMat == null) { guardBarrierMat = new Material(guardBarrierShader); AssetDatabase.CreateAsset(guardBarrierMat, guardMatPath); }
                else { guardBarrierMat.shader = guardBarrierShader; }
                guardBarrierMat.SetColor("_BaseColor", Color.white);
                guardBarrierMat.SetFloat("_Cols", 4f);
                guardBarrierMat.SetFloat("_Rows", 1f);
                guardBarrierMat.SetFloat("_FrameIndex", 0f);
                guardBarrierMat.SetFloat("_RowIndex", 0f);
                guardBarrierMat.SetFloat("_AnimTick", 0f);
                guardBarrierMat.SetFloat("_PixelGridU", 42f);
                guardBarrierMat.SetFloat("_PixelGridV", 44f);
                guardBarrierMat.SetFloat("_FillAlpha", 0.28f);
                guardBarrierMat.SetFloat("_RimAlpha", 0.84f);
                guardBarrierMat.SetFloat("_HexAlpha", 0.48f);
                guardBarrierMat.SetFloat("_GlowLift", 0.30f);
                EditorUtility.SetDirty(guardBarrierMat);
            }

            Material propMasterMat = AssetDatabase.LoadAssetAtPath<Material>($"{PaletteMatDir}/M_Chu2u_PaletteMaster.mat");
            if (propMasterMat == null)
            {
                GeneratePaletteTexture();
                Texture2D masterTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexPath);
                propMasterMat = new Material(toonShader);
                AssetDatabase.CreateAsset(propMasterMat, $"{PaletteMatDir}/M_Chu2u_PaletteMaster.mat");
                propMasterMat.SetTexture("_BaseMap", masterTex);
                propMasterMat.SetColor("_BaseColor", Color.white);
                propMasterMat.SetColor("_ShadowTint", Chu2uPalette.CoolShadowTint);
                propMasterMat.SetFloat("_OutlineWidth", 0f);
                propMasterMat.SetFloat("_StencilRef", 0f);
                propMasterMat.SetFloat("_InternalOutlineMask", 0f);
                EditorUtility.SetDirty(propMasterMat);
            }

            Material MakeChibiToon(string matName, int stencilRef)
            {
                string matPath = $"{PaletteMatDir}/{matName}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(toonShader); AssetDatabase.CreateAsset(mat, matPath); }
                else { mat.shader = toonShader; }
                mat.SetTexture("_BaseMap", paletteTex);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetColor("_ShadowTint", new Color(0.64f, 0.68f, 0.82f, 1f));
                mat.SetColor("_OutlineColor", new Color(0.22f, 0.20f, 0.31f, 1f));
                mat.SetFloat("_OutlineWidth", 0f); // Uses unified screen-space Depth + Concave Normal PixelOutline!
                mat.SetFloat("_Visibility", 1f);
                mat.SetFloat("_DitherFade", 1f);
                mat.SetFloat("_EnableSphereDither", 0f);
                if (mat.HasProperty("_StencilRef")) mat.SetFloat("_StencilRef", stencilRef);
                if (mat.HasProperty("_InternalOutlineMask")) mat.SetFloat("_InternalOutlineMask", 1f);
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double-sided rendering for skirts, flared sleeves & hair!
                EditorUtility.SetDirty(mat);
                return mat;
            }

            Material bodyMat = MakeChibiToon($"M_{charName}_Palette", 0);
            Material hairMat = MakeChibiToon($"M_{charName}_Hair", 4); // Writes Stencil Ref 4 for Eyes-Through-Hair!

            string faceMatPath = $"{PaletteMatDir}/M_{charName}_FacePlate.mat";
            var faceMat = AssetDatabase.LoadAssetAtPath<Material>(faceMatPath);
            if (faceMat == null) { faceMat = new Material(faceShader); AssetDatabase.CreateAsset(faceMat, faceMatPath); }
            else { faceMat.shader = faceShader; }
            faceMat.SetTexture("_BaseMap", faceCommonTex);
            faceMat.SetTexture("_UniqueMap", faceUniqueTex);
            faceMat.SetColor("_BaseColor", Color.white);
            faceMat.SetFloat("_Cols", 4f);
            faceMat.SetFloat("_Rows", hasDualAtlas ? 4f : 2f);
            faceMat.SetFloat("_UniqueCols", 4f);
            faceMat.SetFloat("_UniqueRows", 2f);
            faceMat.SetFloat("_CommonCount", 16f);
            faceMat.SetFloat("_HasUniqueMap", hasDualAtlas ? 1f : 0f);
            faceMat.SetFloat("_ExprIndex", 0f);
            faceMat.SetFloat("_EyeMaskMinY", 0.42f);
            faceMat.SetFloat("_OverHairAlpha", 0.72f);
            faceMat.SetFloat("_AlphaCutoff", 0.15f);
            EditorUtility.SetDirty(faceMat);

            // Parse exact Unity LH pivots and spring tip vectors from rig_manifest.json
            string json = File.ReadAllText(manifestFullPath);
            Vector3 ParseVec3InBlock(string blockKey, string key, Vector3 fallback)
            {
                int blockIdx = json.IndexOf($"\"{blockKey}\"", System.StringComparison.Ordinal);
                if (blockIdx < 0) return fallback;
                int blockOpen = json.IndexOf('{', blockIdx);
                int blockClose = blockOpen >= 0 ? json.IndexOf('}', blockOpen) : -1;
                if (blockOpen < 0 || blockClose < 0) return fallback;
                int keyIdx = json.IndexOf($"\"{key}\"", blockOpen, blockClose - blockOpen, System.StringComparison.Ordinal);
                if (keyIdx < 0) return fallback;
                int open = json.IndexOf('[', keyIdx);
                int close = open >= 0 ? json.IndexOf(']', open) : -1;
                if (open < 0 || close < 0 || close > blockClose) return fallback;
                string[] nums = json.Substring(open + 1, close - open - 1).Split(',');
                if (nums.Length < 3) return fallback;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (float.TryParse(nums[0].Trim(), System.Globalization.NumberStyles.Float, inv, out float x) &&
                    float.TryParse(nums[1].Trim(), System.Globalization.NumberStyles.Float, inv, out float y) &&
                    float.TryParse(nums[2].Trim(), System.Globalization.NumberStyles.Float, inv, out float z))
                    return new Vector3(x, y, z);
                return fallback;
            }
            Vector3 ParsePivot(string key, Vector3 fallback) => ParseVec3InBlock("pivots_unity_lh", key, fallback);
            Vector3 ParseSpringTip(string key, Vector3 fallback) => ParseVec3InBlock("spring_tips_unity_lh", key, fallback);

            Vector3 pTorso     = ParsePivot("Torso",     new Vector3(0f, 0.333f, 0f));
            Vector3 pHead      = ParsePivot("Head",      new Vector3(0f, 0.631f, 0f));
            Vector3 pArmL      = ParsePivot("ArmL",      new Vector3(-0.147f, 0.493f, 0.009f));
            Vector3 pArmR      = ParsePivot("ArmR",      new Vector3( 0.141f, 0.495f, 0.009f));
            Vector3 pLegL      = ParsePivot("LegL",      new Vector3(-0.095f, 0.338f, 0.022f));
            Vector3 pLegR      = ParsePivot("LegR",      new Vector3( 0.073f, 0.343f, 0.022f));
            Vector3 pTail      = ParsePivot("Tail",      new Vector3(-0.061f, 0.502f, 0.003f));
            Vector3 pTwinTailL = ParsePivot("TwinTailL", new Vector3(-0.234f, 0.690f, -0.095f));
            Vector3 pTwinTailR = ParsePivot("TwinTailR", new Vector3( 0.235f, 0.690f, -0.093f));

            GameObject ImportPart(string partName)
            {
                string partPath = $"{dir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(partPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing {charName} part OBJ: {partPath}");
                imp.importAnimation = false;
                imp.importBlendShapes = false;
                imp.importCameras = false;
                imp.importLights = false;
                imp.generateSecondaryUV = false;
                imp.isReadable = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.globalScale = 1f;
                imp.useFileScale = false;
                imp.importNormals = ModelImporterNormals.Import;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<GameObject>(partPath)
                    ?? throw new System.InvalidOperationException($"Failed to load {charName} part OBJ: {partPath}");
            }

            Renderer MountPart(Transform parent, string partName, Material mat, bool castShadows = true)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(ImportPart(partName), parent);
                inst.name = $"Part_{partName}";
                inst.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                inst.transform.localScale = Vector3.one;
                Renderer first = null;
                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (first == null) first = mr;
                    var mf = mr.GetComponent<MeshFilter>();
                    int subCount = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;
                    var slots = new Material[subCount];
                    for (int i = 0; i < subCount; i++) slots[i] = mat;
                    mr.sharedMaterials = slots;
                    mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = castShadows;
                }
                return first;
            }

            Vector3 EstimateArmHandCenter(Transform armPivot, Vector3 fallback)
            {
                var mf = armPivot.GetComponentInChildren<MeshFilter>(true);
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return fallback;
                Vector3[] verts = mf.sharedMesh.vertices;
                if (verts == null || verts.Length == 0) return fallback;
                float minY = float.MaxValue;
                for (int i = 0; i < verts.Length; i++) if (verts[i].y < minY) minY = verts[i].y;
                Vector3 sum = Vector3.zero;
                int count = 0;
                for (int i = 0; i < verts.Length; i++)
                {
                    if (verts[i].y <= minY + 0.055f)
                    {
                        sum += verts[i];
                        count++;
                    }
                }
                return count > 0 ? (sum / count) : fallback;
            }

            float EstimateHeadLocalMaxY(Transform headPivot)
            {
                float maxY = 0.50f;
                foreach (var mf in headPivot.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    Vector3 localTop = new Vector3(0f, mf.sharedMesh.bounds.max.y, 0f);
                    float top = headPivot.InverseTransformPoint(mf.transform.TransformPoint(localTop)).y;
                    if (top > maxY) maxY = top;
                }
                return maxY;
            }

            GameObject CreatePropMount(Transform socket, string propName, Mesh meshAsset, Vector3 localScale, bool defaultActive)
            {
                var propGo = new GameObject(propName);
                propGo.transform.SetParent(socket, false);
                propGo.transform.localScale = localScale;
                var mf = propGo.AddComponent<MeshFilter>();
                mf.sharedMesh = meshAsset;
                var mr = propGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = propMasterMat;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                propGo.SetActive(defaultActive);
                return propGo;
            }

            Renderer CreateStripQuad(Transform socket, string quadName, Material mat, Vector3 localScale, bool startEnabled)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = quadName;
                quad.transform.SetParent(socket, false);
                quad.transform.localScale = localScale;
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                var r = quad.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.enabled = startEnabled;
                return r;
            }

            string prefabPath = $"{PrefabRootDir}/Characters/PF_Unit_{charName}.prefab";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
            var root = new GameObject($"PF_Unit_{charName}");
            try
            {
                var visuals = new GameObject("Visuals").transform;
                visuals.SetParent(root.transform, false);
                var policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.Fixed;
                policy.fixedScale = Vector3.one;

                Transform MakePivot(string pivotName, Transform parent, Vector3 localPos)
                {
                    var go = new GameObject(pivotName);
                    go.transform.SetParent(parent, false);
                    go.transform.localPosition = localPos;
                    return go.transform;
                }

                // RigRoot receives 12 FPS clip rootOffsetLocal & rootEuler cleanly without interfering with Visuals' PixelPolicyNode!
                Transform rigRoot = MakePivot("RigRoot", visuals, Vector3.zero);

                // Articulated Hierarchy: TorsoPivot drives Head/Arms/Tail/Sockets; LegPivots stay under RigRoot!
                Transform torsoPivot = MakePivot("TorsoPivot", rigRoot, pTorso);
                MountPart(torsoPivot, "Torso", bodyMat, true);

                Transform headPivot = MakePivot("HeadPivot", torsoPivot, pHead - pTorso);
                MountPart(headPivot, "Head", bodyMat, true);
                MountPart(headPivot, "Hair", hairMat, true);
                MountPart(headPivot, "HeadAcc", bodyMat, true);
                Renderer faceRenderer = MountPart(headPivot, "FacePlate", faceMat, castShadows: false);

                var torsoRepel = new[] { new PixelSpringBone.SphereColliderRef(torsoPivot, new Vector3(0f, 0.08f, 0f), 0.22f) };

                // Optional spring-rigged upright ears (e.g., Buxianghuola tall bunny ears: perky bounce, minimal gravity droop!)
                if (File.Exists(Path.GetFullPath($"{dir}/Part_EarL.obj")))
                {
                    Vector3 pEarL = ParsePivot("EarL", pHead + new Vector3(-0.24f, 0.41f, 0.01f));
                    Transform earLPivot = MakePivot("EarLPivot", headPivot, pEarL - pHead);
                    MountPart(earLPivot, "EarL", bodyMat, true);
                    Vector3 tipEarL = ParseSpringTip("EarL", new Vector3(-0.08f, 0.38f, 0.06f));
                    var sbEarL = earLPivot.gameObject.AddComponent<PixelSpringBone>();
                    sbEarL.ConfigureSingleBone(earLPivot, tipEarL,
                        springStiffness: 0.42f, dampingRatio: 0.22f, gravity: 0.04f, maxConeDeg: 14f,
                        colliders: null, colliderTipRadius: 0.03f,
                        breezeAmplitude: 0.28f, breezePhase: rigPhase * 1.9f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                }
                if (File.Exists(Path.GetFullPath($"{dir}/Part_EarR.obj")))
                {
                    Vector3 pEarR = ParsePivot("EarR", pHead + new Vector3(0.24f, 0.41f, 0.01f));
                    Transform earRPivot = MakePivot("EarRPivot", headPivot, pEarR - pHead);
                    MountPart(earRPivot, "EarR", bodyMat, true);
                    Vector3 tipEarR = ParseSpringTip("EarR", new Vector3(0.08f, 0.38f, 0.06f));
                    var sbEarR = earRPivot.gameObject.AddComponent<PixelSpringBone>();
                    sbEarR.ConfigureSingleBone(earRPivot, tipEarR,
                        springStiffness: 0.42f, dampingRatio: 0.22f, gravity: 0.04f, maxConeDeg: 14f,
                        colliders: null, colliderTipRadius: 0.03f,
                        breezeAmplitude: 0.28f, breezePhase: rigPhase * 1.9f + 0.65f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                }

                // Optional spring-rigged hanging shide / ribbon charms (anchored cleanly inside ear bells!)
                if (File.Exists(Path.GetFullPath($"{dir}/Part_ShideL.obj")))
                {
                    Vector3 pShideL = ParsePivot("ShideL", pHead + new Vector3(-0.29f, 0.45f, 0f));
                    Transform shideLPivot = MakePivot("ShideLPivot", headPivot, pShideL - pHead);
                    MountPart(shideLPivot, "ShideL", bodyMat, true);
                    Vector3 tipShideL = ParseSpringTip("ShideL", new Vector3(-0.14f, -0.42f, 0.08f));
                    var sbShideL = shideLPivot.gameObject.AddComponent<PixelSpringBone>();
                    sbShideL.ConfigureSingleBone(shideLPivot, tipShideL,
                        springStiffness: 0.30f, dampingRatio: 0.21f, gravity: 0.92f, maxConeDeg: 24f,
                        colliders: torsoRepel, colliderTipRadius: 0.035f,
                        breezeAmplitude: 0.55f, breezePhase: rigPhase * 2.3f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                }
                if (File.Exists(Path.GetFullPath($"{dir}/Part_ShideR.obj")))
                {
                    Vector3 pShideR = ParsePivot("ShideR", pHead + new Vector3(0.29f, 0.45f, 0f));
                    Transform shideRPivot = MakePivot("ShideRPivot", headPivot, pShideR - pHead);
                    MountPart(shideRPivot, "ShideR", bodyMat, true);
                    Vector3 tipShideR = ParseSpringTip("ShideR", new Vector3(0.14f, -0.42f, 0.08f));
                    var sbShideR = shideRPivot.gameObject.AddComponent<PixelSpringBone>();
                    sbShideR.ConfigureSingleBone(shideRPivot, tipShideR,
                        springStiffness: 0.30f, dampingRatio: 0.21f, gravity: 0.92f, maxConeDeg: 24f,
                        colliders: torsoRepel, colliderTipRadius: 0.035f,
                        breezeAmplitude: 0.55f, breezePhase: rigPhase * 2.3f + 0.85f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                }

                float headMaxY = EstimateHeadLocalMaxY(headPivot);

                // EmotionBubbleSocket mounted cleanly above head/hair/hat
                Transform bubbleSocket = MakePivot("EmotionBubbleSocket", headPivot, new Vector3(0f, headMaxY + 0.18f, 0.04f));
                Renderer bubbleQuadR = CreateStripQuad(bubbleSocket, "EmotionBubbleQuad", bubbleMat, new Vector3(0.48f, 0.48f, 1f), false);
                var emotionBubble = bubbleSocket.gameObject.AddComponent<OverheadEmotionBubble>();
                emotionBubble.Configure(bubbleQuadR, cols: 6, rowCount: 8, phase: rigPhase);

                // OverheadItemSocket above character's head for GetItem cloth pouch showcase
                Transform overheadItemSocket = MakePivot("OverheadItemSocket", torsoPivot, new Vector3(0f, (pHead.y - pTorso.y) + headMaxY + 0.14f, 0.08f));
                GameObject overheadItemProp = CreatePropMount(overheadItemSocket, "Prop_OverheadItem", Chu2uAnimationAssetsBuilder.GetOverheadItemMesh(), Vector3.one * 1.18f, false);

                // Optional independent TwinTail pivots: supports 3-bone (Chu2u), 2-bone (Diudiu), or single-bone fallback!
                if (File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailL_0.obj")))
                {
                    bool hasL2 = File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailL_2.obj"));
                    Vector3 pL0 = ParsePivot("TwinTailL_0", pTwinTailL);
                    Vector3 pL1 = ParsePivot("TwinTailL_1", pL0 + new Vector3(-0.08f, -0.15f, -0.05f));
                    Transform twinL0 = MakePivot("TwinTailLPivot_0", headPivot, pL0 - pHead);
                    MountPart(twinL0, "TwinTailL_0", bodyMat, true);
                    Transform twinL1 = MakePivot("TwinTailLPivot_1", twinL0, pL1 - pL0);
                    MountPart(twinL1, "TwinTailL_1", bodyMat, true);

                    var sbL = twinL0.gameObject.AddComponent<PixelSpringBone>();
                    if (hasL2)
                    {
                        Vector3 pL2 = ParsePivot("TwinTailL_2", pL1 + new Vector3(-0.08f, -0.17f, -0.05f));
                        Transform twinL2 = MakePivot("TwinTailLPivot_2", twinL1, pL2 - pL1);
                        MountPart(twinL2, "TwinTailL_2", bodyMat, true);
                        Vector3 tipL2 = ParseSpringTip("TwinTailL_2", new Vector3(-0.03f, -0.13f, -0.01f));
                        sbL.ConfigureChain(
                            new[] { twinL0, twinL1, twinL2 }, tipL2,
                            springStiffness: 0.31f, dampingRatio: 0.23f, gravity: 0.85f, maxConeDeg: 32f,
                            tipScale: 0.42f, excludeRoot: false, colliders: torsoRepel, colliderTipRadius: 0.045f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                            breezeAmplitude: 0.72f, breezePhase: rigPhase * 2.1f);
                    }
                    else
                    {
                        Vector3 tipL1 = ParseSpringTip("TwinTailL_1", new Vector3(-0.05f, -0.14f, -0.02f));
                        sbL.ConfigureChain(
                            new[] { twinL0, twinL1 }, tipL1,
                            springStiffness: 0.34f, dampingRatio: 0.24f, gravity: 0.80f, maxConeDeg: 28f,
                            tipScale: 0.48f, excludeRoot: false, colliders: torsoRepel, colliderTipRadius: 0.045f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                            breezeAmplitude: 0.60f, breezePhase: rigPhase * 2.1f);
                    }
                }
                else if (File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailL.obj")))
                {
                    Transform twinL = MakePivot("TwinTailLPivot", headPivot, pTwinTailL - pHead);
                    MountPart(twinL, "TwinTailL", bodyMat, true);
                    Vector3 tipL = ParseSpringTip("TwinTailL", new Vector3(-0.22f, -0.47f, -0.11f));
                    var sbL = twinL.gameObject.AddComponent<PixelSpringBone>();
                    sbL.ConfigureSingleBone(twinL, tipL, springStiffness: 0.34f, dampingRatio: 0.24f, gravity: 0.85f, maxConeDeg: 32f,
                        colliders: torsoRepel, colliderTipRadius: 0.045f, breezeAmplitude: 0.65f, breezePhase: rigPhase * 2.1f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                }

                if (File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailR_0.obj")))
                {
                    bool hasR2 = File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailR_2.obj"));
                    Vector3 pR0 = ParsePivot("TwinTailR_0", pTwinTailR);
                    Vector3 pR1 = ParsePivot("TwinTailR_1", pR0 + new Vector3(0.08f, -0.15f, -0.05f));
                    Transform twinR0 = MakePivot("TwinTailRPivot_0", headPivot, pR0 - pHead);
                    MountPart(twinR0, "TwinTailR_0", bodyMat, true);
                    Transform twinR1 = MakePivot("TwinTailRPivot_1", twinR0, pR1 - pR0);
                    MountPart(twinR1, "TwinTailR_1", bodyMat, true);

                    var sbR = twinR0.gameObject.AddComponent<PixelSpringBone>();
                    if (hasR2)
                    {
                        Vector3 pR2 = ParsePivot("TwinTailR_2", pR1 + new Vector3(0.08f, -0.17f, -0.05f));
                        Transform twinR2 = MakePivot("TwinTailRPivot_2", twinR1, pR2 - pR1);
                        MountPart(twinR2, "TwinTailR_2", bodyMat, true);
                        Vector3 tipR2 = ParseSpringTip("TwinTailR_2", new Vector3(0.03f, -0.13f, -0.01f));
                        sbR.ConfigureChain(
                            new[] { twinR0, twinR1, twinR2 }, tipR2,
                            springStiffness: 0.31f, dampingRatio: 0.23f, gravity: 0.85f, maxConeDeg: 32f,
                            tipScale: 0.42f, excludeRoot: false, colliders: torsoRepel, colliderTipRadius: 0.045f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                            breezeAmplitude: 0.72f, breezePhase: rigPhase * 2.1f + 0.9f);
                    }
                    else
                    {
                        Vector3 tipR1 = ParseSpringTip("TwinTailR_1", new Vector3(0.05f, -0.14f, -0.02f));
                        sbR.ConfigureChain(
                            new[] { twinR0, twinR1 }, tipR1,
                            springStiffness: 0.34f, dampingRatio: 0.24f, gravity: 0.80f, maxConeDeg: 28f,
                            tipScale: 0.48f, excludeRoot: false, colliders: torsoRepel, colliderTipRadius: 0.045f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                            breezeAmplitude: 0.60f, breezePhase: rigPhase * 2.1f + 0.9f);
                    }
                }
                else if (File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailR.obj")))
                {
                    Transform twinR = MakePivot("TwinTailRPivot", headPivot, pTwinTailR - pHead);
                    MountPart(twinR, "TwinTailR", bodyMat, true);
                    Vector3 tipR = ParseSpringTip("TwinTailR", new Vector3( 0.22f, -0.47f, -0.12f));
                    var sbR = twinR.gameObject.AddComponent<PixelSpringBone>();
                    sbR.ConfigureSingleBone(twinR, tipR, springStiffness: 0.34f, dampingRatio: 0.24f, gravity: 0.85f, maxConeDeg: 32f,
                        colliders: torsoRepel, colliderTipRadius: 0.045f, breezeAmplitude: 0.65f, breezePhase: rigPhase * 2.1f + 0.9f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                }

                GameObject MountWeaponDefinition(Transform socket, string propName, WeaponDefinition def, Mesh fallbackMesh)
                {
                    if (def == null && fallbackMesh == null) return null;
                    GameObject propGo;
                    if (def != null && def.weaponPrefab != null)
                    {
                        propGo = (GameObject)PrefabUtility.InstantiatePrefab(def.weaponPrefab, socket);
                        propGo.name = $"{propName}_{def.weaponId}";
                        propGo.transform.localPosition = def.localPositionOffset;
                        propGo.transform.localRotation = Quaternion.Euler(def.localEulerOffset);
                        propGo.transform.localScale = def.localScale == Vector3.zero ? Vector3.one : def.localScale;
                        // Bind every dynamic weapon spring chain (e.g. KaguraSuzu 5-color ribbons!) to character root floor plane!
                        foreach (var sb in propGo.GetComponentsInChildren<PixelSpringBone>(true))
                        {
                            sb.ConfigureFloorCollision(true, root.transform, sb.FloorPlaneY);
                        }
                        propGo.SetActive(false);
                        return propGo;
                    }
                    Mesh chosenMesh = def?.fallbackMesh != null ? def.fallbackMesh : fallbackMesh;
                    if (chosenMesh == null) return null;
                    return CreatePropMount(socket, propName, chosenMesh, Vector3.one, false);
                }

                CharacterWeaponCatalog weaponCatalog = Chu2uSignatureWeaponsBuilder.LoadOrBuildCatalog();
                weaponCatalog.TryResolveForCharacter(charName, srcChar, out WeaponDefinition rightWeaponDef, out WeaponDefinition leftWeaponDef);

                Transform armLPivot = MakePivot("ArmLPivot", torsoPivot, pArmL - pTorso);
                MountPart(armLPivot, "ArmL", bodyMat, true);
                Vector3 handLManifest = ParseVec3InBlock("sockets_local_unity_lh", "HandL", Vector3.zero);
                Vector3 handLOffset = handLManifest != Vector3.zero
                    ? handLManifest
                    : EstimateArmHandCenter(armLPivot, new Vector3(-0.11f, -0.15f, 0.02f));
                Transform handLSocket = MakePivot("HandLSocket", armLPivot, handLOffset);
                handLSocket.localRotation = Quaternion.Euler(0f, -16f, 0f);
                // Keep HandLSocket cleanly empty by default (Guard projects a forward Force-Field Barrier VFX instead of a physical shield!)
                GameObject handLProp = MountWeaponDefinition(handLSocket, "Prop_HandL", leftWeaponDef, null);

                Transform armRPivot = MakePivot("ArmRPivot", torsoPivot, pArmR - pTorso);
                MountPart(armRPivot, "ArmR", bodyMat, true);
                Vector3 handRManifest = ParseVec3InBlock("sockets_local_unity_lh", "HandR", Vector3.zero);
                Vector3 handROffset = handRManifest != Vector3.zero
                    ? handRManifest
                    : EstimateArmHandCenter(armRPivot, new Vector3(0.11f, -0.15f, 0.02f));
                Transform handRSocket = MakePivot("HandRSocket", armRPivot, handROffset);
                handRSocket.localRotation = Quaternion.Euler(68f, 0f, 0f);
                GameObject handRProp = MountWeaponDefinition(handRSocket, "Prop_HandR", rightWeaponDef, Chu2uAnimationAssetsBuilder.GetCharacterWeaponMesh(srcChar));

                Transform tailPivot = null;
                var tailRepel = new[] { new PixelSpringBone.SphereColliderRef(torsoPivot, new Vector3(0f, 0.10f, 0.04f), 0.16f) };
                if (hasTail && File.Exists(Path.GetFullPath($"{dir}/Part_Tail_0.obj")))
                {
                    Vector3 pT0 = ParsePivot("Tail_0", pTail);
                    Vector3 pT1 = ParsePivot("Tail_1", pT0 + new Vector3(-0.12f, -0.08f, -0.18f));
                    Transform tailParent = tailAsBackHair ? headPivot : torsoPivot;
                    Vector3 tailParentWorld = tailAsBackHair ? pHead : pTorso;
                    tailPivot = MakePivot("TailPivot", tailParent, pT0 - tailParentWorld);
                    MountPart(tailPivot, "Tail_0", bodyMat, true);
                    Transform tail1Pivot = MakePivot("TailPivot_1", tailPivot, pT1 - pT0);
                    MountPart(tail1Pivot, "Tail_1", bodyMat, true);

                    Vector3 tipT1 = ParseSpringTip("Tail_1", Vector3.zero);
                    var sbTail = tailPivot.gameObject.AddComponent<PixelSpringBone>();
                    if (tailAsBackHair)
                    {
                        // Full flowing back-hair curtain below back-of-skull: BOTH Tail_0 and Tail_1 sway smoothly
                        // as a unified 2-bone chain (deeply tucked 10cm inside Part_Hair skull cap -> lively swing, ZERO gap!)
                        sbTail.ConfigureChain(
                            new[] { tailPivot, tail1Pivot }, tipT1,
                            springStiffness: 0.34f, dampingRatio: 0.28f, gravity: 0.95f, maxConeDeg: 18f,
                            tipScale: 0.52f, excludeRoot: false, colliders: torsoRepel, colliderTipRadius: 0.055f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                            breezeAmplitude: 0.48f, breezePhase: rigPhase * 2.1f);
                    }
                    else
                    {
                        sbTail.ConfigureChain(
                            new[] { tailPivot, tail1Pivot }, tipT1,
                            springStiffness: 0.25f, dampingRatio: 0.21f, gravity: 0.12f, maxConeDeg: 40f,
                            tipScale: 0.46f, excludeRoot: false, colliders: tailRepel, colliderTipRadius: 0.035f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                            breezeAmplitude: 0.90f, breezePhase: rigPhase * 2.5f + 1.3f);
                    }
                }
                else if (hasTail && File.Exists(Path.GetFullPath($"{dir}/Part_Tail.obj")))
                {
                    tailPivot = MakePivot("TailPivot", torsoPivot, pTail - pTorso);
                    MountPart(tailPivot, "Tail", bodyMat, true);
                    Vector3 tailTip = ParseSpringTip("Tail", Vector3.zero);
                    var sbTail = tailPivot.gameObject.AddComponent<PixelSpringBone>();
                    sbTail.ConfigureSingleBone(tailPivot, tailTip, springStiffness: 0.26f, dampingRatio: 0.22f, gravity: 0.10f, maxConeDeg: 40f,
                        colliders: tailRepel, colliderTipRadius: 0.035f, breezeAmplitude: 0.90f, breezePhase: rigPhase * 2.5f + 1.3f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                }

                Transform legLPivot = MakePivot("LegLPivot", rigRoot, pLegL);
                MountPart(legLPivot, "LegL", bodyMat, true);
                Transform legRPivot = MakePivot("LegRPivot", rigRoot, pLegR);
                MountPart(legRPivot, "LegR", bodyMat, true);

                // Forward-locked non-billboarded Slash arc aligned strictly to right-to-left diagonal weapon sweep!
                Transform slashSocket = MakePivot("SlashVfxSocket", rigRoot, new Vector3(0.02f, 0.54f, 0.44f));
                slashSocket.localRotation = Quaternion.Euler(42f, 0f, 20f);
                Renderer slashQuadR = CreateStripQuad(slashSocket, "SlashVfxQuad", slashMat, new Vector3(1.16f, 1.16f, 1f), false);
                var slashPlayer = slashSocket.gameObject.AddComponent<PixelVfxStripPlayer>();
                slashPlayer.Configure(slashQuadR, cols: 6, rowCount: 1, billboard: false);

                Transform actionVfxSocket = MakePivot("ActionVfxSocket", rigRoot, new Vector3(0f, 0.22f, 0.12f));
                Renderer actionQuadR = CreateStripQuad(actionVfxSocket, "ActionVfxQuad", actionVfxMat, new Vector3(0.84f, 0.84f, 1f), false);
                var actionPlayer = actionVfxSocket.gameObject.AddComponent<PixelVfxStripPlayer>();
                actionPlayer.Configure(actionQuadR, cols: 6, rowCount: 3, billboard: true);

                // Grounded Magic Circle & Surrounding Rising 3D Aura Cylinder (sibling to RigRoot so always planted at floor Y!)
                Transform groundVfxAnchor = MakePivot("GroundVfxAnchor", visuals, Vector3.zero);
                Transform groundMagicSocket = MakePivot("GroundMagicSocket", groundVfxAnchor, new Vector3(0f, 0.035f, 0f));
                Renderer groundMagicQuadR = CreateStripQuad(groundMagicSocket, "GroundMagicQuad", groundMagicMat, new Vector3(2.04f, 2.04f, 1f), false);
                groundMagicQuadR.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var groundMagicPlayer = groundMagicSocket.gameObject.AddComponent<PixelVfxStripPlayer>();
                groundMagicPlayer.Configure(groundMagicQuadR, cols: 6, rowCount: 3, billboard: false);

                Transform auraCylSocket = MakePivot("AuraCylinderSocket", groundVfxAnchor, new Vector3(0f, 0.02f, 0f));
                var auraCylGo = new GameObject("AuraCylinderVfx");
                auraCylGo.transform.SetParent(auraCylSocket, false);
                var auraMf = auraCylGo.AddComponent<MeshFilter>();
                auraMf.sharedMesh = Chu2uAnimationAssetsBuilder.GetAuraCylinderMesh();
                var auraMr = auraCylGo.AddComponent<MeshRenderer>();
                auraMr.sharedMaterial = auraCylinderMat;
                auraMr.shadowCastingMode = ShadowCastingMode.Off;
                auraMr.receiveShadows = false;
                auraMr.enabled = false;
                var auraCylPlayer = auraCylSocket.gameObject.AddComponent<PixelVfxStripPlayer>();
                auraCylPlayer.Configure(auraMr, cols: 6, rowCount: 3, billboard: false);

                // Forward curved holographic Force-Field Barrier VFX for two-handed Guard stance!
                PixelVfxStripPlayer guardBarrierPlayer = null;
                if (guardBarrierMat != null)
                {
                    Transform guardSocket = MakePivot("GuardBarrierSocket", rigRoot, Vector3.zero);
                    var guardGo = new GameObject("GuardBarrierVfx");
                    guardGo.transform.SetParent(guardSocket, false);
                    var guardMf = guardGo.AddComponent<MeshFilter>();
                    guardMf.sharedMesh = Chu2uAnimationAssetsBuilder.GetGuardBarrierMesh();
                    var guardMr = guardGo.AddComponent<MeshRenderer>();
                    guardMr.sharedMaterial = guardBarrierMat;
                    guardMr.shadowCastingMode = ShadowCastingMode.Off;
                    guardMr.receiveShadows = false;
                    guardMr.enabled = false;
                    guardBarrierPlayer = guardSocket.gameObject.AddComponent<PixelVfxStripPlayer>();
                    guardBarrierPlayer.Configure(guardMr, cols: 4, rowCount: 1, billboard: false);
                }

                var rig = root.AddComponent<ChibiArticulatedRig>();
                rig.Configure(torsoPivot, headPivot, armLPivot, armRPivot, legLPivot, legRPivot, faceRenderer, phase: rigPhase, tail: tailAsBackHair ? null : tailPivot);
                rig.ConfigureSocketsAndTheater(
                    charName, rigRoot, sharedAnimLibrary, charOverrides,
                    handRSocket, handLSocket, overheadItemSocket, bubbleSocket,
                    handRProp, handLProp, overheadItemProp,
                    emotionBubble, slashPlayer, actionPlayer);
                rig.ConfigureGroundAndAuraVfx(groundVfxAnchor, groundMagicPlayer, auraCylPlayer, guardBarrierPlayer);
                if (rightWeaponDef != null)
                {
                    rig.ConfigureWeaponProfile(
                        rightWeaponDef.weaponId,
                        leftWeaponDef != null ? leftWeaponDef.weaponId : "",
                        rightWeaponDef.slashTintColor,
                        rightWeaponDef.sfxTag,
                        rightWeaponDef.showDuringVictory);
                }

                // Soft translucent grounding contact AO quad
                var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
                shadow.name = "ContactShadow";
                shadow.transform.SetParent(root.transform, false);
                shadow.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shadow.transform.localScale = new Vector3(0.62f, 0.54f, 1f);
                Object.DestroyImmediate(shadow.GetComponent<Collider>());
                var sr = shadow.GetComponent<Renderer>();
                sr.sharedMaterial = shadowMaterial;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                sr.receiveShadows = false;

                if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                    throw new System.InvalidOperationException($"Failed to save articulated prefab: {prefabPath}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject ImportCharacterModel(string name)
        {
            string path = $"{CharacterArtDir}/{name}.obj";
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                throw new System.InvalidOperationException($"Missing character OBJ importer: {path}");

            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.generateSecondaryUV = false;
            importer.isReadable = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            // OBJ vertices are authored in meters and include vertex normals.
            importer.globalScale = 1f;
            importer.useFileScale = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path)
                ?? throw new System.InvalidOperationException($"Missing imported character model: {path}");
        }

        private static Material CharacterMaterial(string name, string shaderName, string textureName)
        {
            string texturePath = $"{CharacterArtDir}/{textureName}.png";
            Texture2D texture = ImportPixelTexture(texturePath, TextureWrapMode.Clamp, false);
            string path = $"{PaletteMatDir}/{name}.mat";
            Shader shader = Shader.Find(shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            return material;
        }

        internal static Texture2D ImportPixelTexture(string path, TextureWrapMode wrap, bool hasAlpha)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new System.InvalidOperationException($"Missing pixel texture importer: {path}");

            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = wrap;
            importer.sRGBTexture = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = hasAlpha;
            var web = importer.GetPlatformTextureSettings("WebGL");
            if (web.overridden)
            {
                web.overridden = false;
                importer.SetPlatformTextureSettings(web);
            }
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void UpdateCharacterPrefab(string folder, string name, GameObject model, Material material,
            Material shadowMaterial, bool hero, float phase)
        {
            string path = $"{PrefabRootDir}/{folder}/{name}.prefab";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var root = existing ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
            try
            {
                Transform visuals = root.transform.Find("Visuals");
                if (visuals == null)
                {
                    visuals = new GameObject("Visuals").transform;
                    visuals.SetParent(root.transform, false);
                }
                if (!visuals.TryGetComponent<PixelPolicyNode>(out var policy))
                    policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                policy.rotationMode = PixelRotationMode.Quantized16Dir;
                policy.scaleMode = PixelScaleMode.DiscreteLevels;
                policy.scaleLevels = new[] { .93f, 1f, 1.07f };

                // Preserve the existing root, bounce bindings and shadow. Replace only the model under Visuals.
                for (int i = visuals.childCount - 1; i >= 0; i--)
                {
                    var child = visuals.GetChild(i);
                    if (child.name != "ContactShadow" && child.name != "FootDropShadow")
                        Object.DestroyImmediate(child.gameObject);
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, visuals);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                instance.transform.localScale = Vector3.one;
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    var slots = new Material[mesh.subMeshCount];
                    for (int i = 0; i < slots.Length; i++) slots[i] = material;
                    renderer.sharedMaterials = slots;
                }

                if (root.GetComponent<ProceduralBounceMotion>() == null)
                {
                    var motion = root.AddComponent<ProceduralBounceMotion>();
                    if (hero) motion.Configure(visuals, 2.4f, 0.03f, 0.02f, 2f, phase);
                    else motion.Configure(visuals, 3f, 0.08f, 0.06f, 4.5f, phase);
                }

                // Always refresh ContactShadow into a subtle translucent flat quad (eliminates old opaque black cylinder & depth-outline ring!)
                foreach (Transform parentT in new[] { root.transform, visuals })
                {
                    for (int i = parentT.childCount - 1; i >= 0; i--)
                    {
                        var child = parentT.GetChild(i);
                        if (child.name == "ContactShadow" || child.name == "FootDropShadow")
                            Object.DestroyImmediate(child.gameObject);
                    }
                }
                var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
                shadow.name = "ContactShadow";
                shadow.transform.SetParent(root.transform, false);
                shadow.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shadow.transform.localScale = hero ? new Vector3(0.62f, 0.54f, 1f) : new Vector3(0.54f, 0.48f, 1f);
                Object.DestroyImmediate(shadow.GetComponent<Collider>());
                var shadowRend = shadow.GetComponent<Renderer>();
                shadowRend.sharedMaterial = shadowMaterial;
                shadowRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                shadowRend.receiveShadows = false;

                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                    throw new System.InvalidOperationException($"Failed to save character prefab: {path}");
            }
            finally
            {
                if (existing) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }
    }
}
