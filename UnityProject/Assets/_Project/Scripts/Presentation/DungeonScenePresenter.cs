using System.Collections.Generic;
using UnityEngine;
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
    public class DungeonScenePresenter : MonoBehaviour
    {
        public const float CellSize = 2.0f;

        [Header("Data & Visual Materials")]
        [SerializeField] private DungeonFloorAsset floorAsset;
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
            public readonly List<Renderer> StructuralRenderers = new List<Renderer>();
            public readonly List<GameObject> OneWayBlockers = new List<GameObject>();
            public DungeonPropKind PropKind;
        }

        private class WallDitherGroup
        {
            public GridCoord OwnerCell;
            public CardinalDirection Dir;
            public Vector3 WorldCenter;
            public readonly List<Renderer> Renderers = new List<Renderer>();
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
        private float _exploreCameraYawDegrees = 14f;
        private MaterialPropertyBlock _mpb;
        private static readonly int VisibilityPropId = Shader.PropertyToID("_Visibility");
        private static readonly int DitherFadePropId = Shader.PropertyToID("_DitherFade");

        public DungeonFloorModel Model => _model;
        public DungeonFloorAsset FloorAsset => floorAsset;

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
            if (floorAsset == null)
            {
                Debug.LogError("[DungeonScenePresenter] FloorAsset is null.");
                return null;
            }

            _mpb = new MaterialPropertyBlock();
            _model = floorAsset.CreateRuntimeModel();
            RebuildGeometry();
            RefreshVisibility();
            UpdateWallDitherTargetsAndApply(instant: true);
            return _model;
        }

        private void RebuildGeometry()
        {
            if (_generatedRoot != null)
            {
                _generatedRoot.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(_generatedRoot.gameObject);
                else DestroyImmediate(_generatedRoot.gameObject);
            }
            // Also clean any EditMode-baked child left over across domain reload
            Transform existing = transform.Find("_GeneratedDungeonGeometry");
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            _generatedRoot = new GameObject("_GeneratedDungeonGeometry").transform;
            _generatedRoot.SetParent(transform, false);
            _wallDitherGroups.Clear();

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

                    // 1. Floor or Sight-Through Chasm
                    int cellHash = Mathf.Abs(x * 37 + y * 73 + 11);
                    if (cell.Floor == DungeonFloorKind.SightThroughChasm)
                    {
                        var water = AddBox(tileRoot.transform, "ChasmWater", new Vector3(0f, -0.38f, 0f), new Vector3(CellSize, 0.16f, CellSize), chasmWaterMat);
                        var wr = water.GetComponent<Renderer>();
                        cv.FloorRenderers.Add(wr);
                        cv.StructuralRenderers.Add(wr);

                        // Delicate Minecraft-style crossed pixel water reeds along chasm edges!
                        if (cutoutChasmReedMat != null)
                        {
                            float rx = (cellHash % 2 == 0) ? -0.68f : 0.68f;
                            float rz = ((cellHash / 2) % 2 == 0) ? 0.58f : -0.52f;
                            AddCutoutCrossed(tileRoot.transform, "ChasmReed", new Vector3(rx, -0.02f, rz), new Vector2(0.58f, 0.62f), cutoutChasmReedMat, cv.FloorRenderers, cv.WallObjects);
                        }
                    }
                    else
                    {
                        Material fMat = cell.Floor == DungeonFloorKind.MintSignal ? floorMintMat : floorWarmMat;
                        var floor = AddBox(tileRoot.transform, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(CellSize - 0.02f, 0.2f, CellSize - 0.02f), fMat);
                        var fr = floor.GetComponent<Renderer>();
                        cv.FloorRenderers.Add(fr);
                        cv.StructuralRenderers.Add(fr);

                        // Subtle flat floor pebble / clover moss cutout decals on select WarmStone tiles
                        if (cell.Floor == DungeonFloorKind.WarmStone && cutoutFloorMossMat != null && cell.Prop == DungeonPropKind.None && (cellHash % 3 == 0))
                        {
                            float yaw = (cellHash % 4) * 90f;
                            var decal = AddCutoutQuad(tileRoot.transform, "FloorMossDecal", new Vector3(0f, 0.012f, 0f), Quaternion.Euler(90f, yaw, 0f), new Vector2(1.45f, 1.45f), cutoutFloorMossMat);
                            if (decal != null)
                            {
                                var dr = decal.GetComponent<Renderer>();
                                cv.FloorRenderers.Add(dr);
                                cv.StructuralRenderers.Add(dr);
                            }
                        }
                    }

                    // 2. Full-Height Architectural Walls on ALL 4 edges (with Bayer 4x4 foreground dither fade!)
                    BuildEdge(cv, coord, CardinalDirection.North);
                    BuildEdge(cv, coord, CardinalDirection.East);
                    BuildEdge(cv, coord, CardinalDirection.West);
                    BuildEdge(cv, coord, CardinalDirection.South);

                    // 3. Props (STRICTLY hidden when tile is ExploredOutOfSight!)
                    // Skip static FoeMarker when this floor spawns a live patrolling FOE along FoePatrolWaypoints.
                    bool skipStaticFoe = cell.Prop == DungeonPropKind.FoeMarker
                        && floorAsset != null
                        && floorAsset.FoePatrolWaypoints != null
                        && floorAsset.FoePatrolWaypoints.Count > 0;
                    if (cell.Prop != DungeonPropKind.None && !skipStaticFoe)
                    {
                        cv.PropRoot = BuildPropVisual(tileRoot.transform, cell.Prop);
                    }

                    _cellVisuals[_model.IndexOf(coord)] = cv;
                }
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
            // while outer South & West boundaries against Void build full-height architectural walls (smoothly Bayer-faded near player!).
            if (!neighborIsVoid && (dir == CardinalDirection.West || dir == CardinalDirection.South))
            {
                return;
            }

            float half = CellSize * 0.5f;
            Vector3 offset;
            Vector3 wallScale;
            bool horizontal = (dir == CardinalDirection.North || dir == CardinalDirection.South);
            const float wallHeight = 1.78f;
            const float thickness = 0.24f;

            switch (dir)
            {
                case CardinalDirection.North: offset = new Vector3(0f, wallHeight * 0.5f,  half - thickness * 0.35f); break;
                case CardinalDirection.South: offset = new Vector3(0f, wallHeight * 0.5f, -half + thickness * 0.35f); break;
                case CardinalDirection.East:  offset = new Vector3( half - thickness * 0.35f, wallHeight * 0.5f, 0f); break;
                default:                      offset = new Vector3(-half + thickness * 0.35f, wallHeight * 0.5f, 0f); break;
            }

            wallScale = horizontal
                ? new Vector3(CellSize + 0.08f, wallHeight, thickness)
                : new Vector3(thickness, wallHeight, CellSize + 0.08f);

            Transform edgeParent = cv.Root.transform;
            var ditherGroup = new WallDitherGroup
            {
                OwnerCell = coord,
                Dir = dir,
                WorldCenter = GridToWorld(coord) + new Vector3(offset.x, 0f, offset.z),
                CurrentFade = 1f,
                TargetFade = 1f
            };
            _wallDitherGroups.Add(ditherGroup);

            void RegisterWallPart(GameObject go)
            {
                if (go == null) return;
                var r = go.GetComponent<Renderer>();
                if (r != null)
                {
                    cv.StructuralRenderers.Add(r);
                    ditherGroup.Renderers.Add(r);
                }
                cv.WallObjects.Add(go);
            }

            if (edge == DungeonEdgeKind.Door || edge == DungeonEdgeKind.OneWayShortcut)
            {
                Material frameMat = edge == DungeonEdgeKind.OneWayShortcut ? signalGreenMat : doorBlueMat;
                Vector3 pillarScale = horizontal ? new Vector3(0.45f, wallHeight, thickness) : new Vector3(thickness, wallHeight, 0.45f);
                Vector3 sideAxis = horizontal ? Vector3.right : Vector3.forward;
                RegisterWallPart(AddBox(edgeParent, $"PillarA_{dir}", offset - sideAxis * 0.78f, pillarScale, wallLightMat));
                RegisterWallPart(AddBox(edgeParent, $"PillarB_{dir}", offset + sideAxis * 0.78f, pillarScale, wallLightMat));
                Vector3 lintelScale = horizontal ? new Vector3(CellSize + 0.06f, 0.34f, thickness + 0.04f) : new Vector3(thickness + 0.04f, 0.34f, CellSize + 0.06f);
                RegisterWallPart(AddBox(edgeParent, $"Lintel_{dir}", new Vector3(offset.x, wallHeight - 0.12f, offset.z), lintelScale, frameMat));

                if (edge == DungeonEdgeKind.OneWayShortcut)
                {
                    Vector3 barScale = horizontal ? new Vector3(1.1f, 0.9f, 0.10f) : new Vector3(0.10f, 0.9f, 1.1f);
                    var gate = AddBox(edgeParent, $"ShortcutBarrier_{dir}", new Vector3(offset.x, 0.55f, offset.z), barScale, signalGreenMat);
                    cv.OneWayBlockers.Add(gate);
                    RegisterWallPart(gate);
                }
                return;
            }

            // Full-height solid pixel-textured stone wall + crisp dark architectural wall-top cap!
            RegisterWallPart(AddBox(edgeParent, $"Wall_{dir}", offset, wallScale, wallLightMat));

            Vector3 capScale = horizontal
                ? new Vector3(CellSize + 0.10f, 0.10f, thickness + 0.04f)
                : new Vector3(thickness + 0.04f, 0.10f, CellSize + 0.10f);
            RegisterWallPart(AddBox(edgeParent, $"WallCap_{dir}", new Vector3(offset.x, wallHeight + 0.04f, offset.z), capScale, wallCapDarkMat));

            if (dir == CardinalDirection.North)
            {
                // Sky-blue upper trim & glowing green signal baseboard on north walls
                RegisterWallPart(AddBox(edgeParent, "NorthTrim", new Vector3(0f, wallHeight - 0.18f, offset.z - 0.03f), new Vector3(CellSize, 0.14f, thickness + 0.02f), wallTrimBlueMat));
                RegisterWallPart(AddBox(edgeParent, "NorthSignal", new Vector3(0f, 0.36f, offset.z - thickness * 0.52f), new Vector3(CellSize - 0.16f, 0.08f, 0.05f), signalGreenMat));

                // Minecraft-style alpha-cutout wall dressing: breaks rigid horizontal & corner edges!
                int h = Mathf.Abs(coord.X * 19 + coord.Y * 31 + 7);
                float faceZ = offset.z - thickness * 0.5f - 0.035f;

                if (cutoutVineHangMat != null && (h % 2 == 0))
                {
                    RegisterWallPart(AddCutoutQuad(edgeParent, "CutoutVine_N", new Vector3((h % 3 - 1) * 0.22f, wallHeight - 0.34f, faceZ - 0.02f), Quaternion.identity, new Vector2(1.15f, 0.92f), cutoutVineHangMat));
                }
                if (cutoutWallPosterMat != null && (h % 5 == 1))
                {
                    RegisterWallPart(AddCutoutQuad(edgeParent, "CutoutPoster_N", new Vector3(-0.32f, 1.04f, faceZ - 0.01f), Quaternion.Euler(0f, 0f, -3.5f), new Vector2(0.76f, 0.76f), cutoutWallPosterMat));
                }
                else if (cutoutCableLoopMat != null && (h % 5 == 3))
                {
                    RegisterWallPart(AddCutoutQuad(edgeParent, "CutoutCable_N", new Vector3(0f, 1.28f, faceZ - 0.02f), Quaternion.identity, new Vector2(1.65f, 0.85f), cutoutCableLoopMat));
                }
                if (cutoutCornerFernMat != null && (h % 2 == 1) && _model.GetCell(coord).Floor != DungeonFloorKind.SightThroughChasm)
                {
                    float fx = (h % 4 < 2) ? -0.64f : 0.64f;
                    AddCutoutCrossed(edgeParent, "CutoutFern_N", new Vector3(fx, 0.30f, faceZ - 0.14f), new Vector2(0.68f, 0.62f), cutoutCornerFernMat, ditherGroup.Renderers, cv.WallObjects);
                }
            }
            else if (dir == CardinalDirection.South)
            {
                // Subtle architectural trim on outer South wall too so it looks rich when visible & dissolves cleanly via Bayer 4x4!
                RegisterWallPart(AddBox(edgeParent, "SouthTrim", new Vector3(0f, wallHeight - 0.18f, offset.z), new Vector3(CellSize, 0.14f, thickness + 0.02f), wallTrimBlueMat));
            }
            else if (dir == CardinalDirection.East || dir == CardinalDirection.West)
            {
                // Side-wall hanging vines & baseboard crossed ferns to soften E/W wall silhouettes too!
                int h = Mathf.Abs(coord.X * 23 + coord.Y * 41 + (dir == CardinalDirection.East ? 3 : 11));
                float inwardSign = dir == CardinalDirection.East ? -1f : 1f;
                float faceX = offset.x + inwardSign * (thickness * 0.5f + 0.035f);
                Quaternion sideRot = Quaternion.Euler(0f, dir == CardinalDirection.East ? 90f : -90f, 0f);

                if (cutoutVineHangMat != null && (h % 3 == 0))
                {
                    RegisterWallPart(AddCutoutQuad(edgeParent, $"CutoutVine_{dir}", new Vector3(faceX, wallHeight - 0.34f, 0f), sideRot, new Vector2(1.05f, 0.86f), cutoutVineHangMat));
                }
                if (cutoutCornerFernMat != null && (h % 3 == 1) && _model.GetCell(coord).Floor != DungeonFloorKind.SightThroughChasm)
                {
                    float fz = (h % 2 == 0) ? -0.58f : 0.58f;
                    AddCutoutCrossed(edgeParent, $"CutoutFern_{dir}", new Vector3(faceX + inwardSign * 0.14f, 0.28f, fz), new Vector2(0.62f, 0.58f), cutoutCornerFernMat, ditherGroup.Renderers, cv.WallObjects);
                }
            }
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
                    for (int s = 0; s < 4; s++)
                    {
                        AddBox(propRoot.transform, $"Step_{s}", new Vector3(0f, 0.08f + s * 0.11f, -0.45f + s * 0.30f), new Vector3(1.15f, 0.10f, 0.30f), doorBlueMat);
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

                        // Transform offset into battle-local space (+Z = toward enemy wave!)
                        Vector3 rel = Quaternion.Euler(0f, -_battleYawDegrees, 0f) * relWorld;
                        // Option D ("Signal Space Expansion"): clear all dungeon walls/props inside the wide expanded 8.4m x 11.8m arena + backdrop & camera cone!
                        bool insideArenaFootprint = rel.x > -5.4f && rel.x < 5.4f && rel.z > -5.2f && rel.z < 8.8f;
                        bool blocksCameraLens = rel.x < 3.0f && rel.x > -9.2f && rel.z < -1.0f && rel.z > -12.6f;
                        bool hideCellWalls = insideArenaFootprint || blocksCameraLens;

                        for (int w = 0; w < cv.WallObjects.Count; w++)
                        {
                            if (cv.WallObjects[w] != null) cv.WallObjects[w].SetActive(!hideCellWalls);
                        }
                        if (cv.PropRoot != null)
                        {
                            // Keep distant chests, beacons & stairs visible in the far background outside the expanded arena!
                            cv.PropRoot.SetActive(!insideArenaFootprint && !blocksCameraLens);
                        }

                        cv.VisibilityValue = 1f;
                        _mpb.SetFloat(VisibilityPropId, 1f);
                        _mpb.SetFloat(DitherFadePropId, 1f);
                        for (int i = 0; i < cv.FloorRenderers.Count; i++)
                        {
                            var r = cv.FloorRenderers[i];
                            if (r != null) r.SetPropertyBlock(_mpb);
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
                    if (vis == TileVisibilityState.Unexplored)
                    {
                        cv.Root.SetActive(false);
                        continue;
                    }

                    cv.Root.SetActive(true);
                    bool inFacingFov = (vis == TileVisibilityState.VisibleInFacingFov);

                    // Restore all walls when leaving battle terrain mode
                    for (int w = 0; w < cv.WallObjects.Count; w++)
                    {
                        if (cv.WallObjects[w] != null) cv.WallObjects[w].SetActive(true);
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
                    float visVal = inFacingFov ? 1f : 0f;
                    cv.VisibilityValue = visVal;
                    _mpb.SetFloat(VisibilityPropId, visVal);
                    _mpb.SetFloat(DitherFadePropId, 1f);
                    for (int i = 0; i < cv.FloorRenderers.Count; i++)
                    {
                        var r = cv.FloorRenderers[i];
                        if (r != null) r.SetPropertyBlock(_mpb);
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

        public void SetExploreCameraYaw(float yawDegrees)
        {
            _exploreCameraYawDegrees = yawDegrees;
        }

        private void UpdateWallDitherTargetsAndApply(bool instant)
        {
            if (_model == null || _cellVisuals == null || _wallDitherGroups.Count == 0) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Vector3 playerWorld = GridToWorld(_model.PlayerCoord);
            float yawRad = _exploreCameraYawDegrees * Mathf.Deg2Rad;
            Vector3 camFwdXZ = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));
            Vector3 camRightXZ = new Vector3(Mathf.Cos(yawRad), 0f, -Mathf.Sin(yawRad));

            float dt = Application.isPlaying ? Time.deltaTime : 1f;

            for (int i = 0; i < _wallDitherGroups.Count; i++)
            {
                var g = _wallDitherGroups[i];
                var cv = _cellVisuals[_model.IndexOf(g.OwnerCell)];
                if (cv == null || cv.Root == null || !cv.Root.activeSelf) continue;

                float targetFade = 1f;
                if (!_battleTerrainMode)
                {
                    Vector3 rel = g.WorldCenter - playerWorld;
                    float depth = Vector3.Dot(rel, camFwdXZ); // negative = between oblique camera & Chu2u!
                    float side = Mathf.Abs(Vector3.Dot(rel, camRightXZ));

                    // 3x3 relative-South foreground occlusion zone with smooth graduated Bayer 4x4 dissolve!
                    if (depth < -0.35f && depth > -4.10f && side < 3.45f)
                    {
                        float nd = (depth - (-1.45f)) / 2.65f;
                        float ns = side / 3.45f;
                        float r = Mathf.Sqrt(nd * nd + ns * ns);
                        if (r <= 0.46f)
                        {
                            targetFade = 0f; // Core sightline right over Chu2u: 100% clear!
                        }
                        else if (r < 1f)
                        {
                            targetFade = Mathf.Lerp(0.18f, 0.86f, (r - 0.46f) / 0.54f);
                        }
                    }
                }

                g.TargetFade = targetFade;
                g.CurrentFade = instant
                    ? targetFade
                    : Mathf.MoveTowards(g.CurrentFade, g.TargetFade, 4.8f * dt);

                _mpb.SetFloat(VisibilityPropId, cv.VisibilityValue);
                _mpb.SetFloat(DitherFadePropId, g.CurrentFade);
                for (int r = 0; r < g.Renderers.Count; r++)
                {
                    var rend = g.Renderers[r];
                    if (rend != null) rend.SetPropertyBlock(_mpb);
                }
            }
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
                    // Looming 2.2x enemy mascot scale for unmistakable DRPG oppression!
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
                            model.transform.localScale = Vector3.one * 1.45f; // Clearly larger than Chu2u, smaller than 2.15x FOE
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
        public void SetBattleTerrainMode(bool active, Vector3 battleAnchorWorld, float battleYawDegrees = 0f)
        {
            _battleTerrainMode = active;
            _battleAnchorWorld = battleAnchorWorld;
            _battleYawDegrees = battleYawDegrees;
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

            UpdateWallDitherTargetsAndApply(instant: false);

            if (_hasLiveFoe && _liveFoeRoot != null)
            {
                float curYaw = _liveFoeRoot.transform.eulerAngles.y;
                float nextYaw = Mathf.MoveTowardsAngle(curYaw, _foeTargetYaw, 720f * Time.deltaTime);
                _liveFoeRoot.transform.rotation = Quaternion.Euler(0f, nextYaw, 0f);

                if (_foeIsStepping)
                {
                    _foeStepTimer += Time.deltaTime;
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
                float nextYaw = Mathf.MoveTowardsAngle(curYaw, wv.TargetYaw, 720f * Time.deltaTime);
                wv.Root.transform.rotation = Quaternion.Euler(0f, nextYaw, 0f);

                if (wv.IsStepping)
                {
                    wv.StepTimer += Time.deltaTime;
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
