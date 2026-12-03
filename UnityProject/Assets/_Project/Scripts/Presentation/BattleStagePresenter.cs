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

        [Header("Optional Cutout Diorama Props for Expanded Backdrop Walls")]
        [SerializeField] private Material cutoutVineHangMat;
        [SerializeField] private Material cutoutCornerFernMat;
        [SerializeField] private Material cutoutWallPosterMat;
        [SerializeField] private Material cutoutCableLoopMat;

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
        private Transform _platformRoot;
        private float _platformUnfoldTimer;
        private readonly Dictionary<string, ActorVisual> _actors = new Dictionary<string, ActorVisual>();
        private readonly List<SlotTileVisual> _tiles = new List<SlotTileVisual>();
        private MaterialPropertyBlock _mpb;
        private static readonly int GhostAmountId = Shader.PropertyToID("_GhostAmount");
        private static readonly int VisibilityPropId = Shader.PropertyToID("_Visibility");
        private static readonly int DitherFadePropId = Shader.PropertyToID("_DitherFade");
        private static readonly int GlobalBattleLightingId = Shader.PropertyToID("_Chu2uBattleLighting");

        // Refined Nippon Ichi / Disgaea tactical grid layout over expanded bright arena:
        // - Player rows stepped 1 row closer toward midfield so allies feel punchy and prominent above the bottom party bar!
        // - Crisp 2.10m clash zone between frontlines
        // - Next-wave ghost enemies pushed far deeper (+6.45..+7.65m) as subtle looming reinforcements
        private const float PlayerColSpacing = 1.12f;
        private const float EnemyColSpacing  = 1.04f;
        private const float PlayerBackZ      = -2.25f;
        private const float PlayerFrontZ     = -1.05f;
        private const float EnemyFrontZ      =  1.05f;
        private const float EnemyBackZ       =  2.25f;
        private const float GhostFrontZ      =  6.45f;
        private const float GhostBackZ       =  7.65f;

        public Vector3 ArenaCameraFocusOffset => Vector3.zero;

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

        public void ConfigureCutoutMaterials(Material vineHang, Material cornerFern, Material wallPoster, Material cableLoop)
        {
            cutoutVineHangMat = vineHang;
            cutoutCornerFernMat = cornerFern;
            cutoutWallPosterMat = wallPoster;
            cutoutCableLoopMat = cableLoop;
        }

        public Vector3 BuildBattleStage(Vector3 worldAnchor, BattleEngine engine, float arenaYawDegrees = 0f)
        {
            ClearStage();
            if (engine == null) return worldAnchor;

            _mpb = new MaterialPropertyBlock();
            Shader.SetGlobalFloat(GlobalBattleLightingId, 1f);
            _stageRoot = new GameObject("_SubdividedBattleArena");
            _stageRoot.transform.SetParent(transform, false);
            _stageRoot.transform.position = new Vector3(worldAnchor.x, 0.03f, worldAnchor.z);
            _stageRoot.transform.rotation = Quaternion.Euler(0f, arenaYawDegrees, 0f);

            // 1. Option D: In-Place "Signal Space Expansion" Arena Platform!
            //    Unfolds a clean, bright, generous 8.4m x 12.6m fine-pixel sandstone & mint battle deck right at the encounter site,
            //    bridging any chasm/void and pushing framing backdrop walls safely outside so NO unit ever clips walls or floats over water!
            BuildSignalSpaceExpansionDeck(_stageRoot.transform);

            // Ultra-thin tactical midfield divider line floating crisply over the expanded pixel-art arena floor!
            AddBox(_stageRoot.transform, "CenterDividerLine", new Vector3(0f, 0.016f, 0.0f), new Vector3(6.8f, 0.010f, 0.048f), signalGreenMat);
            AddBox(_stageRoot.transform, "DividerCapLeft",    new Vector3(-3.44f, 0.024f, 0.0f), new Vector3(0.16f, 0.038f, 0.16f), wallTrimBlueMat);
            AddBox(_stageRoot.transform, "DividerCapRight",   new Vector3( 3.44f, 0.024f, 0.0f), new Vector3(0.16f, 0.038f, 0.16f), wallTrimBlueMat);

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

                float radius = 0.56f * Mathf.Clamp(av.Unit.VisualScale, 0.75f, 1.9f);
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

        public void ClearStage()
        {
            Shader.SetGlobalFloat(GlobalBattleLightingId, 0f);
            _actors.Clear();
            _tiles.Clear();
            _platformRoot = null;
            _platformUnfoldTimer = 0f;
            if (_stageRoot != null)
            {
                _stageRoot.SetActive(false);
                if (Application.isPlaying) Destroy(_stageRoot);
                else DestroyImmediate(_stageRoot);
                _stageRoot = null;
            }
        }

        /// <summary>
        /// Option D: Unfolds a seamless 8.4m x 12.6m fine-pixel sandstone & mint "Signal Space Expansion"
        /// tactical arena deck right at the encounter site, bridging any chasm/void and framing the far back
        /// and right flanks with uniformly bright dungeon backdrop walls + alpha-cutout vines/ferns!
        /// </summary>
        private void BuildSignalSpaceExpansionDeck(Transform parent)
        {
            var deckGo = new GameObject("SignalSpaceExpansionDeck");
            deckGo.transform.SetParent(parent, false);
            deckGo.transform.localPosition = Vector3.zero;
            _platformRoot = deckGo.transform;
            _platformUnfoldTimer = Application.isPlaying ? 0.30f : 0f;
            if (Application.isPlaying)
            {
                _platformRoot.localScale = new Vector3(0.92f, 0.25f, 0.92f);
            }

            const float arenaW = 8.4f;
            const float arenaL = 12.6f;
            const float centerZ = 2.65f; // covers z = -3.65 .. +8.95 (PlayerBack=-2.25 -> GhostBack=+7.65)

            // 1. Solid pixel-textured sandstone foundation deck (top at y = 0.00m, cleanly covers any chasm water!)
            AddBox(_platformRoot, "ExpandedFloorDeck", new Vector3(0f, -0.09f, centerZ), new Vector3(arenaW, 0.18f, arenaL), floorWarmMat);

            // 2. Central mint signal runway inlay leading from Chu2u's squad toward the enemy frontline!
            AddBox(_platformRoot, "MintCenterRunway", new Vector3(0f, -0.002f, centerZ), new Vector3(2.85f, 0.014f, arenaL - 0.36f), floorMintMat);

            // 3. Sleek dark-slate perimeter curbs + glowing lime Signal Expansion edge rails!
            float halfW = arenaW * 0.5f;
            float zMin = centerZ - arenaL * 0.5f;
            float zMax = centerZ + arenaL * 0.5f;
            AddBox(_platformRoot, "CurbLeft",  new Vector3(-halfW - 0.10f, -0.03f, centerZ), new Vector3(0.20f, 0.22f, arenaL + 0.40f), wallCapDarkMat);
            AddBox(_platformRoot, "CurbRight", new Vector3( halfW + 0.10f, -0.03f, centerZ), new Vector3(0.20f, 0.22f, arenaL + 0.40f), wallCapDarkMat);
            AddBox(_platformRoot, "CurbFront", new Vector3(0f, -0.03f, zMin - 0.10f),        new Vector3(arenaW + 0.20f, 0.22f, 0.20f), wallCapDarkMat);
            AddBox(_platformRoot, "CurbBack",  new Vector3(0f, -0.03f, zMax + 0.10f),        new Vector3(arenaW + 0.20f, 0.22f, 0.20f), wallCapDarkMat);

            AddBox(_platformRoot, "SignalRailLeft",  new Vector3(-halfW + 0.06f, 0.014f, centerZ), new Vector3(0.065f, 0.018f, arenaL - 0.20f), signalGreenMat);
            AddBox(_platformRoot, "SignalRailRight", new Vector3( halfW - 0.06f, 0.014f, centerZ), new Vector3(0.065f, 0.018f, arenaL - 0.20f), signalGreenMat);

            // 4 low-profile corner signal pylons anchoring the unfolded tactical field
            Vector3[] pylonPts =
            {
                new Vector3(-halfW + 0.12f, 0f, zMin + 0.18f),
                new Vector3( halfW - 0.12f, 0f, zMin + 0.18f),
                new Vector3(-halfW + 0.12f, 0f, zMax - 0.18f),
                new Vector3( halfW - 0.12f, 0f, zMax - 0.18f)
            };
            for (int p = 0; p < pylonPts.Length; p++)
            {
                Vector3 pt = pylonPts[p];
                AddBox(_platformRoot, $"PylonBase_{p}", new Vector3(pt.x, 0.16f, pt.z), new Vector3(0.28f, 0.32f, 0.28f), wallTrimBlueMat);
                AddBox(_platformRoot, $"PylonCap_{p}",  new Vector3(pt.x, 0.36f, pt.z), new Vector3(0.18f, 0.08f, 0.18f), signalGreenMat);
            }

            // 4. Clean Architectural Framing Backdrop Walls safely OUTSIDE the arena (zero clipping, zero camera block!)
            //    Back wall sits behind Wave 2 ghosts (z = +7.82); Right flank wall frames the right diagonal side (x = +4.46).
            const float wallH = 1.84f;
            const float wallT = 0.26f;
            float backZ = zMax + 0.32f;
            AddBox(_platformRoot, "ArenaBackWall",       new Vector3(0f, wallH * 0.5f, backZ),         new Vector3(arenaW + 0.90f, wallH, wallT), wallLightMat);
            AddBox(_platformRoot, "ArenaBackCap",        new Vector3(0f, wallH + 0.05f, backZ),        new Vector3(arenaW + 0.98f, 0.10f, wallT + 0.06f), wallCapDarkMat);
            AddBox(_platformRoot, "ArenaBackTrim",       new Vector3(0f, wallH - 0.18f, backZ - 0.04f), new Vector3(arenaW + 0.84f, 0.14f, wallT + 0.02f), wallTrimBlueMat);
            AddBox(_platformRoot, "ArenaBackSignalLine", new Vector3(0f, 0.36f, backZ - 0.15f),        new Vector3(arenaW + 0.40f, 0.08f, 0.05f), signalGreenMat);

            float rightX = halfW + 0.36f;
            float rightZCenter = 3.65f;
            float rightLen = 11.4f;
            AddBox(_platformRoot, "ArenaRightWall",  new Vector3(rightX, wallH * 0.5f, rightZCenter),        new Vector3(wallT, wallH, rightLen), wallLightMat);
            AddBox(_platformRoot, "ArenaRightCap",   new Vector3(rightX, wallH + 0.05f, rightZCenter),       new Vector3(wallT + 0.06f, 0.10f, rightLen + 0.08f), wallCapDarkMat);
            AddBox(_platformRoot, "ArenaRightTrim",  new Vector3(rightX - 0.04f, wallH - 0.18f, rightZCenter), new Vector3(wallT + 0.02f, 0.14f, rightLen - 0.06f), wallTrimBlueMat);

            // Alpha-cutout vines, Chu2u poster, dangling cable & corner ferns on the backdrop walls!
            float backFaceZ = backZ - wallT * 0.5f - 0.04f;
            if (cutoutVineHangMat != null)
            {
                AddCutoutQuad(_platformRoot, "ArenaVine_B1", new Vector3(-2.6f, wallH - 0.34f, backFaceZ), Quaternion.identity, new Vector2(1.25f, 0.96f), cutoutVineHangMat);
                AddCutoutQuad(_platformRoot, "ArenaVine_B2", new Vector3( 2.2f, wallH - 0.34f, backFaceZ), Quaternion.identity, new Vector2(1.25f, 0.96f), cutoutVineHangMat);
                AddCutoutQuad(_platformRoot, "ArenaVine_R1", new Vector3(rightX - wallT * 0.5f - 0.04f, wallH - 0.34f, 1.4f), Quaternion.Euler(0f, 90f, 0f), new Vector2(1.15f, 0.90f), cutoutVineHangMat);
                AddCutoutQuad(_platformRoot, "ArenaVine_R2", new Vector3(rightX - wallT * 0.5f - 0.04f, wallH - 0.34f, 5.2f), Quaternion.Euler(0f, 90f, 0f), new Vector2(1.15f, 0.90f), cutoutVineHangMat);
            }
            if (cutoutWallPosterMat != null)
            {
                AddCutoutQuad(_platformRoot, "ArenaPoster_B", new Vector3(-0.9f, 1.08f, backFaceZ), Quaternion.Euler(0f, 0f, -3f), new Vector2(0.84f, 0.84f), cutoutWallPosterMat);
            }
            if (cutoutCableLoopMat != null)
            {
                AddCutoutQuad(_platformRoot, "ArenaCable_B", new Vector3(0.85f, 1.32f, backFaceZ), Quaternion.identity, new Vector2(1.75f, 0.88f), cutoutCableLoopMat);
            }
            if (cutoutCornerFernMat != null)
            {
                AddCutoutCrossed(_platformRoot, "ArenaFern_BL", new Vector3(-3.65f, 0.30f, backFaceZ - 0.16f), new Vector2(0.74f, 0.68f), cutoutCornerFernMat);
                AddCutoutCrossed(_platformRoot, "ArenaFern_BR", new Vector3( 3.65f, 0.30f, backFaceZ - 0.16f), new Vector2(0.74f, 0.68f), cutoutCornerFernMat);
                AddCutoutCrossed(_platformRoot, "ArenaFern_R",  new Vector3(rightX - wallT * 0.5f - 0.18f, 0.30f, 0.2f), new Vector2(0.68f, 0.62f), cutoutCornerFernMat);
            }

            // Ensure all expanded platform renderers explicitly render at _Visibility=1 and _DitherFade=1
            var allRends = _platformRoot.GetComponentsInChildren<Renderer>(true);
            _mpb.SetFloat(VisibilityPropId, 1f);
            _mpb.SetFloat(DitherFadePropId, 1f);
            for (int i = 0; i < allRends.Length; i++)
            {
                allRends[i].SetPropertyBlock(_mpb);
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
                vis.BaseScale = Vector3.one * u.VisualScale;
                vis.MoveTimer = 0f;
                vis.MoveDuration = 0.62f;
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
            Vector3 baseScale = Vector3.one * (unit.IsQueuedNextWave ? unit.VisualScale * 0.86f : unit.VisualScale);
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

            // Subtle grounded contact shadow disc right beneath feet (hidden while spectral Wave 2 ghost, appears smoothly upon materializing!)
            if (wallCapDarkMat != null)
            {
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = "ContactShadowDisc";
                disc.transform.SetParent(root.transform, false);
                disc.transform.localPosition = new Vector3(0f, -0.028f, 0f);
                disc.transform.localScale = new Vector3(0.50f, 0.004f, 0.50f);
                var col = disc.GetComponent<Collider>();
                if (col != null) DestroyImmediate(col);
                var r = disc.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = wallCapDarkMat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                av.ContactShadowDisc = disc;
            }

            ApplyGhostValue(av, av.GhostValue);

            _actors[unit.UnitId] = av;
        }

        private void BuildSlotOutline(BattleSide side, BattleSlotCoord coord, Material borderMat, float width, float depth)
        {
            // Pure crisp hollow grid border frame (4 thin flat strips resting cleanly on the real dungeon floor!)
            Vector3 pos = SlotToLocalPos(side, coord);
            var slotRoot = new GameObject($"SlotOutline_{side}_{coord.Row}_{coord.Column}");
            slotRoot.transform.SetParent(_stageRoot.transform, false);
            slotRoot.transform.localPosition = new Vector3(pos.x, 0.012f, pos.z);

            const float lineW = 0.036f;
            const float lineH = 0.008f;
            float hx = width * 0.5f;
            float hz = depth * 0.5f;

            var tv = new SlotTileVisual
            {
                Side = side,
                Coord = coord,
                DefaultBorderMat = borderMat
            };

            tv.BorderRenderers.Add(AddBox(slotRoot.transform, "EdgeN", new Vector3(0f, 0f,  hz), new Vector3(width + lineW, lineH, lineW), borderMat).GetComponent<Renderer>());
            tv.BorderRenderers.Add(AddBox(slotRoot.transform, "EdgeS", new Vector3(0f, 0f, -hz), new Vector3(width + lineW, lineH, lineW), borderMat).GetComponent<Renderer>());
            tv.BorderRenderers.Add(AddBox(slotRoot.transform, "EdgeE", new Vector3( hx, 0f, 0f), new Vector3(lineW, lineH, depth + lineW), borderMat).GetComponent<Renderer>());
            tv.BorderRenderers.Add(AddBox(slotRoot.transform, "EdgeW", new Vector3(-hx, 0f, 0f), new Vector3(lineW, lineH, depth + lineW), borderMat).GetComponent<Renderer>());

            // Sleek glowing inner highlight ring (visible ONLY when targeted / hovered / acting!)
            var innerGo = new GameObject("TargetInnerFrame");
            innerGo.transform.SetParent(slotRoot.transform, false);
            innerGo.transform.localPosition = new Vector3(0f, 0.006f, 0f);
            float iw = width - 0.14f;
            float id = depth - 0.14f;
            float ihx = iw * 0.5f;
            float ihz = id * 0.5f;
            const float iLineW = 0.048f;
            AddBox(innerGo.transform, "InN", new Vector3(0f, 0f,  ihz), new Vector3(iw + iLineW, lineH, iLineW), targetGoldMat);
            AddBox(innerGo.transform, "InS", new Vector3(0f, 0f, -ihz), new Vector3(iw + iLineW, lineH, iLineW), targetGoldMat);
            AddBox(innerGo.transform, "InE", new Vector3( ihx, 0f, 0f), new Vector3(iLineW, lineH, id + iLineW), targetGoldMat);
            AddBox(innerGo.transform, "InW", new Vector3(-ihx, 0f, 0f), new Vector3(iLineW, lineH, id + iLineW), targetGoldMat);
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
            float dt = Time.deltaTime;

            if (_platformRoot != null && _platformUnfoldTimer > 0f)
            {
                _platformUnfoldTimer = Mathf.Max(0f, _platformUnfoldTimer - dt);
                float t = 1f - (_platformUnfoldTimer / 0.30f);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                _platformRoot.localScale = new Vector3(
                    Mathf.Lerp(0.92f, 1f, ease),
                    Mathf.Lerp(0.25f, 1f, ease),
                    Mathf.Lerp(0.92f, 1f, ease)
                );
            }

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
                    av.Root.transform.localScale = Vector3.Lerp(av.Root.transform.localScale, av.BaseScale, ease);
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
