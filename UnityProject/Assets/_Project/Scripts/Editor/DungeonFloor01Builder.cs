using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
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
        private const string ScenePath      = "Assets/_Project/Scenes/DungeonFloor01.unity";
        private const string VolumePath     = "Assets/_Project/Data/VP_ArtSandbox_Global.asset";
        private const string MatDir         = "Assets/_Project/Art/Palettes";
        private const string Chu2uPrefab     = "Assets/_Project/Prefabs/Characters/PF_Unit_Chu2u.prefab";
        private const string CatGreenPrefab  = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Green.prefab";
        private const string CatBluePrefab   = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Blue.prefab";
        private const string CatPurplePrefab = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Purple.prefab";
        private const string CatRedPrefab    = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Red.prefab";
        private const string CatYellowPrefab = "Assets/_Project/Prefabs/Companions/PF_Mascot_CosmicCat_Yellow.prefab";
        private const string FoeCatPrefab    = CatRedPrefab;
        private const string PortraitDir     = "Assets/_Project/Art/UI/Portraits";
        private const string BundledFontPath = "Assets/_Project/Art/Fonts/NotoSansSC-Medium-Subset.ttf";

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
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        [MenuItem("Chu2uDungeon/M1/Build Floor 01 Asset & Scene")]
        public static void BuildAll()
        {
            ArtSandboxBuilder.BuildAll();
            var asset = CreateOrUpdateFloor01Asset();
            BuildFloor01Scene(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DungeonFloor01Builder] Built Floor01_SignalAtrium.asset and DungeonFloor01.unity.");
        }

        [MenuItem("Chu2uDungeon/M3/Rebuild Floor 01 Scene (Exploration + Map + Battle)")]
        public static void RebuildSceneFromExistingAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(FloorAssetPath);
            if (asset == null) asset = CreateOrUpdateFloor01Asset();
            BuildFloor01Scene(asset);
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

            asset.FloorDisplayName = "1F · 异常信号中庭";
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
            SetProp(17, 18, DungeonPropKind.StairsDown,    "前往 2F 屋顶信号塔核心");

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

        private static void BuildFloor01Scene(DungeonFloorAsset asset)
        {
            string assetPath = asset != null ? AssetDatabase.GetAssetPath(asset) : FloorAssetPath;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!string.IsNullOrEmpty(assetPath))
            {
                asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(assetPath);
            }

            Material LoadMat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");

            // Build standardized modular dungeon prefabs (with sockets!), multi-scale pixel textures & outer HDR Skybox!
            Chu2uDungeonModulesBuilder.BuildAll();
            Material hdrSky = Chu2uDungeonModulesBuilder.EnsureHdrAtmosphereSkyMaterial();

            // Outer HDR atmospheric sky dome + balanced ambient lighting
            RenderSettings.skybox = hdrSky != null ? hdrSky : LoadMat("M_Chu2u_SkyGradient");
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
            var snapper = sunGo.AddComponent<DirectionalShadowSnapper>();
            snapper.ApplyStableShadowSettings();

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
            GameObject LoadModulePrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Chu2uDungeonModulesBuilder.ModuleDir}/{name}.prefab");
            GameObject LoadPropPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Chu2uDungeonModulesBuilder.PropDir}/{name}.prefab");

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
            Sprite sprBarTrack    = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Bar_SlantedTrack.png");
            Sprite sprBarFill     = Chu2uUiSkinGenerator.LoadSkinSprite("UI_Bar_SlantedFill.png");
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
            scaler.matchWidthOrHeight = 0.5f;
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
                lbl.fontSize = fontSize;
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
                trackImg.sprite = sprBarTrack;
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
            var headerTxt = MakeLabel(osTitlebar, "HeaderText", new Vector2(0.074f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero, "1F · 危险度 Lv.1", 18, inkDark, TextAnchor.MiddleLeft, FontStyle.Bold);
            MakeSpriteIcon(osTitlebar, "CheckerAccent", sprChecker, new Vector2(0.62f, 0.08f), new Vector2(0.79f, 0.92f), Vector2.zero, Vector2.zero, Color.white, preserveAspect: false);

            var expTopActionRow = MakePanel(osTitlebar, "ExpandedTopActionRow", new Vector2(0.81f, 0.12f), new Vector2(0.988f, 0.88f), Vector2.zero, Vector2.zero, Color.clear);
            var expTopHl = expTopActionRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            expTopHl.spacing = 5f;
            expTopHl.childControlWidth = true; expTopHl.childControlHeight = true; expTopHl.childForceExpandWidth = true; expTopHl.childForceExpandHeight = true;
            var expFloorBtn    = MakeIconButton(expTopActionRow, "BtnExpandedFloorLayers", icoFloorLayers, new Color(0.11f, 0.14f, 0.20f, 0.92f), limeColor, 1f, "楼层切换（预留槽位：当前 1F）", false, 0.16f);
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
            MakeLabel(mapSquareRt, "RulerCornerMark", new Vector2(0f, 1f - rulerFrac), new Vector2(rulerFrac, 1f), Vector2.zero, Vector2.zero, "◆", 10, limeColor, TextAnchor.MiddleCenter);

            float colStep = (1f - rulerFrac) / mapCols;
            float rowStep = (1f - rulerFrac) / mapRows;
            int rulerFontSize = mapCols >= 18 ? 10 : 12;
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
            miniDockRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = true; // Prevent click-through to 3D floor!

            // Top Action Bar (Luminous Alien-Cat Badge + Floor/Danger Tag | Clean Horizontal Icon Button Strip!)
            var miniTopBar = MakePanel(miniDockRt, "MinimapTopActionBar", new Vector2(0.025f, 0.855f), new Vector2(0.975f, 0.978f), Vector2.zero, Vector2.zero, new Color(0.085f, 0.112f, 0.168f, 0.92f), sprBadgePill);
            var miniLogoPill = MakePanel(miniTopBar, "MiniAlienBadge", new Vector2(0.018f, 0.12f), new Vector2(0.125f, 0.88f), Vector2.zero, Vector2.zero, limeColor, sprBadgePill);
            MakeSpriteIcon(miniLogoPill, "MiniAlienIcon", sprAlienCat, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero, Color.white);
            var miniFloorLbl = MakeLabel(miniTopBar, "MinimapFloorLabel", new Vector2(0.14f, 0f), new Vector2(0.64f, 1f), Vector2.zero, Vector2.zero, "1F · 危险度 Lv.1", 14, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft, FontStyle.Bold);

            var miniActionRow = MakePanel(miniTopBar, "MinimapActionButtons", new Vector2(0.65f, 0.10f), new Vector2(0.98f, 0.90f), Vector2.zero, Vector2.zero, Color.clear);
            var miniActHl = miniActionRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            miniActHl.spacing = 4f;
            miniActHl.childControlWidth = true;
            miniActHl.childControlHeight = true;
            miniActHl.childForceExpandWidth = true;
            miniActHl.childForceExpandHeight = true;
            var miniFloorBtn  = MakeIconButton(miniActionRow, "BtnMiniFloorLayers", icoFloorLayers, new Color(0.15f, 0.20f, 0.29f, 0.96f), Chu2uPalette.UiTextLight, 1f, "楼层切换（预留槽位）", false, 0.16f);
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
            MakePanel(floatingToastRt, "FloatAccentBar", new Vector2(0f, 0.14f), new Vector2(0f, 0.86f), new Vector2(5f, 0f), new Vector2(10f, 0f), limeColor, sprBadgePill);
            var floatingToastLbl = MakeLabel(floatingToastRt, "FloatingToastText", new Vector2(0f, 0.40f), new Vector2(1f, 0.96f), new Vector2(20f, 0f), new Vector2(-14f, 0f),
                "探索模式 · 按 [M] 展开手绘地图", 15, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);
            MakeLabel(floatingToastRt, "FloatingKeyHint", new Vector2(0f, 0.04f), new Vector2(1f, 0.44f), new Vector2(20f, 0f), new Vector2(-14f, 0f),
                "左键点击地板寻路 · 右键拖动 90° 转视角 · WASD 移动 · F 交互 · M 悬浮地图 · B 战斗测试", 11, new Color(0.68f, 0.80f, 0.92f, 0.88f), TextAnchor.MiddleLeft);

            // =========================================================================
            // 5. FULL-VIEWPORT NIPPON ICHI (GALLERIA x DISGAEA 7) x CHU2U BATTLE HUD
            //    - Top-Left: Glowing Wave Medallion (Refrain Reinforce style!)
            //    - Top-Center: Sleek Single-Band Battle Prompt & Fading Log Ribbon
            //    - Top-Right: Compact Pact / Formation & Hidden Support Banner
            //    - Left: Frameless Floating Pointed Command Blades (slide +14px right on select!)
            //    - Bottom-Center: 4 Full-Bleed Hero Portrait Cards + Hanging Vanguard/Rearguard Tabs + Bobbing COMMAND Pointer!
            //    - Bottom-Right: Compact Disgaea-Crisp 6x2 Enemy Tactical Matrix
            // =========================================================================
            var battleOverlayGo = new GameObject("FullScreenBattleOverlay");
            battleOverlayGo.transform.SetParent(canvasGo.transform, false);
            var battleOverlayRt = battleOverlayGo.AddComponent<RectTransform>();
            battleOverlayRt.anchorMin = Vector2.zero;
            battleOverlayRt.anchorMax = Vector2.one;
            battleOverlayRt.offsetMin = Vector2.zero;
            battleOverlayRt.offsetMax = Vector2.zero;

            // 5.1 Top-Left Glowing Circular Wave Medallion (nested inside bounded top-left slot so AspectRatioFitter stays 130x130!)
            var waveSlotRt = MakePanel(battleOverlayGo.transform, "WaveMedallionSlot", new Vector2(0.012f, 0.858f), new Vector2(0.088f, 0.988f), Vector2.zero, Vector2.zero, Color.clear);
            var waveMedalGo = new GameObject("WaveMedallion");
            waveMedalGo.transform.SetParent(waveSlotRt, false);
            var waveMedalRt = waveMedalGo.AddComponent<RectTransform>();
            waveMedalRt.anchorMin = Vector2.zero;
            waveMedalRt.anchorMax = Vector2.one;
            waveMedalRt.offsetMin = Vector2.zero;
            waveMedalRt.offsetMax = Vector2.zero;
            var waveArf = waveMedalGo.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            waveArf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            waveArf.aspectRatio = 1f;
            var waveMedalImg = waveMedalGo.AddComponent<UnityEngine.UI.Image>();
            waveMedalImg.sprite = sprWaveMedal;
            waveMedalImg.color = limeColor;
            waveMedalImg.raycastTarget = false;

            MakeLabel(waveMedalRt, "WaveTag", new Vector2(0.10f, 0.65f), new Vector2(0.90f, 0.86f), Vector2.zero, Vector2.zero, "WAVE", 13, limeColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            var waveMedalLbl = MakeLabel(waveMedalRt, "WaveNum", new Vector2(0.10f, 0.25f), new Vector2(0.90f, 0.67f), Vector2.zero, Vector2.zero, "1/2", 26, Chu2uPalette.UiTextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            MakeLabel(waveMedalRt, "WaveSub", new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.27f), Vector2.zero, Vector2.zero, "波次", 11, new Color(0.70f, 0.86f, 0.98f, 0.92f), TextAnchor.MiddleCenter);

            // 5.2 Top-Center Sleek Single-Band Battle Prompt & Fading Log Ribbon (x: 0.095..0.668, y: 0.892..0.985)
            var logZone = MakeBorderedWell(battleOverlayGo.transform, "TopFadingLogZone", new Vector2(0.095f, 0.892f), new Vector2(0.668f, 0.985f), Vector2.zero, Vector2.zero, new Color(0.055f, 0.072f, 0.118f, 0.86f), borderCyan);
            var logZoneImg = logZone.GetComponent<UnityEngine.UI.Image>();
            logZoneImg.raycastTarget = true;
            var logToggleBtn = logZone.gameObject.AddComponent<UnityEngine.UI.Button>();
            logToggleBtn.targetGraphic = logZoneImg;
            logToggleBtn.transition = UnityEngine.UI.Selectable.Transition.None;

            var logBadgeBg = MakePanel(logZone, "HistoryBadgePill", new Vector2(0.875f, 0.60f), new Vector2(0.988f, 0.91f), Vector2.zero, Vector2.zero, new Color(0.14f, 0.20f, 0.30f, 0.96f), sprBadgePill);
            var logToggleLbl = MakeLabel(logBadgeBg, "HistoryToggleBadge", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "历史 ▼", 13, limeColor, TextAnchor.MiddleCenter);

            var fadingQueueLabels = new UnityEngine.UI.Text[3];
            var fadingQueueGroups = new CanvasGroup[3];
            for (int q = 0; q < 3; q++)
            {
                float yMax = 0.94f - q * 0.29f;
                float yMin = yMax - 0.29f;
                var rowGo = new GameObject($"FadingLogRow_{q}");
                rowGo.transform.SetParent(logZone, false);
                var rowRt = rowGo.AddComponent<RectTransform>();
                rowRt.anchorMin = new Vector2(0.022f, yMin);
                rowRt.anchorMax = new Vector2(0.865f, yMax);
                rowRt.offsetMin = Vector2.zero;
                rowRt.offsetMax = Vector2.zero;
                var cg = rowGo.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.blocksRaycasts = false;
                var txt = rowGo.AddComponent<UnityEngine.UI.Text>();
                txt.font = uiFont;
                txt.fontSize = q == 2 ? 15 : 14;
                txt.color = q == 2 ? Chu2uPalette.UiTextLight : new Color(0.78f, 0.86f, 0.95f, 0.90f);
                txt.alignment = TextAnchor.MiddleLeft;
                txt.raycastTarget = false;
                fadingQueueLabels[q] = txt;
                fadingQueueGroups[q] = cg;
            }

            var historyDrawer = MakeBorderedWell(battleOverlayGo.transform, "CombatHistoryDrawer", new Vector2(0.095f, 0.455f), new Vector2(0.668f, 0.884f), Vector2.zero, Vector2.zero, new Color(0.052f, 0.068f, 0.114f, 0.96f), limeColor);
            MakeLabel(historyDrawer, "HistoryTitle", new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.99f), Vector2.zero, Vector2.zero, "CH.77.7 战斗电波记录（点击上方日志条收起）", 14, limeColor, TextAnchor.MiddleLeft);
            var historyDrawerTxt = MakeLabel(historyDrawer, "HistoryBody", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.89f), Vector2.zero, Vector2.zero, string.Empty, 14, Chu2uPalette.UiTextLight, TextAnchor.UpperLeft);
            historyDrawer.gameObject.SetActive(false);

            // 5.3 Top-Right Pact / Formation & Hidden Support Banner (Refrain Witch Squad Pact position! x: 0.680..0.988, y: 0.876..0.985)
            var bHeader = MakePanel(battleOverlayGo.transform, "BattleFormationPill", new Vector2(0.680f, 0.876f), new Vector2(0.988f, 0.985f), Vector2.zero, Vector2.zero, limeColor, sprChamfer);
            var bHeaderInner = MakePanel(bHeader, "InnerFill", Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f), new Color(0.065f, 0.084f, 0.132f, 0.92f), sprChamfer);
            var bWaveBadge = MakePanel(bHeaderInner, "ChannelPill", new Vector2(0.025f, 0.65f), new Vector2(0.115f, 0.94f), Vector2.zero, Vector2.zero, limeColor, sprBadgePill);
            MakeSpriteIcon(bWaveBadge, "AlienIcon", sprAlienCat, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero, Color.white);
            var bTitleTxt = MakeLabel(bHeaderInner, "BattleTitleText", new Vector2(0.13f, 0.63f), new Vector2(0.84f, 0.96f), Vector2.zero, Vector2.zero, "异常粉丝团 · 两波连战", 17, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            MakeSpriteIcon(bHeaderInner, "HeaderEq", sprEqualizer, new Vector2(0.85f, 0.69f), new Vector2(0.97f, 0.90f), Vector2.zero, Vector2.zero, cyanSpColor);
            var bFormTxt  = MakeLabel(bHeaderInner, "FormationBannerText", new Vector2(0.03f, 0.31f), new Vector2(0.97f, 0.62f), Vector2.zero, Vector2.zero, "阵型：星猫护卫阵", 13, new Color(0.74f, 0.95f, 0.82f, 1f), TextAnchor.MiddleLeft);
            var hiddenSupportLbl = MakeLabel(bHeaderInner, "HiddenSupportSummary", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.32f), Vector2.zero, Vector2.zero, "隐藏支援 2/4", 12, new Color(0.82f, 0.78f, 0.98f, 0.95f), TextAnchor.MiddleLeft);

            // 5.4 Bottom-Center 4 FULL-BLEED HERO PORTRAIT CARDS (Labyrinth of Galleria x Disgaea 7!)
            //     Now that the redundant bottom-right 6x2 UI panel is gone, center the 4 cards cleanly across x: 0.255..0.855!
            var partyBar = MakePanel(battleOverlayGo.transform, "BottomPartyPortraitBar", new Vector2(0.255f, 0.038f), new Vector2(0.855f, 0.242f), Vector2.zero, Vector2.zero, Color.clear);
            var partyHl = partyBar.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            partyHl.spacing = 14f;
            partyHl.childControlWidth = true;
            partyHl.childControlHeight = true;
            partyHl.childForceExpandWidth = true;
            partyHl.childForceExpandHeight = true;

            var allyCardRects       = new RectTransform[4];
            var allyCardLiftRects   = new RectTransform[4];
            var allyCmdPointers     = new RectTransform[4];
            var allyCardBorders     = new UnityEngine.UI.Image[4];
            var allyStatusPillImgs  = new UnityEngine.UI.Image[4];
            var allyStatusPillLbls  = new UnityEngine.UI.Text[4];
            var allyPortraits       = new UnityEngine.UI.Image[4];
            var allyCardNames       = new UnityEngine.UI.Text[4];
            var allyCardHpStats     = new UnityEngine.UI.Text[4];
            var allyCardSpStats     = new UnityEngine.UI.Text[4];
            var allyHpFills         = new UnityEngine.UI.Image[4];
            var allySpFills         = new UnityEngine.UI.Image[4];

            for (int i = 0; i < 4; i++)
            {
                var cardSlotGo = new GameObject($"PartyPortraitCard_{i}");
                cardSlotGo.transform.SetParent(partyBar, false);
                var cardSlotRt = cardSlotGo.AddComponent<RectTransform>();
                var cle = cardSlotGo.AddComponent<UnityEngine.UI.LayoutElement>();
                cle.minWidth = 0f; cle.preferredWidth = 0f; cle.flexibleWidth = 1f; cle.flexibleHeight = 1f;

                // Inner animated lift body (+12px vertical pop when acting!)
                var bodyGo = new GameObject("CardLiftBody");
                bodyGo.transform.SetParent(cardSlotGo.transform, false);
                var bodyRt = bodyGo.AddComponent<RectTransform>();
                bodyRt.anchorMin = Vector2.zero;
                bodyRt.anchorMax = Vector2.one;
                bodyRt.offsetMin = Vector2.zero;
                bodyRt.offsetMax = Vector2.zero;
                var bodyBg = bodyGo.AddComponent<UnityEngine.UI.Image>();
                bodyBg.sprite = sprBadgePill;
                bodyBg.type = UnityEngine.UI.Image.Type.Sliced;
                bodyBg.color = new Color(0.078f, 0.098f, 0.140f, 0.98f);
                bodyBg.raycastTarget = false;

                // FULL-BLEED CHARACTER PORTRAIT FRAMED HIGH IN TOP 76% SO BARS NEVER COVER CHOKER / SCALLOP FRILLS!
                var portGo = new GameObject("PortraitImage");
                portGo.transform.SetParent(bodyGo.transform, false);
                var portRt = portGo.AddComponent<RectTransform>();
                portRt.anchorMin = new Vector2(0.04f, 0.24f);
                portRt.anchorMax = new Vector2(0.96f, 0.98f);
                portRt.offsetMin = Vector2.zero;
                portRt.offsetMax = Vector2.zero;
                var portImg = portGo.AddComponent<UnityEngine.UI.Image>();
                portImg.preserveAspect = true;
                portImg.raycastTarget = false;

                // Smooth Galleria Bottom Dark Gradient Scrim (clean high-contrast backdrop for Name + HP/SP!)
                var scrimImg = MakeSpriteIcon(bodyGo.transform, "BottomScrim", sprScrim, new Vector2(0.01f, 0.01f), new Vector2(0.99f, 0.50f), Vector2.zero, Vector2.zero, Color.white, preserveAspect: false);
                scrimImg.raycastTarget = false;

                // Top-Left compact CH-01..04 Radio Micro-Chip
                var chPill = MakePanel(bodyGo.transform, "ChannelBadge", new Vector2(0.04f, 0.84f), new Vector2(0.36f, 0.96f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.09f, 0.14f, 0.86f), sprBadgePill);
                MakeLabel(chPill, "ChText", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, $"CH-0{i + 1}", 11, limeColor, TextAnchor.MiddleCenter, FontStyle.Bold);

                // Bottom Overlay: Crisp Name + Dual Full-Width Slanted HP & SP Bars!
                var nameLbl = MakeLabel(bodyGo.transform, "Name", new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.49f), Vector2.zero, Vector2.zero, "羽啾", 16, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft, FontStyle.Bold);
                var nameShadow = nameLbl.gameObject.AddComponent<UnityEngine.UI.Shadow>();
                nameShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
                nameShadow.effectDistance = new Vector2(1.5f, -1.5f);

                // HP Row (y: 0.19 .. 0.34)
                MakeLabel(bodyGo.transform, "HpTag", new Vector2(0.06f, 0.24f), new Vector2(0.24f, 0.35f), Vector2.zero, Vector2.zero, "HP", 11, Chu2uPalette.RadarSafeGreen, TextAnchor.MiddleLeft, FontStyle.Bold);
                var hpValLbl = MakeLabel(bodyGo.transform, "HpVal", new Vector2(0.24f, 0.24f), new Vector2(0.94f, 0.35f), Vector2.zero, Vector2.zero, "136/136", 12, Chu2uPalette.UiTextLight, TextAnchor.MiddleRight, FontStyle.Bold);
                var hpFillImg = MakeSlantedBar(bodyGo.transform, "HpBar", new Vector2(0.05f, 0.165f), new Vector2(0.95f, 0.245f), Chu2uPalette.RadarSafeGreen, initialFill: 1f);

                // SP Row (y: 0.04 .. 0.16)
                MakeLabel(bodyGo.transform, "SpTag", new Vector2(0.06f, 0.095f), new Vector2(0.24f, 0.175f), Vector2.zero, Vector2.zero, "SP", 11, cyanSpColor, TextAnchor.MiddleLeft, FontStyle.Bold);
                var spValLbl = MakeLabel(bodyGo.transform, "SpVal", new Vector2(0.24f, 0.095f), new Vector2(0.94f, 0.175f), Vector2.zero, Vector2.zero, "32/32", 11, new Color(0.82f, 0.94f, 1f, 1f), TextAnchor.MiddleRight);
                var spFillImg = MakeSlantedBar(bodyGo.transform, "SpBar", new Vector2(0.05f, 0.030f), new Vector2(0.95f, 0.100f), cyanSpColor, initialFill: 1f);

                // Crisp Outer Glow Channel Border (Steel idle -> Luminous Lime active -> Pulsing Hot-Pink low HP!)
                var borderGo = new GameObject("ChannelGlowBorder");
                borderGo.transform.SetParent(bodyGo.transform, false);
                var borderRt = borderGo.AddComponent<RectTransform>();
                borderRt.anchorMin = Vector2.zero;
                borderRt.anchorMax = Vector2.one;
                borderRt.offsetMin = Vector2.zero;
                borderRt.offsetMax = Vector2.zero;
                var borderImg = borderGo.AddComponent<UnityEngine.UI.Image>();
                borderImg.sprite = sprCardBorder;
                borderImg.type = UnityEngine.UI.Image.Type.Sliced;
                borderImg.color = borderSteel;
                borderImg.raycastTarget = false;

                // Hanging Galleria Vanguard / Rearguard Role Tab beneath bottom edge!
                var roleTabRt = MakePanel(bodyGo.transform, "RoleTab", new Vector2(0.14f, -0.115f), new Vector2(0.86f, 0.025f), Vector2.zero, Vector2.zero, new Color(0.84f, 0.64f, 0.22f, 0.98f), sprRoleTab);
                var roleTabImg = roleTabRt.GetComponent<UnityEngine.UI.Image>();
                var roleTabLbl = MakeLabel(roleTabRt, "RoleText", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, i < 2 ? "前排 VANGUARD" : "后排 REARGUARD", 11, inkDark, TextAnchor.MiddleCenter, FontStyle.Bold);

                // Floating Bobbing "▼ COMMAND" Crest right above the active acting card!
                var ptrGo = new GameObject("CommandPointerCrest");
                ptrGo.transform.SetParent(bodyGo.transform, false);
                var ptrRt = ptrGo.AddComponent<RectTransform>();
                ptrRt.anchorMin = new Vector2(0.16f, 1.0f);
                ptrRt.anchorMax = new Vector2(0.84f, 1.0f);
                ptrRt.pivot = new Vector2(0.5f, 0f);
                ptrRt.sizeDelta = new Vector2(0f, 28f);
                ptrRt.anchoredPosition = new Vector2(0f, 14f);
                var ptrBg = ptrGo.AddComponent<UnityEngine.UI.Image>();
                ptrBg.sprite = sprBadgePill;
                ptrBg.type = UnityEngine.UI.Image.Type.Sliced;
                ptrBg.color = limeColor;
                ptrBg.raycastTarget = false;
                MakeLabel(ptrRt, "PtrText", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "▼ COMMAND", 12, inkDark, TextAnchor.MiddleCenter, FontStyle.Bold);
                ptrGo.SetActive(false);

                allyCardRects[i]      = cardSlotRt;
                allyCardLiftRects[i]  = bodyRt;
                allyCmdPointers[i]    = ptrRt;
                allyCardBorders[i]    = borderImg;
                allyStatusPillImgs[i] = roleTabImg;
                allyStatusPillLbls[i] = roleTabLbl;
                allyPortraits[i]      = portImg;
                allyCardNames[i]      = nameLbl;
                allyCardHpStats[i]    = hpValLbl;
                allyCardSpStats[i]    = spValLbl;
                allyHpFills[i]        = hpFillImg;
                allySpFills[i]        = spFillImg;
            }

            // 5.5 Frameless Floating Pointed Command Blades on the Left (Refrain / Galleria COVEN COMMAND!)
            //     NO clunky rectangular container box — the 3D diorama breathes cleanly right behind the blades!
            var cmdDeckRoot = MakePanel(battleOverlayGo.transform, "BattleCommandDeck", new Vector2(0.012f, 0.025f), new Vector2(0.220f, 0.475f), Vector2.zero, Vector2.zero, Color.clear);

            var actorPill = MakePanel(cmdDeckRoot, "ActorHeaderPill", new Vector2(0f, 0.885f), new Vector2(0.88f, 0.985f), Vector2.zero, Vector2.zero, new Color(0.065f, 0.086f, 0.138f, 0.92f), sprCmdBlade);
            var actorPromptLbl = MakeLabel(actorPill, "ActorPromptLabel", new Vector2(0.06f, 0f), new Vector2(0.86f, 1f), Vector2.zero, Vector2.zero, "【羽啾】指令", 15, limeColor, TextAnchor.MiddleLeft, FontStyle.Bold);

            var skillCol = MakePanel(cmdDeckRoot, "SkillColumn", new Vector2(0f, 0.255f), new Vector2(0.95f, 0.865f), Vector2.zero, Vector2.zero, Color.clear);
            var skillVl = skillCol.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            skillVl.spacing = 7f;
            skillVl.childControlWidth = true;
            skillVl.childControlHeight = true;
            skillVl.childForceExpandWidth = true;
            skillVl.childForceExpandHeight = true;

            var skillBtns = new UnityEngine.UI.Button[5];
            var skillLbls = new UnityEngine.UI.Text[5];
            for (int i = 0; i < 5; i++)
            {
                // Transparent hit slot in VerticalLayoutGroup + inner sliding pointed blade visual!
                var sbGo = new GameObject($"SkillBtn_{i}");
                sbGo.transform.SetParent(skillCol, false);
                sbGo.AddComponent<RectTransform>();
                var sLe = sbGo.AddComponent<UnityEngine.UI.LayoutElement>();
                sLe.minWidth = 0f; sLe.preferredWidth = 0f; sLe.flexibleWidth = 1f; sLe.flexibleHeight = 1f;
                var hitImg = sbGo.AddComponent<UnityEngine.UI.Image>();
                hitImg.color = new Color(0f, 0f, 0f, 0.004f); // transparent hit area
                hitImg.raycastTarget = true;

                var bladeGo = new GameObject("BladeSlide");
                bladeGo.transform.SetParent(sbGo.transform, false);
                var bladeRt = bladeGo.AddComponent<RectTransform>();
                bladeRt.anchorMin = Vector2.zero;
                bladeRt.anchorMax = Vector2.one;
                bladeRt.offsetMin = Vector2.zero;
                bladeRt.offsetMax = Vector2.zero;
                var bladeImg = bladeGo.AddComponent<UnityEngine.UI.Image>();
                bladeImg.sprite = sprCmdBlade;
                bladeImg.type = UnityEngine.UI.Image.Type.Sliced;
                bladeImg.color = btnDark;
                bladeImg.raycastTarget = false;

                var sb = sbGo.AddComponent<UnityEngine.UI.Button>();
                sb.targetGraphic = bladeImg;

                var lbl = MakeLabel(bladeGo.transform, "Label", new Vector2(0.06f, 0f), new Vector2(0.87f, 1f), Vector2.zero, Vector2.zero, $"[{i + 1}] Skill", 14, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft, FontStyle.Bold);
                skillBtns[i] = sb;
                skillLbls[i] = lbl;
            }

            var actRow = MakePanel(cmdDeckRoot, "ActionFooterRow", new Vector2(0f, 0.115f), new Vector2(0.94f, 0.230f), Vector2.zero, Vector2.zero, Color.clear);
            var actHl = actRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            actHl.spacing = 6f;
            actHl.childControlWidth = true; actHl.childControlHeight = true; actHl.childForceExpandWidth = true; actHl.childForceExpandHeight = true;
            var confirmBtn = MakeButton(actRow, "BtnConfirmAction", "释放", new Color(0.28f, 0.46f, 0.24f, 0.98f), Chu2uPalette.UiTextLight, 14, 1.35f, false, icoSword);
            var guardBtn   = MakeButton(actRow, "BtnGuard",         "防御", new Color(0.18f, 0.30f, 0.44f, 0.96f), Chu2uPalette.UiTextLight, 14, 1.15f, false, icoShield);
            var fleeBtn    = MakeButton(actRow, "BtnFlee",          "撤退", new Color(0.40f, 0.18f, 0.24f, 0.96f), Chu2uPalette.UiTextLight, 14, 0.85f);

            var descPill = MakeBorderedWell(cmdDeckRoot, "SkillDescPill", new Vector2(0f, -0.01f), new Vector2(1.04f, 0.105f), Vector2.zero, Vector2.zero, new Color(0.055f, 0.072f, 0.118f, 0.90f), borderSteel);
            var skillDescLbl = MakeLabel(descPill, "SkillDescText", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero, string.Empty, 12, new Color(0.86f, 0.94f, 0.80f, 0.98f), TextAnchor.MiddleLeft);

            // (Removed redundant bottom-right 6x2 enemy UI grid — players aim & click directly on 3D monsters and crisp floor outline frames!)

            // 5.6 Center-Screen Chamfered Victory / Defeat Overlay (x: 0.28..0.72, y: 0.34..0.62)
            var outcomeRoot = MakePanel(battleOverlayGo.transform, "OutcomePanelRoot", new Vector2(0.28f, 0.34f), new Vector2(0.72f, 0.62f), Vector2.zero, Vector2.zero, limeColor, sprChamfer);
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

            // World Camera: Option 1 Light Oblique Perspective Exploration (Pitch 34 deg, Yaw 14 deg, FOV 34 deg)
            // + Outer HDR Atmospheric Skybox + Discrete 90° RMB Drag Orbit -> Seamless Battle Swoop!
            var pixelCamGo = new GameObject("Main Camera (FixedOriginPixel)");
            pixelCamGo.tag = "MainCamera";
            var cam = pixelCamGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.20f, 1f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.depth = -1;
            var pixelCam = pixelCamGo.AddComponent<FixedOriginPixelCamera>();
            pixelCam.Configure(
                heroGo.transform,
                rawImg,
                FixedOriginPixelCamera.ResolutionPreset.NativeHD,
                4.95f,
                new Vector3(-2.77f, 8.27f, -11.10f),
                new Vector3(34f, 14f, 0f),
                perspectiveExploration: true,
                exploreFov: 34f
            );

            // Player Controller + Battle Stage (Option D Signal Space Expansion!) + Battle Flow + HUD Wiring
            var controller = presenterGo.AddComponent<DungeonPlayerController>();
            controller.Configure(presenter, heroGo.transform, pixelCam);

            var battleStage = presenterGo.AddComponent<BattleStagePresenter>();
            battleStage.ConfigureAssets(
                AssetDatabase.LoadAssetAtPath<GameObject>(Chu2uPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatGreenPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatBluePrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatPurplePrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatRedPrefab),
                AssetDatabase.LoadAssetAtPath<GameObject>(CatYellowPrefab),
                LoadMat("M_Env_FloorWarm"),
                LoadMat("M_Env_FloorMint"),
                LoadMat("M_Env_WallLight"),
                LoadMat("M_Env_WallTrimBlue"),
                LoadMat("M_Env_WallCapDark"),
                LoadMat("M_Env_SignalGreen"),
                LoadMat("M_Prop_ChestGold"),
                LoadMat("M_Env_ExploredFogGrey"),
                LoadMat("M_Env_FloorWarm")
            );
            battleStage.ConfigureCutoutMaterials(
                LoadCutoutMat("M_Cutout_VineHang"),
                LoadCutoutMat("M_Cutout_CornerFern"),
                LoadCutoutMat("M_Cutout_WallPoster"),
                LoadCutoutMat("M_Cutout_CableLoop")
            );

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

            var battleHud = canvasGo.AddComponent<BattleHudController>();
            battleHud.ConfigureAll(
                battleFlow, viewRect, rightPanelGo, battleOverlayGo,
                bTitleTxt, bFormTxt, hiddenSupportLbl,
                logToggleBtn, logToggleLbl, fadingQueueLabels, fadingQueueGroups, historyDrawer.gameObject, historyDrawerTxt,
                allyCardRects, allyPortraits, allyCardNames, allyCardHpStats, allyHpFills, allySpFills,
                LoadPortraitSprite("Portrait_Chu2u.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Green.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Blue.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Yellow.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Purple.png"),
                cmdDeckRoot.gameObject, actorPromptLbl, skillBtns, skillLbls, confirmBtn, guardBtn, fleeBtn, skillDescLbl,
                null, null, null, null,
                outcomeRoot.gameObject, outcomeSummaryLbl, returnBtn
            );
            battleHud.ConfigureChannelPolish(
                viewBezelGo,
                allyCardLiftRects,
                allyCardBorders,
                allyStatusPillImgs,
                allyStatusPillLbls,
                allyCardSpStats,
                allyCmdPointers,
                waveMedalLbl,
                hud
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
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/ArtSandbox.unity", true)
            };
        }

        /// <summary>
        /// Headless CLI entry point (-executeMethod Chu2uDungeon.Editor.DungeonFloor01Builder.BatchRebuildAndBuildWebGL)
        /// Rebuilds the 20x20 Floor01 asset, standardized socket prefabs, HDR skybox, scene, verifies all 3 custom shaders, and compiles WebGL.
        /// </summary>
        public static void BatchRebuildAndBuildWebGL()
        {
            var floorAsset = CreateOrUpdateFloor01Asset();
            AssetDatabase.SaveAssets();
            RebuildSceneFromExistingAsset();
            WebOptimizer.EnforceCrispPixelArtUrpAssets();

            var sToon = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/Shaders/Chu2u_PixelToonLit.shader") ?? Shader.Find("Chu2u/PixelToonLit");
            var sCut  = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/Shaders/Chu2u_PixelCutoutLit.shader") ?? Shader.Find("Chu2u/PixelCutoutLit");
            var sSky  = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/Shaders/Chu2u_HdrAtmosphereSkybox.shader") ?? Shader.Find("Chu2u/HdrAtmosphereSkybox");
            bool toonErr = sToon == null || ShaderUtil.ShaderHasError(sToon);
            bool cutErr  = sCut  == null || ShaderUtil.ShaderHasError(sCut);
            bool skyErr  = sSky  == null || ShaderUtil.ShaderHasError(sSky);

            Debug.Log($"[BatchBuild] Floor={floorAsset.Width}x{floorAsset.Height} DangerLv={floorAsset.DangerLevel} ToonErr={toonErr} CutoutErr={cutErr} SkyErr={skyErr}");
            if (toonErr || cutErr || skyErr)
            {
                foreach (var sh in new[] { sToon, sCut, sSky })
                {
                    if (sh == null) continue;
                    foreach (var m in ShaderUtil.GetShaderMessages(sh))
                    {
                        if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                            Debug.LogError($"[ShaderErr] {sh.name} L{m.line}: {m.message}");
                    }
                }
                throw new System.Exception($"Shader compile error: Toon={toonErr}, Cutout={cutErr}, Sky={skyErr}");
            }

            WebOptimizer.BuildWebGL();
            Debug.Log("[BatchBuild] WebGL build completed cleanly!");
        }
    }
}
