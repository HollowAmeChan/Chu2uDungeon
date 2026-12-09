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
            UpdateCharacterPrefab("Characters", "PF_Unit_Chu2u", heroModel, heroMaterial, mats.FootShadow, true, 0f);

            BuildCosmicCatSolidJellyPrefabs(mats.FootShadow);
            BuildKomatsuMidoriArticulatedPrefab(mats.FootShadow);
            BuildSumireArticulatedPrefab(mats.FootShadow);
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

        public static void RebuildKomatsuMidoriPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildKomatsuMidoriArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildSumirePrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildSumireArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private static void BuildKomatsuMidoriArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("KomatsuMidori", shadowMaterial, hasTail: false, rigPhase: 0.4f);
        }

        private static void BuildSumireArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Sumire", shadowMaterial, hasTail: true, rigPhase: 0.7f);
        }

        private static void BuildArticulatedChibiPrefab(string charName, Material shadowMaterial, bool hasTail, float rigPhase)
        {
            string dir = $"{CharacterArtDir}/{charName}";
            string manifestFullPath = Path.GetFullPath(dir + "/rig_manifest.json");
            if (!File.Exists(manifestFullPath)) return;

            Texture2D paletteTex = ImportPixelTexture($"{dir}/Tex_{charName}_Palette.png", TextureWrapMode.Clamp, false);
            Texture2D faceTex = ImportPixelTexture($"{dir}/Tex_Face_{charName}_Sheet.png", TextureWrapMode.Clamp, true);

            Shader toonShader = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader = Shader.Find("Chu2u/PixelFacePlate");
            if (toonShader == null || faceShader == null)
                throw new System.InvalidOperationException($"Missing Chu2u/PixelToonLit or Chu2u/PixelFacePlate shader for {charName} prefab.");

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
                EditorUtility.SetDirty(mat);
                return mat;
            }

            Material bodyMat = MakeChibiToon($"M_{charName}_Palette", 0);
            Material hairMat = MakeChibiToon($"M_{charName}_Hair", 4); // Writes Stencil Ref 4 for Eyes-Through-Hair!

            string faceMatPath = $"{PaletteMatDir}/M_{charName}_FacePlate.mat";
            var faceMat = AssetDatabase.LoadAssetAtPath<Material>(faceMatPath);
            if (faceMat == null) { faceMat = new Material(faceShader); AssetDatabase.CreateAsset(faceMat, faceMatPath); }
            else { faceMat.shader = faceShader; }
            faceMat.SetTexture("_BaseMap", faceTex);
            faceMat.SetColor("_BaseColor", Color.white);
            faceMat.SetFloat("_Cols", 4f);
            faceMat.SetFloat("_Rows", 2f);
            faceMat.SetFloat("_ExprIndex", 0f);
            faceMat.SetFloat("_EyeMaskMinY", 0.42f);
            faceMat.SetFloat("_OverHairAlpha", 0.72f);
            faceMat.SetFloat("_AlphaCutoff", 0.15f);
            EditorUtility.SetDirty(faceMat);

            // Parse exact Unity LH pivots from rig_manifest.json (fallback to verified measurements if regex misses)
            string json = File.ReadAllText(manifestFullPath);
            Vector3 ParsePivot(string key, Vector3 fallback)
            {
                int blockIdx = json.IndexOf("\"pivots_unity_lh\"", System.StringComparison.Ordinal);
                if (blockIdx < 0) return fallback;
                int keyIdx = json.IndexOf($"\"{key}\"", blockIdx, System.StringComparison.Ordinal);
                if (keyIdx < 0) return fallback;
                int open = json.IndexOf('[', keyIdx);
                int close = open >= 0 ? json.IndexOf(']', open) : -1;
                if (open < 0 || close < 0) return fallback;
                string[] nums = json.Substring(open + 1, close - open - 1).Split(',');
                if (nums.Length < 3) return fallback;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (float.TryParse(nums[0].Trim(), System.Globalization.NumberStyles.Float, inv, out float x) &&
                    float.TryParse(nums[1].Trim(), System.Globalization.NumberStyles.Float, inv, out float y) &&
                    float.TryParse(nums[2].Trim(), System.Globalization.NumberStyles.Float, inv, out float z))
                    return new Vector3(x, y, z);
                return fallback;
            }

            Vector3 pTorso = ParsePivot("Torso", new Vector3(0f, 0.333f, 0f));
            Vector3 pHead  = ParsePivot("Head",  new Vector3(0f, 0.631f, 0f));
            Vector3 pArmL  = ParsePivot("ArmL",  new Vector3(-0.147f, 0.493f, 0.009f));
            Vector3 pArmR  = ParsePivot("ArmR",  new Vector3( 0.141f, 0.495f, 0.009f));
            Vector3 pLegL  = ParsePivot("LegL",  new Vector3(-0.095f, 0.338f, 0.022f));
            Vector3 pLegR  = ParsePivot("LegR",  new Vector3( 0.073f, 0.343f, 0.022f));
            Vector3 pTail  = ParsePivot("Tail",  new Vector3(-0.061f, 0.502f, 0.003f));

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

                // Articulated Hierarchy: TorsoPivot drives Head/Arms/Tail; LegPivots stay grounded under Visuals!
                Transform torsoPivot = MakePivot("TorsoPivot", visuals, pTorso);
                MountPart(torsoPivot, "Torso", bodyMat, true);

                Transform headPivot = MakePivot("HeadPivot", torsoPivot, pHead - pTorso);
                MountPart(headPivot, "Head", bodyMat, true);
                MountPart(headPivot, "Hair", hairMat, true);
                MountPart(headPivot, "HeadAcc", bodyMat, true);
                Renderer faceRenderer = MountPart(headPivot, "FacePlate", faceMat, castShadows: false);

                Transform armLPivot = MakePivot("ArmLPivot", torsoPivot, pArmL - pTorso);
                MountPart(armLPivot, "ArmL", bodyMat, true);
                Transform armRPivot = MakePivot("ArmRPivot", torsoPivot, pArmR - pTorso);
                MountPart(armRPivot, "ArmR", bodyMat, true);

                Transform tailPivot = null;
                if (hasTail && File.Exists(Path.GetFullPath($"{dir}/Part_Tail.obj")))
                {
                    tailPivot = MakePivot("TailPivot", torsoPivot, pTail - pTorso);
                    MountPart(tailPivot, "Tail", bodyMat, true);
                }

                Transform legLPivot = MakePivot("LegLPivot", visuals, pLegL);
                MountPart(legLPivot, "LegL", bodyMat, true);
                Transform legRPivot = MakePivot("LegRPivot", visuals, pLegR);
                MountPart(legRPivot, "LegR", bodyMat, true);

                var rig = root.AddComponent<ChibiArticulatedRig>();
                rig.Configure(torsoPivot, headPivot, armLPivot, armRPivot, legLPivot, legRPivot, faceRenderer, phase: rigPhase, tail: tailPivot);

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
