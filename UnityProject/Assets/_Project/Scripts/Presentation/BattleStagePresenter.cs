using System.Collections.Generic;
using UnityEngine;
using Chu2uDungeon.PixelWorld;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Core;
using Chu2uDungeon.Dungeon;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Spawns and animates the temporary subdivided 3D battle grid right at the exploration encounter site:
    /// - Player side: 4 Front + 4 Back slots (allies nimble & small, facing North)
    /// - Enemy active side: 6 Front + 6 Back slots (same mascot variants, significantly larger for DRPG oppression!)
    /// - Enemy next-wave ghost rows: 6x2 spectral hologram slots directly behind using Chu2u/CosmicJelly (_GhostAmount = 1 -> 0 on wave advance!)
    /// All combat animations (attack lunge, cast hop, hit shake/squash, defeat pop, seamless wave glide) are 100% procedural.
    /// </summary>
    public class BattleStagePresenter : MonoBehaviour
    {
        readonly ActorAnimationClock actorClock = new ActorAnimationClock();

        [Header("Character & Mascot Prefabs")]
        [SerializeField] private GameObject chu2uPrefab;
        [SerializeField] private GameObject cosmicCatGreenPrefab;
        [SerializeField] private GameObject cosmicCatBluePrefab;
        [SerializeField] private GameObject cosmicCatPurplePrefab;
        [SerializeField] private GameObject cosmicCatRedPrefab;
        [SerializeField] private GameObject cosmicCatYellowPrefab;
        [SerializeField] private ChibiMorphPrefabBank morphPrefabs = new ChibiMorphPrefabBank();

        public void ConfigureMorphPrefabs(ChibiMorphPrefabBank bank)
        {
            if (bank == null) return;
            morphPrefabs = bank;
            if (bank.chu2u != null) chu2uPrefab = bank.chu2u;
            if (bank.cosmicCatGreen != null) cosmicCatGreenPrefab = bank.cosmicCatGreen;
            if (bank.cosmicCatBlue != null) cosmicCatBluePrefab = bank.cosmicCatBlue;
            if (bank.cosmicCatPurple != null) cosmicCatPurplePrefab = bank.cosmicCatPurple;
            if (bank.cosmicCatRed != null) cosmicCatRedPrefab = bank.cosmicCatRed;
            if (bank.cosmicCatYellow != null) cosmicCatYellowPrefab = bank.cosmicCatYellow;
        }

        [Header("Stage Materials")]
        [SerializeField] private Material floorWarmMat;
        [SerializeField] private Material gardenArenaMat;
        [SerializeField] private Material labArenaMat;

        public void ConfigureViridisTerrain(Material garden, Material lab)
        {
            gardenArenaMat = garden;
            labArenaMat = lab;
        }

        public Material ResolveArenaFloor(DungeonFloorModel floor)
        {
            if (floor == null) return floorWarmMat;
            return floor.GetCell(floor.PlayerCoord).Floor switch
            {
                DungeonFloorKind.GardenPath or DungeonFloorKind.GardenSoil => gardenArenaMat ?? floorWarmMat,
                DungeonFloorKind.LabEpoxy or DungeonFloorKind.LabAccent => labArenaMat ?? floorWarmMat,
                _ => floorWarmMat
            };
        }
        [SerializeField] private Material wallLightMat;
        [SerializeField] private Material wallTrimBlueMat;
        [SerializeField] private Material wallCapDarkMat;
        [SerializeField] private Material signalGreenMat;
        [SerializeField] private Material targetGoldMat;
        [SerializeField] private Material ghostSlotMat;
        [SerializeField] private Material enemySlotMat;

        [SerializeField] Material ghostBodyMaterial;
        public void ConfigureGhostMaterial(Material material) => ghostBodyMaterial = material;

        private class ActorVisual
        {
            public BattleUnitState Unit;
            public GameObject Root;
            public ChibiArticulatedRig ChibiRig;
            public Vector3 BaseLocalPos;
            public Vector3 AnimStartLocalPos;
            public Vector3 BaseScale;
            public Vector3 CurrentVisualScale;
            public float CurrentVisualYOffset;
            public float CurrentVisualXShake;
            public float CurrentDefeatYaw;
            public readonly Dictionary<Renderer, Material[]> LiveMaterials = new();
            public float GhostValue;
            public float GhostStart;
            public float GhostTarget;
            public float MoveTimer;
            public float MoveDuration;
            public float LungeTimer;
            public Vector3 LungeOffset;
            public float HitShakeTimer;
            public float CastHopTimer;
            public float DefeatTimer;
            public bool IsDefeatedAnim;
            public GameObject ContactShadowDisc;
            public readonly List<Renderer> Renderers = new List<Renderer>();
        }

        private class SlotTileVisual
        {
            public BattleSide Side;
            public BattleSlotCoord Coord;
            public readonly List<Renderer> BorderRenderers = new List<Renderer>();
            public GameObject InnerHighlightFrame;
            public Material DefaultBorderMat;
        }

        private GameObject _stageRoot;
        private readonly Dictionary<string, ActorVisual> _actors = new Dictionary<string, ActorVisual>();
        private readonly List<SlotTileVisual> _tiles = new List<SlotTileVisual>();
        private MaterialPropertyBlock _mpb;
        private static readonly int GhostAmountId = Shader.PropertyToID("_GhostAmount");
        private static readonly int VisibilityPropId = Shader.PropertyToID("_Visibility");
        private static readonly int DitherFadePropId = Shader.PropertyToID("_DitherFade");
        private static readonly int GlobalBattleLightingId = Shader.PropertyToID("_Chu2uBattleLighting");

        // Compact 4x4 (8m x 8m) integer-grid tactical layout:
        // - Keeps all 4 closer allies + 6x2 active enemies + Wave 2 ghosts crisp at 32 px/m while fitting cleanly inside 4x4 cells ([-3m .. +5m])!
        private const float PlayerColSpacing = 0.96f;
        private const float EnemyColSpacing  = 0.90f;
        private const float PlayerBackZ      = -1.55f;
        private const float PlayerFrontZ     = -0.65f;
        private const float EnemyFrontZ      =  1.95f;
        private const float EnemyBackZ       =  2.80f;
        private const float GhostFrontZ      =  3.65f;
        private const float GhostBackZ       =  4.35f;

        public Vector3 ArenaCameraFocusOffset => Vector3.zero;

        public void ConfigureAssets(
            GameObject chu2u,
            GameObject catGreen, GameObject catBlue, GameObject catPurple, GameObject catRed, GameObject catYellow,
            Material floorWarm, Material wallLight, Material wallTrimBlue, Material wallCapDark,
            Material signalGreen, Material targetGold, Material ghostSlot, Material enemySlot)
        {
            chu2uPrefab = chu2u;
            cosmicCatGreenPrefab = catGreen;
            cosmicCatBluePrefab = catBlue;
            cosmicCatPurplePrefab = catPurple;
            cosmicCatRedPrefab = catRed;
            cosmicCatYellowPrefab = catYellow;
            floorWarmMat = floorWarm;
            wallLightMat = wallLight;
            wallTrimBlueMat = wallTrimBlue;
            wallCapDarkMat = wallCapDark;
            signalGreenMat = signalGreen;
            targetGoldMat = targetGold;
            ghostSlotMat = ghostSlot;
            enemySlotMat = enemySlot;
        }

        public Vector3 BuildBattleStage(Vector3 worldAnchor, BattleEngine engine, float arenaYawDegrees = 0f, DungeonFloorModel floorModel = null)
        {
            ClearStage();
            actorClock.Tick(Time.time);
            if (engine == null) return worldAnchor;

            _mpb = new MaterialPropertyBlock();
            Shader.SetGlobalFloat(GlobalBattleLightingId, 1f);
            _stageRoot = new GameObject("_SubdividedBattleArena");
            _stageRoot.transform.SetParent(transform, false);
            _stageRoot.transform.position = new Vector3(worldAnchor.x, worldAnchor.y, worldAnchor.z);
            _stageRoot.transform.rotation = Quaternion.Euler(0f, arenaYawDegrees, 0f);

            // Floor filling and enclosing biome walls are now animated directly by DungeonScenePresenter via BattleArenaExpansionPlan!

            // 2. Pure Crisp Outline Borders for Player Grid (4 Front + 4 Back — NO ceramic slab fill!)
            Material allyLineMat = wallTrimBlueMat != null ? wallTrimBlueMat : wallCapDarkMat;
            for (int c = 0; c < BattleGridTargeting.PlayerColumns; c++)
            {
                BuildSlotOutline(BattleSide.Player, new BattleSlotCoord(BattleRowKind.Front, c), allyLineMat, 0.96f, 0.96f);
                BuildSlotOutline(BattleSide.Player, new BattleSlotCoord(BattleRowKind.Back, c),  allyLineMat, 0.96f, 0.96f);
            }

            // 3. Pure Crisp Outline Borders for Active Enemy 6x2 Grid (real dungeon stone shines straight through!)
            Material enemyLineMat = wallCapDarkMat != null ? wallCapDarkMat : enemySlotMat;
            for (int c = 0; c < BattleGridTargeting.EnemyColumns; c++)
            {
                BuildSlotOutline(BattleSide.Enemy, new BattleSlotCoord(BattleRowKind.Front, c), enemyLineMat, 0.92f, 0.96f);
                BuildSlotOutline(BattleSide.Enemy, new BattleSlotCoord(BattleRowKind.Back, c),  enemyLineMat, 0.92f, 0.96f);
            }

            // 4. Next-Wave Ghost Enemies lurk deep in the background without intrusive grid slabs!

            // 5. Spawn Active Player Units (Hidden Support fans are intentionally NOT placed on the 3D field!)
            for (int i = 0; i < engine.PlayerUnits.Count; i++)
            {
                var u = engine.PlayerUnits[i];
                if (u.IsActiveOnField) SpawnUnitActor(u);
            }

            // 6. Spawn Active Wave 1 Enemies AND Deep-Background Spectral Wave 2 Enemies simultaneously!
            for (int i = 0; i < engine.EnemyUnits.Count; i++)
            {
                var u = engine.EnemyUnits[i];
                if (u.IsActiveOnField || u.IsQueuedNextWave) SpawnUnitActor(u);
            }

            return _stageRoot.transform.position + ArenaCameraFocusOffset;
        }

        /// <summary>
        /// Direct 3D mouse picking for monsters and floor grid slots (zero colliders needed — WebGL stripping proof!):
        /// 1) Checks living unit 3D bounding spheres first so clicking directly on a monster always locks onto its slot.
        /// 2) Falls back to mathematical ray-plane intersection with the battle floor grid in oriented stage-local space.
        /// </summary>
        public bool TryPickBattleSlot(Ray worldRay, BattleSide targetSide, out BattleSlotCoord pickedSlot)
        {
            pickedSlot = default;
            if (_stageRoot == null) return false;

            // 1. Direct monster / ally 3D body hit test (closest sphere hit along ray wins!)
            float bestDist = float.MaxValue;
            bool hitActor = false;
            foreach (var kv in _actors)
            {
                var av = kv.Value;
                if (av.Unit == null || !av.Unit.IsAlive || !av.Unit.IsActiveOnField || av.Unit.Side != targetSide) continue;
                if (av.Root == null || !av.Root.activeInHierarchy) continue;

                float radius = 0.56f * Mathf.Clamp(ActorScale(av.Unit), 0.75f, 1.9f);
                Vector3 center = av.Root.transform.position + Vector3.up * (radius * 0.82f);
                Vector3 oc = center - worldRay.origin;
                float proj = Vector3.Dot(oc, worldRay.direction);
                if (proj <= 0f) continue;
                float dSq = oc.sqrMagnitude - proj * proj;
                if (dSq <= radius * radius && proj < bestDist)
                {
                    bestDist = proj;
                    pickedSlot = av.Unit.Slot;
                    hitActor = true;
                }
            }
            if (hitActor) return true;

            // 2. Fallback: exact mathematical floor plane intersection in oriented stage-local space
            Plane floorPlane = new Plane(Vector3.up, _stageRoot.transform.position + Vector3.up * 0.03f);
            if (!floorPlane.Raycast(worldRay, out float enter) || enter <= 0f) return false;

            Vector3 hitWorld = worldRay.GetPoint(enter);
            Vector3 local = _stageRoot.transform.InverseTransformPoint(hitWorld);

            if (targetSide == BattleSide.Enemy)
            {
                BattleRowKind row;
                if (Mathf.Abs(local.z - EnemyFrontZ) <= 0.62f) row = BattleRowKind.Front;
                else if (Mathf.Abs(local.z - EnemyBackZ) <= 0.62f) row = BattleRowKind.Back;
                else return false;

                float halfSpan = (BattleGridTargeting.EnemyColumns - 1) * 0.5f;
                float colFloat = (local.x / EnemyColSpacing) + halfSpan;
                int col = Mathf.RoundToInt(colFloat);
                if (col < 0 || col >= BattleGridTargeting.EnemyColumns) return false;
                if (Mathf.Abs(colFloat - col) > 0.54f) return false;

                pickedSlot = new BattleSlotCoord(row, col);
                return true;
            }
            else
            {
                BattleRowKind row;
                if (Mathf.Abs(local.z - PlayerFrontZ) <= 0.62f) row = BattleRowKind.Front;
                else if (Mathf.Abs(local.z - PlayerBackZ) <= 0.62f) row = BattleRowKind.Back;
                else return false;

                float halfSpan = (BattleGridTargeting.PlayerColumns - 1) * 0.5f;
                float colFloat = (local.x / PlayerColSpacing) + halfSpan;
                int col = Mathf.RoundToInt(colFloat);
                if (col < 0 || col >= BattleGridTargeting.PlayerColumns) return false;
                if (Mathf.Abs(colFloat - col) > 0.54f) return false;

                pickedSlot = new BattleSlotCoord(row, col);
                return true;
            }
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(GlobalBattleLightingId, 0f);
        }

        public void CollectActiveCutawayTargets(List<Vector4> outTargets)
        {
            if (outTargets == null) return;
            outTargets.Clear();
            foreach (var kv in _actors)
            {
                var av = kv.Value;
                if (av == null || av.Unit == null || !av.Unit.IsAlive || !av.Unit.IsActiveOnField) continue;
                if (av.Root == null || !av.Root.activeInHierarchy) continue;
                Vector3 pos = av.Root.transform.position;
                float radiusScale = av.Unit.IsBossOrFoe ? 1.25f : (av.Unit.Side == BattleSide.Enemy ? 1.05f : 0.96f);
                float focusHeight = av.Unit.IsBossOrFoe ? 0.85f : 0.65f;
                outTargets.Add(new Vector4(pos.x, pos.y + focusHeight, pos.z, radiusScale));
                if (outTargets.Count >= 16) break;
            }
        }

        public void ClearStage()
        {
            Shader.SetGlobalFloat(GlobalBattleLightingId, 0f);
            _actors.Clear();
            _tiles.Clear();
            if (_stageRoot != null)
            {
                _stageRoot.SetActive(false);
                if (Application.isPlaying) Destroy(_stageRoot);
                else DestroyImmediate(_stageRoot);
                _stageRoot = null;
            }
        }

        private void BuildTerrainPatches(Transform parent, DungeonFloorModel floor, Vector3 anchor, float yaw)
        {
            if (floor == null) return;

            Material arenaFloor = ResolveArenaFloor(floor);
            const float cellSize = DungeonScenePresenter.CellSize;
            Quaternion inverseYaw = Quaternion.Euler(0f, -yaw, 0f);
            const float minX = -4.1f;
            const float maxX = 4.1f;
            const float minZ = -3.3f;
            const float maxZ = 7.5f;
            const float scanRadius = 10f;
            int minGridX = Mathf.FloorToInt((anchor.x - scanRadius) / cellSize);
            int maxGridX = Mathf.CeilToInt((anchor.x + scanRadius) / cellSize);
            int minGridY = Mathf.FloorToInt((anchor.z - scanRadius) / cellSize);
            int maxGridY = Mathf.CeilToInt((anchor.z + scanRadius) / cellSize);

            for (int y = minGridY; y <= maxGridY; y++)
            {
                for (int x = minGridX; x <= maxGridX; x++)
                {
                    Vector3 world = new Vector3(x * cellSize, 0f, y * cellSize);
                    Vector3 local = inverseYaw * (world - anchor);
                    if (local.x < minX - cellSize * 0.5f || local.x > maxX + cellSize * 0.5f ||
                        local.z < minZ - cellSize * 0.5f || local.z > maxZ + cellSize * 0.5f)
                        continue;

                    GridCoord coord = new GridCoord(x, y);
                    bool walkable = floor != null && floor.InBounds(coord) && floor.GetCell(coord).IsWalkable;
                    if (!walkable)
                    {
                        var patch = AddBox(parent, $"BattleFloorPatch_{x}_{y}", new Vector3(local.x, -0.13f, local.z),
                            new Vector3(2f, 0.26f, 2f), arenaFloor);
                        patch.transform.localRotation = inverseYaw;
                        var rend = patch.GetComponent<Renderer>();
                        if (rend != null)
                        {
                            _mpb.SetFloat(VisibilityPropId, 1f);
                            _mpb.SetFloat(DitherFadePropId, 1f);
                            rend.SetPropertyBlock(_mpb);
                        }
                    }

                    if (floor == null || !floor.InBounds(coord)) continue;
                    AddOuterBoundaryWall(parent, floor, coord, CardinalDirection.North, world, yaw);
                    AddOuterBoundaryWall(parent, floor, coord, CardinalDirection.East, world, yaw);
                    AddOuterBoundaryWall(parent, floor, coord, CardinalDirection.South, world, yaw);
                    AddOuterBoundaryWall(parent, floor, coord, CardinalDirection.West, world, yaw);
                }
            }
        }

        private void AddOuterBoundaryWall(Transform parent, DungeonFloorModel floor, GridCoord coord,
            CardinalDirection direction, Vector3 world, float yaw)
        {
            GridCoord neighbor = coord.Step(direction);
            if (floor.InBounds(neighbor)) return;

            Quaternion inverseYaw = Quaternion.Euler(0f, -yaw, 0f);
            Vector3 edgeOffset = direction switch
            {
                CardinalDirection.North => new Vector3(0f, 0.9f, 0.88f),
                CardinalDirection.East => new Vector3(0.88f, 0.9f, 0f),
                CardinalDirection.South => new Vector3(0f, 0.9f, -0.88f),
                _ => new Vector3(-0.88f, 0.9f, 0f)
            };
            Vector3 center = inverseYaw * (world - _stageRoot.transform.position);
            Vector3 rotatedEdge = inverseYaw * edgeOffset;
            bool northSouth = direction == CardinalDirection.North || direction == CardinalDirection.South;
            var wall = AddBox(parent, $"BattleOuterWall_{coord.X}_{coord.Y}_{direction}",
                new Vector3(center.x + rotatedEdge.x, 0.9f, center.z + rotatedEdge.z),
                northSouth ? new Vector3(2f, 1.8f, 0.24f) : new Vector3(0.24f, 1.8f, 2f), wallLightMat);
            wall.transform.localRotation = inverseYaw;
            var rend = wall.GetComponent<Renderer>();
            if (rend != null)
            {
                _mpb.SetFloat(VisibilityPropId, 1f);
                _mpb.SetFloat(DitherFadePropId, 1f);
                rend.SetPropertyBlock(_mpb);
            }
        }

        /// <summary>
        /// Highlights the currently acting unit's floor tile and all targeted grid slots live in 3D!
        /// </summary>
        public void UpdateSlotHighlights(BattleUnitState actingUnit, BattleSide? targetSide, IReadOnlyList<BattleSlotCoord> targetSlots)
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                var tv = _tiles[i];
                bool isTarget = false;
                if (targetSide.HasValue && tv.Side == targetSide.Value && targetSlots != null)
                {
                    for (int k = 0; k < targetSlots.Count; k++)
                    {
                        if (targetSlots[k] == tv.Coord) { isTarget = true; break; }
                    }
                }

                bool isActor = actingUnit != null && actingUnit.Side == tv.Side && actingUnit.Slot == tv.Coord;
                Material borderMat = isTarget
                    ? (targetGoldMat != null ? targetGoldMat : signalGreenMat)
                    : (isActor ? signalGreenMat : tv.DefaultBorderMat);

                for (int r = 0; r < tv.BorderRenderers.Count; r++)
                {
                    if (tv.BorderRenderers[r] != null) tv.BorderRenderers[r].sharedMaterial = borderMat;
                }
                if (tv.InnerHighlightFrame != null)
                {
                    tv.InnerHighlightFrame.SetActive(isTarget || isActor);
                    var innerRend = tv.InnerHighlightFrame.GetComponentsInChildren<Renderer>(true);
                    for (int r = 0; r < innerRend.Length; r++)
                    {
                        innerRend[r].sharedMaterial = borderMat;
                    }
                }
            }
        }

        public void PlayActionVisuals(BattleActionRecord record)
        {
            if (record == null) return;

            if (record.Actor != null && _actors.TryGetValue(record.Actor.UnitId, out var actorVis))
            {
                if (record.IsHeal || record.IsBuffOrGuard)
                {
                    actorVis.CastHopTimer = 0.36f;
                    if (actorVis.ChibiRig != null)
                    {
                        if (record.Skill != null && record.Skill.EffectKind == SkillEffectKind.Guard)
                        {
                            actorVis.ChibiRig.PlayAnim(ChibiAnimId.Guard, loopOverride: true);
                        }
                        else
                        {
                            actorVis.ChibiRig.SetSkillCastTargetSide(SkillCastTargetSide.AllyBuffBlue);
                            actorVis.ChibiRig.PlayAnim(ChibiAnimId.SkillCast, loopOverride: false);
                        }
                    }
                }
                else
                {
                    float dirZ = record.Actor.Side == BattleSide.Player ? 0.72f : -0.72f;
                    actorVis.LungeOffset = new Vector3(0f, 0f, dirZ);
                    actorVis.LungeTimer = 0.34f;
                    if (actorVis.ChibiRig != null)
                    {
                        if (record.Skill != null && record.Skill.EffectKind == SkillEffectKind.SignalDamage)
                        {
                            actorVis.ChibiRig.SetSkillCastTargetSide(SkillCastTargetSide.EnemyAttackRed);
                            actorVis.ChibiRig.PlayAnim(ChibiAnimId.SkillCast, loopOverride: false);
                        }
                        else
                        {
                            actorVis.ChibiRig.PlayAnim(ChibiAnimId.AttackMelee, loopOverride: false);
                        }
                    }
                }
            }

            for (int i = 0; i < record.AffectedUnits.Count; i++)
            {
                var tgt = record.AffectedUnits[i];
                if (tgt == null || !_actors.TryGetValue(tgt.UnitId, out var tgtVis)) continue;

                if (record.IsHeal || record.IsBuffOrGuard)
                {
                    tgtVis.CastHopTimer = 0.30f;
                }
                else
                {
                    tgtVis.HitShakeTimer = 0.34f;
                    if (!tgt.IsAlive && !tgtVis.IsDefeatedAnim)
                    {
                        tgtVis.IsDefeatedAnim = true;
                        tgtVis.DefeatTimer = 0.38f;
                        tgtVis.ChibiRig?.PlayAnim(ChibiAnimId.Defeat, loopOverride: false);
                    }
                    else
                    {
                        tgtVis.ChibiRig?.PlayAnim(ChibiAnimId.Hurt, loopOverride: false);
                    }
                }
            }
        }

        /// <summary>
        /// Smoothly glides promoted Wave 2 enemies forward from the ghost back rows into active 6x2 slots
        /// while animating Chu2u/CosmicJelly _GhostAmount from 1.0 -> 0.0 (zero hard cut!).
        /// </summary>
        public void AnimateWavePromotion(BattleEngine engine)
        {
            if (engine == null) return;
            for (int i = 0; i < engine.EnemyUnits.Count; i++)
            {
                var u = engine.EnemyUnits[i];
                if (!_actors.TryGetValue(u.UnitId, out var vis)) continue;

                if (!u.IsAlive)
                {
                    if (!vis.IsDefeatedAnim)
                    {
                        vis.IsDefeatedAnim = true;
                        vis.DefeatTimer = 0f;
                        vis.Root.SetActive(false);
                    }
                    continue;
                }

                if (!u.IsActiveOnField) continue;

                vis.AnimStartLocalPos = vis.Root.transform.localPosition;
                vis.BaseLocalPos = SlotToLocalPos(u.Side, u.Slot);
                vis.BaseScale = Vector3.one * ActorScale(u);
                vis.MoveTimer = 0f;
                vis.MoveDuration = 0.62f;
                vis.GhostStart = vis.GhostValue;
                vis.GhostTarget = 0f;
            }
        }

        private static float ActorScale(BattleUnitState unit)
        {
            if (unit.IsBossOrFoe) return 2.15f;
            if (unit.Species == FanMascotSpecies.Chu2u ||
                unit.Species == FanMascotSpecies.KomatsuMidori ||
                unit.Species == FanMascotSpecies.Sumire)
                return unit.VisualScale * 1.16f;
            return unit.VisualScale * (unit.Side == BattleSide.Player ? 1.27f : 0.94f);
        }

        private void SpawnUnitActor(BattleUnitState unit)
        {
            GameObject prefab = ResolvePrefab(unit);
            var root = new GameObject($"BattleUnit_{unit.UnitId}");
            root.transform.SetParent(_stageRoot.transform, false);

            Vector3 localPos = SlotToLocalPos(unit.Side, unit.Slot);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, unit.Side == BattleSide.Player ? 0f : 180f, 0f);
            Vector3 baseScale = Vector3.one * ActorScale(unit) * (unit.IsQueuedNextWave ? 0.86f : 1f);
            root.transform.localScale = baseScale;

            GameObject visual;
            if (prefab != null)
            {
                visual = Instantiate(prefab, root.transform);
                visual.name = "Model";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                DestroyImmediate(visual.GetComponent<Collider>());
            }

            var chibiRig = visual.GetComponent<ChibiArticulatedRig>();
            if (chibiRig != null)
            {
                chibiRig.SetShowcaseDefaults(ChibiRigPose.Battle, ChibiExpression.Battle, detectWalk: false);
            }

            var av = new ActorVisual
            {
                Unit = unit,
                Root = root,
                ChibiRig = chibiRig,
                BaseLocalPos = localPos,
                AnimStartLocalPos = localPos,
                BaseScale = baseScale,
                GhostValue = unit.IsQueuedNextWave ? 1f : 0f,
                GhostStart = unit.IsQueuedNextWave ? 1f : 0f,
                GhostTarget = unit.IsQueuedNextWave ? 1f : 0f
            };
            visual.GetComponentsInChildren(true, av.Renderers);

            if (unit.IsQueuedNextWave && ghostBodyMaterial)
            {
                foreach (var renderer in av.Renderers)
                {
                    var materials = renderer.sharedMaterials;
                    if (!System.Array.Exists(materials, IsLiveCatMaterial)) continue;
                    av.LiveMaterials.Add(renderer, (Material[])materials.Clone());
                    for (int slot = 0; slot < materials.Length; slot++)
                        if (IsLiveCatMaterial(materials[slot])) materials[slot] = ghostBodyMaterial;
                    renderer.sharedMaterials = materials;
                }
            }

            // Subtle translucent radial contact AO right beneath feet (hidden while spectral Wave 2 ghost, never uses opaque black cylinder!)
            Transform prefabShadow = visual.transform.Find("ContactShadow") ?? visual.transform.Find("FootDropShadow");
            if (prefabShadow != null)
            {
                av.ContactShadowDisc = prefabShadow.gameObject;
            }
            av.CurrentVisualScale = av.BaseScale;

            ApplyGhostValue(av, av.GhostValue);

            _actors[unit.UnitId] = av;
        }

        private void BuildSlotOutline(BattleSide side, BattleSlotCoord coord, Material borderMat, float width, float depth)
        {
            // Pure crisp hollow grid border frame (4 thin flat strips resting cleanly on the real dungeon floor!)
            Vector3 pos = SlotToLocalPos(side, coord);
            var slotRoot = new GameObject($"SlotOutline_{side}_{coord.Row}_{coord.Column}");
            slotRoot.transform.SetParent(_stageRoot.transform, false);
            slotRoot.transform.localPosition = new Vector3(pos.x, 0.014f, pos.z);

            const float armLength = 0.21f;
            const float lineW = 0.024f;
            const float lineH = 0.006f;
            float hx = width * 0.5f;
            float hz = depth * 0.5f;

            var tv = new SlotTileVisual
            {
                Side = side,
                Coord = coord,
                DefaultBorderMat = borderMat
            };

            float cornerX = hx - lineW * 0.5f;
            float cornerZ = hz - lineW * 0.5f;
            float armOffset = armLength * 0.5f;
            float[] xDirections = { -1f, 1f };
            float[] zDirections = { -1f, 1f };
            for (int xSide = 0; xSide < xDirections.Length; xSide++)
            {
                float xDirection = xDirections[xSide];
                for (int zSide = 0; zSide < zDirections.Length; zSide++)
                {
                    float zDirection = zDirections[zSide];
                    string corner = (zDirection > 0f ? "N" : "S") + (xDirection > 0f ? "E" : "W");
                    var horizontal = AddBox(slotRoot.transform, $"Bracket{corner}_Horizontal",
                        new Vector3(xDirection * (cornerX - armOffset), 0f, zDirection * cornerZ),
                        new Vector3(armLength, lineH, lineW), borderMat);
                    var vertical = AddBox(slotRoot.transform, $"Bracket{corner}_Vertical",
                        new Vector3(xDirection * cornerX, 0f, zDirection * (cornerZ - armOffset)),
                        new Vector3(lineW, lineH, armLength), borderMat);
                    tv.BorderRenderers.Add(horizontal.GetComponent<Renderer>());
                    tv.BorderRenderers.Add(vertical.GetComponent<Renderer>());
                }
            }

            // Sleek glowing inner highlight ring (visible ONLY when targeted / hovered / acting!)
            var innerGo = new GameObject("TargetInnerFrame");
            innerGo.transform.SetParent(slotRoot.transform, false);
            innerGo.transform.localPosition = new Vector3(0f, lineH, 0f);
            const float inset = 0.055f;
            const float innerArmLength = 0.25f;
            const float innerLineW = 0.036f;
            float innerHx = hx - inset;
            float innerHz = hz - inset;
            float innerCornerX = innerHx - innerLineW * 0.5f;
            float innerCornerZ = innerHz - innerLineW * 0.5f;
            float innerArmOffset = innerArmLength * 0.5f;
            for (int xSide = 0; xSide < xDirections.Length; xSide++)
            {
                float xDirection = xDirections[xSide];
                for (int zSide = 0; zSide < zDirections.Length; zSide++)
                {
                    float zDirection = zDirections[zSide];
                    string corner = (zDirection > 0f ? "N" : "S") + (xDirection > 0f ? "E" : "W");
                    AddBox(innerGo.transform, $"In{corner}_Horizontal",
                        new Vector3(xDirection * (innerCornerX - innerArmOffset), 0f, zDirection * innerCornerZ),
                        new Vector3(innerArmLength, 0.008f, innerLineW), targetGoldMat);
                    AddBox(innerGo.transform, $"In{corner}_Vertical",
                        new Vector3(xDirection * innerCornerX, 0f, zDirection * (innerCornerZ - innerArmOffset)),
                        new Vector3(innerLineW, 0.008f, innerArmLength), targetGoldMat);
                }
            }
            innerGo.SetActive(false);
            tv.InnerHighlightFrame = innerGo;

            _tiles.Add(tv);
        }

        private static Vector3 SlotToLocalPos(BattleSide side, BattleSlotCoord slot)
        {
            if (side == BattleSide.Player)
            {
                float x = (slot.Column - (BattleGridTargeting.PlayerColumns - 1) * 0.5f) * PlayerColSpacing;
                float z = slot.Row == BattleRowKind.Front ? PlayerFrontZ : PlayerBackZ;
                return new Vector3(x, 0.05f, z);
            }
            else
            {
                float x = (slot.Column - (BattleGridTargeting.EnemyColumns - 1) * 0.5f) * EnemyColSpacing;
                float z;
                switch (slot.Row)
                {
                    case BattleRowKind.Front:               z = EnemyFrontZ; break;
                    case BattleRowKind.Back:                z = EnemyBackZ;  break;
                    case BattleRowKind.NextWaveFrontPreview: z = GhostFrontZ; break;
                    default:                                z = GhostBackZ;  break;
                }
                return new Vector3(x, 0.05f, z);
            }
        }

        private GameObject ResolvePrefab(BattleUnitState unit)
        {
            if (morphPrefabs != null)
            {
                var resolved = morphPrefabs.ResolvePrefab(unit.MorphVariant, unit.Species);
                if (resolved != null) return resolved;
            }
            return ResolvePrefab(unit.Species);
        }

        private GameObject ResolvePrefab(FanMascotSpecies species)
        {
            switch (species)
            {
                case FanMascotSpecies.Chu2u:           return chu2uPrefab;
                case FanMascotSpecies.CosmicCatGreen:  return cosmicCatGreenPrefab;
                case FanMascotSpecies.CosmicCatBlue:   return cosmicCatBluePrefab;
                case FanMascotSpecies.CosmicCatPurple: return cosmicCatPurplePrefab;
                case FanMascotSpecies.CosmicCatRed:    return cosmicCatRedPrefab;
                case FanMascotSpecies.CosmicCatYellow: return cosmicCatYellowPrefab;
                default:                               return cosmicCatGreenPrefab;
            }
        }

        private static bool IsLiveCatMaterial(Material material) =>
            material && material.shader.name == "Chu2u/CosmicCatPixelLab";

        private void ApplyGhostValue(ActorVisual av, float ghost)
        {
            if (ghost <= 0f && av.LiveMaterials.Count != 0)
            {
                foreach (var body in av.LiveMaterials)
                    if (body.Key) body.Key.sharedMaterials = body.Value;
                av.LiveMaterials.Clear();
            }
            av.GhostValue = ghost;
            if (av.ContactShadowDisc != null)
            {
                av.ContactShadowDisc.SetActive(ghost < 0.35f);
            }
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _mpb.SetFloat(GhostAmountId, ghost);
            for (int i = 0; i < av.Renderers.Count; i++)
            {
                if (av.Renderers[i] != null) av.Renderers[i].SetPropertyBlock(_mpb);
            }
        }

        private void Update()
        {
            if (_stageRoot == null || !Application.isPlaying) return;
            float smoothDt = Time.deltaTime;
            float animDt = actorClock.Advance(Time.time);
            bool artTick = animDt > 0f;

            foreach (var kv in _actors)
            {
                var av = kv.Value;
                if (av.Root == null) continue;

                // Layer 1 (Programmatic Root Translation ONLY): smooth XZ wave-slide & attack-lunge translation!
                Vector3 pos = av.BaseLocalPos;
                float waveNorm = 0f;
                if (av.MoveDuration > 0f && av.MoveTimer < av.MoveDuration)
                {
                    av.MoveTimer = Mathf.Min(av.MoveDuration, av.MoveTimer + smoothDt);
                    waveNorm = av.MoveTimer / av.MoveDuration;
                    float ease = 1f - Mathf.Pow(1f - waveNorm, 3f);
                    pos = Vector3.Lerp(av.AnimStartLocalPos, av.BaseLocalPos, ease);
                    ApplyGhostValue(av, Mathf.Lerp(av.GhostStart, av.GhostTarget, ease));
                    if (av.MoveTimer >= av.MoveDuration)
                    {
                        av.MoveDuration = 0f;
                        ApplyGhostValue(av, av.GhostTarget);
                    }
                }

                float lungeThrust = 0f;
                if (av.LungeTimer > 0f)
                {
                    av.LungeTimer = Mathf.Max(0f, av.LungeTimer - smoothDt);
                    float n = 1f - (av.LungeTimer / 0.34f);
                    lungeThrust = Mathf.Sin(n * Mathf.PI);
                    pos += av.LungeOffset * lungeThrust;
                }

                // Layer 2 (Unified 12 FPS Art/Pose Layer): hop arcs, squash/stretch, hit shake & defeat spin strictly on the 12 FPS beat!
                if (artTick)
                {
                    Vector3 scale = av.BaseScale;
                    float hopY = waveNorm > 0f ? Mathf.Sin(waveNorm * Mathf.PI) * 0.24f : 0f;
                    float shakeX = 0f;

                    if (lungeThrust > 0f)
                    {
                        hopY += lungeThrust * 0.14f;
                        scale = Vector3.Scale(av.BaseScale, new Vector3(1f - lungeThrust * 0.14f, 1f + lungeThrust * 0.18f, 1f + lungeThrust * 0.14f));
                    }

                    if (av.CastHopTimer > 0f)
                    {
                        av.CastHopTimer = Mathf.Max(0f, av.CastHopTimer - animDt);
                        float n = 1f - (av.CastHopTimer / 0.36f);
                        float arc = Mathf.Sin(Mathf.Clamp01(n) * Mathf.PI);
                        hopY += arc * 0.34f;
                        scale = Vector3.Scale(av.BaseScale, new Vector3(1f + arc * 0.10f, 1f + arc * 0.10f, 1f + arc * 0.10f));
                    }

                    if (av.HitShakeTimer > 0f)
                    {
                        av.HitShakeTimer = Mathf.Max(0f, av.HitShakeTimer - animDt);
                        float intensity = av.HitShakeTimer / 0.34f;
                        shakeX = Mathf.Sin(actorClock.SampledTime * 68f) * 0.14f * intensity;
                        scale = Vector3.Scale(av.BaseScale, new Vector3(1f + 0.22f * intensity, 1f - 0.24f * intensity, 1f + 0.22f * intensity));
                    }

                    if (av.IsDefeatedAnim)
                    {
                        if (av.DefeatTimer > 0f)
                        {
                            av.DefeatTimer = Mathf.Max(0f, av.DefeatTimer - animDt);
                            float rem = av.DefeatTimer / 0.38f;
                            scale = av.BaseScale * rem;
                            av.CurrentDefeatYaw += 540f * animDt;
                            float baseYaw = av.Unit.Side == BattleSide.Player ? 0f : 180f;
                            av.Root.transform.localRotation = Quaternion.Euler(0f, PixelGrid.Angle(baseYaw + av.CurrentDefeatYaw, 22.5f), 0f);
                            if (av.DefeatTimer <= 0f)
                            {
                                av.Root.SetActive(false);
                            }
                        }
                        else
                        {
                            av.Root.SetActive(false);
                        }
                    }

                    av.CurrentVisualScale = scale;
                    av.CurrentVisualYOffset = hopY;
                    av.CurrentVisualXShake = shakeX;
                    av.Root.transform.localScale = av.CurrentVisualScale;
                }

                av.Root.transform.localPosition = new Vector3(pos.x + av.CurrentVisualXShake, pos.y + av.CurrentVisualYOffset, pos.z);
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

        private static void AddCutoutCrossed(Transform parent, string name, Vector3 localPos, Vector2 size, Material mat)
        {
            if (mat == null) return;
            AddCutoutQuad(parent, name + "_A", localPos, Quaternion.Euler(0f, 45f, 0f), size, mat);
            AddCutoutQuad(parent, name + "_B", localPos, Quaternion.Euler(0f, -45f, 0f), size, mat);
        }
    }
}
