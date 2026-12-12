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
            BuildHazelArticulatedPrefab(mats.FootShadow);
            BuildHazelSchoolArticulatedPrefab(mats.FootShadow);
            BuildHazelChefArticulatedPrefab(mats.FootShadow);
            BuildHazelWhiteDressArticulatedPrefab(mats.FootShadow);
            BuildIzayoiArticulatedPrefab(mats.FootShadow);
            BuildMizukiArticulatedPrefab(mats.FootShadow);
            BuildMizukiWitchArticulatedPrefab(mats.FootShadow);
            BuildMizukiJiraiArticulatedPrefab(mats.FootShadow);
            BuildLikoArticulatedPrefab(mats.FootShadow);
            BuildKloaArticulatedPrefab(mats.FootShadow);
            BuildKuonReiArticulatedPrefab(mats.FootShadow);
            BuildXiaoReiArticulatedPrefab(mats.FootShadow);
            BuildKioiArticulatedPrefab(mats.FootShadow);
            BuildXiaoKioiArticulatedPrefab(mats.FootShadow);
            BuildMofuArticulatedPrefab(mats.FootShadow);
            BuildNoriArticulatedPrefab(mats.FootShadow);
            BuildMeiArticulatedPrefab(mats.FootShadow);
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

        [MenuItem("Chu2u/Art/Rebuild Lvdong Mascot Prefabs")]
        public static void RebuildLvdongPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildLvdongPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct LvdongVariantPreset
        {
            public readonly string Variant;
            public readonly Color BaseColor, CoreTint, ShadowTint, InnerFresnel, RimColor, MatCapTint, FxTint;
            public readonly LvdongExpression DefaultExpr;

            public LvdongVariantPreset(
                string variant, Color baseColor, Color coreTint, Color shadowTint,
                Color innerFresnel, Color rimColor, Color matCapTint, Color fxTint, LvdongExpression defaultExpr)
            {
                Variant = variant; BaseColor = baseColor; CoreTint = coreTint; ShadowTint = shadowTint;
                InnerFresnel = innerFresnel; RimColor = rimColor; MatCapTint = matCapTint; FxTint = fxTint;
                DefaultExpr = defaultExpr;
            }
        }

        private static void BuildLvdongPrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/Lvdong";
            string manifestPath = Path.GetFullPath($"{rootDir}/rig_manifest.json");
            if (!File.Exists(manifestPath))
                throw new System.InvalidOperationException("Missing Lvdong rig_manifest.json.");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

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

            GameObject ImportPart(string partName)
            {
                string assetPath = $"{rootDir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Lvdong part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Lvdong part OBJ: {assetPath}");
            }

            GameObject bodyPart  = ImportPart("Body");
            GameObject earLPart  = ImportPart("EarL");
            GameObject earRPart  = ImportPart("EarR");
            GameObject armLPart  = ImportPart("ArmL");
            GameObject armRPart  = ImportPart("ArmR");
            GameObject tailPart  = ImportPart("Tail");
            GameObject cakePart  = ImportPart("CrownCake");
            GameObject facePart  = ImportPart("FacePlate");
            GameObject fxPart    = ImportPart("EmotionFX");

            Texture2D matCapTex = ImportSmoothTexture($"{CharacterArtDir}/CosmicCat/Tex_MatCap_SolidJelly.png");
            Texture2D fxTex     = ImportPixelTexture($"{rootDir}/Tex_Lvdong_JellySparkFX.png", TextureWrapMode.Clamp, true);

            Shader jellyShader = Shader.Find("Chu2u/LvdongSolidJelly");
            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (jellyShader == null || toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Lvdong shaders (LvdongSolidJelly / PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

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

            string mJson = File.ReadAllText(manifestPath);
            Vector3 earLPos = ReadVec3(mJson, "EarL",      new Vector3(-0.092f, 0.475f,  0.008f));
            Vector3 earRPos = ReadVec3(mJson, "EarR",      new Vector3( 0.090f, 0.475f,  0.008f));
            Vector3 armLPos = ReadVec3(mJson, "ArmL",      new Vector3(-0.101f, 0.249f, -0.003f));
            Vector3 armRPos = ReadVec3(mJson, "ArmR",      new Vector3( 0.101f, 0.249f, -0.003f));
            Vector3 tailPos = ReadVec3(mJson, "Tail",      new Vector3( 0.000f, 0.090f, -0.126f));
            Vector3 cakePos = ReadVec3(mJson, "CrownCake", new Vector3( 0.000f, 0.514f,  0.020f));
            Vector3 fxPos   = ReadVec3(mJson, "EmotionFX", new Vector3( 0.000f, 0.756f,  0.000f));

            Material LoadOrCreateMat(string matName, Shader sh)
            {
                string p = $"{PaletteMatDir}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = sh; }
                return m;
            }

            var presets = new[]
            {
                // Primary Hazel Fan Mascot: Uniform emerald-mint solid jelly (NO belly fade!) with lush multi-layer Fresnel optics!
                new LvdongVariantPreset(
                    "EmeraldMint",
                    baseColor:    new Color(0.24f, 0.80f, 0.44f, 1f),
                    coreTint:     new Color(0.14f, 0.62f, 0.34f, 1f),
                    shadowTint:   new Color(0.56f, 0.82f, 0.78f, 1f),
                    innerFresnel: new Color(0.58f, 0.99f, 0.64f, 1f),
                    rimColor:     new Color(0.92f, 1.00f, 0.94f, 1f),
                    matCapTint:   new Color(0.92f, 1.00f, 0.95f, 1f),
                    fxTint:       new Color(0.68f, 1.00f, 0.76f, 1f),
                    defaultExpr:  LvdongExpression.Idle),
                new LvdongVariantPreset(
                    "YuzuSoda",
                    baseColor:    new Color(0.60f, 0.88f, 0.28f, 1f),
                    coreTint:     new Color(0.42f, 0.72f, 0.16f, 1f),
                    shadowTint:   new Color(0.70f, 0.84f, 0.66f, 1f),
                    innerFresnel: new Color(0.90f, 1.00f, 0.54f, 1f),
                    rimColor:     new Color(0.98f, 1.00f, 0.90f, 1f),
                    matCapTint:   new Color(1.00f, 1.00f, 0.92f, 1f),
                    fxTint:       new Color(0.96f, 1.00f, 0.62f, 1f),
                    defaultExpr:  LvdongExpression.Happy),
                new LvdongVariantPreset(
                    "BerryGelatoBoss",
                    baseColor:    new Color(0.92f, 0.36f, 0.54f, 1f),
                    coreTint:     new Color(0.74f, 0.20f, 0.38f, 1f),
                    shadowTint:   new Color(0.76f, 0.66f, 0.82f, 1f),
                    innerFresnel: new Color(1.00f, 0.68f, 0.80f, 1f),
                    rimColor:     new Color(1.00f, 0.94f, 0.96f, 1f),
                    matCapTint:   new Color(1.00f, 0.95f, 0.97f, 1f),
                    fxTint:       new Color(1.00f, 0.74f, 0.86f, 1f),
                    defaultExpr:  LvdongExpression.Battle),
            };

            for (int i = 0; i < presets.Length; i++)
            {
                var p = presets[i];

                // 1. Uniform Fresnel-driven Solid Jelly Material for Bunny Body (Profile 0.50: Luminous Pale-White Jelly Silhouette, 0 Internal Lines!)
                Material jellyMat = LoadOrCreateMat($"M_Lvdong_{p.Variant}_Jelly", jellyShader);
                jellyMat.SetTexture("_MatCapTex", matCapTex);
                jellyMat.SetColor("_BaseColor", p.BaseColor);
                jellyMat.SetColor("_CoreTint", p.CoreTint);
                jellyMat.SetFloat("_CoreDepthStrength", 0.38f);
                jellyMat.SetColor("_ShadowTint", p.ShadowTint);
                jellyMat.SetColor("_InnerFresnelColor", p.InnerFresnel);
                jellyMat.SetFloat("_InnerFresnelPower", 1.60f);
                jellyMat.SetFloat("_InnerFresnelStrength", 0.68f);
                jellyMat.SetColor("_RimColor", p.RimColor);
                jellyMat.SetFloat("_RimPower", 2.55f);
                jellyMat.SetFloat("_RimThreshold", 0.32f);
                jellyMat.SetFloat("_RimFeather", 0.11f);
                jellyMat.SetFloat("_RimStrength", 0.64f);
                jellyMat.SetFloat("_MatCapStrength", 0.70f);
                jellyMat.SetColor("_MatCapColor", p.MatCapTint);
                jellyMat.SetFloat("_DotStrength", 0.0f);
                jellyMat.SetFloat("_DotScale", 14.0f);
                jellyMat.SetFloat("_Visibility", 1f);
                jellyMat.SetFloat("_InternalOutlineMask", 0.50f);
                jellyMat.SetFloat("_StencilRef", 0f);
                EditorUtility.SetDirty(jellyMat);

                if (p.Variant == "EmeraldMint")
                {
                    Material cmpMat = LoadOrCreateMat("M_Lvdong_EmeraldMint_Outline00", jellyShader);
                    cmpMat.CopyPropertiesFromMaterial(jellyMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                // 2. Opaque Pure-Color Pixel Toon Material for Crown Cake Topper (Profile 0.25: Soft Chromatic Silhouette, Crisp Layering over Jelly!)
                Texture2D cakePalTex = ImportPixelTexture($"{rootDir}/Tex_Lvdong_{p.Variant}_CakePalette.png", TextureWrapMode.Clamp, false);
                Material cakeMat = LoadOrCreateMat($"M_Lvdong_{p.Variant}_CrownCake", toonShader);
                cakeMat.SetTexture("_BaseMap", cakePalTex);
                cakeMat.SetColor("_BaseColor", Color.white);
                cakeMat.SetColor("_ShadowTint", new Color(0.76f, 0.78f, 0.88f, 1f));
                cakeMat.SetFloat("_OutlineWidth", 0f);
                cakeMat.SetFloat("_Visibility", 1f);
                cakeMat.SetFloat("_DitherFade", 1f);
                cakeMat.SetFloat("_EnableSphereDither", 0f);
                cakeMat.SetFloat("_StencilRef", 0f);
                cakeMat.SetFloat("_InternalOutlineMask", 0.25f);
                cakeMat.SetFloat("_Cull", 2f);
                EditorUtility.SetDirty(cakeMat);

                // 3. Matte No-Highlight FacePlate Material (Deep non-black eyes + blush + cute cat mouth)
                Texture2D faceTex = ImportPixelTexture($"{rootDir}/Tex_Face_Lvdong_{p.Variant}_Sheet.png", TextureWrapMode.Clamp, true);
                Material faceMat = LoadOrCreateMat($"M_Lvdong_{p.Variant}_FacePlate", faceShader);
                faceMat.SetTexture("_BaseMap", faceTex);
                faceMat.SetColor("_BaseColor", Color.white);
                faceMat.SetFloat("_Cols", 4f);
                faceMat.SetFloat("_Rows", 2f);
                faceMat.SetFloat("_CommonCount", 16f);
                faceMat.SetFloat("_HasUniqueMap", 0f);
                faceMat.SetFloat("_ExprIndex", (float)p.DefaultExpr);
                faceMat.SetFloat("_EyeMaskMinY", 1f);
                faceMat.SetFloat("_OverHairAlpha", 0f);
                faceMat.SetFloat("_AlphaCutoff", 0.18f);
                EditorUtility.SetDirty(faceMat);

                // 4. 12 FPS Pixel Jelly Sparkle FX Strip
                Material fxMat = LoadOrCreateMat($"M_Lvdong_{p.Variant}_JellyFX", stripShader);
                fxMat.SetTexture("_BaseMap", fxTex);
                fxMat.SetColor("_BaseColor", p.FxTint);
                fxMat.SetFloat("_Cols", 6f);
                fxMat.SetFloat("_Rows", 1f);
                fxMat.SetFloat("_FrameIndex", 0f);
                fxMat.SetFloat("_RowIndex", 0f);
                fxMat.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(fxMat);

                string prefabPath = $"{PrefabRootDir}/Companions/PF_Mascot_Lvdong_{p.Variant}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject($"PF_Mascot_Lvdong_{p.Variant}");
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
                    policy.scaleLevels = new[] { 0.48f, 0.58f, 0.78f, 0.84f, 0.90f, 0.95f, 1f, 1.06f, 1.12f, 1.18f, 1.32f, 1.44f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    Renderer MountPart(GameObject partAsset, string childName, Material mat, Vector3 localPos, bool castShadows)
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

                    MountPart(bodyPart, "Part_Body", jellyMat, Vector3.zero, true);
                    Renderer earLR  = MountPart(earLPart, "Part_EarL",      jellyMat, earLPos, true);
                    Renderer earRR  = MountPart(earRPart, "Part_EarR",      jellyMat, earRPos, true);
                    Renderer armLR  = MountPart(armLPart, "Part_ArmL",      jellyMat, armLPos, true);
                    Renderer armRR  = MountPart(armRPart, "Part_ArmR",      jellyMat, armRPos, true);
                    Renderer tailR  = MountPart(tailPart, "Part_Tail",      jellyMat, tailPos, true);
                    Renderer cakeR  = MountPart(cakePart, "Part_CrownCake", cakeMat,  cakePos, true);
                    Renderer faceR  = MountPart(facePart, "Part_FacePlate", faceMat,  Vector3.zero, false);
                    Renderer fxR    = MountPart(fxPart,   "Part_EmotionFX", fxMat,    fxPos, false);
                    if (fxR != null) fxR.enabled = false;

                    if (root.GetComponent<ProceduralBounceMotion>() == null)
                    {
                        var bounce = root.AddComponent<ProceduralBounceMotion>();
                        bounce.Configure(visuals, 3.2f, 0.08f, 0.07f, 4.8f, i * 0.85f);
                    }

                    var lm = root.GetComponent<LvdongPixelMotion>() ?? root.AddComponent<LvdongPixelMotion>();
                    lm.motion = LvdongPixelMotion.MotionType.ExpressionOnly;
                    lm.visualRoot = visuals;
                    lm.earLPivot = earLR != null ? visuals.Find("Part_EarL") : null;
                    lm.earRPivot = earRR != null ? visuals.Find("Part_EarR") : null;
                    lm.armLPivot = armLR != null ? visuals.Find("Part_ArmL") : null;
                    lm.armRPivot = armRR != null ? visuals.Find("Part_ArmR") : null;
                    lm.tailPivot = tailR != null ? visuals.Find("Part_Tail") : null;
                    lm.crownCakePivot = cakeR != null ? visuals.Find("Part_CrownCake") : null;
                    lm.facePlateRenderer = faceR;
                    lm.emotionFxRenderer = fxR;
                    lm.defaultExpression = p.DefaultExpr;
                    lm.autoBlink = true;
                    lm.enableEmotionFx = false;
                    lm.phaseOffset = i * 0.35f;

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
                    shadow.transform.localScale = new Vector3(0.50f, 0.46f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Lvdong prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        [MenuItem("Chu2u/Art/Rebuild Manqu Mascot Prefabs")]
        public static void RebuildManquPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildManquPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct ManquVariantPreset
        {
            public readonly string Variant;
            public readonly Color ShadowTint;
            public readonly ManquExpression DefaultExpr;
            public readonly bool BuildSmall;
            public readonly bool BuildLarge;
            public readonly bool BuildGiant;

            public ManquVariantPreset(string variant, Color shadowTint, ManquExpression defaultExpr, bool buildSmall, bool buildLarge, bool buildGiant)
            {
                Variant = variant;
                ShadowTint = shadowTint;
                DefaultExpr = defaultExpr;
                BuildSmall = buildSmall;
                BuildLarge = buildLarge;
                BuildGiant = buildGiant;
            }
        }

        private static void BuildManquPrefabs(Material shadowMaterial)
        {
            string rootDir   = $"{CharacterArtDir}/Manqu";
            string sharedDir = $"{rootDir}/SharedHead";
            string smallDir  = $"{rootDir}/Small";
            string largeDir  = $"{rootDir}/Large";
            string giantDir  = $"{rootDir}/Giant";

            string smallManifestPath = Path.GetFullPath($"{smallDir}/rig_manifest.json");
            string largeManifestPath = Path.GetFullPath($"{largeDir}/rig_manifest.json");
            string giantManifestPath = Path.GetFullPath($"{giantDir}/rig_manifest.json");
            if (!File.Exists(smallManifestPath) || !File.Exists(largeManifestPath) || !File.Exists(giantManifestPath))
                throw new System.InvalidOperationException("Missing Manqu Small/Large/Giant rig_manifest.json.");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject ImportPart(string assetPath)
            {
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Manqu part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Manqu part OBJ: {assetPath}");
            }

            // Shared Head Parts (100% shared across Small / Large / Giant!)
            GameObject sharedHead     = ImportPart($"{sharedDir}/Part_Head.obj");
            GameObject sharedHair     = ImportPart($"{sharedDir}/Part_Hair.obj");
            GameObject sharedSideTail = ImportPart($"{sharedDir}/Part_SideTail.obj");
            GameObject sharedFace     = ImportPart($"{sharedDir}/Part_FacePlate.obj");
            GameObject sharedFx       = ImportPart($"{sharedDir}/Part_EmotionFX.obj");

            // Small Body
            GameObject smallBody = ImportPart($"{smallDir}/Part_Body_Small.obj");

            // Large Stacked Body (Base + 3 rings)
            GameObject largeBase = ImportPart($"{largeDir}/Part_SegBase.obj");
            var largeRings = new[]
            {
                ImportPart($"{largeDir}/Part_SegRing_1.obj"),
                ImportPart($"{largeDir}/Part_SegRing_2.obj"),
                ImportPart($"{largeDir}/Part_SegRing_3.obj"),
            };

            // Giant Stacked Body (Base + 6 rings)
            GameObject giantBase = ImportPart($"{giantDir}/Part_SegBase.obj");
            var giantRings = new[]
            {
                ImportPart($"{giantDir}/Part_SegRing_1.obj"),
                ImportPart($"{giantDir}/Part_SegRing_2.obj"),
                ImportPart($"{giantDir}/Part_SegRing_3.obj"),
                ImportPart($"{giantDir}/Part_SegRing_4.obj"),
                ImportPart($"{giantDir}/Part_SegRing_5.obj"),
                ImportPart($"{giantDir}/Part_SegRing_6.obj"),
            };

            Texture2D sparkleFxTex = ImportPixelTexture($"{rootDir}/Tex_Manqu_WiggleSparkleFX.png", TextureWrapMode.Clamp, true);
            Texture2D cryFxTex     = ImportPixelTexture($"{rootDir}/Tex_Manqu_CryTearsFX.png",      TextureWrapMode.Clamp, true);

            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Manqu shaders (PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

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

            Vector3[] ReadSegOffsets(string json, int expectedCount)
            {
                var arr = new Vector3[expectedCount];
                int searchFrom = 0;
                for (int k = 0; k < expectedCount; k++)
                {
                    int idx = json.IndexOf("\"local_pos_unity_lh\"", searchFrom, System.StringComparison.Ordinal);
                    if (idx < 0) { arr[k] = new Vector3(0f, 0.09f, 0f); continue; }
                    int lb = json.IndexOf('[', idx);
                    int rb = json.IndexOf(']', lb + 1);
                    string[] parts = json.Substring(lb + 1, rb - lb - 1).Split(',');
                    arr[k] = new Vector3(
                        float.Parse(parts[0].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                        float.Parse(parts[1].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                        float.Parse(parts[2].Trim(), System.Globalization.CultureInfo.InvariantCulture));
                    searchFrom = rb + 1;
                }
                return arr;
            }

            string sJson = File.ReadAllText(smallManifestPath);
            Vector3 sHeadPos     = ReadVec3(sJson, "Head",               new Vector3(0f, 0.162f, 0.01f));
            Vector3 sideTailRel  = ReadVec3(sJson, "SideTail_UnderHead", new Vector3(-0.142f, 0.056f, -0.050f));
            Vector3 sFxPos       = ReadVec3(sJson, "emotion_fx_anchor_unity_lh", new Vector3(0f, 0.56f, 0f));

            string lJson = File.ReadAllText(largeManifestPath);
            Vector3[] lSegPos    = ReadSegOffsets(lJson, largeRings.Length);
            Vector3 lHeadRel     = ReadVec3(lJson, "Head_UnderTopSeg",   new Vector3(0f, 0.070f, 0.002f));
            Vector3 lFxPos       = ReadVec3(lJson, "emotion_fx_anchor_unity_lh", new Vector3(0f, 0.76f, 0.01f));

            string gJson = File.ReadAllText(giantManifestPath);
            Vector3[] gSegPos    = ReadSegOffsets(gJson, giantRings.Length);
            Vector3 gHeadRel     = ReadVec3(gJson, "Head_UnderTopSeg",   new Vector3(0f, 0.074f, 0.002f));
            Vector3 gFxPos       = ReadVec3(gJson, "emotion_fx_anchor_unity_lh", new Vector3(0f, 1.10f, 0.007f));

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
                m.SetFloat("_Rows", 1f);
                m.SetFloat("_FrameIndex", 0f);
                m.SetFloat("_RowIndex", 0f);
                m.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(m);
                return m;
            }

            Material sparkleFxMat = MakeFxMat("M_Manqu_WiggleSparkleFX", sparkleFxTex, new Color(0.98f, 0.90f, 0.76f, 1f));
            Material cryFxMat     = MakeFxMat("M_Manqu_CryTearsFX",      cryFxTex,     new Color(0.56f, 0.86f, 1.00f, 1f));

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

            (Transform headPivot, Transform sideTailPivot, PixelSpringBone sideTailSpring, Renderer faceR) MountSharedHead(
                Transform parentT, Vector3 headLocalPos, float headScale,
                Material bodyMat, Material hairMat, Material faceMat, Transform floorRef)
            {
                var headPivot = new GameObject("HeadPivot").transform;
                headPivot.SetParent(parentT, false);
                headPivot.SetLocalPositionAndRotation(headLocalPos, Quaternion.identity);
                headPivot.localScale = Vector3.one * headScale;

                MountPart(sharedHead, "Part_Head", headPivot, bodyMat, Vector3.zero, true);
                MountPart(sharedHair, "Part_Hair", headPivot, hairMat, Vector3.zero, true);
                Renderer faceR = MountPart(sharedFace, "Part_FacePlate", headPivot, faceMat, Vector3.zero, false);

                var sideTailPivot = new GameObject("SideTailPivot").transform;
                sideTailPivot.SetParent(headPivot, false);
                sideTailPivot.SetLocalPositionAndRotation(sideTailRel, Quaternion.identity);
                MountPart(sharedSideTail, "Part_SideTail", sideTailPivot, bodyMat, Vector3.zero, true);

                var tailSpring = sideTailPivot.gameObject.AddComponent<PixelSpringBone>();
                tailSpring.ConfigureSingleBone(
                    sideTailPivot,
                    new Vector3(-0.04f, -0.14f, -0.02f),
                    springStiffness: 0.44f,
                    dampingRatio: 0.28f,
                    gravity: 1.55f,
                    maxConeDeg: 26f,
                    colliders: null,
                    colliderTipRadius: 0.03f,
                    breezeAmplitude: 0.35f,
                    breezePhase: 0.4f,
                    floorCollision: true,
                    floorRef: floorRef,
                    floorOffsetY: 0.02f);

                return (headPivot, sideTailPivot, tailSpring, faceR);
            }

            var presets = new[]
            {
                new ManquVariantPreset("Standard",   new Color(0.74f, 0.72f, 0.78f, 1f), ManquExpression.Idle, true,  true,  true),
                new ManquVariantPreset("MintCream",  new Color(0.68f, 0.78f, 0.78f, 1f), ManquExpression.Idle, true,  true,  false),
                new ManquVariantPreset("ShadowInk",  new Color(0.56f, 0.56f, 0.72f, 1f), ManquExpression.Smug, true,  false, false),
                new ManquVariantPreset("CherryBoss", new Color(0.76f, 0.70f, 0.76f, 1f), ManquExpression.Smug, false, false, true),
            };

            for (int i = 0; i < presets.Length; i++)
            {
                var p = presets[i];
                Texture2D paletteTex = ImportPixelTexture($"{rootDir}/Tex_Manqu_{p.Variant}_Palette.png", TextureWrapMode.Clamp, false);
                Texture2D faceTex    = ImportPixelTexture($"{rootDir}/Tex_Face_Manqu_{p.Variant}_Sheet.png", TextureWrapMode.Clamp, true);

                // Profile 0.25 (SoftChromaticActor): soft warm chromatic silhouette, ZERO muddy internal black rings, ZERO floor halo!
                Material bodyMat = LoadOrCreateMat($"M_Manqu_{p.Variant}_Palette", toonShader);
                bodyMat.SetTexture("_BaseMap", paletteTex);
                bodyMat.SetColor("_BaseColor", Color.white);
                bodyMat.SetColor("_ShadowTint", p.ShadowTint);
                bodyMat.SetColor("_OutlineColor", new Color(0.24f, 0.22f, 0.28f, 1f));
                bodyMat.SetFloat("_OutlineWidth", 0f);
                bodyMat.SetFloat("_Visibility", 1f);
                bodyMat.SetFloat("_StencilRef", 0f);
                bodyMat.SetFloat("_InternalOutlineMask", 0.25f);
                bodyMat.SetFloat("_Cull", 2f);
                EditorUtility.SetDirty(bodyMat);

                // Hair material: double-sided (_Cull = 0) + _StencilRef = 4 so eyes softly read through lower bangs!
                Material hairMat = LoadOrCreateMat($"M_Manqu_{p.Variant}_Hair", toonShader);
                hairMat.CopyPropertiesFromMaterial(bodyMat);
                hairMat.SetFloat("_StencilRef", 4f);
                hairMat.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(hairMat);

                if (p.Variant == "Standard")
                {
                    Material cmpMat = LoadOrCreateMat("M_Manqu_Standard_Outline00", toonShader);
                    cmpMat.CopyPropertiesFromMaterial(bodyMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                Material faceMat = LoadOrCreateMat($"M_Manqu_{p.Variant}_FacePlate", faceShader);
                faceMat.SetTexture("_BaseMap", faceTex);
                faceMat.SetColor("_BaseColor", Color.white);
                faceMat.SetFloat("_Cols", 4f);
                faceMat.SetFloat("_Rows", 2f);
                faceMat.SetFloat("_CommonCount", 16f);
                faceMat.SetFloat("_HasUniqueMap", 0f);
                faceMat.SetFloat("_ExprIndex", (float)p.DefaultExpr);
                // Full ╭ ╮ droopy outer-corner brows + upper eye sheen (localUv.y >= 0.50) read cleanly through bangs; cheeks/mouth stay tucked behind side-bangs!
                faceMat.SetFloat("_EyeMaskMinY", 0.50f);
                faceMat.SetFloat("_OverHairAlpha", 0.88f);
                faceMat.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(faceMat);

                // --- 1. Manqu_Small Prefab (Mini low-lying curled grub!) ---
                if (p.BuildSmall)
                {
                    string prefabPath = $"{PrefabRootDir}/Companions/PF_Mascot_Manqu_Small_{p.Variant}.prefab";
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                    bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                    var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject($"PF_Mascot_Manqu_Small_{p.Variant}");
                    try
                    {
                        Transform visuals = PrepareVisualRoot(root);
                        MountPart(smallBody, "Part_Body_Small", visuals, bodyMat, Vector3.zero, true);

                        var headRes = MountSharedHead(visuals, sHeadPos, 1.0f, bodyMat, hairMat, faceMat, root.transform);
                        Renderer fxR = MountPart(sharedFx, "Part_EmotionFX", visuals, sparkleFxMat, sFxPos, false);
                        if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.12f; fxR.enabled = false; }

                        if (root.GetComponent<ProceduralBounceMotion>() == null)
                        {
                            var bounce = root.AddComponent<ProceduralBounceMotion>();
                            bounce.Configure(visuals, 2.8f, 0.05f, 0.05f, 3.8f, i * 0.6f);
                        }

                        var mm = root.GetComponent<ManquPixelMotion>() ?? root.AddComponent<ManquPixelMotion>();
                        mm.form = ManquForm.Small;
                        mm.motion = ManquPixelMotion.MotionType.ExpressionOnly;
                        mm.visualRoot = visuals;
                        mm.segmentPivots = null;
                        mm.headPivot = headRes.headPivot;
                        mm.sideTailPivot = headRes.sideTailPivot;
                        mm.bodySpringChain = null;
                        mm.sideTailSpring = headRes.sideTailSpring;
                        mm.facePlateRenderer = headRes.faceR;
                        mm.emotionFxRenderer = fxR;
                        mm.sparkleFxMaterial = sparkleFxMat;
                        mm.cryFxMaterial = cryFxMat;
                        mm.defaultExpression = p.DefaultExpr;
                        mm.autoBlink = true;
                        mm.enableEmotionFx = false;
                        mm.phaseOffset = i * 0.35f;

                        AttachContactShadow(root, visuals, new Vector3(0.54f, 0.58f, 1f));
                        if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                            throw new System.InvalidOperationException($"Failed to save Manqu Small prefab: {prefabPath}");
                    }
                    finally
                    {
                        if (existing) PrefabUtility.UnloadPrefabContents(root);
                        else Object.DestroyImmediate(root);
                    }
                }

                // --- 2. Manqu_Large Prefab (Base + 3 articulated cream rings + PixelSpringBone chain!) ---
                if (p.BuildLarge)
                {
                    string prefabPath = $"{PrefabRootDir}/Companions/PF_Mascot_Manqu_Large_{p.Variant}.prefab";
                    bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                    var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject($"PF_Mascot_Manqu_Large_{p.Variant}");
                    try
                    {
                        Transform visuals = PrepareVisualRoot(root);
                        MountPart(largeBase, "Part_SegBase", visuals, bodyMat, Vector3.zero, true);

                        Transform parentT = visuals;
                        var segPivots = new Transform[largeRings.Length];
                        for (int s = 0; s < largeRings.Length; s++)
                        {
                            var sp = new GameObject($"Seg{s + 1}Pivot").transform;
                            sp.SetParent(parentT, false);
                            sp.SetLocalPositionAndRotation(lSegPos[s], Quaternion.identity);
                            MountPart(largeRings[s], $"Part_SegRing_{s + 1}", sp, bodyMat, Vector3.zero, true);
                            segPivots[s] = sp;
                            parentT = sp;
                        }

                        var headRes = MountSharedHead(parentT, lHeadRel, 1.04f, bodyMat, hairMat, faceMat, root.transform);

                        var chainBones = new Transform[largeRings.Length + 1];
                        for (int s = 0; s < largeRings.Length; s++) chainBones[s] = segPivots[s];
                        chainBones[largeRings.Length] = headRes.headPivot;
                        var bodySpring = segPivots[0].gameObject.AddComponent<PixelSpringBone>();
                        bodySpring.ConfigureChain(
                            chainBones,
                            leafLocalTip: new Vector3(0f, 0.22f, 0f),
                            springStiffness: 0.44f,
                            dampingRatio: 0.26f,
                            gravity: 0f,
                            maxConeDeg: 18f,
                            tipScale: 0.56f,
                            excludeRoot: false,
                            colliders: null,
                            colliderTipRadius: 0.04f,
                            floorCollision: true,
                            floorRef: root.transform,
                            floorOffsetY: 0.02f,
                            breezeAmplitude: 0.48f,
                            breezePhase: i * 0.5f,
                            breezeSpeed: 2.2f);

                        Renderer fxR = MountPart(sharedFx, "Part_EmotionFX", visuals, sparkleFxMat, lFxPos, false);
                        if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.18f; fxR.enabled = false; }

                        if (root.GetComponent<ProceduralBounceMotion>() == null)
                        {
                            var bounce = root.AddComponent<ProceduralBounceMotion>();
                            bounce.Configure(visuals, 2.5f, 0.05f, 0.04f, 3.4f, i * 0.7f);
                        }

                        var mm = root.GetComponent<ManquPixelMotion>() ?? root.AddComponent<ManquPixelMotion>();
                        mm.form = ManquForm.Large;
                        mm.motion = ManquPixelMotion.MotionType.ExpressionOnly;
                        mm.visualRoot = visuals;
                        mm.segmentPivots = segPivots;
                        mm.headPivot = headRes.headPivot;
                        mm.sideTailPivot = headRes.sideTailPivot;
                        mm.bodySpringChain = bodySpring;
                        mm.sideTailSpring = headRes.sideTailSpring;
                        mm.facePlateRenderer = headRes.faceR;
                        mm.emotionFxRenderer = fxR;
                        mm.sparkleFxMaterial = sparkleFxMat;
                        mm.cryFxMaterial = cryFxMat;
                        mm.defaultExpression = p.DefaultExpr;
                        mm.autoBlink = true;
                        mm.enableEmotionFx = false;
                        mm.phaseOffset = i * 0.4f;

                        AttachContactShadow(root, visuals, new Vector3(0.56f, 0.58f, 1f));
                        if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                            throw new System.InvalidOperationException($"Failed to save Manqu Large prefab: {prefabPath}");
                    }
                    finally
                    {
                        if (existing) PrefabUtility.UnloadPrefabContents(root);
                        else Object.DestroyImmediate(root);
                    }
                }

                // --- 3. Manqu_Giant Prefab (Base + 6 articulated cream rings = 7-roll Jenga Tower Boss!) ---
                if (p.BuildGiant)
                {
                    string prefabPath = $"{PrefabRootDir}/Companions/PF_Mascot_Manqu_Giant_{p.Variant}.prefab";
                    bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                    var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject($"PF_Mascot_Manqu_Giant_{p.Variant}");
                    try
                    {
                        Transform visuals = PrepareVisualRoot(root);
                        MountPart(giantBase, "Part_SegBase", visuals, bodyMat, Vector3.zero, true);

                        Transform parentT = visuals;
                        var segPivots = new Transform[giantRings.Length];
                        for (int s = 0; s < giantRings.Length; s++)
                        {
                            var sp = new GameObject($"Seg{s + 1}Pivot").transform;
                            sp.SetParent(parentT, false);
                            sp.SetLocalPositionAndRotation(gSegPos[s], Quaternion.identity);
                            MountPart(giantRings[s], $"Part_SegRing_{s + 1}", sp, bodyMat, Vector3.zero, true);
                            segPivots[s] = sp;
                            parentT = sp;
                        }

                        var headRes = MountSharedHead(parentT, gHeadRel, 1.08f, bodyMat, hairMat, faceMat, root.transform);

                        var chainBones = new Transform[giantRings.Length + 1];
                        for (int s = 0; s < giantRings.Length; s++) chainBones[s] = segPivots[s];
                        chainBones[giantRings.Length] = headRes.headPivot;
                        var bodySpring = segPivots[0].gameObject.AddComponent<PixelSpringBone>();
                        bodySpring.ConfigureChain(
                            chainBones,
                            leafLocalTip: new Vector3(0f, 0.24f, 0f),
                            springStiffness: 0.36f,
                            dampingRatio: 0.24f,
                            gravity: 0f,
                            maxConeDeg: 15f,
                            tipScale: 0.48f,
                            excludeRoot: false,
                            colliders: null,
                            colliderTipRadius: 0.045f,
                            floorCollision: true,
                            floorRef: root.transform,
                            floorOffsetY: 0.02f,
                            breezeAmplitude: 0.62f,
                            breezePhase: i * 0.4f,
                            breezeSpeed: 2.0f);

                        Renderer fxR = MountPart(sharedFx, "Part_EmotionFX", visuals, sparkleFxMat, gFxPos, false);
                        if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.24f; fxR.enabled = false; }

                        if (root.GetComponent<ProceduralBounceMotion>() == null)
                        {
                            var bounce = root.AddComponent<ProceduralBounceMotion>();
                            bounce.Configure(visuals, 2.2f, 0.05f, 0.04f, 3.0f, i * 0.8f);
                        }

                        var mm = root.GetComponent<ManquPixelMotion>() ?? root.AddComponent<ManquPixelMotion>();
                        mm.form = ManquForm.Giant;
                        mm.motion = ManquPixelMotion.MotionType.ExpressionOnly;
                        mm.visualRoot = visuals;
                        mm.segmentPivots = segPivots;
                        mm.headPivot = headRes.headPivot;
                        mm.sideTailPivot = headRes.sideTailPivot;
                        mm.bodySpringChain = bodySpring;
                        mm.sideTailSpring = headRes.sideTailSpring;
                        mm.facePlateRenderer = headRes.faceR;
                        mm.emotionFxRenderer = fxR;
                        mm.sparkleFxMaterial = sparkleFxMat;
                        mm.cryFxMaterial = cryFxMat;
                        mm.defaultExpression = p.DefaultExpr;
                        mm.autoBlink = true;
                        mm.enableEmotionFx = false;
                        mm.phaseOffset = i * 0.45f;

                        AttachContactShadow(root, visuals, new Vector3(0.64f, 0.66f, 1f));
                        if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                            throw new System.InvalidOperationException($"Failed to save Manqu Giant prefab: {prefabPath}");
                    }
                    finally
                    {
                        if (existing) PrefabUtility.UnloadPrefabContents(root);
                        else Object.DestroyImmediate(root);
                    }
                }
            }
        }

        [MenuItem("Chu2u/Art/Rebuild Xiaobotu Mascot Prefabs")]
        public static void RebuildXiaobotuPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildXiaobotuPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct XiaobotuPrefabSpec
        {
            public readonly string PrefabName;
            public readonly string PaletteName;
            public readonly XiaobotuHatVariant HatVariant;
            public readonly Color ShadowTint;
            public readonly XiaobotuExpression DefaultExpr;

            public XiaobotuPrefabSpec(
                string prefabName, string paletteName, XiaobotuHatVariant hatVariant,
                Color shadowTint, XiaobotuExpression defaultExpr)
            {
                PrefabName = prefabName;
                PaletteName = paletteName;
                HatVariant = hatVariant;
                ShadowTint = shadowTint;
                DefaultExpr = defaultExpr;
            }
        }

        private static void BuildXiaobotuPrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/Xiaobotu";
            string manifestPath = Path.GetFullPath($"{rootDir}/rig_manifest.json");
            if (!File.Exists(manifestPath))
                throw new System.InvalidOperationException($"Missing Xiaobotu rig_manifest.json: {manifestPath}");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject ImportPart(string partName)
            {
                string assetPath = $"{rootDir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Xiaobotu part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Xiaobotu part OBJ: {assetPath}");
            }

            // 100% shared standing mini white bunny base parts
            GameObject bodyPart     = ImportPart("Body");
            GameObject earLPart     = ImportPart("EarL");
            GameObject earRPart     = ImportPart("EarR");
            GameObject armLPart     = ImportPart("ArmL");
            GameObject armRPart     = ImportPart("ArmR");
            GameObject tailPart     = ImportPart("Tail");
            GameObject facePart     = ImportPart("FacePlate");
            GameObject fxPart       = ImportPart("EmotionFX");

            // Dual independent hat attachment parts
            GameObject docCapPart   = ImportPart("Cap_Doctor");
            GameObject tasselPart   = ImportPart("CapTassel");
            GameObject witchCapPart = ImportPart("Cap_Witch");
            GameObject witchTip0    = ImportPart("WitchHatTip_0");
            GameObject witchTip1    = ImportPart("WitchHatTip_1");

            Texture2D faceTex       = ImportPixelTexture($"{rootDir}/Tex_Face_Xiaobotu_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D starFxTex     = ImportPixelTexture($"{rootDir}/Tex_Xiaobotu_StarSparkFX.png", TextureWrapMode.Clamp, true);
            Texture2D dizzyFxTex    = ImportPixelTexture($"{rootDir}/Tex_Xiaobotu_DizzyFX.png", TextureWrapMode.Clamp, true);

            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Xiaobotu shaders (PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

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

            string mJson = File.ReadAllText(manifestPath);
            Vector3 earLPos    = ReadVec3(mJson, "EarL",                new Vector3(-0.086f, 0.437f, -0.006f));
            Vector3 earRPos    = ReadVec3(mJson, "EarR",                new Vector3( 0.086f, 0.437f, -0.006f));
            Vector3 armLPos    = ReadVec3(mJson, "ArmL",                new Vector3(-0.130f, 0.204f,  0.009f));
            Vector3 armRPos    = ReadVec3(mJson, "ArmR",                new Vector3( 0.130f, 0.204f,  0.009f));
            Vector3 tailPos    = ReadVec3(mJson, "Tail",                new Vector3( 0.000f, 0.120f, -0.121f));
            Vector3 hatPos     = ReadVec3(mJson, "Hat",                 new Vector3( 0.000f, 0.465f,  0.005f));
            Vector3 tasselRel  = ReadVec3(mJson, "Tassel_UnderHat",     new Vector3(-0.063f, 0.006f,  0.107f));
            Vector3 tip0Rel    = ReadVec3(mJson, "WitchTip0_UnderHat",  new Vector3(-0.024f, 0.108f, -0.005f));
            Vector3 tip1Rel    = ReadVec3(mJson, "WitchTip1_UnderTip0", new Vector3(-0.032f, 0.052f, -0.014f));
            Vector3 fxDocPos   = ReadVec3(mJson, "EmotionFX_DocCap",    new Vector3( 0.000f, 0.620f,  0.000f));
            Vector3 fxWitchPos = ReadVec3(mJson, "EmotionFX_Witch",     new Vector3( 0.000f, 0.715f,  0.000f));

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
                m.SetFloat("_Rows", 1f);
                m.SetFloat("_FrameIndex", 0f);
                m.SetFloat("_RowIndex", 0f);
                m.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(m);
                return m;
            }

            Material starFxMat  = MakeFxMat("M_Xiaobotu_StarSparkFX", starFxTex,  new Color(1.00f, 0.90f, 0.62f, 1f));
            Material dizzyFxMat = MakeFxMat("M_Xiaobotu_DizzyFX",     dizzyFxTex, new Color(1.00f, 0.84f, 0.94f, 1f));

            Material faceMat = LoadOrCreateMat("M_Xiaobotu_FacePlate", faceShader);
            faceMat.SetTexture("_BaseMap", faceTex);
            faceMat.SetColor("_BaseColor", Color.white);
            faceMat.SetFloat("_Cols", 4f);
            faceMat.SetFloat("_Rows", 2f);
            faceMat.SetFloat("_CommonCount", 16f);
            faceMat.SetFloat("_HasUniqueMap", 0f);
            faceMat.SetFloat("_ExprIndex", 0f);
            faceMat.SetFloat("_EyeMaskMinY", 1f);
            faceMat.SetFloat("_OverHairAlpha", 0f);
            faceMat.SetFloat("_AlphaCutoff", 0.16f);
            EditorUtility.SetDirty(faceMat);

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

            var specs = new[]
            {
                new XiaobotuPrefabSpec("PF_Mascot_Xiaobotu",                   "Standard",      XiaobotuHatVariant.DoctorCap, new Color(0.76f, 0.74f, 0.84f, 1f), XiaobotuExpression.Idle),
                new XiaobotuPrefabSpec("PF_Mascot_Xiaobotu_Witch",             "Standard",      XiaobotuHatVariant.WitchHat,  new Color(0.76f, 0.74f, 0.84f, 1f), XiaobotuExpression.Idle),
                new XiaobotuPrefabSpec("PF_Mascot_Xiaobotu_Witch_StarlightBoss","StarlightBoss",XiaobotuHatVariant.WitchHat,  new Color(0.68f, 0.64f, 0.82f, 1f), XiaobotuExpression.Battle),
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                Texture2D paletteTex = ImportPixelTexture($"{rootDir}/Tex_Xiaobotu_{sp.PaletteName}_Palette.png", TextureWrapMode.Clamp, false);

                // Profile 0.25 (SoftChromaticActor): gentle crisp chromatic outline on pure-white bunny + zero internal dark noise!
                Material bodyMat = LoadOrCreateMat($"M_Xiaobotu_{sp.PaletteName}_Palette", toonShader);
                bodyMat.SetTexture("_BaseMap", paletteTex);
                bodyMat.SetColor("_BaseColor", Color.white);
                bodyMat.SetColor("_ShadowTint", sp.ShadowTint);
                bodyMat.SetColor("_OutlineColor", new Color(0.24f, 0.21f, 0.30f, 1f));
                bodyMat.SetFloat("_OutlineWidth", 0f);
                bodyMat.SetFloat("_Visibility", 1f);
                bodyMat.SetFloat("_DitherFade", 1f);
                bodyMat.SetFloat("_EnableSphereDither", 0f);
                bodyMat.SetFloat("_StencilRef", 0f);
                bodyMat.SetFloat("_InternalOutlineMask", 0.25f);
                bodyMat.SetFloat("_Cull", 2f);
                EditorUtility.SetDirty(bodyMat);

                if (sp.PaletteName == "Standard")
                {
                    Material cmpMat = LoadOrCreateMat("M_Xiaobotu_Standard_Outline00", toonShader);
                    cmpMat.CopyPropertiesFromMaterial(bodyMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                string prefabPath = $"{PrefabRootDir}/Companions/{sp.PrefabName}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(sp.PrefabName);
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
                    policy.scaleLevels = new[] { 0.56f, 0.62f, 0.72f, 0.84f, 0.90f, 0.95f, 1f, 1.05f, 1.11f, 1.16f, 1.32f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    // Mount 100% shared standing mini white bunny body + articulated ears/arms/tail/face!
                    MountPart(bodyPart, "Part_Body", visuals, bodyMat, Vector3.zero, true);

                    var earLPivot = new GameObject("EarLPivot").transform;
                    earLPivot.SetParent(visuals, false);
                    earLPivot.SetLocalPositionAndRotation(earLPos, Quaternion.identity);
                    MountPart(earLPart, "Part_EarL", earLPivot, bodyMat, Vector3.zero, true);

                    var earRPivot = new GameObject("EarRPivot").transform;
                    earRPivot.SetParent(visuals, false);
                    earRPivot.SetLocalPositionAndRotation(earRPos, Quaternion.identity);
                    MountPart(earRPart, "Part_EarR", earRPivot, bodyMat, Vector3.zero, true);

                    var armLPivot = new GameObject("ArmLPivot").transform;
                    armLPivot.SetParent(visuals, false);
                    armLPivot.SetLocalPositionAndRotation(armLPos, Quaternion.identity);
                    MountPart(armLPart, "Part_ArmL", armLPivot, bodyMat, Vector3.zero, true);

                    var armRPivot = new GameObject("ArmRPivot").transform;
                    armRPivot.SetParent(visuals, false);
                    armRPivot.SetLocalPositionAndRotation(armRPos, Quaternion.identity);
                    MountPart(armRPart, "Part_ArmR", armRPivot, bodyMat, Vector3.zero, true);

                    var tailPivot = new GameObject("TailPivot").transform;
                    tailPivot.SetParent(visuals, false);
                    tailPivot.SetLocalPositionAndRotation(tailPos, Quaternion.identity);
                    MountPart(tailPart, "Part_Tail", tailPivot, bodyMat, Vector3.zero, true);

                    // Mount variant-specific hat attachment under HatPivot + 12 FPS PixelSpringBone!
                    var hatPivot = new GameObject("HatPivot").transform;
                    hatPivot.SetParent(visuals, false);
                    hatPivot.SetLocalPositionAndRotation(hatPos, Quaternion.identity);

                    PixelSpringBone hatSpring = null;
                    if (sp.HatVariant == XiaobotuHatVariant.DoctorCap)
                    {
                        MountPart(docCapPart, "Part_Cap_Doctor", hatPivot, bodyMat, Vector3.zero, true);
                        var tasselPivot = new GameObject("TasselPivot").transform;
                        tasselPivot.SetParent(hatPivot, false);
                        tasselPivot.SetLocalPositionAndRotation(tasselRel, Quaternion.identity);
                        MountPart(tasselPart, "Part_CapTassel", tasselPivot, bodyMat, Vector3.zero, true);

                        hatSpring = tasselPivot.gameObject.AddComponent<PixelSpringBone>();
                        hatSpring.ConfigureSingleBone(
                            tasselPivot,
                            new Vector3(0f, -0.065f, 0f),
                            springStiffness: 0.48f,
                            dampingRatio: 0.30f,
                            gravity: 1.80f,
                            maxConeDeg: 22f,
                            colliders: null,
                            colliderTipRadius: 0.015f,
                            breezeAmplitude: 0.28f,
                            breezePhase: i * 0.4f,
                            floorCollision: true,
                            floorRef: root.transform,
                            floorOffsetY: 0.02f);
                    }
                    else
                    {
                        MountPart(witchCapPart, "Part_Cap_Witch", hatPivot, bodyMat, Vector3.zero, true);
                        var tip0Pivot = new GameObject("WitchHatTip0Pivot").transform;
                        tip0Pivot.SetParent(hatPivot, false);
                        tip0Pivot.SetLocalPositionAndRotation(tip0Rel, Quaternion.identity);
                        MountPart(witchTip0, "Part_WitchHatTip_0", tip0Pivot, bodyMat, Vector3.zero, true);

                        var tip1Pivot = new GameObject("WitchHatTip1Pivot").transform;
                        tip1Pivot.SetParent(tip0Pivot, false);
                        tip1Pivot.SetLocalPositionAndRotation(tip1Rel, Quaternion.identity);
                        MountPart(witchTip1, "Part_WitchHatTip_1", tip1Pivot, bodyMat, Vector3.zero, true);

                        hatSpring = tip0Pivot.gameObject.AddComponent<PixelSpringBone>();
                        hatSpring.ConfigureChain(
                            new[] { tip0Pivot, tip1Pivot },
                            leafLocalTip: new Vector3(-0.058f, 0.046f, -0.020f),
                            springStiffness: 0.42f,
                            dampingRatio: 0.28f,
                            gravity: 0.15f,
                            maxConeDeg: 20f,
                            tipScale: 0.55f,
                            excludeRoot: false,
                            colliders: null,
                            colliderTipRadius: 0.020f,
                            floorCollision: true,
                            floorRef: root.transform,
                            floorOffsetY: 0.02f,
                            breezeAmplitude: 0.42f,
                            breezePhase: i * 0.5f,
                            breezeSpeed: 2.4f);
                    }

                    Renderer faceR = MountPart(facePart, "Part_FacePlate", visuals, faceMat, Vector3.zero, false);
                    Vector3 fxAnchor = sp.HatVariant == XiaobotuHatVariant.WitchHat ? fxWitchPos : fxDocPos;
                    Renderer fxR   = MountPart(fxPart,   "Part_EmotionFX", visuals, starFxMat, fxAnchor, false);
                    if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.15f; fxR.enabled = false; }

                    if (root.GetComponent<ProceduralBounceMotion>() == null)
                    {
                        var bounce = root.AddComponent<ProceduralBounceMotion>();
                        bounce.Configure(visuals, 3.0f, 0.06f, 0.05f, 4.4f, i * 0.7f);
                    }

                    var xm = root.GetComponent<XiaobotuPixelMotion>() ?? root.AddComponent<XiaobotuPixelMotion>();
                    xm.hatVariant = sp.HatVariant;
                    xm.motion = XiaobotuPixelMotion.MotionType.ExpressionOnly;
                    xm.visualRoot = visuals;
                    xm.earLPivot = earLPivot;
                    xm.earRPivot = earRPivot;
                    xm.armLPivot = armLPivot;
                    xm.armRPivot = armRPivot;
                    xm.tailPivot = tailPivot;
                    xm.hatPivot = hatPivot;
                    xm.hatSpringBone = hatSpring;
                    xm.facePlateRenderer = faceR;
                    xm.emotionFxRenderer = fxR;
                    xm.starSparkFxMaterial = starFxMat;
                    xm.dizzyFxMaterial = dizzyFxMat;
                    xm.defaultExpression = sp.DefaultExpr;
                    xm.autoBlink = true;
                    xm.enableEmotionFx = false;
                    xm.phaseOffset = i * 0.35f;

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
                    shadow.transform.localScale = new Vector3(0.42f, 0.38f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Xiaobotu prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        public static void RebuildHuluoboPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildHuluoboPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct HuluoboPrefabSpec
        {
            public readonly string PrefabName;
            public readonly string PaletteName;
            public readonly HuluoboVariant Variant;
            public readonly Color ShadowTint;
            public readonly HuluoboExpression DefaultExpr;

            public HuluoboPrefabSpec(
                string prefabName, string paletteName, HuluoboVariant variant,
                Color shadowTint, HuluoboExpression defaultExpr)
            {
                PrefabName = prefabName;
                PaletteName = paletteName;
                Variant = variant;
                ShadowTint = shadowTint;
                DefaultExpr = defaultExpr;
            }
        }

        private static void BuildHuluoboPrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/Huluobo";
            string manifestPath = Path.GetFullPath($"{rootDir}/rig_manifest.json");
            if (!File.Exists(manifestPath))
                throw new System.InvalidOperationException($"Missing Huluobo rig_manifest.json: {manifestPath}");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject ImportPart(string partName)
            {
                string assetPath = $"{rootDir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Huluobo part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Huluobo part OBJ: {assetPath}");
            }

            GameObject bodyPart       = ImportPart("Body");
            GameObject headPart       = ImportPart("Head");
            GameObject earLPart       = ImportPart("EarL");
            GameObject earRPart       = ImportPart("EarR");
            GameObject tailPart       = ImportPart("Tail");
            GameObject cheerPawLPart  = ImportPart("CheerPawL");
            GameObject cheerPawRPart  = ImportPart("CheerPawR");
            GameObject headphonesPart = ImportPart("Headphones");
            GameObject facePart       = ImportPart("FacePlate");
            GameObject fxPart         = ImportPart("EmotionFX");

            Texture2D faceTex    = ImportPixelTexture($"{rootDir}/Tex_Face_Huluobo_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D cheerFxTex = ImportPixelTexture($"{rootDir}/Tex_Huluobo_CheerSparksFX.png", TextureWrapMode.Clamp, true);
            Texture2D musicFxTex = ImportPixelTexture($"{rootDir}/Tex_Huluobo_MusicNotesFX.png", TextureWrapMode.Clamp, true);

            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Huluobo shaders (PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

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

            string mJson = File.ReadAllText(manifestPath);
            Vector3 headPos    = ReadVec3(mJson, "Head",                 new Vector3( 0.000f, 0.203f,  0.002f));
            Vector3 earLRel    = ReadVec3(mJson, "EarL_UnderHead",       new Vector3(-0.065f, 0.196f, -0.021f));
            Vector3 earRRel    = ReadVec3(mJson, "EarR_UnderHead",       new Vector3( 0.065f, 0.196f, -0.021f));
            Vector3 armLPos    = ReadVec3(mJson, "ArmL",                 new Vector3(-0.098f, 0.145f,  0.068f));
            Vector3 armRPos    = ReadVec3(mJson, "ArmR",                 new Vector3( 0.098f, 0.145f,  0.068f));
            Vector3 tailPos    = ReadVec3(mJson, "Tail",                 new Vector3( 0.000f, 0.070f, -0.090f));
            Vector3 fxStdPos   = ReadVec3(mJson, "EmotionFX_Standard",   new Vector3( 0.000f, 0.685f,  0.000f));
            Vector3 fxHpPos    = ReadVec3(mJson, "EmotionFX_Headphones", new Vector3( 0.000f, 0.755f,  0.000f));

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
                m.SetFloat("_Rows", 1f);
                m.SetFloat("_FrameIndex", 0f);
                m.SetFloat("_RowIndex", 0f);
                m.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(m);
                return m;
            }

            Material cheerFxMat = MakeFxMat("M_Huluobo_CheerSparksFX", cheerFxTex, new Color(1.00f, 0.72f, 0.36f, 1f));
            Material musicFxMat = MakeFxMat("M_Huluobo_MusicNotesFX",  musicFxTex, new Color(1.00f, 0.80f, 0.42f, 1f));

            Material faceMat = LoadOrCreateMat("M_Huluobo_FacePlate", faceShader);
            faceMat.SetTexture("_BaseMap", faceTex);
            faceMat.SetColor("_BaseColor", Color.white);
            faceMat.SetFloat("_Cols", 4f);
            faceMat.SetFloat("_Rows", 2f);
            faceMat.SetFloat("_CommonCount", 16f);
            faceMat.SetFloat("_HasUniqueMap", 0f);
            faceMat.SetFloat("_ExprIndex", 0f);
            faceMat.SetFloat("_EyeMaskMinY", 1f);
            faceMat.SetFloat("_OverHairAlpha", 0f);
            faceMat.SetFloat("_AlphaCutoff", 0.16f);
            EditorUtility.SetDirty(faceMat);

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

            var specs = new[]
            {
                new HuluoboPrefabSpec("PF_Mascot_Huluobo",            "Standard",   HuluoboVariant.Standard,   new Color(0.66f, 0.64f, 0.74f, 1f), HuluoboExpression.Idle),
                new HuluoboPrefabSpec("PF_Mascot_Huluobo_Headphones", "Standard",   HuluoboVariant.Headphones, new Color(0.66f, 0.64f, 0.74f, 1f), HuluoboExpression.CozySmile),
                new HuluoboPrefabSpec("PF_Mascot_Huluobo_CarrotBoss", "CarrotBoss", HuluoboVariant.Headphones, new Color(0.62f, 0.58f, 0.72f, 1f), HuluoboExpression.Angry),
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                Texture2D paletteTex = ImportPixelTexture($"{rootDir}/Tex_Huluobo_{sp.PaletteName}_Palette.png", TextureWrapMode.Clamp, false);

                // Profile 0.25 (SoftChromaticActor): crisp warm-charcoal silhouette without dark internal noise on wide mochi cheeks!
                Material bodyMat = LoadOrCreateMat($"M_Huluobo_{sp.PaletteName}_Palette", toonShader);
                bodyMat.SetTexture("_BaseMap", paletteTex);
                bodyMat.SetColor("_BaseColor", Color.white);
                bodyMat.SetColor("_ShadowTint", sp.ShadowTint);
                bodyMat.SetColor("_OutlineColor", new Color(0.16f, 0.13f, 0.12f, 1f));
                bodyMat.SetFloat("_OutlineWidth", 0f);
                bodyMat.SetFloat("_Visibility", 1f);
                bodyMat.SetFloat("_DitherFade", 1f);
                bodyMat.SetFloat("_EnableSphereDither", 0f);
                bodyMat.SetFloat("_StencilRef", 0f);
                bodyMat.SetFloat("_InternalOutlineMask", 0.25f);
                bodyMat.SetFloat("_Cull", 2f);
                EditorUtility.SetDirty(bodyMat);

                if (sp.PaletteName == "Standard")
                {
                    Material cmpMat = LoadOrCreateMat("M_Huluobo_Standard_Outline00", toonShader);
                    cmpMat.CopyPropertiesFromMaterial(bodyMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                string prefabPath = $"{PrefabRootDir}/Companions/{sp.PrefabName}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(sp.PrefabName);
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
                    policy.scaleLevels = new[] { 0.56f, 0.62f, 0.72f, 0.84f, 0.90f, 0.95f, 1f, 1.05f, 1.11f, 1.16f, 1.32f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    // 1. Seated lower body + bowtie + white bunny badge + orange-padded hind soles
                    MountPart(bodyPart, "Part_Body", visuals, bodyMat, Vector3.zero, true);

                    // 2. Articulated HeadPivot -> Head + EarL + EarR + FacePlate (+ optional Headphones!)
                    var headPivot = new GameObject("HeadPivot").transform;
                    headPivot.SetParent(visuals, false);
                    headPivot.SetLocalPositionAndRotation(headPos, Quaternion.identity);
                    MountPart(headPart, "Part_Head", headPivot, bodyMat, Vector3.zero, true);

                    var earLPivot = new GameObject("EarLPivot").transform;
                    earLPivot.SetParent(headPivot, false);
                    earLPivot.SetLocalPositionAndRotation(earLRel, Quaternion.identity);
                    MountPart(earLPart, "Part_EarL", earLPivot, bodyMat, Vector3.zero, true);

                    var earRPivot = new GameObject("EarRPivot").transform;
                    earRPivot.SetParent(headPivot, false);
                    earRPivot.SetLocalPositionAndRotation(earRRel, Quaternion.identity);
                    MountPart(earRPart, "Part_EarR", earRPivot, bodyMat, Vector3.zero, true);

                    PixelSpringBone earLSpring = null;
                    PixelSpringBone earRSpring = null;
                    if (sp.Variant == HuluoboVariant.Standard)
                    {
                        earLSpring = earLPivot.gameObject.AddComponent<PixelSpringBone>();
                        earLSpring.ConfigureSingleBone(
                            earLPivot,
                            new Vector3(-0.015f, 0.241f, 0f),
                            springStiffness: 0.44f,
                            dampingRatio: 0.34f,
                            gravity: 0.04f,
                            maxConeDeg: 13f,
                            colliders: null,
                            colliderTipRadius: 0.020f,
                            breezeAmplitude: 0.22f,
                            breezePhase: i * 0.4f,
                            floorCollision: true,
                            floorRef: root.transform,
                            floorOffsetY: 0.02f);

                        earRSpring = earRPivot.gameObject.AddComponent<PixelSpringBone>();
                        earRSpring.ConfigureSingleBone(
                            earRPivot,
                            new Vector3(0.015f, 0.241f, 0f),
                            springStiffness: 0.44f,
                            dampingRatio: 0.34f,
                            gravity: 0.04f,
                            maxConeDeg: 13f,
                            colliders: null,
                            colliderTipRadius: 0.020f,
                            breezeAmplitude: 0.22f,
                            breezePhase: i * 0.4f + 0.5f,
                            floorCollision: true,
                            floorRef: root.transform,
                            floorOffsetY: 0.02f);
                    }

                    GameObject hpRoot = null;
                    if (sp.Variant == HuluoboVariant.Headphones)
                    {
                        var hpR = MountPart(headphonesPart, "Part_Headphones", headPivot, bodyMat, Vector3.zero, true);
                        if (hpR != null) hpRoot = hpR.transform.parent == headPivot ? hpR.gameObject : hpR.transform.parent.gameObject;
                    }

                    Renderer faceR = MountPart(facePart, "Part_FacePlate", headPivot, faceMat, Vector3.zero, false);

                    // 3. Articulated Cheer Paws + Dual Orange Glowsticks (toggled on in CheerGlowsticks / Sandbox!)
                    var armLPivot = new GameObject("ArmLPivot").transform;
                    armLPivot.SetParent(visuals, false);
                    armLPivot.SetLocalPositionAndRotation(armLPos, Quaternion.identity);
                    MountPart(cheerPawLPart, "Part_CheerPawL", armLPivot, bodyMat, Vector3.zero, true);
                    armLPivot.gameObject.SetActive(false);

                    var armRPivot = new GameObject("ArmRPivot").transform;
                    armRPivot.SetParent(visuals, false);
                    armRPivot.SetLocalPositionAndRotation(armRPos, Quaternion.identity);
                    MountPart(cheerPawRPart, "Part_CheerPawR", armRPivot, bodyMat, Vector3.zero, true);
                    armRPivot.gameObject.SetActive(false);

                    // 4. Articulated Pom-Pom Tail
                    var tailPivot = new GameObject("TailPivot").transform;
                    tailPivot.SetParent(visuals, false);
                    tailPivot.SetLocalPositionAndRotation(tailPos, Quaternion.identity);
                    MountPart(tailPart, "Part_Tail", tailPivot, bodyMat, Vector3.zero, true);

                    // 5. Overhead 12 FPS Pixel FX Billboard
                    Vector3 fxAnchor = sp.Variant == HuluoboVariant.Headphones ? fxHpPos : fxStdPos;
                    Renderer fxR = MountPart(fxPart, "Part_EmotionFX", visuals, sp.Variant == HuluoboVariant.Headphones ? musicFxMat : cheerFxMat, fxAnchor, false);
                    if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.15f; fxR.enabled = false; }

                    if (root.GetComponent<ProceduralBounceMotion>() == null)
                    {
                        var bounce = root.AddComponent<ProceduralBounceMotion>();
                        bounce.Configure(visuals, 3.0f, 0.06f, 0.05f, 4.4f, i * 0.7f);
                    }

                    var hm = root.GetComponent<HuluoboPixelMotion>() ?? root.AddComponent<HuluoboPixelMotion>();
                    hm.variant = sp.Variant;
                    hm.motion = HuluoboPixelMotion.MotionType.ExpressionOnly;
                    hm.visualRoot = visuals;
                    hm.headPivot = headPivot;
                    hm.earLPivot = earLPivot;
                    hm.earRPivot = earRPivot;
                    hm.armLPivot = armLPivot;
                    hm.armRPivot = armRPivot;
                    hm.tailPivot = tailPivot;
                    hm.headphonesRoot = hpRoot;
                    hm.earLSpringBone = earLSpring;
                    hm.earRSpringBone = earRSpring;
                    hm.facePlateRenderer = faceR;
                    hm.emotionFxRenderer = fxR;
                    hm.cheerSparksFxMaterial = cheerFxMat;
                    hm.musicNotesFxMaterial = musicFxMat;
                    hm.defaultExpression = sp.DefaultExpr;
                    hm.autoBlink = true;
                    hm.enableEmotionFx = false;
                    hm.forceGlowsticks = false;
                    hm.phaseOffset = i * 0.35f;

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
                    shadow.transform.localScale = new Vector3(0.46f, 0.42f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Huluobo prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        [MenuItem("Chu2u/Art/Rebuild Yatuanzi Mascot Prefabs")]
        public static void RebuildYatuanziPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildYatuanziPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct YatuanziPrefabSpec
        {
            public readonly string PrefabName;
            public readonly string PaletteName;
            public readonly Color ShadowTint;
            public readonly YatuanziExpression DefaultExpr;

            public YatuanziPrefabSpec(string prefabName, string paletteName, Color shadowTint, YatuanziExpression defaultExpr)
            {
                PrefabName = prefabName;
                PaletteName = paletteName;
                ShadowTint = shadowTint;
                DefaultExpr = defaultExpr;
            }
        }

        private static void BuildYatuanziPrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/Yatuanzi";
            string manifestPath = Path.GetFullPath($"{rootDir}/rig_manifest.json");
            if (!File.Exists(manifestPath))
                throw new System.InvalidOperationException($"Missing Yatuanzi rig_manifest.json: {manifestPath}");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject ImportPart(string partName)
            {
                string assetPath = $"{rootDir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Yatuanzi part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Yatuanzi part OBJ: {assetPath}");
            }

            GameObject bodyPart  = ImportPart("Body");
            GameObject haloPart  = ImportPart("Halo");
            GameObject wingLPart = ImportPart("WingL");
            GameObject wingRPart = ImportPart("WingR");
            GameObject tailPart  = ImportPart("Tail");
            GameObject facePart  = ImportPart("FacePlate");
            GameObject fxPart    = ImportPart("EmotionFX");

            Texture2D smugFxTex  = ImportPixelTexture($"{rootDir}/Tex_Yatuanzi_SmugSparkFX.png", TextureWrapMode.Clamp, true);
            Texture2D dizzyFxTex = ImportPixelTexture($"{rootDir}/Tex_Yatuanzi_DizzyFX.png",     TextureWrapMode.Clamp, true);

            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Yatuanzi shaders (PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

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

            string mJson = File.ReadAllText(manifestPath);
            Vector3 haloPos    = ReadVec3(mJson, "Halo",                     new Vector3( 0.000f,  0.326f,  0.008f));
            Vector3 wingLPos   = ReadVec3(mJson, "WingL",                    new Vector3(-0.196f, -0.012f, -0.028f));
            Vector3 wingRPos   = ReadVec3(mJson, "WingR",                    new Vector3( 0.196f, -0.012f, -0.028f));
            Vector3 tailPos    = ReadVec3(mJson, "Tail",                     new Vector3( 0.000f, -0.174f, -0.072f));
            Vector3 fxPos      = ReadVec3(mJson, "EmotionFX",                new Vector3( 0.000f,  0.483f,  0.000f));
            Vector3 tailTipRel = ReadVec3(mJson, "tail_spring_tip_unity_lh", new Vector3(-0.240f, -0.090f, -0.060f));
            const float hoverCenterY = 0.500f;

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
                m.SetFloat("_Rows", 1f);
                m.SetFloat("_FrameIndex", 0f);
                m.SetFloat("_RowIndex", 0f);
                m.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(m);
                return m;
            }

            Material smugFxMat  = MakeFxMat("M_Yatuanzi_SmugSparkFX", smugFxTex,  new Color(1.00f, 0.84f, 0.36f, 1f));
            Material dizzyFxMat = MakeFxMat("M_Yatuanzi_DizzyFX",     dizzyFxTex, new Color(0.98f, 0.72f, 0.90f, 1f));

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

            var specs = new[]
            {
                new YatuanziPrefabSpec("PF_Mascot_Yatuanzi_Black",     "Black",    new Color(0.60f, 0.56f, 0.68f, 1f), YatuanziExpression.SmugDefault),
                new YatuanziPrefabSpec("PF_Mascot_Yatuanzi_Pink",      "Pink",     new Color(0.74f, 0.64f, 0.78f, 1f), YatuanziExpression.SmugDefault),
                new YatuanziPrefabSpec("PF_Mascot_Yatuanzi_White",     "White",    new Color(0.72f, 0.72f, 0.84f, 1f), YatuanziExpression.FakeInnocent),
                new YatuanziPrefabSpec("PF_Mascot_Yatuanzi_Mint",      "Mint",     new Color(0.64f, 0.76f, 0.82f, 1f), YatuanziExpression.SchemingSquint),
                new YatuanziPrefabSpec("PF_Mascot_Yatuanzi_Lavender",  "Lavender", new Color(0.66f, 0.62f, 0.82f, 1f), YatuanziExpression.EvilGrin),
                new YatuanziPrefabSpec("PF_Mascot_Yatuanzi_Lemon",     "Lemon",    new Color(0.76f, 0.68f, 0.62f, 1f), YatuanziExpression.GloatLaugh),
                new YatuanziPrefabSpec("PF_Mascot_Yatuanzi_GiantBoss", "Lemon",    new Color(0.74f, 0.64f, 0.58f, 1f), YatuanziExpression.EvilGrin),
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                Texture2D paletteTex = ImportPixelTexture($"{rootDir}/Tex_Yatuanzi_{sp.PaletteName}_Palette.png", TextureWrapMode.Clamp, false);
                Texture2D faceTex    = ImportPixelTexture($"{rootDir}/Tex_Face_Yatuanzi_{sp.PaletteName}_Sheet.png", TextureWrapMode.Clamp, true);

                // Profile 0.25 (SoftChromaticActor): crisp silhouette + zero internal black rings on orb + zero floor halo!
                Material bodyMat = LoadOrCreateMat($"M_Yatuanzi_{sp.PaletteName}_Palette", toonShader);
                bodyMat.SetTexture("_BaseMap", paletteTex);
                bodyMat.SetColor("_BaseColor", Color.white);
                bodyMat.SetColor("_ShadowTint", sp.ShadowTint);
                bodyMat.SetColor("_OutlineColor", new Color(0.16f, 0.13f, 0.16f, 1f));
                bodyMat.SetFloat("_OutlineWidth", 0f);
                bodyMat.SetFloat("_Visibility", 1f);
                bodyMat.SetFloat("_DitherFade", 1f);
                bodyMat.SetFloat("_EnableSphereDither", 0f);
                bodyMat.SetFloat("_StencilRef", 0f);
                bodyMat.SetFloat("_InternalOutlineMask", 0.25f);
                bodyMat.SetFloat("_Cull", 2f);
                EditorUtility.SetDirty(bodyMat);

                if (sp.PaletteName == "Black")
                {
                    Material cmpMat = LoadOrCreateMat("M_Yatuanzi_Black_Outline00", toonShader);
                    cmpMat.CopyPropertiesFromMaterial(bodyMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                Material faceMat = LoadOrCreateMat($"M_Yatuanzi_{sp.PaletteName}_FacePlate", faceShader);
                faceMat.SetTexture("_BaseMap", faceTex);
                faceMat.SetColor("_BaseColor", Color.white);
                faceMat.SetFloat("_Cols", 4f);
                faceMat.SetFloat("_Rows", 2f);
                faceMat.SetFloat("_CommonCount", 16f);
                faceMat.SetFloat("_HasUniqueMap", 0f);
                faceMat.SetFloat("_ExprIndex", (float)sp.DefaultExpr);
                faceMat.SetFloat("_EyeMaskMinY", 1f);
                faceMat.SetFloat("_OverHairAlpha", 0f);
                faceMat.SetFloat("_AlphaCutoff", 0.16f);
                EditorUtility.SetDirty(faceMat);

                string prefabPath = $"{PrefabRootDir}/Companions/{sp.PrefabName}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(sp.PrefabName);
                try
                {
                    Transform visuals = root.transform.Find("Visuals");
                    if (visuals == null)
                    {
                        visuals = new GameObject("Visuals").transform;
                        visuals.SetParent(root.transform, false);
                    }
                    visuals.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    visuals.localScale = Vector3.one;

                    if (!visuals.TryGetComponent<PixelPolicyNode>(out var policy))
                        policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                    policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                    policy.rotationMode = PixelRotationMode.Quantized16Dir;
                    policy.scaleMode = PixelScaleMode.DiscreteLevels;
                    policy.scaleLevels = new[] { 0.72f, 0.84f, 0.92f, 0.96f, 1f, 1.04f, 1.08f, 1.16f, 1.24f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    // Floating OrbRoot centered at Y = 0.50m (orb bottom permanently hovers at ~0.30m above ground!)
                    var orbRoot = new GameObject("OrbRoot").transform;
                    orbRoot.SetParent(visuals, false);
                    orbRoot.SetLocalPositionAndRotation(new Vector3(0f, hoverCenterY, 0f), Quaternion.identity);

                    // 1. Main Plump Orb + Curled Gold-Striped Demon Horns
                    MountPart(bodyPart, "Part_Body", orbRoot, bodyMat, Vector3.zero, true);

                    // 2. Detached Floating Gothic Diamond Halo (12 FPS PixelFloatingFollowNode!)
                    var haloPivot = new GameObject("HaloPivot").transform;
                    haloPivot.SetParent(orbRoot, false);
                    haloPivot.SetLocalPositionAndRotation(haloPos, Quaternion.identity);
                    MountPart(haloPart, "Part_Halo", haloPivot, bodyMat, Vector3.zero, true);
                    var haloFloat = haloPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                    haloFloat.Configure(
                        posStiffness: 14.5f,
                        posDamping: 0.56f,
                        driftRadius: 0.055f,
                        rotFollowSpeed: 12.0f,
                        maxTiltDeg: 10.0f,
                        hoverAmpY: 0.016f,
                        hoverAmpXZ: 0.004f,
                        speed: 2.35f,
                        phase: i * 0.65f,
                        floorRef: root.transform,
                        floorY: 0.04f,
                        radius: 0.030f);

                    // 3. Independent Articulated Bat Wings (Left & Right)
                    var wingLPivot = new GameObject("WingLPivot").transform;
                    wingLPivot.SetParent(orbRoot, false);
                    wingLPivot.SetLocalPositionAndRotation(wingLPos, Quaternion.identity);
                    MountPart(wingLPart, "Part_WingL", wingLPivot, bodyMat, Vector3.zero, true);

                    var wingRPivot = new GameObject("WingRPivot").transform;
                    wingRPivot.SetParent(orbRoot, false);
                    wingRPivot.SetLocalPositionAndRotation(wingRPos, Quaternion.identity);
                    MountPart(wingRPart, "Part_WingR", wingRPivot, bodyMat, Vector3.zero, true);

                    // 4. Swept Heart-Tipped Demon Tail + Gold Ruby Charm (12 FPS PixelSpringBone layered over sway!)
                    var tailPivot = new GameObject("TailPivot").transform;
                    tailPivot.SetParent(orbRoot, false);
                    tailPivot.SetLocalPositionAndRotation(tailPos, Quaternion.identity);
                    MountPart(tailPart, "Part_Tail", tailPivot, bodyMat, Vector3.zero, true);
                    var tailSpring = tailPivot.gameObject.AddComponent<PixelSpringBone>();
                    tailSpring.ConfigureSingleBone(
                        tailPivot,
                        tailTipRel,
                        springStiffness: 0.42f,
                        dampingRatio: 0.34f,
                        gravity: 0.08f,
                        maxConeDeg: 18f,
                        colliders: null,
                        colliderTipRadius: 0.030f,
                        breezeAmplitude: 0.32f,
                        breezePhase: i * 0.55f,
                        floorCollision: true,
                        floorRef: root.transform,
                        floorOffsetY: 0.04f);

                    // 5. Conformal Matte Smug FacePlate & Overhead 12 FPS Pixel FX
                    Renderer faceR = MountPart(facePart, "Part_FacePlate", orbRoot, faceMat, Vector3.zero, false);
                    Renderer fxR   = MountPart(fxPart,   "Part_EmotionFX", orbRoot, smugFxMat, fxPos, false);
                    if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.08f; fxR.enabled = false; }

                    // 6. Ground Contact Shadow (stays on floor Y=0.012m, inversely scales with orb levitation height!)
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
                    shadow.transform.localScale = new Vector3(0.54f, 0.50f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    // Preserve ProceduralBounceMotion for dungeon play (targets orbRoot so floating height is preserved!)
                    var bounce = root.GetComponent<ProceduralBounceMotion>() ?? root.AddComponent<ProceduralBounceMotion>();
                    bounce.Configure(orbRoot, 2.8f, 0.05f, 0.055f, 3.5f, i * 0.6f);

                    var ym = root.GetComponent<YatuanziPixelMotion>() ?? root.AddComponent<YatuanziPixelMotion>();
                    ym.motion = YatuanziPixelMotion.MotionType.ExpressionOnly;
                    ym.visualRoot = visuals;
                    ym.orbRoot = orbRoot;
                    ym.haloPivot = haloPivot;
                    ym.wingLPivot = wingLPivot;
                    ym.wingRPivot = wingRPivot;
                    ym.tailPivot = tailPivot;
                    ym.contactShadow = shadow.transform;
                    ym.hoverCenterY = hoverCenterY;
                    ym.contactShadowBaseScale = new Vector3(0.54f, 0.50f, 1f);
                    ym.haloFloatNode = haloFloat;
                    ym.tailSpringBone = tailSpring;
                    ym.facePlateRenderer = faceR;
                    ym.emotionFxRenderer = fxR;
                    ym.smugSparkFxMaterial = smugFxMat;
                    ym.dizzyFxMaterial = dizzyFxMat;
                    ym.defaultExpression = sp.DefaultExpr;
                    ym.enableEmotionFx = false;
                    ym.turboFlap = false;
                    ym.phaseOffset = i * 0.35f;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Yatuanzi prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        [MenuItem("Chu2u/Art/Rebuild Lingjuli Mascot Prefabs")]
        public static void RebuildLingjuliPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildLingjuliPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct LingjuliPrefabSpec
        {
            public readonly string PrefabName;
            public readonly string PaletteName;
            public readonly LingjuliSpecies Species;
            public readonly Color ShadowTint;
            public readonly LingjuliExpression DefaultExpr;

            public LingjuliPrefabSpec(
                string prefabName, string paletteName, LingjuliSpecies species,
                Color shadowTint, LingjuliExpression defaultExpr)
            {
                PrefabName = prefabName;
                PaletteName = paletteName;
                Species = species;
                ShadowTint = shadowTint;
                DefaultExpr = defaultExpr;
            }
        }

        private static void BuildLingjuliPrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/Lingjuli";
            string catManifestPath = Path.GetFullPath($"{rootDir}/Cat/rig_manifest.json");
            string dogManifestPath = Path.GetFullPath($"{rootDir}/Dog/rig_manifest.json");
            if (!File.Exists(catManifestPath) || !File.Exists(dogManifestPath))
                throw new System.InvalidOperationException($"Missing Lingjuli Cat/Dog rig_manifest.json under {rootDir}");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject ImportPart(string subFolder, string partName)
            {
                string assetPath = $"{rootDir}/{subFolder}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Lingjuli part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Lingjuli part OBJ: {assetPath}");
            }

            // Cat (Main Form: Lingjuli) parts
            GameObject catBody  = ImportPart("Cat", "Body");
            GameObject catHead  = ImportPart("Cat", "Head");
            GameObject catEarL  = ImportPart("Cat", "EarL");
            GameObject catEarR  = ImportPart("Cat", "EarR");
            GameObject catTail0 = ImportPart("Cat", "Tail_0");
            GameObject catTail1 = ImportPart("Cat", "Tail_1");
            GameObject catFace  = ImportPart("Cat", "FacePlate");
            GameObject catFx    = ImportPart("Cat", "EmotionFX");

            // Dog (Variant Form: Lingjuli_Dog) parts
            GameObject dogBody  = ImportPart("Dog", "Body");
            GameObject dogHead  = ImportPart("Dog", "Head");
            GameObject dogEarL  = ImportPart("Dog", "EarL");
            GameObject dogEarR  = ImportPart("Dog", "EarR");
            GameObject dogTail  = ImportPart("Dog", "Tail");
            GameObject dogFace  = ImportPart("Dog", "FacePlate");
            GameObject dogFx    = ImportPart("Dog", "EmotionFX");

            Texture2D catFaceTex = ImportPixelTexture($"{rootDir}/Tex_Face_Lingjuli_Cat_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D dogFaceTex = ImportPixelTexture($"{rootDir}/Tex_Face_Lingjuli_Dog_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D heartFxTex = ImportPixelTexture($"{rootDir}/Tex_Lingjuli_DigitalHeartFX.png", TextureWrapMode.Clamp, true);
            Texture2D sleepFxTex = ImportPixelTexture($"{rootDir}/Tex_Lingjuli_SleepZzzFX.png", TextureWrapMode.Clamp, true);
            Texture2D dizzyFxTex = ImportPixelTexture($"{rootDir}/Tex_Lingjuli_DizzyGlitchFX.png", TextureWrapMode.Clamp, true);

            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Lingjuli shaders (PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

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

            string catJson = File.ReadAllText(catManifestPath);
            Vector3 catHeadPos  = ReadVec3(catJson, "Head",             new Vector3( 0.000f, 0.239f,  0.000f));
            Vector3 catEarLRel  = ReadVec3(catJson, "EarL_UnderHead",   new Vector3(-0.136f, 0.212f, -0.014f));
            Vector3 catEarRRel  = ReadVec3(catJson, "EarR_UnderHead",   new Vector3( 0.136f, 0.212f, -0.014f));
            Vector3 catTail0Pos = ReadVec3(catJson, "Tail0",            new Vector3(-0.014f, 0.089f, -0.227f));
            Vector3 catTail1Rel = ReadVec3(catJson, "Tail1_UnderTail0", new Vector3(-0.080f, 0.097f, -0.070f));
            Vector3 catTailTip  = ReadVec3(catJson, "Tail1_LeafTip",    new Vector3(-0.007f, 0.170f, -0.033f));
            Vector3 catFxPos    = ReadVec3(catJson, "EmotionFX",        new Vector3( 0.000f, 0.660f,  0.000f));

            string dogJson = File.ReadAllText(dogManifestPath);
            Vector3 dogHeadPos  = ReadVec3(dogJson, "Head",             new Vector3( 0.000f, 0.230f,  0.000f));
            Vector3 dogEarLRel  = ReadVec3(dogJson, "EarL_UnderHead",   new Vector3(-0.160f, 0.236f, -0.021f));
            Vector3 dogEarRRel  = ReadVec3(dogJson, "EarR_UnderHead",   new Vector3( 0.160f, 0.236f, -0.021f));
            Vector3 dogEarLTip  = ReadVec3(dogJson, "EarL_SpringTip",   new Vector3(-0.037f,-0.223f,  0.004f));
            Vector3 dogEarRTip  = ReadVec3(dogJson, "EarR_SpringTip",   new Vector3( 0.037f,-0.223f,  0.004f));
            Vector3 dogTailPos  = ReadVec3(dogJson, "Tail",             new Vector3( 0.000f, 0.113f, -0.217f));
            Vector3 dogFxPos    = ReadVec3(dogJson, "EmotionFX",        new Vector3( 0.000f, 0.605f,  0.000f));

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
                m.SetFloat("_Rows", 1f);
                m.SetFloat("_FrameIndex", 0f);
                m.SetFloat("_RowIndex", 0f);
                m.SetFloat("_AlphaCutoff", 0.15f);
                EditorUtility.SetDirty(m);
                return m;
            }

            Material heartFxMat = MakeFxMat("M_Lingjuli_DigitalHeartFX", heartFxTex, Color.white);
            Material sleepFxMat = MakeFxMat("M_Lingjuli_SleepZzzFX",     sleepFxTex, Color.white);
            Material dizzyFxMat = MakeFxMat("M_Lingjuli_DizzyGlitchFX",  dizzyFxTex, Color.white);

            Material MakeFaceMat(string matName, Texture2D tex)
            {
                Material fm = LoadOrCreateMat(matName, faceShader);
                fm.SetTexture("_BaseMap", tex);
                fm.SetColor("_BaseColor", Color.white);
                fm.SetFloat("_Cols", 4f);
                fm.SetFloat("_Rows", 2f);
                fm.SetFloat("_CommonCount", 16f);
                fm.SetFloat("_HasUniqueMap", 0f);
                fm.SetFloat("_ExprIndex", 0f);
                fm.SetFloat("_EyeMaskMinY", 1f);
                fm.SetFloat("_OverHairAlpha", 0f);
                fm.SetFloat("_AlphaCutoff", 0.16f);
                EditorUtility.SetDirty(fm);
                return fm;
            }

            Material catFaceMat = MakeFaceMat("M_Lingjuli_Cat_FacePlate", catFaceTex);
            Material dogFaceMat = MakeFaceMat("M_Lingjuli_Dog_FacePlate", dogFaceTex);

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

            var specs = new[]
            {
                new LingjuliPrefabSpec("PF_Mascot_Lingjuli",             "Standard",    LingjuliSpecies.Cat, new Color(0.78f, 0.75f, 0.78f, 1f), LingjuliExpression.Idle),
                new LingjuliPrefabSpec("PF_Mascot_Lingjuli_Dog",         "Standard",    LingjuliSpecies.Dog, new Color(0.78f, 0.75f, 0.78f, 1f), LingjuliExpression.Idle),
                new LingjuliPrefabSpec("PF_Mascot_Lingjuli_DigitalBoss", "DigitalBoss", LingjuliSpecies.Cat, new Color(0.66f, 0.78f, 0.84f, 1f), LingjuliExpression.Angry),
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                Texture2D paletteTex = ImportPixelTexture($"{rootDir}/Tex_Lingjuli_{sp.PaletteName}_Palette.png", TextureWrapMode.Clamp, false);

                // Profile 0.25 (SoftChromaticActor): crisp warm-chromatic outline on milk-white fur + zero internal dark noise!
                Material bodyMat = LoadOrCreateMat($"M_Lingjuli_{sp.PaletteName}_Palette", toonShader);
                bodyMat.SetTexture("_BaseMap", paletteTex);
                bodyMat.SetColor("_BaseColor", Color.white);
                bodyMat.SetColor("_ShadowTint", sp.ShadowTint);
                bodyMat.SetColor("_OutlineColor", new Color(0.28f, 0.22f, 0.20f, 1f));
                bodyMat.SetFloat("_OutlineWidth", 0f);
                bodyMat.SetFloat("_Visibility", 1f);
                bodyMat.SetFloat("_DitherFade", 1f);
                bodyMat.SetFloat("_EnableSphereDither", 0f);
                bodyMat.SetFloat("_StencilRef", 0f);
                bodyMat.SetFloat("_InternalOutlineMask", 0.25f);
                bodyMat.SetFloat("_Cull", 2f);
                EditorUtility.SetDirty(bodyMat);

                if (sp.PaletteName == "Standard")
                {
                    Material cmpMat = LoadOrCreateMat("M_Lingjuli_Standard_Outline00", toonShader);
                    cmpMat.CopyPropertiesFromMaterial(bodyMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                string prefabPath = $"{PrefabRootDir}/Companions/{sp.PrefabName}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(sp.PrefabName);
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
                    policy.scaleLevels = new[] { 0.56f, 0.62f, 0.72f, 0.84f, 0.90f, 0.95f, 1f, 1.05f, 1.11f, 1.16f, 1.32f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    bool isDog = sp.Species == LingjuliSpecies.Dog;
                    MountPart(isDog ? dogBody : catBody, "Part_Body", visuals, bodyMat, Vector3.zero, true);

                    var headPivot = new GameObject("HeadPivot").transform;
                    headPivot.SetParent(visuals, false);
                    headPivot.SetLocalPositionAndRotation(isDog ? dogHeadPos : catHeadPos, Quaternion.identity);
                    MountPart(isDog ? dogHead : catHead, "Part_Head", headPivot, bodyMat, Vector3.zero, true);

                    var earLPivot = new GameObject("EarLPivot").transform;
                    earLPivot.SetParent(headPivot, false);
                    earLPivot.SetLocalPositionAndRotation(isDog ? dogEarLRel : catEarLRel, Quaternion.identity);
                    MountPart(isDog ? dogEarL : catEarL, "Part_EarL", earLPivot, bodyMat, Vector3.zero, true);

                    var earRPivot = new GameObject("EarRPivot").transform;
                    earRPivot.SetParent(headPivot, false);
                    earRPivot.SetLocalPositionAndRotation(isDog ? dogEarRRel : catEarRRel, Quaternion.identity);
                    MountPart(isDog ? dogEarR : catEarR, "Part_EarR", earRPivot, bodyMat, Vector3.zero, true);

                    Transform tailPivot = new GameObject("TailPivot").transform;
                    tailPivot.SetParent(visuals, false);
                    Transform tailTipPivot = null;
                    PixelSpringBone tailSpring = null;
                    PixelSpringBone earLSpring = null;
                    PixelSpringBone earRSpring = null;

                    if (!isDog)
                    {
                        // Cat: 2-segment curled fluffy cat tail driven by 12 FPS PixelSpringBone!
                        tailPivot.SetLocalPositionAndRotation(catTail0Pos, Quaternion.identity);
                        MountPart(catTail0, "Part_Tail_0", tailPivot, bodyMat, Vector3.zero, true);

                        tailTipPivot = new GameObject("TailTipPivot").transform;
                        tailTipPivot.SetParent(tailPivot, false);
                        tailTipPivot.SetLocalPositionAndRotation(catTail1Rel, Quaternion.identity);
                        MountPart(catTail1, "Part_Tail_1", tailTipPivot, bodyMat, Vector3.zero, true);

                        tailSpring = tailPivot.gameObject.AddComponent<PixelSpringBone>();
                        tailSpring.ConfigureChain(
                            new[] { tailPivot, tailTipPivot },
                            leafLocalTip: catTailTip,
                            springStiffness: 0.34f,
                            dampingRatio: 0.26f,
                            gravity: 0.06f,
                            maxConeDeg: 28f,
                            tipScale: 0.50f,
                            excludeRoot: true, // Root tailPivot keeps crisp 12 FPS animated wag while upper tail follows softly!
                            colliders: null,
                            colliderTipRadius: 0.025f,
                            floorCollision: true,
                            floorRef: root.transform,
                            floorOffsetY: 0.02f,
                            breezeAmplitude: 0.55f,
                            breezePhase: i * 0.6f,
                            breezeSpeed: 2.2f);
                    }
                    else
                    {
                        // Dog: snappy pom-pom tail + soft gravity-floppy ears on 12 FPS PixelSpringBone!
                        tailPivot.SetLocalPositionAndRotation(dogTailPos, Quaternion.identity);
                        MountPart(dogTail, "Part_Tail", tailPivot, bodyMat, Vector3.zero, true);

                        earLSpring = earLPivot.gameObject.AddComponent<PixelSpringBone>();
                        earLSpring.ConfigureSingleBone(
                            earLPivot,
                            dogEarLTip,
                            springStiffness: 0.44f,
                            dampingRatio: 0.32f,
                            gravity: 0.85f,
                            maxConeDeg: 20f,
                            colliders: null,
                            colliderTipRadius: 0.020f,
                            breezeAmplitude: 0.25f,
                            breezePhase: 0.2f,
                            floorCollision: true,
                            floorRef: root.transform,
                            floorOffsetY: 0.02f);

                        earRSpring = earRPivot.gameObject.AddComponent<PixelSpringBone>();
                        earRSpring.ConfigureSingleBone(
                            earRPivot,
                            dogEarRTip,
                            springStiffness: 0.44f,
                            dampingRatio: 0.32f,
                            gravity: 0.85f,
                            maxConeDeg: 20f,
                            colliders: null,
                            colliderTipRadius: 0.020f,
                            breezeAmplitude: 0.25f,
                            breezePhase: 0.9f,
                            floorCollision: true,
                            floorRef: root.transform,
                            floorOffsetY: 0.02f);
                    }

                    Renderer faceR = MountPart(isDog ? dogFace : catFace, "Part_FacePlate", headPivot, isDog ? dogFaceMat : catFaceMat, Vector3.zero, false);
                    Renderer fxR   = MountPart(isDog ? dogFx : catFx, "Part_EmotionFX", visuals, heartFxMat, isDog ? dogFxPos : catFxPos, false);
                    if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.15f; fxR.enabled = false; }

                    if (root.GetComponent<ProceduralBounceMotion>() == null)
                    {
                        var bounce = root.AddComponent<ProceduralBounceMotion>();
                        bounce.Configure(visuals, 3.0f, 0.06f, 0.05f, 4.4f, i * 0.7f);
                    }

                    var lm = root.GetComponent<LingjuliPixelMotion>() ?? root.AddComponent<LingjuliPixelMotion>();
                    lm.species = sp.Species;
                    lm.motion = LingjuliPixelMotion.MotionType.ExpressionOnly;
                    lm.visualRoot = visuals;
                    lm.headPivot = headPivot;
                    lm.earLPivot = earLPivot;
                    lm.earRPivot = earRPivot;
                    lm.tailPivot = tailPivot;
                    lm.tailTipPivot = tailTipPivot;
                    lm.tailSpringBone = tailSpring;
                    lm.earLSpringBone = earLSpring;
                    lm.earRSpringBone = earRSpring;
                    lm.facePlateRenderer = faceR;
                    lm.emotionFxRenderer = fxR;
                    lm.digitalHeartFxMaterial = heartFxMat;
                    lm.sleepZzzFxMaterial = sleepFxMat;
                    lm.dizzyGlitchFxMaterial = dizzyFxMat;
                    lm.defaultExpression = sp.DefaultExpr;
                    lm.autoBlink = true;
                    lm.enableEmotionFx = false;
                    lm.phaseOffset = i * 0.35f;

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
                    shadow.transform.localScale = new Vector3(0.46f, 0.44f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Lingjuli prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        [MenuItem("Chu2u/Art/Rebuild Rongrongmin Mascot Prefabs")]
        public static void RebuildRongrongminPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildRongrongminPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct RongrongminPrefabSpec
        {
            public readonly string PrefabName;
            public readonly string VariantKey;
            public readonly string FaceTheme;
            public readonly Color BaseColor, CoreTint, ShadowTint, InnerFresnel, RimColor, MatCapColor, SparkleColor, EyeColor, EyeRimColor;
            public readonly float CoreDepth, InnerStrength, RimStrength, MatCapStrength, SparkleStrength, EmissionBoost;
            public readonly bool IsAngelBoss;
            public readonly RongrongminExpression DefaultExpr;

            public RongrongminPrefabSpec(
                string prefabName, string variantKey, string faceTheme,
                Color baseColor, Color coreTint, Color shadowTint, Color innerFresnel, Color rimColor,
                Color matCapColor, Color sparkleColor, Color eyeColor, Color eyeRimColor,
                float coreDepth, float innerStrength, float rimStrength, float matCapStrength, float sparkleStrength, float emissionBoost,
                bool isAngelBoss, RongrongminExpression defaultExpr)
            {
                PrefabName = prefabName; VariantKey = variantKey; FaceTheme = faceTheme;
                BaseColor = baseColor; CoreTint = coreTint; ShadowTint = shadowTint; InnerFresnel = innerFresnel; RimColor = rimColor;
                MatCapColor = matCapColor; SparkleColor = sparkleColor; EyeColor = eyeColor; EyeRimColor = eyeRimColor;
                CoreDepth = coreDepth; InnerStrength = innerStrength; RimStrength = rimStrength; MatCapStrength = matCapStrength;
                SparkleStrength = sparkleStrength; EmissionBoost = emissionBoost;
                IsAngelBoss = isAngelBoss; DefaultExpr = defaultExpr;
            }
        }

        private static void BuildRongrongminPrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/Rongrongmin";
            string manifestPath = Path.GetFullPath($"{rootDir}/rig_manifest.json");
            if (!File.Exists(manifestPath))
                throw new System.InvalidOperationException($"Missing Rongrongmin rig_manifest.json: {manifestPath}");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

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

            GameObject ImportPart(string partName)
            {
                string assetPath = $"{rootDir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Rongrongmin part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Rongrongmin part OBJ: {assetPath}");
            }

            GameObject bodyPart      = ImportPart("Body");
            GameObject earLPart      = ImportPart("EarL");
            GameObject earRPart      = ImportPart("EarR");
            GameObject tailPart      = ImportPart("Tail");
            GameObject eyeLPart      = ImportPart("EyeL");
            GameObject eyeRPart      = ImportPart("EyeR");
            GameObject nosePart      = ImportPart("Nose");
            GameObject bowPart       = ImportPart("Bow");
            GameObject facePart      = ImportPart("FacePlate");
            GameObject haloPart      = ImportPart("AngelHalo");
            GameObject tailHaloPart  = ImportPart("TailHalo");
            GameObject chestHeartPrt = ImportPart("ChestHeart");
            GameObject fxPart        = ImportPart("EmotionFX");

            Texture2D matCapTex       = ImportSmoothTexture($"{CharacterArtDir}/CosmicCat/Tex_MatCap_SolidJelly.png");
            Texture2D stdFaceTex      = ImportPixelTexture($"{rootDir}/Tex_Face_Rongrongmin_Standard_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D midFaceTex      = ImportPixelTexture($"{rootDir}/Tex_Face_Rongrongmin_Midnight_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D dreamFxTex      = ImportPixelTexture($"{rootDir}/Tex_Rongrongmin_DreamSparkFX.png", TextureWrapMode.Clamp, true);

            Shader dreamShader = Shader.Find("Chu2u/RongrongminDreamJelly");
            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (dreamShader == null || toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Rongrongmin shaders (RongrongminDreamJelly / PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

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

            string mJson = File.ReadAllText(manifestPath);
            Vector3 earLPos       = ReadVec3(mJson, "EarL",       new Vector3(-0.153f, 0.460f,  0.106f));
            Vector3 earRPos       = ReadVec3(mJson, "EarR",       new Vector3( 0.150f, 0.463f,  0.107f));
            Vector3 tailPos       = ReadVec3(mJson, "Tail",       new Vector3(-0.116f, 0.169f, -0.201f));
            Vector3 eyeLPos       = ReadVec3(mJson, "EyeL",       new Vector3(-0.088f, 0.332f,  0.274f));
            Vector3 eyeRPos       = ReadVec3(mJson, "EyeR",       new Vector3( 0.088f, 0.336f,  0.274f));
            Vector3 angelHaloPos  = ReadVec3(mJson, "AngelHalo",  new Vector3( 0.000f, 0.675f,  0.198f));
            Vector3 tailHaloPos   = ReadVec3(mJson, "TailHalo",   new Vector3(-0.132f, 0.348f, -0.236f));
            Vector3 chestHeartPos = ReadVec3(mJson, "ChestHeart", new Vector3( 0.000f, 0.113f,  0.318f));
            Vector3 fxPos         = ReadVec3(mJson, "EmotionFX",  new Vector3( 0.000f, 0.645f,  0.188f));
            const float hoverBaseY = 0.30f;

            Material LoadOrCreateMat(string matName, Shader sh)
            {
                string p = $"{PaletteMatDir}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = sh; }
                return m;
            }

            Material MakeFaceMat(string matName, Texture2D tex)
            {
                Material fm = LoadOrCreateMat(matName, faceShader);
                fm.SetTexture("_BaseMap", tex);
                fm.SetColor("_BaseColor", Color.white);
                fm.SetFloat("_Cols", 4f);
                fm.SetFloat("_Rows", 2f);
                fm.SetFloat("_CommonCount", 16f);
                fm.SetFloat("_HasUniqueMap", 0f);
                fm.SetFloat("_ExprIndex", 0f);
                fm.SetFloat("_EyeMaskMinY", 1f);
                fm.SetFloat("_OverHairAlpha", 0f);
                fm.SetFloat("_AlphaCutoff", 0.16f);
                EditorUtility.SetDirty(fm);
                return fm;
            }

            Material stdFaceMat = MakeFaceMat("M_Rongrongmin_Standard_FacePlate", stdFaceTex);
            Material midFaceMat = MakeFaceMat("M_Rongrongmin_Midnight_FacePlate", midFaceTex);

            Material dreamFxMat = LoadOrCreateMat("M_Rongrongmin_DreamSparkFX", stripShader);
            dreamFxMat.SetTexture("_BaseMap", dreamFxTex);
            dreamFxMat.SetColor("_BaseColor", Color.white);
            dreamFxMat.SetFloat("_Cols", 6f);
            dreamFxMat.SetFloat("_Rows", 1f);
            dreamFxMat.SetFloat("_FrameIndex", 0f);
            dreamFxMat.SetFloat("_RowIndex", 0f);
            dreamFxMat.SetFloat("_AlphaCutoff", 0.15f);
            EditorUtility.SetDirty(dreamFxMat);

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

            var specs = new[]
            {
                // 1. Standard Dream Pink-White Translucent Flying Puppy
                new RongrongminPrefabSpec(
                    "PF_Mascot_Rongrongmin", "Standard", "Standard",
                    baseColor:    new Color(0.99f, 0.95f, 0.96f, 1f),
                    coreTint:     new Color(0.97f, 0.85f, 0.90f, 1f),
                    shadowTint:   new Color(0.84f, 0.76f, 0.86f, 1f),
                    innerFresnel: new Color(1.00f, 0.76f, 0.87f, 1f),
                    rimColor:     new Color(1.00f, 0.97f, 0.99f, 1f),
                    matCapColor:  new Color(1.00f, 0.95f, 0.98f, 1f),
                    sparkleColor: new Color(1.00f, 0.98f, 1.00f, 1f),
                    eyeColor:     new Color(0.64f, 0.24f, 0.39f, 1f),
                    eyeRimColor:  new Color(1.00f, 0.92f, 0.96f, 1f),
                    coreDepth: 0.34f, innerStrength: 0.66f, rimStrength: 0.68f, matCapStrength: 0.56f, sparkleStrength: 0.32f, emissionBoost: 0.12f,
                    isAngelBoss: false, defaultExpr: RongrongminExpression.Idle),
                // 2. Midnight Starry-Night Black Puppy Variant (tribute to Mofu's shoulder black dog!)
                new RongrongminPrefabSpec(
                    "PF_Mascot_Rongrongmin_Midnight", "Midnight", "Midnight",
                    baseColor:    new Color(0.28f, 0.24f, 0.35f, 1f),
                    coreTint:     new Color(0.21f, 0.18f, 0.28f, 1f),
                    shadowTint:   new Color(0.46f, 0.40f, 0.58f, 1f),
                    innerFresnel: new Color(0.82f, 0.58f, 0.88f, 1f),
                    rimColor:     new Color(0.99f, 0.88f, 0.96f, 1f),
                    matCapColor:  new Color(0.98f, 0.86f, 0.98f, 1f),
                    sparkleColor: new Color(1.00f, 0.92f, 0.98f, 1f),
                    eyeColor:     new Color(0.92f, 0.42f, 0.62f, 1f),
                    eyeRimColor:  new Color(1.00f, 0.90f, 0.96f, 1f),
                    coreDepth: 0.42f, innerStrength: 0.54f, rimStrength: 0.72f, matCapStrength: 0.52f, sparkleStrength: 0.54f, emissionBoost: 0.10f,
                    isAngelBoss: false, defaultExpr: RongrongminExpression.Idle),
                // 3. 1.55x Giant Dream Angel Boss (radiant white angel halos + floating/held glowing pink chest heart!)
                new RongrongminPrefabSpec(
                    "PF_Mascot_Rongrongmin_AngelBoss", "AngelBoss", "Standard",
                    baseColor:    new Color(1.00f, 0.94f, 0.96f, 1f),
                    coreTint:     new Color(0.98f, 0.80f, 0.88f, 1f),
                    shadowTint:   new Color(0.86f, 0.75f, 0.88f, 1f),
                    innerFresnel: new Color(1.00f, 0.72f, 0.86f, 1f),
                    rimColor:     new Color(1.00f, 0.98f, 1.00f, 1f),
                    matCapColor:  new Color(1.00f, 0.96f, 0.99f, 1f),
                    sparkleColor: new Color(1.00f, 0.97f, 0.88f, 1f),
                    eyeColor:     new Color(0.68f, 0.24f, 0.42f, 1f),
                    eyeRimColor:  new Color(1.00f, 0.95f, 0.98f, 1f),
                    coreDepth: 0.38f, innerStrength: 0.72f, rimStrength: 0.76f, matCapStrength: 0.66f, sparkleStrength: 0.44f, emissionBoost: 0.16f,
                    isAngelBoss: true, defaultExpr: RongrongminExpression.StarryDream),
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];

                // 1. Dream-Jelly Body Material (Profile 0.50: Luminous pink-white dream halo, ZERO black internal rings!)
                Material bodyMat = LoadOrCreateMat($"M_Rongrongmin_{sp.VariantKey}_DreamBody", dreamShader);
                bodyMat.SetTexture("_MatCapTex", matCapTex);
                bodyMat.SetColor("_BaseColor", sp.BaseColor);
                bodyMat.SetColor("_CoreTint", sp.CoreTint);
                bodyMat.SetFloat("_CoreDepthStrength", sp.CoreDepth);
                bodyMat.SetColor("_ShadowTint", sp.ShadowTint);
                bodyMat.SetColor("_InnerFresnelColor", sp.InnerFresnel);
                bodyMat.SetFloat("_InnerFresnelPower", 1.55f);
                bodyMat.SetFloat("_InnerFresnelStrength", sp.InnerStrength);
                bodyMat.SetColor("_RimColor", sp.RimColor);
                bodyMat.SetFloat("_RimPower", 2.45f);
                bodyMat.SetFloat("_RimThreshold", 0.32f);
                bodyMat.SetFloat("_RimFeather", 0.12f);
                bodyMat.SetFloat("_RimStrength", sp.RimStrength);
                bodyMat.SetFloat("_MatCapStrength", sp.MatCapStrength);
                bodyMat.SetColor("_MatCapColor", sp.MatCapColor);
                bodyMat.SetFloat("_DreamCloudStrength", 0.14f);
                bodyMat.SetFloat("_DreamSparkleStrength", sp.SparkleStrength);
                bodyMat.SetFloat("_DreamSparkleScale", 10.5f);
                bodyMat.SetColor("_DreamSparkleColor", sp.SparkleColor);
                bodyMat.SetFloat("_EmissionBoost", sp.EmissionBoost);
                bodyMat.SetFloat("_IsEye", 0f);
                bodyMat.SetFloat("_Visibility", 1f);
                bodyMat.SetFloat("_InternalOutlineMask", 0.50f);
                bodyMat.SetFloat("_StencilRef", 0f);
                EditorUtility.SetDirty(bodyMat);

                if (sp.VariantKey == "Standard")
                {
                    Material cmpMat = LoadOrCreateMat("M_Rongrongmin_Standard_Outline00", dreamShader);
                    cmpMat.CopyPropertiesFromMaterial(bodyMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                // 2. Independent 3D Dream Eye Material (Profile 0.50: ZERO dark eye circles!)
                Material eyeMat = LoadOrCreateMat($"M_Rongrongmin_{sp.VariantKey}_DreamEye", dreamShader);
                eyeMat.SetTexture("_MatCapTex", matCapTex);
                eyeMat.SetFloat("_IsEye", 1f);
                eyeMat.SetColor("_EyeColor", sp.EyeColor);
                eyeMat.SetColor("_EyeRimColor", sp.EyeRimColor);
                eyeMat.SetColor("_MatCapColor", sp.MatCapColor);
                eyeMat.SetFloat("_EyeMatCapStrength", 0.38f);
                eyeMat.SetFloat("_Visibility", 1f);
                eyeMat.SetFloat("_InternalOutlineMask", 0.50f);
                eyeMat.SetFloat("_StencilRef", 0f);
                EditorUtility.SetDirty(eyeMat);

                // 3. Pink Bow & Collar Material (Profile 0.25: Soft Chromatic Pink Outline!)
                Texture2D bowPalTex = ImportPixelTexture($"{rootDir}/Tex_Rongrongmin_{sp.VariantKey}_BowPalette.png", TextureWrapMode.Clamp, false);
                Material bowMat = LoadOrCreateMat($"M_Rongrongmin_{sp.VariantKey}_Bow", toonShader);
                bowMat.SetTexture("_BaseMap", bowPalTex);
                bowMat.SetColor("_BaseColor", Color.white);
                bowMat.SetColor("_ShadowTint", new Color(0.82f, 0.68f, 0.78f, 1f));
                bowMat.SetColor("_EmissionColor", Color.black);
                bowMat.SetFloat("_OutlineWidth", 0f);
                bowMat.SetFloat("_Visibility", 1f);
                bowMat.SetFloat("_DitherFade", 1f);
                bowMat.SetFloat("_EnableSphereDither", 0f);
                bowMat.SetFloat("_StencilRef", 0f);
                bowMat.SetFloat("_InternalOutlineMask", 0.25f);
                bowMat.SetFloat("_Cull", 2f);
                EditorUtility.SetDirty(bowMat);

                // 4. Tiny Pink Heart Nose Material (Profile 0.50 so heart nose stays soft luminous pink with 0 dark ring!)
                Material noseMat = LoadOrCreateMat($"M_Rongrongmin_{sp.VariantKey}_Nose", toonShader);
                noseMat.CopyPropertiesFromMaterial(bowMat);
                noseMat.SetFloat("_InternalOutlineMask", 0.50f);
                EditorUtility.SetDirty(noseMat);

                // 5. AngelBoss Luminous Halo & Glowing Chest Heart Materials (Profile 0.50!)
                Material haloMat = null;
                Material heartMat = null;
                if (sp.IsAngelBoss)
                {
                    haloMat = LoadOrCreateMat("M_Rongrongmin_AngelHalo", toonShader);
                    haloMat.SetTexture("_BaseMap", bowPalTex);
                    haloMat.SetColor("_BaseColor", Color.white);
                    haloMat.SetColor("_ShadowTint", new Color(0.95f, 0.90f, 0.98f, 1f));
                    haloMat.SetColor("_EmissionColor", new Color(0.36f, 0.34f, 0.38f, 1f));
                    haloMat.SetFloat("_OutlineWidth", 0f);
                    haloMat.SetFloat("_Visibility", 1f);
                    haloMat.SetFloat("_DitherFade", 1f);
                    haloMat.SetFloat("_EnableSphereDither", 0f);
                    haloMat.SetFloat("_StencilRef", 0f);
                    haloMat.SetFloat("_InternalOutlineMask", 0.50f);
                    haloMat.SetFloat("_Cull", 2f);
                    EditorUtility.SetDirty(haloMat);

                    heartMat = LoadOrCreateMat("M_Rongrongmin_AngelChestHeart", toonShader);
                    heartMat.SetTexture("_BaseMap", bowPalTex);
                    heartMat.SetColor("_BaseColor", Color.white);
                    heartMat.SetColor("_ShadowTint", new Color(0.92f, 0.72f, 0.84f, 1f));
                    heartMat.SetColor("_EmissionColor", new Color(0.30f, 0.12f, 0.20f, 1f));
                    heartMat.SetFloat("_OutlineWidth", 0f);
                    heartMat.SetFloat("_Visibility", 1f);
                    heartMat.SetFloat("_DitherFade", 1f);
                    heartMat.SetFloat("_EnableSphereDither", 0f);
                    heartMat.SetFloat("_StencilRef", 0f);
                    heartMat.SetFloat("_InternalOutlineMask", 0.50f);
                    heartMat.SetFloat("_Cull", 2f);
                    EditorUtility.SetDirty(heartMat);
                }

                string prefabPath = $"{PrefabRootDir}/Companions/{sp.PrefabName}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(sp.PrefabName);
                try
                {
                    Transform visuals = root.transform.Find("Visuals");
                    if (visuals == null)
                    {
                        visuals = new GameObject("Visuals").transform;
                        visuals.SetParent(root.transform, false);
                    }
                    visuals.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    visuals.localScale = Vector3.one;

                    if (!visuals.TryGetComponent<PixelPolicyNode>(out var policy))
                        policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                    policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                    policy.rotationMode = PixelRotationMode.Quantized16Dir;
                    policy.scaleMode = PixelScaleMode.DiscreteLevels;
                    policy.scaleLevels = new[] { 0.72f, 0.84f, 0.92f, 0.96f, 1f, 1.04f, 1.08f, 1.16f, 1.24f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    var floatRoot = new GameObject("FloatRoot").transform;
                    floatRoot.SetParent(visuals, false);
                    floatRoot.SetLocalPositionAndRotation(new Vector3(0f, hoverBaseY, 0f), Quaternion.identity);

                    MountPart(bodyPart, "Part_Body", floatRoot, bodyMat, Vector3.zero, true);
                    MountPart(bowPart,  "Part_Bow",  floatRoot, bowMat,  Vector3.zero, true);
                    MountPart(nosePart, "Part_Nose", floatRoot, noseMat, Vector3.zero, false);

                    var earLPivot = new GameObject("EarLPivot").transform;
                    earLPivot.SetParent(floatRoot, false);
                    earLPivot.SetLocalPositionAndRotation(earLPos, Quaternion.identity);
                    MountPart(earLPart, "Part_EarL", earLPivot, bodyMat, Vector3.zero, true);

                    var earRPivot = new GameObject("EarRPivot").transform;
                    earRPivot.SetParent(floatRoot, false);
                    earRPivot.SetLocalPositionAndRotation(earRPos, Quaternion.identity);
                    MountPart(earRPart, "Part_EarR", earRPivot, bodyMat, Vector3.zero, true);

                    var tailPivot = new GameObject("TailPivot").transform;
                    tailPivot.SetParent(floatRoot, false);
                    tailPivot.SetLocalPositionAndRotation(tailPos, Quaternion.identity);
                    MountPart(tailPart, "Part_Tail", tailPivot, bodyMat, Vector3.zero, true);

                    var eyeLPivot = new GameObject("EyeLPivot").transform;
                    eyeLPivot.SetParent(floatRoot, false);
                    eyeLPivot.SetLocalPositionAndRotation(eyeLPos, Quaternion.identity);
                    Renderer eyeLR = MountPart(eyeLPart, "Part_EyeL", eyeLPivot, eyeMat, Vector3.zero, false);

                    var eyeRPivot = new GameObject("EyeRPivot").transform;
                    eyeRPivot.SetParent(floatRoot, false);
                    eyeRPivot.SetLocalPositionAndRotation(eyeRPos, Quaternion.identity);
                    Renderer eyeRR = MountPart(eyeRPart, "Part_EyeR", eyeRPivot, eyeMat, Vector3.zero, false);

                    PixelFloatingFollowNode angelHaloNode = null;
                    Transform tailHaloPivot = null;
                    Transform chestHeartPivot = null;
                    if (sp.IsAngelBoss)
                    {
                        var haloPivot = new GameObject("AngelHaloPivot").transform;
                        haloPivot.SetParent(floatRoot, false);
                        haloPivot.SetLocalPositionAndRotation(angelHaloPos, Quaternion.Euler(-8f, 0f, 0f));
                        MountPart(haloPart, "Part_AngelHalo", haloPivot, haloMat, Vector3.zero, false);
                        angelHaloNode = haloPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                        angelHaloNode.Configure(
                            posStiffness: 14.0f, posDamping: 0.56f, driftRadius: 0.055f,
                            rotFollowSpeed: 12.0f, maxTiltDeg: 10.0f,
                            hoverAmpY: 0.015f, hoverAmpXZ: 0.003f, speed: 2.3f, phase: 0.25f,
                            floorRef: root.transform, floorY: 0.04f, radius: 0.025f);

                        tailHaloPivot = new GameObject("TailHaloPivot").transform;
                        tailHaloPivot.SetParent(tailPivot, false);
                        tailHaloPivot.SetLocalPositionAndRotation(tailHaloPos - tailPos, Quaternion.Euler(14f, 0f, 0f));
                        MountPart(tailHaloPart, "Part_TailHalo", tailHaloPivot, haloMat, Vector3.zero, false);

                        chestHeartPivot = new GameObject("ChestHeartPivot").transform;
                        chestHeartPivot.SetParent(floatRoot, false);
                        chestHeartPivot.SetLocalPositionAndRotation(chestHeartPos, Quaternion.Euler(6f, 0f, 0f));
                        MountPart(chestHeartPrt, "Part_ChestHeart", chestHeartPivot, heartMat, Vector3.zero, true);
                    }

                    Material faceMat = sp.FaceTheme == "Midnight" ? midFaceMat : stdFaceMat;
                    Renderer faceR = MountPart(facePart, "Part_FacePlate", floatRoot, faceMat, Vector3.zero, false);
                    Renderer fxR   = MountPart(fxPart,   "Part_EmotionFX", floatRoot, dreamFxMat, fxPos, false);
                    if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.10f; fxR.enabled = false; }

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
                    shadow.transform.localScale = new Vector3(0.56f, 0.56f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    var bounce = root.GetComponent<ProceduralBounceMotion>() ?? root.AddComponent<ProceduralBounceMotion>();
                    bounce.Configure(floatRoot, 2.6f, 0.05f, 0.05f, 3.2f, i * 0.65f);

                    var rm = root.GetComponent<RongrongminPixelMotion>() ?? root.AddComponent<RongrongminPixelMotion>();
                    rm.motion = RongrongminPixelMotion.MotionType.ExpressionOnly;
                    rm.visualRoot = visuals;
                    rm.floatRoot = floatRoot;
                    rm.earLPivot = earLPivot;
                    rm.earRPivot = earRPivot;
                    rm.tailPivot = tailPivot;
                    rm.eyeLPivot = eyeLPivot;
                    rm.eyeRPivot = eyeRPivot;
                    rm.contactShadow = shadow.transform;
                    rm.angelHaloNode = angelHaloNode;
                    rm.tailHaloPivot = tailHaloPivot;
                    rm.chestHeartPivot = chestHeartPivot;
                    rm.hoverBaseY = hoverBaseY;
                    rm.contactShadowBaseScale = new Vector3(0.56f, 0.56f, 1f);
                    rm.eyeLRenderer = eyeLR;
                    rm.eyeRRenderer = eyeRR;
                    rm.facePlateRenderer = faceR;
                    rm.emotionFxRenderer = fxR;
                    rm.defaultExpression = sp.DefaultExpr;
                    rm.enableEmotionFx = sp.IsAngelBoss;
                    rm.autoBlink = true;
                    rm.phaseOffset = i * 0.35f;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Rongrongmin prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        [MenuItem("Chu2u/Art/Rebuild Yuzhuling Mascot Prefabs")]
        public static void RebuildYuzhulingPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildYuzhulingPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct YuzhulingPrefabSpec
        {
            public readonly string PrefabName;
            public readonly string PaletteName;
            public readonly bool IsClassic;
            public readonly bool IsFlameBoss;
            public readonly Color ShadowTint;
            public readonly YuzhulingExpression DefaultExpr;

            public YuzhulingPrefabSpec(
                string prefabName, string paletteName, bool isClassic, bool isFlameBoss,
                Color shadowTint, YuzhulingExpression defaultExpr)
            {
                PrefabName = prefabName; PaletteName = paletteName;
                IsClassic = isClassic; IsFlameBoss = isFlameBoss;
                ShadowTint = shadowTint; DefaultExpr = defaultExpr;
            }
        }

        private static void BuildYuzhulingPrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/Yuzhuling";
            string manifestPath = Path.GetFullPath($"{rootDir}/rig_manifest.json");
            if (!File.Exists(manifestPath))
                throw new System.InvalidOperationException($"Missing Yuzhuling rig_manifest.json: {manifestPath}");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject ImportPart(string partName)
            {
                string assetPath = $"{rootDir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Yuzhuling part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Yuzhuling part OBJ: {assetPath}");
            }

            GameObject bodyFullPart    = ImportPart("Body");
            GameObject bodyClassicPart = ImportPart("Body_Classic");
            GameObject earLPart        = ImportPart("EarL");
            GameObject earRPart        = ImportPart("EarR");
            GameObject earFlowerPart   = ImportPart("EarFlower");
            GameObject hornLPart       = ImportPart("HornL");
            GameObject hornRPart       = ImportPart("HornR");
            GameObject ribbonLPart     = ImportPart("RibbonL");
            GameObject ribbonRPart     = ImportPart("RibbonR");
            GameObject facePart        = ImportPart("FacePlate");
            GameObject wispOrbPart     = ImportPart("WispOrb");
            GameObject fxPart          = ImportPart("EmotionFX");

            Texture2D faceTex   = ImportPixelTexture($"{rootDir}/Tex_Face_Yuzhuling_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D wispFxTex = ImportPixelTexture($"{rootDir}/Tex_Yuzhuling_WispFX.png", TextureWrapMode.Clamp, true);

            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader flameShader = Shader.Find("Chu2u/YuzhulingFlameHorn");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || flameShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Yuzhuling shaders (PixelToonLit / YuzhulingFlameHorn / PixelFacePlate / PixelSpriteStripUnlit).");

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

            string mJson = File.ReadAllText(manifestPath);
            bool earFlowerOnEarL = mJson.Contains("\"ear_flower_on_ear_l\": true");
            Vector3 earLPos    = ReadVec3(mJson, "EarL",              new Vector3(-0.193f, 0.421f, 0.015f));
            Vector3 earRPos    = ReadVec3(mJson, "EarR",              new Vector3( 0.192f, 0.422f, 0.016f));
            Vector3 hornLPos   = ReadVec3(mJson, "HornL",             new Vector3(-0.096f, 0.518f, 0.125f));
            Vector3 hornRPos   = ReadVec3(mJson, "HornR",             new Vector3( 0.096f, 0.518f, 0.125f));
            Vector3 ribLPos    = ReadVec3(mJson, "RibbonL",           new Vector3(-0.055f, 0.156f, 0.082f));
            Vector3 ribRPos    = ReadVec3(mJson, "RibbonR",           new Vector3( 0.055f, 0.156f, 0.082f));
            Vector3 ribLTip    = ReadVec3(mJson, "RibbonL_SpringTip", new Vector3(-0.015f,-0.150f,-0.001f));
            Vector3 ribRTip    = ReadVec3(mJson, "RibbonR_SpringTip", new Vector3( 0.015f,-0.150f,-0.001f));
            Vector3 wispLPos   = ReadVec3(mJson, "WispL",             new Vector3(-0.340f, 0.440f, 0.060f));
            Vector3 wispRPos   = ReadVec3(mJson, "WispR",             new Vector3( 0.340f, 0.400f, 0.040f));
            Vector3 fxPos      = ReadVec3(mJson, "EmotionFX",         new Vector3( 0.000f, 0.710f, 0.020f));
            const float hoverBaseY = 0.23f;

            Material LoadOrCreateMat(string matName, Shader sh)
            {
                string p = $"{PaletteMatDir}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = sh; }
                return m;
            }

            Material faceMat = LoadOrCreateMat("M_Yuzhuling_FacePlate", faceShader);
            faceMat.SetTexture("_BaseMap", faceTex);
            faceMat.SetColor("_BaseColor", Color.white);
            faceMat.SetFloat("_Cols", 4f);
            faceMat.SetFloat("_Rows", 2f);
            faceMat.SetFloat("_CommonCount", 16f);
            faceMat.SetFloat("_HasUniqueMap", 0f);
            faceMat.SetFloat("_ExprIndex", 0f);
            faceMat.SetFloat("_EyeMaskMinY", 1f);
            faceMat.SetFloat("_OverHairAlpha", 0f);
            faceMat.SetFloat("_AlphaCutoff", 0.16f);
            EditorUtility.SetDirty(faceMat);

            Material wispFxMat = LoadOrCreateMat("M_Yuzhuling_WispFX", stripShader);
            wispFxMat.SetTexture("_BaseMap", wispFxTex);
            wispFxMat.SetColor("_BaseColor", Color.white);
            wispFxMat.SetFloat("_Cols", 6f);
            wispFxMat.SetFloat("_Rows", 1f);
            wispFxMat.SetFloat("_FrameIndex", 0f);
            wispFxMat.SetFloat("_RowIndex", 0f);
            wispFxMat.SetFloat("_AlphaCutoff", 0.15f);
            EditorUtility.SetDirty(wispFxMat);

            Material stdHornMat = LoadOrCreateMat("M_Yuzhuling_Standard_FlameHorn", flameShader);
            stdHornMat.SetColor("_BaseColor", new Color(0.71f, 0.75f, 0.94f, 1f));
            stdHornMat.SetColor("_MidColor",  new Color(0.66f, 0.89f, 0.98f, 1f));
            stdHornMat.SetColor("_TipColor",  new Color(0.68f, 0.99f, 0.94f, 1f));
            stdHornMat.SetColor("_RimColor",  new Color(0.93f, 1.00f, 1.00f, 1f));
            stdHornMat.SetColor("_ShadowTint", new Color(0.58f, 0.64f, 0.86f, 1f));
            stdHornMat.SetFloat("_EmissionStrength", 0.42f);
            stdHornMat.SetFloat("_TipEmissionBoost", 0.48f);
            stdHornMat.SetFloat("_PulseSpeed", 3.4f);
            stdHornMat.SetFloat("_PulseAmplitude", 0.16f);
            stdHornMat.SetFloat("_RimPower", 2.15f);
            stdHornMat.SetFloat("_RimStrength", 0.68f);
            stdHornMat.SetFloat("_Visibility", 1f);
            stdHornMat.SetFloat("_InternalOutlineMask", 0.50f);
            stdHornMat.SetFloat("_StencilRef", 0f);
            EditorUtility.SetDirty(stdHornMat);

            Material bossHornMat = LoadOrCreateMat("M_Yuzhuling_FlameBoss_FlameHorn", flameShader);
            bossHornMat.CopyPropertiesFromMaterial(stdHornMat);
            bossHornMat.SetColor("_BaseColor", new Color(0.64f, 0.74f, 0.98f, 1f));
            bossHornMat.SetColor("_MidColor",  new Color(0.52f, 0.92f, 1.00f, 1f));
            bossHornMat.SetColor("_TipColor",  new Color(0.58f, 1.00f, 0.96f, 1f));
            bossHornMat.SetFloat("_EmissionStrength", 0.62f);
            bossHornMat.SetFloat("_TipEmissionBoost", 0.68f);
            bossHornMat.SetFloat("_PulseSpeed", 4.2f);
            bossHornMat.SetFloat("_PulseAmplitude", 0.22f);
            bossHornMat.SetFloat("_InternalOutlineMask", 0.50f);
            EditorUtility.SetDirty(bossHornMat);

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

            var specs = new[]
            {
                new YuzhulingPrefabSpec("PF_Mascot_Yuzhuling",           "Standard",  false, false, new Color(0.74f, 0.78f, 0.89f, 1f), YuzhulingExpression.Idle),
                new YuzhulingPrefabSpec("PF_Mascot_Yuzhuling_Classic",   "Classic",   true,  false, new Color(0.73f, 0.77f, 0.88f, 1f), YuzhulingExpression.Idle),
                new YuzhulingPrefabSpec("PF_Mascot_Yuzhuling_FlameBoss", "FlameBoss", false, true,  new Color(0.68f, 0.78f, 0.92f, 1f), YuzhulingExpression.FlameExcited),
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                Texture2D palTex = ImportPixelTexture($"{rootDir}/Tex_Yuzhuling_{sp.PaletteName}_Palette.png", TextureWrapMode.Clamp, false);

                // Profile 0.25 (SoftChromaticActor) + _Cull = 0 (Double-Sided Cloak Hem & Ribbons!)
                Material woolMat = LoadOrCreateMat($"M_Yuzhuling_{sp.PaletteName}_Wool", toonShader);
                woolMat.SetTexture("_BaseMap", palTex);
                woolMat.SetColor("_BaseColor", Color.white);
                woolMat.SetColor("_ShadowTint", sp.ShadowTint);
                woolMat.SetColor("_OutlineColor", new Color(0.32f, 0.36f, 0.48f, 1f));
                woolMat.SetFloat("_OutlineWidth", 0f);
                woolMat.SetFloat("_Visibility", 1f);
                woolMat.SetFloat("_DitherFade", 1f);
                woolMat.SetFloat("_EnableSphereDither", 0f);
                woolMat.SetFloat("_StencilRef", 0f);
                woolMat.SetFloat("_InternalOutlineMask", 0.25f);
                woolMat.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(woolMat);

                if (sp.PaletteName == "Standard")
                {
                    Material cmpMat = LoadOrCreateMat("M_Yuzhuling_Standard_Outline00", toonShader);
                    cmpMat.CopyPropertiesFromMaterial(woolMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                Material hornMat = sp.IsFlameBoss ? bossHornMat : stdHornMat;

                string prefabPath = $"{PrefabRootDir}/Companions/{sp.PrefabName}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(sp.PrefabName);
                try
                {
                    Transform visuals = root.transform.Find("Visuals");
                    if (visuals == null)
                    {
                        visuals = new GameObject("Visuals").transform;
                        visuals.SetParent(root.transform, false);
                    }
                    visuals.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    visuals.localScale = Vector3.one;

                    if (!visuals.TryGetComponent<PixelPolicyNode>(out var policy))
                        policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                    policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                    policy.rotationMode = PixelRotationMode.Quantized16Dir;
                    policy.scaleMode = PixelScaleMode.DiscreteLevels;
                    policy.scaleLevels = new[] { 0.72f, 0.84f, 0.92f, 0.96f, 1f, 1.04f, 1.08f, 1.16f, 1.24f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    var floatRoot = new GameObject("FloatRoot").transform;
                    floatRoot.SetParent(visuals, false);
                    floatRoot.SetLocalPositionAndRotation(new Vector3(0f, hoverBaseY, 0f), Quaternion.identity);

                    MountPart(sp.IsClassic ? bodyClassicPart : bodyFullPart, "Part_Body", floatRoot, woolMat, Vector3.zero, true);

                    var earLPivot = new GameObject("EarLPivot").transform;
                    earLPivot.SetParent(floatRoot, false);
                    earLPivot.SetLocalPositionAndRotation(earLPos, Quaternion.identity);
                    MountPart(earLPart, "Part_EarL", earLPivot, woolMat, Vector3.zero, true);

                    var earRPivot = new GameObject("EarRPivot").transform;
                    earRPivot.SetParent(floatRoot, false);
                    earRPivot.SetLocalPositionAndRotation(earRPos, Quaternion.identity);
                    MountPart(earRPart, "Part_EarR", earRPivot, woolMat, Vector3.zero, true);

                    if (!sp.IsClassic)
                    {
                        Transform efParent = earFlowerOnEarL ? earLPivot : earRPivot;
                        MountPart(earFlowerPart, "Part_EarFlower", efParent, woolMat, Vector3.zero, true);
                    }

                    // Independent Luminous Ghost-Flame Horns (Profile 0.50!)
                    var hornLPivot = new GameObject("HornLPivot").transform;
                    hornLPivot.SetParent(floatRoot, false);
                    hornLPivot.SetLocalPositionAndRotation(hornLPos, Quaternion.identity);
                    MountPart(hornLPart, "Part_HornL", hornLPivot, hornMat, Vector3.zero, true);

                    var hornRPivot = new GameObject("HornRPivot").transform;
                    hornRPivot.SetParent(floatRoot, false);
                    hornRPivot.SetLocalPositionAndRotation(hornRPos, Quaternion.identity);
                    MountPart(hornRPart, "Part_HornR", hornRPivot, hornMat, Vector3.zero, true);

                    // Independent Dual White Hem Ribbons with 12 FPS PixelSpringBone (Standard & FlameBoss)
                    PixelSpringBone ribLSpring = null;
                    PixelSpringBone ribRSpring = null;
                    if (!sp.IsClassic)
                    {
                        var ribLPivot = new GameObject("RibbonLPivot").transform;
                        ribLPivot.SetParent(floatRoot, false);
                        ribLPivot.SetLocalPositionAndRotation(ribLPos, Quaternion.identity);
                        MountPart(ribbonLPart, "Part_RibbonL", ribLPivot, woolMat, Vector3.zero, true);
                        ribLSpring = ribLPivot.gameObject.AddComponent<PixelSpringBone>();
                        ribLSpring.ConfigureSingleBone(
                            ribLPivot, ribLTip,
                            springStiffness: 0.36f, dampingRatio: 0.28f, gravity: 0.72f, maxConeDeg: 26f,
                            colliders: null, colliderTipRadius: 0.022f,
                            breezeAmplitude: 0.42f, breezePhase: 0.2f + i * 0.5f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);

                        var ribRPivot = new GameObject("RibbonRPivot").transform;
                        ribRPivot.SetParent(floatRoot, false);
                        ribRPivot.SetLocalPositionAndRotation(ribRPos, Quaternion.identity);
                        MountPart(ribbonRPart, "Part_RibbonR", ribRPivot, woolMat, Vector3.zero, true);
                        ribRSpring = ribRPivot.gameObject.AddComponent<PixelSpringBone>();
                        ribRSpring.ConfigureSingleBone(
                            ribRPivot, ribRTip,
                            springStiffness: 0.36f, dampingRatio: 0.28f, gravity: 0.72f, maxConeDeg: 26f,
                            colliders: null, colliderTipRadius: 0.022f,
                            breezeAmplitude: 0.42f, breezePhase: 1.5f + i * 0.5f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                    }

                    // FlameBoss Twin Orbiting 12 FPS PixelFloatingFollowNode Ghost Wisps!
                    Transform wispOrbitRoot = null;
                    PixelFloatingFollowNode wispLNode = null;
                    PixelFloatingFollowNode wispRNode = null;
                    if (sp.IsFlameBoss)
                    {
                        wispOrbitRoot = new GameObject("WispOrbitRoot").transform;
                        wispOrbitRoot.SetParent(floatRoot, false);
                        wispOrbitRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

                        var wispLPivot = new GameObject("WispLPivot").transform;
                        wispLPivot.SetParent(wispOrbitRoot, false);
                        wispLPivot.SetLocalPositionAndRotation(wispLPos, Quaternion.identity);
                        MountPart(wispOrbPart, "Part_WispOrbL", wispLPivot, bossHornMat, Vector3.zero, false);
                        wispLNode = wispLPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                        wispLNode.Configure(
                            posStiffness: 11.5f, posDamping: 0.52f, driftRadius: 0.085f,
                            rotFollowSpeed: 9.0f, maxTiltDeg: 14.0f,
                            hoverAmpY: 0.032f, hoverAmpXZ: 0.012f, speed: 2.65f, phase: 0.0f,
                            floorRef: root.transform, floorY: 0.06f, radius: 0.045f);

                        var wispRPivot = new GameObject("WispRPivot").transform;
                        wispRPivot.SetParent(wispOrbitRoot, false);
                        wispRPivot.SetLocalPositionAndRotation(wispRPos, Quaternion.identity);
                        MountPart(wispOrbPart, "Part_WispOrbR", wispRPivot, bossHornMat, Vector3.zero, false);
                        wispRNode = wispRPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                        wispRNode.Configure(
                            posStiffness: 11.5f, posDamping: 0.52f, driftRadius: 0.085f,
                            rotFollowSpeed: 9.0f, maxTiltDeg: 14.0f,
                            hoverAmpY: 0.032f, hoverAmpXZ: 0.012f, speed: 2.65f, phase: 3.14f,
                            floorRef: root.transform, floorY: 0.06f, radius: 0.045f);
                    }

                    Renderer faceR = MountPart(facePart, "Part_FacePlate", floatRoot, faceMat, Vector3.zero, false);
                    Renderer fxR   = MountPart(fxPart,   "Part_EmotionFX", floatRoot, wispFxMat, fxPos, false);
                    if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.12f; fxR.enabled = false; }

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
                    shadow.transform.localScale = new Vector3(0.50f, 0.46f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    var bounce = root.GetComponent<ProceduralBounceMotion>() ?? root.AddComponent<ProceduralBounceMotion>();
                    bounce.Configure(floatRoot, 2.4f, 0.045f, 0.045f, 3.0f, i * 0.7f);

                    var ym = root.GetComponent<YuzhulingPixelMotion>() ?? root.AddComponent<YuzhulingPixelMotion>();
                    ym.motion = YuzhulingPixelMotion.MotionType.ExpressionOnly;
                    ym.visualRoot = visuals;
                    ym.floatRoot = floatRoot;
                    ym.earLPivot = earLPivot;
                    ym.earRPivot = earRPivot;
                    ym.hornLPivot = hornLPivot;
                    ym.hornRPivot = hornRPivot;
                    ym.contactShadow = shadow.transform;
                    ym.ribbonLSpring = ribLSpring;
                    ym.ribbonRSpring = ribRSpring;
                    ym.wispLFloatNode = wispLNode;
                    ym.wispRFloatNode = wispRNode;
                    ym.wispOrbitRoot = wispOrbitRoot;
                    ym.hoverBaseY = hoverBaseY;
                    ym.contactShadowBaseScale = new Vector3(0.50f, 0.46f, 1f);
                    ym.facePlateRenderer = faceR;
                    ym.emotionFxRenderer = fxR;
                    ym.defaultExpression = sp.DefaultExpr;
                    ym.enableEmotionFx = sp.IsFlameBoss;
                    ym.autoBlink = true;
                    ym.phaseOffset = i * 0.35f;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Yuzhuling prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        [MenuItem("Chu2u/Art/Rebuild Nengliangqiu Mascot Prefabs")]
        public static void RebuildNengliangqiuPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildNengliangqiuPrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct NengliangqiuPrefabSpec
        {
            public readonly string PrefabName;
            public readonly string PaletteName;
            public readonly bool IsHyperCyan;
            public readonly bool IsMegaBoss;
            public readonly Color ShellColor;
            public readonly Color ShellShadeTint;
            public readonly Color CoreColor;
            public readonly Color CoreHotColor;
            public readonly Color InnerFresnelColor;
            public readonly Color RimColor;
            public readonly Color MatCapColor;
            public readonly Color PartsShadowTint;
            public readonly float CoreEmission;
            public readonly float ShellInnerGlow;
            public readonly float PulseSpeed;
            public readonly float PulseAmplitude;
            public readonly NengliangqiuExpression DefaultExpr;

            public NengliangqiuPrefabSpec(
                string prefabName, string paletteName, bool isHyperCyan, bool isMegaBoss,
                Color shellColor, Color shellShadeTint, Color coreColor, Color coreHotColor,
                Color innerFresnelColor, Color rimColor, Color matCapColor, Color partsShadowTint,
                float coreEmission, float shellInnerGlow, float pulseSpeed, float pulseAmplitude,
                NengliangqiuExpression defaultExpr)
            {
                PrefabName = prefabName; PaletteName = paletteName;
                IsHyperCyan = isHyperCyan; IsMegaBoss = isMegaBoss;
                ShellColor = shellColor; ShellShadeTint = shellShadeTint;
                CoreColor = coreColor; CoreHotColor = coreHotColor;
                InnerFresnelColor = innerFresnelColor; RimColor = rimColor;
                MatCapColor = matCapColor; PartsShadowTint = partsShadowTint;
                CoreEmission = coreEmission; ShellInnerGlow = shellInnerGlow;
                PulseSpeed = pulseSpeed; PulseAmplitude = pulseAmplitude;
                DefaultExpr = defaultExpr;
            }
        }

        private static void BuildNengliangqiuPrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/Nengliangqiu";
            string manifestPath = Path.GetFullPath($"{rootDir}/rig_manifest.json");
            if (!File.Exists(manifestPath))
                throw new System.InvalidOperationException($"Missing Nengliangqiu rig_manifest.json: {manifestPath}");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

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

            GameObject ImportPart(string partName)
            {
                string assetPath = $"{rootDir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Nengliangqiu part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Nengliangqiu part OBJ: {assetPath}");
            }

            GameObject bodyPart        = ImportPart("Body");
            GameObject footLPart       = ImportPart("FootL");
            GameObject footRPart       = ImportPart("FootR");
            GameObject antennaWirePart = ImportPart("AntennaWire");
            GameObject antennaBulbPart = ImportPart("AntennaBulb");
            GameObject screwBasePart   = ImportPart("BossScrewBase");
            GameObject facePart        = ImportPart("FacePlate");
            GameObject fxPart          = ImportPart("EmotionFX");

            Texture2D matCapTex    = ImportSmoothTexture($"{CharacterArtDir}/CosmicCat/Tex_MatCap_SolidJelly.png");
            Texture2D faceStdTex   = ImportPixelTexture($"{rootDir}/Tex_Face_Nengliangqiu_Standard_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D faceCyanTex  = ImportPixelTexture($"{rootDir}/Tex_Face_Nengliangqiu_HyperCyan_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D flashFxTex   = ImportPixelTexture($"{rootDir}/Tex_Nengliangqiu_FlashSparkFX.png", TextureWrapMode.Clamp, true);

            Shader bulbShader  = Shader.Find("Chu2u/NengliangqiuBulb");
            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (bulbShader == null || toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Nengliangqiu shaders (NengliangqiuBulb / PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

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

            string mJson = File.ReadAllText(manifestPath);
            Vector3 footLPos      = ReadVec3(mJson, "FootL",           new Vector3(-0.06874f, 0.13826f, 0.04804f));
            Vector3 footRPos      = ReadVec3(mJson, "FootR",           new Vector3( 0.09576f, 0.13420f, 0.04700f));
            Vector3 antennaPos    = ReadVec3(mJson, "Antenna",         new Vector3(-0.00662f, 0.52495f, 0.07897f));
            Vector3 antennaTip    = ReadVec3(mJson, "AntennaTipLocal", new Vector3(-0.14877f, 0.06894f,-0.01300f));
            Vector3 fxPos         = ReadVec3(mJson, "EmotionFX",       new Vector3( 0.00000f, 0.58000f, 0.00000f));
            const float hoverBaseY = 0.28f;

            Material LoadOrCreateMat(string matName, Shader sh)
            {
                string p = $"{PaletteMatDir}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = sh; }
                return m;
            }

            Material CreateFaceMat(string matName, Texture2D tex)
            {
                Material fm = LoadOrCreateMat(matName, faceShader);
                fm.SetTexture("_BaseMap", tex);
                fm.SetColor("_BaseColor", Color.white);
                fm.SetFloat("_Cols", 4f);
                fm.SetFloat("_Rows", 2f);
                fm.SetFloat("_CommonCount", 16f);
                fm.SetFloat("_HasUniqueMap", 0f);
                fm.SetFloat("_ExprIndex", 0f);
                fm.SetFloat("_EyeMaskMinY", 1f);
                fm.SetFloat("_OverHairAlpha", 0f);
                fm.SetFloat("_AlphaCutoff", 0.16f);
                EditorUtility.SetDirty(fm);
                return fm;
            }

            Material faceStdMat  = CreateFaceMat("M_Nengliangqiu_FacePlate_Standard",  faceStdTex);
            Material faceCyanMat = CreateFaceMat("M_Nengliangqiu_FacePlate_HyperCyan", faceCyanTex);

            Material flashFxStdMat = LoadOrCreateMat("M_Nengliangqiu_FlashSparkFX", stripShader);
            flashFxStdMat.SetTexture("_BaseMap", flashFxTex);
            flashFxStdMat.SetColor("_BaseColor", Color.white);
            flashFxStdMat.SetFloat("_Cols", 6f);
            flashFxStdMat.SetFloat("_Rows", 1f);
            flashFxStdMat.SetFloat("_FrameIndex", 0f);
            flashFxStdMat.SetFloat("_RowIndex", 0f);
            flashFxStdMat.SetFloat("_AlphaCutoff", 0.15f);
            EditorUtility.SetDirty(flashFxStdMat);

            Material flashFxCyanMat = LoadOrCreateMat("M_Nengliangqiu_FlashSparkFX_Cyan", stripShader);
            flashFxCyanMat.CopyPropertiesFromMaterial(flashFxStdMat);
            flashFxCyanMat.SetColor("_BaseColor", new Color(0.76f, 0.96f, 1.00f, 1f));
            EditorUtility.SetDirty(flashFxCyanMat);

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

            var specs = new[]
            {
                new NengliangqiuPrefabSpec(
                    "PF_Mascot_Nengliangqiu", "Standard", false, false,
                    new Color(0.98f, 0.96f, 0.90f, 1f), new Color(0.84f, 0.81f, 0.85f, 1f),
                    new Color(1.00f, 0.84f, 0.34f, 1f), new Color(1.00f, 0.96f, 0.72f, 1f),
                    new Color(1.00f, 0.92f, 0.58f, 1f), new Color(1.00f, 0.99f, 0.94f, 1f),
                    new Color(1.00f, 0.98f, 0.90f, 1f), new Color(0.72f, 0.76f, 0.88f, 1f),
                    0.56f, 0.24f, 2.8f, 0.10f, NengliangqiuExpression.Idle),
                new NengliangqiuPrefabSpec(
                    "PF_Mascot_Nengliangqiu_HyperCyan", "HyperCyan", true, false,
                    new Color(0.93f, 0.98f, 1.00f, 1f), new Color(0.76f, 0.85f, 0.93f, 1f),
                    new Color(0.36f, 0.88f, 0.98f, 1f), new Color(0.86f, 1.00f, 1.00f, 1f),
                    new Color(0.58f, 0.95f, 1.00f, 1f), new Color(0.94f, 1.00f, 1.00f, 1f),
                    new Color(0.88f, 0.99f, 1.00f, 1f), new Color(0.68f, 0.80f, 0.92f, 1f),
                    0.62f, 0.26f, 3.2f, 0.12f, NengliangqiuExpression.Idle),
                new NengliangqiuPrefabSpec(
                    "PF_Mascot_Nengliangqiu_MegaBulbBoss", "MegaBulbBoss", false, true,
                    new Color(1.00f, 0.97f, 0.88f, 1f), new Color(0.86f, 0.80f, 0.76f, 1f),
                    new Color(1.00f, 0.78f, 0.20f, 1f), new Color(1.00f, 0.98f, 0.78f, 1f),
                    new Color(1.00f, 0.88f, 0.46f, 1f), new Color(1.00f, 0.99f, 0.90f, 1f),
                    new Color(1.00f, 0.96f, 0.84f, 1f), new Color(0.76f, 0.74f, 0.78f, 1f),
                    0.74f, 0.30f, 3.4f, 0.16f, NengliangqiuExpression.FlashExcited),
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                Texture2D palTex = ImportPixelTexture($"{rootDir}/Tex_Nengliangqiu_{sp.PaletteName}_Palette.png", TextureWrapMode.Clamp, false);

                // Bulb Body Material: Profile 0.50 (Luminous Bright-White / Warm-Gold Rim, ZERO Dark Internal Circle!)
                Material bulbMat = LoadOrCreateMat($"M_Nengliangqiu_{sp.PaletteName}_Bulb", bulbShader);
                bulbMat.SetTexture("_MatCapTex", matCapTex);
                bulbMat.SetColor("_ShellColor", sp.ShellColor);
                bulbMat.SetColor("_ShellShadeTint", sp.ShellShadeTint);
                bulbMat.SetColor("_CoreColor", sp.CoreColor);
                bulbMat.SetColor("_CoreHotColor", sp.CoreHotColor);
                bulbMat.SetColor("_InnerFresnelColor", sp.InnerFresnelColor);
                bulbMat.SetColor("_RimColor", sp.RimColor);
                bulbMat.SetFloat("_BulbPartMode", 0f);
                bulbMat.SetFloat("_CoreEmission", sp.CoreEmission);
                bulbMat.SetFloat("_ShellInnerGlow", sp.ShellInnerGlow);
                bulbMat.SetFloat("_InnerFresnelPower", 1.75f);
                bulbMat.SetFloat("_InnerFresnelStrength", 0.48f);
                bulbMat.SetFloat("_RimPower", 2.65f);
                bulbMat.SetFloat("_RimThreshold", 0.34f);
                bulbMat.SetFloat("_RimFeather", 0.12f);
                bulbMat.SetFloat("_RimStrength", 0.60f);
                bulbMat.SetFloat("_MatCapStrength", 0.58f);
                bulbMat.SetColor("_MatCapColor", sp.MatCapColor);
                bulbMat.SetFloat("_PulseSpeed", sp.PulseSpeed);
                bulbMat.SetFloat("_PulseAmplitude", sp.PulseAmplitude);
                bulbMat.SetFloat("_FlashBoost", 0f);
                bulbMat.SetFloat("_Visibility", 1f);
                bulbMat.SetFloat("_InternalOutlineMask", 0.50f);
                bulbMat.SetFloat("_StencilRef", 0f);
                EditorUtility.SetDirty(bulbMat);

                // Mini Antenna Glowing Bulb Material: Full Glowing Mode (_BulbPartMode = 1) + Profile 0.50!
                Material antennaBulbMat = LoadOrCreateMat($"M_Nengliangqiu_{sp.PaletteName}_AntennaBulb", bulbShader);
                antennaBulbMat.CopyPropertiesFromMaterial(bulbMat);
                antennaBulbMat.SetFloat("_BulbPartMode", 1f);
                antennaBulbMat.SetFloat("_CoreEmission", sp.CoreEmission + 0.18f);
                antennaBulbMat.SetFloat("_InternalOutlineMask", 0.50f);
                EditorUtility.SetDirty(antennaBulbMat);

                if (sp.PaletteName == "Standard")
                {
                    Material cmpMat = LoadOrCreateMat("M_Nengliangqiu_Standard_Outline00", bulbShader);
                    cmpMat.CopyPropertiesFromMaterial(bulbMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                // Opaque Feet / Blue Wire Antenna / Boss Retro Screw Collar: Profile 0.25 (SoftChromaticActor)
                Material partsMat = LoadOrCreateMat($"M_Nengliangqiu_{sp.PaletteName}_Parts", toonShader);
                partsMat.SetTexture("_BaseMap", palTex);
                partsMat.SetColor("_BaseColor", Color.white);
                partsMat.SetColor("_ShadowTint", sp.PartsShadowTint);
                partsMat.SetColor("_OutlineColor", new Color(0.26f, 0.36f, 0.54f, 1f));
                partsMat.SetFloat("_OutlineWidth", 0f);
                partsMat.SetFloat("_Visibility", 1f);
                partsMat.SetFloat("_DitherFade", 1f);
                partsMat.SetFloat("_EnableSphereDither", 0f);
                partsMat.SetFloat("_StencilRef", 0f);
                partsMat.SetFloat("_InternalOutlineMask", 0.25f);
                partsMat.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(partsMat);

                string prefabPath = $"{PrefabRootDir}/Companions/{sp.PrefabName}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(sp.PrefabName);
                try
                {
                    Transform visuals = root.transform.Find("Visuals");
                    if (visuals == null)
                    {
                        visuals = new GameObject("Visuals").transform;
                        visuals.SetParent(root.transform, false);
                    }
                    visuals.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    visuals.localScale = Vector3.one;

                    if (!visuals.TryGetComponent<PixelPolicyNode>(out var policy))
                        policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                    policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                    policy.rotationMode = PixelRotationMode.Quantized16Dir;
                    policy.scaleMode = PixelScaleMode.DiscreteLevels;
                    policy.scaleLevels = new[] { 0.72f, 0.84f, 0.92f, 0.96f, 1f, 1.04f, 1.08f, 1.16f, 1.24f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    var bulbRoot = new GameObject("BulbRoot").transform;
                    bulbRoot.SetParent(visuals, false);
                    bulbRoot.SetLocalPositionAndRotation(new Vector3(0f, hoverBaseY, 0f), Quaternion.identity);

                    Renderer bodyR = MountPart(bodyPart, "Part_Body", bulbRoot, bulbMat, Vector3.zero, true);

                    var footLPivot = new GameObject("FootLPivot").transform;
                    footLPivot.SetParent(bulbRoot, false);
                    footLPivot.SetLocalPositionAndRotation(footLPos, Quaternion.identity);
                    MountPart(footLPart, "Part_FootL", footLPivot, partsMat, Vector3.zero, true);

                    var footRPivot = new GameObject("FootRPivot").transform;
                    footRPivot.SetParent(bulbRoot, false);
                    footRPivot.SetLocalPositionAndRotation(footRPos, Quaternion.identity);
                    MountPart(footRPart, "Part_FootR", footRPivot, partsMat, Vector3.zero, true);

                    // Independent Curved Blue Wire Antenna + Glowing Mini Bulb with 12 FPS PixelSpringBone!
                    var antennaPivot = new GameObject("AntennaPivot").transform;
                    antennaPivot.SetParent(bulbRoot, false);
                    antennaPivot.SetLocalPositionAndRotation(antennaPos, Quaternion.identity);
                    MountPart(antennaWirePart, "Part_AntennaWire", antennaPivot, partsMat, Vector3.zero, true);
                    Renderer antennaBulbR = MountPart(antennaBulbPart, "Part_AntennaBulb", antennaPivot, antennaBulbMat, Vector3.zero, false);

                    var antennaSpring = antennaPivot.gameObject.AddComponent<PixelSpringBone>();
                    antennaSpring.ConfigureSingleBone(
                        antennaPivot, antennaTip,
                        springStiffness: 0.62f, dampingRatio: 0.24f, gravity: 0.0f, maxConeDeg: 26f,
                        colliders: null, colliderTipRadius: 0.025f,
                        breezeAmplitude: 0.34f, breezePhase: 0.4f + i * 0.6f,
                        floorCollision: false, floorRef: root.transform, floorOffsetY: 0.05f);

                    if (sp.IsMegaBoss)
                    {
                        MountPart(screwBasePart, "Part_BossScrewBase", bulbRoot, partsMat, Vector3.zero, true);
                    }

                    Renderer faceR = MountPart(facePart, "Part_FacePlate", bulbRoot, sp.IsHyperCyan ? faceCyanMat : faceStdMat, Vector3.zero, false);
                    Renderer fxR   = MountPart(fxPart,   "Part_EmotionFX", bulbRoot, sp.IsHyperCyan ? flashFxCyanMat : flashFxStdMat, fxPos, false);
                    if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.15f; fxR.enabled = false; }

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
                    shadow.transform.localScale = new Vector3(0.46f, 0.42f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    var bounce = root.GetComponent<ProceduralBounceMotion>() ?? root.AddComponent<ProceduralBounceMotion>();
                    bounce.Configure(bulbRoot, 2.6f, 0.05f, 0.045f, 3.2f, i * 0.7f);

                    var nm = root.GetComponent<NengliangqiuPixelMotion>() ?? root.AddComponent<NengliangqiuPixelMotion>();
                    nm.motion = NengliangqiuPixelMotion.MotionType.ExpressionOnly;
                    nm.visualRoot = visuals;
                    nm.bulbRoot = bulbRoot;
                    nm.footLPivot = footLPivot;
                    nm.footRPivot = footRPivot;
                    nm.antennaPivot = antennaPivot;
                    nm.contactShadow = shadow.transform;
                    nm.antennaSpringBone = antennaSpring;
                    nm.glowRenderers = new[] { bodyR, antennaBulbR };
                    nm.hoverBaseY = hoverBaseY;
                    nm.contactShadowBaseScale = new Vector3(0.46f, 0.42f, 1f);
                    nm.facePlateRenderer = faceR;
                    nm.emotionFxRenderer = fxR;
                    nm.defaultExpression = sp.DefaultExpr;
                    nm.enableEmotionFx = sp.IsMegaBoss;
                    nm.overdriveGlow = sp.IsMegaBoss;
                    nm.autoBlink = true;
                    nm.phaseOffset = i * 0.35f;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Nengliangqiu prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
        }

        [MenuItem("Chu2u/Art/Rebuild Qimingzhe Mascot Prefabs")]
        public static void RebuildQimingzhePrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildQimingzhePrefabs(shadowMat);
            AssetDatabase.SaveAssets();
        }

        private readonly struct QimingzhePrefabSpec
        {
            public readonly string PrefabName;
            public readonly string PaletteName;
            public readonly bool Show3DShades;
            public readonly bool HasWitchHat;
            public readonly Color ShadowTint;
            public readonly QimingzheExpression DefaultExpr;

            public QimingzhePrefabSpec(
                string prefabName, string paletteName, bool show3DShades, bool hasWitchHat,
                Color shadowTint, QimingzheExpression defaultExpr)
            {
                PrefabName = prefabName; PaletteName = paletteName;
                Show3DShades = show3DShades; HasWitchHat = hasWitchHat;
                ShadowTint = shadowTint; DefaultExpr = defaultExpr;
            }
        }

        private static void BuildQimingzhePrefabs(Material shadowMaterial)
        {
            string rootDir = $"{CharacterArtDir}/Qimingzhe";
            string manifestPath = Path.GetFullPath($"{rootDir}/rig_manifest.json");
            if (!File.Exists(manifestPath))
                throw new System.InvalidOperationException($"Missing Qimingzhe rig_manifest.json: {manifestPath}");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject ImportPart(string partName)
            {
                string assetPath = $"{rootDir}/Part_{partName}.obj";
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter imp))
                    throw new System.InvalidOperationException($"Missing Qimingzhe part OBJ: {assetPath}");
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
                    ?? throw new System.InvalidOperationException($"Failed to load Qimingzhe part OBJ: {assetPath}");
            }

            GameObject bodyPart        = ImportPart("Body");
            GameObject tailPart        = ImportPart("Tail");
            GameObject shadesPart      = ImportPart("PixelShades");
            GameObject witchHatPart    = ImportPart("WitchHat");
            GameObject witchHatTipPart = ImportPart("WitchHatTip");
            GameObject facePart        = ImportPart("FacePlate");
            GameObject fxPart          = ImportPart("EmotionFX");

            Texture2D faceTex     = ImportPixelTexture($"{rootDir}/Tex_Face_Qimingzhe_Sheet.png", TextureWrapMode.Clamp, true);
            Texture2D comedyFxTex = ImportPixelTexture($"{rootDir}/Tex_Qimingzhe_ComedyFX.png", TextureWrapMode.Clamp, true);

            Shader toonShader  = Shader.Find("Chu2u/PixelToonLit");
            Shader faceShader  = Shader.Find("Chu2u/PixelFacePlate");
            Shader stripShader = Shader.Find("Chu2u/PixelSpriteStripUnlit");
            if (toonShader == null || faceShader == null || stripShader == null)
                throw new System.InvalidOperationException("Missing Qimingzhe shaders (PixelToonLit / PixelFacePlate / PixelSpriteStripUnlit).");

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

            string mJson = File.ReadAllText(manifestPath);
            Vector3 tailPos        = ReadVec3(mJson, "Tail",             new Vector3(-0.28713f, 0.14871f, 0.00142f));
            Vector3 tailTipLocal   = ReadVec3(mJson, "TailTipLocal",     new Vector3(-0.21878f, 0.33069f,-0.00078f));
            Vector3 hatPos         = ReadVec3(mJson, "WitchHat",         new Vector3(-0.04200f, 0.50252f,-0.01400f));
            Vector3 hatTipPos      = ReadVec3(mJson, "WitchHatTip",      new Vector3(-0.03800f, 0.16000f,-0.02000f));
            Vector3 hatTipLocal    = ReadVec3(mJson, "WitchHatTipLocal", new Vector3(-0.11200f, 0.11000f,-0.04800f));
            Vector3 fxPos          = ReadVec3(mJson, "EmotionFX",        new Vector3( 0.00000f, 0.60000f, 0.00000f));

            Material LoadOrCreateMat(string matName, Shader sh)
            {
                string p = $"{PaletteMatDir}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = sh; }
                return m;
            }

            // 4x1 curated comedy expression atlas!
            Material faceMat = LoadOrCreateMat("M_Qimingzhe_FacePlate", faceShader);
            faceMat.SetTexture("_BaseMap", faceTex);
            faceMat.SetColor("_BaseColor", Color.white);
            faceMat.SetFloat("_Cols", 4f);
            faceMat.SetFloat("_Rows", 1f);
            faceMat.SetFloat("_CommonCount", 16f);
            faceMat.SetFloat("_HasUniqueMap", 0f);
            faceMat.SetFloat("_ExprIndex", 0f);
            faceMat.SetFloat("_EyeMaskMinY", 1f);
            faceMat.SetFloat("_OverHairAlpha", 0f);
            faceMat.SetFloat("_AlphaCutoff", 0.16f);
            EditorUtility.SetDirty(faceMat);

            Material comedyFxMat = LoadOrCreateMat("M_Qimingzhe_ComedyFX", stripShader);
            comedyFxMat.SetTexture("_BaseMap", comedyFxTex);
            comedyFxMat.SetColor("_BaseColor", Color.white);
            comedyFxMat.SetFloat("_Cols", 6f);
            comedyFxMat.SetFloat("_Rows", 1f);
            comedyFxMat.SetFloat("_FrameIndex", 0f);
            comedyFxMat.SetFloat("_RowIndex", 0f);
            comedyFxMat.SetFloat("_AlphaCutoff", 0.15f);
            EditorUtility.SetDirty(comedyFxMat);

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

            var specs = new[]
            {
                new QimingzhePrefabSpec("PF_Mascot_Qimingzhe",          "Standard", false, false, new Color(0.68f, 0.66f, 0.78f, 1f), QimingzheExpression.DumbStare),
                new QimingzhePrefabSpec("PF_Mascot_Qimingzhe_Shades",   "Shades",   true,  false, new Color(0.68f, 0.66f, 0.78f, 1f), QimingzheExpression.SmugSquint),
                new QimingzhePrefabSpec("PF_Mascot_Qimingzhe_MegaBoss", "MegaBoss", false, true,  new Color(0.66f, 0.62f, 0.78f, 1f), QimingzheExpression.SmugSquint),
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                Texture2D palTex = ImportPixelTexture($"{rootDir}/Tex_Qimingzhe_{sp.PaletteName}_Palette.png", TextureWrapMode.Clamp, false);

                // Anti-coal warm charcoal-violet fur + Profile 0.25 (SoftChromaticActor)
                Material furMat = LoadOrCreateMat($"M_Qimingzhe_{sp.PaletteName}_Fur", toonShader);
                furMat.SetTexture("_BaseMap", palTex);
                furMat.SetColor("_BaseColor", Color.white);
                furMat.SetColor("_ShadowTint", sp.ShadowTint);
                furMat.SetColor("_OutlineColor", new Color(0.24f, 0.22f, 0.30f, 1f));
                furMat.SetFloat("_OutlineWidth", 0f);
                furMat.SetFloat("_Visibility", 1f);
                furMat.SetFloat("_DitherFade", 1f);
                furMat.SetFloat("_EnableSphereDither", 0f);
                furMat.SetFloat("_StencilRef", 0f);
                furMat.SetFloat("_InternalOutlineMask", 0.25f);
                furMat.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(furMat);

                if (sp.PaletteName == "Standard")
                {
                    Material cmpMat = LoadOrCreateMat("M_Qimingzhe_Standard_Outline00", toonShader);
                    cmpMat.CopyPropertiesFromMaterial(furMat);
                    cmpMat.SetFloat("_InternalOutlineMask", 0.00f);
                    EditorUtility.SetDirty(cmpMat);
                }

                string prefabPath = $"{PrefabRootDir}/Companions/{sp.PrefabName}.prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefabPath)));
                bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
                var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(sp.PrefabName);
                try
                {
                    Transform visuals = root.transform.Find("Visuals");
                    if (visuals == null)
                    {
                        visuals = new GameObject("Visuals").transform;
                        visuals.SetParent(root.transform, false);
                    }
                    visuals.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    visuals.localScale = Vector3.one;

                    if (!visuals.TryGetComponent<PixelPolicyNode>(out var policy))
                        policy = visuals.gameObject.AddComponent<PixelPolicyNode>();
                    policy.positionMode = PixelPositionMode.SnapToCameraGrid;
                    policy.rotationMode = PixelRotationMode.Quantized16Dir;
                    policy.scaleMode = PixelScaleMode.DiscreteLevels;
                    policy.scaleLevels = new[] { 0.72f, 0.84f, 0.92f, 0.96f, 1f, 1.04f, 1.08f, 1.16f, 1.24f };

                    for (int c = visuals.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(visuals.GetChild(c).gameObject);

                    MountPart(bodyPart, "Part_Body", visuals, furMat, Vector3.zero, true);

                    // Independent Big Fluffy Cat Tail with 12 FPS PixelSpringBone!
                    var tailPivot = new GameObject("TailPivot").transform;
                    tailPivot.SetParent(visuals, false);
                    tailPivot.SetLocalPositionAndRotation(tailPos, Quaternion.identity);
                    MountPart(tailPart, "Part_Tail", tailPivot, furMat, Vector3.zero, true);
                    var tailSpring = tailPivot.gameObject.AddComponent<PixelSpringBone>();
                    tailSpring.ConfigureSingleBone(
                        tailPivot, tailTipLocal,
                        springStiffness: 0.52f, dampingRatio: 0.28f, gravity: 0.0f, maxConeDeg: 28f,
                        colliders: null, colliderTipRadius: 0.03f,
                        breezeAmplitude: 0.32f, breezePhase: 0.3f + i * 0.6f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);

                    // 3D Chunky Pixel Sunglasses Prop (active by default on Shades variant, toggleable in Sandbox!)
                    Renderer shadesR = MountPart(shadesPart, "Part_PixelShades", visuals, furMat, Vector3.zero, true);
                    GameObject shadesGo = shadesR != null ? shadesR.transform.parent.gameObject : null;
                    if (shadesGo != null && shadesGo.transform == visuals)
                        shadesGo = shadesR.gameObject;
                    if (shadesGo != null)
                        shadesGo.SetActive(sp.Show3DShades);

                    // Halloween Witch Hat w/ Purple Bow + Pumpkin Buckle + Spring Tip (MegaBoss!)
                    Transform hatPivot = null;
                    PixelSpringBone hatTipSpring = null;
                    if (sp.HasWitchHat)
                    {
                        hatPivot = new GameObject("HatPivot").transform;
                        hatPivot.SetParent(visuals, false);
                        hatPivot.SetLocalPositionAndRotation(hatPos, Quaternion.identity);
                        MountPart(witchHatPart, "Part_WitchHat", hatPivot, furMat, Vector3.zero, true);

                        var hatTipPivot = new GameObject("HatTipPivot").transform;
                        hatTipPivot.SetParent(hatPivot, false);
                        hatTipPivot.SetLocalPositionAndRotation(hatTipPos, Quaternion.identity);
                        MountPart(witchHatTipPart, "Part_WitchHatTip", hatTipPivot, furMat, Vector3.zero, true);
                        hatTipSpring = hatTipPivot.gameObject.AddComponent<PixelSpringBone>();
                        hatTipSpring.ConfigureSingleBone(
                            hatTipPivot, hatTipLocal,
                            springStiffness: 0.56f, dampingRatio: 0.30f, gravity: 0.35f, maxConeDeg: 22f,
                            colliders: null, colliderTipRadius: 0.025f,
                            breezeAmplitude: 0.28f, breezePhase: 1.1f,
                            floorCollision: false, floorRef: root.transform, floorOffsetY: 0.05f);
                    }

                    Renderer faceR = MountPart(facePart, "Part_FacePlate", visuals, faceMat, Vector3.zero, false);
                    Renderer fxR   = MountPart(fxPart,   "Part_EmotionFX", visuals, comedyFxMat, fxPos, false);
                    if (fxR != null) { fxR.transform.localScale = Vector3.one * 1.12f; fxR.enabled = false; }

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
                    shadow.transform.localScale = new Vector3(0.64f, 0.56f, 1f);
                    Object.DestroyImmediate(shadow.GetComponent<Collider>());
                    var sr = shadow.GetComponent<Renderer>();
                    sr.sharedMaterial = shadowMaterial;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;

                    var bounce = root.GetComponent<ProceduralBounceMotion>() ?? root.AddComponent<ProceduralBounceMotion>();
                    bounce.Configure(visuals, 2.5f, 0.04f, 0.05f, 3.0f, i * 0.7f);

                    var qm = root.GetComponent<QimingzhePixelMotion>() ?? root.AddComponent<QimingzhePixelMotion>();
                    qm.motion = QimingzhePixelMotion.MotionType.ExpressionOnly;
                    qm.visualRoot = visuals;
                    qm.tailPivot = tailPivot;
                    qm.hatPivot = hatPivot;
                    qm.shades3DProp = shadesGo;
                    qm.tailSpringBone = tailSpring;
                    qm.hatTipSpringBone = hatTipSpring;
                    qm.facePlateRenderer = faceR;
                    qm.emotionFxRenderer = fxR;
                    qm.defaultExpression = sp.DefaultExpr;
                    qm.enableEmotionFx = sp.HasWitchHat;
                    qm.show3DShades = sp.Show3DShades;
                    qm.phaseOffset = i * 0.35f;

                    if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                        throw new System.InvalidOperationException($"Failed to save Qimingzhe prefab: {prefabPath}");
                }
                finally
                {
                    if (existing) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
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

        public static void RebuildHazelPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildHazelArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildIzayoiPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildIzayoiArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildMizukiPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildMizukiArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildMizukiWitchPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildMizukiWitchArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildMizukiJiraiPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildMizukiJiraiArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildHazelSchoolPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildHazelSchoolArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildHazelChefPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildHazelChefArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildHazelWhiteDressPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildHazelWhiteDressArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildLikoPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildLikoArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildKloaPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildKloaArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildKuonReiPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildKuonReiArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildXiaoReiPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildXiaoReiArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildKioiPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildKioiArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildXiaoKioiPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildXiaoKioiArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildMofuPrefab()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildMofuArticulatedPrefab(shadowMat);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildNoriAndMeiPrefabs()
        {
            Material shadowMat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatDir + "/M_Chu2u_FootShadow.mat");
            if (shadowMat == null)
                throw new System.InvalidOperationException("Missing M_Chu2u_FootShadow.mat asset.");
            BuildNoriArticulatedPrefab(shadowMat);
            BuildMeiArticulatedPrefab(shadowMat);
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

        private static void BuildHazelArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Hazel", shadowMaterial, hasTail: false, rigPhase: 0.35f);
        }

        private static void BuildIzayoiArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Izayoi", shadowMaterial, hasTail: true, rigPhase: 0.62f);
        }

        private static void BuildMizukiArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Mizuki", shadowMaterial, hasTail: false, rigPhase: 0.48f);
        }

        private static void BuildMizukiWitchArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("MizukiWitch", shadowMaterial, hasTail: true, rigPhase: 0.56f, faceAndOverrideSource: "Mizuki", tailAsBackHair: true);
        }

        private static void BuildMizukiJiraiArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("MizukiJirai", shadowMaterial, hasTail: false, rigPhase: 0.64f, faceAndOverrideSource: "Mizuki");
        }

        private static void BuildHazelSchoolArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("HazelSchool", shadowMaterial, hasTail: false, rigPhase: 0.44f, faceAndOverrideSource: "Hazel");
        }

        private static void BuildHazelChefArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("HazelChef", shadowMaterial, hasTail: false, rigPhase: 0.22f, faceAndOverrideSource: "Hazel");
        }

        private static void BuildHazelWhiteDressArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("HazelWhiteDress", shadowMaterial, hasTail: false, rigPhase: 0.78f, faceAndOverrideSource: "Hazel");
        }

        private static void BuildLikoArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Liko", shadowMaterial, hasTail: true, rigPhase: 0.52f, tailAsBackHair: true);
        }

        private static void BuildKloaArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Kloa", shadowMaterial, hasTail: true, rigPhase: 0.68f, tailAsBackHair: false);
        }

        private static void BuildKuonReiArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("KuonRei", shadowMaterial, hasTail: false, rigPhase: 0.31f);
        }

        private static void BuildXiaoReiArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("XiaoRei", shadowMaterial, hasTail: false, rigPhase: 0.61f);
        }

        private static void BuildKioiArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Kioi", shadowMaterial, hasTail: true, rigPhase: 0.67f, tailAsBackHair: true);
        }

        private static void BuildXiaoKioiArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("XiaoKioi", shadowMaterial, hasTail: true, rigPhase: 0.29f, tailAsBackHair: false);
        }

        private static void BuildMofuArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Mofu", shadowMaterial, hasTail: true, rigPhase: 0.42f, tailAsBackHair: false);
        }

        private static void BuildNoriArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Nori", shadowMaterial, hasTail: false, rigPhase: 0.36f, tailAsBackHair: false);
        }

        private static void BuildMeiArticulatedPrefab(Material shadowMaterial)
        {
            BuildArticulatedChibiPrefab("Mei", shadowMaterial, hasTail: false, rigPhase: 0.58f, tailAsBackHair: false);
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
                if (File.Exists(Path.GetFullPath($"{dir}/Part_HeadAcc.obj")))
                    MountPart(headPivot, "HeadAcc", bodyMat, castShadows: !json.Contains("\"hood_no_shadow\": true"));
                if (File.Exists(Path.GetFullPath($"{dir}/Part_SideFlowers.obj")))
                {
                    // Dedicated material-driven ArticulatedAccent (Profile 0.85) so post-process PixelOutlineComposite
                    // draws a spotless 1px dark outline around pure white hair flowers with ZERO geometry shell clipping!
                    string accentMatPath = $"{PaletteMatDir}/M_{charName}_Accent.mat";
                    var accentMat = AssetDatabase.LoadAssetAtPath<Material>(accentMatPath);
                    if (accentMat == null) { accentMat = new Material(bodyMat); AssetDatabase.CreateAsset(accentMat, accentMatPath); }
                    else { accentMat.CopyPropertiesFromMaterial(bodyMat); }
                    if (accentMat.HasProperty("_InternalOutlineMask")) accentMat.SetFloat("_InternalOutlineMask", 0.85f);
                    EditorUtility.SetDirty(accentMat);
                    MountPart(headPivot, "SideFlowers", accentMat, castShadows: false);
                }
                if (File.Exists(Path.GetFullPath($"{dir}/Part_Halo.obj")))
                {
                    Vector3 pHalo = ParsePivot("Halo", pHead + new Vector3(0f, 0.76f, -0.015f));
                    Transform haloPivot = MakePivot("HaloPivot", headPivot, pHalo - pHead);
                    MountPart(haloPivot, "Halo", bodyMat, true);
                    var haloFloat = haloPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                    haloFloat.Configure(
                        posStiffness: 13.0f, posDamping: 0.55f, driftRadius: 0.072f,
                        rotFollowSpeed: 10.5f, maxTiltDeg: 12.5f,
                        hoverAmpY: 0.018f, hoverAmpXZ: 0.005f, speed: 2.10f,
                        phase: rigPhase * 1.8f + 0.35f, floorRef: root.transform, floorY: 0.04f, radius: 0.04f);
                }
                if (File.Exists(Path.GetFullPath($"{dir}/Part_BackHalo.obj")))
                {
                    string gradTexPath = $"{dir}/Tex_{charName}_BackHalo_Grad.png";
                    Texture2D backHaloTex = paletteTex;
                    if (File.Exists(Path.GetFullPath(gradTexPath)))
                    {
                        var gImp = AssetImporter.GetAtPath(gradTexPath) as TextureImporter;
                        if (gImp == null)
                        {
                            AssetDatabase.ImportAsset(gradTexPath, ImportAssetOptions.ForceUpdate);
                            gImp = AssetImporter.GetAtPath(gradTexPath) as TextureImporter;
                        }
                        if (gImp != null)
                        {
                            gImp.textureType = TextureImporterType.Default;
                            gImp.sRGBTexture = true;
                            gImp.mipmapEnabled = false;
                            gImp.filterMode = FilterMode.Bilinear;
                            gImp.wrapMode = TextureWrapMode.Clamp;
                            gImp.textureCompression = TextureImporterCompression.Uncompressed;
                            gImp.SaveAndReimport();
                        }
                        var loadedGrad = AssetDatabase.LoadAssetAtPath<Texture2D>(gradTexPath);
                        if (loadedGrad != null) backHaloTex = loadedGrad;
                    }

                    string backHaloMatPath = $"{PaletteMatDir}/M_{charName}_BackHalo.mat";
                    var backHaloMat = AssetDatabase.LoadAssetAtPath<Material>(backHaloMatPath);
                    if (backHaloMat == null) { backHaloMat = new Material(toonShader); AssetDatabase.CreateAsset(backHaloMat, backHaloMatPath); }
                    else { backHaloMat.shader = toonShader; }
                    backHaloMat.SetTexture("_BaseMap", backHaloTex);
                    backHaloMat.SetColor("_BaseColor", Color.white);
                    backHaloMat.SetColor("_ShadowTint", new Color(0.92f, 0.68f, 0.32f, 1f));
                    backHaloMat.SetFloat("_AmbientStrength", 0.55f);
                    backHaloMat.SetColor("_RimColor", new Color(1.0f, 0.98f, 0.86f, 0.75f));
                    backHaloMat.SetFloat("_RimPower", 2.0f);
                    backHaloMat.SetColor("_EmissionColor", new Color(0.56f, 0.42f, 0.14f, 1f));
                    backHaloMat.SetFloat("_OutlineWidth", 0f);
                    backHaloMat.SetFloat("_Visibility", 1f);
                    backHaloMat.SetFloat("_DitherFade", 1f);
                    backHaloMat.SetFloat("_EnableSphereDither", 0f);
                    if (backHaloMat.HasProperty("_StencilRef")) backHaloMat.SetFloat("_StencilRef", 0f);
                    // Profile 0.50 (Luminous White/Gold Glow Silhouette): ZERO black outline -> bright radiant contour highlight!
                    if (backHaloMat.HasProperty("_InternalOutlineMask")) backHaloMat.SetFloat("_InternalOutlineMask", 0.50f);
                    if (backHaloMat.HasProperty("_Cull")) backHaloMat.SetFloat("_Cull", 0f);
                    EditorUtility.SetDirty(backHaloMat);

                    Vector3 pBackHalo = ParsePivot("BackHalo", pHead + new Vector3(0f, 0.37f, -0.460f));
                    Transform backHaloPivot = MakePivot("BackHaloPivot", headPivot, pBackHalo - pHead);
                    MountPart(backHaloPivot, "BackHalo", backHaloMat, castShadows: false);
                    var backHaloFloat = backHaloPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                    backHaloFloat.Configure(
                        posStiffness: 11.2f, posDamping: 0.52f, driftRadius: 0.082f,
                        rotFollowSpeed: 9.2f, maxTiltDeg: 10.5f,
                        hoverAmpY: 0.020f, hoverAmpXZ: 0.006f, speed: 1.85f,
                        phase: rigPhase * 1.8f + 1.95f, floorRef: root.transform, floorY: 0.04f, radius: 0.04f);
                }
                Renderer faceRenderer = MountPart(headPivot, "FacePlate", faceMat, castShadows: false);

                var torsoRepel = new[] { new PixelSpringBone.SphereColliderRef(torsoPivot, new Vector3(0f, 0.08f, 0f), 0.22f) };

                // Optional spring-rigged or floating soft-follow ears (e.g., Buxianghuola upright spring ears vs Mizuki floating mech ears!)
                bool floatingEars = json.Contains("\"floating_ears\": true");
                if (File.Exists(Path.GetFullPath($"{dir}/Part_EarL.obj")))
                {
                    Vector3 pEarL = ParsePivot("EarL", pHead + new Vector3(-0.24f, 0.41f, 0.01f));
                    Transform earLPivot = MakePivot("EarLPivot", headPivot, pEarL - pHead);
                    MountPart(earLPivot, "EarL", bodyMat, true);
                    if (floatingEars)
                    {
                        var floatEarL = earLPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                        floatEarL.Configure(
                            posStiffness: 13.5f, posDamping: 0.56f, driftRadius: 0.068f,
                            rotFollowSpeed: 11.0f, maxTiltDeg: 13.0f,
                            hoverAmpY: 0.015f, hoverAmpXZ: 0.004f, speed: 2.15f,
                            phase: rigPhase * 2.0f, floorRef: root.transform, floorY: 0.02f, radius: 0.035f);
                    }
                    else
                    {
                        Vector3 tipEarL = ParseSpringTip("EarL", new Vector3(-0.08f, 0.38f, 0.06f));
                        var sbEarL = earLPivot.gameObject.AddComponent<PixelSpringBone>();
                        sbEarL.ConfigureSingleBone(earLPivot, tipEarL,
                            springStiffness: 0.42f, dampingRatio: 0.22f, gravity: 0.04f, maxConeDeg: 14f,
                            colliders: null, colliderTipRadius: 0.03f,
                            breezeAmplitude: 0.28f, breezePhase: rigPhase * 1.9f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                    }
                }
                if (File.Exists(Path.GetFullPath($"{dir}/Part_EarR.obj")))
                {
                    Vector3 pEarR = ParsePivot("EarR", pHead + new Vector3(0.24f, 0.41f, 0.01f));
                    Transform earRPivot = MakePivot("EarRPivot", headPivot, pEarR - pHead);
                    MountPart(earRPivot, "EarR", bodyMat, true);
                    if (floatingEars)
                    {
                        var floatEarR = earRPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                        floatEarR.Configure(
                            posStiffness: 12.8f, posDamping: 0.54f, driftRadius: 0.072f,
                            rotFollowSpeed: 10.5f, maxTiltDeg: 14.0f,
                            hoverAmpY: 0.016f, hoverAmpXZ: 0.005f, speed: 2.05f,
                            phase: rigPhase * 2.0f + 1.45f, floorRef: root.transform, floorY: 0.02f, radius: 0.035f);
                    }
                    else
                    {
                        Vector3 tipEarR = ParseSpringTip("EarR", new Vector3(0.08f, 0.38f, 0.06f));
                        var sbEarR = earRPivot.gameObject.AddComponent<PixelSpringBone>();
                        sbEarR.ConfigureSingleBone(earRPivot, tipEarR,
                            springStiffness: 0.42f, dampingRatio: 0.22f, gravity: 0.04f, maxConeDeg: 14f,
                            colliders: null, colliderTipRadius: 0.03f,
                            breezeAmplitude: 0.28f, breezePhase: rigPhase * 1.9f + 0.65f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                    }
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

                // Optional bouncy Ahoge (single-segment PixelSpringBone on HeadPivot, e.g., Mei's iconic curved hook ahoge!)
                if (File.Exists(Path.GetFullPath($"{dir}/Part_Ahoge.obj")))
                {
                    Vector3 pAhoge = ParsePivot("Ahoge", pHead + new Vector3(0f, 0.47f, 0.09f));
                    Transform ahogePivot = MakePivot("AhogePivot", headPivot, pAhoge - pHead);
                    MountPart(ahogePivot, "Ahoge", bodyMat, true);
                    Vector3 tipAhoge = ParseSpringTip("Ahoge", new Vector3(0f, 0.12f, 0.02f));
                    var sbAhoge = ahogePivot.gameObject.AddComponent<PixelSpringBone>();
                    sbAhoge.ConfigureSingleBone(
                        ahogePivot, tipAhoge,
                        springStiffness: 0.48f, dampingRatio: 0.24f, gravity: 0.18f, maxConeDeg: 18f,
                        colliders: null, colliderTipRadius: 0.015f,
                        breezeAmplitude: 0.45f, breezePhase: rigPhase * 2.5f + 0.35f,
                        floorCollision: false, floorRef: null, floorOffsetY: 0f);
                }

                // Optional dual-layer translucent lace veil material for TwinTailVeilL_0..2 & TwinTailVeilR_0..2 (e.g., Mei!)
                Material twinTailVeilMat = null;
                if (json.Contains("\"translucent_twintail_veil\": true"))
                {
                    Shader ttVeilShader = Shader.Find("Chu2u/PixelTranslucentVeil");
                    if (ttVeilShader != null)
                    {
                        string ttVeilTexPath = $"{dir}/Tex_{charName}_TwinTailVeil.png";
                        Texture2D ttVeilTex = Texture2D.whiteTexture;
                        if (File.Exists(Path.GetFullPath(ttVeilTexPath)))
                        {
                            var vImp = AssetImporter.GetAtPath(ttVeilTexPath) as TextureImporter;
                            if (vImp == null)
                            {
                                AssetDatabase.ImportAsset(ttVeilTexPath, ImportAssetOptions.ForceUpdate);
                                vImp = AssetImporter.GetAtPath(ttVeilTexPath) as TextureImporter;
                            }
                            if (vImp != null)
                            {
                                vImp.textureType = TextureImporterType.Default;
                                vImp.sRGBTexture = true;
                                vImp.alphaIsTransparency = true;
                                vImp.mipmapEnabled = false;
                                vImp.filterMode = FilterMode.Point;
                                vImp.wrapMode = TextureWrapMode.Repeat;
                                vImp.textureCompression = TextureImporterCompression.Uncompressed;
                                vImp.SaveAndReimport();
                            }
                            var loadedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ttVeilTexPath);
                            if (loadedTex != null) ttVeilTex = loadedTex;
                        }

                        string ttVeilMatPath = $"{PaletteMatDir}/M_{charName}_TwinTailVeil.mat";
                        var vMat = AssetDatabase.LoadAssetAtPath<Material>(ttVeilMatPath);
                        if (vMat == null) { vMat = new Material(ttVeilShader); AssetDatabase.CreateAsset(vMat, ttVeilMatPath); }
                        else { vMat.shader = ttVeilShader; }
                        vMat.SetTexture("_BaseMap", ttVeilTex);
                        vMat.SetColor("_BaseColor", Color.white);
                        vMat.SetFloat("_AlphaScale", 1.0f);
                        vMat.SetColor("_FresnelColor", new Color(0.98f, 0.94f, 1.00f, 1.0f));
                        vMat.SetFloat("_FresnelPower", 2.4f);
                        vMat.SetFloat("_FresnelStrength", 0.30f);
                        vMat.SetColor("_ShadowTint", new Color(0.82f, 0.78f, 0.94f, 1.0f));
                        vMat.SetFloat("_AmbientLift", 0.32f);
                        vMat.SetColor("_EmissionColor", new Color(0.06f, 0.05f, 0.10f, 0.0f));
                        if (vMat.HasProperty("_WaveAmp")) vMat.SetFloat("_WaveAmp", 0.006f);
                        if (vMat.HasProperty("_WaveSpeed")) vMat.SetFloat("_WaveSpeed", 2.4f);
                        EditorUtility.SetDirty(vMat);
                        twinTailVeilMat = vMat;
                    }
                }

                // Optional independent TwinTail pivots: supports 3-bone (Chu2u/Mei), 2-bone (Diudiu), or single-bone fallback (Nori)!
                if (File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailL_0.obj")))
                {
                    bool hasL2 = File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailL_2.obj"));
                    Vector3 pL0 = ParsePivot("TwinTailL_0", pTwinTailL);
                    Vector3 pL1 = ParsePivot("TwinTailL_1", pL0 + new Vector3(-0.08f, -0.15f, -0.05f));
                    Transform twinL0 = MakePivot("TwinTailLPivot_0", headPivot, pL0 - pHead);
                    MountPart(twinL0, "TwinTailL_0", bodyMat, true);
                    if (twinTailVeilMat != null && File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailVeilL_0.obj")))
                        MountPart(twinL0, "TwinTailVeilL_0", twinTailVeilMat, false);
                    Transform twinL1 = MakePivot("TwinTailLPivot_1", twinL0, pL1 - pL0);
                    MountPart(twinL1, "TwinTailL_1", bodyMat, true);
                    if (twinTailVeilMat != null && File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailVeilL_1.obj")))
                        MountPart(twinL1, "TwinTailVeilL_1", twinTailVeilMat, false);

                    var sbL = twinL0.gameObject.AddComponent<PixelSpringBone>();
                    if (hasL2)
                    {
                        Vector3 pL2 = ParsePivot("TwinTailL_2", pL1 + new Vector3(-0.08f, -0.17f, -0.05f));
                        Transform twinL2 = MakePivot("TwinTailLPivot_2", twinL1, pL2 - pL1);
                        MountPart(twinL2, "TwinTailL_2", bodyMat, true);
                        if (twinTailVeilMat != null && File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailVeilL_2.obj")))
                            MountPart(twinL2, "TwinTailVeilL_2", twinTailVeilMat, false);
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
                    if (twinTailVeilMat != null && File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailVeilR_0.obj")))
                        MountPart(twinR0, "TwinTailVeilR_0", twinTailVeilMat, false);
                    Transform twinR1 = MakePivot("TwinTailRPivot_1", twinR0, pR1 - pR0);
                    MountPart(twinR1, "TwinTailR_1", bodyMat, true);
                    if (twinTailVeilMat != null && File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailVeilR_1.obj")))
                        MountPart(twinR1, "TwinTailVeilR_1", twinTailVeilMat, false);

                    var sbR = twinR0.gameObject.AddComponent<PixelSpringBone>();
                    if (hasR2)
                    {
                        Vector3 pR2 = ParsePivot("TwinTailR_2", pR1 + new Vector3(0.08f, -0.17f, -0.05f));
                        Transform twinR2 = MakePivot("TwinTailRPivot_2", twinR1, pR2 - pR1);
                        MountPart(twinR2, "TwinTailR_2", bodyMat, true);
                        if (twinTailVeilMat != null && File.Exists(Path.GetFullPath($"{dir}/Part_TwinTailVeilR_2.obj")))
                            MountPart(twinR2, "TwinTailVeilR_2", twinTailVeilMat, false);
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
                if (File.Exists(Path.GetFullPath($"{dir}/Part_ArmL.obj")))
                {
                    MountPart(armLPivot, "ArmL", bodyMat, true);
                }
                if (File.Exists(Path.GetFullPath($"{dir}/Part_SleeveL.obj")))
                {
                    Vector3 pSleeveL = ParsePivot("SleeveL", pArmL + new Vector3(-0.07f, -0.09f, 0.005f));
                    Transform sleeveLPivot = MakePivot("SleeveLPivot", armLPivot, pSleeveL - pArmL);
                    MountPart(sleeveLPivot, "SleeveL", bodyMat, true);
                    Vector3 tipSleeveL = ParseSpringTip("SleeveL", new Vector3(-0.04f, -0.32f, -0.02f));
                    var sbSleeveL = sleeveLPivot.gameObject.AddComponent<PixelSpringBone>();
                    sbSleeveL.ConfigureSingleBone(sleeveLPivot, tipSleeveL,
                        springStiffness: 0.44f, dampingRatio: 0.30f, gravity: 0.88f, maxConeDeg: 20f,
                        colliders: torsoRepel, colliderTipRadius: 0.045f,
                        breezeAmplitude: 0.48f, breezePhase: rigPhase * 2.0f + 0.35f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.025f);
                }
                Vector3 handLManifest = ParseVec3InBlock("sockets_local_unity_lh", "HandL", Vector3.zero);
                Vector3 handLOffset = handLManifest != Vector3.zero
                    ? handLManifest
                    : EstimateArmHandCenter(armLPivot, new Vector3(-0.11f, -0.15f, 0.02f));
                Transform handLSocket = MakePivot("HandLSocket", armLPivot, handLOffset);
                handLSocket.localRotation = Quaternion.Euler(0f, -16f, 0f);
                // Keep HandLSocket cleanly empty by default (Guard projects a forward Force-Field Barrier VFX instead of a physical shield!)
                GameObject handLProp = MountWeaponDefinition(handLSocket, "Prop_HandL", leftWeaponDef, null);

                Transform armRPivot = MakePivot("ArmRPivot", torsoPivot, pArmR - pTorso);
                if (File.Exists(Path.GetFullPath($"{dir}/Part_ArmR.obj")))
                {
                    MountPart(armRPivot, "ArmR", bodyMat, true);
                }
                if (File.Exists(Path.GetFullPath($"{dir}/Part_SleeveR.obj")))
                {
                    Vector3 pSleeveR = ParsePivot("SleeveR", pArmR + new Vector3(0.07f, -0.09f, 0.005f));
                    Transform sleeveRPivot = MakePivot("SleeveRPivot", armRPivot, pSleeveR - pArmR);
                    MountPart(sleeveRPivot, "SleeveR", bodyMat, true);
                    Vector3 tipSleeveR = ParseSpringTip("SleeveR", new Vector3(0.04f, -0.32f, -0.02f));
                    var sbSleeveR = sleeveRPivot.gameObject.AddComponent<PixelSpringBone>();
                    sbSleeveR.ConfigureSingleBone(sleeveRPivot, tipSleeveR,
                        springStiffness: 0.44f, dampingRatio: 0.30f, gravity: 0.88f, maxConeDeg: 20f,
                        colliders: torsoRepel, colliderTipRadius: 0.045f,
                        breezeAmplitude: 0.48f, breezePhase: rigPhase * 2.0f + 1.15f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.025f);
                }
                Vector3 handRManifest = ParseVec3InBlock("sockets_local_unity_lh", "HandR", Vector3.zero);
                Vector3 handROffset = handRManifest != Vector3.zero
                    ? handRManifest
                    : EstimateArmHandCenter(armRPivot, new Vector3(0.11f, -0.15f, 0.02f));
                Transform handRSocket = MakePivot("HandRSocket", armRPivot, handROffset);
                handRSocket.localRotation = Quaternion.Euler(68f, 0f, 0f);
                Mesh fallbackRightMesh = (rightWeaponDef == null && leftWeaponDef == null)
                    ? Chu2uAnimationAssetsBuilder.GetCharacterWeaponMesh(srcChar)
                    : null;
                GameObject handRProp = MountWeaponDefinition(handRSocket, "Prop_HandR", rightWeaponDef, fallbackRightMesh);

                Transform tailPivot = null;
                var tailRepel = new[] { new PixelSpringBone.SphereColliderRef(torsoPivot, new Vector3(0f, 0.10f, 0.04f), 0.16f) };
                bool unifiedVeilBackHair = json.Contains("\"unified_veil_backhair\": true");
                if (hasTail && !unifiedVeilBackHair && File.Exists(Path.GetFullPath($"{dir}/Part_Tail_0.obj")))
                {
                    bool hasT2 = File.Exists(Path.GetFullPath($"{dir}/Part_Tail_2.obj"));
                    Vector3 pT0 = ParsePivot("Tail_0", pTail);
                    Vector3 pT1 = ParsePivot("Tail_1", pT0 + new Vector3(-0.12f, -0.08f, -0.18f));
                    Transform tailParent = tailAsBackHair ? headPivot : torsoPivot;
                    Vector3 tailParentWorld = tailAsBackHair ? pHead : pTorso;
                    tailPivot = MakePivot("TailPivot", tailParent, pT0 - tailParentWorld);
                    MountPart(tailPivot, "Tail_0", bodyMat, true);
                    Transform tail1Pivot = MakePivot("TailPivot_1", tailPivot, pT1 - pT0);
                    MountPart(tail1Pivot, "Tail_1", bodyMat, true);

                    var sbTail = tailPivot.gameObject.AddComponent<PixelSpringBone>();
                    if (hasT2 && !tailAsBackHair)
                    {
                        // 3-segment sculpted plush animal tail (e.g., Izayoi's big S-curved ringed raccoon tail):
                        // excludeRoot=true lets 12 FPS ChibiArticulatedRig tailEuler animation drive TailPivot cleanly from the waist,
                        // while TailPivot_1 & TailPivot_2 trail with lively spring-damper inertia & idle breeze!
                        Vector3 pT2 = ParsePivot("Tail_2", pT1 + new Vector3(-0.14f, 0.16f, -0.08f));
                        Transform tail2Pivot = MakePivot("TailPivot_2", tail1Pivot, pT2 - pT1);
                        MountPart(tail2Pivot, "Tail_2", bodyMat, true);
                        Vector3 tipT2 = ParseSpringTip("Tail_2", new Vector3(-0.08f, 0.18f, 0.04f));
                        sbTail.ConfigureChain(
                            new[] { tailPivot, tail1Pivot, tail2Pivot }, tipT2,
                            springStiffness: 0.40f, dampingRatio: 0.28f, gravity: 0.06f, maxConeDeg: 14f,
                            tipScale: 0.62f, excludeRoot: true, colliders: null, colliderTipRadius: 0.065f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                            breezeAmplitude: 0.85f, breezePhase: rigPhase * 2.5f + 1.3f);
                    }
                    else if (tailAsBackHair)
                    {
                        // Full flowing back-hair curtain below back-of-skull: BOTH Tail_0 and Tail_1 sway smoothly
                        // as a unified 2-bone chain (deeply tucked 10cm inside Part_Hair skull cap -> lively swing, ZERO gap!)
                        Vector3 tipT1 = ParseSpringTip("Tail_1", Vector3.zero);
                        sbTail.ConfigureChain(
                            new[] { tailPivot, tail1Pivot }, tipT1,
                            springStiffness: 0.34f, dampingRatio: 0.28f, gravity: 0.95f, maxConeDeg: 18f,
                            tipScale: 0.52f, excludeRoot: false, colliders: torsoRepel, colliderTipRadius: 0.055f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                            breezeAmplitude: 0.48f, breezePhase: rigPhase * 2.1f);
                    }
                    else
                    {
                        Vector3 tipT1 = ParseSpringTip("Tail_1", Vector3.zero);
                        bool isPlushBigTail = charName == "Mofu";
                        sbTail.ConfigureChain(
                            new[] { tailPivot, tail1Pivot }, tipT1,
                            springStiffness: isPlushBigTail ? 0.34f : 0.25f,
                            dampingRatio: isPlushBigTail ? 0.26f : 0.21f,
                            gravity: isPlushBigTail ? 0.08f : 0.12f,
                            maxConeDeg: isPlushBigTail ? 18f : 40f,
                            tipScale: isPlushBigTail ? 0.54f : 0.46f,
                            excludeRoot: false,
                            colliders: tailRepel,
                            colliderTipRadius: isPlushBigTail ? 0.055f : 0.035f,
                            floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                            breezeAmplitude: isPlushBigTail ? 0.72f : 0.90f,
                            breezePhase: rigPhase * 2.5f + 1.3f);
                    }

                    // Optional luminous floating angel halo orbiting above tail tip (e.g., Mofu's pastel pink-white tail halo!)
                    if (File.Exists(Path.GetFullPath($"{dir}/Part_TailHalo.obj")))
                    {
                        string tailHaloMatPath = $"{PaletteMatDir}/M_{charName}_TailHalo.mat";
                        var tailHaloMat = AssetDatabase.LoadAssetAtPath<Material>(tailHaloMatPath);
                        if (tailHaloMat == null) { tailHaloMat = new Material(toonShader); AssetDatabase.CreateAsset(tailHaloMat, tailHaloMatPath); }
                        else { tailHaloMat.shader = toonShader; }
                        tailHaloMat.SetTexture("_BaseMap", paletteTex);
                        tailHaloMat.SetColor("_BaseColor", Color.white);
                        tailHaloMat.SetColor("_ShadowTint", new Color(0.98f, 0.86f, 0.92f, 1f));
                        tailHaloMat.SetFloat("_AmbientStrength", 0.65f);
                        tailHaloMat.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.99f, 0.85f));
                        tailHaloMat.SetFloat("_RimPower", 1.8f);
                        tailHaloMat.SetColor("_EmissionColor", new Color(0.58f, 0.40f, 0.48f, 1f));
                        tailHaloMat.SetFloat("_OutlineWidth", 0f);
                        tailHaloMat.SetFloat("_Visibility", 1f);
                        tailHaloMat.SetFloat("_DitherFade", 1f);
                        tailHaloMat.SetFloat("_EnableSphereDither", 0f);
                        if (tailHaloMat.HasProperty("_StencilRef")) tailHaloMat.SetFloat("_StencilRef", 0f);
                        // Profile 0.50 (Luminous White Glow Silhouette): ZERO black outline -> radiant pastel-white contour highlight!
                        if (tailHaloMat.HasProperty("_InternalOutlineMask")) tailHaloMat.SetFloat("_InternalOutlineMask", 0.50f);
                        if (tailHaloMat.HasProperty("_Cull")) tailHaloMat.SetFloat("_Cull", 0f);
                        EditorUtility.SetDirty(tailHaloMat);

                        Vector3 pTailHalo = ParsePivot("TailHalo", pT1 + new Vector3(0.28f, 0.35f, 0.10f));
                        Transform tailHaloPivot = MakePivot("TailHaloPivot", tail1Pivot, pTailHalo - pT1);
                        MountPart(tailHaloPivot, "TailHalo", tailHaloMat, castShadows: false);
                        var tailHaloFloat = tailHaloPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                        tailHaloFloat.Configure(
                            posStiffness: 12.5f, posDamping: 0.56f, driftRadius: 0.068f,
                            rotFollowSpeed: 10.0f, maxTiltDeg: 11.0f,
                            hoverAmpY: 0.016f, hoverAmpXZ: 0.005f, speed: 2.05f,
                            phase: rigPhase * 1.9f + 0.7f, floorRef: root.transform, floorY: 0.04f, radius: 0.04f);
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

                if (File.Exists(Path.GetFullPath($"{dir}/Part_Veil_0.obj")))
                {
                    bool useTranslucentVeil = json.Contains("\"translucent_veil\": true");
                    Material veilMat = bodyMat;
                    bool veilCastShadows = true;
                    if (useTranslucentVeil)
                    {
                        Shader veilShader = Shader.Find("Chu2u/PixelTranslucentVeil");
                        if (veilShader != null)
                        {
                            string veilTexPath = $"{dir}/Tex_{charName}_Veil.png";
                            Texture2D veilTex = Texture2D.whiteTexture;
                            if (File.Exists(Path.GetFullPath(veilTexPath)))
                            {
                                var vImp = AssetImporter.GetAtPath(veilTexPath) as TextureImporter;
                                if (vImp == null)
                                {
                                    AssetDatabase.ImportAsset(veilTexPath, ImportAssetOptions.ForceUpdate);
                                    vImp = AssetImporter.GetAtPath(veilTexPath) as TextureImporter;
                                }
                                if (vImp != null)
                                {
                                    vImp.textureType = TextureImporterType.Default;
                                    vImp.sRGBTexture = true;
                                    vImp.alphaIsTransparency = true;
                                    vImp.mipmapEnabled = false;
                                    vImp.filterMode = FilterMode.Point;
                                    vImp.wrapMode = TextureWrapMode.Clamp;
                                    vImp.textureCompression = TextureImporterCompression.Uncompressed;
                                    vImp.SaveAndReimport();
                                }
                                var loadedVeilTex = AssetDatabase.LoadAssetAtPath<Texture2D>(veilTexPath);
                                if (loadedVeilTex != null) veilTex = loadedVeilTex;
                            }

                            string veilMatPath = $"{PaletteMatDir}/M_{charName}_Veil.mat";
                            var vMat = AssetDatabase.LoadAssetAtPath<Material>(veilMatPath);
                            if (vMat == null) { vMat = new Material(veilShader); AssetDatabase.CreateAsset(vMat, veilMatPath); }
                            else { vMat.shader = veilShader; }
                            vMat.SetTexture("_BaseMap", veilTex);
                            vMat.SetColor("_BaseColor", new Color(1.0f, 1.0f, 1.0f, 1.0f));
                            vMat.SetFloat("_AlphaScale", 1.0f);
                            vMat.SetColor("_FresnelColor", new Color(0.98f, 0.99f, 1.0f, 1.0f));
                            vMat.SetFloat("_FresnelPower", 2.5f);
                            vMat.SetFloat("_FresnelStrength", 0.30f);
                            vMat.SetColor("_ShadowTint", new Color(0.80f, 0.82f, 0.94f, 1.0f));
                            vMat.SetFloat("_AmbientLift", 0.30f);
                            vMat.SetColor("_EmissionColor", new Color(0.05f, 0.06f, 0.10f, 0.0f));
                            if (vMat.HasProperty("_WaveAmp")) vMat.SetFloat("_WaveAmp", 0.016f);
                            if (vMat.HasProperty("_WaveSpeed")) vMat.SetFloat("_WaveSpeed", 2.4f);
                            EditorUtility.SetDirty(vMat);
                            veilMat = vMat;
                            veilCastShadows = false;
                        }
                    }

                    if (File.Exists(Path.GetFullPath($"{dir}/Part_VeilCap.obj")))
                    {
                        MountPart(headPivot, "VeilCap", veilMat, castShadows: veilCastShadows);
                    }

                    Vector3 pV0 = ParsePivot("Veil_0", pHead + new Vector3(0f, 0.12f, -0.18f));
                    Transform veil0Pivot = MakePivot("VeilPivot_0", headPivot, pV0 - pHead);
                    if (unifiedVeilBackHair && File.Exists(Path.GetFullPath($"{dir}/Part_Tail_0.obj")))
                    {
                        // Unified zero-G physics: seamless single-sheet back hair + translucent veil share the EXACT same spring pivot!
                        // Guarantees ZERO mid-hair fracture and makes hair-through-veil clipping mathematically impossible!
                        MountPart(veil0Pivot, "Tail_0", hairMat, true);
                    }
                    MountPart(veil0Pivot, "Veil_0", veilMat, veilCastShadows);
                    var veilRepel = new[]
                    {
                        new PixelSpringBone.SphereColliderRef(torsoPivot, new Vector3(0f, 0.10f, 0.02f), 0.23f),
                        new PixelSpringBone.SphereColliderRef(torsoPivot, new Vector3(0f, -0.04f, 0.02f), 0.21f),
                    };
                    var sbVeil = veil0Pivot.gameObject.AddComponent<PixelSpringBone>();
                    bool hasV1 = File.Exists(Path.GetFullPath($"{dir}/Part_Veil_1.obj"));
                    bool hasV2 = File.Exists(Path.GetFullPath($"{dir}/Part_Veil_2.obj"));
                    float veilStiff = useTranslucentVeil ? 0.36f : 0.36f;
                    float veilDamp = useTranslucentVeil ? 0.32f : 0.34f;
                    float veilGrav = useTranslucentVeil ? 0.90f : 1.15f;
                    float veilCone = useTranslucentVeil ? 18f : 18f;
                    float veilBreeze = useTranslucentVeil ? 0.48f : 0.42f;
                    if (!hasV1)
                    {
                        // Seamless single-sheet translucent veil (+ unified back hair when enabled): silky ZERO-GRAVITY dreamy float!
                        Vector3 tipV0 = ParseSpringTip("Veil_0", new Vector3(0f, -0.88f, -0.22f));
                        sbVeil.ConfigureSingleBone(
                            veil0Pivot, tipV0,
                            springStiffness: 0.34f, dampingRatio: 0.38f, gravity: 0.0f, maxConeDeg: 15f,
                            colliders: null, colliderTipRadius: 0.055f,
                            breezeAmplitude: 0.38f, breezePhase: rigPhase * 2.0f,
                            floorCollision: false, floorRef: root.transform, floorOffsetY: 0.025f,
                            breezeSpeed: 2.0f, enableZeroGFloat: true);
                    }
                    else
                    {
                        Vector3 pV1 = ParsePivot("Veil_1", pV0 + new Vector3(0f, -0.30f, -0.01f));
                        Transform veil1Pivot = MakePivot("VeilPivot_1", veil0Pivot, pV1 - pV0);
                        MountPart(veil1Pivot, "Veil_1", veilMat, veilCastShadows);
                        if (hasV2)
                        {
                            Vector3 pV2 = ParsePivot("Veil_2", pV1 + new Vector3(0f, -0.22f, -0.01f));
                            Transform veil2Pivot = MakePivot("VeilPivot_2", veil1Pivot, pV2 - pV1);
                            MountPart(veil2Pivot, "Veil_2", veilMat, veilCastShadows);
                            Vector3 tipV2 = ParseSpringTip("Veil_2", new Vector3(0f, -0.18f, -0.02f));
                            sbVeil.ConfigureChain(
                                new[] { veil0Pivot, veil1Pivot, veil2Pivot }, tipV2,
                                springStiffness: veilStiff, dampingRatio: veilDamp, gravity: veilGrav, maxConeDeg: veilCone,
                                tipScale: 0.54f, excludeRoot: false, colliders: veilRepel, colliderTipRadius: 0.055f,
                                floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                                breezeAmplitude: veilBreeze, breezePhase: rigPhase * 2.0f);
                        }
                        else
                        {
                            Vector3 tipV1 = ParseSpringTip("Veil_1", new Vector3(0f, -0.26f, -0.02f));
                            sbVeil.ConfigureChain(
                                new[] { veil0Pivot, veil1Pivot }, tipV1,
                                springStiffness: veilStiff, dampingRatio: veilDamp, gravity: veilGrav, maxConeDeg: veilCone,
                                tipScale: 0.54f, excludeRoot: false, colliders: veilRepel, colliderTipRadius: 0.055f,
                                floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                                breezeAmplitude: veilBreeze, breezePhase: rigPhase * 2.0f);
                        }
                    }
                }

                // Extra-long twin 3-segment sweeping ribbon trails on TorsoPivot (e.g., Kioi's white-gold swallowtail ribbons!)
                foreach (var ribSpec in new[] { ("RibbonTrailL", -1f, 0.35f), ("RibbonTrailR", 1f, 2.25f) })
                {
                    string prefix = ribSpec.Item1;
                    float sx = ribSpec.Item2;
                    float phaseOff = ribSpec.Item3;
                    if (File.Exists(Path.GetFullPath($"{dir}/Part_{prefix}_0.obj")) &&
                        File.Exists(Path.GetFullPath($"{dir}/Part_{prefix}_1.obj")) &&
                        File.Exists(Path.GetFullPath($"{dir}/Part_{prefix}_2.obj")))
                    {
                        Vector3 pR0 = ParsePivot($"{prefix}_0", pTorso + new Vector3(sx * 0.08f, 0.16f, -0.11f));
                        Vector3 pR1 = ParsePivot($"{prefix}_1", pR0 + new Vector3(sx * 0.16f, -0.14f, -0.04f));
                        Vector3 pR2 = ParsePivot($"{prefix}_2", pR1 + new Vector3(sx * 0.08f, -0.15f, -0.08f));
                        Transform r0Pivot = MakePivot($"{prefix}Pivot_0", torsoPivot, pR0 - pTorso);
                        MountPart(r0Pivot, $"{prefix}_0", bodyMat, true);
                        Transform r1Pivot = MakePivot($"{prefix}Pivot_1", r0Pivot, pR1 - pR0);
                        MountPart(r1Pivot, $"{prefix}_1", bodyMat, true);
                        Transform r2Pivot = MakePivot($"{prefix}Pivot_2", r1Pivot, pR2 - pR1);
                        MountPart(r2Pivot, $"{prefix}_2", bodyMat, true);
                        Vector3 tipR2 = ParseSpringTip($"{prefix}_2", new Vector3(sx * 0.12f, -0.14f, -0.05f));
                        var sbRib = r0Pivot.gameObject.AddComponent<PixelSpringBone>();
                        // ZERO-GRAVITY dreamy ethereal float: peaceful silky waves when idle (ZERO ground/body kicking!), lively trailing when moving!
                        sbRib.ConfigureChain(
                            new[] { r0Pivot, r1Pivot, r2Pivot }, tipR2,
                            springStiffness: 0.30f, dampingRatio: 0.34f, gravity: 0.0f, maxConeDeg: 28f,
                            tipScale: 0.56f, excludeRoot: false, colliders: null, colliderTipRadius: 0.035f,
                            floorCollision: false, floorRef: root.transform, floorOffsetY: 0.025f,
                            breezeAmplitude: 0.42f, breezePhase: rigPhase * 2.1f + phaseOff, breezeSpeed: 1.9f,
                            enableZeroGFloat: true);
                    }
                }

                // Twin floating luminous spiral Will-o'-the-Wisps (e.g., Kioi's shoulder ghost flames!)
                if (File.Exists(Path.GetFullPath($"{dir}/Part_WillOWispL.obj")) || File.Exists(Path.GetFullPath($"{dir}/Part_WillOWispR.obj")))
                {
                    string wispTexPath = $"{dir}/Tex_{charName}_WillOWisp.png";
                    Texture2D wispTex = paletteTex;
                    if (File.Exists(Path.GetFullPath(wispTexPath)))
                    {
                        var wImp = AssetImporter.GetAtPath(wispTexPath) as TextureImporter;
                        if (wImp == null)
                        {
                            AssetDatabase.ImportAsset(wispTexPath, ImportAssetOptions.ForceUpdate);
                            wImp = AssetImporter.GetAtPath(wispTexPath) as TextureImporter;
                        }
                        if (wImp != null)
                        {
                            wImp.textureType = TextureImporterType.Default;
                            wImp.sRGBTexture = true;
                            wImp.mipmapEnabled = false;
                            wImp.filterMode = FilterMode.Point;
                            wImp.wrapMode = TextureWrapMode.Clamp;
                            wImp.textureCompression = TextureImporterCompression.Uncompressed;
                            wImp.SaveAndReimport();
                        }
                        var loadedWispTex = AssetDatabase.LoadAssetAtPath<Texture2D>(wispTexPath);
                        if (loadedWispTex != null) wispTex = loadedWispTex;
                    }

                    string wispMatPath = $"{PaletteMatDir}/M_{charName}_WillOWisp.mat";
                    var wispMat = AssetDatabase.LoadAssetAtPath<Material>(wispMatPath);
                    if (wispMat == null) { wispMat = new Material(toonShader); AssetDatabase.CreateAsset(wispMat, wispMatPath); }
                    else { wispMat.shader = toonShader; }
                    wispMat.SetTexture("_BaseMap", wispTex);
                    wispMat.SetColor("_BaseColor", Color.white);
                    wispMat.SetColor("_ShadowTint", new Color(0.62f, 0.76f, 0.96f, 1f));
                    wispMat.SetFloat("_AmbientStrength", 0.62f);
                    wispMat.SetColor("_RimColor", new Color(0.86f, 1.0f, 0.98f, 0.85f));
                    wispMat.SetFloat("_RimPower", 1.85f);
                    wispMat.SetColor("_EmissionColor", new Color(0.16f, 0.36f, 0.44f, 1f));
                    wispMat.SetFloat("_OutlineWidth", 0f);
                    wispMat.SetFloat("_Visibility", 1f);
                    wispMat.SetFloat("_DitherFade", 1f);
                    wispMat.SetFloat("_EnableSphereDither", 0f);
                    if (wispMat.HasProperty("_StencilRef")) wispMat.SetFloat("_StencilRef", 0f);
                    // Profile 0.50 (Luminous White/Cyan Glow Silhouette): bright glowing ghost-flame rim!
                    if (wispMat.HasProperty("_InternalOutlineMask")) wispMat.SetFloat("_InternalOutlineMask", 0.50f);
                    if (wispMat.HasProperty("_Cull")) wispMat.SetFloat("_Cull", 0f);
                    EditorUtility.SetDirty(wispMat);

                    foreach (var wSpec in new[] { ("WillOWispL", -0.435f, 0.0f), ("WillOWispR", 0.435f, 3.14159f) })
                    {
                        string wName = wSpec.Item1;
                        if (!File.Exists(Path.GetFullPath($"{dir}/Part_{wName}.obj"))) continue;
                        Vector3 pW = ParsePivot(wName, pTorso + new Vector3(wSpec.Item2, 0.465f, 0.035f));
                        Transform wPivot = MakePivot($"{wName}Pivot", torsoPivot, pW - pTorso);
                        MountPart(wPivot, wName, wispMat, castShadows: false);
                        var wFloat = wPivot.gameObject.AddComponent<PixelFloatingFollowNode>();
                        wFloat.Configure(
                            posStiffness: 11.8f, posDamping: 0.54f, driftRadius: 0.095f,
                            rotFollowSpeed: 9.8f, maxTiltDeg: 14.0f,
                            hoverAmpY: 0.026f, hoverAmpXZ: 0.008f, speed: 2.25f,
                            phase: rigPhase * 1.9f + wSpec.Item3, floorRef: root.transform, floorY: 0.06f, radius: 0.045f);
                    }
                }

                Transform wingLPivot = null;
                Transform wingRPivot = null;
                if (File.Exists(Path.GetFullPath($"{dir}/Part_WingL.obj")))
                {
                    Vector3 pWingL = ParsePivot("WingL", pTorso + new Vector3(-0.35f, 0.34f, -0.22f));
                    wingLPivot = MakePivot("WingLPivot", torsoPivot, pWingL - pTorso);
                    MountPart(wingLPivot, "WingL", bodyMat, true);
                }
                if (File.Exists(Path.GetFullPath($"{dir}/Part_WingR.obj")))
                {
                    Vector3 pWingR = ParsePivot("WingR", pTorso + new Vector3(0.35f, 0.34f, -0.22f));
                    wingRPivot = MakePivot("WingRPivot", torsoPivot, pWingR - pTorso);
                    MountPart(wingRPivot, "WingR", bodyMat, true);
                }

                // Optional gentle pendulum waist ribbon/charm on TorsoPivot (e.g. Hazel's white waist ribbons + mint jelly charm)
                if (File.Exists(Path.GetFullPath($"{dir}/Part_WaistRibbon.obj")))
                {
                    Vector3 pWaistRib = ParsePivot("WaistRibbon", pTorso + new Vector3(-0.09f, 0.14f, 0.14f));
                    Transform waistRibPivot = MakePivot("WaistRibbonPivot", torsoPivot, pWaistRib - pTorso);
                    MountPart(waistRibPivot, "WaistRibbon", bodyMat, true);
                    Vector3 tipWaistRib = ParseSpringTip("WaistRibbon", new Vector3(0f, -0.10f, 0.01f));
                    var sbWaist = waistRibPivot.gameObject.AddComponent<PixelSpringBone>();
                    sbWaist.ConfigureSingleBone(waistRibPivot, tipWaistRib,
                        springStiffness: 0.48f, dampingRatio: 0.36f, gravity: 0.85f, maxConeDeg: 14f,
                        colliders: null, colliderTipRadius: 0.025f, breezeAmplitude: 0.28f, breezePhase: rigPhase * 1.9f,
                        floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f);
                }

                // Izayoi Back Weapon Mount (`BackWeaponSocket` black-gold katana scabbard + auto-hide sheathed hilt)
                // and Fixed Back Closed Wagasa Umbrella (`BackWagasaSocket`, static per user spec)!
                GameObject backSheathedHilt = null;
                if (charName == "Izayoi")
                {
                    var backSayaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Weapons/PF_Weapon_IzayoiBackSaya.prefab");
                    if (backSayaPrefab != null)
                    {
                        Transform backWeaponSocket = MakePivot("BackWeaponSocket", torsoPivot, new Vector3(0.04f, 0.215f, -0.172f));
                        backWeaponSocket.localRotation = Quaternion.Euler(0f, 0f, -64f);
                        var sayaInst = (GameObject)PrefabUtility.InstantiatePrefab(backSayaPrefab, backWeaponSocket);
                        sayaInst.name = "Prop_BackWeapon_IzayoiSaya";
                        sayaInst.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                        sayaInst.transform.localScale = Vector3.one;
                        var hiltTr = sayaInst.transform.Find("Part_IzayoiBackSaya_Hilt");
                        if (hiltTr != null) backSheathedHilt = hiltTr.gameObject;
                    }
                    var backWagasaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Weapons/PF_Weapon_IzayoiBackWagasa.prefab");
                    if (backWagasaPrefab != null)
                    {
                        Transform backWagasaSocket = MakePivot("BackWagasaSocket", torsoPivot, new Vector3(0.03f, 0.115f, -0.195f));
                        backWagasaSocket.localRotation = Quaternion.Euler(0f, 0f, -74f);
                        var wagasaInst = (GameObject)PrefabUtility.InstantiatePrefab(backWagasaPrefab, backWagasaSocket);
                        wagasaInst.name = "Prop_BackFixed_IzayoiWagasa";
                        wagasaInst.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                        wagasaInst.transform.localScale = Vector3.one;
                    }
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
                if (wingLPivot != null || wingRPivot != null) rig.ConfigureWings(wingLPivot, wingRPivot);
                if (backSheathedHilt != null) rig.ConfigureBackSheathedHilt(backSheathedHilt);
                WeaponDefinition primaryWeaponDef = rightWeaponDef ?? leftWeaponDef;
                if (primaryWeaponDef != null)
                {
                    rig.ConfigureWeaponProfile(
                        rightWeaponDef != null ? rightWeaponDef.weaponId : "",
                        leftWeaponDef != null ? leftWeaponDef.weaponId : "",
                        primaryWeaponDef.slashTintColor,
                        primaryWeaponDef.sfxTag,
                        primaryWeaponDef.showDuringVictory);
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
