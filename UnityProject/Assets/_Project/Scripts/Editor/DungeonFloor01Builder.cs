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
            PaintRect(2, 1, 2, 3, DungeonFloorKind.MintSignal);

            // 2. Western Inspection Corridor (x=1..2, y=4..8) with West peek alcove at (0, 5)
            PaintRect(1, 4, 2, 8, DungeonFloorKind.WarmStone);
            PaintRect(0, 5, 0, 5, DungeonFloorKind.MintSignal);

            // 3. Signature Etrian Odyssey "Sight-Through Chasm" (x=3..5, y=4..5)
            PaintRect(3, 4, 5, 5, DungeonFloorKind.SightThroughChasm);

            // 4. Northern Balcony & Bridge (x=2..9, y=7..9) leading over to Eastern Treasure Chamber
            PaintRect(2, 7, 9, 9, DungeonFloorKind.WarmStone);
            PaintRect(4, 8, 7, 8, DungeonFloorKind.MintSignal);

            // 5. Eastern Treasure Chamber (x=6..9, y=3..6)
            PaintRect(6, 3, 9, 6, DungeonFloorKind.WarmStone);
            PaintRect(6, 4, 6, 4, DungeonFloorKind.MintSignal);

            // 6. Southern Shortcut Corridor connecting back to Entrance (x=5..7, y=2..2)
            PaintRect(5, 2, 7, 2, DungeonFloorKind.WarmStone);

            // 7. Northern Signal Core & Stairs Down Room (x=8..10, y=10..11)
            PaintRect(8, 10, 10, 11, DungeonFloorKind.MintSignal);

            // --- Thin Walls, Doors & One-Way Shortcut ---
            asset.SetSymmetricEdge(3, 3, CardinalDirection.East, DungeonEdgeKind.SolidWall);
            asset.SetSymmetricEdge(5, 2, CardinalDirection.West, DungeonEdgeKind.OneWayShortcut);
            asset.SetSymmetricEdge(9, 9, CardinalDirection.North, DungeonEdgeKind.Door);
            asset.SetSymmetricEdge(8, 9, CardinalDirection.North, DungeonEdgeKind.SolidWall);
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

            SetProp(2, 3, DungeonPropKind.SignalBeacon, "东侧裂隙对面有宝箱闪光！");
            SetProp(0, 5, DungeonPropKind.TreasureChest, "侧室隐藏宝箱：获得「荧光薄荷糖 ×2」！");
            SetProp(6, 4, DungeonPropKind.TreasureChest, "裂隙对岸宝箱：获得「羽啾猫脸麦克风（原型）」！");
            SetProp(7, 8, DungeonPropKind.FoeMarker, "巨型暴走宇宙猫 FOE 巡逻区");
            SetProp(9, 11, DungeonPropKind.StairsDown, "前往 2F 屋顶信号塔核心");

            asset.FoePatrolWaypoints = new List<GridCoord>
            {
                new GridCoord(7, 8),
                new GridCoord(7, 9),
                new GridCoord(4, 9),
                new GridCoord(4, 8)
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

            // Bright palette-derived lighting & sky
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

            // High-Res Split-Screen UI Canvas (Left 66% Pixel 3D Dungeon | Right 34% Interactive Map + Radar)
            var canvasGo = new GameObject("HighRes_Dungeon_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // Left 66% 3D Pixel Dungeon Display
            var viewFrameGo = new GameObject("PixelDungeonViewport");
            viewFrameGo.transform.SetParent(canvasGo.transform, false);
            var viewRect = viewFrameGo.AddComponent<RectTransform>();
            viewRect.anchorMin = new Vector2(0f, 0f);
            viewRect.anchorMax = new Vector2(0.66f, 1f);
            viewRect.offsetMin = new Vector2(12f, 12f);
            viewRect.offsetMax = new Vector2(-6f, -12f);
            var rawImg = viewFrameGo.AddComponent<UnityEngine.UI.RawImage>();
            rawImg.color = Color.white;
            rawImg.raycastTarget = false;

            // Right 34% High-Res Cartography Tablet Dock
            var rightPanelGo = new GameObject("RightMapAndTelemetryDock");
            rightPanelGo.transform.SetParent(canvasGo.transform, false);
            var rightRect = rightPanelGo.AddComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(0.66f, 0f);
            rightRect.anchorMax = new Vector2(1f, 1f);
            rightRect.offsetMin = new Vector2(6f, 12f);
            rightRect.offsetMax = new Vector2(-12f, -12f);
            var rightBg = rightPanelGo.AddComponent<UnityEngine.UI.Image>();
            rightBg.color = Chu2uPalette.UiPanelDark;
            rightBg.raycastTarget = false;

            // Official Chu2u lime accent bar (#D4DA7B)
            var stripeGo = new GameObject("Chu2uAccentStripe");
            stripeGo.transform.SetParent(rightPanelGo.transform, false);
            var stripeRect = stripeGo.AddComponent<RectTransform>();
            stripeRect.anchorMin = new Vector2(0f, 1f);
            stripeRect.anchorMax = new Vector2(1f, 1f);
            stripeRect.pivot = new Vector2(0.5f, 1f);
            stripeRect.sizeDelta = new Vector2(0f, 8f);
            var stripeImg = stripeGo.AddComponent<UnityEngine.UI.Image>();
            stripeImg.color = Chu2uPalette.UiAccentLime;
            stripeImg.raycastTarget = false;

            Font uiFont = LoadBundledUiFont();

            // UI Builder Helpers (strictly following ui-ugui guidelines!)
            RectTransform MakePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color bgColor)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = aMin;
                rt.anchorMax = aMax;
                rt.offsetMin = oMin;
                rt.offsetMax = oMax;
                if (bgColor.a > 0f)
                {
                    var img = go.AddComponent<UnityEngine.UI.Image>();
                    img.color = bgColor;
                    img.raycastTarget = false;
                }
                return rt;
            }

            UnityEngine.UI.Text MakeLabel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, string text, int fontSize, Color color, TextAnchor align)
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
                lbl.text = text;
                lbl.fontSize = fontSize;
                lbl.color = color;
                lbl.alignment = align;
                lbl.raycastTarget = false;
                return lbl;
            }

            UnityEngine.UI.Button MakeButton(Transform parent, string name, string text, Color bgColor, Color textColor, int fontSize, float flexWeight, bool addHighlightOutline = false)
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
                img.color = bgColor;
                img.raycastTarget = true;
                var btn = go.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = img;

                if (addHighlightOutline)
                {
                    var outline = go.AddComponent<UnityEngine.UI.Outline>();
                    outline.effectColor = Chu2uPalette.UiAccentLime;
                    outline.effectDistance = new Vector2(2f, -2f);
                    outline.enabled = false;
                }

                MakeLabel(go.transform, "Label", Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f), text, fontSize, textColor, TextAnchor.MiddleCenter);
                return btn;
            }

            // =========================================================================
            // 1. HEADER & CLASSIC 3-STAGE ENCOUNTER RADAR BAR (y: 0.900 .. 0.990)
            // =========================================================================
            var headerBar = MakePanel(rightPanelGo.transform, "HeaderAndRadarBar", new Vector2(0f, 0.900f), new Vector2(1f, 0.990f), new Vector2(14f, 0f), new Vector2(-14f, 0f), Color.clear);

            var headerTxt = MakeLabel(headerBar, "HeaderText", new Vector2(0f, 0.50f), new Vector2(0.58f, 1f), Vector2.zero, Vector2.zero, "1F · 异常信号中庭", 24, Chu2uPalette.UiAccentLime, TextAnchor.MiddleLeft);
            var telemetryTxt = MakeLabel(headerBar, "TelemetryText", new Vector2(0f, 0f), new Vector2(0.58f, 0.52f), Vector2.zero, Vector2.zero, "POS (2,1) · N(北) · T:0", 16, new Color(0.78f, 0.83f, 0.90f, 1f), TextAnchor.MiddleLeft);

            // Encounter Radar Box (right 41%)
            var radarBox = MakePanel(headerBar, "EncounterRadarBox", new Vector2(0.59f, 0.08f), new Vector2(1f, 0.92f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.14f, 1f));
            var radarOrbGo = new GameObject("RadarSignalOrb");
            radarOrbGo.transform.SetParent(radarBox, false);
            var radarOrbRt = radarOrbGo.AddComponent<RectTransform>();
            radarOrbRt.anchorMin = new Vector2(0.05f, 0.5f);
            radarOrbRt.anchorMax = new Vector2(0.05f, 0.5f);
            radarOrbRt.pivot = new Vector2(0f, 0.5f);
            radarOrbRt.sizeDelta = new Vector2(36f, 36f);
            radarOrbRt.anchoredPosition = new Vector2(6f, 0f);
            radarOrbRt.localEulerAngles = new Vector3(0f, 0f, 45f); // Crisp diamond signal crystal!
            var radarOrbImg = radarOrbGo.AddComponent<UnityEngine.UI.Image>();
            radarOrbImg.color = Chu2uPalette.RadarSafeGreen;
            radarOrbImg.raycastTarget = false;

            var radarTierTxt = MakeLabel(radarBox, "RadarTierText", new Vector2(0.28f, 0.48f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero, "雷达: 安全 (0%)", 17, Chu2uPalette.RadarSafeGreen, TextAnchor.MiddleLeft);

            var radarBarBg = MakePanel(radarBox, "RadarBarBg", new Vector2(0.28f, 0.14f), new Vector2(0.95f, 0.38f), Vector2.zero, Vector2.zero, new Color(0.18f, 0.22f, 0.29f, 1f));
            var radarBarFillGo = new GameObject("RadarBarFill");
            radarBarFillGo.transform.SetParent(radarBarBg, false);
            var radarFillRt = radarBarFillGo.AddComponent<RectTransform>();
            radarFillRt.anchorMin = new Vector2(0f, 0f);
            radarFillRt.anchorMax = new Vector2(0.01f, 1f);
            radarFillRt.offsetMin = Vector2.zero;
            radarFillRt.offsetMax = Vector2.zero;
            var radarFillImg = radarBarFillGo.AddComponent<UnityEngine.UI.Image>();
            radarFillImg.color = Chu2uPalette.RadarSafeGreen;
            radarFillImg.raycastTarget = false;

            // =========================================================================
            // 2. INTERACTIVE 12x12 SQUARE MAP BOARD (y: 0.390 .. 0.892)
            // =========================================================================
            var mapFrame = MakePanel(rightPanelGo.transform, "MapBoardFrame", new Vector2(0.03f, 0.390f), new Vector2(0.97f, 0.892f), Vector2.zero, Vector2.zero, new Color(0.09f, 0.11f, 0.16f, 1f));

            var mapCanvasGo = new GameObject("MapCanvasRawImage");
            mapCanvasGo.transform.SetParent(mapFrame, false);
            var mapCanvasRt = mapCanvasGo.AddComponent<RectTransform>();
            mapCanvasRt.anchorMin = Vector2.zero;
            mapCanvasRt.anchorMax = Vector2.one;
            mapCanvasRt.offsetMin = new Vector2(6f, 6f);
            mapCanvasRt.offsetMax = new Vector2(-6f, -6f);
            var mapAspect = mapCanvasGo.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            mapAspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            mapAspect.aspectRatio = 1f;
            var mapRawImg = mapCanvasGo.AddComponent<UnityEngine.UI.RawImage>();
            mapRawImg.color = Color.white;
            mapRawImg.raycastTarget = true;

            // Live Player Directional Arrow Overlay (raycastTarget = false so clicks reach mapRawImg!)
            var playerArrowGo = new GameObject("PlayerArrowMarker");
            playerArrowGo.transform.SetParent(mapCanvasGo.transform, false);
            var playerArrowRt = playerArrowGo.AddComponent<RectTransform>();
            playerArrowRt.anchorMin = new Vector2(0.5f, 0.5f);
            playerArrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerArrowRt.sizeDelta = new Vector2(30f, 30f);
            var playerArrowImg = playerArrowGo.AddComponent<UnityEngine.UI.Image>();
            playerArrowImg.color = Color.white;
            playerArrowImg.raycastTarget = false;

            // Live Visible FOE Blip Overlay (strictly hidden when outside facing FOV!)
            var foeBlipGo = new GameObject("LiveFoeBlipMarker");
            foeBlipGo.transform.SetParent(mapCanvasGo.transform, false);
            var foeBlipRt = foeBlipGo.AddComponent<RectTransform>();
            foeBlipRt.anchorMin = new Vector2(0.5f, 0.5f);
            foeBlipRt.anchorMax = new Vector2(0.5f, 0.5f);
            foeBlipRt.sizeDelta = new Vector2(30f, 30f);
            var foeBlipImg = foeBlipGo.AddComponent<UnityEngine.UI.Image>();
            foeBlipImg.color = Color.white;
            foeBlipImg.raycastTarget = false;
            foeBlipGo.SetActive(false);

            // Live Visible Wandering Enemy Blip Overlays (amber-gold, Refrain radar spawns, strictly FOV-gated!)
            var wanderingBlipRts = new RectTransform[DungeonWanderingEnemyManager.MaxConcurrentEnemies];
            for (int w = 0; w < wanderingBlipRts.Length; w++)
            {
                var wGo = new GameObject($"WanderingBlipMarker_{w}");
                wGo.transform.SetParent(mapCanvasGo.transform, false);
                var wRt = wGo.AddComponent<RectTransform>();
                wRt.anchorMin = new Vector2(0.5f, 0.5f);
                wRt.anchorMax = new Vector2(0.5f, 0.5f);
                wRt.sizeDelta = new Vector2(26f, 26f);
                var wImg = wGo.AddComponent<UnityEngine.UI.Image>();
                wImg.color = Color.white;
                wImg.raycastTarget = false;
                wGo.SetActive(false);
                wanderingBlipRts[w] = wRt;
            }

            var mapBoard = mapCanvasGo.AddComponent<DungeonMapBoardController>();

            // =========================================================================
            // 3. CARTOGRAPHY TOOLBAR (y: 0.135 .. 0.382)
            // =========================================================================
            var toolbar = MakePanel(rightPanelGo.transform, "CartographyToolbar", new Vector2(0.025f, 0.135f), new Vector2(0.975f, 0.382f), Vector2.zero, Vector2.zero, new Color(0.09f, 0.11f, 0.16f, 1f));

            // Row 1: 4 Tool Mode Tabs (y: 0.77 .. 0.96)
            var toolRow = MakePanel(toolbar, "ToolModeRow", new Vector2(0.015f, 0.77f), new Vector2(0.985f, 0.96f), Vector2.zero, Vector2.zero, Color.clear);
            var toolLayout = toolRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            toolLayout.spacing = 6f;
            toolLayout.childControlWidth = true;
            toolLayout.childControlHeight = true;
            toolLayout.childForceExpandWidth = true;
            toolLayout.childForceExpandHeight = true;

            Color btnDark = new Color(0.18f, 0.22f, 0.30f, 1f);
            var toolBrushBtn = MakeButton(toolRow, "BtnToolBrush", "涂色画笔", btnDark, Chu2uPalette.UiTextLight, 17, 1f);
            var toolWallBtn  = MakeButton(toolRow, "BtnToolWall",  "画墙线",   btnDark, Chu2uPalette.UiTextLight, 17, 1f);
            var toolPinBtn   = MakeButton(toolRow, "BtnToolPin",   "图钉标记", btnDark, Chu2uPalette.UiTextLight, 17, 1f);
            var toolMemoBtn  = MakeButton(toolRow, "BtnToolMemo",  "格子备注", btnDark, Chu2uPalette.UiTextLight, 17, 1f);

            // Row 2: Context Sub-Panels (y: 0.40 .. 0.74)
            var contextZone = MakePanel(toolbar, "ToolContextZone", new Vector2(0.015f, 0.40f), new Vector2(0.985f, 0.74f), Vector2.zero, Vector2.zero, Color.clear);

            // 2a. Floor Brush Swatches
            var brushPanel = MakePanel(contextZone, "BrushPalettePanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            var brushLayout = brushPanel.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            brushLayout.spacing = 6f;
            brushLayout.padding = new RectOffset(0, 0, 8, 8);
            brushLayout.childControlWidth = true;
            brushLayout.childControlHeight = true;
            brushLayout.childForceExpandWidth = true;
            brushLayout.childForceExpandHeight = true;

            var brushButtons = new[]
            {
                MakeButton(brushPanel, "SwatchStd",     "标准通路", new Color32(214, 207, 188, 255), new Color(0.12f, 0.14f, 0.18f, 1f), 16, 1f, true),
                MakeButton(brushPanel, "SwatchSafe",    "安全薄荷", new Color32(138, 214, 158, 255), new Color(0.10f, 0.16f, 0.12f, 1f), 16, 1f, true),
                MakeButton(brushPanel, "SwatchHazard",  "裂隙/危险", new Color32(94, 168, 230, 255),  new Color(0.08f, 0.12f, 0.18f, 1f), 16, 1f, true),
                MakeButton(brushPanel, "SwatchSpecial", "重点金标", new Color32(236, 196, 91, 255),  new Color(0.16f, 0.12f, 0.05f, 1f), 16, 1f, true),
                MakeButton(brushPanel, "SwatchErase",   "橡皮擦",   new Color(0.24f, 0.20f, 0.24f, 1f), Chu2uPalette.UiTextLight, 16, 0.85f, true)
            };

            // 2b. Wall Pen Tip Panel
            var wallPanel = MakePanel(contextZone, "WallTipPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.13f, 0.16f, 0.22f, 1f));
            MakeLabel(wallPanel, "WallTipText", Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f),
                "画墙模式：鼠标移近任意格子的四条边缘\n左键点击/拖动绘制白墙 · 右键点击/拖动擦除墙线", 16, Chu2uPalette.UiTextLight, TextAnchor.MiddleCenter);
            wallPanel.gameObject.SetActive(false);

            // 2c. 8-Pin Stamp Grid (2 rows x 4 cols)
            var pinPanel = MakePanel(contextZone, "PinPalettePanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            var pinRowTop = MakePanel(pinPanel, "PinRowTop", new Vector2(0f, 0.52f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, Color.clear);
            var pinRowBot = MakePanel(pinPanel, "PinRowBot", new Vector2(0f, 0f), new Vector2(1f, 0.48f), Vector2.zero, Vector2.zero, Color.clear);
            foreach (var pr in new[] { pinRowTop, pinRowBot })
            {
                var hl = pr.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hl.spacing = 6f;
                hl.childControlWidth = true;
                hl.childControlHeight = true;
                hl.childForceExpandWidth = true;
                hl.childForceExpandHeight = true;
            }

            var pinButtons = new[]
            {
                MakeButton(pinRowTop, "PinDoor",      "门",     btnDark, new Color32(126, 194, 248, 255), 16, 1f, true),
                MakeButton(pinRowTop, "PinShortcut",  "单向捷径", btnDark, new Color32(138, 232, 130, 255), 15, 1f, true),
                MakeButton(pinRowTop, "PinChest",     "未开宝箱", btnDark, new Color32(248, 204, 88, 255),  15, 1f, true),
                MakeButton(pinRowTop, "PinChestOpen", "已开宝箱", btnDark, new Color32(180, 188, 202, 255), 15, 1f, true),
                MakeButton(pinRowBot, "PinStairs",    "楼梯",   btnDark, new Color32(128, 220, 250, 255), 16, 1f, true),
                MakeButton(pinRowBot, "PinFoe",       "FOE",    btnDark, new Color32(245, 110, 125, 255), 16, 1f, true),
                MakeButton(pinRowBot, "PinEvent",     "事件 !", btnDark, new Color32(255, 228, 108, 255), 16, 1f, true),
                MakeButton(pinRowBot, "PinGather",    "信标 *", btnDark, new Color32(132, 244, 184, 255), 16, 1f, true)
            };
            pinPanel.gameObject.SetActive(false);

            // 2d. Memo Editor Panel (InputField + Save/Clear + Quick Preset Chips)
            var memoPanel = MakePanel(contextZone, "MemoEditorPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            var memoTop = MakePanel(memoPanel, "MemoInputRow", new Vector2(0f, 0.50f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, Color.clear);
            var memoInputGo = new GameObject("MemoInputField");
            memoInputGo.transform.SetParent(memoTop, false);
            var memoInputRt = memoInputGo.AddComponent<RectTransform>();
            memoInputRt.anchorMin = new Vector2(0f, 0.04f);
            memoInputRt.anchorMax = new Vector2(0.70f, 0.96f);
            memoInputRt.offsetMin = Vector2.zero;
            memoInputRt.offsetMax = Vector2.zero;
            var memoInputBg = memoInputGo.AddComponent<UnityEngine.UI.Image>();
            memoInputBg.color = new Color(0.14f, 0.18f, 0.25f, 1f);
            memoInputBg.raycastTarget = true;

            var memoPlaceholder = MakeLabel(memoInputGo.transform, "Placeholder", Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f), "点击格子并输入备注...", 15, new Color(0.55f, 0.62f, 0.72f, 1f), TextAnchor.MiddleLeft);
            var memoTextComp = MakeLabel(memoInputGo.transform, "Text", Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f), string.Empty, 16, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);
            var memoInput = memoInputGo.AddComponent<UnityEngine.UI.InputField>();
            memoInput.textComponent = memoTextComp;
            memoInput.placeholder = memoPlaceholder;
            memoInput.targetGraphic = memoInputBg;
            memoInput.characterLimit = 28;

            var memoBtnGroup = MakePanel(memoTop, "MemoActionBtns", new Vector2(0.715f, 0.04f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, Color.clear);
            var memoBtnHl = memoBtnGroup.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            memoBtnHl.spacing = 4f;
            memoBtnHl.childControlWidth = true;
            memoBtnHl.childControlHeight = true;
            memoBtnHl.childForceExpandWidth = true;
            memoBtnHl.childForceExpandHeight = true;
            var memoSaveBtn  = MakeButton(memoBtnGroup, "BtnMemoSave",  "保存", new Color(0.24f, 0.34f, 0.24f, 1f), Chu2uPalette.UiTextLight, 15, 1f);
            var memoClearBtn = MakeButton(memoBtnGroup, "BtnMemoClear", "清除", new Color(0.32f, 0.20f, 0.22f, 1f), Chu2uPalette.UiTextLight, 15, 1f);

            var memoPresetsRow = MakePanel(memoPanel, "MemoPresetsRow", new Vector2(0f, 0f), new Vector2(1f, 0.44f), Vector2.zero, Vector2.zero, Color.clear);
            var presetHl = memoPresetsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            presetHl.spacing = 5f;
            presetHl.childControlWidth = true;
            presetHl.childControlHeight = true;
            presetHl.childForceExpandWidth = true;
            presetHl.childForceExpandHeight = true;
            string[] presetStrings = { "裂隙对面宝箱", "FOE巡逻", "单向捷径", "危险绕行" };
            var presetBtns = new UnityEngine.UI.Button[presetStrings.Length];
            for (int i = 0; i < presetStrings.Length; i++)
            {
                presetBtns[i] = MakeButton(memoPresetsRow, $"BtnPreset_{i}", presetStrings[i], new Color(0.15f, 0.19f, 0.26f, 1f), Chu2uPalette.UiAccentLime, 14, 1f);
            }
            memoPanel.gameObject.SetActive(false);

            // Row 3: Auto-Map Mode & Undo/Redo/Clear Utility Bar (y: 0.19 .. 0.36)
            var utilRow = MakePanel(toolbar, "UtilityRow", new Vector2(0.015f, 0.19f), new Vector2(0.985f, 0.36f), Vector2.zero, Vector2.zero, Color.clear);
            var utilHl = utilRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            utilHl.spacing = 6f;
            utilHl.childControlWidth = true;
            utilHl.childControlHeight = true;
            utilHl.childForceExpandWidth = true;
            utilHl.childForceExpandHeight = true;

            var autoMapBtn = MakeButton(utilRow, "BtnAutoMapCycle", "自动: 脚底+墙", new Color(0.20f, 0.28f, 0.26f, 1f), Chu2uPalette.UiAccentLime, 16, 1.8f);
            var autoMapLbl = autoMapBtn.GetComponentInChildren<UnityEngine.UI.Text>();
            var undoBtn    = MakeButton(utilRow, "BtnUndo", "撤销", btnDark, Chu2uPalette.UiTextLight, 16, 1f);
            var redoBtn    = MakeButton(utilRow, "BtnRedo", "重做", btnDark, Chu2uPalette.UiTextLight, 16, 1f);
            var clearBtn   = MakeButton(utilRow, "BtnClearMap", "清空", new Color(0.28f, 0.18f, 0.20f, 1f), Chu2uPalette.UiTextLight, 16, 0.9f);

            // Row 4: Always-Visible Compact Control Cheat Sheet (y: 0.02 .. 0.17)
            MakeLabel(toolbar, "ControlsCheatSheet", new Vector2(0.015f, 0.02f), new Vector2(0.985f, 0.17f), Vector2.zero, Vector2.zero,
                "WASD 移动 | Shift+WASD 平移 | Q/E 转身 | Space 待机 | F 交互 | B 2波战 / Shift+B FOE战", 13, new Color(0.64f, 0.71f, 0.82f, 1f), TextAnchor.MiddleCenter);

            // =========================================================================
            // 4. BOTTOM HOVER MEMO & EVENT TOAST BAR (y: 0.014 .. 0.124)
            // =========================================================================
            var toastBox = MakePanel(rightPanelGo.transform, "ToastAndMemoBar", new Vector2(0.025f, 0.014f), new Vector2(0.975f, 0.124f), Vector2.zero, Vector2.zero,
                new Color(Chu2uPalette.UiPanelBorder.r * 0.55f, Chu2uPalette.UiPanelBorder.g * 0.55f, Chu2uPalette.UiPanelBorder.b * 0.55f, 0.95f));
            var hoverInfoTxt = MakeLabel(toastBox, "HoverInfoText", new Vector2(0f, 0.58f), new Vector2(1f, 0.98f), new Vector2(12f, 0f), new Vector2(-12f, 0f),
                "地图提示：左键绘制，右键擦除（远方宝箱需手动标记！）", 15, Chu2uPalette.UiAccentLime, TextAnchor.MiddleLeft);
            var toastTxt = MakeLabel(toastBox, "ToastText", new Vector2(0f, 0.04f), new Vector2(1f, 0.58f), new Vector2(12f, 0f), new Vector2(-12f, 0f),
                string.Empty, 17, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);

            // =========================================================================
            // 5. FULL-VIEWPORT ETRIAN ODYSSEY / REFRAIN BATTLE HUD OVERLAY
            //    (Expands 3D viewport to 100% widescreen; keeps >78% center unobstructed!)
            // =========================================================================
            var battleOverlayGo = new GameObject("FullScreenBattleOverlay");
            battleOverlayGo.transform.SetParent(canvasGo.transform, false);
            var battleOverlayRt = battleOverlayGo.AddComponent<RectTransform>();
            battleOverlayRt.anchorMin = Vector2.zero;
            battleOverlayRt.anchorMax = Vector2.one;
            battleOverlayRt.offsetMin = Vector2.zero;
            battleOverlayRt.offsetMax = Vector2.zero;

            // 5.1 Top-Left Compact Encounter, Formation & Hidden Support Pill (x: 0.012..0.325, y: 0.885..0.985)
            var bHeader = MakePanel(battleOverlayGo.transform, "BattleFormationPill", new Vector2(0.012f, 0.885f), new Vector2(0.325f, 0.985f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.15f, 0.84f));
            var bLeftStripe = MakePanel(bHeader, "LimeAccentEdge", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(6f, 0f), Chu2uPalette.UiAccentLime);
            var bTitleTxt = MakeLabel(bHeader, "BattleTitleText", new Vector2(0.03f, 0.62f), new Vector2(0.98f, 0.96f), Vector2.zero, Vector2.zero, "异常粉丝团 · 两波连战 [波次 1/2]", 19, Chu2uPalette.UiAccentLime, TextAnchor.MiddleLeft);
            var bFormTxt  = MakeLabel(bHeader, "FormationBannerText", new Vector2(0.03f, 0.30f), new Vector2(0.98f, 0.62f), Vector2.zero, Vector2.zero, "阵型：星猫护卫阵", 14, new Color(0.75f, 0.94f, 0.82f, 1f), TextAnchor.MiddleLeft);
            var hiddenSupportLbl = MakeLabel(bHeader, "HiddenSupportSummary", new Vector2(0.03f, 0.02f), new Vector2(0.98f, 0.32f), Vector2.zero, Vector2.zero, "隐藏支援 2/4", 13, new Color(0.84f, 0.88f, 0.95f, 0.92f), TextAnchor.MiddleLeft);

            // 5.2 Top-Center Compact Fading Combat Log Queue + Click-to-Expand History Drawer (x: 0.340..0.775, y: 0.868..0.985)
            var logZone = MakePanel(battleOverlayGo.transform, "TopFadingLogZone", new Vector2(0.340f, 0.868f), new Vector2(0.775f, 0.985f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.09f, 0.14f, 0.72f));
            var logZoneImg = logZone.GetComponent<UnityEngine.UI.Image>();
            logZoneImg.raycastTarget = true;
            var logToggleBtn = logZone.gameObject.AddComponent<UnityEngine.UI.Button>();
            logToggleBtn.targetGraphic = logZoneImg;
            logToggleBtn.transition = UnityEngine.UI.Selectable.Transition.None;

            var logToggleLbl = MakeLabel(logZone, "HistoryToggleBadge", new Vector2(0.84f, 0.68f), new Vector2(0.99f, 0.96f), Vector2.zero, Vector2.zero, "历史 ▼", 14, Chu2uPalette.UiAccentLime, TextAnchor.MiddleRight);

            var fadingQueueLabels = new UnityEngine.UI.Text[3];
            var fadingQueueGroups = new CanvasGroup[3];
            for (int q = 0; q < 3; q++)
            {
                float yMax = 0.96f - q * 0.31f;
                float yMin = yMax - 0.31f;
                var rowGo = new GameObject($"FadingLogRow_{q}");
                rowGo.transform.SetParent(logZone, false);
                var rowRt = rowGo.AddComponent<RectTransform>();
                rowRt.anchorMin = new Vector2(0.02f, yMin);
                rowRt.anchorMax = new Vector2(0.84f, yMax);
                rowRt.offsetMin = Vector2.zero;
                rowRt.offsetMax = Vector2.zero;
                var cg = rowGo.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.blocksRaycasts = false;
                var txt = rowGo.AddComponent<UnityEngine.UI.Text>();
                txt.font = uiFont;
                txt.fontSize = q == 2 ? 16 : 15;
                txt.color = q == 2 ? Chu2uPalette.UiTextLight : new Color(0.82f, 0.87f, 0.94f, 0.95f);
                txt.alignment = TextAnchor.MiddleLeft;
                txt.raycastTarget = false;
                fadingQueueLabels[q] = txt;
                fadingQueueGroups[q] = cg;
            }

            var historyDrawer = MakePanel(battleOverlayGo.transform, "CombatHistoryDrawer", new Vector2(0.340f, 0.440f), new Vector2(0.775f, 0.862f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.08f, 0.13f, 0.94f));
            MakeLabel(historyDrawer, "HistoryTitle", new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.99f), Vector2.zero, Vector2.zero, "战斗日志历史（再次点击上方日志区收起）", 14, Chu2uPalette.UiAccentLime, TextAnchor.MiddleLeft);
            var historyDrawerTxt = MakeLabel(historyDrawer, "HistoryBody", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.89f), Vector2.zero, Vector2.zero, string.Empty, 14, Chu2uPalette.UiTextLight, TextAnchor.UpperLeft);
            historyDrawer.gameObject.SetActive(false);

            // 5.3 Bottom-Center 4-Member Party Bar with Generated Anime Chibi Head Portraits (x: 0.215..0.785, y: 0.015..0.155)
            var partyBar = MakePanel(battleOverlayGo.transform, "BottomPartyPortraitBar", new Vector2(0.215f, 0.015f), new Vector2(0.785f, 0.155f), Vector2.zero, Vector2.zero, Color.clear);
            var partyHl = partyBar.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            partyHl.spacing = 10f;
            partyHl.childControlWidth = true;
            partyHl.childControlHeight = true;
            partyHl.childForceExpandWidth = true;
            partyHl.childForceExpandHeight = true;

            var allyCardRects = new RectTransform[4];
            var allyPortraits = new UnityEngine.UI.Image[4];
            var allyCardNames = new UnityEngine.UI.Text[4];
            var allyCardStats = new UnityEngine.UI.Text[4];
            var allyHpFills   = new UnityEngine.UI.Image[4];
            var allySpFills   = new UnityEngine.UI.Image[4];

            for (int i = 0; i < 4; i++)
            {
                var cardGo = new GameObject($"PartyPortraitCard_{i}");
                cardGo.transform.SetParent(partyBar, false);
                var cardRt = cardGo.AddComponent<RectTransform>();
                var cle = cardGo.AddComponent<UnityEngine.UI.LayoutElement>();
                cle.minWidth = 0f; cle.preferredWidth = 0f; cle.flexibleWidth = 1f; cle.flexibleHeight = 1f;
                var cbg = cardGo.AddComponent<UnityEngine.UI.Image>();
                cbg.color = new Color(0.11f, 0.14f, 0.20f, 0.90f);
                cbg.raycastTarget = false;
                var col = cardGo.AddComponent<UnityEngine.UI.Outline>();
                col.effectColor = Chu2uPalette.UiAccentLime;
                col.effectDistance = new Vector2(3f, -3f);
                col.enabled = false;

                // Square chibi head portrait on left side of card!
                var portFrame = MakePanel(cardGo.transform, "PortraitFrame", new Vector2(0.03f, 0.08f), new Vector2(0.42f, 0.92f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.14f, 1f));
                var portGo = new GameObject("PortraitImage");
                portGo.transform.SetParent(portFrame, false);
                var portRt = portGo.AddComponent<RectTransform>();
                portRt.anchorMin = Vector2.zero;
                portRt.anchorMax = Vector2.one;
                portRt.offsetMin = new Vector2(2f, 2f);
                portRt.offsetMax = new Vector2(-2f, -2f);
                var portArf = portGo.AddComponent<UnityEngine.UI.AspectRatioFitter>();
                portArf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
                portArf.aspectRatio = 1f;
                var portImg = portGo.AddComponent<UnityEngine.UI.Image>();
                portImg.preserveAspect = true;
                portImg.raycastTarget = false;

                allyCardRects[i] = cardRt;
                allyPortraits[i] = portImg;
                allyCardNames[i] = MakeLabel(cardGo.transform, "Name", new Vector2(0.45f, 0.62f), new Vector2(0.97f, 0.94f), Vector2.zero, Vector2.zero, "羽啾 [前]", 15, Chu2uPalette.UiTextLight, TextAnchor.MiddleLeft);
                allyCardStats[i] = MakeLabel(cardGo.transform, "Stats", new Vector2(0.45f, 0.36f), new Vector2(0.97f, 0.62f), Vector2.zero, Vector2.zero, "HP 136/136", 13, new Color(0.84f, 0.89f, 0.95f, 1f), TextAnchor.MiddleLeft);

                var hpBg = MakePanel(cardGo.transform, "HpBarBg", new Vector2(0.45f, 0.21f), new Vector2(0.96f, 0.33f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.14f, 1f));
                var hpFillRt = MakePanel(hpBg, "HpFill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Chu2uPalette.RadarSafeGreen);
                allyHpFills[i] = hpFillRt.GetComponent<UnityEngine.UI.Image>();

                var spBg = MakePanel(cardGo.transform, "SpBarBg", new Vector2(0.45f, 0.08f), new Vector2(0.96f, 0.18f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.14f, 1f));
                var spFillRt = MakePanel(spBg, "SpFill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.42f, 0.72f, 0.97f, 1f));
                allySpFills[i] = spFillRt.GetComponent<UnityEngine.UI.Image>();
            }

            // 5.4 Bottom-Left Compact Floating JRPG Command Menu (x: 0.012..0.205, y: 0.015..0.415)
            var cmdDeckRoot = MakePanel(battleOverlayGo.transform, "BattleCommandDeck", new Vector2(0.012f, 0.015f), new Vector2(0.205f, 0.415f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.15f, 0.88f));
            var actorPromptLbl = MakeLabel(cmdDeckRoot, "ActorPromptLabel", new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.98f), Vector2.zero, Vector2.zero, "【羽啾】回合", 16, Chu2uPalette.UiAccentLime, TextAnchor.MiddleLeft);

            var skillCol = MakePanel(cmdDeckRoot, "SkillColumn", new Vector2(0.04f, 0.27f), new Vector2(0.96f, 0.87f), Vector2.zero, Vector2.zero, Color.clear);
            var skillVl = skillCol.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            skillVl.spacing = 4f;
            skillVl.childControlWidth = true;
            skillVl.childControlHeight = true;
            skillVl.childForceExpandWidth = true;
            skillVl.childForceExpandHeight = true;

            var skillBtns = new UnityEngine.UI.Button[5];
            var skillLbls = new UnityEngine.UI.Text[5];
            for (int i = 0; i < 5; i++)
            {
                var sb = MakeButton(skillCol, $"SkillBtn_{i}", $"[{i + 1}] Skill", btnDark, Chu2uPalette.UiTextLight, 14, 1f, addHighlightOutline: true);
                skillBtns[i] = sb;
                skillLbls[i] = sb.GetComponentInChildren<UnityEngine.UI.Text>();
            }

            var actRow = MakePanel(cmdDeckRoot, "ActionFooterRow", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.25f), Vector2.zero, Vector2.zero, Color.clear);
            var actHl = actRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            actHl.spacing = 4f;
            actHl.childControlWidth = true; actHl.childControlHeight = true; actHl.childForceExpandWidth = true; actHl.childForceExpandHeight = true;
            var confirmBtn = MakeButton(actRow, "BtnConfirmAction", "释放 Space", new Color(0.32f, 0.44f, 0.24f, 0.96f), Chu2uPalette.UiTextLight, 14, 1.5f);
            var guardBtn   = MakeButton(actRow, "BtnGuard",         "防御 G",    new Color(0.20f, 0.28f, 0.38f, 0.95f), Chu2uPalette.UiTextLight, 14, 1.0f);
            var fleeBtn    = MakeButton(actRow, "BtnFlee",          "撤退",      new Color(0.36f, 0.19f, 0.22f, 0.95f), Chu2uPalette.UiTextLight, 14, 0.8f);

            var skillDescLbl = MakeLabel(cmdDeckRoot, "SkillDescText", new Vector2(0.04f, 0.01f), new Vector2(0.96f, 0.11f), Vector2.zero, Vector2.zero, string.Empty, 12, new Color(0.84f, 0.90f, 0.78f, 0.95f), TextAnchor.MiddleLeft);

            // 5.5 Bottom-Right Compact 6x2 Enemy Target Selector (x: 0.795..0.988, y: 0.015..0.225)
            var bEnemyBox = MakePanel(battleOverlayGo.transform, "CompactEnemyGridPanel", new Vector2(0.795f, 0.015f), new Vector2(0.988f, 0.225f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.15f, 0.86f));
            var bEnemyHeader = MakeLabel(bEnemyBox, "EnemyGridHeader", new Vector2(0.03f, 0.81f), new Vector2(0.97f, 0.98f), Vector2.zero, Vector2.zero, "敌 6×2 站位", 13, new Color(0.98f, 0.76f, 0.80f, 1f), TextAnchor.MiddleLeft);
            var eRowBack  = MakePanel(bEnemyBox, "EnemyBackRow",  new Vector2(0.03f, 0.42f), new Vector2(0.97f, 0.79f), Vector2.zero, Vector2.zero, Color.clear);
            var eRowFront = MakePanel(bEnemyBox, "EnemyFrontRow", new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.40f), Vector2.zero, Vector2.zero, Color.clear);
            foreach (var er in new[] { eRowBack, eRowFront })
            {
                var hl = er.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hl.spacing = 3f;
                hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            }
            var enemySlotBtns = new UnityEngine.UI.Button[12];
            var enemySlotLbls = new UnityEngine.UI.Text[12];
            for (int i = 0; i < 12; i++)
            {
                Transform rowParent = i < 6 ? eRowBack : eRowFront;
                var sb = MakeButton(rowParent, $"EnemySlot_{i}", "·", new Color(0.11f, 0.14f, 0.20f, 0.85f), Chu2uPalette.UiTextLight, 11, 1f, addHighlightOutline: true);
                enemySlotBtns[i] = sb;
                enemySlotLbls[i] = sb.GetComponentInChildren<UnityEngine.UI.Text>();
            }

            // 5.6 Center-Screen Victory / Defeat Overlay (x: 0.28..0.72, y: 0.34..0.60)
            var outcomeRoot = MakePanel(battleOverlayGo.transform, "OutcomePanelRoot", new Vector2(0.28f, 0.34f), new Vector2(0.72f, 0.60f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.16f, 0.94f));
            var outOutline = outcomeRoot.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outOutline.effectColor = Chu2uPalette.UiAccentLime;
            outOutline.effectDistance = new Vector2(3f, -3f);
            var outcomeSummaryLbl = MakeLabel(outcomeRoot, "OutcomeSummaryText", new Vector2(0.05f, 0.38f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero, "★ 战斗胜利！", 20, Chu2uPalette.UiAccentLime, TextAnchor.MiddleCenter);
            var retRow = MakePanel(outcomeRoot, "ReturnBtnRow", new Vector2(0.22f, 0.10f), new Vector2(0.78f, 0.34f), Vector2.zero, Vector2.zero, Color.clear);
            var retHl = retRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            retHl.childControlWidth = true; retHl.childControlHeight = true; retHl.childForceExpandWidth = true; retHl.childForceExpandHeight = true;
            var returnBtn = MakeButton(retRow, "BtnReturnToDungeon", "返回迷宫探索 (Space / Enter)", new Color(0.32f, 0.44f, 0.24f, 1f), Chu2uPalette.UiTextLight, 18, 1f);
            outcomeRoot.gameObject.SetActive(false);

            battleOverlayGo.SetActive(false);

            // Fixed-Origin Pixel World Camera (50 deg oblique top-down -> Diagonal 3/4 Perspective on Battle!)
            var pixelCamGo = new GameObject("Main Camera (FixedOriginPixel)");
            pixelCamGo.tag = "MainCamera";
            var cam = pixelCamGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.18f, 1f);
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

            // Player Controller + Battle Stage + Battle Flow + HUD Wiring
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

            var battleFlow = presenterGo.AddComponent<BattleFlowController>();
            battleFlow.Configure(controller, presenter, battleStage, pixelCam, heroGo.transform);

            mapBoard.Configure(controller, mapRawImg, playerArrowRt, foeBlipRt, wanderingBlipRts);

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

            var battleHud = canvasGo.AddComponent<BattleHudController>();
            battleHud.ConfigureAll(
                battleFlow, viewRect, rightPanelGo, battleOverlayGo,
                bTitleTxt, bFormTxt, hiddenSupportLbl,
                logToggleBtn, logToggleLbl, fadingQueueLabels, fadingQueueGroups, historyDrawer.gameObject, historyDrawerTxt,
                allyCardRects, allyPortraits, allyCardNames, allyCardStats, allyHpFills, allySpFills,
                LoadPortraitSprite("Portrait_Chu2u.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Green.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Blue.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Yellow.png"),
                LoadPortraitSprite("Portrait_CosmicCat_Purple.png"),
                cmdDeckRoot.gameObject, actorPromptLbl, skillBtns, skillLbls, confirmBtn, guardBtn, fleeBtn, skillDescLbl,
                bEnemyBox.gameObject, bEnemyHeader, enemySlotBtns, enemySlotLbls,
                outcomeRoot.gameObject, outcomeSummaryLbl, returnBtn
            );

            // Pre-build initial EditMode visual preview so opening the scene immediately displays the atrium
            presenter.InitializeFloor();
            pixelCam.SnapCameraNow(instant: true);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ScenePath)));
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/ArtSandbox.unity", true)
            };
        }
    }
}
