using System.Collections.Generic;
using UnityEngine;
using Chu2uDungeon.Battle;
using Chu2uDungeon.Core;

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
        [Header("Character & Mascot Prefabs")]
        [SerializeField] private GameObject chu2uPrefab;
        [SerializeField] private GameObject cosmicCatGreenPrefab;
        [SerializeField] private GameObject cosmicCatBluePrefab;
        [SerializeField] private GameObject cosmicCatPurplePrefab;
        [SerializeField] private GameObject cosmicCatRedPrefab;
        [SerializeField] private GameObject cosmicCatYellowPrefab;

        [Header("Stage Materials")]
        [SerializeField] private Material floorWarmMat;
        [SerializeField] private Material floorMintMat;
        [SerializeField] private Material wallLightMat;
        [SerializeField] private Material wallTrimBlueMat;
        [SerializeField] private Material wallCapDarkMat;
        [SerializeField] private Material signalGreenMat;
        [SerializeField] private Material targetGoldMat;
        [SerializeField] private Material ghostSlotMat;
        [SerializeField] private Material enemySlotMat;

        private class ActorVisual
        {
            public BattleUnitState Unit;
            public GameObject Root;
            public Vector3 BaseLocalPos;
            public Vector3 AnimStartLocalPos;
            public Vector3 BaseScale;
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
            public readonly List<Renderer> Renderers = new List<Renderer>();
        }

        private class SlotTileVisual
        {
            public BattleSide Side;
            public BattleSlotCoord Coord;
            public Renderer TileRenderer;
            public Material DefaultMat;
        }

        private GameObject _stageRoot;
        private readonly Dictionary<string, ActorVisual> _actors = new Dictionary<string, ActorVisual>();
        private readonly List<SlotTileVisual> _tiles = new List<SlotTileVisual>();
        private MaterialPropertyBlock _mpb;
        private static readonly int GhostAmountId = Shader.PropertyToID("_GhostAmount");

        // Subdivided tactical grid layout (tuned to fit cleanly inside the 66% pixel viewport at orthoSize ~3.35)
        private const float PlayerColSpacing = 1.06f;
        private const float EnemyColSpacing  = 0.96f;
        private const float PlayerBackZ      = -2.20f;
        private const float PlayerFrontZ     = -1.18f;
        private const float EnemyFrontZ      =  0.58f;
        private const float EnemyBackZ       =  1.68f;
        private const float GhostFrontZ      =  2.98f;
        private const float GhostBackZ       =  4.02f;

        public Vector3 ArenaCameraFocusOffset => new Vector3(0f, 0.32f, 0.88f);

        public void ConfigureAssets(
            GameObject chu2u,
            GameObject catGreen, GameObject catBlue, GameObject catPurple, GameObject catRed, GameObject catYellow,
            Material floorWarm, Material floorMint, Material wallLight, Material wallTrimBlue, Material wallCapDark,
            Material signalGreen, Material targetGold, Material ghostSlot, Material enemySlot)
        {
            chu2uPrefab = chu2u;
            cosmicCatGreenPrefab = catGreen;
            cosmicCatBluePrefab = catBlue;
            cosmicCatPurplePrefab = catPurple;
            cosmicCatRedPrefab = catRed;
            cosmicCatYellowPrefab = catYellow;
            floorWarmMat = floorWarm;
            floorMintMat = floorMint;
            wallLightMat = wallLight;
            wallTrimBlueMat = wallTrimBlue;
            wallCapDarkMat = wallCapDark;
            signalGreenMat = signalGreen;
            targetGoldMat = targetGold;
            ghostSlotMat = ghostSlot;
            enemySlotMat = enemySlot;
        }

        public Vector3 BuildBattleStage(Vector3 worldAnchor, BattleEngine engine)
        {
            ClearStage();
            if (engine == null) return worldAnchor;

            _mpb = new MaterialPropertyBlock();
            _stageRoot = new GameObject("_SubdividedBattleArena");
            _stageRoot.transform.SetParent(transform, false);
            _stageRoot.transform.position = new Vector3(worldAnchor.x, 0f, worldAnchor.z);

            // 1. Sunlit Signal Atrium Base Floor + Stylized Backdrop Wall (consistent with Floor 1!)
            AddBox(_stageRoot.transform, "ArenaFloorBase", new Vector3(0f, -0.14f, 0.95f), new Vector3(9.4f, 0.24f, 8.8f), floorWarmMat);
            AddBox(_stageRoot.transform, "CenterDividerLine", new Vector3(0f, 0.005f, -0.30f), new Vector3(6.4f, 0.02f, 0.12f), signalGreenMat);

            // Backdrop Signal Wall behind the Ghost Next-Wave rows
            AddBox(_stageRoot.transform, "ArenaBackWall", new Vector3(0f, 1.05f, 5.15f), new Vector3(9.6f, 2.1f, 0.30f), wallLightMat);
            AddBox(_stageRoot.transform, "ArenaBackCap",  new Vector3(0f, 2.15f, 5.15f), new Vector3(9.7f, 0.12f, 0.36f), wallCapDarkMat);
            AddBox(_stageRoot.transform, "ArenaBackTrim", new Vector3(0f, 1.82f, 5.02f), new Vector3(9.5f, 0.16f, 0.10f), wallTrimBlueMat);
            AddBox(_stageRoot.transform, "ArenaBackSig",  new Vector3(0f, 0.42f, 4.98f), new Vector3(9.4f, 0.10f, 0.08f), signalGreenMat);

            // 2. Subdivided Player Grid (4 Front + 4 Back)
            for (int c = 0; c < BattleGridTargeting.PlayerColumns; c++)
            {
                BuildSlotTile(BattleSide.Player, new BattleSlotCoord(BattleRowKind.Front, c), floorMintMat, new Vector3(0.92f, 0.05f, 0.84f));
                BuildSlotTile(BattleSide.Player, new BattleSlotCoord(BattleRowKind.Back, c),  floorWarmMat, new Vector3(0.92f, 0.05f, 0.84f));
            }

            // 3. Subdivided Enemy Active Grid (6 Front + 6 Back)
            for (int c = 0; c < BattleGridTargeting.EnemyColumns; c++)
            {
                BuildSlotTile(BattleSide.Enemy, new BattleSlotCoord(BattleRowKind.Front, c), enemySlotMat != null ? enemySlotMat : floorWarmMat, new Vector3(0.84f, 0.05f, 0.88f));
                BuildSlotTile(BattleSide.Enemy, new BattleSlotCoord(BattleRowKind.Back, c),  floorWarmMat, new Vector3(0.84f, 0.05f, 0.88f));
            }

            // 4. Subdivided Enemy Next-Wave Ghost Grid (6x2 directly behind — visible whenever a 2nd wave exists!)
            if (engine.TotalWaves > 1)
            {
                Material gMat = ghostSlotMat != null ? ghostSlotMat : wallCapDarkMat;
                for (int c = 0; c < BattleGridTargeting.EnemyColumns; c++)
                {
                    BuildSlotTile(BattleSide.Enemy, new BattleSlotCoord(BattleRowKind.NextWaveFrontPreview, c), gMat, new Vector3(0.82f, 0.03f, 0.82f));
                    BuildSlotTile(BattleSide.Enemy, new BattleSlotCoord(BattleRowKind.NextWaveBackPreview, c),  gMat, new Vector3(0.82f, 0.03f, 0.82f));
                }
            }

            // 5. Spawn Active Player Units (Hidden Support fans are intentionally NOT placed on the 3D field!)
            for (int i = 0; i < engine.PlayerUnits.Count; i++)
            {
                var u = engine.PlayerUnits[i];
                if (u.IsActiveOnField) SpawnUnitActor(u);
            }

            // 6. Spawn Active Wave 1 Enemies AND Spectral Ghost Wave 2 Enemies simultaneously!
            for (int i = 0; i < engine.EnemyUnits.Count; i++)
            {
                var u = engine.EnemyUnits[i];
                if (u.IsActiveOnField || u.IsQueuedNextWave) SpawnUnitActor(u);
            }

            return _stageRoot.transform.position + ArenaCameraFocusOffset;
        }

        public void ClearStage()
        {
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

        /// <summary>
        /// Highlights the currently acting unit's floor tile and all targeted grid slots live in 3D!
        /// </summary>
        public void UpdateSlotHighlights(BattleUnitState actingUnit, BattleSide? targetSide, IReadOnlyList<BattleSlotCoord> targetSlots)
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                var tv = _tiles[i];
                if (tv.TileRenderer == null) continue;

                bool isTarget = false;
                if (targetSide.HasValue && tv.Side == targetSide.Value && targetSlots != null)
                {
                    for (int k = 0; k < targetSlots.Count; k++)
                    {
                        if (targetSlots[k] == tv.Coord) { isTarget = true; break; }
                    }
                }

                bool isActor = actingUnit != null && actingUnit.Side == tv.Side && actingUnit.Slot == tv.Coord;

                if (isTarget)
                {
                    tv.TileRenderer.sharedMaterial = targetGoldMat != null ? targetGoldMat : signalGreenMat;
                }
                else if (isActor)
                {
                    tv.TileRenderer.sharedMaterial = signalGreenMat;
                }
                else
                {
                    tv.TileRenderer.sharedMaterial = tv.DefaultMat;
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
                }
                else
                {
                    float dirZ = record.Actor.Side == BattleSide.Player ? 0.72f : -0.72f;
                    actorVis.LungeOffset = new Vector3(0f, 0f, dirZ);
                    actorVis.LungeTimer = 0.34f;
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
                vis.MoveTimer = 0f;
                vis.MoveDuration = 0.55f;
                vis.GhostStart = vis.GhostValue;
                vis.GhostTarget = 0f;
            }
        }

        private void SpawnUnitActor(BattleUnitState unit)
        {
            GameObject prefab = ResolvePrefab(unit.Species);
            var root = new GameObject($"BattleUnit_{unit.UnitId}");
            root.transform.SetParent(_stageRoot.transform, false);

            Vector3 localPos = SlotToLocalPos(unit.Side, unit.Slot);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, unit.Side == BattleSide.Player ? 0f : 180f, 0f);
            Vector3 baseScale = Vector3.one * unit.VisualScale;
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

            var av = new ActorVisual
            {
                Unit = unit,
                Root = root,
                BaseLocalPos = localPos,
                AnimStartLocalPos = localPos,
                BaseScale = baseScale,
                GhostValue = unit.IsQueuedNextWave ? 1f : 0f,
                GhostStart = unit.IsQueuedNextWave ? 1f : 0f,
                GhostTarget = unit.IsQueuedNextWave ? 1f : 0f
            };
            visual.GetComponentsInChildren(true, av.Renderers);
            ApplyGhostValue(av, av.GhostValue);

            _actors[unit.UnitId] = av;
        }

        private void BuildSlotTile(BattleSide side, BattleSlotCoord coord, Material mat, Vector3 size)
        {
            Vector3 pos = SlotToLocalPos(side, coord);
            var frame = AddBox(_stageRoot.transform, $"SlotFrame_{side}_{coord.Row}_{coord.Column}",
                new Vector3(pos.x, 0.005f, pos.z),
                new Vector3(size.x + 0.06f, 0.02f, size.z + 0.06f),
                wallCapDarkMat);

            var tile = AddBox(_stageRoot.transform, $"Slot_{side}_{coord.Row}_{coord.Column}",
                new Vector3(pos.x, 0.022f, pos.z),
                size,
                mat);
            _tiles.Add(new SlotTileVisual
            {
                Side = side,
                Coord = coord,
                TileRenderer = tile.GetComponent<Renderer>(),
                DefaultMat = mat
            });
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

        private void ApplyGhostValue(ActorVisual av, float ghost)
        {
            av.GhostValue = ghost;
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
            float dt = Time.deltaTime;

            foreach (var kv in _actors)
            {
                var av = kv.Value;
                if (av.Root == null) continue;

                // 1. Wave promotion glide & ghost materialization (1.0 -> 0.0)
                Vector3 pos = av.BaseLocalPos;
                if (av.MoveDuration > 0f && av.MoveTimer < av.MoveDuration)
                {
                    av.MoveTimer = Mathf.Min(av.MoveDuration, av.MoveTimer + dt);
                    float t = av.MoveTimer / av.MoveDuration;
                    float ease = 1f - Mathf.Pow(1f - t, 3f);
                    pos = Vector3.Lerp(av.AnimStartLocalPos, av.BaseLocalPos, ease);
                    pos.y += Mathf.Sin(t * Mathf.PI) * 0.24f;
                    ApplyGhostValue(av, Mathf.Lerp(av.GhostStart, av.GhostTarget, ease));
                    if (av.MoveTimer >= av.MoveDuration)
                    {
                        av.MoveDuration = 0f;
                        ApplyGhostValue(av, av.GhostTarget);
                    }
                }

                Vector3 scale = av.BaseScale;

                // 2. Attack lunge squash & stretch
                if (av.LungeTimer > 0f)
                {
                    av.LungeTimer = Mathf.Max(0f, av.LungeTimer - dt);
                    float n = 1f - (av.LungeTimer / 0.34f);
                    float thrust = Mathf.Sin(n * Mathf.PI);
                    pos += av.LungeOffset * thrust;
                    pos.y += thrust * 0.14f;
                    scale = Vector3.Scale(av.BaseScale, new Vector3(1f - thrust * 0.14f, 1f + thrust * 0.18f, 1f + thrust * 0.14f));
                }

                // 3. Skill / Buff cast hop
                if (av.CastHopTimer > 0f)
                {
                    av.CastHopTimer = Mathf.Max(0f, av.CastHopTimer - dt);
                    float n = 1f - (av.CastHopTimer / 0.36f);
                    float arc = Mathf.Sin(Mathf.Clamp01(n) * Mathf.PI);
                    pos.y += arc * 0.34f;
                    scale = Vector3.Scale(av.BaseScale, new Vector3(1f + arc * 0.10f, 1f + arc * 0.10f, 1f + arc * 0.10f));
                }

                // 4. Hit recoil shake & flat squash
                if (av.HitShakeTimer > 0f)
                {
                    av.HitShakeTimer = Mathf.Max(0f, av.HitShakeTimer - dt);
                    float intensity = av.HitShakeTimer / 0.34f;
                    pos.x += Mathf.Sin(Time.unscaledTime * 68f) * 0.14f * intensity;
                    scale = Vector3.Scale(av.BaseScale, new Vector3(1f + 0.22f * intensity, 1f - 0.24f * intensity, 1f + 0.22f * intensity));
                }

                // 5. Defeat shrink-pop
                if (av.IsDefeatedAnim)
                {
                    if (av.DefeatTimer > 0f)
                    {
                        av.DefeatTimer = Mathf.Max(0f, av.DefeatTimer - dt);
                        float rem = av.DefeatTimer / 0.38f;
                        scale = av.BaseScale * rem;
                        av.Root.transform.Rotate(0f, 540f * dt, 0f);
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

                av.Root.transform.localPosition = pos;
                av.Root.transform.localScale = scale;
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
