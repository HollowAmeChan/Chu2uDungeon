using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chu2uDungeon.Editor
{
    public static class Chu2uScenePropsBuilder
    {
        private const string PaletteDir = "Assets/_Project/Art/Palettes/F0_F1";
        private const string TextureDir = "Assets/_Project/Art/Textures/Biomes/F0_F1";
        private const string PropDir = "Assets/_Project/Prefabs/DungeonProps";
        internal const string F0F1PropDir = "Assets/_Project/Prefabs/Props/F0_F1";
        internal const string ViridisPropDir = "Assets/_Project/Prefabs/Props/F2_Viridis";
        internal const string ViridisPaletteDir = "Assets/_Project/Art/Palettes/F2_Viridis";
        private const string ViridisTextureDir = "Assets/_Project/Art/Textures/Biomes/F2_Viridis";
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        private static readonly string[] FloorMaterials =
        {
            "M_Env_F0_BedroomFloor", "M_Env_F0_BedroomWall",
            "M_Env_F1_OfficeTerrazzo", "M_Env_F1_OfficeCarpet", "M_Env_F1_OfficeWall"
        };

        private static readonly string[] FloorTextures =
        {
            "Tex_F0_BedroomWoodFloor.png", "Tex_F0_BedroomWall.png",
            "Tex_F1_OfficeTerrazzoSML.png", "Tex_F1_OfficeCarpet.png", "Tex_F1_OfficeWall.png"
        };

        private static readonly Color[] FloorColors =
        {
            Color.white, Color.white, Color.white, Color.white, Color.white
        };

        private static readonly string[] DecalMaterials =
        {
            "M_Decal_F0_BedroomRug", "M_Decal_F0_SunbeamFloor", "M_Decal_F1_RecessedTileInset",
            "M_Decal_F1_FloorDirtWear", "M_Decal_F1_ScatteredPapers", "M_Decal_Shared_WindowCurtain",
            "M_Decal_F0_WallPosters", "M_Decal_F1_WallNoticeBoard", "M_Decal_ContactShadow"
        };

        private static readonly string[] DecalTextures =
        {
            "Decal_F0_BedroomRug.png", "Decal_F0_SunbeamFloor.png", "Decal_F1_RecessedTileInset.png",
            "Decal_F1_FloorDirtWear.png", "Decal_F1_ScatteredPapers.png", "Decal_Shared_WindowCurtain.png",
            "Decal_F0_WallPosters.png", "Decal_F1_WallNoticeBoard.png", "Decal_Prop_ContactShadow.png"
        };

        private static readonly Color[] DecalColors =
        {
            new Color(0.40f, 0.65f, 0.52f, 1f), new Color(1f, 0.73f, 0.40f, 0.42f),
            new Color(0.72f, 0.69f, 0.54f, 0.92f), new Color(0.31f, 0.35f, 0.39f, 0.43f),
            new Color(0.91f, 0.86f, 0.72f, 1f), Color.white,
            new Color(0.85f, 0.66f, 0.49f, 1f), new Color(0.81f, 0.88f, 0.77f, 1f), new Color(0.14f, 0.18f, 0.28f, 0.16f)
        };

        private static readonly string[] DecalPrefabNames =
        {
            "PF_Decal_BedroomRug", "PF_Decal_SunbeamFloor", "PF_Decal_RecessedInset",
            "PF_Decal_FloorDirtWear", "PF_Decal_ScatteredPapers", "PF_Decal_WindowCurtain",
            "PF_Decal_WallPosters", "PF_Decal_WallNoticeBoard", "PF_Decal_ContactShadow"
        };

        private static readonly string[] PropNames =
        {
            "PF_Prop_BedroomBed", "PF_Prop_StreamerDesk", "PF_Prop_RetroTV",
            "PF_Prop_StandingLamp", "PF_Prop_ParcelBoxes", "PF_Prop_FlowerPotSmall",
            "PF_Prop_OfficePillar", "PF_Prop_OfficePartition", "PF_Prop_OfficeDesk",
            "PF_Prop_OfficePrinter", "PF_Prop_TrashBin", "PF_Prop_PlanterLarge"
        };

        [MenuItem("Chu2uDungeon/Visual/Build F0 F1 Scene Props")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(PaletteDir);
            Directory.CreateDirectory(PropDir);
            Directory.CreateDirectory(F0F1PropDir);
            Directory.CreateDirectory(ViridisPropDir);
            Directory.CreateDirectory(ViridisPaletteDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Materials.Clear();
            Shader toon = Shader.Find("Chu2u/PixelToonLit");
            Shader wall = Shader.Find("Chu2u/PixelToonWallLit") ?? toon;
            Shader transparent = Shader.Find("Chu2u/PixelDecalTransparent");
            if (toon == null || wall == null || transparent == null)
                throw new System.Exception("Required Chu2u scene shaders are missing. Refusing to build magenta fallback materials.");

            for (int i = 0; i < FloorMaterials.Length; i++)
                Materials[FloorMaterials[i]] = MakeMaterial(FloorMaterials[i], FloorTextures[i], i == 1 || i == 4 ? wall : toon, FloorColors[i], false);
            for (int i = 0; i < DecalMaterials.Length; i++)
                Materials[DecalMaterials[i]] = MakeMaterial(DecalMaterials[i], DecalTextures[i], transparent, DecalColors[i], true);
            Materials["M_Env_UnexploredFloor"] = TextureMaterial("M_Env_UnexploredFloor", "Tex_Env_UnexploredFloor.png", toon, new Color(0.20f, 0.25f, 0.36f));
            Materials["M_Env_UnexploredFloor"].SetColor("_EmissionColor", new Color(0.07f, 0.10f, 0.16f, 1f));
            Materials["M_Env_UnexploredWall"] = TextureMaterial("M_Env_UnexploredWall", "Tex_Env_UnexploredWall.png", wall, new Color(0.18f, 0.22f, 0.32f));
            Materials["M_Env_UnexploredWall"].SetColor("_EmissionColor", new Color(0.05f, 0.08f, 0.14f, 1f));

            Material wood = CoreMaterial("M_Env_FloorWarm", new Color(0.50f, 0.30f, 0.17f));
            Material linen = MakeMaterial("M_Prop_LinenFallback", "", toon, new Color(0.88f, 0.80f, 0.69f), false);
            Material cream = CoreMaterial("M_Chu2u_HairWhite", new Color(0.93f, 0.90f, 0.79f));
            Material lime = CoreMaterial("M_Chu2u_LimeAccent", new Color(0.73f, 0.85f, 0.40f));
            Material screen = CoreMaterial("M_CosmicCat_Blue", new Color(0.33f, 0.74f, 0.88f));
            Material dark = CoreMaterial("M_Chu2u_TechBlack", new Color(0.12f, 0.15f, 0.18f));
            Material terracotta = CoreMaterial("M_Prop_ChestWood", new Color(0.63f, 0.34f, 0.20f));
            Material leaf = MakeMaterial("M_Prop_FoliageFallback", "", toon, new Color(0.33f, 0.55f, 0.30f), false);
            Material woodV2 = TextureMaterial("M_Prop_WoodFurniture_V2", "Tex_Prop_WoodFurniture.png", toon, new Color(0.50f, 0.30f, 0.17f));
            Material duvetV2 = TextureMaterial("M_Prop_BedDuvet_V2", "Tex_Prop_BedDuvet.png", toon, new Color(0.55f, 0.72f, 0.42f));
            Material streamerScreenV2 = TextureMaterial("M_Prop_StreamerScreen_V2", "Tex_Prop_StreamerScreen.png", toon, new Color(0.25f, 0.78f, 0.90f));
            streamerScreenV2.SetColor("_EmissionColor", new Color(0.16f, 0.22f, 0.28f, 1f));
            Material tvScreenV2 = TextureMaterial("M_Prop_RetroTVScreen_V2", "Tex_Prop_RetroTVScreen.png", toon, new Color(0.94f, 0.62f, 0.30f));
            tvScreenV2.SetColor("_EmissionColor", new Color(0.18f, 0.16f, 0.24f, 1f));
            Material parcelV2 = TextureMaterial("M_Prop_ParcelCardboard_V2", "Tex_Prop_ParcelCardboard.png", toon, new Color(0.64f, 0.43f, 0.25f));
            Material pillarV2 = TextureMaterial("M_Prop_OfficePillar_V2", "Tex_Prop_OfficePillar.png", toon, new Color(0.78f, 0.81f, 0.79f));
            Material partitionV2 = TextureMaterial("M_Prop_OfficePartition_V2", "Tex_Prop_OfficePartition.png", toon, new Color(0.68f, 0.50f, 0.34f));
            Material officeScreenV2 = TextureMaterial("M_Prop_OfficeScreen_V2", "Tex_Prop_OfficeScreen.png", toon, new Color(0.28f, 0.76f, 0.86f));
            officeScreenV2.SetColor("_EmissionColor", new Color(0.14f, 0.22f, 0.30f, 1f));
            Material printerV2 = TextureMaterial("M_Prop_OfficePrinter_V2", "Tex_Prop_OfficePrinter.png", toon, new Color(0.78f, 0.80f, 0.78f));
            Material foliage = TextureMaterial("M_Prop_FoliageLeaves_V2", "Tex_Prop_FoliageLeaves.png", Shader.Find("Chu2u/PixelCutoutLit"), Color.white);
            for (int i = 0; i < PropNames.Length; i++)
                BuildProp(i, new[] { wood, linen, cream, lime, screen, dark, terracotta, leaf, woodV2, duvetV2, streamerScreenV2, tvScreenV2, parcelV2, pillarV2, partitionV2, officeScreenV2, printerV2, foliage });

            for (int i = 0; i < DecalMaterials.Length; i++)
                BuildDecal(DecalPrefabNames[i], Materials[DecalMaterials[i]], i);
            Materials["M_Decal_ContactShadow"].SetFloat("_Visibility", 1f);
            BuildF0F1Additions(toon, transparent, dark, cream);
            BuildViridisKit(toon, wall, transparent, dark, wood);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void BuildF0F1Additions(Shader toon, Shader decal, Material dark, Material cream)
        {
            Material vending = BuildBiomeMaterial(false, "M_Prop_VendingMachine_V2", "Tex_Prop_VendingMachine", toon,
                emission: new Color(0.12f, 0.14f, 0.16f));
            Material bookshelf = BuildBiomeMaterial(false, "M_Prop_Bookshelf_V2", "Tex_Prop_Bookshelf", toon);
            Material sofa = BuildBiomeMaterial(false, "M_Prop_SofaLounge_V2", "Tex_Prop_SofaLounge", toon);
            Material cooler = BuildBiomeMaterial(false, "M_Prop_WaterCooler_V2", "Tex_Prop_WaterCooler", toon);
            Material bottle = MakeMaterial("M_Prop_WaterCoolerBottle", "", toon, new Color(0.50f, 0.78f, 0.88f), false);

            BuildDressing(F0F1PropDir, "PF_Prop_VendingMachine", root =>
            {
                AddPart(root, "Cabinet", PrimitiveType.Cube, new Vector3(0f, .87f, 0f), new Vector3(.96f, 1.74f, .58f), dark);
                AddPart(root, "LitFront", PrimitiveType.Quad, new Vector3(0f, .87f, -.291f), new Vector3(.94f, 1.72f, 1f), vending);
            }, new Vector2(1.15f, .77f));
            BuildDressing(F0F1PropDir, "PF_Prop_Bookshelf", root =>
            {
                AddPart(root, "Bookcase", PrimitiveType.Cube, new Vector3(0f, .76f, 0f), new Vector3(1.12f, 1.52f, .36f), bookshelf);
                AddPart(root, "Books", PrimitiveType.Quad, new Vector3(0f, .76f, -.181f), new Vector3(1.10f, 1.50f, 1f), bookshelf);
            }, new Vector2(1.27f, .57f));
            BuildDressing(F0F1PropDir, "PF_Prop_SofaLounge", root =>
            {
                AddPart(root, "Base", PrimitiveType.Cube, new Vector3(0f, .14f, 0f), new Vector3(1.36f, .28f, .66f), dark);
                AddPart(root, "Backrest", PrimitiveType.Cube, new Vector3(0f, .51f, .23f), new Vector3(1.11f, .50f, .20f), sofa);
                AddPart(root, "UpholsteryFront", PrimitiveType.Quad, new Vector3(0f, .18f, -.331f), new Vector3(1.34f, .24f, 1f), sofa);
                foreach (float sign in new[] { -1f, 1f })
                {
                    AddPart(root, sign < 0f ? "LeftCushion" : "RightCushion", PrimitiveType.Cube,
                        new Vector3(sign * .267f, .35f, -.064f), new Vector3(.52f, .16f, .52f), sofa);
                    AddPart(root, sign < 0f ? "LeftArm" : "RightArm", PrimitiveType.Cube,
                        new Vector3(sign * .601f, .40f, 0f), new Vector3(.158f, .42f, .65f), sofa);
                }
            }, new Vector2(1.48f, .82f));
            BuildDressing(F0F1PropDir, "PF_Prop_WaterCooler", root =>
            {
                AddPart(root, "Dispenser", PrimitiveType.Cube, new Vector3(0f, .415f, 0f), new Vector3(.42f, .83f, .42f), cream);
                AddPart(root, "Controls", PrimitiveType.Quad, new Vector3(0f, .42f, -.211f), new Vector3(.405f, .81f, 1f), cooler);
                AddPart(root, "WaterBottle", PrimitiveType.Cylinder, new Vector3(0f, 1.013f, 0f), new Vector3(.32f, .181f, .32f), bottle);
                AddPart(root, "BottleCap", PrimitiveType.Cylinder, new Vector3(0f, 1.209f, 0f), new Vector3(.16f, .031f, .16f), cream);
            }, new Vector2(.68f, .65f));
            BuildBiomeDecal(false, "ClutterMat", "M_Decal_F0_ClutterMat_V2", "Decal_F0_ClutterMat", decal, new Vector2(1.05f, 1.05f), .015f);
            BuildBiomeDecal(false, "CautionTape", "M_Decal_F1_CautionTape_V2", "Decal_F1_CautionTape", decal, new Vector2(1.42f, 1.42f), .016f);
        }

        private static void BuildViridisKit(Shader toon, Shader wall, Shader decal, Material dark, Material wood)
        {
            var twilight = new Color(.02f, .05f, .05f);
            BuildBiomeMaterial(true, "M_Env_F2A_GardenSoil", "Tex_F2A_GardenSoilMoss", toon, repeat: true);
            BuildBiomeMaterial(true, "M_Env_F2A_SteppingStones", "Tex_F2A_SteppingStones", toon, repeat: true);
            BuildBiomeMaterial(true, "M_Env_F2A_ConservatoryWall", "Tex_F2A_ConservatoryWall", wall, repeat: true, sphereDither: true);
            BuildBiomeMaterial(true, "M_Env_F2B_LabEpoxy", "Tex_F2B_LabEpoxyFloor", toon, repeat: true);
            BuildBiomeMaterial(true, "M_Env_F2B_LabTileAccent", "Tex_F2B_LabTileAccent", toon, repeat: true);
            BuildBiomeMaterial(true, "M_Env_F2B_LabWall", "Tex_F2B_LabWall", wall, repeat: true, sphereDither: true);
            Material f2UnexpFloor = BuildBiomeMaterial(true, "M_Env_F2_UnexploredFloor", "Tex_F2_UnexploredFloor", toon, repeat: true, emission: twilight);
            Material f2UnexpWall = BuildBiomeMaterial(true, "M_Env_F2_UnexploredWall", "Tex_F2_UnexploredWall", wall, repeat: true, sphereDither: true, emission: twilight);
            f2UnexpFloor.SetColor("_BaseColor", new Color(.44f, .54f, .54f, 1f));
            f2UnexpWall.SetColor("_BaseColor", new Color(.44f, .54f, .54f, 1f));
            EditorUtility.SetDirty(f2UnexpFloor);
            EditorUtility.SetDirty(f2UnexpWall);

            Material basket = BuildBiomeMaterial(true, "M_Prop_FlowerBasket_V2", "Tex_Prop_FlowerBasket", toon);
            Material bush = BuildBiomeMaterial(true, "M_Prop_GardenBush_V2", "Tex_Prop_GardenBush", Shader.Find("Chu2u/PixelCutoutLit"), hasAlpha: true);
            bush.SetFloat("_AlphaCutoff", .45f);
            Material gardenBench = BuildBiomeMaterial(true, "M_Prop_GardenBench_V2", "Tex_Prop_GardenBench", toon);
            Material labBench = BuildBiomeMaterial(true, "M_Prop_LabBench_V2", "Tex_Prop_LabBench", toon);
            Material tank = BuildBiomeMaterial(true, "M_Prop_BioTank_V2", "Tex_Prop_BioTank", toon,
                emission: new Color(.10f, .34f, .18f));

            BuildDressing(ViridisPropDir, "PF_Prop_FlowerBasket", root =>
            {
                AddPart(root, "Basket", PrimitiveType.Cylinder, new Vector3(0f, .18f, 0f), new Vector3(.62f, .18f, .53f), basket);
                AddPart(root, "Flowers", PrimitiveType.Quad, new Vector3(0f, .34f, -.267f), new Vector3(.57f, .62f, 1f), basket);
            }, new Vector2(.82f, .77f));
            BuildDressing(ViridisPropDir, "PF_Prop_GardenBush", root =>
            {
                for (int i = 0; i < 3; i++)
                {
                    var leaf = AddPart(root, $"Foliage_{i}", PrimitiveType.Quad, new Vector3(0f, .44f, 0f), new Vector3(1.06f, .88f, 1f), bush);
                    leaf.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
                }
            }, new Vector2(1.08f, .97f));
            BuildWorkbench("GardenBench", gardenBench, wood, 1.12f, .74f, .49f);
            BuildWorkbench("LabBench", labBench, dark, 1.22f, .84f, .61f);
            BuildDressing(ViridisPropDir, "PF_Prop_BioTank", root =>
            {
                AddPart(root, "BaseCap", PrimitiveType.Cylinder, new Vector3(0f, .10f, 0f), new Vector3(.70f, .10f, .70f), dark);
                AddPart(root, "LitCultureGlass", PrimitiveType.Cylinder, new Vector3(0f, .76f, 0f), new Vector3(.60f, .56f, .60f), tank);
                AddPart(root, "TopCap", PrimitiveType.Cylinder, new Vector3(0f, 1.38f, 0f), new Vector3(.70f, .08f, .70f), dark);
            }, new Vector2(.91f, .91f));

            BuildBiomeDecal(true, "F2A_MossCreep", "M_Decal_F2A_MossCreep_V2", "Decal_F2A_MossCreep", decal, new Vector2(1.27f, .75f), .013f);
            BuildBiomeDecal(true, "F2A_VineHang", "M_Decal_F2A_VineHang_V2", "Decal_F2A_VineHang", decal, new Vector2(.83f, 1.19f), 0f, onWall: true);
            BuildBiomeDecal(true, "F2B_LabWhiteboard", "M_Decal_F2B_LabWhiteboard_V2", "Decal_F2B_LabWhiteboard", decal, new Vector2(1.36f, .78f), 0f, onWall: true);
            BuildBiomeDecal(true, "F2B_LabSpill", "M_Decal_F2B_LabSpill_V2", "Decal_F2B_LabSpill", decal, new Vector2(1.08f, .94f), .014f);

            void BuildWorkbench(string name, Material top, Material legs, float width, float height, float depth)
            {
                BuildDressing(ViridisPropDir, $"PF_Prop_{name}", root =>
                {
                    AddPart(root, "Countertop", PrimitiveType.Cube, new Vector3(0f, height - .07f, 0f), new Vector3(width, .14f, depth), top);
                    AddPart(root, "FrontPanel", PrimitiveType.Quad, new Vector3(0f, height - .24f, -depth * .5f - .001f), new Vector3(width - .04f, .32f, 1f), top);
                    foreach (float side in new[] { -1f, 1f })
                        AddPart(root, side < 0f ? "LeftSupport" : "RightSupport", PrimitiveType.Cube,
                            new Vector3(side * (width * .5f - .12f), (height - .14f) * .5f, 0f),
                            new Vector3(.15f, height - .14f, depth - .06f), legs);
                }, new Vector2(width + .14f, depth + .16f));
            }
        }

        private static Material BuildBiomeMaterial(bool viridis, string name, string texture, Shader shader,
            bool repeat = false, bool hasAlpha = false, bool sphereDither = false, Color? emission = null)
        {
            if (shader == null) throw new System.InvalidOperationException($"Missing shader for {name}.");
            string textureDir = viridis ? ViridisTextureDir : TextureDir;
            Texture2D map = Chu2uCoreAssetsBuilder.ImportPixelTexture($"{textureDir}/{texture}.png",
                repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, hasAlpha);
            string path = $"{(viridis ? ViridisPaletteDir : PaletteDir)}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", map);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_OutlineWidth")) material.SetFloat("_OutlineWidth", 0f);
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", emission ?? Color.black);
            if (material.HasProperty("_EnableSphereDither")) material.SetFloat("_EnableSphereDither", sphereDither ? 1f : 0f);
            EditorUtility.SetDirty(material);
            Materials[name] = material;
            return material;
        }

        private static void BuildBiomeDecal(bool viridis, string name, string materialName, string texture,
            Shader shader, Vector2 size, float elevation, bool onWall = false)
        {
            Material material = BuildBiomeMaterial(viridis, materialName, texture, shader, hasAlpha: true, sphereDither: onWall);
            BuildDressing(viridis ? ViridisPropDir : F0F1PropDir, $"PF_Decal_{name}", root =>
            {
                var surface = AddPart(root, "DecalSurface", PrimitiveType.Quad, new Vector3(0f, elevation, 0f),
                    new Vector3(size.x, size.y, 1f), material);
                surface.transform.localRotation = onWall ? Quaternion.identity : Quaternion.Euler(90f, 0f, 0f);
            });
        }

        private static void BuildDressing(string directory, string name, System.Action<Transform> build, Vector2? shadowSize = null)
        {
            var root = new GameObject(name);
            try
            {
                var visuals = new GameObject("Visuals").transform;
                visuals.SetParent(root.transform, false);
                build(visuals);
                if (shadowSize.HasValue)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/PF_Decal_ContactShadow.prefab");
                    var shadow = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visuals);
                    Vector2 size = shadowSize.Value / 1.08f;
                    shadow.transform.localScale = new Vector3(size.x, 1f, size.y);
                }
                if (PrefabUtility.SaveAsPrefabAsset(root, $"{directory}/{name}.prefab") == null)
                    throw new System.InvalidOperationException($"Failed to save dressing prefab: {name}");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject AddPart(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        public static Dictionary<string, Material> GetMaterials()
        {
            if (Materials.Count == 0) BuildAll();
            return Materials;
        }

        private static Material CoreMaterial(string name, Color fallback)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Art/Palettes/{name}.mat");
            if (material != null) return material;
            Shader shader = Shader.Find("Chu2u/PixelToonLit");
            return MakeMaterial(name + "_SceneFallback", "", shader, fallback, false);
        }

        private static Material TextureMaterial(string name, string textureName, Shader shader, Color fallback)
        {
            Material material = MakeMaterial(name, textureName, shader, fallback, false);
            string texturePath = $"{TextureDir}/{textureName}";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath) != null)
                material.SetColor("_BaseColor", Color.white);
            return material;
        }

        private static Material MakeMaterial(string name, string textureName, Shader shader, Color color, bool transparent)
        {
            string path = $"{PaletteDir}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                if (shader == null) throw new System.Exception($"Required shader missing for material {name}.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (shader != null) material.shader = shader;

            material.SetColor("_BaseColor", color);
            if (shader != null && shader.name == "Chu2u/PixelDecalTransparent")
                material.SetFloat("_EnableSphereDither", name.Contains("WindowCurtain") || name.Contains("WallPosters") || name.Contains("WallNoticeBoard") ? 1f : 0f);
            string texturePath = $"{TextureDir}/{textureName}";
            TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = transparent ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.alphaIsTransparency = transparent;
                importer.SaveAndReimport();
            }
            Texture2D texture = string.IsNullOrEmpty(textureName) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one);
            if (transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildProp(int index, Material[] m)
        {
            var root = new GameObject(PropNames[index]);
            var visuals = new GameObject("Visuals").transform;
            visuals.SetParent(root.transform, false);
            void Part(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Vector3 rotation = default)
            {
                GameObject go = GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetParent(visuals, false);
                go.transform.localPosition = position;
                go.transform.localScale = scale;
                go.transform.localEulerAngles = rotation;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.GetComponent<Renderer>().sharedMaterial = material;
            }
            void ContactShadow(Vector2 size)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "ContactShadow";
                go.transform.SetParent(visuals, false);
                go.transform.localPosition = new Vector3(0f, 0.004f, 0f);
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.GetComponent<Renderer>().sharedMaterial = Materials["M_Decal_ContactShadow"];
            }
            switch (index)
            {
                case 0:
                    Part("WoodBedFrame", PrimitiveType.Cube, new Vector3(0, .18f, 0), new Vector3(.92f, .34f, 1.72f), m[8]);
                    Part("Headboard", PrimitiveType.Cube, new Vector3(0, .56f, .77f), new Vector3(.96f, .48f, .12f), m[8]);
                    Part("HeadboardPostL", PrimitiveType.Cube, new Vector3(-.43f, .58f, .78f), new Vector3(.10f, .58f, .13f), m[8]);
                    Part("HeadboardPostR", PrimitiveType.Cube, new Vector3(.43f, .58f, .78f), new Vector3(.10f, .58f, .13f), m[8]);
                    Part("SoftMattress", PrimitiveType.Cube, new Vector3(0, .40f, 0), new Vector3(.84f, .14f, 1.58f), m[2]);
                    Part("LimeDuvet", PrimitiveType.Cube, new Vector3(0, .51f, -.27f), new Vector3(.85f, .09f, .94f), m[9]);
                    Part("Pillow", PrimitiveType.Cube, new Vector3(0, .53f, .58f), new Vector3(.52f, .13f, .32f), m[1]);
                    ContactShadow(new Vector2(1.2f, 1.9f));
                    break;
                case 1:
                    Part("WarmWoodDesk", PrimitiveType.Cube, new Vector3(0, .66f, 0), new Vector3(1.5f, .12f, .62f), m[8]);
                    for (int x = -1; x <= 1; x += 2)
                    {
                        for (int z = -1; z <= 1; z += 2)
                            Part($"DeskLeg{x}_{z}", PrimitiveType.Cube,
                                new Vector3(x * .60f, .34f, z * .23f), new Vector3(.08f, .68f, .08f), m[8]);
                        Part($"Monitor{x}", PrimitiveType.Cube, new Vector3(x * .34f, .93f, .13f), new Vector3(.52f, .42f, .08f), m[5]);
                        Part($"Screen{x}", PrimitiveType.Cube, new Vector3(x * .34f, .93f, .078f), new Vector3(.43f, .31f, .018f), m[10]);
                    }
                    Part("Keyboard", PrimitiveType.Cube, new Vector3(0, .75f, -.19f), new Vector3(.49f, .035f, .15f), m[5]);
                    Part("MicArm", PrimitiveType.Cylinder, new Vector3(.49f, .92f, -.12f), new Vector3(.035f, .30f, .035f), m[7], new Vector3(0, 0, 35));
                    Part("GamingChair", PrimitiveType.Cube, new Vector3(0, .42f, -.76f), new Vector3(.54f, .72f, .20f), m[6]);
                    Part("ChairBack", PrimitiveType.Cube, new Vector3(0, .92f, -.86f), new Vector3(.52f, .55f, .12f), m[5]);
                    ContactShadow(new Vector2(1.9f, 1.9f));
                    break;
                case 2:
                    Part("LowTVConsole", PrimitiveType.Cube, new Vector3(0, .28f, 0), new Vector3(1.10f, .45f, .48f), m[8]);
                    Part("Television", PrimitiveType.Cube, new Vector3(0, .83f, .07f), new Vector3(.84f, .54f, .12f), m[5]);
                    Part("WarmTVScreen", PrimitiveType.Cube, new Vector3(0, .84f, .002f), new Vector3(.72f, .41f, .014f), m[11]);
                    ContactShadow(new Vector2(1.35f, .75f));
                    break;
                case 3:
                    Part("LampBase", PrimitiveType.Cylinder, new Vector3(0, .055f, 0), new Vector3(.30f, .05f, .30f), m[5]);
                    Part("SlimLampPole", PrimitiveType.Cylinder, new Vector3(0, .72f, 0), new Vector3(.045f, .67f, .045f), m[5]);
                    Part("WarmShade", PrimitiveType.Cylinder, new Vector3(0, 1.43f, 0), new Vector3(.30f, .27f, .30f), m[2]);
                    Part("LimePull", PrimitiveType.Sphere, new Vector3(.23f, 1.19f, 0), Vector3.one * .06f, m[3]);
                    ContactShadow(new Vector2(.55f, .55f));
                    break;
                case 4:
                    for (int i = 0; i < 3; i++)
                    {
                        float boxX = (i - 1) * .34f;
                        float boxY = .27f + (i == 1 ? .34f : 0f);
                        float boxZ = (i % 2) * .18f;
                        Part($"ParcelBox{i}", PrimitiveType.Cube,
                            new Vector3(boxX, boxY, boxZ),
                            new Vector3(.52f, .50f, .46f), m[12], new Vector3(0f, i * 7f, 0f));
                        Part($"PackingTape{i}", PrimitiveType.Cube, new Vector3(boxX, boxY + .252f, boxZ), new Vector3(.08f, .012f, .46f), m[1]);
                        Part($"BarcodeLabel{i}", PrimitiveType.Cube, new Vector3(boxX + .18f, boxY, boxZ - .235f), new Vector3(.12f, .13f, .008f), m[2]);
                        for (int line = 0; line < 3; line++)
                            Part($"Barcode{i}_{line}", PrimitiveType.Cube, new Vector3(boxX + .15f + line * .025f, boxY, boxZ - .241f), new Vector3(.008f, .09f, .004f), m[5]);
                    }
                    ContactShadow(new Vector2(1.55f, 1.05f));
                    break;
                case 5:
                case 11:
                    float scale = index == 5 ? .44f : 1f;
                    Part("TerracottaPot", PrimitiveType.Cylinder, new Vector3(0, .20f * scale, 0), new Vector3(.55f * scale, .20f * scale, .55f * scale), m[6]);
                    Part("PotRim", PrimitiveType.Cylinder, new Vector3(0, .34f * scale, 0), new Vector3(.63f * scale, .06f * scale, .63f * scale), m[6]);
                    for (int i = 0; i < 3; i++)
                        Part($"LeafCard{i}", PrimitiveType.Quad, new Vector3(Mathf.Cos(i * 2.094f) * .12f * scale, .67f * scale, Mathf.Sin(i * 2.094f) * .12f * scale), new Vector3(.38f * scale, .62f * scale, 1f), m[17], new Vector3(0f, i * 60f, (i % 2 == 0 ? -1 : 1) * 8f));
                    ContactShadow(new Vector2(.8f * scale, .8f * scale));
                    break;
                case 6:
                    Part("PillarFoot", PrimitiveType.Cube, new Vector3(0, .12f, 0), new Vector3(.9f, .24f, .9f), m[5]);
                    Part("Column", PrimitiveType.Cube, new Vector3(0, 1.0f, 0), new Vector3(.62f, 1.58f, .62f), m[13]);
                    Part("PillarSeam", PrimitiveType.Cube, new Vector3(.315f, 1.0f, 0), new Vector3(.01f, 1.5f, .62f), m[5]);
                    Part("LimeHeaderBand", PrimitiveType.Cube, new Vector3(0, 1.78f, 0), new Vector3(.78f, .08f, .78f), m[3]);
                    ContactShadow(new Vector2(1.05f, 1.05f));
                    break;
                case 7:
                    Part("PartitionBase", PrimitiveType.Cube, new Vector3(0, .56f, 0), new Vector3(1.68f, 1.1f, .12f), m[6]);
                    Part("FrostedFabricPanel", PrimitiveType.Cube, new Vector3(0, 1.07f, 0), new Vector3(1.55f, .85f, .10f), m[14]);
                    for (int x = -3; x <= 3; x++) Part($"WoodSlat{x}", PrimitiveType.Cube, new Vector3(x * .22f, 1.07f, -.061f), new Vector3(.035f, .85f, .025f), m[8]);
                    Part("PartitionCap", PrimitiveType.Cube, new Vector3(0, 1.53f, 0), new Vector3(1.72f, .09f, .15f), m[3]);
                    ContactShadow(new Vector2(1.9f, .35f));
                    break;
                case 8:
                    Part("OfficeTable", PrimitiveType.Cube, new Vector3(0, .65f, 0), new Vector3(1.4f, .12f, .7f), m[8]);
                    for (int x = -1; x <= 1; x += 2)
                    {
                        for (int z = -1; z <= 1; z += 2)
                            Part($"OfficeDeskLeg{x}_{z}", PrimitiveType.Cube,
                                new Vector3(x * .58f, .34f, z * .25f), new Vector3(.08f, .68f, .08f), m[5]);
                    }
                    Part("OfficeMonitor", PrimitiveType.Cube, new Vector3(0, .94f, .2f), new Vector3(.54f, .45f, .10f), m[5]);
                    Part("OfficeScreen", PrimitiveType.Cube, new Vector3(0, .94f, .14f), new Vector3(.43f, .32f, .02f), m[15]);
                    Part("Keyboard", PrimitiveType.Cube, new Vector3(0, .74f, -.17f), new Vector3(.47f, .035f, .16f), m[5]);
                    Part("FileRack", PrimitiveType.Cube, new Vector3(.50f, .80f, .16f), new Vector3(.25f, .24f, .27f), m[6]);
                    Part("DeskSideDrawer", PrimitiveType.Cube, new Vector3(-.48f, .48f, 0f), new Vector3(.34f, .30f, .50f), m[8]);
                    ContactShadow(new Vector2(1.65f, .95f));
                    break;
                case 9:
                    Part("CopierBody", PrimitiveType.Cube, new Vector3(0, .55f, 0), new Vector3(.95f, 1.02f, .72f), m[16]);
                    Part("ScannerLid", PrimitiveType.Cube, new Vector3(0, 1.10f, .03f), new Vector3(.98f, .12f, .76f), m[1]);
                    Part("PaperTray", PrimitiveType.Cube, new Vector3(0, .28f, -.43f), new Vector3(.63f, .12f, .22f), m[2]);
                    Part("ControlPanel", PrimitiveType.Cube, new Vector3(.33f, .88f, -.38f), new Vector3(.18f, .25f, .035f), m[16]);
                    Part("SidePaperTray", PrimitiveType.Cube, new Vector3(.55f, .50f, .05f), new Vector3(.18f, .50f, .54f), m[16]);
                    ContactShadow(new Vector2(1.2f, 1.0f));
                    break;
                case 10:
                    Part("BinBody", PrimitiveType.Cylinder, new Vector3(0, .35f, 0), new Vector3(.44f, .35f, .44f), m[5]);
                    Part("LinerRim", PrimitiveType.Cylinder, new Vector3(0, .71f, 0), new Vector3(.49f, .07f, .49f), m[2]);
                    Part("WastePaper", PrimitiveType.Sphere, new Vector3(.04f, .77f, 0), new Vector3(.22f, .10f, .20f), m[1]);
                    ContactShadow(new Vector2(.65f, .65f));
                    break;
            }
            SavePrefab(root, PropNames[index]);
        }

        private static void BuildDecal(string name, Material material, int index)
        {
            GameObject root = new GameObject(name);
            var visuals = new GameObject("Visuals").transform;
            visuals.SetParent(root.transform, false);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "DecalSurface";
            quad.transform.SetParent(visuals, false);
            quad.transform.localPosition = new Vector3(0, index == 8 ? .004f : index == 3 ? .011f : index == 4 ? .016f : index < 5 ? .006f : 0, 0);
            // Unity PrimitiveType.Quad already faces -Z (normal = (0,0,-1)) with v=0 at bottom,
            // matching our canonical inward-facing wall sockets directly at rotation Y = 0!
            quad.transform.localRotation = Quaternion.Euler(index < 5 || index == 8 ? 90f : 0f, 0f, 0f);
            quad.transform.localScale = index == 8 ? new Vector3(1.08f, 1.08f, 1) : index == 0 ? new Vector3(1.55f, 1.20f, 1) :
                index == 1 ? new Vector3(1.7f, 1.5f, 1) :
                index == 5 ? new Vector3(1.1f, 1.55f, 1) : new Vector3(.95f, .75f, 1);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.GetComponent<Renderer>().sharedMaterial = material;
            SavePrefab(root, name);
        }

        private static void SavePrefab(GameObject root, string name)
        {
            string path = $"{PropDir}/{name}.prefab";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            try { PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
