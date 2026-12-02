using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Chu2uDungeon.Core;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.Presentation;
using Chu2uDungeon.Rendering;
using Chu2uDungeon.UI;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Creates the handcrafted 12x12 Vertical Slice floor asset (Floor01_SignalAtrium.asset) and builds
    /// Assets/_Project/Scenes/DungeonFloor01.unity featuring Chibi Chu2u, fixed-origin 384x216 pixel canvas,
    /// directional Shadowcasting FOV, South-wall automatic cutaway, and decoupled high-res UI dock.
    /// </summary>
    public static class DungeonFloor01Builder
    {
        private const string FloorAssetPath = "Assets/_Project/Data/Floor01_SignalAtrium.asset";
        private const string ScenePath      = "Assets/_Project/Scenes/DungeonFloor01.unity";
        private const string VolumePath     = "Assets/_Project/Data/VP_ArtSandbox_Global.asset";
        private const string MatDir         = "Assets/_Project/Art/Palettes";
        private const string Chu2uPrefab    = "Assets/_Project/Prefabs/Characters/PF_Unit_Chu2u.prefab";

        [MenuItem("Chu2uDungeon/M1/Build Floor 01 Asset & Scene")]
        public static void BuildAll()
        {
            // Ensure updated chibi prefab & patterned materials exist first
            ArtSandboxBuilder.BuildAll();
            var asset = CreateOrUpdateFloor01Asset();
            BuildFloor01Scene(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DungeonFloor01Builder] Built Floor01_SignalAtrium.asset and DungeonFloor01.unity.");
        }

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
            asset.Width = 12;
            asset.Height = 12;
            asset.Cells = new DungeonCellData[12 * 12];
            asset.StartCoord = new GridCoord(2, 1);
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

            // 1. Entrance Atrium (bottom-left: x=1..4, y=1..3)
            PaintRect(1, 1, 4, 3, DungeonFloorKind.WarmStone);
            // Mint signal strip straight ahead from spawn so forward path is super inviting
            PaintRect(2, 1, 2, 3, DungeonFloorKind.MintSignal);

            // 2. Western Inspection Corridor (x=1..2, y=4..8) with a West peek alcove at (0, 5)
            PaintRect(1, 4, 2, 8, DungeonFloorKind.WarmStone);
            PaintRect(0, 5, 0, 5, DungeonFloorKind.MintSignal); // Hidden to the left until player presses Q!

            // 3. Signature Etrian Odyssey "Sight-Through Chasm" (x=3..5, y=4..5)
            // Player stands at (2, 4) or (3, 3) looking across chasm and SEES the Gold Chest at (6, 4) without auto-mapping it!
            PaintRect(3, 4, 5, 5, DungeonFloorKind.SightThroughChasm);

            // 4. Northern Balcony & Bridge (x=2..9, y=7..9) leading over to Eastern Treasure Chamber
            PaintRect(2, 7, 9, 9, DungeonFloorKind.WarmStone);
            PaintRect(4, 8, 7, 8, DungeonFloorKind.MintSignal);

            // 5. Eastern Treasure Chamber (x=6..9, y=3..6) — reachable by looping around North!
            PaintRect(6, 3, 9, 6, DungeonFloorKind.WarmStone);
            PaintRect(6, 4, 6, 4, DungeonFloorKind.MintSignal);

            // 6. Southern Shortcut Corridor connecting back to Entrance (x=5..7, y=2..2)
            PaintRect(5, 2, 7, 2, DungeonFloorKind.WarmStone);

            // 7. Northern Signal Core & Stairs Down Room (x=8..10, y=10..11)
            PaintRect(8, 10, 10, 11, DungeonFloorKind.MintSignal);

            // --- Thin Walls, Doors & One-Way Shortcut ---
            // Partition inside entrance so West alcove & chasm views have clean framing
            asset.SetSymmetricEdge(3, 3, CardinalDirection.East, DungeonEdgeKind.SolidWall);
            // Keep (4, 3) open to chasm sightline (chasm tile itself already blocks walking!)
            // One-Way Shortcut from East return corridor (5, 2) West -> (4, 2) Entrance!
            // Locked when seen from Entrance (4, 2) looking East; unlocks when approached from (5, 2) looking West!
            asset.SetSymmetricEdge(5, 2, CardinalDirection.West, DungeonEdgeKind.OneWayShortcut);

            // Door into the Northern Signal Core room at (9, 9) -> (9, 10)
            asset.SetSymmetricEdge(9, 9, CardinalDirection.North, DungeonEdgeKind.Door);
            asset.SetSymmetricEdge(8, 9, CardinalDirection.North, DungeonEdgeKind.SolidWall);

            // Internal pillar wall in Northern Hall to create FOE loop puzzle!
            asset.SetSymmetricEdge(5, 7, CardinalDirection.North, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(6, 7, CardinalDirection.North, DungeonEdgeKind.SolidWall);

            // --- Props ---
            void SetProp(int x, int y, DungeonPropKind prop, string note)
            {
                var c = asset.GetCell(x, y);
                c.Prop = prop;
                c.PropNote = note;
                asset.SetCell(x, y, c);
            }

            SetProp(2, 3, DungeonPropKind.SignalBeacon, "接收到微弱的屋顶电波：似乎有宝箱在东侧裂隙对面闪光！");
            SetProp(0, 5, DungeonPropKind.TreasureChest, "侧室隐藏宝箱：获得「荧光薄荷糖 ×2」！");
            SetProp(6, 4, DungeonPropKind.TreasureChest, "裂隙对岸宝箱：获得「羽啾猫脸麦克风（原型）」！");
            SetProp(7, 8, DungeonPropKind.FoeMarker, "巨型暴走宇宙猫 FOE（M2 巡逻预留点）");
            SetProp(9, 11, DungeonPropKind.StairsDown, "前往 2F 屋顶信号塔核心");

            asset.FoePatrolWaypoints = new List<GridCoord>
            {
                new GridCoord(4, 8),
                new GridCoord(7, 8),
                new GridCoord(7, 9),
                new GridCoord(4, 9)
            };

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void BuildFloor01Scene(DungeonFloorAsset asset)
        {
            string assetPath = asset != null ? AssetDatabase.GetAssetPath(asset) : FloorAssetPath;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Reload after NewScene so native ScriptableObject is guaranteed loaded even if previous scene held the sole reference
            if (!string.IsNullOrEmpty(assetPath))
            {
                asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(assetPath);
            }

            Material LoadMat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");

            // Bright palette-derived lighting & sky (zero default Unity skybox)
            RenderSettings.skybox = LoadMat("M_Chu2u_SkyGradient");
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

            // Dungeon Scene Presenter
            var presenterGo = new GameObject("DungeonScenePresenter");
            var presenter = presenterGo.AddComponent<DungeonScenePresenter>();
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
                LoadMat("M_CosmicCat_Red")
            );

            // Spawn Chibi Chu2u Hero + subtle directional facing chevron at feet!
            var chu2uAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Chu2uPrefab);
            var heroGo = (GameObject)PrefabUtility.InstantiatePrefab(chu2uAsset);
            heroGo.name = "Hero_Chu2u";
            heroGo.transform.position = presenter.GridToWorld(asset.StartCoord);
            heroGo.transform.rotation = Quaternion.Euler(0f, asset.StartFacing.ToYawDegrees(), 0f);

            // Subtle glowing facing chevron right in front of feet so facing direction reads in 1 glance
            var chevron = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chevron.name = "FacingChevron";
            chevron.transform.SetParent(heroGo.transform, false);
            chevron.transform.localPosition = new Vector3(0f, 0.03f, 0.62f);
            chevron.transform.localScale = new Vector3(0.24f, 0.025f, 0.24f);
            chevron.transform.localEulerAngles = new Vector3(0f, 45f, 0f);
            Object.DestroyImmediate(chevron.GetComponent<Collider>());
            chevron.GetComponent<Renderer>().sharedMaterial = LoadMat("M_Env_SignalGreen");

            // Screen Present Camera (clears Display 1 cleanly)
            var presentCamGo = new GameObject("ScreenPresentCamera");
            var presentCam = presentCamGo.AddComponent<Camera>();
            presentCam.clearFlags = CameraClearFlags.SolidColor;
            presentCam.backgroundColor = Chu2uPalette.UiPanelDark;
            presentCam.cullingMask = 0;
            presentCam.depth = 0;
            var presentUrp = presentCam.GetUniversalAdditionalCameraData();
            if (presentUrp != null) presentUrp.renderPostProcessing = false;

            // High-Res Split-Screen UI Canvas (Left 66% Pixel 3D Dungeon | Right 34% High-Res Map Dock & Telemetry)
            var canvasGo = new GameObject("HighRes_Dungeon_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Left 66% 3D Pixel Dungeon Display
            var viewFrameGo = new GameObject("PixelDungeonViewport");
            viewFrameGo.transform.SetParent(canvasGo.transform, false);
            var viewRect = viewFrameGo.AddComponent<RectTransform>();
            viewRect.anchorMin = new Vector2(0f, 0f);
            viewRect.anchorMax = new Vector2(0.66f, 1f);
            viewRect.offsetMin = new Vector2(12f, 12f);
            viewRect.offsetMax = new Vector2(-6f, -12f);
            var rawImg = viewFrameGo.AddComponent<RawImage>();
            rawImg.color = Color.white;

            // Right 34% High-Res Dock Panel (M2 Manual Map Canvas Dock!)
            var rightPanelGo = new GameObject("RightMapAndTelemetryDock");
            rightPanelGo.transform.SetParent(canvasGo.transform, false);
            var rightRect = rightPanelGo.AddComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(0.66f, 0f);
            rightRect.anchorMax = new Vector2(1f, 1f);
            rightRect.offsetMin = new Vector2(6f, 12f);
            rightRect.offsetMax = new Vector2(-12f, -12f);
            var rightBg = rightPanelGo.AddComponent<Image>();
            rightBg.color = Chu2uPalette.UiPanelDark;

            // Lime top accent stripe matching Chu2u official color #D4DA7B
            var stripeGo = new GameObject("Chu2uAccentStripe");
            stripeGo.transform.SetParent(rightPanelGo.transform, false);
            var stripeRect = stripeGo.AddComponent<RectTransform>();
            stripeRect.anchorMin = new Vector2(0f, 1f);
            stripeRect.anchorMax = new Vector2(1f, 1f);
            stripeRect.pivot = new Vector2(0.5f, 1f);
            stripeRect.sizeDelta = new Vector2(0f, 8f);
            var stripeImg = stripeGo.AddComponent<Image>();
            stripeImg.color = Chu2uPalette.UiAccentLime;

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Text MakeLabel(string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, int fontSize, Color color, TextAnchor align)
            {
                var go = new GameObject(name);
                go.transform.SetParent(rightPanelGo.transform, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = aMin;
                rt.anchorMax = aMax;
                rt.offsetMin = oMin;
                rt.offsetMax = oMax;
                var txt = go.AddComponent<Text>();
                txt.font = uiFont;
                txt.fontSize = fontSize;
                txt.color = color;
                txt.alignment = align;
                return txt;
            }

            var headerTxt = MakeLabel("HeaderText", new Vector2(0f, 0.90f), new Vector2(1f, 0.98f), new Vector2(18f, 0f), new Vector2(-18f, 0f), 26, Chu2uPalette.UiAccentLime, TextAnchor.MiddleLeft);
            var statusTxt = MakeLabel("StatusText", new Vector2(0f, 0.22f), new Vector2(1f, 0.88f), new Vector2(18f, 0f), new Vector2(-18f, 0f), 22, Chu2uPalette.UiTextLight, TextAnchor.UpperLeft);

            // Toast banner at bottom of right panel
            var toastBox = new GameObject("ToastBox");
            toastBox.transform.SetParent(rightPanelGo.transform, false);
            var toastRect = toastBox.AddComponent<RectTransform>();
            toastRect.anchorMin = new Vector2(0f, 0.02f);
            toastRect.anchorMax = new Vector2(1f, 0.20f);
            toastRect.offsetMin = new Vector2(16f, 0f);
            toastRect.offsetMax = new Vector2(-16f, 0f);
            var toastBg = toastBox.AddComponent<Image>();
            toastBg.color = new Color(Chu2uPalette.UiPanelBorder.r * 0.65f, Chu2uPalette.UiPanelBorder.g * 0.65f, Chu2uPalette.UiPanelBorder.b * 0.65f, 0.95f);

            var toastTextGo = new GameObject("ToastText");
            toastTextGo.transform.SetParent(toastBox.transform, false);
            var toastTextRect = toastTextGo.AddComponent<RectTransform>();
            toastTextRect.anchorMin = Vector2.zero;
            toastTextRect.anchorMax = Vector2.one;
            toastTextRect.offsetMin = new Vector2(14f, 10f);
            toastTextRect.offsetMax = new Vector2(-14f, -10f);
            var toastTxt = toastTextGo.AddComponent<Text>();
            toastTxt.font = uiFont;
            toastTxt.fontSize = 21;
            toastTxt.color = Chu2uPalette.UiTextLight;
            toastTxt.alignment = TextAnchor.MiddleLeft;

            // Fixed-Origin Pixel World Camera (50 deg oblique top-down, Chibi 384x216 default!)
            var pixelCamGo = new GameObject("Main Camera (FixedOriginPixel)");
            pixelCamGo.tag = "MainCamera";
            var cam = pixelCamGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.18f, 1f); // Crisp dark-slate void outside explored dungeon (just like Rdytgy!)
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.depth = -1;
            var pixelCam = pixelCamGo.AddComponent<FixedOriginPixelCamera>();
            pixelCam.Configure(
                heroGo.transform,
                rawImg,
                FixedOriginPixelCamera.ResolutionPreset.Refined480x270,
                5.4f,
                new Vector3(0f, 12.8f, -10.6f),
                new Vector3(50f, 0f, 0f)
            );

            // Player Controller + HUD wiring
            var controller = presenterGo.AddComponent<DungeonPlayerController>();
            controller.Configure(presenter, heroGo.transform, pixelCam);

            var hud = canvasGo.AddComponent<DungeonExplorationHud>();
            hud.Configure(controller, pixelCam, headerTxt, statusTxt, toastTxt);

            // Pre-build initial EditMode visual preview so opening the scene immediately displays the atrium!
            presenter.InitializeFloor();
            pixelCam.SnapCameraNow(instant: true);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ScenePath)));
            EditorSceneManager.SaveScene(scene, ScenePath);

            // Add DungeonFloor01.unity as Build Scene 0 so future Windows/WebGL builds launch straight into it
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/ArtSandbox.unity", true)
            };
        }
    }
}
