using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Dungeon
{
    public class WanderingEnemyState
    {
        public string Id { get; }
        public string DisplayName { get; }
        public int ColorVariantIndex { get; } // 0=Purple, 1=Blue, 2=Yellow, 3=Green (distinct from Red FOE!)
        public GridCoord Coord { get; set; }
        public CardinalDirection Facing { get; set; }

        public WanderingEnemyState(string id, string displayName, int variant, GridCoord coord, CardinalDirection facing)
        {
            Id = id;
            DisplayName = displayName;
            ColorVariantIndex = variant;
            Coord = coord;
            Facing = facing;
        }
    }

    /// <summary>
    /// Labyrinth of Refrain-style dungeon spawner: when the 3-stage Encounter Radar fills to 100%,
    /// instead of ambush-teleporting into battle on the player's face, a visible wandering enemy symbol
    /// materializes on a nearby walkable floor tile (2..4 tiles away). It steps 1 tile per player turn
    /// (stalking when close) and strictly obeys directional FOV rules!
    /// </summary>
    public class DungeonWanderingEnemyManager
    {
        public const int MaxConcurrentEnemies = 2;

        private readonly List<WanderingEnemyState> _enemies = new List<WanderingEnemyState>();
        private readonly Func<int, int, int> _rngRange;
        private int _spawnSerial;

        public IReadOnlyList<WanderingEnemyState> Enemies => _enemies;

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

        /// <summary>
        /// Spawns a visible wandering enemy squad 2..4 tiles away from the player when the radar peaks.
        /// Never spawns directly on the player's tile, on chasms/void, or on top of the FOE.
        /// </summary>
        public WanderingEnemyState TrySpawnNearPlayer(DungeonFloorModel floor, GridCoord? foeCoord)
        {
            if (floor == null || _enemies.Count >= MaxConcurrentEnemies) return null;

            var preferredCandidates = new List<GridCoord>();
            var fallbackCandidates = new List<GridCoord>();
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
                    if (dist >= 2 && dist <= 4)
                    {
                        preferredCandidates.Add(c);
                    }
                    else if (dist >= 5 && dist <= 7)
                    {
                        fallbackCandidates.Add(c);
                    }
                }
            }

            var pool = preferredCandidates.Count > 0 ? preferredCandidates : fallbackCandidates;
            if (pool.Count == 0) return null;

            GridCoord spawnPos = pool[_rngRange(0, pool.Count - 1)];
            _spawnSerial++;
            int variant = (_spawnSerial - 1) % 4;
            string name = variant switch
            {
                0 => "游荡紫宇宙猫小队",
                1 => "游荡蓝宇宙猫小队",
                2 => "游荡黄宇宙猫小队",
                _ => "游荡绿宇宙猫小队"
            };

            CardinalDirection face = ResolveDirToward(spawnPos, p, CardinalDirection.South);
            var spawned = new WanderingEnemyState($"wander_{_spawnSerial}", name, variant, spawnPos, face);
            _enemies.Add(spawned);
            return spawned;
        }

        /// <summary>
        /// Advances all active wandering enemies by 1 tile on a player turn.
        /// Enemies within Manhattan distance 3 gently stalk toward the player; farther enemies roam nearby corridors.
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
                if (enemy.Coord == playerPos)
                {
                    collided = enemy;
                    continue;
                }

                int dist = Math.Abs(enemy.Coord.X - playerPos.X) + Math.Abs(enemy.Coord.Y - playerPos.Y);
                CardinalDirection? chosenDir = null;

                if (dist <= 3)
                {
                    // Gentle stalk toward player along open edges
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
                    // Roam randomly along valid open edges
                    var validDirs = new List<CardinalDirection>(4);
                    for (int d = 0; d < 4; d++)
                    {
                        var dir = (CardinalDirection)d;
                        if (CanEnemyStep(floor, enemy, dir, foeCoord)) validDirs.Add(dir);
                    }
                    if (validDirs.Count > 0)
                    {
                        chosenDir = validDirs[_rngRange(0, validDirs.Count - 1)];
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
