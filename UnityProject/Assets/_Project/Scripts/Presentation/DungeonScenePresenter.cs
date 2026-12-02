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

        private class CellVisual
        {
            public GameObject Root;
            public GameObject PropRoot;
            public GameObject InternalNorthFullWallRoot;
            public readonly List<Renderer> StructuralRenderers = new List<Renderer>();
            public readonly List<GameObject> OneWayBlockers = new List<GameObject>();
            public DungeonPropKind PropKind;
        }

        private DungeonFloorModel _model;
        private CellVisual[] _cellVisuals;
        private Transform _generatedRoot;
        private GameObject _liveFoeRoot;
        private GridCoord _liveFoeCoord;
        private Vector3 _foeStartPos;
        private Vector3 _foeEndPos;
        private float _foeStepTimer;
        private bool _foeIsStepping;
        private float _foeTargetYaw;
        private bool _hasLiveFoe;
        private MaterialPropertyBlock _mpb;
        private static readonly int FogGreyPropId = Shader.PropertyToID("_FogGreyAmount");

        public DungeonFloorModel Model => _model;
        public DungeonFloorAsset FloorAsset => floorAsset;

        public void ConfigureMaterials(
            DungeonFloorAsset asset,
            Material floorWarm, Material floorMint, Material chasmWater,
            Material wallLight, Material wallTrimBlue, Material wallCapDark,
            Material signalGreen, Material chestGold, Material chestWood,
            Material doorBlue, Material foeCat, GameObject foePrefab = null)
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
                    if (cell.Floor == DungeonFloorKind.SightThroughChasm)
                    {
                        var water = AddBox(tileRoot.transform, "ChasmWater", new Vector3(0f, -0.38f, 0f), new Vector3(CellSize, 0.16f, CellSize), chasmWaterMat);
                        cv.StructuralRenderers.Add(water.GetComponent<Renderer>());
                    }
                    else
                    {
                        Material fMat = cell.Floor == DungeonFloorKind.MintSignal ? floorMintMat : floorWarmMat;
                        var floor = AddBox(tileRoot.transform, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(CellSize - 0.02f, 0.2f, CellSize - 0.02f), fMat);
                        cv.StructuralRenderers.Add(floor.GetComponent<Renderer>());
                    }

                    // 2. Thin Edge Walls & Automatic South-Wall Cutaway!
                    BuildEdge(cv, coord, CardinalDirection.North, isSouthCutaway: false);
                    BuildEdge(cv, coord, CardinalDirection.East,  isSouthCutaway: false);
                    BuildEdge(cv, coord, CardinalDirection.West,  isSouthCutaway: false);
                    // South edge faces camera foreground -> ALWAYS render as sleek low cutaway rim (0.24m tall) so character is NEVER occluded!
                    BuildEdge(cv, coord, CardinalDirection.South, isSouthCutaway: true);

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

        private void BuildEdge(CellVisual cv, GridCoord coord, CardinalDirection dir, bool isSouthCutaway)
        {
            DungeonEdgeKind edge = _model.GetSharedEdge(coord, dir);
            GridCoord neighbor = coord.Step(dir);
            bool neighborIsVoid = !_model.InBounds(neighbor) || _model.GetCell(neighbor).Floor == DungeonFloorKind.Void;

            // Any boundary against void is always a structural room wall
            if (edge == DungeonEdgeKind.Open && !neighborIsVoid) return;

            // Avoid duplicating internal walls between two valid tiles: let North/East own shared full walls,
            // while South cutaway rim always renders on the room's southern perimeter against void OR shared wall.
            if (!isSouthCutaway && !neighborIsVoid && (dir == CardinalDirection.West))
            {
                // East neighbor already draws this shared wall
                return;
            }

            float half = CellSize * 0.5f;
            Vector3 offset;
            Vector3 wallScale;
            bool horizontal = (dir == CardinalDirection.North || dir == CardinalDirection.South);
            float wallHeight = isSouthCutaway ? 0.24f : 1.78f;
            float thickness = isSouthCutaway ? 0.20f : 0.24f;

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

            // If this is an internal North full wall shared with a walkable tile to the north, group it under a
            // toggleable root so it automatically cuts down when the player stands immediately behind (north of) it.
            Transform edgeParent = cv.Root.transform;
            if (!isSouthCutaway && dir == CardinalDirection.North && !neighborIsVoid)
            {
                var northGroup = new GameObject("InternalNorthFullWall");
                northGroup.transform.SetParent(cv.Root.transform, false);
                cv.InternalNorthFullWallRoot = northGroup;
                edgeParent = northGroup.transform;
            }

            if (edge == DungeonEdgeKind.Door || edge == DungeonEdgeKind.OneWayShortcut)
            {
                Material frameMat = edge == DungeonEdgeKind.OneWayShortcut ? signalGreenMat : doorBlueMat;
                if (isSouthCutaway)
                {
                    var threshold = AddBox(edgeParent, $"Edge_{dir}_{edge}", offset, new Vector3(CellSize * 0.55f, 0.16f, thickness * 1.1f), frameMat);
                    cv.StructuralRenderers.Add(threshold.GetComponent<Renderer>());
                }
                else
                {
                    // Left & right pillars + top lintel + glowing gate bar
                    Vector3 pillarScale = horizontal ? new Vector3(0.45f, wallHeight, thickness) : new Vector3(thickness, wallHeight, 0.45f);
                    Vector3 sideAxis = horizontal ? Vector3.right : Vector3.forward;
                    var p1 = AddBox(edgeParent, $"PillarA_{dir}", offset - sideAxis * 0.78f, pillarScale, wallLightMat);
                    var p2 = AddBox(edgeParent, $"PillarB_{dir}", offset + sideAxis * 0.78f, pillarScale, wallLightMat);
                    Vector3 lintelScale = horizontal ? new Vector3(CellSize + 0.06f, 0.34f, thickness + 0.04f) : new Vector3(thickness + 0.04f, 0.34f, CellSize + 0.06f);
                    var lintel = AddBox(edgeParent, $"Lintel_{dir}", new Vector3(offset.x, wallHeight - 0.12f, offset.z), lintelScale, frameMat);
                    cv.StructuralRenderers.Add(p1.GetComponent<Renderer>());
                    cv.StructuralRenderers.Add(p2.GetComponent<Renderer>());
                    cv.StructuralRenderers.Add(lintel.GetComponent<Renderer>());

                    if (edge == DungeonEdgeKind.OneWayShortcut)
                    {
                        Vector3 barScale = horizontal ? new Vector3(1.1f, 0.9f, 0.10f) : new Vector3(0.10f, 0.9f, 1.1f);
                        var gate = AddBox(edgeParent, $"ShortcutBarrier_{dir}", new Vector3(offset.x, 0.55f, offset.z), barScale, signalGreenMat);
                        cv.OneWayBlockers.Add(gate);
                        cv.StructuralRenderers.Add(gate.GetComponent<Renderer>());
                    }
                }
                return;
            }

            // Solid wall (full height on N/E/W, sleek cutaway rim on South!)
            var wall = AddBox(edgeParent, isSouthCutaway ? "SouthCutawayRim" : $"Wall_{dir}", offset, wallScale, isSouthCutaway ? wallCapDarkMat : wallLightMat);
            cv.StructuralRenderers.Add(wall.GetComponent<Renderer>());

            // Crisp dark wall-top cap border (inspired by Rdytgy's room readability!)
            Vector3 capScale = horizontal
                ? new Vector3(CellSize + 0.10f, 0.10f, thickness + 0.04f)
                : new Vector3(thickness + 0.04f, 0.10f, CellSize + 0.10f);
            var cap = AddBox(edgeParent, $"WallCap_{dir}", new Vector3(offset.x, wallHeight + 0.04f, offset.z), capScale, wallCapDarkMat);
            cv.StructuralRenderers.Add(cap.GetComponent<Renderer>());

            if (!isSouthCutaway && dir == CardinalDirection.North)
            {
                // Sky-blue upper trim & glowing green signal baseboard on north walls
                var trim = AddBox(edgeParent, "NorthTrim", new Vector3(0f, wallHeight - 0.18f, offset.z - 0.03f), new Vector3(CellSize, 0.14f, thickness + 0.02f), wallTrimBlueMat);
                var sig = AddBox(edgeParent, "NorthSignal", new Vector3(0f, 0.36f, offset.z - thickness * 0.52f), new Vector3(CellSize - 0.16f, 0.08f, 0.05f), signalGreenMat);
                cv.StructuralRenderers.Add(trim.GetComponent<Renderer>());
                cv.StructuralRenderers.Add(sig.GetComponent<Renderer>());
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
                    var chestBob = propRoot.AddComponent<ProceduralBounceMotion>();
                    chestBob.Configure(propRoot.transform, 2.0f, 0.02f, 0.015f, 0f, 0.5f);
                    break;

                case DungeonPropKind.StairsDown:
                    for (int s = 0; s < 4; s++)
                    {
                        AddBox(propRoot.transform, $"Step_{s}", new Vector3(0f, 0.08f + s * 0.11f, -0.45f + s * 0.30f), new Vector3(1.15f, 0.10f, 0.30f), doorBlueMat);
                    }
                    AddBox(propRoot.transform, "CoreBeacon", new Vector3(0f, 0.85f, 0.35f), new Vector3(0.24f, 0.70f, 0.24f), signalGreenMat);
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

                    TileVisibilityState vis = _model.GetVisibility(x, y);
                    if (vis == TileVisibilityState.Unexplored)
                    {
                        cv.Root.SetActive(false);
                        continue;
                    }

                    cv.Root.SetActive(true);
                    bool inFacingFov = (vis == TileVisibilityState.VisibleInFacingFov);

                    // Strictly hide ALL dynamic props (chests, beacons, switches, FOEs) when explored-but-outside-FOV!
                    if (cv.PropRoot != null)
                    {
                        bool showProp = inFacingFov;
                        if (showProp && cv.PropKind == DungeonPropKind.TreasureChest && _model.IsPropInteracted(new GridCoord(x, y)))
                        {
                            // Keep opened chest lowered/subtler
                            cv.PropRoot.transform.localScale = new Vector3(1f, 0.55f, 1f);
                        }
                        cv.PropRoot.SetActive(showProp);
                    }

                    // Apply stripped neutral greyscale to structural geometry when explored-out-of-sight
                    float greyVal = inFacingFov ? 0f : 1f;
                    _mpb.SetFloat(FogGreyPropId, greyVal);
                    for (int i = 0; i < cv.StructuralRenderers.Count; i++)
                    {
                        var r = cv.StructuralRenderers[i];
                        if (r != null) r.SetPropertyBlock(_mpb);
                    }

                    // Hide internal North wall immediately South of the player so Chu2u is NEVER occluded by divider walls!
                    if (cv.InternalNorthFullWallRoot != null)
                    {
                        GridCoord p = _model.PlayerCoord;
                        bool occludesPlayer = (y + 1 == p.Y) && (Mathf.Abs(x - p.X) <= 1);
                        cv.InternalNorthFullWallRoot.SetActive(!occludesPlayer);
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

            RefreshFoeVisibility();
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
            bool visible = _model.GetVisibility(_liveFoeCoord) == TileVisibilityState.VisibleInFacingFov;
            _liveFoeRoot.SetActive(visible);
        }

        /// <summary>
        /// Toggles exploration dungeon geometry cleanly when diving into the temporary subdivided battle arena.
        /// </summary>
        public void SetDungeonGeometryVisible(bool visible)
        {
            if (_generatedRoot != null)
            {
                _generatedRoot.gameObject.SetActive(visible);
            }
        }

        private void Update()
        {
            if (!_hasLiveFoe || _liveFoeRoot == null || !Application.isPlaying) return;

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
    }
}
