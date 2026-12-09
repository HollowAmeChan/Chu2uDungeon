using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using Chu2uDungeon.PixelWorld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Chu2uDungeon.Core;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.MapDrawing;
using Chu2uDungeon.Presentation;
using Chu2uDungeon.Rendering;
using Chu2uDungeon.UI;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Creates the handcrafted 12x12 Vertical Slice floor asset (Floor01_SignalAtrium.asset) and builds
    /// Assets/_Project/Scenes/DungeonFloor01.unity featuring:
    /// - Chibi Chu2u + fixed-origin pixel 3D dungeon (left 66%)
    /// - Directional Shadowcasting FOV + automatic outer & internal South-wall cutaway
    /// - Live patrolling giant 2.2x Red Cosmic Cat FOE
    /// - High-res interactive Etrian Odyssey manual+auto map board & classic 3-stage encounter radar (right 34%)
    /// </summary>
    public static class DungeonFloor01Builder
    {
        private const string FloorAssetPath = "Assets/_Project/Data/Floor01_SignalAtrium.asset";
        public const string Floor02AssetPath = "Assets/_Project/Data/Floor02_ViridisBioWing.asset";
        private const string ScenePath      = "Assets/_Project/Scenes/DungeonFloor01.unity";
        private const string VolumePath     = Chu2uCoreAssetsBuilder.VolumePath;
        private const string MatDir         = "Assets/_Project/Art/Palettes";
        private const string Chu2uPrefab     = "Assets/_Project/Prefabs/Characters/PF_Unit_Chu2u.prefab";
        private const string KomatsuPrefab   = "Assets/_Project/Prefabs/Characters/PF_Unit_KomatsuMidori.prefab";
        private const string CatGreenPrefab  = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Green.prefab";
        private const string CatBluePrefab   = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Blue.prefab";
        private const string CatPurplePrefab = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Purple.prefab";
        private const string CatRedPrefab    = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Red.prefab";
        private const string CatYellowPrefab = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Yellow.prefab";
        private const string GhostCatPrefab = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_GhostWave.prefab";
        private const string FoeCatPrefab    = CatRedPrefab;
        private const string PortraitDir     = "Assets/_Project/Art/UI/Portraits";
        private const string BundledFontPath = "Assets/_Project/Art/Fonts/Zpix.ttf";

        public static Font LoadBundledUiFont()
        {
            var importer = AssetImporter.GetAtPath(BundledFontPath) as TrueTypeFontImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (!importer.includeFontData)
                {
                    importer.includeFontData = true;
                    dirty = true;
                }
                if (importer.fontTextureCase != FontTextureCase.Dynamic)
                {
                    importer.fontTextureCase = FontTextureCase.Dynamic;
                    dirty = true;
                }
                if (importer.fontRenderingMode != FontRenderingMode.HintedSmooth)
                {
                    importer.fontRenderingMode = FontRenderingMode.HintedSmooth;
                    dirty = true;
                }
                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }

            var bundled = AssetDatabase.LoadAssetAtPath<Font>(BundledFontPath);
            if (bundled != null) return bundled;
            Debug.LogWarning($"[DungeonFloor01Builder] Bundled CJK font missing at {BundledFontPath}; falling back to LegacyRuntime.ttf.");
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static Sprite LoadPortraitSprite(string fileName)
        {
            string path = $"{PortraitDir}/{fileName}";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && (importer.textureType != TextureImporterType.Sprite || !importer.alphaIsTransparency))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        [MenuItem("Chu2uDungeon/M1/Build Floor 01 Asset & Scene")]
        public static void BuildAll()
        {
            RebuildFloorsAndScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DungeonFloor01Builder] Built Floor01_SignalAtrium, Floor02_ViridisBioWing and DungeonFloor01.unity.");
        }

        [MenuItem("Chu2uDungeon/M3/Rebuild Floor 01 Scene (Exploration + Map + Battle)")]
        public static void RebuildSceneFromExistingAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(FloorAssetPath);
            if (asset == null) asset = CreateOrUpdateFloor01Asset();
            var viridis = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(Floor02AssetPath) ?? CreateOrUpdateFloor02Asset();
            PixelStabilityLabBuilder.InstallFeatures();
            Chu2uCoreAssetsBuilder.BuildCoreAssets();
            Chu2uDungeonModulesBuilder.BuildAll();
            BuildFloor01Scene(asset, viridis);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildFloorsAndScene()
        {
            PixelStabilityLabBuilder.InstallFeatures();
            Chu2uCoreAssetsBuilder.BuildCoreAssets();
            Chu2uDungeonModulesBuilder.BuildAll();
            var office = CreateOrUpdateFloor01Asset();
            var viridis = CreateOrUpdateFloor02Asset();
            AssetDatabase.SaveAssets();
            BuildFloor01Scene(office, viridis);
            AssetDatabase.SaveAssets();
        }

        public static DungeonFloorAsset CreateOrUpdateFloor01Asset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(FloorAssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DungeonFloorAsset>();
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FloorAssetPath)));
                AssetDatabase.CreateAsset(asset, FloorAssetPath);
            }

            asset.FloorDisplayName = "0F 羽啾卧室 · 1F 公司异常走廊";
            asset.DangerLevel = 1; // Lv.1 = ~30 steps/spawn (Lv.0 safe, Lv.5 = ~10 steps/spawn)
            asset.Width = 20;
            asset.Height = 20;
            asset.Cells = new DungeonCellData[20 * 20];
            asset.StartCoord = new GridCoord(4, 2);
            asset.StartFacing = CardinalDirection.North;

            void PaintRect(int x0, int y0, int x1, int y1, DungeonFloorKind kind)
            {
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        var c = asset.GetCell(x, y);
                        c.Floor = kind;
                        asset.SetCell(x, y, c);
                    }
                }
            }

            // 1. Spacious Entrance Safe Plaza (x=2..7, y=1..5) — roomy hub ready for future NPCs, save crystal & decor!
            PaintRect(2, 1, 7, 5, DungeonFloorKind.WarmStone);
            PaintRect(4, 1, 5, 5, DungeonFloorKind.MintSignal);

            // 0F bedroom, with the walkable door tile opening directly into the company corridor.
            PaintRect(2, 1, 6, 4, DungeonFloorKind.WarmStone);
            for (int x = 2; x <= 6; x++)
            {
                if (x != 4) asset.SetSymmetricEdge(x, 4, CardinalDirection.North, DungeonEdgeKind.SolidWall);
                if (x != 2) asset.SetSymmetricEdge(x, 1, CardinalDirection.South, DungeonEdgeKind.SolidWall);
            }
            for (int y = 1; y <= 4; y++)
            {
                asset.SetSymmetricEdge(2, y, CardinalDirection.West, DungeonEdgeKind.SolidWall);
                asset.SetSymmetricEdge(6, y, CardinalDirection.East, DungeonEdgeKind.SolidWall);
            }
            asset.SetSymmetricEdge(4, 4, CardinalDirection.North, DungeonEdgeKind.Door);

            // 2. Western Signal Gallery (x=2..4, y=6..14) + Secret West Alcove (x=0..1, y=9..11)
            PaintRect(2, 6, 4, 14, DungeonFloorKind.WarmStone);
            PaintRect(0, 9, 1, 11, DungeonFloorKind.WarmStone);
            PaintRect(0, 10, 1, 10, DungeonFloorKind.MintSignal);

            // 3. Central Sight-Through Chasm Vista (x=5..8, y=6..9) — look East across sparkling water to spot chest at (9,7)!
            PaintRect(5, 6, 8, 9, DungeonFloorKind.SightThroughChasm);

            // 4. Northern Grand Bridge & Giant FOE Patrol Courtyard (x=3..16, y=12..16)
            PaintRect(3, 12, 16, 16, DungeonFloorKind.WarmStone);
            PaintRect(6, 14, 13, 14, DungeonFloorKind.MintSignal);

            // 5. Eastern Crystal Treasury (x=9..17, y=4..11) — connects North at x=13..15 into Northern Courtyard!
            PaintRect(9, 4, 17, 11, DungeonFloorKind.WarmStone);
            PaintRect(9, 7, 10, 7, DungeonFloorKind.MintSignal);
            PaintRect(15, 5, 16, 5, DungeonFloorKind.MintSignal);

            // 6. Southern One-Way Shortcut Passage (x=8..11, y=2..3) looping from Eastern Treasury back to Entrance Plaza!
            PaintRect(8, 2, 11, 3, DungeonFloorKind.WarmStone);

            // 7. North-East Signal Tower Sanctum & 2F Core Stairs (x=15..18, y=17..19)
            PaintRect(15, 17, 18, 19, DungeonFloorKind.MintSignal);

            // --- Thin Walls, Doors & One-Way Shortcut ---
            // Separate Entrance Plaza from Southern Shortcut Passage except via One-Way Shortcut at (8,3) West!
            asset.SetSymmetricEdge(8, 2, CardinalDirection.West, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(8, 3, CardinalDirection.West, DungeonEdgeKind.OneWayShortcut);

            // Framing divider walls between Northern Courtyard & Eastern Treasury (leaving x=13..15 wide open!)
            asset.SetSymmetricEdge(9,  11, CardinalDirection.North, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(10, 11, CardinalDirection.North, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(11, 11, CardinalDirection.North, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(12, 11, CardinalDirection.North, DungeonEdgeKind.SolidWall);

            // Decorative tactical cover dividers inside Northern Courtyard (gives clear FOE-dodging rhythm!)
            asset.SetSymmetricEdge(8,  13, CardinalDirection.North, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(10, 13, CardinalDirection.North, DungeonEdgeKind.SolidWall);

            // Door guarding North-East Signal Tower Sanctum
            asset.SetSymmetricEdge(15, 16, CardinalDirection.North, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(16, 16, CardinalDirection.North, DungeonEdgeKind.Door);

            // --- Props ---
            void SetProp(int x, int y, DungeonPropKind prop, string note)
            {
                var c = asset.GetCell(x, y);
                c.Prop = prop;
                c.PropNote = note;
                asset.SetCell(x, y, c);
            }

            SetProp(4,  5,  DungeonPropKind.SignalBeacon,  "东侧电波裂隙对岸有宝箱闪光！按 [M] 打开悬浮地图标记下来吧。");
            SetProp(0,  10, DungeonPropKind.TreasureChest, "西翼侧室宝箱：获得「荧光薄荷糖 ×3」！");
            SetProp(9,  7,  DungeonPropKind.TreasureChest, "裂隙对岸宝箱：获得「羽啾猫脸麦克风（原型）」！");
            SetProp(16, 5,  DungeonPropKind.TreasureChest, "东翼收藏箱：获得「星尘护盾贴纸 ×2」！");
            SetProp(12, 13, DungeonPropKind.FoeMarker,     "巨型暴走宇宙猫 FOE 巡逻区");
            SetProp(17, 18, DungeonPropKind.StairsDown,    "前往 2F 小松绿植物园温室");

            asset.FoePatrolWaypoints = new List<GridCoord>
            {
                new GridCoord(12, 13),
                new GridCoord(12, 15),
                new GridCoord(6,  15),
                new GridCoord(6,  13)
            };

            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static DungeonFloorAsset CreateOrUpdateFloor02Asset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(Floor02AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DungeonFloorAsset>();
                AssetDatabase.CreateAsset(asset, Floor02AssetPath);
            }

            asset.FloorDisplayName = "2A 小松绿 · 植物园温室 / 2B 小松绿 · 研究生实验室";
            asset.DangerLevel = 2;
            asset.Width = 20;
            asset.Height = 20;
            asset.Cells = new DungeonCellData[20 * 20];
            asset.StartCoord = new GridCoord(5, 3);
            asset.StartFacing = CardinalDirection.North;

            // Garden paths lead through the conservatory to the narrow glass connector and the lab.
            Paint(2, 3, 8, 12, DungeonFloorKind.GardenSoil);
            Paint(5, 3, 5, 12, DungeonFloorKind.GardenPath);
            Paint(2, 7, 8, 7, DungeonFloorKind.GardenPath);
            Paint(2, 9, 8, 9, DungeonFloorKind.GardenPath);
            Paint(5, 11, 8, 11, DungeonFloorKind.GardenPath);
            Paint(9, 10, 10, 11, DungeonFloorKind.GardenPath);
            Paint(11, 10, 12, 11, DungeonFloorKind.LabAccent);
            Paint(12, 9, 17, 17, DungeonFloorKind.LabEpoxy);
            Paint(12, 10, 17, 10, DungeonFloorKind.LabAccent);
            Paint(14, 9, 14, 17, DungeonFloorKind.LabAccent);
            Paint(12, 15, 17, 15, DungeonFloorKind.LabAccent);

            // The south lab partition has an open central aisle and a shortcut from the glass connector.
            asset.SetSymmetricEdge(12, 12, CardinalDirection.North, DungeonEdgeKind.OneWayShortcut);
            asset.SetSymmetricEdge(13, 12, CardinalDirection.North, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(15, 12, CardinalDirection.North, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(16, 12, CardinalDirection.North, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(17, 12, CardinalDirection.North, DungeonEdgeKind.SolidWall);

            SetProp(4, 3, DungeonPropKind.StairsUp, "返回 1F 公司异常走廊");
            SetProp(3, 11, DungeonPropKind.TreasureChest, "获得「温室种子标本」！");
            SetProp(16, 17, DungeonPropKind.TreasureChest, "获得稀有道具「翡翠培养核心」！");

            asset.FoePatrolWaypoints = new List<GridCoord>
            {
                new GridCoord(13, 13),
                new GridCoord(13, 16),
                new GridCoord(16, 16),
                new GridCoord(16, 13)
            };
            asset.InitialWanderingEnemyCoords = new List<GridCoord>
            {
                new GridCoord(16, 11),
                new GridCoord(15, 16)
            };
            EditorUtility.SetDirty(asset);
            return asset;

            void Paint(int x0, int y0, int x1, int y1, DungeonFloorKind kind)
            {
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    asset.SetCell(x, y, new DungeonCellData { Floor = kind });
            }

            void SetProp(int x, int y, DungeonPropKind kind, string note)
            {
                var cell = asset.GetCell(x, y);
                cell.Prop = kind;
                cell.PropNote = note;
                asset.SetCell(x, y, cell);
            }
        }

        private static void BuildFloor01Scene(DungeonFloorAsset asset, DungeonFloorAsset viridis)
        {
            string assetPath = asset != null ? AssetDatabase.GetAssetPath(asset) : FloorAssetPath;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!string.IsNullOrEmpty(assetPath))
            {
                asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(assetPath);
            }

            Material LoadMat(string name) =>
                AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/F0_F1/{name}.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>($"{Chu2uScenePropsBuilder.ViridisPaletteDir}/{name}.mat");

            T RequireAsset<T>(string path) where T : UnityEngine.Object
            {
                var loaded = AssetDatabase.LoadAssetAtPath<T>(path);
                return loaded != null ? loaded : throw new System.InvalidOperationException($"Missing generated asset: {path}");
            }

            Material hdrSky = Chu2uDungeonModulesBuilder.EnsureHdrAtmosphereSkyMaterial();

            // Outer HDR atmospheric sky dome + balanced ambient lighting
            RenderSettings.skybox = hdrSky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Chu2uPalette.AmbientSky;
            RenderSettings.ambientEquatorColor = Chu2uPalette.AmbientEquator;
            RenderSettings.ambientGroundColor = Chu2uPalette.AmbientGround;
            RenderSettings.fog = false;

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Chu2uPalette.SunWarmLight;
            sun.intensity = 1.18f;
            sunGo.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
            sun.shadows = LightShadows.Hard;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.25f;

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);

            // EventSystem using new InputSystemUIInputModule (required for interactive uGUI map board!)
            var eventSysGo = new GameObject("EventSystem");
            eventSysGo.AddComponent<EventSystem>();
            eventSysGo.AddComponent<InputSystemUIInputModule>();

            // Dungeon Scene Presenter (wired with Red Cosmic Cat prefab for FOE + 4 Cosmic Cat variants for Refrain wandering enemies!)
            var presenterGo = new GameObject("DungeonScenePresenter");
            var presenter = presenterGo.AddComponent<DungeonScenePresenter>();
            var foePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FoeCatPrefab);
            var wanderingPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(CatPurplePrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatBluePrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatYellowPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatGreenPrefab)
            };
            Material LoadCutoutMat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{Chu2uPixelTexturesGenerator.CutoutMatDir}/{name}.mat");
            GameObject LoadModulePrefab(string name) => RequireAsset<GameObject>($"{Chu2uDungeonModulesBuilder.ModuleDir}/{name}.prefab");
            GameObject LoadPropPrefab(string name) => RequireAsset<GameObject>($"{Chu2uDungeonModulesBuilder.PropDir}/{name}.prefab");

            presenter.ConfigureMaterials(
                asset,
                LoadMat("M_Env_FloorWarm"),
                LoadMat("M_Env_FloorMint"),
                LoadMat("M_Env_ChasmWater"),
                LoadMat("M_Env_WallLight"),
                LoadMat("M_Env_WallTrimBlue"),
                LoadMat("M_Env_WallCapDark"),
                LoadMat("M_Env_SignalGreen"),
                LoadMat("M_Prop_ChestGold"),
                LoadMat("M_Prop_ChestWood"),
                LoadMat("M_Prop_DoorBlue"),
                LoadMat("M_CosmicCat_Red"),
                foePrefab,
                wanderingPrefabs,
                LoadMat("M_Prop_ChestGold")
            );
            GameObject LoadPrefab(string directory, string name) => RequireAsset<GameObject>($"{directory}/{name}.prefab");
            GameObject[] LoadPrefabs(string directory, params string[] names) => System.Array.ConvertAll(names, name => LoadPrefab(directory, name));

            const string oldProps = "Assets/_Project/Prefabs/DungeonProps";
            var storyProps = new List<GameObject>(LoadPrefabs(oldProps,
                "PF_Prop_BedroomBed", "PF_Prop_StreamerDesk", "PF_Prop_RetroTV", "PF_Prop_StandingLamp",
                "PF_Prop_ParcelBoxes", "PF_Prop_FlowerPotSmall", "PF_Prop_OfficePillar", "PF_Prop_OfficePartition",
                "PF_Prop_OfficeDesk", "PF_Prop_OfficePrinter", "PF_Prop_TrashBin", "PF_Prop_PlanterLarge"));
            storyProps.AddRange(LoadPrefabs(Chu2uScenePropsBuilder.F0F1PropDir,
                "PF_Prop_VendingMachine", "PF_Prop_Bookshelf", "PF_Prop_SofaLounge", "PF_Prop_WaterCooler"));
            var storyDecals = new List<GameObject>(LoadPrefabs(oldProps,
                "PF_Decal_BedroomRug", "PF_Decal_SunbeamFloor", "PF_Decal_RecessedInset",
                "PF_Decal_FloorDirtWear", "PF_Decal_ScatteredPapers", "PF_Decal_WindowCurtain",
                "PF_Decal_WallPosters", "PF_Decal_WallNoticeBoard"));
            storyDecals.AddRange(LoadPrefabs(Chu2uScenePropsBuilder.F0F1PropDir, "PF_Decal_ClutterMat", "PF_Decal_CautionTape"));
            presenter.ConfigureFloors(asset, viridis);
            presenter.ConfigureSceneDressing(storyProps.ToArray(), storyDecals.ToArray(),
                LoadModulePrefab("PF_Tile_F0_BedroomFloor"), LoadModulePrefab("PF_Wall_F0_Bedroom"),
                LoadModulePrefab("PF_Tile_F1_OfficeTerrazzo"), LoadModulePrefab("PF_Tile_F1_OfficeCarpet"),
                LoadModulePrefab("PF_Wall_F1_Office"),
                LoadMat("M_Env_UnexploredFloor"), LoadMat("M_Env_UnexploredWall"));

            GameObject ViridisModule(string name) => LoadPrefab(Chu2uDungeonModulesBuilder.ViridisModuleDir, name);
            const string viridisProps = Chu2uScenePropsBuilder.ViridisPropDir;
            presenter.ConfigureViridisDressing(
                ViridisModule("PF_Tile_F2A_Soil"), ViridisModule("PF_Tile_F2A_Path"), ViridisModule("PF_Wall_F2A_Conservatory"),
                ViridisModule("PF_Tile_F2B_Epoxy"), ViridisModule("PF_Tile_F2B_Accent"), ViridisModule("PF_Wall_F2B_Lab"),
                LoadPrefabs(viridisProps, "PF_Prop_FlowerBasket", "PF_Prop_GardenBush", "PF_Prop_GardenBench", "PF_Prop_LabBench", "PF_Prop_BioTank"),
                LoadPrefabs(viridisProps, "PF_Decal_F2A_MossCreep", "PF_Decal_F2A_VineHang", "PF_Decal_F2B_LabWhiteboard", "PF_Decal_F2B_LabSpill"),
                LoadMat("M_Env_F2_UnexploredFloor"), LoadMat("M_Env_F2_UnexploredWall"));
            presenter.ConfigureKomatsuNpcPrefab(AssetDatabase.LoadAssetAtPath<GameObject>(KomatsuPrefab));

            presenter.ConfigureCutoutMaterials(
                LoadCutoutMat("M_Cutout_VineHang"),
                LoadCutoutMat("M_Cutout_CornerFern"),
                LoadCutoutMat("M_Cutout_ChasmReed"),
                LoadCutoutMat("M_Cutout_WallPoster"),
                LoadCutoutMat("M_Cutout_CableLoop"),
                LoadCutoutMat("M_Cutout_FloorMoss"),
                LoadCutoutMat("M_Cutout_SparkleStar"),
                LoadCutoutMat("M_Cutout_BeaconHolo")
            );
            presenter.ConfigureModularPrefabs(
                LoadModulePrefab("PF_Dungeon_Floor_WarmStone"),
                LoadModulePrefab("PF_Dungeon_Floor_MintSignal"),
                LoadModulePrefab("PF_Dungeon_Chasm_Water"),
                LoadModulePrefab("PF_Dungeon_Wall_Standard"),
                LoadModulePrefab("PF_Dungeon_Wall_Door"),
                LoadModulePrefab("PF_Dungeon_Wall_OneWayShortcut"),
                LoadPropPrefab("PF_Prop_Cutout_VineHang"),
                LoadPropPrefab("PF_Prop_Cutout_CornerFern"),
                LoadPropPrefab("PF_Prop_Cutout_ChasmReed"),
                LoadPropPrefab("PF_Prop_Cutout_WallPoster"),
                LoadPropPrefab("PF_Prop_Cutout_CableLoop"),
                LoadPropPrefab("PF_Prop_Cutout_FloorMoss")
            );

            // Spawn Chibi Chu2u Hero + subtle directional facing chevron at feet
            var chu2uAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Chu2uPrefab);
            var heroGo = (GameObject)PrefabUtility.InstantiatePrefab(chu2uAsset);
            heroGo.name = "Hero_Chu2u";
            heroGo.transform.position = presenter.GridToWorld(asset.StartCoord);
            heroGo.transform.rotation = Quaternion.Euler(0f, asset.StartFacing.ToYawDegrees(), 0f);

            var chevron = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chevron.name = "FacingChevron";
            chevron.transform.SetParent(heroGo.transform, false);
            chevron.transform.localPosition = new Vector3(0f, 0.03f, 0.62f);
            chevron.transform.localScale = new Vector3(0.24f, 0.025f, 0.24f);
            chevron.transform.localEulerAngles = new Vector3(0f, 45f, 0f);
            Object.DestroyImmediate(chevron.GetComponent<Collider>());
            chevron.GetComponent<Renderer>().sharedMaterial = LoadMat("M_Env_SignalGreen");

            // Screen Present Camera
            var presentCamGo = new GameObject("ScreenPresentCamera");
            var presentCam = presentCamGo.AddComponent<Camera>();
            presentCam.clearFlags = CameraClearFlags.SolidColor;
            presentCam.backgroundColor = Chu2uPalette.UiPanelDark;
            presentCam.cullingMask = 0;
            presentCam.depth = 0;
            var presentUrp = presentCam.GetUniversalAdditionalCameraData();
            if (presentUrp != null) presentUrp.renderPostProcessing = false;

            // Ensure crisp Y2K Alien-Signal 9-slice UI skin & icons exist before building Canvas!
            Chu2uUiSkinGenerator.GenerateAll();

            Sprite sprWindow      = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Frame_TerminalWindow.png");
            Sprite sprWell        = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Frame_RecessedWell.png");
            Sprite sprChamfer     = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Frame_ChamferPanel.png");
            Sprite sprBtnPill     = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Frame_ButtonPill.png");
            Sprite sprCardBorder  = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Frame_CardChannel.png");
            Sprite sprPortraitBox = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Frame_PortraitBox.png");
            Sprite sprBadgePill   = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Frame_BadgePill.png");
            Sprite sprTitlebar    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Frame_TopTitlebar.png");
            Sprite sprCmdBlade    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Ribbon_CommandBlade.png");
            Sprite sprWaveMedal   = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Badge_WaveMedallion.png");
            Sprite sprScrim       = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Frame_GalleriaScrim.png");
            Sprite sprRoleTab     = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Badge_RoleTab.png");
            Sprite sprBarFill     = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Bar_SmoothFill.png");
            Sprite sprBarSmoothTrack = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Bar_SmoothTrack.png");
            Sprite sprSlantedCardBody = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Card_SlantedBody.png");
            Sprite sprSlantedCardBorder = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Card_SlantedBorder.png");
            Sprite sprSlantedButton = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Cmd_SlantedButton.png");
            Sprite sprSlantedTag = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Tag_SlantedMicro.png");
            Sprite sprRadarScope  = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Radar_ScopeRing.png");
            Sprite sprChecker     = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Decor_CheckerStrip.png");
            Sprite sprWinControls = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Decor_WindowControls.png");
            Sprite sprAlienCat    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Decor_AlienCatIcon.png");
            Sprite sprEqualizer   = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Decor_Equalizer.png");

            Sprite icoBrush   = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Brush.png");
            Sprite icoWall    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Wall.png");
            Sprite icoPin     = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Pin.png");
            Sprite icoMemo    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Memo.png");
            Sprite icoAuto    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_AutoMap.png");
            Sprite icoUndo    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Undo.png");
            Sprite icoRedo    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Redo.png");
            Sprite icoClear   = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Clear.png");
            Sprite icoSword   = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Sword.png");
            Sprite icoShield  = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Shield.png");

            Sprite icoExpand         = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Expand.png");
            Sprite icoCollapse       = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Collapse.png");
            Sprite icoFloorLayers    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_FloorLayers.png");
            Sprite icoEraser         = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_Eraser.png");
            Sprite icoPinDoor        = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_PinDoor.png");
            Sprite icoPinShortcut    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_PinShortcut.png");
            Sprite icoPinChestClosed = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_PinChestClosed.png");
            Sprite icoPinChestOpen   = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_PinChestOpen.png");
            Sprite icoPinStairs      = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_PinStairs.png");
            Sprite icoPinFoe         = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_PinFoe.png");
            Sprite icoPinEvent       = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_PinEvent.png");
            Sprite icoPinBeacon      = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Icon_PinBeacon.png");

            Color inkDark        = new Color(0.08f, 0.10f, 0.14f, 1f);
            Color borderSteel    = new Color(0.32f, 0.42f, 0.58f, 0.95f);
            Color borderCyan     = new Color(0.38f, 0.62f, 0.84f, 0.92f);
            Color borderCoral    = new Color(0.84f, 0.36f, 0.48f, 0.92f);
            Color cardFillDark   = new Color(0.08f, 0.10f, 0.15f, 0.94f);
            Color cyanSpColor    = new Color(0.38f, 0.80f, 0.98f, 1f);
            Color limeColor      = Chu2uPalette.UiAccentLime;

            // High-Res Split-Screen UI Canvas (Left 66% Pixel 3D Dungeon | Right 34% Y2K Alien-Signal Cartography Tablet)
            var canvasGo = new GameObject("HighRes_Dungeon_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // Left 66% Sleek Viewport Bezel (visible ONLY when expanded cartography drawer is open!)
            var viewBezelGo = new GameObject("ExplorationViewportBezel");
            viewBezelGo.transform.SetParent(canvasGo.transform, false);
            var viewBezelRt = viewBezelGo.AddComponent<RectTransform>();
            viewBezelRt.anchorMin = new Vector2(0f, 0f);
            viewBezelRt.anchorMax = new Vector2(0.66f, 1f);
            viewBezelRt.offsetMin = new Vector2(10f, 10f);
            viewBezelRt.offsetMax = new Vector2(-4f, -10f);
            var viewBezelImg = viewBezelGo.AddComponent<UnityEngine.UI.Image>();
            viewBezelImg.sprite = sprWell;
            viewBezelImg.type = UnityEngine.UI.Image.Type.Sliced;
            viewBezelImg.color = borderSteel;
            viewBezelImg.raycastTarget = false;
            viewBezelGo.SetActive(false);

            // 3D Dungeon Viewport: 100% FULL SCREEN by default (Refrain style!), smoothly shrinks to 66% when expanding map!
            var viewFrameGo = new GameObject("PixelDungeonViewport");
            viewFrameGo.transform.SetParent(canvasGo.transform, false);
            var viewRect = viewFrameGo.AddComponent<RectTransform>();
            viewRect.anchorMin = Vector2.zero;
            viewRect.anchorMax = Vector2.one;
            viewRect.offsetMin = Vector2.zero;
            viewRect.offsetMax = Vector2.zero;
            var rawImg = viewFrameGo.AddComponent<UnityEngine.UI.RawImage>();
            rawImg.color = Color.white;
            rawImg.raycastTarget = false;

            // Floating Translucent "CHU2U OS" Cartography Tablet Overlay (NEVER squeezes the 100% full-screen 3D viewport!)
            var rightPanelGo = new GameObject("RightMapAndTelemetryDock");
            rightPanelGo.transform.SetParent(canvasGo.transform, false);
            var rightRect = rightPanelGo.AddComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(0.498f, 0.028f);
            rightRect.anchorMax = new Vector2(0.988f, 0.976f);
            rightRect.offsetMin = Vector2.zero;
            rightRect.offsetMax = Vector2.zero;
            SetFixedRect(rightRect, new Vector2(1f, 0.5f), new Vector2(860f, 950f), new Vector2(-20f, 0f));
            var rightBg = rightPanelGo.AddComponent<UnityEngine.UI.Image>();
            rightBg.sprite = sprWindow;
            rightBg.type = UnityEngine.UI.Image.Type.Sliced;
            rightBg.color = limeColor;
            rightBg.raycastTarget = true; // Blocks 3D floor click / RMB orbit while interacting with floating map!

            // Translucent dark night-slate glass backing inside the floating cartography window
            var rightInnerGo = new GameObject("TerminalBodyFill");
            rightInnerGo.transform.SetParent(rightPanelGo.transform, false);
            var rightInnerRt = rightInnerGo.AddComponent<RectTransform>();
            rightInnerRt.anchorMin = Vector2.zero;
            rightInnerRt.anchorMax = Vector2.one;
            rightInnerRt.offsetMin = new Vector2(4f, 4f);
            rightInnerRt.offsetMax = new Vector2(-4f, -4f);
            var rightInnerImg = rightInnerGo.AddComponent<UnityEngine.UI.Image>();
            rightInnerImg.sprite = sprBadgePill;
            rightInnerImg.type = UnityEngine.UI.Image.Type.Sliced;
            rightInnerImg.color = new Color(0.068f, 0.086f, 0.130f, 0.92f);
            rightInnerImg.raycastTarget = true;

            Font uiFont = LoadBundledUiFont();

            // UI Builder Helpers (strictly following ui-ugui guidelines!)
            RectTransform MakePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color bgColor, Sprite frameSprite = null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = aMin;
                rt.anchorMax = aMax;
                rt.offsetMin = oMin;
                rt.offsetMax = oMax;
                if (bgColor.a > 0f || frameSprite != null)
                {
                    var img = go.AddComponent<UnityEngine.UI.Image>();
                    if (frameSprite != null)
                    {
                        img.sprite = frameSprite;
                        img.type = UnityEngine.UI.Image.Type.Sliced;
                    }
                    img.color = bgColor;
                    img.raycastTarget = false;
                }
                return rt;
            }

            RectTransform MakeBorderedWell(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color fillCol, Color borderCol, Sprite borderSpr = null)
            {
                var rt = MakePanel(parent, name, aMin, aMax, oMin, oMax, fillCol, sprBadgePill);
                var borderGo = new GameObject("Border");
                borderGo.transform.SetParent(rt, false);
                var brt = borderGo.AddComponent<RectTransform>();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                var bimg = borderGo.AddComponent<UnityEngine.UI.Image>();
                bimg.sprite = borderSpr != null ? borderSpr : sprCardBorder;
                bimg.type = UnityEngine.UI.Image.Type.Sliced;
                bimg.color = borderCol;
                bimg.raycastTarget = false;
                return rt;
            }

            RectTransform MakeSlantedCard(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color fillCol, Color borderCol)
            {
                var rt = MakePanel(parent, name, aMin, aMax, oMin, oMax, fillCol, sprSlantedCardBody);
                rt.GetComponent<UnityEngine.UI.Image>().type = UnityEngine.UI.Image.Type.Simple;

                var borderGo = new GameObject("Border");
                borderGo.transform.SetParent(rt, false);
                var borderRt = borderGo.AddComponent<RectTransform>();
                borderRt.anchorMin = Vector2.zero;
                borderRt.anchorMax = Vector2.one;
                borderRt.offsetMin = Vector2.zero;
                borderRt.offsetMax = Vector2.zero;
                var borderImg = borderGo.AddComponent<UnityEngine.UI.Image>();
                borderImg.sprite = sprSlantedCardBorder;
                borderImg.type = UnityEngine.UI.Image.Type.Simple;
                borderImg.color = borderCol;
                borderImg.raycastTarget = false;
                return rt;
            }

            void SetFixedRect(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 position)
            {
                rt.anchorMin = anchor;
                rt.anchorMax = anchor;
                rt.pivot = anchor;
                rt.sizeDelta = size;
                rt.anchoredPosition = position;
            }

            void SetBottomBarRect(RectTransform rt)
            {
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(-44f, 118f);
                rt.anchoredPosition = new Vector2(0f, 14f);
            }

            UnityEngine.UI.Image MakeSpriteIcon(Transform parent, string name, Sprite sprite, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color tint, bool preserveAspect = true)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = aMin;
                rt.anchorMax = aMax;
                rt.offsetMin = oMin;
                rt.offsetMax = oMax;
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.sprite = sprite;
                img.color = tint;
                img.preserveAspect = preserveAspect;
                img.raycastTarget = false;
                return img;
            }

            UnityEngine.UI.Text MakeLabel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, string text, int fontSize, Color color, TextAnchor align, FontStyle style = FontStyle.Normal)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = aMin;
                rt.anchorMax = aMax;
                rt.offsetMin = oMin;
                rt.offsetMax = oMax;
                var lbl = go.AddComponent<UnityEngine.UI.Text>();
                lbl.font = uiFont;
                lbl.fontStyle = style;
                lbl.text = text;
                lbl.fontSize = Mathf.Max(12, fontSize);
                lbl.color = color;
                lbl.alignment = align;
                lbl.raycastTarget = false;
                return lbl;
            }

            UnityEngine.UI.Button MakeButton(Transform parent, string name, string text, Color bgColor, Color textColor, int fontSize, float flexWeight, bool addHighlightOutline = false, Sprite icon = null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<RectTransform>();
                var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
                le.minWidth = 0f;
                le.preferredWidth = 0f;
                le.flexibleWidth = flexWeight;
                le.minHeight = 0f;
                le.preferredHeight = 0f;
                le.flexibleHeight = 1f;
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.sprite = sprBtnPill;
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.color = bgColor;
                img.raycastTarget = true;
                var btn = go.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = img;

                if (addHighlightOutline)
                {
                    var outline = go.AddComponent<UnityEngine.UI.Outline>();
                    outline.effectColor = Chu2uPalette.UiAccentLime;
                    outline.effectDistance = new Vector2(2.5f, -2.5f);
                    outline.enabled = false;
                }

                if (icon != null)
                {
                    MakeSpriteIcon(go.transform, "Icon", icon, new Vector2(0.05f, 0.18f), new Vector2(0.27f, 0.82f), Vector2.zero, Vector2.zero, textColor);
                    MakeLabel(go.transform, "Label", new Vector2(0.27f, 0f), new Vector2(0.97f, 1f), new Vector2(2f, 2f), new Vector2(-4f, -2f), text, fontSize, textColor, TextAnchor.MiddleLeft);
                }
                else
                {
                    MakeLabel(go.transform, "Label", Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f), text, fontSize, textColor, TextAnchor.MiddleCenter);
                }
                return btn;
            }

            UnityEngine.UI.Button MakeIconButton(Transform parent, string name, Sprite icon, Color bgColor, Color iconColor, float flexWeight, string tooltip, bool addHighlightOutline = false, float iconPad = 0.17f)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<RectTransform>();
                var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
                le.minWidth = 0f;
                le.preferredWidth = 0f;
                le.flexibleWidth = flexWeight;
                le.minHeight = 0f;
                le.preferredHeight = 0f;
                le.flexibleHeight = 1f;
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.sprite = sprBtnPill;
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.color = bgColor;
                img.raycastTarget = true;
                var btn = go.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = img;

                if (addHighlightOutline)
                {
                    var outline = go.AddComponent<UnityEngine.UI.Outline>();
                    outline.effectColor = Chu2uPalette.UiAccentLime;
                    outline.effectDistance = new Vector2(2.5f, -2.5f);
                    outline.enabled = false;
                }

                if (icon != null)
                {
                    MakeSpriteIcon(go.transform, "Icon", icon, new Vector2(iconPad, iconPad), new Vector2(1f - iconPad, 1f - iconPad), Vector2.zero, Vector2.zero, iconColor);
                }

                if (!string.IsNullOrEmpty(tooltip))
                {
                    var tip = go.AddComponent<UiHoverTooltipTrigger>();
                    tip.Configure(tooltip);
                }
                return btn;
            }

            UnityEngine.UI.Button MakeSwatchButton(Transform parent, string name, Color swatchColor, float flexWeight, string tooltip)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<RectTransform>();
                var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
                le.minWidth = 0f;
                le.preferredWidth = 0f;
                le.flexibleWidth = flexWeight;
                le.minHeight = 0f;
                le.preferredHeight = 0f;
                le.flexibleHeight = 1f;
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.sprite = sprBtnPill;
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.color = swatchColor;
                img.raycastTarget = true;
                var btn = go.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = img;

                var outline = go.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = Chu2uPalette.UiAccentLime;
                outline.effectDistance = new Vector2(2.8f, -2.8f);
                outline.enabled = false;

                if (!string.IsNullOrEmpty(tooltip))
                {
                    var tip = go.AddComponent<UiHoverTooltipTrigger>();
                    tip.Configure(tooltip);
                }
                return btn;
            }

            UnityEngine.UI.Image MakeSlantedBar(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color fillCol, float initialFill = 1f)
            {
                var trackGo = new GameObject(name + "_Track");
                trackGo.transform.SetParent(parent, false);
                var trt = trackGo.AddComponent<RectTransform>();
                trt.anchorMin = aMin;
                trt.anchorMax = aMax;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                var trackImg = trackGo.AddComponent<UnityEngine.UI.Image>();
                trackImg.sprite = sprBarSmoothTrack;
                trackImg.color = Color.white;
                trackImg.raycastTarget = false;

                var fillGo = new GameObject(name + "_Fill");
                fillGo.transform.SetParent(trackGo.transform, false);
                var frt = fillGo.AddComponent<RectTransform>();
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = Vector2.one;
                frt.offsetMin = Vector2.zero;
                frt.offsetMax = Vector2.zero;
                var fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
                fillImg.sprite = sprBarFill;
                fillImg.type = UnityEngine.UI.Image.Type.Filled;
                fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                fillImg.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
                fillImg.fillAmount = Mathf.Clamp01(initialFill);
                fillImg.color = fillCol;
                fillImg.raycastTarget = false;
                return fillImg;
            }

            // =========================================================================
            // 1. COMPACT FLOATING "CHU2U OS" TITLEBAR & RADAR HEADER (y: 0.910 .. 0.994)
            // =========================================================================
            var osTitlebar = MakePanel(rightPanelGo.transform, "Y2K_OS_Titlebar", new Vector2(0f, 0.946f), new Vector2(1f, 0.996f), new Vector2(3f, 0f), new Vector2(-3f, -2f), limeColor, sprTitlebar);
            MakeSpriteIcon(osTitlebar, "AlienCatLogo", sprAlienCat, new Vector2(0.012f, 0.12f), new Vector2(0.068f, 0.88f), Vector2.zero, Vector2.zero, Color.white);
            var headerTxt = MakeLabel(osTitlebar, "HeaderText", new Vector2(0.074f, 0f), new Vector2(0.60f, 1f), Vector2.zero, Vector2.zero, "0F 卧室 / 1F 公司 · Lv.1", 18, inkDark, TextAnchor.MiddleLeft, FontStyle.Bold);
            MakeSpriteIcon(osTitlebar, "CheckerAccent", sprChecker, new Vector2(0.62f, 0.08f), new Vector2(0.79f, 0.92f), Vector2.zero, Vector2.zero, Color.white, preserveAspect: false);

            var expTopActionRow = MakePanel(osTitlebar, "ExpandedTopActionRow", new Vector2(0.81f, 0.12f), new Vector2(0.988f, 0.88f), Vector2.zero, Vector2.zero, Color.clear);
            var expTopHl = expTopActionRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            expTopHl.spacing = 5f;
            expTopHl.childControlWidth = true; expTopHl.childControlHeight = true; expTopHl.childForceExpandWidth = true; expTopHl.childForceExpandHeight = true;
            var expFloorBtn    = MakeIconButton(expTopActionRow, "BtnExpandedFloorLayers", icoFloorLayers, new Color(0.11f, 0.14f, 0.20f, 0.92f), limeColor, 1f, "切换楼层 [Tab]", false, 0.16f);
            var expCollapseBtn = MakeIconButton(expTopActionRow, "BtnExpandedCollapse",    icoCollapse,    new Color(0.11f, 0.14f, 0.20f, 0.96f), limeColor, 1f, "收起为右上角小地图 [M / Esc]", false, 0.16f);

            // Compact Single-Line Telemetry + Glowing Radar Strip (y: 0.896 .. 0.942)
            var headerBar = MakePanel(rightPanelGo.transform, "HeaderAndRadarBar", new Vector2(0.014f, 0.896f), new Vector2(0.986f, 0.942f), Vector2.zero, Vector2.zero, Color.clear);
            var telePod = MakeBorderedWell(headerBar, "TelemetryPod", new Vector2(0f, 0.04f), new Vector2(0.56f, 0.96f), Vector2.zero, Vector2.zero, new Color(0.048f, 0.064f, 0.102f, 0.94f), borderSteel);
            var telemetryTxt = MakeLabel(telePod, "TelemetryText", new Vector2(0.03f, 0f), new Vector2(0.97f, 1f), Vector2.zero, Vector2.zero, "R5 (4,2) · N(北) · T:0", 14, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);

            var radarBox = MakeBorderedWell(headerBar, "EncounterRadarBox", new Vector2(0.575f, 0.04f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, new Color(0.048f, 0.064f, 0.102f, 0.94f), borderCyan);
            var radarOrbGo = new GameObject("RadarSignalOrb");
            radarOrbGo.transform.SetParent(radarBox, false);
            var radarOrbRt = radarOrbGo.AddComponent<RectTransform>();
            radarOrbRt.anchorMin = new Vector2(0.02f, 0.08f);
            radarOrbRt.anchorMax = new Vector2(0.16f, 0.92f);
            radarOrbRt.offsetMin = Vector2.zero; radarOrbRt.offsetMax = Vector2.zero;
            var radarOrbImg = radarOrbGo.AddComponent<UnityEngine.UI.Image>();
            radarOrbImg.sprite = sprRadarScope;
            radarOrbImg.preserveAspect = true;
            radarOrbImg.color = Chu2uPalette.RadarSafeGreen;
            radarOrbImg.raycastTarget = false;
            var radarFillImg = MakeSlantedBar(radarBox, "RadarBar", new Vector2(0.18f, 0.20f), new Vector2(0.58f, 0.80f), Chu2uPalette.RadarSafeGreen, initialFill: 0f);
            var radarTierTxt = MakeLabel(radarBox, "RadarTierText", new Vector2(0.60f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero, "安全 (0%)", 13, Chu2uPalette.RadarSafeGreen, TextAnchor.MiddleRight, FontStyle.Bold);

            // =========================================================================
            // 2. LARGE 20x20 INTERACTIVE MAP BOARD WITH DYNAMIC A-T / 1-20 RULERS (x: 0.014..0.835, y: 0.072..0.890)
            // =========================================================================
            var mapFrame = MakeBorderedWell(rightPanelGo.transform, "MapBoardFrame", new Vector2(0.014f, 0.072f), new Vector2(0.835f, 0.890f), Vector2.zero, Vector2.zero, new Color(0.045f, 0.060f, 0.095f, 0.95f), borderCyan);

            var mapSquareHost = new GameObject("MapBoardSquareHost");
            mapSquareHost.transform.SetParent(mapFrame, false);
            var mapSquareRt = mapSquareHost.AddComponent<RectTransform>();
            mapSquareRt.anchorMin = Vector2.zero;
            mapSquareRt.anchorMax = Vector2.one;
            mapSquareRt.offsetMin = new Vector2(6f, 6f);
            mapSquareRt.offsetMax = new Vector2(-6f, -6f);
            var mapSquareAspect = mapSquareHost.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            mapSquareAspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            mapSquareAspect.aspectRatio = 1f;

            // Dynamic Coordinate Rulers (A..T / 1..20 for 20x20 floor!)
            int mapCols = Mathf.Max(1, asset.Width);
            int mapRows = Mathf.Max(1, asset.Height);
            const float rulerFrac = 0.046f;
            Color rulerTextCol = new Color(0.62f, 0.80f, 0.96f, 0.90f);
            MakeLabel(mapSquareRt, "RulerCornerMark", new Vector2(0f, 1f - rulerFrac), new Vector2(rulerFrac, 1f), Vector2.zero, Vector2.zero, "◆", 12, limeColor, TextAnchor.MiddleCenter);

            float colStep = (1f - rulerFrac) / mapCols;
            float rowStep = (1f - rulerFrac) / mapRows;
            int rulerFontSize = 12;
            for (int col = 0; col < mapCols; col++)
            {
                float x0 = rulerFrac + col * colStep;
                MakeLabel(mapSquareRt, $"ColRuler_{col + 1}", new Vector2(x0, 1f - rulerFrac), new Vector2(x0 + colStep, 1f), Vector2.zero, Vector2.zero, (col + 1).ToString(), rulerFontSize, rulerTextCol, TextAnchor.MiddleCenter);
            }
            for (int row = 0; row < mapRows; row++)
            {
                float y1 = (1f - rulerFrac) - row * rowStep;
                float y0 = y1 - rowStep;
                MakeLabel(mapSquareRt, $"RowRuler_{(char)('A' + row)}", new Vector2(0f, y0), new Vector2(rulerFrac, y1), Vector2.zero, Vector2.zero, ((char)('A' + row)).ToString(), rulerFontSize, rulerTextCol, TextAnchor.MiddleCenter);
            }

            var mapCanvasGo = new GameObject("MapCanvasRawImage");
            mapCanvasGo.transform.SetParent(mapSquareRt, false);
            var mapCanvasRt = mapCanvasGo.AddComponent<RectTransform>();
            mapCanvasRt.anchorMin = new Vector2(rulerFrac, 0f);
            mapCanvasRt.anchorMax = new Vector2(1f, 1f - rulerFrac);
            mapCanvasRt.offsetMin = Vector2.zero;
            mapCanvasRt.offsetMax = Vector2.zero;
            var mapRawImg = mapCanvasGo.AddComponent<UnityEngine.UI.RawImage>();
            mapRawImg.color = Color.white;
            mapRawImg.raycastTarget = true;

            float markerSz = mapCols >= 18 ? 22f : 28f;
            var playerArrowGo = new GameObject("PlayerArrowMarker");
            playerArrowGo.transform.SetParent(mapCanvasGo.transform, false);
            var playerArrowRt = playerArrowGo.AddComponent<RectTransform>();
            playerArrowRt.anchorMin = new Vector2(0.5f, 0.5f);
            playerArrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerArrowRt.sizeDelta = new Vector2(markerSz, markerSz);
            var playerArrowImg = playerArrowGo.AddComponent<UnityEngine.UI.Image>();
            playerArrowImg.color = Color.white;
            playerArrowImg.raycastTarget = false;

            var foeBlipGo = new GameObject("LiveFoeBlipMarker");
            foeBlipGo.transform.SetParent(mapCanvasGo.transform, false);
            var foeBlipRt = foeBlipGo.AddComponent<RectTransform>();
            foeBlipRt.anchorMin = new Vector2(0.5f, 0.5f);
            foeBlipRt.anchorMax = new Vector2(0.5f, 0.5f);
            foeBlipRt.sizeDelta = new Vector2(markerSz, markerSz);
            var foeBlipImg = foeBlipGo.AddComponent<UnityEngine.UI.Image>();
            foeBlipImg.color = Color.white;
            foeBlipImg.raycastTarget = false;
            foeBlipGo.SetActive(false);

            var wanderingBlipRts = new RectTransform[DungeonWanderingEnemyManager.MaxConcurrentEnemies];
            for (int w = 0; w < wanderingBlipRts.Length; w++)
            {
                var wGo = new GameObject($"WanderingBlipMarker_{w}");
                wGo.transform.SetParent(mapCanvasGo.transform, false);
                var wRt = wGo.AddComponent<RectTransform>();
                wRt.anchorMin = new Vector2(0.5f, 0.5f);
                wRt.anchorMax = new Vector2(0.5f, 0.5f);
                wRt.sizeDelta = new Vector2(markerSz * 0.85f, markerSz * 0.85f);
                var wImg = wGo.AddComponent<UnityEngine.UI.Image>();
                wImg.color = Color.white;
                wImg.raycastTarget = false;
                wGo.SetActive(false);
                wanderingBlipRts[w] = wRt;
            }

            var mapBoard = mapCanvasGo.AddComponent<DungeonMapBoardController>();

            // =========================================================================
            // 3. COMPACT VERTICAL RIGHT-SIDE PURE-ICON TOOLBAR (EXACT USER SKETCH!)
            //    - Slim Contextual Sub-Column (x: 0.842..0.908): Swatches/Eraser OR 8 Pin Icons stacked vertically!
            //    - Main Vertical Pure-Icon Rail (x: 0.914..0.986): Brush/Wall/Pin/Memo + AutoMap/Undo/Redo/Clear!
            // =========================================================================
            Color btnDark = new Color(0.17f, 0.21f, 0.29f, 1f);

            // 3A. Main Right-Edge Vertical Icon Rail (8 compact pure-icon buttons!)
            var mainRail = MakeBorderedWell(rightPanelGo.transform, "VerticalMainIconRail", new Vector2(0.914f, 0.072f), new Vector2(0.986f, 0.890f), Vector2.zero, Vector2.zero, new Color(0.050f, 0.066f, 0.105f, 0.95f), borderSteel);
            var mainRailStack = MakePanel(mainRail, "MainRailStack", new Vector2(0.08f, 0.02f), new Vector2(0.92f, 0.98f), Vector2.zero, Vector2.zero, Color.clear);
            var mainRailVl = mainRailStack.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            mainRailVl.spacing = 7f;
            mainRailVl.childControlWidth = true; mainRailVl.childControlHeight = true; mainRailVl.childForceExpandWidth = true; mainRailVl.childForceExpandHeight = true;

            var toolBrushBtn = MakeIconButton(mainRailStack, "BtnToolBrush",    icoBrush, btnDark, Chu2uPalette.UiTextLight, 1f, "涂色笔：左键绘制地板，右键擦除", false, 0.18f);
            var toolWallBtn  = MakeIconButton(mainRailStack, "BtnToolWall",     icoWall,  btnDark, Chu2uPalette.UiTextLight, 1f, "画墙线：沿格子边缘左键画墙，右键擦墙", false, 0.18f);
            var toolPinBtn   = MakeIconButton(mainRailStack, "BtnToolPin",      icoPin,   btnDark, Chu2uPalette.UiTextLight, 1f, "图钉标记：左键放置或取消图钉", false, 0.18f);
            var toolMemoBtn  = MakeIconButton(mainRailStack, "BtnToolMemo",     icoMemo,  btnDark, Chu2uPalette.UiTextLight, 1f, "格子备注：点击地图格子编辑注释", false, 0.18f);

            // Subtle divider line between Tool Modes and Utilities
            var railSepGo = new GameObject("RailSeparator");
            railSepGo.transform.SetParent(mainRailStack, false);
            railSepGo.AddComponent<RectTransform>();
            var sepLe = railSepGo.AddComponent<UnityEngine.UI.LayoutElement>();
            sepLe.minHeight = 4f; sepLe.preferredHeight = 4f; sepLe.flexibleHeight = 0.08f;
            var sepImg = railSepGo.AddComponent<UnityEngine.UI.Image>();
            sepImg.color = new Color(0.35f, 0.48f, 0.66f, 0.55f);
            sepImg.raycastTarget = false;

            var autoMapBtn = MakeIconButton(mainRailStack, "BtnAutoMapCycle", icoAuto,  new Color(0.20f, 0.30f, 0.22f, 1f), Chu2uPalette.UiAccentLime, 1f, "自动绘测：脚底地板 + 相邻墙（点击切换）", false, 0.18f);
            UnityEngine.UI.Text autoMapLbl = null;
            var undoBtn    = MakeIconButton(mainRailStack, "BtnUndo",         icoUndo,  btnDark, Chu2uPalette.UiTextLight, 1f, "撤销上一步绘制", false, 0.18f);
            var redoBtn    = MakeIconButton(mainRailStack, "BtnRedo",         icoRedo,  btnDark, Chu2uPalette.UiTextLight, 1f, "重做绘制", false, 0.18f);
            var clearBtn   = MakeIconButton(mainRailStack, "BtnClearMap",     icoClear, new Color(0.32f, 0.17f, 0.21f, 1f), Chu2uPalette.UiTextLight, 1f, "清空全部手绘标记", false, 0.18f);

            // 3B. Slim Contextual Sub-Palette Vertical Rail (right next to the main icon rail!)
            var subRail = MakeBorderedWell(rightPanelGo.transform, "VerticalSubPaletteRail", new Vector2(0.842f, 0.072f), new Vector2(0.908f, 0.890f), Vector2.zero, Vector2.zero, new Color(0.048f, 0.064f, 0.100f, 0.94f), borderSteel);

            // 2a. Vertical Brush Swatches + Eraser Icon
            var brushPanel = MakePanel(subRail, "BrushPalettePanel", new Vector2(0.10f, 0.18f), new Vector2(0.90f, 0.96f), Vector2.zero, Vector2.zero, Color.clear);
            var brushVl = brushPanel.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            brushVl.spacing = 8f;
            brushVl.childControlWidth = true; brushVl.childControlHeight = true; brushVl.childForceExpandWidth = true; brushVl.childForceExpandHeight = true;

            var brushButtons = new[]
            {
                MakeSwatchButton(brushPanel, "SwatchStd",     new Color32(214, 207, 188, 255), 1f, "画笔颜色：标准通路"),
                MakeSwatchButton(brushPanel, "SwatchSafe",    new Color32(138, 214, 158, 255), 1f, "画笔颜色：安全薄荷"),
                MakeSwatchButton(brushPanel, "SwatchHazard",  new Color32(94, 168, 230, 255),  1f, "画笔颜色：裂隙 / 水域"),
                MakeSwatchButton(brushPanel, "SwatchSpecial", new Color32(236, 196, 91, 255),  1f, "画笔颜色：重点标记"),
                MakeIconButton(brushPanel,   "SwatchErase",   icoEraser, new Color(0.26f, 0.20f, 0.25f, 1f), Chu2uPalette.UiTextLight, 1f, "橡皮擦：清除格子地板色", true, 0.18f)
            };

            // 2b. Compact Vertical Wall Cue Badge
            var wallPanel = MakePanel(subRail, "WallTipPanel", new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.88f), Vector2.zero, Vector2.zero, new Color(0.11f, 0.14f, 0.21f, 0.95f), sprBtnPill);
            MakeSpriteIcon(wallPanel, "WallCueIcon", icoWall, new Vector2(0.18f, 0.72f), new Vector2(0.82f, 0.94f), Vector2.zero, Vector2.zero, limeColor);
            MakeLabel(wallPanel, "WallTipText", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.68f), Vector2.zero, Vector2.zero,
                "左\n键\n画\n墙\n\n右\n键\n擦\n墙", 12, Chu2uPalette.UiTextLight, TextAnchor.MiddleCenter);
            wallPanel.gameObject.SetActive(false);

            // 2c. Vertical 8 Pure-Icon Pin Stamp Column (compact & ZERO text!)
            var pinPanel = MakePanel(subRail, "PinPalettePanel", new Vector2(0.10f, 0.02f), new Vector2(0.90f, 0.98f), Vector2.zero, Vector2.zero, Color.clear);
            var pinVl = pinPanel.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            pinVl.spacing = 6f;
            pinVl.childControlWidth = true; pinVl.childControlHeight = true; pinVl.childForceExpandWidth = true; pinVl.childForceExpandHeight = true;

            var pinButtons = new[]
            {
                MakeIconButton(pinPanel, "PinDoor",      icoPinDoor,        btnDark, new Color32(126, 194, 248, 255), 1f, "图钉：门",       true, 0.16f),
                MakeIconButton(pinPanel, "PinShortcut",  icoPinShortcut,    btnDark, new Color32(138, 232, 130, 255), 1f, "图钉：单向捷径", true, 0.16f),
                MakeIconButton(pinPanel, "PinChest",     icoPinChestClosed, btnDark, new Color32(248, 204, 88, 255),  1f, "图钉：未开宝箱", true, 0.16f),
                MakeIconButton(pinPanel, "PinChestOpen", icoPinChestOpen,   btnDark, new Color32(180, 188, 202, 255), 1f, "图钉：已开宝箱", true, 0.16f),
                MakeIconButton(pinPanel, "PinStairs",    icoPinStairs,      btnDark, new Color32(128, 220, 250, 255), 1f, "图钉：楼梯",     true, 0.16f),
                MakeIconButton(pinPanel, "PinFoe",       icoPinFoe,         btnDark, new Color32(245, 110, 125, 255), 1f, "图钉：强敌 FOE", true, 0.16f),
                MakeIconButton(pinPanel, "PinEvent",     icoPinEvent,       btnDark, new Color32(255, 228, 108, 255), 1f, "图钉：事件 (!)", true, 0.16f),
                MakeIconButton(pinPanel, "PinGather",    icoPinBeacon,      btnDark, new Color32(132, 244, 184, 255), 1f, "图钉：电波信标", true, 0.16f)
            };
            pinPanel.gameObject.SetActive(false);

            // 2d. Floating Compact Memo Input Strip (pops over bottom of map ONLY when Memo icon is selected!)
            var memoPanel = MakeBorderedWell(rightPanelGo.transform, "MemoEditorPanel", new Vector2(0.024f, 0.082f), new Vector2(0.825f, 0.215f), Vector2.zero, Vector2.zero, new Color(0.055f, 0.072f, 0.118f, 0.96f), limeColor);
            var memoTop = MakePanel(memoPanel, "MemoInputRow", new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.94f), Vector2.zero, Vector2.zero, Color.clear);
            var memoInputGo = new GameObject("MemoInputField");
            memoInputGo.transform.SetParent(memoTop, false);
            var memoInputRt = memoInputGo.AddComponent<RectTransform>();
            memoInputRt.anchorMin = new Vector2(0f, 0.04f);
            memoInputRt.anchorMax = new Vector2(0.72f, 0.96f);
            memoInputRt.offsetMin = Vector2.zero; memoInputRt.offsetMax = Vector2.zero;
            var memoInputBg = memoInputGo.AddComponent<UnityEngine.UI.Image>();
            memoInputBg.sprite = sprBtnPill;
            memoInputBg.type = UnityEngine.UI.Image.Type.Sliced;
            memoInputBg.color = new Color(0.12f, 0.16f, 0.23f, 1f);
            memoInputBg.raycastTarget = true;

            var memoPlaceholder = MakeLabel(memoInputGo.transform, "Placeholder", Vector2.zero, Vector2.one, new Vector2(10f, 2f), new Vector2(-8f, -2f), "点击格子并输入备注...", 14, new Color(0.55f, 0.62f, 0.72f, 1f), TextAnchor.MiddleLeft);
            var memoTextComp = MakeLabel(memoInputGo.transform, "Text", Vector2.zero, Vector2.one, new Vector2(10f, 2f), new Vector2(-8f, -2f), string.Empty, 14, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);
            var memoInput = memoInputGo.AddComponent<UnityEngine.UI.InputField>();
            memoInput.textComponent = memoTextComp;
            memoInput.placeholder = memoPlaceholder;
            memoInput.targetGraphic = memoInputBg;
            memoInput.characterLimit = 28;

            var memoBtnGroup = MakePanel(memoTop, "MemoActionBtns", new Vector2(0.735f, 0.04f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, Color.clear);
            var memoBtnHl = memoBtnGroup.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            memoBtnHl.spacing = 4f;
            memoBtnHl.childControlWidth = true; memoBtnHl.childControlHeight = true; memoBtnHl.childForceExpandWidth = true; memoBtnHl.childForceExpandHeight = true;
            var memoSaveBtn  = MakeButton(memoBtnGroup, "BtnMemoSave",  "保存", new Color(0.24f, 0.36f, 0.25f, 1f), Chu2uPalette.UiTextLight, 14, 1f);
            var memoClearBtn = MakeButton(memoBtnGroup, "BtnMemoClear", "清除", new Color(0.35f, 0.19f, 0.23f, 1f), Chu2uPalette.UiTextLight, 14, 1f);

            var memoPresetsRow = MakePanel(memoPanel, "MemoPresetsRow", new Vector2(0.02f, 0.06f), new Vector2(0.98f, 0.46f), Vector2.zero, Vector2.zero, Color.clear);
            var presetHl = memoPresetsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            presetHl.spacing = 5f;
            presetHl.childControlWidth = true; presetHl.childControlHeight = true; presetHl.childForceExpandWidth = true; presetHl.childForceExpandHeight = true;
            string[] presetStrings = { "裂隙对面宝箱", "FOE巡逻", "单向捷径", "危险绕行" };
            var presetBtns = new UnityEngine.UI.Button[presetStrings.Length];
            for (int i = 0; i < presetStrings.Length; i++)
            {
                presetBtns[i] = MakeButton(memoPresetsRow, $"BtnPreset_{i}", presetStrings[i], new Color(0.14f, 0.18f, 0.26f, 1f), Chu2uPalette.UiAccentLime, 12, 1f);
            }
            memoPanel.gameObject.SetActive(false);

            // =========================================================================
            // 4. COMPACT 1-LINE BOTTOM HOVER TOOLTIP & STATUS BAR (y: 0.010 .. 0.066)
            // =========================================================================
            var toastBox = MakeBorderedWell(rightPanelGo.transform, "ToastAndMemoBar", new Vector2(0.014f, 0.010f), new Vector2(0.986f, 0.066f), Vector2.zero, Vector2.zero, new Color(0.048f, 0.064f, 0.102f, 0.94f), borderSteel);
            MakePanel(toastBox, "ToastLimeEdge", new Vector2(0f, 0.14f), new Vector2(0f, 0.86f), new Vector2(4f, 0f), new Vector2(8f, 0f), limeColor, sprBadgePill);
            var hoverInfoTxt = MakeLabel(toastBox, "HoverInfoText", new Vector2(0.02f, 0.48f), new Vector2(0.98f, 0.96f), Vector2.zero, Vector2.zero,
                "左键绘制 · 右键擦除 · 悬停右侧图标查看说明 · [M] 收起悬浮地图", 12, limeColor, TextAnchor.MiddleLeft);
            var toastTxt = MakeLabel(toastBox, "ToastText", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.50f), Vector2.zero, Vector2.zero,
                string.Empty, 12, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);

            // Default state is COLLAPSED (100% full-screen exploration + sleek Refrain top-right minimap)!
            rightPanelGo.SetActive(false);

            // =========================================================================
            // 4B. REFRAIN-STYLE COMPACT TOP-RIGHT MINIMAP & FLOATING STATUS PILL (DEFAULT VIEW!)
            // =========================================================================
            var miniDockRt = MakeBorderedWell(canvasGo.transform, "MinimapFloatingDock",
                new Vector2(0.802f, 0.568f), new Vector2(0.988f, 0.982f),
                Vector2.zero, Vector2.zero,
                new Color(0.058f, 0.076f, 0.120f, 0.88f), borderCyan);
            SetFixedRect(miniDockRt, new Vector2(1f, 1f), new Vector2(330f, 410f), new Vector2(-20f, -20f));
            miniDockRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = true; // Prevent click-through to 3D floor!

            // Top Action Bar (Luminous Alien-Cat Badge + Floor/Danger Tag | Clean Horizontal Icon Button Strip!)
            var miniTopBar = MakePanel(miniDockRt, "MinimapTopActionBar", new Vector2(0.025f, 0.855f), new Vector2(0.975f, 0.978f), Vector2.zero, Vector2.zero, new Color(0.085f, 0.112f, 0.168f, 0.92f), sprBadgePill);
            var miniLogoPill = MakePanel(miniTopBar, "MiniAlienBadge", new Vector2(0.018f, 0.12f), new Vector2(0.125f, 0.88f), Vector2.zero, Vector2.zero, limeColor, sprBadgePill);
            MakeSpriteIcon(miniLogoPill, "MiniAlienIcon", sprAlienCat, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero, Color.white);
            var miniFloorLbl = MakeLabel(miniTopBar, "MinimapFloorLabel", new Vector2(0.14f, 0f), new Vector2(0.64f, 1f), Vector2.zero, Vector2.zero, "0F 卧室 / 1F 公司 · Lv.1", 12, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft, FontStyle.Bold);

            var miniActionRow = MakePanel(miniTopBar, "MinimapActionButtons", new Vector2(0.65f, 0.10f), new Vector2(0.98f, 0.90f), Vector2.zero, Vector2.zero, Color.clear);
            var miniActHl = miniActionRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            miniActHl.spacing = 4f;
            miniActHl.childControlWidth = true;
            miniActHl.childControlHeight = true;
            miniActHl.childForceExpandWidth = true;
            miniActHl.childForceExpandHeight = true;
            var miniFloorBtn  = MakeIconButton(miniActionRow, "BtnMiniFloorLayers", icoFloorLayers, new Color(0.15f, 0.20f, 0.29f, 0.96f), Chu2uPalette.UiTextLight, 1f, "切换楼层 [Tab]", false, 0.16f);
            var miniExpandBtn = MakeIconButton(miniActionRow, "BtnMiniExpandMap",   icoExpand,      limeColor,                              inkDark,                  1f, "展开手绘地图 [M]",     false, 0.16f);

            // Square Live Minimap Well (bounded slot + AspectRatioFitter 1:1!)
            var miniMapWell = MakeBorderedWell(miniDockRt, "MinimapCanvasWell", new Vector2(0.032f, 0.168f), new Vector2(0.968f, 0.842f), Vector2.zero, Vector2.zero, new Color(0.042f, 0.056f, 0.090f, 0.95f), borderSteel);
            var miniSquareGo = new GameObject("MinimapSquareHost");
            miniSquareGo.transform.SetParent(miniMapWell, false);
            var miniSquareRt = miniSquareGo.AddComponent<RectTransform>();
            miniSquareRt.anchorMin = Vector2.zero;
            miniSquareRt.anchorMax = Vector2.one;
            miniSquareRt.offsetMin = new Vector2(4f, 4f);
            miniSquareRt.offsetMax = new Vector2(-4f, -4f);
            var miniArf = miniSquareGo.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            miniArf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            miniArf.aspectRatio = 1f;

            var miniRawImg = miniSquareGo.AddComponent<UnityEngine.UI.RawImage>();
            miniRawImg.color = Color.white;
            miniRawImg.raycastTarget = true;
            var miniCanvasBtn = miniSquareGo.AddComponent<UnityEngine.UI.Button>();
            miniCanvasBtn.targetGraphic = miniRawImg;
            miniCanvasBtn.transition = UnityEngine.UI.Selectable.Transition.None;

            // Live Player Arrow + FOE + Wandering Blips on the compact minimap!
            var miniPlayerArrowGo = new GameObject("MiniPlayerArrow");
            miniPlayerArrowGo.transform.SetParent(miniSquareGo.transform, false);
            var miniPlayerArrowRt = miniPlayerArrowGo.AddComponent<RectTransform>();
            miniPlayerArrowRt.anchorMin = new Vector2(0.5f, 0.5f);
            miniPlayerArrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            miniPlayerArrowRt.sizeDelta = new Vector2(20f, 20f);
            var miniPlayerArrowImg = miniPlayerArrowGo.AddComponent<UnityEngine.UI.Image>();
            miniPlayerArrowImg.color = Color.white;
            miniPlayerArrowImg.raycastTarget = false;

            var miniFoeBlipGo = new GameObject("MiniFoeBlip");
            miniFoeBlipGo.transform.SetParent(miniSquareGo.transform, false);
            var miniFoeBlipRt = miniFoeBlipGo.AddComponent<RectTransform>();
            miniFoeBlipRt.anchorMin = new Vector2(0.5f, 0.5f);
            miniFoeBlipRt.anchorMax = new Vector2(0.5f, 0.5f);
            miniFoeBlipRt.sizeDelta = new Vector2(20f, 20f);
            var miniFoeBlipImg = miniFoeBlipGo.AddComponent<UnityEngine.UI.Image>();
            miniFoeBlipImg.color = Color.white;
            miniFoeBlipImg.raycastTarget = false;
            miniFoeBlipGo.SetActive(false);

            var miniWanderingRts = new RectTransform[DungeonWanderingEnemyManager.MaxConcurrentEnemies];
            for (int w = 0; w < miniWanderingRts.Length; w++)
            {
                var mwGo = new GameObject($"MiniWanderingBlip_{w}");
                mwGo.transform.SetParent(miniSquareGo.transform, false);
                var mwRt = mwGo.AddComponent<RectTransform>();
                mwRt.anchorMin = new Vector2(0.5f, 0.5f);
                mwRt.anchorMax = new Vector2(0.5f, 0.5f);
                mwRt.sizeDelta = new Vector2(18f, 18f);
                var mwImg = mwGo.AddComponent<UnityEngine.UI.Image>();
                mwImg.color = Color.white;
                mwImg.raycastTarget = false;
                mwGo.SetActive(false);
                miniWanderingRts[w] = mwRt;
            }

            // Bottom Compact Encounter Radar + Coordinate Strip inside MinimapFloatingDock
            var miniRadarStrip = MakePanel(miniDockRt, "MinimapRadarStrip", new Vector2(0.032f, 0.025f), new Vector2(0.968f, 0.152f), Vector2.zero, Vector2.zero, new Color(0.045f, 0.060f, 0.098f, 0.92f), sprBadgePill);
            var miniOrbImg = MakeSpriteIcon(miniRadarStrip, "MiniRadarOrb", sprRadarScope, new Vector2(0.015f, 0.08f), new Vector2(0.165f, 0.92f), Vector2.zero, Vector2.zero, Chu2uPalette.RadarSafeGreen);
            var miniRadarFillImg = MakeSlantedBar(miniRadarStrip, "MiniRadarBar", new Vector2(0.175f, 0.24f), new Vector2(0.690f, 0.76f), Chu2uPalette.RadarSafeGreen, initialFill: 0f);
            var miniRadarTxt = MakeLabel(miniRadarStrip, "MiniRadarText", new Vector2(0.70f, 0f), new Vector2(0.985f, 1f), Vector2.zero, Vector2.zero, "0% · K3", 13, Chu2uPalette.RadarSafeGreen, TextAnchor.MiddleRight, FontStyle.Bold);

            // Bottom-Left Translucent Floating Exploration Toast Pill (visible while full-screen exploring!)
            var floatingToastRt = MakeBorderedWell(canvasGo.transform, "ExplorationFloatingToast",
                new Vector2(0.014f, 0.018f), new Vector2(0.585f, 0.080f),
                Vector2.zero, Vector2.zero,
                new Color(0.055f, 0.072f, 0.115f, 0.82f), borderSteel);
            SetFixedRect(floatingToastRt, Vector2.zero, new Vector2(860f, 68f), new Vector2(20f, 20f));
            MakePanel(floatingToastRt, "FloatAccentBar", new Vector2(0f, 0.14f), new Vector2(0f, 0.86f), new Vector2(5f, 0f), new Vector2(10f, 0f), limeColor, sprBadgePill);
            var floatingToastLbl = MakeLabel(floatingToastRt, "FloatingToastText", new Vector2(0f, 0.40f), new Vector2(1f, 0.96f), new Vector2(20f, 0f), new Vector2(-14f, 0f),
                "探索模式 · 按 [M] 展开手绘地图", 15, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);
            MakeLabel(floatingToastRt, "FloatingKeyHint", new Vector2(0f, 0.04f), new Vector2(1f, 0.44f), new Vector2(20f, 0f), new Vector2(-14f, 0f),
                "左键寻路 · 滚轮缩放 · WASD 移动 · Q/E 转头 · Shift+Q/E 转视角 · Shift+WASD 锁朝向平移 · F 交互 · P 队伍 · M 地图 · B / Shift+B / N 战斗", 11, new Color(0.68f, 0.80f, 0.92f, 0.88f), TextAnchor.MiddleLeft);

            // =========================================================================
            // 4C. EXPLORATION TOP-LEFT COMPACT [队伍 / 背包] PILL (Opens Shared Party & Bag Modal!)
            // =========================================================================
            Sprite[] fullPortraits =
            {
                LoadPortraitSprite("Portrait_Chu2u.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Green.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Blue.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Yellow.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Purple.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Red.png")
            };
            Sprite[] midPortraits =
            {
                LoadPortraitSprite("Portrait_Mid_Chu2u.png"),
                LoadPortraitSprite("Portrait_Mid_CosmicCat_Green.png"),
                LoadPortraitSprite("Portrait_Mid_CosmicCat_Blue.png"),
                LoadPortraitSprite("Portrait_Mid_CosmicCat_Yellow.png"),
                LoadPortraitSprite("Portrait_Mid_CosmicCat_Purple.png"),
                LoadPortraitSprite("Portrait_Mid_CosmicCat_Red.png")
            };
            Sprite[] breakoutPortraits =
            {
                LoadPortraitSprite("Portrait_Breakout_Chu2u.png"),
                LoadPortraitSprite("Portrait_Breakout_CosmicCat_Green.png"),
                LoadPortraitSprite("Portrait_Breakout_CosmicCat_Blue.png"),
                LoadPortraitSprite("Portrait_Breakout_CosmicCat_Yellow.png"),
                LoadPortraitSprite("Portrait_Breakout_CosmicCat_Purple.png"),
                LoadPortraitSprite("Portrait_Breakout_CosmicCat_Red.png")
            };
            Sprite[] smallPortraits =
            {
                LoadPortraitSprite("Portrait_Small_Chu2u.png"),
                LoadPortraitSprite("Portrait_Small_CosmicCat_Green.png"),
                LoadPortraitSprite("Portrait_Small_CosmicCat_Blue.png"),
                LoadPortraitSprite("Portrait_Small_CosmicCat_Yellow.png"),
                LoadPortraitSprite("Portrait_Small_CosmicCat_Purple.png"),
                LoadPortraitSprite("Portrait_Small_CosmicCat_Red.png")
            };

            var expPartyDock = MakeBorderedWell(canvasGo.transform, "ExplorePartyQuickPill",
                new Vector2(0.014f, 0.914f), new Vector2(0.188f, 0.984f),
                Vector2.zero, Vector2.zero,
                new Color(0.058f, 0.076f, 0.122f, 0.88f), borderCyan);
            SetFixedRect(expPartyDock, new Vector2(0f, 1f), new Vector2(290f, 72f), new Vector2(20f, -20f));
            var expPartyBg = expPartyDock.GetComponent<UnityEngine.UI.Image>();
            expPartyBg.raycastTarget = true;
            var expPartyBtn = expPartyDock.gameObject.AddComponent<UnityEngine.UI.Button>();
            expPartyBtn.targetGraphic = expPartyBg;

            var expLeadIcon = MakeSpriteIcon(expPartyDock, "LeadSmallIcon", smallPortraits[0], new Vector2(0.03f, 0.10f), new Vector2(0.24f, 0.90f), Vector2.zero, Vector2.zero, Color.white);
            var expLeadName = MakeLabel(expPartyDock, "LeadNameText", new Vector2(0.26f, 0.46f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero, "队伍 · 羽啾", 15, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            var expBagCnt   = MakeLabel(expPartyDock, "BagCountText", new Vector2(0.26f, 0.06f), new Vector2(0.96f, 0.48f), Vector2.zero, Vector2.zero, "[P] 道具 ×7 · 切换主控", 11, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);

            // =========================================================================
            // 5. NEXT-GEN FULL-VIEWPORT CTB BATTLE HUD (ZERO PERMANENT LEFT SKILL WALL!)
            //    - Top-Center: Horizontal CTB Speed Race Bar with 12 Small (48x48) circular icons!
            //    - Top-Left: Transparent Log Icon + 10-line borderless 3s horizontal fading feed + History Drawer!
            //    - Top-Right: Compact Wave & CTB Action Counter + Click-to-Expand Details + [队伍]!
            //    - Bottom Full-Width (0.015..0.985): 4 Compact Party Cards (Middle 128x128 portraits)
            //      remaining visible above the On-Demand Action Command Bar when a turn begins.
            // =========================================================================
            var battleOverlayGo = new GameObject("FullScreenBattleOverlay");
            battleOverlayGo.transform.SetParent(canvasGo.transform, false);
            var battleOverlayRt = battleOverlayGo.AddComponent<RectTransform>();
            battleOverlayRt.anchorMin = Vector2.zero;
            battleOverlayRt.anchorMax = Vector2.one;
            battleOverlayRt.offsetMin = Vector2.zero;
            battleOverlayRt.offsetMax = Vector2.zero;

            // 5.1 Top-Left Minimalist Transparent Log Icon Button (x: 0.012..0.048, y: 0.920..0.984)
            var logBtnGo = new GameObject("TopLeftTransparentLogBtn");
            logBtnGo.transform.SetParent(battleOverlayGo.transform, false);
            var logBtnRt = logBtnGo.AddComponent<RectTransform>();
            SetFixedRect(logBtnRt, new Vector2(0f, 1f), new Vector2(56f, 56f), new Vector2(20f, -18f));
            var logBtnHit = logBtnGo.AddComponent<UnityEngine.UI.Image>();
            logBtnHit.color = new Color(0f, 0f, 0f, 0.01f); // Truly transparent clickable hit area!
            logBtnHit.raycastTarget = true;
            var logToggleBtn = logBtnGo.AddComponent<UnityEngine.UI.Button>();
            logToggleBtn.targetGraphic = logBtnHit;
            var logIcoImg = MakeSpriteIcon(logBtnRt, "LogIcon", icoMemo, new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f), Vector2.zero, Vector2.zero, new Color(0.95f, 0.98f, 1f, 0.95f));
            var logIcoSh = logIcoImg.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            logIcoSh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            logIcoSh.effectDistance = new Vector2(2f, -2f);
            var logBadgePill = MakePanel(logBtnRt, "LogCountBadge", new Vector2(0.56f, 0.04f), new Vector2(0.98f, 0.42f), Vector2.zero, Vector2.zero, limeColor, sprBadgePill);
            var logBadgeLbl = MakeLabel(logBadgePill, "CountTxt", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "0", 11, inkDark, TextAnchor.MiddleCenter, FontStyle.Bold);

            // 5.1b Top-Left 10-Line Borderless Horizontal 3s Fading Log Feed (ZERO background box!)
            var fadingLogHost = MakePanel(battleOverlayGo.transform, "Borderless10LineLogFeed", new Vector2(0.014f, 0.59f), new Vector2(0.440f, 0.912f), Vector2.zero, Vector2.zero, Color.clear);
            SetFixedRect(fadingLogHost, new Vector2(0f, 1f), new Vector2(780f, 360f), new Vector2(20f, -92f));
            var fadingQueueLabels = new UnityEngine.UI.Text[10];
            var fadingQueueGroups = new CanvasGroup[10];
            for (int q = 0; q < 10; q++)
            {
                float rowH = 0.096f;
                float yMax = 1.0f - q * rowH;
                float yMin = yMax - rowH;
                var rowGo = new GameObject($"FadingLogRow_{q}");
                rowGo.transform.SetParent(fadingLogHost, false);
                var rowRt = rowGo.AddComponent<RectTransform>();
                rowRt.anchorMin = new Vector2(0f, yMin);
                rowRt.anchorMax = new Vector2(1f, yMax);
                rowRt.offsetMin = Vector2.zero; rowRt.offsetMax = Vector2.zero;
                var cg = rowGo.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.blocksRaycasts = false;
                var txt = rowGo.AddComponent<UnityEngine.UI.Text>();
                txt.font = uiFont;
                txt.fontSize = 14;
                txt.fontStyle = FontStyle.Bold;
                txt.color = new Color(0.96f, 0.98f, 1.00f, 1f);
                txt.alignment = TextAnchor.MiddleLeft;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.raycastTarget = false;
                var sh = rowGo.AddComponent<UnityEngine.UI.Shadow>();
                sh.effectColor = new Color(0.03f, 0.05f, 0.09f, 0.96f);
                sh.effectDistance = new Vector2(1.8f, -1.8f);
                var ol = rowGo.AddComponent<UnityEngine.UI.Outline>();
                ol.effectColor = new Color(0.03f, 0.05f, 0.09f, 0.72f);
                ol.effectDistance = new Vector2(1f, -1f);
                fadingQueueLabels[q] = txt;
                fadingQueueGroups[q] = cg;
            }

            // 5.1c Full Combat History Drawer (toggled by top-left Log icon!)
            var historyDrawer = MakeBorderedWell(battleOverlayGo.transform, "CombatHistoryDrawer", new Vector2(0.014f, 0.300f), new Vector2(0.455f, 0.910f), Vector2.zero, Vector2.zero, new Color(0.052f, 0.068f, 0.114f, 0.96f), limeColor);
            SetFixedRect(historyDrawer, new Vector2(0f, 1f), new Vector2(760f, 580f), new Vector2(20f, -84f));
            historyDrawer.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            MakeLabel(historyDrawer, "HistoryTitle", new Vector2(0.03f, 0.91f), new Vector2(0.80f, 0.985f), Vector2.zero, Vector2.zero, "CH.77.7 完整战斗记录", 15, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            var histCloseHost = MakePanel(historyDrawer, "HistCloseHost", new Vector2(0.83f, 0.915f), new Vector2(0.97f, 0.980f), Vector2.zero, Vector2.zero, Color.clear);
            var histCloseHl = histCloseHost.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            histCloseHl.childControlWidth = true; histCloseHl.childControlHeight = true; histCloseHl.childForceExpandWidth = true; histCloseHl.childForceExpandHeight = true;
            var historyCloseBtn = MakeButton(histCloseHost, "BtnHistoryClose", "收起", new Color(0.24f, 0.28f, 0.38f, 1f), Chu2uPalette.UiTextLight, 13, 1f);
            var historyDrawerTxt = MakeLabel(historyDrawer, "HistoryBody", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.895f), Vector2.zero, Vector2.zero, string.Empty, 13, Chu2uPalette.UiTextLight, TextAnchor.UpperLeft);
            historyDrawer.gameObject.SetActive(false);

            // 5.2 Top-Center Horizontal CTB Speed Race Bar (x: 0.220..0.778, y: 0.908..0.988)
            var ctbBarRoot = MakePanel(battleOverlayGo.transform, "TopCtbSpeedRaceBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero, Color.clear);
            SetFixedRect(ctbBarRoot, new Vector2(0.5f, 1f), new Vector2(720f, 58f), new Vector2(0f, -18f));

            // Minimalist single translucent rail line + luminous ACT finish tag to the right of active token
            var ctbTrackZone = MakePanel(ctbBarRoot, "CtbTrackZone", new Vector2(0.015f, 0f), new Vector2(0.985f, 1f), Vector2.zero, Vector2.zero, Color.clear);
            MakePanel(ctbTrackZone, "TrackRailLine", new Vector2(0.04f, 0.5f), new Vector2(0.88f, 0.5f), new Vector2(0f, -3f), new Vector2(0f, 3f), new Color(0.14f, 0.20f, 0.30f, 0.72f), sprBadgePill);
            var ctbActBadge = MakePanel(ctbTrackZone, "TrackFinishLine", new Vector2(0.91f, 0.5f), new Vector2(0.99f, 0.5f), new Vector2(0f, -13f), new Vector2(0f, 13f), limeColor, sprSlantedTag);
            ctbActBadge.GetComponent<UnityEngine.UI.Image>().type = UnityEngine.UI.Image.Type.Simple;
            MakeLabel(ctbActBadge, "ActLabel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "ACT", 12, inkDark, TextAnchor.MiddleCenter, FontStyle.Bold);

            var ctbChipRects = new RectTransform[12];
            var ctbChipRims  = new UnityEngine.UI.Image[12];
            var ctbChipPorts = new UnityEngine.UI.Image[12];
            for (int c = 0; c < 12; c++)
            {
                var chipGo = new GameObject($"CtbChip_{c}");
                chipGo.transform.SetParent(ctbTrackZone, false);
                var crt = chipGo.AddComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.04f, 0.5f);
                crt.anchorMax = new Vector2(0.04f, 0.5f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.sizeDelta = new Vector2(48f, 48f);

                var rimImg = chipGo.AddComponent<UnityEngine.UI.Image>();
                rimImg.sprite = sprWaveMedal;
                rimImg.type = UnityEngine.UI.Image.Type.Simple;
                rimImg.preserveAspect = true;
                rimImg.color = limeColor;
                rimImg.raycastTarget = false;

                var portImg = MakeSpriteIcon(crt, "SmallPortrait", smallPortraits[0], new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero, Color.white);
                chipGo.SetActive(false);
                ctbChipRects[c] = crt;
                ctbChipRims[c]  = rimImg;
                ctbChipPorts[c] = portImg;
            }

            // 5.3 Top-Right Compact Wave & Action Pill + Click-to-Expand Details + [队伍] (x: 0.788..0.988, y: 0.920..0.986)
            var topRightPill = MakeSlantedCard(battleOverlayGo.transform, "TopRightCompactWavePill", new Vector2(0.788f, 0.920f), new Vector2(0.988f, 0.986f), Vector2.zero, Vector2.zero, new Color(0.058f, 0.076f, 0.122f, 0.90f), limeColor);
            SetFixedRect(topRightPill, new Vector2(1f, 1f), new Vector2(368f, 58f), new Vector2(-20f, -18f));
            topRightPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var compactWaveActionLbl = MakeLabel(topRightPill, "WaveActionTxt", new Vector2(0.08f, 0f), new Vector2(0.54f, 1f), Vector2.zero, Vector2.zero, "W1/2 · 行动 #1", 14, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);

            var topRightBtnRow = MakePanel(topRightPill, "TopRightBtns", new Vector2(0.55f, 0.14f), new Vector2(0.945f, 0.86f), Vector2.zero, Vector2.zero, Color.clear);
            var trHl = topRightBtnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            trHl.spacing = 5f;
            trHl.childControlWidth = true; trHl.childControlHeight = true; trHl.childForceExpandWidth = true; trHl.childForceExpandHeight = true;
            var detailsToggleBtn = MakeButton(topRightBtnRow, "BtnDetailsToggle", "详情 ▼", new Color(0.15f, 0.21f, 0.31f, 0.98f), Chu2uPalette.UiTextLight, 12, 1.05f);
            var detailsToggleLbl = detailsToggleBtn.GetComponentInChildren<UnityEngine.UI.Text>();
            var battlePartyBtn   = MakeButton(topRightBtnRow, "BtnBattleParty",   "队伍",   new Color(0.22f, 0.34f, 0.25f, 0.98f), limeColor, 12, 0.90f);

            // 5.3b Top-Right Click-to-Expand Battle Details Drawer (hidden by default!)
            var detailsDrawer = MakeBorderedWell(battleOverlayGo.transform, "BattleDetailsDrawer", new Vector2(0.668f, 0.650f), new Vector2(0.988f, 0.912f), Vector2.zero, Vector2.zero, new Color(0.055f, 0.072f, 0.118f, 0.95f), borderCyan);
            SetFixedRect(detailsDrawer, new Vector2(1f, 1f), new Vector2(560f, 260f), new Vector2(-20f, -84f));
            detailsDrawer.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var bTitleTxt        = MakeLabel(detailsDrawer, "BattleTitleText",      new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero, "异常粉丝团 · 两波连战", 16, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            var bFormTxt         = MakeLabel(detailsDrawer, "FormationBannerText",  new Vector2(0.04f, 0.57f), new Vector2(0.96f, 0.77f), Vector2.zero, Vector2.zero, "阵型：星猫护卫阵", 13, new Color(0.74f, 0.95f, 0.82f, 1f), TextAnchor.MiddleLeft);
            var hiddenSupportLbl = MakeLabel(detailsDrawer, "HiddenSupportSummary", new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.56f), Vector2.zero, Vector2.zero, "隐藏支援 2/4", 12, new Color(0.82f, 0.78f, 0.98f, 0.95f), TextAnchor.MiddleLeft);
            var enemyWaveSumLbl  = MakeLabel(detailsDrawer, "EnemyWaveSummary",     new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.35f), Vector2.zero, Vector2.zero, "敌方当前 (3)：...", 12, Chu2uPalette.UiTextLight, TextAnchor.UpperLeft);
            detailsDrawer.gameObject.SetActive(false);

            // 5.4 Bottom Full-Width 4-Card Breakout Party Status Bar (118px high)
            //     Clicking an active card or bar opens Action Selection without hiding the party cards.
            var bottomPartyBarRoot = MakePanel(battleOverlayGo.transform, "BottomFullWidthPartyBar", new Vector2(0.015f, 0.016f), new Vector2(0.985f, 0.222f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.005f));
            SetBottomBarRect(bottomPartyBarRoot);
            var partyBarHitImg = bottomPartyBarRoot.GetComponent<UnityEngine.UI.Image>();
            partyBarHitImg.raycastTarget = true;
            var bottomPartyBarTriggerBtn = bottomPartyBarRoot.gameObject.AddComponent<UnityEngine.UI.Button>();
            bottomPartyBarTriggerBtn.targetGraphic = partyBarHitImg;
            bottomPartyBarTriggerBtn.transition = UnityEngine.UI.Selectable.Transition.None;

            var partyHl = bottomPartyBarRoot.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            partyHl.padding = new RectOffset(8, 8, 0, 0);
            partyHl.spacing = 18f;
            partyHl.childControlWidth = true;
            partyHl.childControlHeight = true;
            partyHl.childForceExpandWidth = true;
            partyHl.childForceExpandHeight = true;

            var allyCardRects       = new RectTransform[4];
            var allyCardLiftRects   = new RectTransform[4];
            var allyCmdPointers     = new RectTransform[4];
            var allyCardButtons     = new UnityEngine.UI.Button[4];
            var allyCardBorders     = new UnityEngine.UI.Image[4];
            var allyStatusPillImgs  = new UnityEngine.UI.Image[4];
            var allyStatusPillLbls  = new UnityEngine.UI.Text[4];
            var allyPortraits       = new UnityEngine.UI.Image[4];
            var allyCardNames       = new UnityEngine.UI.Text[4];
            var allyCardHpStats     = new UnityEngine.UI.Text[4];
            var allyCardSpStats     = new UnityEngine.UI.Text[4];
            var allyHpFills         = new UnityEngine.UI.Image[4];
            var allySpFills         = new UnityEngine.UI.Image[4];
            var allyCtbFills        = new UnityEngine.UI.Image[4];
            var allyActBadges       = new UnityEngine.UI.Image[4];
            var allyAttackBadges    = new UnityEngine.UI.Image[4];
            var allyDefenseBadges   = new UnityEngine.UI.Image[4];
            var allyGuardBadges     = new UnityEngine.UI.Image[4];
            var allyAttackLabels    = new UnityEngine.UI.Text[4];
            var allyDefenseLabels   = new UnityEngine.UI.Text[4];
            var allyGuardLabels     = new UnityEngine.UI.Text[4];

            for (int i = 0; i < 4; i++)
            {
                var cardSlotGo = new GameObject($"PartyStatusCard_{i}");
                cardSlotGo.transform.SetParent(bottomPartyBarRoot, false);
                var cardSlotRt = cardSlotGo.AddComponent<RectTransform>();
                var cle = cardSlotGo.AddComponent<UnityEngine.UI.LayoutElement>();
                cle.minWidth = 0f; cle.preferredWidth = 0f; cle.flexibleWidth = 1f; cle.flexibleHeight = 1f;

                // Animated lift body (+10px pop on active CTB actor)
                var bodyGo = new GameObject("CardLiftBody");
                bodyGo.transform.SetParent(cardSlotGo.transform, false);
                var bodyRt = bodyGo.AddComponent<RectTransform>();
                bodyRt.anchorMin = Vector2.zero; bodyRt.anchorMax = Vector2.one;
                bodyRt.offsetMin = Vector2.zero; bodyRt.offsetMax = Vector2.zero;
                var bodyBg = bodyGo.AddComponent<UnityEngine.UI.Image>();
                bodyBg.sprite = sprSlantedCardBody;
                bodyBg.type = UnityEngine.UI.Image.Type.Simple;
                bodyBg.color = new Color(0.075f, 0.095f, 0.145f, 0.94f);
                bodyBg.raycastTarget = true;
                var cardBtn = bodyGo.AddComponent<UnityEngine.UI.Button>();
                cardBtn.targetGraphic = bodyBg;
                cardBtn.transition = UnityEngine.UI.Selectable.Transition.None;

                // Place the double-line border behind the unmasked breakout portrait.
                var borderGo = new GameObject("CardGlowBorder");
                borderGo.transform.SetParent(bodyGo.transform, false);
                var borderRt = borderGo.AddComponent<RectTransform>();
                borderRt.anchorMin = Vector2.zero;
                borderRt.anchorMax = Vector2.one;
                borderRt.offsetMin = Vector2.zero;
                borderRt.offsetMax = Vector2.zero;
                var borderImg = borderGo.AddComponent<UnityEngine.UI.Image>();
                borderImg.sprite = sprSlantedCardBorder;
                borderImg.type = UnityEngine.UI.Image.Type.Simple;
                borderImg.color = borderSteel;
                borderImg.raycastTarget = false;

                var portGo = new GameObject("PortraitImage");
                portGo.transform.SetParent(bodyGo.transform, false);
                var portRt = portGo.AddComponent<RectTransform>();
                portRt.anchorMin = Vector2.zero;
                portRt.anchorMax = Vector2.zero;
                portRt.pivot = new Vector2(0.5f, 0f);
                portRt.sizeDelta = new Vector2(192f, 192f);
                portRt.anchoredPosition = new Vector2(88f, -4f);
                var portImg = portGo.AddComponent<UnityEngine.UI.Image>();
                portImg.sprite = breakoutPortraits[Mathf.Min(i, breakoutPortraits.Length - 1)];
                portImg.preserveAspect = true;
                portImg.raycastTarget = false;

                // Right Compact Info Stack (x: 0.40..0.96)
                var nameLbl = MakeLabel(bodyGo.transform, "Name", new Vector2(0.54f, 0.68f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero, "羽啾", 15, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft, FontStyle.Bold);
                var roleTabRt = MakePanel(bodyGo.transform, "RolePill", new Vector2(0.40f, 0.68f), new Vector2(0.52f, 0.92f), Vector2.zero, Vector2.zero, Color.white, sprSlantedTag);
                var roleTabImg = roleTabRt.GetComponent<UnityEngine.UI.Image>();
                roleTabImg.type = UnityEngine.UI.Image.Type.Simple;
                var roleTabLbl = MakeLabel(roleTabRt, "RoleText", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, i < 2 ? "[前]" : "[后]", 12, i < 2 ? limeColor : borderCyan, TextAnchor.MiddleCenter, FontStyle.Bold);

                var badgeBarRt = MakePanel(bodyGo.transform, "BuffAndActBadges", new Vector2(0.40f, 0.96f), new Vector2(0.94f, 1.18f), Vector2.zero, Vector2.zero, Color.clear);
                var badgeBar = badgeBarRt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                badgeBar.spacing = 3f;
                badgeBar.childControlWidth = false;
                badgeBar.childControlHeight = true;
                badgeBar.childForceExpandWidth = false;
                badgeBar.childForceExpandHeight = true;

                UnityEngine.UI.Image MakeMicroBadge(string badgeName, string labelText, Color color, out UnityEngine.UI.Text badgeLabel)
                {
                    var badgeGo = new GameObject(badgeName);
                    badgeGo.transform.SetParent(badgeBarRt, false);
                    var badgeRt = badgeGo.AddComponent<RectTransform>();
                    badgeRt.sizeDelta = new Vector2(42f, 22f);
                    var badgeLayout = badgeGo.AddComponent<UnityEngine.UI.LayoutElement>();
                    badgeLayout.preferredWidth = 42f;
                    badgeLayout.preferredHeight = 22f;
                    var badgeImage = badgeGo.AddComponent<UnityEngine.UI.Image>();
                    badgeImage.sprite = sprSlantedTag;
                    badgeImage.type = UnityEngine.UI.Image.Type.Simple;
                    badgeImage.color = color;
                    badgeImage.raycastTarget = false;
                    badgeLabel = MakeLabel(badgeGo.transform, "Label", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, labelText, 12, inkDark, TextAnchor.MiddleCenter, FontStyle.Bold);
                    badgeGo.SetActive(false);
                    return badgeImage;
                }

                var actBadge = MakeMicroBadge("ActBadge", "ACT", limeColor, out _);
                var attackBadge = MakeMicroBadge("AttackBuffBadge", "攻↑", borderCyan, out var attackBadgeLbl);
                var defenseBadge = MakeMicroBadge("DefenseBuffBadge", "防↑", borderCyan, out var defenseBadgeLbl);
                var guardBadge = MakeMicroBadge("GuardBadge", "守", borderSteel, out var guardBadgeLbl);

                // HP Bar
                MakeLabel(bodyGo.transform, "HpTag", new Vector2(0.40f, 0.43f), new Vector2(0.54f, 0.63f), Vector2.zero, Vector2.zero, "HP", 12, Chu2uPalette.RadarSafeGreen, TextAnchor.MiddleLeft, FontStyle.Bold);
                var hpValLbl  = MakeLabel(bodyGo.transform, "HpVal", new Vector2(0.55f, 0.43f), new Vector2(0.95f, 0.63f), Vector2.zero, Vector2.zero, "136/136", 13, Chu2uPalette.UiTextLight, TextAnchor.MiddleRight, FontStyle.Bold);
                var hpFillImg = MakeSlantedBar(bodyGo.transform, "HpBar", new Vector2(0.40f, 0.34f), new Vector2(0.95f, 0.44f), Chu2uPalette.RadarSafeGreen, initialFill: 1f);

                // SP Bar
                MakeLabel(bodyGo.transform, "SpTag", new Vector2(0.40f, 0.17f), new Vector2(0.54f, 0.33f), Vector2.zero, Vector2.zero, "SP", 12, cyanSpColor, TextAnchor.MiddleLeft, FontStyle.Bold);
                var spValLbl  = MakeLabel(bodyGo.transform, "SpVal", new Vector2(0.55f, 0.17f), new Vector2(0.95f, 0.33f), Vector2.zero, Vector2.zero, "32/32", 12, new Color(0.82f, 0.94f, 1f, 1f), TextAnchor.MiddleRight);
                var spFillImg = MakeSlantedBar(bodyGo.transform, "SpBar", new Vector2(0.40f, 0.10f), new Vector2(0.95f, 0.18f), cyanSpColor, initialFill: 1f);

                // Mini CTB Gauge Bar at bottom of card
                var ctbFillImg = MakeSlantedBar(bodyGo.transform, "CtbBar", new Vector2(0.40f, 0.02f), new Vector2(0.95f, 0.072f), limeColor, initialFill: 0.5f);

                // Floating Bobbing "▼ 点击展开指令" Badge directly above active hero card!
                var ptrGo = new GameObject("CommandPointerCrest");
                ptrGo.transform.SetParent(bodyGo.transform, false);
                var ptrRt = ptrGo.AddComponent<RectTransform>();
                ptrRt.anchorMin = new Vector2(0.42f, 1.0f);
                ptrRt.anchorMax = new Vector2(0.95f, 1.0f);
                ptrRt.pivot = new Vector2(0.5f, 0f);
                ptrRt.sizeDelta = new Vector2(0f, 26f);
                ptrRt.anchoredPosition = new Vector2(0f, 30f);
                var ptrBg = ptrGo.AddComponent<UnityEngine.UI.Image>();
                ptrBg.sprite = sprSlantedTag;
                ptrBg.type = UnityEngine.UI.Image.Type.Simple;
                ptrBg.color = limeColor;
                ptrBg.raycastTarget = false;
                MakeLabel(ptrRt, "PtrText", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "点击指令 · [Space]普攻", 12, inkDark, TextAnchor.MiddleCenter, FontStyle.Bold);
                ptrGo.SetActive(false);

                allyCardRects[i]      = cardSlotRt;
                allyCardLiftRects[i]  = bodyRt;
                allyCmdPointers[i]    = ptrRt;
                allyCardButtons[i]    = cardBtn;
                allyCardBorders[i]    = borderImg;
                allyStatusPillImgs[i] = roleTabImg;
                allyStatusPillLbls[i] = roleTabLbl;
                allyPortraits[i]      = portImg;
                allyCardNames[i]      = nameLbl;
                allyCardHpStats[i]    = hpValLbl;
                allyCardSpStats[i]    = spValLbl;
                allyHpFills[i]        = hpFillImg;
                allySpFills[i]        = spFillImg;
                allyCtbFills[i]       = ctbFillImg;
                allyActBadges[i] = actBadge;
                allyAttackBadges[i] = attackBadge;
                allyDefenseBadges[i] = defenseBadge;
                allyGuardBadges[i] = guardBadge;
                allyAttackLabels[i] = attackBadgeLbl;
                allyDefenseLabels[i] = defenseBadgeLbl;
                allyGuardLabels[i] = guardBadgeLbl;
            }

            // 5.5 Bottom-left On-Demand Action Command Bar strictly ABOVE the 192px breakout portraits!
            var bottomActionBarRoot = MakePanel(battleOverlayGo.transform, "BottomOnDemandActionBar", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.10f, 0.56f), sprBadgePill);
            var actionBarRect = bottomActionBarRoot.GetComponent<RectTransform>();
            actionBarRect.anchorMin = Vector2.zero;
            actionBarRect.anchorMax = Vector2.zero;
            actionBarRect.pivot = Vector2.zero;
            actionBarRect.anchoredPosition = new Vector2(22f, 224f);
            actionBarRect.sizeDelta = new Vector2(296f, 368f);
            bottomActionBarRoot.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            var headerRt = MakePanel(bottomActionBarRoot.transform, "ActionHeader", new Vector2(0.035f, 0.885f), new Vector2(0.965f, 0.990f), Vector2.zero, Vector2.zero, Color.clear);
            var actActorIcon = MakeSpriteIcon(headerRt, "ActActorSmallIcon", smallPortraits[0], new Vector2(0f, 0.08f), new Vector2(0.18f, 0.92f), Vector2.zero, Vector2.zero, Color.white);
            var actorPromptLbl = MakeLabel(headerRt, "ActorPromptLabel", new Vector2(0.20f, 0.08f), new Vector2(1f, 0.92f), Vector2.zero, Vector2.zero, "【羽啾】行动指令", 14, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);

            var cmdRow = MakePanel(bottomActionBarRoot.transform, "VerticalCommandLadder", new Vector2(0.040f, 0.095f), new Vector2(0.960f, 0.875f), Vector2.zero, Vector2.zero, Color.clear);
            var cmdHl = cmdRow.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            cmdHl.spacing = 5f;
            cmdHl.childControlWidth = true;
            cmdHl.childControlHeight = true;
            cmdHl.childForceExpandWidth = true;
            cmdHl.childForceExpandHeight = false;

            var skillBtns = new UnityEngine.UI.Button[5];
            var skillLbls = new UnityEngine.UI.Text[5];
            for (int i = 0; i < 5; i++)
            {
                var sb = MakeButton(cmdRow, $"SkillBtn_{i}", $"[{i + 1}] Skill", new Color(0.14f, 0.19f, 0.28f, 0.92f), Chu2uPalette.UiTextLight, 12, 1f);
                skillBtns[i] = sb;
                skillLbls[i] = sb.GetComponentInChildren<UnityEngine.UI.Text>();
                skillLbls[i].alignment = TextAnchor.MiddleLeft;
                var slRt = skillLbls[i].rectTransform;
                slRt.offsetMin = new Vector2(18f, 1f);
                slRt.offsetMax = new Vector2(-12f, -1f);
                sb.GetComponent<UnityEngine.UI.Image>().sprite = sprSlantedButton;
                sb.GetComponent<UnityEngine.UI.Image>().type = UnityEngine.UI.Image.Type.Simple;
                var sLe = sb.GetComponent<UnityEngine.UI.LayoutElement>();
                sLe.minHeight = 26f;
                sLe.preferredHeight = 26f;
                sLe.flexibleHeight = 0f;
            }
            var guardBtn   = MakeButton(cmdRow, "BtnGuard",   "防御蓄力 (+4SP)", new Color(0.17f, 0.30f, 0.45f, 0.94f), Chu2uPalette.UiTextLight, 12, 1f, false, icoShield);
            var bagItemBtn = MakeButton(cmdRow, "BtnBagItem", "背包道具", new Color(0.20f, 0.36f, 0.28f, 0.94f), limeColor, 12, 1f);
            var fleeBtn    = MakeButton(cmdRow, "BtnFlee",    "撤退", new Color(0.42f, 0.18f, 0.24f, 0.94f), Chu2uPalette.UiTextLight, 12, 1f);
            var actionCancelBtn = MakeButton(cmdRow, "BtnActionCancel", "返回 (Esc)", new Color(0.22f, 0.26f, 0.36f, 0.94f), Chu2uPalette.UiTextLight, 12, 1f);
            foreach (var commandButton in new[] { guardBtn, bagItemBtn, fleeBtn, actionCancelBtn })
            {
                var commandImage = commandButton.GetComponent<UnityEngine.UI.Image>();
                commandImage.sprite = sprSlantedButton;
                commandImage.type = UnityEngine.UI.Image.Type.Simple;
                var cLe = commandButton.GetComponent<UnityEngine.UI.LayoutElement>();
                cLe.minHeight = 26f;
                cLe.preferredHeight = 26f;
                cLe.flexibleHeight = 0f;
                var lbl = commandButton.GetComponentInChildren<UnityEngine.UI.Text>();
                if (lbl != null && commandButton != guardBtn)
                {
                    lbl.alignment = TextAnchor.MiddleLeft;
                    lbl.rectTransform.offsetMin = new Vector2(18f, 1f);
                    lbl.rectTransform.offsetMax = new Vector2(-12f, -1f);
                }
            }
            var skillDescLbl = MakeLabel(bottomActionBarRoot.transform, "SkillDescLabel", new Vector2(0.045f, 0.015f), new Vector2(0.955f, 0.085f), Vector2.zero, Vector2.zero, "数字键 1–5 选技 · G 防御 · 右键/Esc 返回", 12, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);
            bottomActionBarRoot.gameObject.SetActive(false);

            // 5.6 Slim Floating Target-Pick Strip (Visible ONLY while selecting a 3D target!)
            var targetStripRoot = MakeSlantedCard(battleOverlayGo.transform, "FloatingTargetPickRibbon", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero, new Color(0.058f, 0.076f, 0.122f, 0.94f), limeColor);
            SetFixedRect(targetStripRoot, new Vector2(0.5f, 0f), new Vector2(920f, 52f), new Vector2(0f, 228f));
            targetStripRoot.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var targetPromptLbl = MakeLabel(targetStripRoot, "TargetPromptText", new Vector2(0.055f, 0f), new Vector2(0.72f, 1f), Vector2.zero, Vector2.zero, "点击 3D 目标释放技能", 13, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            var tgtBtnsHost = MakePanel(targetStripRoot, "TargetRibbonBtns", new Vector2(0.73f, 0.14f), new Vector2(0.955f, 0.86f), Vector2.zero, Vector2.zero, Color.clear);
            var tgtBtnsHl = tgtBtnsHost.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            tgtBtnsHl.spacing = 6f;
            tgtBtnsHl.childControlWidth = true; tgtBtnsHl.childControlHeight = true; tgtBtnsHl.childForceExpandWidth = true; tgtBtnsHl.childForceExpandHeight = true;
            var confirmBtn      = MakeButton(tgtBtnsHost, "BtnConfirmAction", "确认释放", new Color(0.28f, 0.48f, 0.24f, 0.98f), Chu2uPalette.UiTextLight, 13, 1.15f, false, icoSword);
            var targetCancelBtn = MakeButton(tgtBtnsHost, "BtnTargetCancel",  "返回选技", new Color(0.24f, 0.28f, 0.38f, 0.98f), Chu2uPalette.UiTextLight, 13, 0.95f);
            targetStripRoot.gameObject.SetActive(false);

            // 5.7 Center-Screen Chamfered Victory / Defeat Overlay (x: 0.28..0.72, y: 0.34..0.62)
            var outcomeRoot = MakePanel(battleOverlayGo.transform, "OutcomePanelRoot", new Vector2(0.28f, 0.34f), new Vector2(0.72f, 0.62f), Vector2.zero, Vector2.zero, limeColor, sprChamfer);
            SetFixedRect(outcomeRoot, new Vector2(0.5f, 0.5f), new Vector2(820f, 300f), Vector2.zero);
            var outcomeInner = MakePanel(outcomeRoot, "OutcomeInner", Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), new Color(0.068f, 0.088f, 0.142f, 0.97f), sprChamfer);
            var outTitlePill = MakePanel(outcomeInner, "OutcomeTopPill", new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero, limeColor, sprBadgePill);
            MakeSpriteIcon(outTitlePill, "OutAlienIcon", sprAlienCat, new Vector2(0.02f, 0.08f), new Vector2(0.09f, 0.92f), Vector2.zero, Vector2.zero, Color.white);
            MakeLabel(outTitlePill, "OutBanner", new Vector2(0.10f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero, "CHU2U OS // 异常电波扫荡报告", 15, inkDark, TextAnchor.MiddleLeft, FontStyle.Bold);
            var outcomeSummaryLbl = MakeLabel(outcomeInner, "OutcomeSummaryText", new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.78f), Vector2.zero, Vector2.zero, "★ 战斗胜利！", 20, limeColor, TextAnchor.MiddleCenter);
            var retRow = MakePanel(outcomeInner, "ReturnBtnRow", new Vector2(0.20f, 0.09f), new Vector2(0.80f, 0.30f), Vector2.zero, Vector2.zero, Color.clear);
            var retHl = retRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            retHl.childControlWidth = true; retHl.childControlHeight = true; retHl.childForceExpandWidth = true; retHl.childForceExpandHeight = true;
            var returnBtn = MakeButton(retRow, "BtnReturnToDungeon", "返回迷宫探索 (Space / Enter)", limeColor, inkDark, 17, 1f);
            outcomeRoot.gameObject.SetActive(false);

            battleOverlayGo.SetActive(false);

            // =========================================================================
            // 6. SHARED PARTY & BAG MODAL (Accessible in Exploration & Battle! Uses Full 256x256 Portraits!)
            // =========================================================================
            var partyModalDimmer = MakePanel(canvasGo.transform, "SharedPartyBagModal", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.06f, 0.68f));
            partyModalDimmer.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            var partyWin = MakeBorderedWell(partyModalDimmer, "PartyModalWindow", new Vector2(0.10f, 0.09f), new Vector2(0.90f, 0.91f), Vector2.zero, Vector2.zero, new Color(0.062f, 0.080f, 0.128f, 0.98f), limeColor);
            SetFixedRect(partyWin, new Vector2(0.5f, 0.5f), new Vector2(1460f, 840f), Vector2.zero);
            var partyTopBar = MakePanel(partyWin, "PartyTopBar", new Vector2(0f, 0.90f), new Vector2(1f, 1f), new Vector2(3f, 0f), new Vector2(-3f, -3f), limeColor, sprTitlebar);
            MakeSpriteIcon(partyTopBar, "PartyAlienIcon", sprAlienCat, new Vector2(0.012f, 0.14f), new Vector2(0.055f, 0.86f), Vector2.zero, Vector2.zero, Color.white);
            MakeLabel(partyTopBar, "PartyTitle", new Vector2(0.062f, 0f), new Vector2(0.45f, 1f), Vector2.zero, Vector2.zero, "CHU2U OS // 队伍编成与行囊整备", 18, inkDark, TextAnchor.MiddleLeft, FontStyle.Bold);

            var modalTabsRow = MakePanel(partyTopBar, "PartyModalTabs", new Vector2(0.56f, 0.12f), new Vector2(0.988f, 0.88f), Vector2.zero, Vector2.zero, Color.clear);
            var mTabsHl = modalTabsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            mTabsHl.spacing = 8f;
            mTabsHl.childControlWidth = true; mTabsHl.childControlHeight = true; mTabsHl.childForceExpandWidth = true; mTabsHl.childForceExpandHeight = true;
            var tabRosterBtn = MakeButton(modalTabsRow, "TabRoster", "队伍与主控", new Color(0.14f, 0.19f, 0.27f, 1f), Chu2uPalette.UiTextLight, 14, 1.15f);
            var tabBagBtn    = MakeButton(modalTabsRow, "TabBag",    "背包道具",   new Color(0.14f, 0.19f, 0.27f, 1f), Chu2uPalette.UiTextLight, 14, 1.05f);
            var modalCloseBtn = MakeButton(modalTabsRow, "BtnModalClose", "关闭 (Esc)", new Color(0.36f, 0.17f, 0.22f, 1f), Chu2uPalette.UiTextLight, 14, 0.90f);

            var modalContextLbl  = MakeLabel(partyWin, "ModalContextText",  new Vector2(0.02f, 0.835f), new Vector2(0.98f, 0.892f), Vector2.zero, Vector2.zero, "探索整备 · 切换带队角色", 14, new Color(0.76f, 0.88f, 0.98f, 1f), TextAnchor.MiddleLeft);
            var modalFeedbackLbl = MakeLabel(partyWin, "ModalFeedbackText", new Vector2(0.02f, 0.015f), new Vector2(0.98f, 0.072f), Vector2.zero, Vector2.zero, string.Empty, 14, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);

            // 6A. Roster Tab (4 Full-Portrait 256x256 Cards + Support Footer)
            var rosterTabRoot = MakePanel(partyWin, "RosterTabRoot", new Vector2(0.02f, 0.082f), new Vector2(0.98f, 0.830f), Vector2.zero, Vector2.zero, Color.clear);
            var rosterCardsRow = MakePanel(rosterTabRoot, "RosterCardsRow", new Vector2(0f, 0.12f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, Color.clear);
            var rHl = rosterCardsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            rHl.spacing = 14f;
            rHl.childControlWidth = true; rHl.childControlHeight = true; rHl.childForceExpandWidth = true; rHl.childForceExpandHeight = true;

            var rosterFullPorts = new UnityEngine.UI.Image[4];
            var rosterNames     = new UnityEngine.UI.Text[4];
            var rosterStats     = new UnityEngine.UI.Text[4];
            var rosterHpFills   = new UnityEngine.UI.Image[4];
            var rosterSpFills   = new UnityEngine.UI.Image[4];
            var rosterLeadBtns  = new UnityEngine.UI.Button[4];
            var rosterLeadLbls  = new UnityEngine.UI.Text[4];
            var rosterBorders   = new UnityEngine.UI.Image[4];

            for (int i = 0; i < 4; i++)
            {
                var rCardGo = new GameObject($"RosterFullCard_{i}");
                rCardGo.transform.SetParent(rosterCardsRow, false);
                rCardGo.AddComponent<RectTransform>();
                var rLe = rCardGo.AddComponent<UnityEngine.UI.LayoutElement>();
                rLe.minWidth = 0f; rLe.preferredWidth = 0f; rLe.flexibleWidth = 1f; rLe.flexibleHeight = 1f;
                var rBg = rCardGo.AddComponent<UnityEngine.UI.Image>();
                rBg.sprite = sprBadgePill;
                rBg.type = UnityEngine.UI.Image.Type.Sliced;
                rBg.color = new Color(0.078f, 0.100f, 0.155f, 0.96f);

                // Large Full (256x256) portrait nested inside bounded upper slot of the fixed-size modal card!
                var pSlot = MakePanel(rCardGo.transform, "FullPortraitSlot", new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.96f), Vector2.zero, Vector2.zero, Color.clear);
                var pFrame = MakeBorderedWell(pSlot, "FullPortraitWell", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.048f, 0.062f, 0.098f, 0.98f), borderSteel);
                var fullPortraitAspect = pFrame.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
                fullPortraitAspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
                fullPortraitAspect.aspectRatio = 1f;
                rosterFullPorts[i] = MakeSpriteIcon(pFrame, "FullPortrait", fullPortraits[i], new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero, Color.white, preserveAspect: true);

                rosterNames[i] = MakeLabel(rCardGo.transform, "RName", new Vector2(0.06f, 0.35f), new Vector2(0.94f, 0.43f), Vector2.zero, Vector2.zero, "羽啾 [前排]", 16, Chu2uPalette.UiTextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
                rosterHpFills[i] = MakeSlantedBar(rCardGo.transform, "RHpBar", new Vector2(0.08f, 0.295f), new Vector2(0.92f, 0.340f), Chu2uPalette.RadarSafeGreen, 1f);
                rosterSpFills[i] = MakeSlantedBar(rCardGo.transform, "RSpBar", new Vector2(0.08f, 0.245f), new Vector2(0.92f, 0.285f), cyanSpColor, 1f);
                rosterStats[i] = MakeLabel(rCardGo.transform, "RStats", new Vector2(0.06f, 0.125f), new Vector2(0.94f, 0.240f), Vector2.zero, Vector2.zero, "HP · SP · 攻/防/速", 12, new Color(0.84f, 0.90f, 0.98f, 1f), TextAnchor.MiddleCenter);

                var leadBtnHost = MakePanel(rCardGo.transform, "LeadBtnHost", new Vector2(0.10f, 0.025f), new Vector2(0.90f, 0.115f), Vector2.zero, Vector2.zero, Color.clear);
                var lbHl = leadBtnHost.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                lbHl.childControlWidth = true; lbHl.childControlHeight = true; lbHl.childForceExpandWidth = true; lbHl.childForceExpandHeight = true;
                rosterLeadBtns[i] = MakeButton(leadBtnHost, $"BtnSetLead_{i}", "设为主控角色", new Color(0.20f, 0.28f, 0.38f, 0.98f), Chu2uPalette.UiTextLight, 13, 1f);
                rosterLeadLbls[i] = rosterLeadBtns[i].GetComponentInChildren<UnityEngine.UI.Text>();

                var rbGo = new GameObject("RosterBorder");
                rbGo.transform.SetParent(rCardGo.transform, false);
                var rbRt = rbGo.AddComponent<RectTransform>();
                rbRt.anchorMin = Vector2.zero; rbRt.anchorMax = Vector2.one;
                rbRt.offsetMin = Vector2.zero; rbRt.offsetMax = Vector2.zero;
                rosterBorders[i] = rbGo.AddComponent<UnityEngine.UI.Image>();
                rosterBorders[i].sprite = sprCardBorder;
                rosterBorders[i].type = UnityEngine.UI.Image.Type.Sliced;
                rosterBorders[i].color = borderSteel;
                rosterBorders[i].raycastTarget = false;
            }

            var supportFooterWell = MakeBorderedWell(rosterTabRoot, "SupportFooterWell", new Vector2(0f, 0f), new Vector2(1f, 0.095f), Vector2.zero, Vector2.zero, new Color(0.050f, 0.066f, 0.105f, 0.95f), borderSteel);
            var rosterSupportFooterLbl = MakeLabel(supportFooterWell, "SupportFooterTxt", new Vector2(0.02f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero, "隐藏支援位 (2/4)：...", 13, new Color(0.84f, 0.80f, 0.98f, 1f), TextAnchor.MiddleLeft);

            // 6B. Bag Tab (Ally Target Row + 3 Consumable Rows)
            var bagTabRoot = MakePanel(partyWin, "BagTabRoot", new Vector2(0.02f, 0.082f), new Vector2(0.98f, 0.830f), Vector2.zero, Vector2.zero, Color.clear);
            MakeLabel(bagTabRoot, "BagTargetTitle", new Vector2(0f, 0.91f), new Vector2(1f, 0.99f), Vector2.zero, Vector2.zero, "1. 选择道具作用目标队友（群体道具对全队生效）：", 14, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            var bagTgtRow = MakePanel(bagTabRoot, "BagTargetRow", new Vector2(0f, 0.74f), new Vector2(1f, 0.90f), Vector2.zero, Vector2.zero, Color.clear);
            var btHl = bagTgtRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            btHl.spacing = 10f;
            btHl.childControlWidth = true; btHl.childControlHeight = true; btHl.childForceExpandWidth = true; btHl.childForceExpandHeight = true;
            var bagTgtBtns = new UnityEngine.UI.Button[4];
            var bagTgtLbls = new UnityEngine.UI.Text[4];
            for (int i = 0; i < 4; i++)
            {
                bagTgtBtns[i] = MakeButton(bagTgtRow, $"BagTgtBtn_{i}", $"队友 {i + 1}", btnDark, Chu2uPalette.UiTextLight, 13, 1f);
                bagTgtLbls[i] = bagTgtBtns[i].GetComponentInChildren<UnityEngine.UI.Text>();
            }

            MakeLabel(bagTabRoot, "BagItemListTitle", new Vector2(0f, 0.64f), new Vector2(1f, 0.72f), Vector2.zero, Vector2.zero, "2. 点击「使用」消耗背包道具：", 14, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            var bagItemNames = new UnityEngine.UI.Text[3];
            var bagItemDescs = new UnityEngine.UI.Text[3];
            var bagItemUseBtns = new UnityEngine.UI.Button[3];
            var bagItemUseLbls = new UnityEngine.UI.Text[3];
            for (int i = 0; i < 3; i++)
            {
                float y1 = 0.62f - i * 0.205f;
                float y0 = y1 - 0.180f;
                var rowWell = MakeBorderedWell(bagTabRoot, $"BagItemRow_{i}", new Vector2(0f, y0), new Vector2(1f, y1), Vector2.zero, Vector2.zero, new Color(0.072f, 0.094f, 0.145f, 0.96f), borderSteel);
                bagItemNames[i] = MakeLabel(rowWell, "ItemName", new Vector2(0.025f, 0.50f), new Vector2(0.76f, 0.94f), Vector2.zero, Vector2.zero, "荧光薄荷糖 ×3", 16, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);
                bagItemDescs[i] = MakeLabel(rowWell, "ItemDesc", new Vector2(0.025f, 0.08f), new Vector2(0.76f, 0.50f), Vector2.zero, Vector2.zero, "回复目标队友 45 HP", 13, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);
                var useHost = MakePanel(rowWell, "UseBtnHost", new Vector2(0.79f, 0.18f), new Vector2(0.975f, 0.82f), Vector2.zero, Vector2.zero, Color.clear);
                var uHl = useHost.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                uHl.childControlWidth = true; uHl.childControlHeight = true; uHl.childForceExpandWidth = true; uHl.childForceExpandHeight = true;
                bagItemUseBtns[i] = MakeButton(useHost, $"BtnUseItem_{i}", "使用", new Color(0.28f, 0.46f, 0.24f, 0.98f), Chu2uPalette.UiTextLight, 15, 1f);
                bagItemUseLbls[i] = bagItemUseBtns[i].GetComponentInChildren<UnityEngine.UI.Text>();
            }
            bagTabRoot.gameObject.SetActive(false);
            partyModalDimmer.gameObject.SetActive(false);

            // Orthographic world camera. The overlay canvas composites its overscanned texture below the HD HUD.
            var pixelCamGo = new GameObject("Main Camera (FixedOriginPixel)");
            pixelCamGo.tag = "MainCamera";
            var cam = pixelCamGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.20f, 1f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.depth = -1;
            var pixelCam = pixelCamGo.AddComponent<FixedOriginPixelCamera>();
            pixelCamGo.AddComponent<PixelTransformManager>().includeSceneNodes = true;
            sunGo.AddComponent<DirectionalShadowSnapper>().worldCamera = cam;
            pixelCam.Configure(
                heroGo.transform,
                rawImg,
                new Vector3(-2.77f, 8.27f, -11.10f),
                new Vector3(34f, 14f, 0f),
                viewportShader: AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/Shaders/Chu2u_PixelViewportDisplay.shader")
            );

            // Player Controller + Lead Hero 3D Swap Prefabs + Battle Stage + Battle Flow + HUD Wiring
            var controller = presenterGo.AddComponent<DungeonPlayerController>();
            controller.Configure(presenter, heroGo.transform, pixelCam);
            controller.ConfigureLeadHeroPrefabs(
                AssetDatabase.LoadAssetAtPath<GameObject>(Chu2uPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatGreenPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatBluePrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatYellowPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(KomatsuPrefab)
            );

            var battleStage = presenterGo.AddComponent<BattleStagePresenter>();
            battleStage.ConfigureAssets(
                AssetDatabase.LoadAssetAtPath<GameObject>(Chu2uPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatGreenPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatBluePrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatPurplePrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatRedPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatYellowPrefab),
                LoadMat("M_Env_F1_OfficeTerrazzo"),
                LoadMat("M_Env_WallLight"),
                LoadMat("M_Env_WallTrimBlue"),
                LoadMat("M_Env_WallCapDark"),
                LoadMat("M_Env_SignalGreen"),
                LoadMat("M_Prop_ChestGold"),
                LoadMat("M_Env_ExploredFogGrey"),
                LoadMat("M_Env_F1_OfficeTerrazzo")
            );
            battleStage.ConfigureGhostMaterial(LoadMat("M_CosmicCat_V2_GhostWave"));
            battleStage.ConfigureViridisTerrain(LoadMat("M_Env_F2A_SteppingStones"), LoadMat("M_Env_F2B_LabEpoxy"));
            var battleFlow = presenterGo.AddComponent<BattleFlowController>();
            battleFlow.Configure(controller, presenter, battleStage, pixelCam, heroGo.transform);

            mapBoard.Configure(controller, mapRawImg, playerArrowRt, foeBlipRt, wanderingBlipRts);
            mapBoard.ConfigureMinimapMirror(miniRawImg, miniPlayerArrowRt, miniFoeBlipRt, miniWanderingRts);

            var hud = canvasGo.AddComponent<DungeonExplorationHud>();
            hud.ConfigureAll(
                controller, pixelCam, mapBoard,
                headerTxt, telemetryTxt, hoverInfoTxt, toastTxt,
                radarOrbImg, radarFillImg, radarTierTxt,
                toolBrushBtn, toolWallBtn, toolPinBtn, toolMemoBtn,
                brushPanel.gameObject, wallPanel.gameObject, pinPanel.gameObject, memoPanel.gameObject,
                brushButtons, pinButtons,
                memoInput, memoSaveBtn, memoClearBtn, presetBtns, presetStrings,
                autoMapBtn, autoMapLbl, undoBtn, redoBtn, clearBtn
            );
            hud.ConfigureCollapsibleMinimap(
                viewRect,
                viewBezelGo,
                rightPanelGo,
                miniDockRt.gameObject,
                floatingToastRt.gameObject,
                floatingToastLbl,
                miniExpandBtn,
                miniCanvasBtn,
                expCollapseBtn,
                miniFloorBtn,
                expFloorBtn,
                miniFloorLbl,
                miniOrbImg,
                miniRadarFillImg,
                miniRadarTxt
            );

            var partyMenu = canvasGo.AddComponent<PartyMenuController>();
            partyMenu.Configure(
                controller, battleFlow,
                expPartyDock.gameObject, expPartyBtn, expLeadIcon, expLeadName, expBagCnt,
                partyModalDimmer.gameObject, tabRosterBtn, tabBagBtn, modalCloseBtn, modalContextLbl, modalFeedbackLbl,
                rosterTabRoot.gameObject, bagTabRoot.gameObject,
                rosterFullPorts, rosterNames, rosterStats, rosterHpFills, rosterSpFills, rosterLeadBtns, rosterLeadLbls, rosterBorders, rosterSupportFooterLbl,
                bagTgtBtns, bagTgtLbls, bagItemNames, bagItemDescs, bagItemUseBtns, bagItemUseLbls,
                fullPortraits, smallPortraits
            );

            var battleHud = canvasGo.AddComponent<BattleHudController>();
            battleHud.ConfigureModernBattleHud(
                battleFlow, hud, partyMenu,
                viewRect, viewBezelGo, rightPanelGo, battleOverlayGo,
                ctbChipRects, ctbChipRims, ctbChipPorts,
                logToggleBtn, logBadgeLbl, fadingQueueLabels, fadingQueueGroups, historyDrawer.gameObject, historyDrawerTxt, historyCloseBtn,
                compactWaveActionLbl, detailsToggleBtn, detailsToggleLbl, battlePartyBtn, detailsDrawer.gameObject, bTitleTxt, bFormTxt, hiddenSupportLbl, enemyWaveSumLbl,
                bottomPartyBarRoot.gameObject, bottomPartyBarTriggerBtn,
                allyCardRects, allyCardLiftRects, allyCmdPointers, allyCardButtons, allyCardBorders, allyStatusPillImgs, allyStatusPillLbls, allyPortraits, allyCardNames, allyCardHpStats, allyCardSpStats, allyHpFills, allySpFills, allyCtbFills,
                allyActBadges, allyAttackBadges, allyDefenseBadges, allyGuardBadges, allyAttackLabels, allyDefenseLabels, allyGuardLabels,
                bottomActionBarRoot.gameObject, actActorIcon, actorPromptLbl, skillDescLbl, skillBtns, skillLbls, guardBtn, bagItemBtn, fleeBtn, actionCancelBtn,
                targetStripRoot.gameObject, targetPromptLbl, confirmBtn, targetCancelBtn,
                outcomeRoot.gameObject, outcomeSummaryLbl, returnBtn,
                midPortraits, smallPortraits, breakoutPortraits
            );

            // Pre-build initial EditMode visual preview so opening the scene immediately displays the 20x20 atrium with HDR sky & spherical Bayer fade
            presenter.SetExploreCameraYaw(pixelCam.ExploreYawDegrees);
            presenter.ConfigureSphereDitherTrackers(heroGo.transform, pixelCamGo.transform);
            presenter.InitializeFloor();
            pixelCam.SnapCameraNow(instant: true);
            presenter.PushGlobalSphereDitherUniforms();

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ScenePath)));
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        /// <summary>
        /// Headless CLI entry point (-executeMethod Chu2uDungeon.Editor.DungeonFloor01Builder.BatchRebuildAndBuildWebGL)
        /// Rebuilds both floors and their assets, validates custom shaders and materials, then builds WebGL.
        /// </summary>
        public static void BatchRebuildAndBuildWebGL()
        {
            RebuildFloorsAndScene();
            WebOptimizer.EnforceCrispPixelArtUrpAssets();

            string[] shaderPaths =
            {
                "Assets/_Project/Art/Shaders/Chu2u_PixelToonLit.shader",
                "Assets/_Project/Art/Shaders/Chu2u_PixelToonWallLit.shader",
                "Assets/_Project/Art/Shaders/Chu2u_PixelCutoutLit.shader",
                "Assets/_Project/Art/Shaders/Chu2u_PixelDecalTransparent.shader",
                "Assets/_Project/Art/Shaders/Chu2u_HdrAtmosphereSkybox.shader",
                "Assets/_Project/Art/Shaders/Chu2u_CosmicJelly.shader",
                "Assets/_Project/Art/Shaders/Chu2u_CosmicCatPixelLab.shader",
                "Assets/_Project/Art/Shaders/Chu2u_PixelOutlineComposite.shader",
                "Assets/_Project/Art/Shaders/Chu2u_PixelViewportDisplay.shader",
                "Assets/_Project/Art/Shaders/Chu2u_PixelFacePlate.shader"
            };
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            PixelStabilityLabBuilder.CheckShaders();
            var shaderErrors = new List<string>();
            foreach (string path in shaderPaths)
            {
                Shader sh = AssetDatabase.LoadAssetAtPath<Shader>(path);
                if (sh == null)
                {
                    shaderErrors.Add(path);
                    continue;
                }
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    var compileMaterial = new Material(sh);
                    try
                    {
                        for (int pass = 0; pass < compileMaterial.passCount; pass++)
                            ShaderUtil.CompilePass(compileMaterial, pass, forceSync: true);
                    }
                    finally { UnityEngine.Object.DestroyImmediate(compileMaterial); }
                }

                if (ShaderUtil.ShaderHasError(sh))
                {
                    shaderErrors.Add(path);
                    foreach (var m in ShaderUtil.GetShaderMessages(sh))
                    {
                        if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                            Debug.LogError($"[ShaderErr] {sh.name} L{m.line}: {m.message}");
                    }
                }
            }

            var materialErrors = new List<string>();
            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in activeScene.GetRootGameObjects()) CheckRenderers(root, activeScene.path);
            CheckMaterial(RenderSettings.skybox, "Scene skybox");

            // Validate generated prefab dependencies as well as prefabs hidden or unused in the initial view.
            var prefabPaths = new HashSet<string>(AssetDatabase.GetDependencies(ScenePath, true));
            prefabPaths.UnionWith(new[] { Chu2uPrefab, KomatsuPrefab, CatGreenPrefab, CatBluePrefab, CatPurplePrefab, CatRedPrefab, CatYellowPrefab, GhostCatPrefab });
            foreach (string directory in new[] { Chu2uScenePropsBuilder.F0F1PropDir, Chu2uScenePropsBuilder.ViridisPropDir,
                         Chu2uDungeonModulesBuilder.ViridisModuleDir })
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { directory }))
                    prefabPaths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }
            foreach (string path in prefabPaths)
            {
                if (!path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase)) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) materialErrors.Add($"Missing prefab: {path}");
                else CheckRenderers(prefab, path);
            }

            foreach (var pair in Chu2uScenePropsBuilder.GetMaterials()) CheckMaterial(pair.Value, pair.Key);
            foreach (string characterMaterial in new[] { "M_Chu2u_Chibi_V2", "M_CosmicCat_V2_Green", "M_CosmicCat_V2_Blue",
                         "M_CosmicCat_V2_Purple", "M_CosmicCat_V2_Red", "M_CosmicCat_V2_Yellow", "M_CosmicCat_V2_GhostWave" })
                CheckMaterial(AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{characterMaterial}.mat"), characterMaterial);

            Debug.Log($"[BatchBuild] Floors=2 ShaderErrors={shaderErrors.Count} MaterialErrors={materialErrors.Count}");
            if (shaderErrors.Count > 0 || materialErrors.Count > 0)
                throw new System.InvalidOperationException($"Build validation failed. Shaders=[{string.Join(", ", shaderErrors)}] Materials=[{string.Join(", ", materialErrors)}]");

            WebOptimizer.BuildWebGL();
            Debug.Log("[BatchBuild] WebGL build completed cleanly!");

            void CheckRenderers(GameObject root, string owner)
            {
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials = renderer.sharedMaterials;
                    if (materials.Length == 0) materialErrors.Add($"{owner}/{renderer.name}: empty materials");
                    foreach (var material in materials) CheckMaterial(material, $"{owner}/{renderer.name}");
                }
            }

            void CheckMaterial(Material material, string owner)
            {
                if (material == null || material.shader == null || material.shader.name == "Hidden/InternalErrorShader" ||
                    ShaderUtil.ShaderHasError(material.shader))
                    materialErrors.Add($"{owner}: missing or invalid material");
            }
        }
    }
}
