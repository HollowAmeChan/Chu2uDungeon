using System.Collections.Generic;
using UnityEngine;
using Chu2uDungeon.PixelWorld;
using Chu2uDungeon.Core;
using Chu2uDungeon.Dungeon;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Instantiates the 3D modular 2m x 2m dungeon floor from a DungeonFloorAsset, applies automatic
    /// South-Wall cutaway (low sleek rim instead of blocking 2m wall), and syncs 3-state directional vision:
    /// - Unexplored: hidden
    /// - ExploredOutOfSight: stripped neutral grey floor & walls ONLY (all props/chests/FOEs hidden!)
    /// - VisibleInFacingFov: full bright color + all dynamic objects visible
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class DungeonScenePresenter : MonoBehaviour
    {
        readonly ActorAnimationClock actorClock = new ActorAnimationClock();

        public const float CellSize = 2.0f;

        [Header("Data & Visual Materials")]
        [SerializeField] private DungeonFloorAsset floorAsset;
        [SerializeField] private DungeonFloorAsset[] floorAssets;
        [SerializeField] private Material floorWarmMat;
        [SerializeField] private Material floorMintMat;
        [SerializeField] private Material chasmWaterMat;
        [SerializeField] private Material wallLightMat;
        [SerializeField] private Material wallTrimBlueMat;
        [SerializeField] private Material wallCapDarkMat;
        [SerializeField] private Material signalGreenMat;
        [SerializeField] private Material chestGoldMat;
        [SerializeField] private Material chestWoodMat;
        [SerializeField] private Material doorBlueMat;
        [SerializeField] private Material foeCosmicCatMat;
        [SerializeField] private GameObject foeMascotPrefab;
        [SerializeField] private GameObject[] wanderingEnemyPrefabs;
        [SerializeField] private Material wanderingAuraMat;

        [Header("F0 Bedroom and F1 Office Props")]
        [SerializeField] private GameObject[] scenePropPrefabs;
        [SerializeField] private GameObject[] sceneDecalPrefabs;
        [SerializeField] private GameObject bedroomFloorPrefab;
        [SerializeField] private GameObject bedroomWallPrefab;
        [SerializeField] private GameObject officeTerrazzoPrefab;
        [SerializeField] private GameObject officeCarpetPrefab;
        [SerializeField] private GameObject officeWallPrefab;
        [SerializeField] private Material unexploredFloorMat;
        [SerializeField] private Material unexploredWallMat;

        public void ConfigureSceneDressing(
            GameObject[] props, GameObject[] decals, GameObject bedroomFloor, GameObject bedroomWall,
            GameObject officeTerrazzo, GameObject officeCarpet, GameObject officeWall,
            Material unexploredFloor = null, Material unexploredWall = null)
        {
            scenePropPrefabs = props;
            sceneDecalPrefabs = decals;
            bedroomFloorPrefab = bedroomFloor;
            bedroomWallPrefab = bedroomWall;
            officeTerrazzoPrefab = officeTerrazzo;
            officeCarpetPrefab = officeCarpet;
            officeWallPrefab = officeWall;
            unexploredFloorMat = unexploredFloor;
            unexploredWallMat = unexploredWall;
        }

        [Header("F2 Viridis Modules and Props")]
        [SerializeField] private GameObject gardenSoilPrefab;
        [SerializeField] private GameObject gardenPathPrefab;
        [SerializeField] private GameObject conservatoryWallPrefab;
        [SerializeField] private GameObject labEpoxyPrefab;
        [SerializeField] private GameObject labAccentPrefab;
        [SerializeField] private GameObject labWallPrefab;
        [SerializeField] private GameObject[] viridisProps;
        [SerializeField] private GameObject[] viridisDecals;
        [SerializeField] private Material viridisUnexploredFloor;
        [SerializeField] private Material viridisUnexploredWall;

        public void ConfigureFloors(params DungeonFloorAsset[] assets) => floorAssets = assets;

        public void ConfigureViridisDressing(GameObject soil, GameObject path, GameObject greenhouseWall,
            GameObject epoxy, GameObject accent, GameObject laboratoryWall, GameObject[] props, GameObject[] decals,
            Material unseenFloor, Material unseenWall)
        {
            gardenSoilPrefab = soil;
            gardenPathPrefab = path;
            conservatoryWallPrefab = greenhouseWall;
            labEpoxyPrefab = epoxy;
            labAccentPrefab = accent;
            labWallPrefab = laboratoryWall;
            viridisProps = props;
            viridisDecals = decals;
            viridisUnexploredFloor = unseenFloor;
            viridisUnexploredWall = unseenWall;
        }

        [Header("Standardized Modular Prefabs (2m x 2m Seamless + Sockets)")]
        [SerializeField] private GameObject floorWarmPrefab;
        [SerializeField] private GameObject floorMintPrefab;
        [SerializeField] private GameObject chasmWaterPrefab;
        [SerializeField] private GameObject wallStandardPrefab;
        [SerializeField] private GameObject wallDoorPrefab;
        [SerializeField] private GameObject wallShortcutPrefab;

        [Header("Standardized Socket-Mountable Cutout Prop Prefabs")]
        [SerializeField] private GameObject propVineHangPrefab;
        [SerializeField] private GameObject propCornerFernPrefab;
        [SerializeField] private GameObject propChasmReedPrefab;
        [SerializeField] private GameObject propWallPosterPrefab;
        [SerializeField] private GameObject propCableLoopPrefab;
        [SerializeField] private GameObject propFloorMossPrefab;

        [Header("Minecraft-Style Alpha-Cutout Diorama Materials")]
        [SerializeField] private Material cutoutVineHangMat;
        [SerializeField] private Material cutoutCornerFernMat;
        [SerializeField] private Material cutoutChasmReedMat;
        [SerializeField] private Material cutoutWallPosterMat;
        [SerializeField] private Material cutoutCableLoopMat;
        [SerializeField] private Material cutoutFloorMossMat;
        [SerializeField] private Material cutoutSparkleMat;
        [SerializeField] private Material cutoutHoloRingMat;

        private class CellVisual
        {
            public GameObject Root;
            public GameObject PropRoot;
            public float VisibilityValue = 1f;
            public readonly List<GameObject> WallObjects = new List<GameObject>();
            public readonly List<Renderer> FloorRenderers = new List<Renderer>();
            public readonly List<Material[]> OriginalFloorMaterials = new List<Material[]>();
            public readonly List<GameObject> InteriorDressingObjects = new List<GameObject>();
            public readonly List<Renderer> StructuralRenderers = new List<Renderer>();
            public readonly List<GameObject> OneWayBlockers = new List<GameObject>();
            public DungeonPropKind PropKind;
        }

        private class WallDitherGroup
        {
            public GridCoord OwnerCell;
            public CardinalDirection Dir;
            public GridCoord NeighborCell;
            public Vector3 WorldCenter;
            public readonly List<Renderer> Renderers = new List<Renderer>();
            public readonly List<Material[]> OriginalMaterials = new List<Material[]>();
            public readonly List<GameObject> WallDecalObjects = new List<GameObject>();
            public float CurrentFade = 1f;
            public float TargetFade = 1f;
        }

        private class WanderingVisual
        {
            public GameObject Root;
            public GridCoord Coord;
            public Vector3 StartPos;
            public Vector3 EndPos;
            public float StepTimer;
            public bool IsStepping;
            public float TargetYaw;
        }

        private DungeonFloorModel _model;
        private CellVisual[] _cellVisuals;
        private readonly List<WallDitherGroup> _wallDitherGroups = new List<WallDitherGroup>();
        private Transform _generatedRoot;
        private GameObject _liveFoeRoot;
        private GridCoord _liveFoeCoord;
        private Vector3 _foeStartPos;
        private Vector3 _foeEndPos;
        private float _foeStepTimer;
        private bool _foeIsStepping;
        private float _foeTargetYaw;
        private bool _hasLiveFoe;
        private readonly Dictionary<string, WanderingVisual> _wanderingVisuals = new Dictionary<string, WanderingVisual>();
        private bool _battleTerrainMode;
        private Vector3 _battleAnchorWorld;
        private float _battleYawDegrees;
        private Material _battleFloorOverride;
        private float _exploreCameraYawDegrees = 14f;
        private float _exploreZoomScale = 1f;
        private Transform _trackedHeroTransform;
        private Transform _trackedCameraTransform;
        private GameObject _pathTargetMarker;
        private MaterialPropertyBlock _mpb;
        private static readonly int VisibilityPropId = Shader.PropertyToID("_Visibility");
        private static readonly int DitherFadePropId = Shader.PropertyToID("_DitherFade");
        private static readonly int GlobalPlayerPosId = Shader.PropertyToID("_Chu2uPlayerPos");
        private static readonly int GlobalCamPosId = Shader.PropertyToID("_Chu2uCamPos");
        private static readonly int GlobalDitherParamsId = Shader.PropertyToID("_Chu2uDitherParams");

        public DungeonFloorModel Model => _model;
        public int FloorCount => floorAssets != null && floorAssets.Length > 0 ? floorAssets.Length : floorAsset != null ? 1 : 0;
        public DungeonFloorAsset FloorAsset => GetFloorAsset(_activeFloorIndex);

        private int _activeFloorIndex;
        private bool IsViridis => _activeFloorIndex == 1;
        private Material ActiveUnexploredFloor => IsViridis && viridisUnexploredFloor != null ? viridisUnexploredFloor : unexploredFloorMat;
        private Material ActiveUnexploredWall => IsViridis && viridisUnexploredWall != null ? viridisUnexploredWall : unexploredWallMat;

        public DungeonFloorAsset GetFloorAsset(int index)
        {
            if (index < 0 || index >= FloorCount) return null;
            var listed = floorAssets != null && index < floorAssets.Length ? floorAssets[index] : null;
            return listed != null ? listed : index == 0 ? floorAsset : null;
        }

        public void ConfigureModularPrefabs(
            GameObject floorWarm, GameObject floorMint, GameObject chasmWater,
            GameObject wallStd, GameObject wallDoor, GameObject wallShortcut,
            GameObject vineHang, GameObject cornerFern, GameObject chasmReed,
            GameObject wallPoster, GameObject cableLoop, GameObject floorMoss)
        {
            floorWarmPrefab      = floorWarm;
            floorMintPrefab      = floorMint;
            chasmWaterPrefab     = chasmWater;
            wallStandardPrefab   = wallStd;
            wallDoorPrefab       = wallDoor;
            wallShortcutPrefab   = wallShortcut;
            propVineHangPrefab   = vineHang;
            propCornerFernPrefab = cornerFern;
            propChasmReedPrefab  = chasmReed;
            propWallPosterPrefab = wallPoster;
            propCableLoopPrefab  = cableLoop;
            propFloorMossPrefab  = floorMoss;
        }

        public void ConfigureSphereDitherTrackers(Transform heroTr, Transform camTr)
        {
            _trackedHeroTransform = heroTr;
            _trackedCameraTransform = camTr;
            PushGlobalSphereDitherUniforms();
        }

        public void SetPathTargetMarker(GridCoord? target)
        {
            if (!target.HasValue || _generatedRoot == null)
            {
                if (_pathTargetMarker != null) _pathTargetMarker.SetActive(false);
                return;
            }

            if (_pathTargetMarker == null)
            {
                _pathTargetMarker = new GameObject("_ClickPathTargetMarker");
                _pathTargetMarker.transform.SetParent(_generatedRoot, false);
                const float span = 1.44f;
                const float thick = 0.08f;
                const float h = 0.025f;
                float half = span * 0.5f;
                Material m = signalGreenMat != null ? signalGreenMat : chestGoldMat;
                AddBox(_pathTargetMarker.transform, "RimN", new Vector3(0f, h,  half), new Vector3(span + thick, 0.02f, thick), m);
                AddBox(_pathTargetMarker.transform, "RimS", new Vector3(0f, h, -half), new Vector3(span + thick, 0.02f, thick), m);
                AddBox(_pathTargetMarker.transform, "RimE", new Vector3( half, h, 0f), new Vector3(thick, 0.02f, span + thick), m);
                AddBox(_pathTargetMarker.transform, "RimW", new Vector3(-half, h, 0f), new Vector3(thick, 0.02f, span + thick), m);
            }

            _pathTargetMarker.transform.position = GridToWorld(target.Value, 0.02f);
            _pathTargetMarker.SetActive(true);
        }

        public void ConfigureMaterials(
            DungeonFloorAsset asset,
            Material floorWarm, Material floorMint, Material chasmWater,
            Material wallLight, Material wallTrimBlue, Material wallCapDark,
            Material signalGreen, Material chestGold, Material chestWood,
            Material doorBlue, Material foeCat, GameObject foePrefab = null,
            GameObject[] wanderingPrefabs = null, Material wanderingAura = null)
        {
            floorAsset = asset;
            floorWarmMat = floorWarm;
            floorMintMat = floorMint;
            chasmWaterMat = chasmWater;
            wallLightMat = wallLight;
            wallTrimBlueMat = wallTrimBlue;
            wallCapDarkMat = wallCapDark;
            signalGreenMat = signalGreen;
            chestGoldMat = chestGold;
            chestWoodMat = chestWood;
            doorBlueMat = doorBlue;
            foeCosmicCatMat = foeCat;
            foeMascotPrefab = foePrefab;
            wanderingEnemyPrefabs = wanderingPrefabs;
            wanderingAuraMat = wanderingAura;
        }

        public void ConfigureCutoutMaterials(
            Material vineHang, Material cornerFern, Material chasmReed,
            Material wallPoster, Material cableLoop, Material floorMoss,
            Material sparkle, Material holoRing)
        {
            cutoutVineHangMat   = vineHang;
            cutoutCornerFernMat = cornerFern;
            cutoutChasmReedMat  = chasmReed;
            cutoutWallPosterMat = wallPoster;
            cutoutCableLoopMat  = cableLoop;
            cutoutFloorMossMat  = floorMoss;
            cutoutSparkleMat    = sparkle;
            cutoutHoloRingMat   = holoRing;
        }

        public Vector3 GridToWorld(GridCoord c, float y = 0f)
        {
            return new Vector3(c.X * CellSize, y, c.Y * CellSize);
        }

        public DungeonFloorModel InitializeFloor()
        {
            var asset = GetFloorAsset(0);
            if (asset == null)
            {
                Debug.LogError("[DungeonScenePresenter] FloorAsset is null.");
                return null;
            }
            var model = asset.CreateRuntimeModel();
            ShowFloor(0, model);
            return model;
        }

        public void ShowFloor(int index, DungeonFloorModel model)
        {
            _activeFloorIndex = index;
            _model = model;
            _mpb ??= new MaterialPropertyBlock();
            RebuildGeometry();
            CaptureOriginalMaterials();
            RefreshVisibility();
            UpdateWallDitherTargetsAndApply(instant: true);
        }

        private void RebuildGeometry()
        {
            // Use the baked child on the first runtime build. Retire it immediately before the new floor appears.
            Transform previous = _generatedRoot != null ? _generatedRoot : transform.Find("_GeneratedDungeonGeometry");
            if (previous != null)
            {
                previous.name = "_RetiredDungeonGeometry";
                previous.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(previous.gameObject);
                else DestroyImmediate(previous.gameObject);
            }

            _generatedRoot = new GameObject("_GeneratedDungeonGeometry").transform;
            _generatedRoot.SetParent(transform, false);
            _wallDitherGroups.Clear();
            _liveFoeRoot = null;
            _hasLiveFoe = false;
            _foeIsStepping = false;
            _wanderingVisuals.Clear();

            int total = _model.Width * _model.Height;
            _cellVisuals = new CellVisual[total];

            for (int y = 0; y < _model.Height; y++)
            {
                for (int x = 0; x < _model.Width; x++)
                {
                    var coord = new GridCoord(x, y);
                    DungeonCellData cell = _model.GetCell(coord);
                    if (cell.Floor == DungeonFloorKind.Void) continue;

                    var cv = new CellVisual { PropKind = cell.Prop };
                    var tileRoot = new GameObject($"Cell_{x}_{y}");
                    tileRoot.transform.SetParent(_generatedRoot, false);
                    tileRoot.transform.localPosition = GridToWorld(coord);
                    cv.Root = tileRoot;

                    // 1. Standardized Seamless 2.0m x 2.0m Floor / Chasm Prefabs (ZERO seam gaps!) + Mount Sockets!
                    int cellHash = Mathf.Abs(x * 37 + y * 73 + 11);
                    if (cell.Floor == DungeonFloorKind.SightThroughChasm)
                    {
                        GameObject chasmObj = chasmWaterPrefab != null
                            ? Instantiate(chasmWaterPrefab, tileRoot.transform)
                            : AddBox(tileRoot.transform, "ChasmWater", new Vector3(0f, -0.38f, 0f), new Vector3(CellSize, 0.16f, CellSize), chasmWaterMat);
                        chasmObj.name = "ChasmWater";
                        chasmObj.transform.localPosition = chasmWaterPrefab != null ? Vector3.zero : chasmObj.transform.localPosition;
                        CollectRenderers(chasmObj, cv.FloorRenderers, cv.StructuralRenderers);

                        // Mount pixel water reeds onto standardized Floor Corner/Edge Sockets!
                        var sockets = chasmObj.GetComponent<DungeonModuleSockets>();
                        DungeonSocketSlot reedSlot = (cellHash % 4) switch
                        {
                            0 => DungeonSocketSlot.FloorCornerNW,
                            1 => DungeonSocketSlot.FloorCornerNE,
                            2 => DungeonSocketSlot.FloorCornerSW,
                            _ => DungeonSocketSlot.FloorCornerSE
                        };
                        if (sockets != null && propChasmReedPrefab != null)
                        {
                            var reed = sockets.AttachPrefab(reedSlot, propChasmReedPrefab);
                            if (reed != null)
                            {
                                CollectRenderers(reed, cv.FloorRenderers, cv.StructuralRenderers);
                                cv.InteriorDressingObjects.Add(reed);
                            }
                        }
                        else if (cutoutChasmReedMat != null)
                        {
                            float rx = (cellHash % 2 == 0) ? -0.68f : 0.68f;
                            float rz = ((cellHash / 2) % 2 == 0) ? 0.58f : -0.52f;
                            AddCutoutCrossed(tileRoot.transform, "ChasmReed", new Vector3(rx, -0.02f, rz), new Vector2(0.58f, 0.62f), cutoutChasmReedMat, cv.FloorRenderers, cv.InteriorDressingObjects);
                        }
                    }
                    else
                    {
                        bool inBedroom = coord.X >= 2 && coord.X <= 6 && coord.Y >= 1 && coord.Y <= 4;
                        bool carpetLane = (coord.X >= 8 && coord.X <= 11 && coord.Y >= 2 && coord.Y <= 3)
                            || (coord.X >= 2 && coord.X <= 4 && coord.Y >= 6 && coord.Y <= 14);
                        GameObject floorPrefab = inBedroom ? bedroomFloorPrefab
                            : carpetLane ? officeCarpetPrefab
                            : officeTerrazzoPrefab != null ? officeTerrazzoPrefab : cell.Floor == DungeonFloorKind.MintSignal ? floorMintPrefab : floorWarmPrefab;
                        if (IsViridis)
                        {
                            floorPrefab = cell.Floor switch
                            {
                                DungeonFloorKind.GardenSoil => gardenSoilPrefab,
                                DungeonFloorKind.GardenPath => gardenPathPrefab,
                                DungeonFloorKind.LabEpoxy => labEpoxyPrefab,
                                DungeonFloorKind.LabAccent => labAccentPrefab,
                                _ => null
                            };
                        }
                        if (floorPrefab == null)
                            floorPrefab = cell.Floor == DungeonFloorKind.MintSignal ? floorMintPrefab : floorWarmPrefab;
                        Material fMat = cell.Floor == DungeonFloorKind.MintSignal ? floorMintMat : floorWarmMat;
                        GameObject floorObj = floorPrefab != null
                            ? Instantiate(floorPrefab, tileRoot.transform)
                            : AddBox(tileRoot.transform, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(CellSize, 0.2f, CellSize), fMat);
                        floorObj.name = "Floor";
                        floorObj.transform.localPosition = floorPrefab != null ? Vector3.zero : floorObj.transform.localPosition;
                        CollectRenderers(floorObj, cv.FloorRenderers, cv.StructuralRenderers);

                        // Ruins moss and pebble dressing stays available for natural biomes only.
                        bool hasInteriorKit = IsViridis || (bedroomFloorPrefab != null && officeTerrazzoPrefab != null);
                        if (!hasInteriorKit && cell.Floor == DungeonFloorKind.WarmStone &&
                            cell.Prop == DungeonPropKind.None && (cellHash % 3 == 0))
                        {
                            float yaw = (cellHash % 4) * 90f;
                            var sockets = floorObj.GetComponent<DungeonModuleSockets>();
                            if (sockets != null && propFloorMossPrefab != null)
                            {
                                var decal = sockets.AttachPrefab(DungeonSocketSlot.FloorCenter, propFloorMossPrefab, new Vector3(0f, yaw, 0f));
                                if (decal != null) CollectRenderers(decal, cv.FloorRenderers, cv.StructuralRenderers);
                            }
                            else if (cutoutFloorMossMat != null)
                            {
                                var decal = AddCutoutQuad(tileRoot.transform, "FloorMossDecal", new Vector3(0f, 0.012f, 0f), Quaternion.Euler(90f, yaw, 0f), new Vector2(1.45f, 1.45f), cutoutFloorMossMat);
                                if (decal != null) CollectRenderers(decal, cv.FloorRenderers, cv.StructuralRenderers);
                            }
                        }
                    }

                    // 2. Full-Height Architectural Walls on ALL 4 edges (with Bayer 4x4 foreground dither fade!)
                    BuildEdge(cv, coord, CardinalDirection.North);
                    BuildEdge(cv, coord, CardinalDirection.East);
                    BuildEdge(cv, coord, CardinalDirection.West);
                    BuildEdge(cv, coord, CardinalDirection.South);
                    if (IsViridis) MountViridisDressing(cv, coord);
                    else MountStoryDressing(cv, coord);

                    // 3. Props (STRICTLY hidden when tile is ExploredOutOfSight!)
                    // Skip static FoeMarker when this floor spawns a live patrolling FOE along FoePatrolWaypoints.
                    bool skipStaticFoe = cell.Prop == DungeonPropKind.FoeMarker
                        && FloorAsset?.FoePatrolWaypoints?.Count > 0;
                    if (cell.Prop != DungeonPropKind.None && !skipStaticFoe)
                    {
                        cv.PropRoot = BuildPropVisual(tileRoot.transform, cell.Prop);
                    }

                    _cellVisuals[_model.IndexOf(coord)] = cv;
                }
            }
        }

        private void MountStoryDressing(CellVisual cell, GridCoord coord)
        {
            if (cell.Root == null) return;

            // Wall-side pockets keep the bedroom doorway, central aisles and interaction tiles clear.
            switch (coord.X, coord.Y)
            {
                case (2, 4): MountDressing(cell, scenePropPrefabs, 13, new Vector3(0f, 0f, .58f)); break;
                case (6, 4): MountDressing(cell, scenePropPrefabs, 14, new Vector3(0f, 0f, .43f)); break;
                case (11, 16): MountDressing(cell, scenePropPrefabs, 12, new Vector3(0f, 0f, .49f)); break;
                case (12, 16): MountDressing(cell, scenePropPrefabs, 15, new Vector3(0f, 0f, .57f)); break;
                case (14, 16): MountDressing(cell, scenePropPrefabs, 14, new Vector3(0f, 0f, .43f)); break;
            }
            if (coord == new GridCoord(2, 4))
                MountDressing(cell, sceneDecalPrefabs, 8, new Vector3(.12f, 0f, -.43f));
            if (coord == new GridCoord(17, 9))
                MountDressing(cell, sceneDecalPrefabs, 9, new Vector3(.08f, 0f, 0f));

            int propIndex = -1;
            Vector3 propOffset = Vector3.zero;
            float propYaw = 0f;
            if (coord.X == 3 && coord.Y == 4)
            {
                propIndex = 0;
                propOffset = new Vector3(-0.12f, 0f, -0.12f);
            }
            else if (coord.X == 5 && coord.Y == 4)
            {
                propIndex = 1;
                propOffset = new Vector3(0f, 0f, 0.16f);
                propYaw = 0f;
            }
            else if (coord.X == 3 && coord.Y == 3)
            {
                propIndex = 2;
                propOffset = new Vector3(-0.28f, 0f, 0.12f);
                propYaw = 0f;
            }
            else if (coord.X == 5 && coord.Y == 3)
            {
                propIndex = 3;
                propOffset = new Vector3(0.55f, 0f, 0.42f);
            }
            else if (coord.X == 2 && coord.Y == 3)
            {
                propIndex = 4;
                propOffset = new Vector3(0.16f, 0f, -0.10f);
            }
            else if (coord.X == 6 && coord.Y == 3)
            {
                propIndex = 5;
                propOffset = new Vector3(-0.28f, 0f, 0f);
            }
            else if (coord.X == 13 && coord.Y == 10)
            {
                propIndex = 6;
                propOffset = new Vector3(0.10f, 0f, -0.18f);
            }
            else if (coord.X == 14 && coord.Y == 10)
            {
                propIndex = 7;
                propOffset = new Vector3(0.08f, 0f, -0.08f);
            }
            else if (coord.X == 15 && coord.Y == 10)
            {
                propIndex = 8;
                propOffset = new Vector3(-0.10f, 0f, -0.10f);
                propYaw = 0f;
            }
            else if (coord.X == 16 && coord.Y == 10)
            {
                propIndex = 9;
                propOffset = new Vector3(-0.10f, 0f, -0.06f);
            }
            else if (coord.X == 14 && coord.Y == 5)
            {
                propIndex = 10;
                propOffset = new Vector3(0.42f, 0f, 0.08f);
            }
            else if (coord.X == 17 && coord.Y == 10)
            {
                propIndex = 11;
                propOffset = new Vector3(-0.45f, 0f, -0.12f);
            }
            else if (coord.X == 2 && coord.Y == 7)
            {
                propIndex = 7;
                propOffset = new Vector3(0.10f, 0f, 0.05f);
            }
            else if (coord.X == 2 && coord.Y == 8)
            {
                propIndex = 8;
                propOffset = new Vector3(0.12f, 0f, -0.08f);
                propYaw = 180f;
            }
            else if (coord.X == 2 && coord.Y == 9)
            {
                propIndex = 10;
                propOffset = new Vector3(0.48f, 0f, 0f);
            }
            else if (coord.X == 2 && coord.Y == 11)
            {
                propIndex = 9;
                propOffset = new Vector3(0.12f, 0f, -0.05f);
            }
            else if (coord.X == 3 && coord.Y == 16)
            {
                propIndex = 6;
                propOffset = new Vector3(0f, 0f, -0.12f);
            }
            else if (coord.X == 5 && coord.Y == 16)
            {
                propIndex = 11;
                propOffset = new Vector3(0f, 0f, -0.15f);
            }

            if (propIndex >= 0 && scenePropPrefabs != null && propIndex < scenePropPrefabs.Length &&
                scenePropPrefabs[propIndex] != null)
            {
                Transform floor = cell.Root.transform.Find("Floor");
                DungeonModuleSockets sockets = floor != null ? floor.GetComponent<DungeonModuleSockets>() : null;
                GameObject prop = sockets != null
                    ? sockets.AttachPrefab(DungeonSocketSlot.FloorCenter, scenePropPrefabs[propIndex])
                    : Instantiate(scenePropPrefabs[propIndex], cell.Root.transform);
                if (prop != null)
                {
                    prop.transform.localPosition = propOffset;
                    prop.transform.localRotation = Quaternion.Euler(0f, propYaw, 0f);
                    cell.InteriorDressingObjects.Add(prop);
                }
            }

            if (coord.X == 3 && coord.Y == 3)
                MountFloorDecal(cell, 0, DungeonSocketSlot.FloorCenter);
            if ((coord.X == 5 && coord.Y == 3))
                MountFloorDecal(cell, 1, DungeonSocketSlot.FloorCenter);
            if ((coord.X == 10 && coord.Y == 10) || (coord.X == 13 && coord.Y == 8))
                MountFloorDecal(cell, 2, DungeonSocketSlot.FloorCenter);
            if ((coord.X == 2 && coord.Y == 9) || (coord.X == 14 && coord.Y == 10))
                MountFloorDecal(cell, 3, DungeonSocketSlot.FloorEdgeW);
            if ((coord.X == 2 && coord.Y == 8) || (coord.X == 4 && coord.Y == 8) ||
                (coord.X == 3 && coord.Y == 13) || (coord.X == 15 && coord.Y == 10))
                MountFloorDecal(cell, 4, DungeonSocketSlot.FloorCornerSE);

            if (coord.Y == 4 && coord.X == 3)
                MountWallDecal(cell, coord, CardinalDirection.North, 5);
            if (coord.Y == 4 && coord.X == 5)
                MountWallDecal(cell, coord, CardinalDirection.North, 6);
            if (coord.X == 6 && coord.Y == 2)
                MountWallDecal(cell, coord, CardinalDirection.East, 5);
            if (coord.X == 6 && coord.Y == 3)
                MountWallDecal(cell, coord, CardinalDirection.East, 6);
            if ((coord.X == 2 && coord.Y == 8) || (coord.X == 17 && coord.Y == 10))
                MountWallDecal(cell, coord, coord.X == 2 ? CardinalDirection.West : CardinalDirection.East, 7);
            if (coord.X == 13 && coord.Y == 12)
                MountWallDecal(cell, coord, CardinalDirection.North, 7);
            if (coord.X == 14 && coord.Y == 12)
                MountWallDecal(cell, coord, CardinalDirection.East, 5);
        }

        private void MountViridisDressing(CellVisual cell, GridCoord coord)
        {
            switch (coord.X, coord.Y)
            {
                case (2, 4):
                case (8, 6):
                case (2, 10): MountDressing(cell, viridisProps, 0, new Vector3(-.38f, 0f, .21f)); break;
                case (2, 6):
                case (8, 4):
                case (8, 10): MountDressing(cell, viridisProps, 1, new Vector3(.28f, 0f, .26f)); break;
                case (3, 12):
                case (7, 3): MountDressing(cell, viridisProps, 2, new Vector3(0f, 0f, .28f)); break;
                case (13, 17):
                case (15, 17):
                case (17, 14): MountDressing(cell, viridisProps, 3, new Vector3(0f, 0f, .30f)); break;
                case (17, 16):
                case (17, 12): MountDressing(cell, viridisProps, 4, new Vector3(.33f, 0f, .23f)); break;
            }
            switch (coord.X, coord.Y)
            {
                case (2, 5):
                case (8, 8): MountDressing(cell, viridisDecals, 0, new Vector3(0f, 0f, .28f)); break;
                case (3, 12):
                case (7, 12): MountWallDecal(cell, coord, CardinalDirection.North, viridisDecals, 1); break;
                case (13, 17):
                case (15, 17): MountWallDecal(cell, coord, CardinalDirection.North, viridisDecals, 2); break;
                case (15, 13):
                case (17, 11): MountDressing(cell, viridisDecals, 3, new Vector3(.29f, 0f, 0f)); break;
            }
        }

        private void MountDressing(CellVisual cell, GameObject[] prefabs, int index, Vector3 position)
        {
            if (prefabs == null || index >= prefabs.Length || prefabs[index] == null) return;
            GameObject prop = Instantiate(prefabs[index], cell.Root.transform);
            prop.transform.localPosition = position;
            cell.InteriorDressingObjects.Add(prop);
        }

        private void MountFloorDecal(CellVisual cell, int decalIndex, DungeonSocketSlot slot)
        {
            if (sceneDecalPrefabs == null || decalIndex >= sceneDecalPrefabs.Length ||
                sceneDecalPrefabs[decalIndex] == null) return;
            Transform floor = cell.Root.transform.Find("Floor");
            DungeonModuleSockets sockets = floor != null ? floor.GetComponent<DungeonModuleSockets>() : null;
            GameObject decal = sockets != null
                ? sockets.AttachPrefab(slot, sceneDecalPrefabs[decalIndex])
                : Instantiate(sceneDecalPrefabs[decalIndex], cell.Root.transform);
            if (decal != null) cell.InteriorDressingObjects.Add(decal);
        }

        private void MountWallDecal(CellVisual cell, GridCoord coord, CardinalDirection direction, int decalIndex)
        {
            MountWallDecal(cell, coord, direction, sceneDecalPrefabs, decalIndex);
        }

        private void MountWallDecal(CellVisual cell, GridCoord coord, CardinalDirection direction, GameObject[] prefabs, int decalIndex)
        {
            if (prefabs == null || decalIndex >= prefabs.Length || prefabs[decalIndex] == null) return;
            string wallName = $"WallModule_{direction}_";
            GameObject wall = cell.WallObjects.Find(item => item != null && item.name.StartsWith(wallName));
            if (wall == null) return;
            DungeonModuleSockets sockets = wall.GetComponent<DungeonModuleSockets>();
            GameObject decal = sockets?.AttachPrefab(DungeonSocketSlot.WallCenter, prefabs[decalIndex]);
            if (decal == null) return;
            var group = _wallDitherGroups.Find(item => item.OwnerCell.X == coord.X && item.OwnerCell.Y == coord.Y && item.Dir == direction);
            if (group != null)
            {
                group.WallDecalObjects.Add(decal);
                CollectRenderers(decal, group.Renderers, null);
            }
        }

        private void CaptureOriginalMaterials()
        {
            if (_cellVisuals != null)
                for (int i = 0; i < _cellVisuals.Length; i++)
                {
                    var cell = _cellVisuals[i];
                    if (cell == null) continue;
                    cell.OriginalFloorMaterials.Clear();
                    for (int r = 0; r < cell.FloorRenderers.Count; r++)
                        cell.OriginalFloorMaterials.Add(cell.FloorRenderers[r] != null ? cell.FloorRenderers[r].sharedMaterials : System.Array.Empty<Material>());
                }
            for (int i = 0; i < _wallDitherGroups.Count; i++)
            {
                var group = _wallDitherGroups[i];
                group.OriginalMaterials.Clear();
                for (int r = 0; r < group.Renderers.Count; r++)
                    group.OriginalMaterials.Add(group.Renderers[r] != null ? group.Renderers[r].sharedMaterials : System.Array.Empty<Material>());
            }
        }

        private static void CollectRenderers(GameObject root, List<Renderer> listA, List<Renderer> listB)
        {
            if (root == null) return;
            var rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                listA?.Add(rends[i]);
                listB?.Add(rends[i]);
            }
        }

        private void BuildEdge(CellVisual cv, GridCoord coord, CardinalDirection dir)
        {
            DungeonEdgeKind edge = _model.GetSharedEdge(coord, dir);
            GridCoord neighbor = coord.Step(dir);
            bool neighborIsVoid = !_model.InBounds(neighbor) || _model.GetCell(neighbor).Floor == DungeonFloorKind.Void;

            // Any boundary against void is always a structural room wall
            if (edge == DungeonEdgeKind.Open && !neighborIsVoid) return;

            // Avoid duplicating internal walls between two valid tiles: North & East own shared internal walls,
            // while outer South & West boundaries against Void build full-height architectural walls (smoothly spherical Bayer-faded near camera!).
            if (!neighborIsVoid && (dir == CardinalDirection.West || dir == CardinalDirection.South))
            {
                return;
            }

            float half = CellSize * 0.5f;
            const float thickness = 0.24f;
            Vector3 edgePos;
            float edgeYaw;

            // Canonical wall prefab faces inward along local -Z -> North=0, East=90, South=180, West=270!
            switch (dir)
            {
                case CardinalDirection.North: edgePos = new Vector3(0f, 0f,  half - thickness * 0.35f); edgeYaw = 0f; break;
                case CardinalDirection.East:  edgePos = new Vector3( half - thickness * 0.35f, 0f, 0f); edgeYaw = 90f; break;
                case CardinalDirection.South: edgePos = new Vector3(0f, 0f, -half + thickness * 0.35f); edgeYaw = 180f; break;
                default:                      edgePos = new Vector3(-half + thickness * 0.35f, 0f, 0f); edgeYaw = 270f; break;
            }

            bool isGlassConnector = IsViridis && coord.X >= 9 && coord.X <= 11 && coord.Y >= 10 && coord.Y <= 11;
            var ditherGroup = new WallDitherGroup
            {
                OwnerCell = coord,
                Dir = dir,
                NeighborCell = neighbor,
                WorldCenter = GridToWorld(coord) + edgePos,
                CurrentFade = 1f,
                TargetFade = 1f
            };
            _wallDitherGroups.Add(ditherGroup);

            bool inBedroom = coord.X >= 2 && coord.X <= 6 && coord.Y >= 1 && coord.Y <= 4;
            GameObject wallPrefab = edge switch
            {
                DungeonEdgeKind.Door           => wallDoorPrefab,
                DungeonEdgeKind.OneWayShortcut => wallShortcutPrefab,
                _                              => inBedroom && bedroomWallPrefab != null ? bedroomWallPrefab
                    : officeWallPrefab != null ? officeWallPrefab : wallStandardPrefab
            };

            if (IsViridis && edge != DungeonEdgeKind.Door && edge != DungeonEdgeKind.OneWayShortcut)
            {
                DungeonFloorKind kind = _model.GetCell(coord).Floor;
                bool lab = kind is DungeonFloorKind.LabEpoxy or DungeonFloorKind.LabAccent;
                wallPrefab = (lab && !isGlassConnector ? labWallPrefab : conservatoryWallPrefab) ?? wallStandardPrefab;
            }

            if (wallPrefab != null)
            {
                var wallInstance = Instantiate(wallPrefab, cv.Root.transform);
                wallInstance.name = $"WallModule_{dir}_{edge}";
                wallInstance.transform.localPosition = edgePos;
                wallInstance.transform.localRotation = Quaternion.Euler(0f, edgeYaw, 0f);
                if (dir == CardinalDirection.East || dir == CardinalDirection.West)
                {
                    wallInstance.transform.localPosition = new Vector3(edgePos.x, -0.0025f, edgePos.z);
                    wallInstance.transform.localScale = new Vector3(0.998f, 0.998f, 0.994f);
                }
                cv.WallObjects.Add(wallInstance);

                if (edge == DungeonEdgeKind.OneWayShortcut)
                {
                    var barrier = wallInstance.transform.Find("ShortcutBarrier");
                    if (barrier != null) cv.OneWayBlockers.Add(barrier.gameObject);
                }

                // Mount socket-based cutout wall dressings (vines, posters, cables, corner ferns) cleanly onto standardized Wall Sockets!
                if (edge != DungeonEdgeKind.Door && edge != DungeonEdgeKind.OneWayShortcut)
                {
                    var sockets = wallInstance.GetComponent<DungeonModuleSockets>();
                    if (sockets != null)
                    {
                        int h = Mathf.Abs(coord.X * 19 + coord.Y * 31 + (int)dir * 7 + 11);
                        bool isChasm = _model.GetCell(coord).Floor == DungeonFloorKind.SightThroughChasm;

                        bool hasInteriorKit = IsViridis || (bedroomWallPrefab != null && officeWallPrefab != null);
                        if (!hasInteriorKit && propVineHangPrefab != null && (h % 3 == 0))
                        {
                            sockets.AttachPrefab(DungeonSocketSlot.WallTopHang, propVineHangPrefab);
                        }
                        if (!hasInteriorKit && propWallPosterPrefab != null && (h % 9 == 1))
                        {
                            sockets.AttachPrefab(DungeonSocketSlot.WallCenter, propWallPosterPrefab);
                        }
                        else if (!hasInteriorKit && propCableLoopPrefab != null && (h % 8 == 3))
                        {
                            sockets.AttachPrefab(DungeonSocketSlot.WallTopHang, propCableLoopPrefab);
                        }
                        if (!hasInteriorKit && propCornerFernPrefab != null && !isChasm && (h % 4 == 2))
                        {
                            DungeonSocketSlot baseSlot = (h % 8 < 4) ? DungeonSocketSlot.WallBaseLeft : DungeonSocketSlot.WallBaseRight;
                            sockets.AttachPrefab(baseSlot, propCornerFernPrefab);
                        }
                    }
                }

                CollectRenderers(wallInstance, cv.StructuralRenderers, ditherGroup.Renderers);
                return;
            }

            // Procedural fallback (only if modular prefabs are unassigned)
            const float wallHeight = 1.78f;
            bool horizontal = (dir == CardinalDirection.North || dir == CardinalDirection.South);
            Vector3 offset = new Vector3(edgePos.x, wallHeight * 0.5f, edgePos.z);
            Vector3 wallScale = horizontal
                ? new Vector3(CellSize + 0.08f, wallHeight, thickness)
                : new Vector3(thickness, wallHeight, CellSize + 0.08f);

            var fallbackWall = AddBox(cv.Root.transform, $"Wall_{dir}", offset, wallScale, wallLightMat);
            cv.WallObjects.Add(fallbackWall);
            CollectRenderers(fallbackWall, cv.StructuralRenderers, ditherGroup.Renderers);
        }

        private GameObject BuildPropVisual(Transform parent, DungeonPropKind kind)
        {
            var propRoot = new GameObject($"Prop_{kind}");
            propRoot.transform.SetParent(parent, false);

            switch (kind)
            {
                case DungeonPropKind.TreasureChest:
                    AddBox(propRoot.transform, "ChestBody", new Vector3(0f, 0.28f, 0f), new Vector3(0.76f, 0.44f, 0.54f), chestWoodMat);
                    AddBox(propRoot.transform, "ChestLid",  new Vector3(0f, 0.55f, 0f), new Vector3(0.80f, 0.14f, 0.58f), chestGoldMat);
                    AddBox(propRoot.transform, "ChestLock", new Vector3(0f, 0.42f, -0.28f), new Vector3(0.16f, 0.18f, 0.06f), chestGoldMat);
                    if (cutoutSparkleMat != null)
                    {
                        AddCutoutCrossed(propRoot.transform, "ChestSparkle", new Vector3(0f, 0.92f, 0f), new Vector2(0.76f, 0.76f), cutoutSparkleMat, null, null);
                    }
                    var chestBob = propRoot.AddComponent<ProceduralBounceMotion>();
                    chestBob.Configure(propRoot.transform, 2.0f, 0.02f, 0.015f, 0f, 0.5f);
                    break;

                case DungeonPropKind.StairsDown:
                case DungeonPropKind.StairsUp:
                    for (int s = 0; s < 4; s++)
                    {
                        AddBox(propRoot.transform, $"Step_{s}", new Vector3(0f, 0.08f + s * 0.11f, (kind == DungeonPropKind.StairsUp ? -1f : 1f) * (-0.45f + s * 0.30f)), new Vector3(1.15f, 0.10f, 0.30f), doorBlueMat);
                    }
                    AddBox(propRoot.transform, "CoreBeacon", new Vector3(0f, 0.85f, 0.35f), new Vector3(0.24f, 0.70f, 0.24f), signalGreenMat);
                    if (cutoutHoloRingMat != null)
                    {
                        AddCutoutCrossed(propRoot.transform, "StairsHolo", new Vector3(0f, 1.12f, 0.35f), new Vector2(0.95f, 0.95f), cutoutHoloRingMat, null, null);
                    }
                    break;

                case DungeonPropKind.SignalBeacon:
                    AddBox(propRoot.transform, "Pedestal", new Vector3(0f, 0.22f, 0f), new Vector3(0.56f, 0.44f, 0.56f), wallTrimBlueMat);
                    var crystal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    crystal.name = "SignalOrb";
                    crystal.transform.SetParent(propRoot.transform, false);
                    crystal.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                    crystal.transform.localScale = Vector3.one * 0.36f;
                    DestroyImmediate(crystal.GetComponent<Collider>());
                    crystal.GetComponent<Renderer>().sharedMaterial = signalGreenMat;
                    if (cutoutHoloRingMat != null)
                    {
                        AddCutoutCrossed(crystal.transform, "BeaconHolo", Vector3.zero, new Vector2(2.6f, 2.6f), cutoutHoloRingMat, null, null);
                    }
                    var orbBob = propRoot.AddComponent<ProceduralBounceMotion>();
                    orbBob.Configure(crystal.transform, 3.2f, 0.06f, 0.10f, 0f, 0f);
                    break;

                case DungeonPropKind.FoeMarker:
                    // Large looming Cosmic Cat FOE silhouette (2.2x enemy scale!)
                    var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    dome.name = "FoeCosmicCat";
                    dome.transform.SetParent(propRoot.transform, false);
                    dome.transform.localPosition = new Vector3(0f, 0.68f, 0f);
                    dome.transform.localScale = new Vector3(1.15f, 0.96f, 1.10f);
                    DestroyImmediate(dome.GetComponent<Collider>());
                    dome.GetComponent<Renderer>().sharedMaterial = foeCosmicCatMat != null ? foeCosmicCatMat : chestGoldMat;
                    var foeBob = propRoot.AddComponent<ProceduralBounceMotion>();
                    foeBob.Configure(dome.transform, 2.8f, 0.09f, 0.12f, 5f, 1.2f);
                    break;

                default:
                    AddBox(propRoot.transform, "SwitchPad", new Vector3(0f, 0.08f, 0f), new Vector3(0.65f, 0.16f, 0.65f), signalGreenMat);
                    break;
            }

            return propRoot;
        }

        public void RefreshVisibility()
        {
            if (_model == null || _cellVisuals == null) return;

            for (int y = 0; y < _model.Height; y++)
            {
                for (int x = 0; x < _model.Width; x++)
                {
                    int idx = _model.IndexOf(x, y);
                    var cv = _cellVisuals[idx];
                    if (cv == null || cv.Root == null) continue;

                    if (_battleTerrainMode)
                    {
                        // Real-terrain battle backdrop: illuminate surrounding dungeon walls, chasm water & distant rooms
                        // rotated into the battle arena's encounter approach direction so side walls & background frame cleanly!
                        Vector3 cellWorld = GridToWorld(new GridCoord(x, y));
                        Vector3 relWorld = cellWorld - _battleAnchorWorld;
                        bool inBackdropRadius = relWorld.sqrMagnitude <= 19f * 19f;
                        cv.Root.SetActive(inBackdropRadius);
                        if (!inBackdropRadius) continue;

                        // Clear obstructing walls inside the tactical unit projection AND along the camera sightline cone;
                        // preserve ALL walkable floor tiles seamlessly untouched!
                        Vector3 rel = Quaternion.Euler(0f, -_battleYawDegrees, 0f) * relWorld;
                        bool inBattleProjection = rel.x >= -4.1f && rel.x <= 4.1f && rel.z >= -3.3f && rel.z <= 7.5f;
                        bool blocksCameraLens = rel.x < 3.4f && rel.x > -10.5f && rel.z < -0.8f && rel.z > -13.5f;
                        bool hideCellWalls = inBattleProjection || blocksCameraLens;

                        for (int w = 0; w < cv.WallObjects.Count; w++)
                        {
                            if (cv.WallObjects[w] != null) cv.WallObjects[w].SetActive(!hideCellWalls);
                        }
                        for (int d = 0; d < cv.InteriorDressingObjects.Count; d++)
                        {
                            if (cv.InteriorDressingObjects[d] != null)
                                cv.InteriorDressingObjects[d].SetActive(!inBattleProjection);
                        }
                        if (cv.PropRoot != null)
                        {
                            cv.PropRoot.SetActive(!inBattleProjection);
                        }

                        cv.VisibilityValue = 1f;
                        _mpb.SetFloat(VisibilityPropId, 1f);
                        _mpb.SetFloat(DitherFadePropId, 1f);
                        for (int i = 0; i < cv.FloorRenderers.Count; i++)
                        {
                            var r = cv.FloorRenderers[i];
                            if (r == null) continue;
                            if (i < cv.OriginalFloorMaterials.Count && cv.OriginalFloorMaterials[i] != null)
                            {
                                r.sharedMaterials = cv.OriginalFloorMaterials[i];
                            }
                            if (inBattleProjection && _model.GetCell(x, y).IsWalkable && _battleFloorOverride != null)
                                r.sharedMaterial = _battleFloorOverride;
                            if (inBattleProjection && !_model.GetCell(x, y).IsWalkable)
                            {
                                r.enabled = false;
                                continue;
                            }
                            r.enabled = true;
                            r.SetPropertyBlock(_mpb);
                        }
                        for (int i = 0; i < cv.StructuralRenderers.Count; i++)
                        {
                            var r = cv.StructuralRenderers[i];
                            if (r != null) r.SetPropertyBlock(_mpb);
                        }
                        continue;
                    }

                    // Normal Exploration 3-State Directional FOV
                    TileVisibilityState vis = _model.GetVisibility(x, y);
                    cv.Root.SetActive(true);
                    bool unexplored = vis == TileVisibilityState.Unexplored;
                    bool inFacingFov = (vis == TileVisibilityState.VisibleInFacingFov);

                    // Restore all walls when leaving battle terrain mode
                    for (int w = 0; w < cv.WallObjects.Count; w++)
                    {
                        if (cv.WallObjects[w] != null) cv.WallObjects[w].SetActive(true);
                    }

                    for (int i = 0; i < cv.InteriorDressingObjects.Count; i++)
                    {
                        GameObject dressing = cv.InteriorDressingObjects[i];
                        if (dressing == null) continue;
                        dressing.SetActive(!unexplored);
                        if (!unexplored) ApplyVisibility(dressing.GetComponentsInChildren<Renderer>(true), inFacingFov ? 1f : 0f);
                    }

                    // Strictly hide ALL dynamic props (chests, beacons, switches, FOEs) when explored-but-outside-FOV!
                    if (cv.PropRoot != null)
                    {
                        bool showProp = inFacingFov;
                        if (showProp && cv.PropKind == DungeonPropKind.TreasureChest && _model.IsPropInteracted(new GridCoord(x, y)))
                        {
                            cv.PropRoot.transform.localScale = new Vector3(1f, 0.55f, 1f);
                        }
                        cv.PropRoot.SetActive(showProp);
                    }

                    // Shader-driven _Visibility (1.0 = lit in FOV, 0.0 = dimmed explored memory styled per-material!)
                    float visVal = unexplored ? 1f : inFacingFov ? 1f : 0f;
                    cv.VisibilityValue = visVal;
                    _mpb.SetFloat(VisibilityPropId, visVal);
                    _mpb.SetFloat(DitherFadePropId, 1f);
                    for (int i = 0; i < cv.FloorRenderers.Count; i++)
                    {
                        var r = cv.FloorRenderers[i];
                        if (r == null) continue;
                        r.enabled = true;
                        if (unexplored && ActiveUnexploredFloor != null)
                        {
                            r.sharedMaterial = ActiveUnexploredFloor;
                        }
                        else if (i < cv.OriginalFloorMaterials.Count && cv.OriginalFloorMaterials[i] != null)
                        {
                            r.sharedMaterials = cv.OriginalFloorMaterials[i];
                        }
                        r.SetPropertyBlock(_mpb);
                    }

                    // Hide unlocked one-way shortcut barriers once opened
                    for (int i = 0; i < cv.OneWayBlockers.Count; i++)
                    {
                        var b = cv.OneWayBlockers[i];
                        if (b == null) continue;
                        var coord = new GridCoord(x, y);
                        bool unlocked =
                            _model.IsShortcutUnlocked(coord, CardinalDirection.North) ||
                            _model.IsShortcutUnlocked(coord, CardinalDirection.East) ||
                            _model.IsShortcutUnlocked(coord, CardinalDirection.South) ||
                            _model.IsShortcutUnlocked(coord, CardinalDirection.West);
                        b.SetActive(!unlocked);
                    }
                }
            }

            UpdateWallDitherTargetsAndApply(instant: !Application.isPlaying);
            RefreshFoeVisibility();
            RefreshWanderingVisibility();
        }

        private void ApplyVisibility(Renderer[] renderers, float value)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _mpb.SetFloat(VisibilityPropId, value);
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].SetPropertyBlock(_mpb);
        }

        public void SetExploreCameraYaw(float yawDegrees)
        {
            _exploreCameraYawDegrees = yawDegrees;
        }

        public void SetExploreZoomScale(float zoomScale)
        {
            _exploreZoomScale = Mathf.Clamp(zoomScale, 0.72f, 2f);
            PushGlobalSphereDitherUniforms();
        }

        public void PushGlobalSphereDitherUniforms()
        {
            if (_model == null) return;
            Vector3 heroPos = _trackedHeroTransform != null
                ? _trackedHeroTransform.position
                : GridToWorld(_model.PlayerCoord);
            Vector3 camPos;
            if (_trackedCameraTransform != null)
            {
                camPos = _trackedCameraTransform.position;
            }
            else if (Camera.main != null)
            {
                camPos = Camera.main.transform.position;
            }
            else
            {
                float yawRad = _exploreCameraYawDegrees * Mathf.Deg2Rad;
                camPos = heroPos + Quaternion.Euler(0f, _exploreCameraYawDegrees, 0f) * new Vector3(0f, 8.27f, -11.44f);
            }

            Shader.SetGlobalVector(GlobalPlayerPosId, new Vector4(heroPos.x, heroPos.y + 0.62f, heroPos.z, 1f));
            Shader.SetGlobalVector(GlobalCamPosId, new Vector4(camPos.x, camPos.y, camPos.z, 1f));
            Shader.SetGlobalVector(GlobalDitherParamsId, new Vector4(1.35f, 3.10f, 0.0f, _battleTerrainMode ? 0f : 1f));
        }

        private void UpdateWallDitherTargetsAndApply(bool instant)
        {
            if (_model == null || _cellVisuals == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            // Per-fragment spherical Bayer 4x4 gradient runs smoothly in GPU shader across ALL 4 camera orientations!
            PushGlobalSphereDitherUniforms();

            for (int i = 0; i < _wallDitherGroups.Count; i++)
            {
                var g = _wallDitherGroups[i];
                var cv = _cellVisuals[_model.IndexOf(g.OwnerCell)];
                if (cv == null || cv.Root == null) continue;
                TileVisibilityState wallVisibility = _battleTerrainMode ? TileVisibilityState.VisibleInFacingFov : GetWallVisibility(g);
                bool unexplored = !_battleTerrainMode && wallVisibility == TileVisibilityState.Unexplored;
                float visibility = (unexplored || wallVisibility == TileVisibilityState.VisibleInFacingFov) ? 1f : 0f;
                for (int d = 0; d < g.WallDecalObjects.Count; d++)
                {
                    GameObject decal = g.WallDecalObjects[d];
                    if (decal == null) continue;
                    decal.SetActive(!unexplored);
                    if (!unexplored) ApplyVisibility(decal.GetComponentsInChildren<Renderer>(true), visibility);
                }
                _mpb.SetFloat(DitherFadePropId, 1f);
                for (int r = 0; r < g.Renderers.Count; r++)
                {
                    var rend = g.Renderers[r];
                    if (rend == null) continue;
                    bool isDecal = false;
                    for (int d = 0; d < g.WallDecalObjects.Count; d++)
                    {
                        GameObject decal = g.WallDecalObjects[d];
                        if (decal != null && rend.transform.IsChildOf(decal.transform)) { isDecal = true; break; }
                    }
                    if (isDecal) continue;
                    if (unexplored && ActiveUnexploredWall != null) rend.sharedMaterial = ActiveUnexploredWall;
                    else if (r < g.OriginalMaterials.Count && g.OriginalMaterials[r] != null) rend.sharedMaterials = g.OriginalMaterials[r];
                    _mpb.SetFloat(VisibilityPropId, visibility);
                    rend.SetPropertyBlock(_mpb);
                }
            }
        }

        private TileVisibilityState GetWallVisibility(WallDitherGroup wall)
        {
            TileVisibilityState owner = _model.GetVisibility(wall.OwnerCell);
            TileVisibilityState neighbor = _model.InBounds(wall.NeighborCell)
                ? _model.GetVisibility(wall.NeighborCell)
                : TileVisibilityState.Unexplored;
            TileVisibilityState state = (TileVisibilityState)Mathf.Max((int)owner, (int)neighbor);
            if (_model.PlayerCoord == wall.OwnerCell && _model.PlayerFacing == wall.Dir)
                return TileVisibilityState.VisibleInFacingFov;
            if (_model.PlayerCoord == wall.NeighborCell && _model.PlayerFacing == wall.Dir.Opposite())
                return TileVisibilityState.VisibleInFacingFov;
            return state;
        }

        /// <summary>
        /// Spawns or updates the live patrolling giant 2.2x Red Cosmic Cat FOE visual.
        /// Strictly hidden whenever the FOE's tile is outside the player's current facing FOV!
        /// </summary>
        public void SyncLiveFoe(GridCoord coord, CardinalDirection facing, bool instant)
        {
            if (_generatedRoot == null) return;

            if (_liveFoeRoot == null)
            {
                _liveFoeRoot = new GameObject("LiveFOE_GiantCosmicCat");
                _liveFoeRoot.transform.SetParent(_generatedRoot, false);

                GameObject visual;
                if (foeMascotPrefab != null)
                {
                    visual = Instantiate(foeMascotPrefab, _liveFoeRoot.transform);
                    visual.name = "FOE_Visuals";
                    visual.transform.localPosition = Vector3.zero;
                    // 0.62m model at 2.15x gives a 1.33m FOE.
                    visual.transform.localScale = Vector3.one * 2.15f;
                }
                else
                {
                    visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    visual.name = "FOE_Visuals";
                    visual.transform.SetParent(_liveFoeRoot.transform, false);
                    visual.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                    visual.transform.localScale = new Vector3(1.25f, 1.05f, 1.20f);
                    DestroyImmediate(visual.GetComponent<Collider>());
                    visual.GetComponent<Renderer>().sharedMaterial = foeCosmicCatMat != null ? foeCosmicCatMat : chestGoldMat;
                }

                // Glowing crimson danger footprint disc beneath the giant FOE
                var dangerDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                dangerDisc.name = "FOE_DangerAura";
                dangerDisc.transform.SetParent(_liveFoeRoot.transform, false);
                dangerDisc.transform.localPosition = new Vector3(0f, 0.025f, 0f);
                dangerDisc.transform.localScale = new Vector3(1.55f, 0.018f, 1.55f);
                DestroyImmediate(dangerDisc.GetComponent<Collider>());
                if (foeCosmicCatMat != null) dangerDisc.GetComponent<Renderer>().sharedMaterial = foeCosmicCatMat;
            }

            _hasLiveFoe = true;
            _liveFoeCoord = coord;
            _foeTargetYaw = facing.ToYawDegrees();

            Vector3 targetWorld = GridToWorld(coord);
            if (instant || !Application.isPlaying)
            {
                _liveFoeRoot.transform.position = targetWorld;
                _liveFoeRoot.transform.rotation = Quaternion.Euler(0f, _foeTargetYaw, 0f);
                _foeIsStepping = false;
            }
            else
            {
                _foeStartPos = _liveFoeRoot.transform.position;
                _foeEndPos = targetWorld;
                _foeStepTimer = 0f;
                _foeIsStepping = true;
            }

            RefreshFoeVisibility();
        }

        public void RefreshFoeVisibility()
        {
            if (!_hasLiveFoe || _liveFoeRoot == null || _model == null) return;
            bool visible = !_battleTerrainMode && _model.GetVisibility(_liveFoeCoord) == TileVisibilityState.VisibleInFacingFov;
            _liveFoeRoot.SetActive(visible);
        }

        /// <summary>
        /// Spawns, moves, or removes Refrain-style wandering enemy symbols on the dungeon floor.
        /// Strictly hidden whenever outside the player's facing FOV or during battle!
        /// </summary>
        public void SyncWanderingEnemies(IReadOnlyList<WanderingEnemyState> enemies, bool instant)
        {
            if (_generatedRoot == null) return;

            var activeIds = new HashSet<string>();
            if (enemies != null)
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    var e = enemies[i];
                    activeIds.Add(e.Id);

                    if (!_wanderingVisuals.TryGetValue(e.Id, out var wv))
                    {
                        var root = new GameObject($"WanderingEnemy_{e.Id}");
                        root.transform.SetParent(_generatedRoot, false);

                        GameObject prefab = (wanderingEnemyPrefabs != null && wanderingEnemyPrefabs.Length > 0)
                            ? wanderingEnemyPrefabs[e.ColorVariantIndex % wanderingEnemyPrefabs.Length]
                            : foeMascotPrefab;

                        if (prefab != null)
                        {
                            var model = Instantiate(prefab, root.transform);
                            model.name = "Wandering_Visuals";
                            model.transform.localPosition = Vector3.zero;
                            model.transform.localScale = Vector3.one * 1.45f; // 0.90m tall, between the lead mascot and the FOE.
                        }

                        var auraDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        auraDisc.name = "Wandering_AmberAura";
                        auraDisc.transform.SetParent(root.transform, false);
                        auraDisc.transform.localPosition = new Vector3(0f, 0.025f, 0f);
                        auraDisc.transform.localScale = new Vector3(1.18f, 0.016f, 1.18f);
                        DestroyImmediate(auraDisc.GetComponent<Collider>());
                        Material discMat = wanderingAuraMat != null ? wanderingAuraMat : chestGoldMat;
                        if (discMat != null) auraDisc.GetComponent<Renderer>().sharedMaterial = discMat;

                        wv = new WanderingVisual { Root = root };
                        _wanderingVisuals[e.Id] = wv;
                    }

                    wv.Coord = e.Coord;
                    wv.TargetYaw = e.Facing.ToYawDegrees();
                    Vector3 targetWorld = GridToWorld(e.Coord);

                    if (instant || !Application.isPlaying)
                    {
                        wv.Root.transform.position = targetWorld;
                        wv.Root.transform.rotation = Quaternion.Euler(0f, wv.TargetYaw, 0f);
                        wv.IsStepping = false;
                    }
                    else
                    {
                        wv.StartPos = wv.Root.transform.position;
                        wv.EndPos = targetWorld;
                        wv.StepTimer = 0f;
                        wv.IsStepping = true;
                    }
                }
            }

            // Destroy removed/defeated wandering enemy visuals
            var toRemove = new List<string>();
            foreach (var kv in _wanderingVisuals)
            {
                if (!activeIds.Contains(kv.Key)) toRemove.Add(kv.Key);
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                var wv = _wanderingVisuals[toRemove[i]];
                if (wv.Root != null)
                {
                    if (Application.isPlaying) Destroy(wv.Root);
                    else DestroyImmediate(wv.Root);
                }
                _wanderingVisuals.Remove(toRemove[i]);
            }

            RefreshWanderingVisibility();
        }

        public void RefreshWanderingVisibility()
        {
            if (_model == null) return;
            foreach (var kv in _wanderingVisuals)
            {
                var wv = kv.Value;
                if (wv.Root == null) continue;
                bool visible = !_battleTerrainMode && _model.GetVisibility(wv.Coord) == TileVisibilityState.VisibleInFacingFov;
                wv.Root.SetActive(visible);
            }
        }

        /// <summary>
        /// Keeps real Floor 1 dungeon terrain (flanking walls, chasm water, distant corridors & props) visible during battle
        /// while carving a clean sightline clearing around the battle anchor & diagonal camera!
        /// </summary>
        public void SetBattleTerrainMode(bool active, Vector3 battleAnchorWorld, float battleYawDegrees = 0f, Material arenaFloor = null)
        {
            _battleTerrainMode = active;
            _battleAnchorWorld = battleAnchorWorld;
            _battleYawDegrees = battleYawDegrees;
            _battleFloorOverride = active ? arenaFloor : null;
            if (_generatedRoot != null) _generatedRoot.gameObject.SetActive(true);
            RefreshVisibility();
            UpdateWallDitherTargetsAndApply(instant: true);
        }

        public void SetDungeonGeometryVisible(bool visible)
        {
            if (_generatedRoot != null)
            {
                _generatedRoot.gameObject.SetActive(visible);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            PushGlobalSphereDitherUniforms();

            if (_pathTargetMarker != null && _pathTargetMarker.activeSelf)
            {
                float pulse = 0.94f + 0.07f * Mathf.Sin(Time.unscaledTime * 6.5f);
                _pathTargetMarker.transform.localScale = new Vector3(pulse, 1f, pulse);
            }

            float actorDelta = actorClock.Advance(Time.time);
            if (actorDelta <= 0f) return;
            if (_hasLiveFoe && _liveFoeRoot != null)
            {
                float curYaw = _liveFoeRoot.transform.eulerAngles.y;
                float nextYaw = Mathf.MoveTowardsAngle(curYaw, _foeTargetYaw, 720f * actorDelta);
                _liveFoeRoot.transform.rotation = Quaternion.Euler(0f, nextYaw, 0f);

                if (_foeIsStepping)
                {
                    _foeStepTimer += actorDelta;
                    float t = Mathf.Clamp01(_foeStepTimer / 0.14f);
                    float smoothT = t * t * (3f - 2f * t);
                    Vector3 pos = Vector3.Lerp(_foeStartPos, _foeEndPos, smoothT);
                    pos.y += Mathf.Sin(t * Mathf.PI) * 0.22f;
                    _liveFoeRoot.transform.position = pos;
                    if (t >= 1f)
                    {
                        _liveFoeRoot.transform.position = _foeEndPos;
                        _foeIsStepping = false;
                    }
                }
            }

            foreach (var kv in _wanderingVisuals)
            {
                var wv = kv.Value;
                if (wv.Root == null) continue;
                float curYaw = wv.Root.transform.eulerAngles.y;
                float nextYaw = Mathf.MoveTowardsAngle(curYaw, wv.TargetYaw, 720f * actorDelta);
                wv.Root.transform.rotation = Quaternion.Euler(0f, nextYaw, 0f);

                if (wv.IsStepping)
                {
                    wv.StepTimer += actorDelta;
                    float t = Mathf.Clamp01(wv.StepTimer / 0.14f);
                    float smoothT = t * t * (3f - 2f * t);
                    Vector3 pos = Vector3.Lerp(wv.StartPos, wv.EndPos, smoothT);
                    pos.y += Mathf.Sin(t * Mathf.PI) * 0.18f;
                    wv.Root.transform.position = pos;
                    if (t >= 1f)
                    {
                        wv.Root.transform.position = wv.EndPos;
                        wv.IsStepping = false;
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            // Sync spherical Bayer dither uniforms right after FixedOriginPixelCamera updates!
            PushGlobalSphereDitherUniforms();
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static GameObject AddCutoutQuad(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector2 size, Material mat)
        {
            if (mat == null) return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var col = go.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        private static void AddCutoutCrossed(
            Transform parent, string name, Vector3 localPos, Vector2 size, Material mat,
            List<Renderer> structuralList, List<GameObject> wallList)
        {
            if (mat == null) return;
            var q1 = AddCutoutQuad(parent, name + "_A", localPos, Quaternion.Euler(0f, 45f, 0f), size, mat);
            var q2 = AddCutoutQuad(parent, name + "_B", localPos, Quaternion.Euler(0f, -45f, 0f), size, mat);
            if (q1 != null)
            {
                structuralList?.Add(q1.GetComponent<Renderer>());
                wallList?.Add(q1);
            }
            if (q2 != null)
            {
                structuralList?.Add(q2.GetComponent<Renderer>());
                wallList?.Add(q2);
            }
        }
    }
}
