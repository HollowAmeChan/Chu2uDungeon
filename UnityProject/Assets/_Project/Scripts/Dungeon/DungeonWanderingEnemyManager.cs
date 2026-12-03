using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Dungeon
{
    public enum WanderingEnemyAlertState
    {
        Patrol = 0, // Calm ambient wandering (default on spawn — never instantly aggros!)
        Alert  = 1  // Spotted player nearby -> actively stalks toward player
    }

    public class WanderingEnemyState
    {
        public string Id { get; }
        public string DisplayName { get; }
        public int ColorVariantIndex { get; } // 0=Purple, 1=Blue, 2=Yellow, 3=Green (distinct from Red FOE!)
        public GridCoord Coord { get; set; }
        public CardinalDirection Facing { get; set; }
        public WanderingEnemyAlertState AlertState { get; set; }
        public bool IsSpecialChainPack { get; }
        private int _escapeGraceThroughTurn = -1;

        internal void GrantEscapeGrace(int currentTurn) =>
            _escapeGraceThroughTurn = currentTurn + DungeonFloorModel.EscapeGraceTurns;

        public bool HasEscapeGrace(int turn) => turn <= _escapeGraceThroughTurn;

        public WanderingEnemyState(string id, string displayName, int variant, GridCoord coord,
            CardinalDirection facing, bool isSpecialChainPack = false)
        {
            Id = id;
            DisplayName = displayName;
            ColorVariantIndex = variant;
            Coord = coord;
            Facing = facing;
            AlertState = WanderingEnemyAlertState.Patrol;
            IsSpecialChainPack = isSpecialChainPack;
        }
    }

    /// <summary>
    /// Labyrinth of Refrain-style dungeon spawner: when the Encounter Radar fills to 100%,
    /// spawns a calm patrolling wandering enemy FAR AWAY outside the player's immediate FOV (6..12 tiles away)
    /// so monsters never pop out of thin air in front of the player or instantly aggro!
    /// They roam corridors naturally and only enter Alert chase when the player enters close proximity.
    /// </summary>
    public class DungeonWanderingEnemyManager
    {
        public const int MaxConcurrentEnemies = 4;

        private readonly List<WanderingEnemyState> _enemies = new List<WanderingEnemyState>();
        private readonly Func<int, int, int> _rngRange;
        private int _spawnSerial;

        public IReadOnlyList<WanderingEnemyState> Enemies => _enemies;

        public void GrantEscapeGrace(int currentTurn)
        {
            for (int i = 0; i < _enemies.Count; i++)
                _enemies[i].GrantEscapeGrace(currentTurn);
        }

        public DungeonWanderingEnemyManager(Func<int, int, int> rngInclusive = null)
        {
            if (rngInclusive != null)
            {
                _rngRange = (min, max) => Math.Clamp(rngInclusive(min, max), min, Math.Max(min, max));
            }
            else
            {
                var rng = new Random();
                _rngRange = (min, max) => rng.Next(min, Math.Max(min, max) + 1);
            }
        }

        public void AddInitialPatrol(DungeonFloorModel floor, GridCoord coord, GridCoord? foeCoord)
        {
            if (_enemies.Count >= MaxConcurrentEnemies || !floor.GetCell(coord).IsWalkable ||
                coord == floor.PlayerCoord || coord == foeCoord || GetEnemyAt(coord) != null) return;
            int variant = _spawnSerial++ % 4;
            _enemies.Add(new WanderingEnemyState($"InitialPatrol_{_spawnSerial}", "游荡宇宙猫", variant,
                coord, CardinalDirection.West));
        }

        public void ClearAll()
        {
            _enemies.Clear();
        }

        public bool RemoveEnemy(string id)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].Id == id)
                {
                    _enemies.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public WanderingEnemyState GetEnemyAt(GridCoord coord)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].Coord == coord) return _enemies[i];
            }
            return null;
        }

        public List<WanderingEnemyState> GetNearbyReinforcements(
            GridCoord playerCoord, string primaryEnemyId, int maxManhattanDist = 2)
        {
            var nearby = new List<WanderingEnemyState>();
            int maxDistance = Math.Max(0, maxManhattanDist);
            for (int i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (enemy == null || enemy.Id == primaryEnemyId) continue;

                int distance = Math.Abs(enemy.Coord.X - playerCoord.X) + Math.Abs(enemy.Coord.Y - playerCoord.Y);
                if (distance <= maxDistance) nearby.Add(enemy);
            }

            return nearby;
        }

        /// <summary>
        /// Spawns a calm patrolling wandering enemy squad FAR away outside the player's current facing FOV
        /// (ideally 6..12 tiles away, never popping out of thin air right beside the player!).
        /// Gracefully falls back on tiny test arenas so unit tests remain deterministic.
        /// </summary>
        public WanderingEnemyState TrySpawnNearPlayer(DungeonFloorModel floor, GridCoord? foeCoord)
        {
            if (floor == null || _enemies.Count >= MaxConcurrentEnemies) return null;

            var tier1FarOutOfSight = new List<GridCoord>();   // Ideal: dist 6..12 AND outside VisibleInFacingFov
            var tier2MidOutOfSight = new List<GridCoord>();   // Fallback: dist 5+ (or any out-of-sight >= 4)
            var tier3AnyFar        = new List<GridCoord>();   // Fallback: dist >= 5 even if visible
            var tier4TinyMapFallback = new List<GridCoord>(); // Fallback for tiny unit-test grids: dist >= 2
            GridCoord p = floor.PlayerCoord;

            for (int y = 0; y < floor.Height; y++)
            {
                for (int x = 0; x < floor.Width; x++)
                {
                    var c = new GridCoord(x, y);
                    if (c == p) continue;
                    if (foeCoord.HasValue && foeCoord.Value == c) continue;
                    if (GetEnemyAt(c) != null) continue;

                    var cell = floor.GetCell(c);
                    if (!cell.IsWalkable) continue;

                    int dist = Math.Abs(c.X - p.X) + Math.Abs(c.Y - p.Y);
                    bool inPlayerFov = floor.GetVisibility(c) == TileVisibilityState.VisibleInFacingFov;

                    if (dist >= 6 && dist <= 13 && !inPlayerFov)
                    {
                        tier1FarOutOfSight.Add(c);
                    }
                    else if (dist >= 4 && !inPlayerFov)
                    {
                        tier2MidOutOfSight.Add(c);
                    }
                    else if (dist >= 5)
                    {
                        tier3AnyFar.Add(c);
                    }
                    else if (dist >= 2)
                    {
                        tier4TinyMapFallback.Add(c);
                    }
                }
            }

            List<GridCoord> pool =
                tier1FarOutOfSight.Count > 0 ? tier1FarOutOfSight :
                tier2MidOutOfSight.Count > 0 ? tier2MidOutOfSight :
                tier3AnyFar.Count > 0 ? tier3AnyFar :
                tier4TinyMapFallback;
            if (pool.Count == 0) return null;

            GridCoord spawnPos = pool[_rngRange(0, pool.Count - 1)];
            _spawnSerial++;
            int variant = (_spawnSerial - 1) % 4;
            bool isSpecialChainPack = _rngRange(1, 100) > 78;
            string name = isSpecialChainPack
                ? "【连战】暴走精英宇宙猫群"
                : variant switch
            {
                0 => "游荡紫宇宙猫小队",
                1 => "游荡蓝宇宙猫小队",
                2 => "游荡黄宇宙猫小队",
                _ => "游荡绿宇宙猫小队"
            };

            // Start facing a natural corridor direction in CALM Patrol state (no instant aggro!)
            CardinalDirection face = (CardinalDirection)_rngRange(0, 3);
            var spawned = new WanderingEnemyState($"wander_{_spawnSerial}", name, variant, spawnPos, face, isSpecialChainPack);
            _enemies.Add(spawned);
            return spawned;
        }

        /// <summary>
        /// Advances all active wandering enemies by 1 tile on a player turn:
        /// - Patrol state (default): calmly roams corridors (preferring forward momentum over jerky backtracking).
        /// - Alert state: engages only when player enters close proximity (dist <= 3 with clear approach) and drops aggro if player pulls away (dist >= 6).
        /// Returns the first enemy that steps onto PlayerCoord (or null if none).
        /// </summary>
        public WanderingEnemyState StepAllOneTurn(DungeonFloorModel floor, GridCoord? foeCoord)
        {
            if (floor == null || _enemies.Count == 0) return null;

            GridCoord playerPos = floor.PlayerCoord;
            WanderingEnemyState collided = null;

            for (int i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.HasEscapeGrace(floor.TurnCount)) continue;
                if (enemy.Coord == playerPos)
                {
                    collided = enemy;
                    continue;
                }

                int dist = Math.Abs(enemy.Coord.X - playerPos.X) + Math.Abs(enemy.Coord.Y - playerPos.Y);

                // Update calm Patrol <-> Alert aggro state
                if (enemy.AlertState == WanderingEnemyAlertState.Patrol)
                {
                    if (dist <= 3 && HasClearProximitySight(floor, enemy.Coord, playerPos))
                    {
                        enemy.AlertState = WanderingEnemyAlertState.Alert;
                    }
                }
                else if (dist >= 6)
                {
                    enemy.AlertState = WanderingEnemyAlertState.Patrol;
                }

                CardinalDirection? chosenDir = null;

                if (enemy.AlertState == WanderingEnemyAlertState.Alert)
                {
                    // Alert chase toward player along open edges
                    CardinalDirection primary = ResolveDirToward(enemy.Coord, playerPos, enemy.Facing);
                    if (CanEnemyStep(floor, enemy, primary, foeCoord))
                    {
                        chosenDir = primary;
                    }
                    else
                    {
                        CardinalDirection secondary = ResolveSecondaryToward(enemy.Coord, playerPos, primary);
                        if (secondary != primary && CanEnemyStep(floor, enemy, secondary, foeCoord))
                        {
                            chosenDir = secondary;
                        }
                    }
                }

                if (!chosenDir.HasValue)
                {
                    // Calm corridor patrol: prefer continuing forward or turning 90 deg; only reverse at dead ends!
                    var nonReverseDirs = new List<CardinalDirection>(3);
                    CardinalDirection backDir = enemy.Facing.Opposite();
                    bool canReverse = false;

                    for (int d = 0; d < 4; d++)
                    {
                        var dir = (CardinalDirection)d;
                        if (!CanEnemyStep(floor, enemy, dir, foeCoord)) continue;
                        if (dir == backDir) canReverse = true;
                        else nonReverseDirs.Add(dir);
                    }

                    if (nonReverseDirs.Count > 0)
                    {
                        // Mild momentum bias toward continuing straight when corridor allows
                        if (nonReverseDirs.Contains(enemy.Facing) && _rngRange(0, 2) > 0)
                        {
                            chosenDir = enemy.Facing;
                        }
                        else
                        {
                            chosenDir = nonReverseDirs[_rngRange(0, nonReverseDirs.Count - 1)];
                        }
                    }
                    else if (canReverse)
                    {
                        chosenDir = backDir;
                    }
                }

                if (chosenDir.HasValue)
                {
                    enemy.Facing = chosenDir.Value;
                    enemy.Coord = enemy.Coord.Step(chosenDir.Value);
                }

                if (enemy.Coord == playerPos && collided == null)
                {
                    collided = enemy;
                }
            }

            return collided;
        }

        private static bool HasClearProximitySight(DungeonFloorModel floor, GridCoord from, GridCoord to)
        {
            int dx = to.X - from.X;
            int dy = to.Y - from.Y;
            int manhattan = Math.Abs(dx) + Math.Abs(dy);
            if (manhattan <= 1)
            {
                CardinalDirection stepDir = ResolveDirToward(from, to, CardinalDirection.North);
                return !floor.IsEdgeOpaque(from, stepDir);
            }
            if (dx == 0 || dy == 0)
            {
                CardinalDirection stepDir = ResolveDirToward(from, to, CardinalDirection.North);
                GridCoord cur = from;
                for (int s = 0; s < manhattan; s++)
                {
                    if (floor.IsEdgeOpaque(cur, stepDir)) return false;
                    cur = cur.Step(stepDir);
                }
                return true;
            }
            // Diagonal within dist <= 3: allow if either L-corner path isn't wall-blocked
            CardinalDirection hDir = dx > 0 ? CardinalDirection.East : CardinalDirection.West;
            CardinalDirection vDir = dy > 0 ? CardinalDirection.North : CardinalDirection.South;
            bool clearHV = !floor.IsEdgeOpaque(from, hDir) && !floor.IsEdgeOpaque(from.Step(hDir), vDir);
            bool clearVH = !floor.IsEdgeOpaque(from, vDir) && !floor.IsEdgeOpaque(from.Step(vDir), hDir);
            return clearHV || clearVH;
        }

        private bool CanEnemyStep(DungeonFloorModel floor, WanderingEnemyState self, CardinalDirection dir, GridCoord? foeCoord)
        {
            if (!floor.CanMove(self.Coord, dir, out _)) return false;
            GridCoord target = self.Coord.Step(dir);
            if (foeCoord.HasValue && foeCoord.Value == target) return false;
            var other = GetEnemyAt(target);
            if (other != null && other != self) return false;
            return true;
        }

        private static CardinalDirection ResolveDirToward(GridCoord from, GridCoord to, CardinalDirection fallback)
        {
            int dx = to.X - from.X;
            int dy = to.Y - from.Y;
            if (dx == 0 && dy == 0) return fallback;
            if (Math.Abs(dx) >= Math.Abs(dy)) return dx > 0 ? CardinalDirection.East : CardinalDirection.West;
            return dy > 0 ? CardinalDirection.North : CardinalDirection.South;
        }

        private static CardinalDirection ResolveSecondaryToward(GridCoord from, GridCoord to, CardinalDirection primary)
        {
            int dx = to.X - from.X;
            int dy = to.Y - from.Y;
            if (primary == CardinalDirection.East || primary == CardinalDirection.West)
            {
                if (dy > 0) return CardinalDirection.North;
                if (dy < 0) return CardinalDirection.South;
            }
            else
            {
                if (dx > 0) return CardinalDirection.East;
                if (dx < 0) return CardinalDirection.West;
            }
            return primary;
        }
    }
}
