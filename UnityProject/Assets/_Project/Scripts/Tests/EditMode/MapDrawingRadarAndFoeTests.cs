using System.Collections.Generic;
using NUnit.Framework;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.MapDrawing;

namespace Chu2uDungeon.Tests.EditMode
{
    public class MapDrawingRadarAndFoeTests
    {
        private static DungeonFloorModel BuildTestFloor(int w, int h, GridCoord start, CardinalDirection facing)
        {
            var cells = new DungeonCellData[w * h];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].Floor = DungeonFloorKind.WarmStone;
            }
            return new DungeonFloorModel(w, h, cells, start, facing);
        }

        [Test]
        public void AutoMap_StrictlyPaintsOnlyUnderfootTile_NeverDistantVisibleChestAcrossChasm()
        {
            var floor = BuildTestFloor(6, 6, new GridCoord(2, 1), CardinalDirection.North);
            var chasm = floor.GetCell(2, 2);
            chasm.Floor = DungeonFloorKind.SightThroughChasm;
            floor.SetCell(2, 2, chasm);

            var chestCell = floor.GetCell(2, 3);
            chestCell.Prop = DungeonPropKind.TreasureChest;
            floor.SetCell(2, 3, chestCell);

            DungeonFovCalculator.RecomputeVisibility(floor, viewDistance: 4);
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, floor.GetVisibility(2, 3), "Chest across chasm must be visible in 3D");

            var map = new MapDrawingModel(6, 6, AutoMapMode.UnderfootFloorOnly);
            map.ApplyAutoMapUnderfoot(floor);

            Assert.AreEqual(MapPaintColor.FloorStandard, map.GetCell(2, 1).FloorColor, "Underfoot tile MUST be auto-painted");
            Assert.AreEqual(MapPaintColor.None, map.GetCell(2, 2).FloorColor, "Chasm ahead must NOT be auto-painted");
            Assert.AreEqual(MapPaintColor.None, map.GetCell(2, 3).FloorColor, "Distant visible chest tile must NOT be auto-painted");
            Assert.AreEqual(MapPinType.None, map.GetCell(2, 3).Pin, "Distant visible chest must NOT be auto-pinned");
        }

        [Test]
        public void AutoMapDefault_DrawsUnderfootFloorAndAdjacentWalls_NeverDistantWalls()
        {
            var floor = BuildTestFloor(6, 6, new GridCoord(2, 1), CardinalDirection.North);
            var cell = floor.GetCell(2, 1);
            cell.WestEdge = DungeonEdgeKind.SolidWall;
            cell.SouthEdge = DungeonEdgeKind.SolidWall;
            floor.SetCell(2, 1, cell);

            // Distant wall 2 tiles ahead
            var far = floor.GetCell(2, 3);
            far.NorthEdge = DungeonEdgeKind.SolidWall;
            floor.SetCell(2, 3, far);

            DungeonFovCalculator.RecomputeVisibility(floor, viewDistance: 4);
            var map = new MapDrawingModel(6, 6); // Default is UnderfootFloorAndWalls!
            map.ApplyAutoMapUnderfoot(floor);

            Assert.AreEqual(AutoMapMode.UnderfootFloorAndWalls, map.AutoMapMode);
            Assert.AreEqual(MapPaintColor.FloorStandard, map.GetCell(2, 1).FloorColor);
            Assert.IsTrue(map.HasWallEdge(new GridCoord(2, 1), CardinalDirection.West), "Adjacent underfoot west wall must auto-draw");
            Assert.IsTrue(map.HasWallEdge(new GridCoord(2, 1), CardinalDirection.South), "Adjacent underfoot south wall must auto-draw");
            Assert.IsFalse(map.HasWallEdge(new GridCoord(2, 1), CardinalDirection.North), "Open north corridor must not draw a wall");
            Assert.IsFalse(map.HasWallEdge(new GridCoord(2, 3), CardinalDirection.North), "Distant visible wall must NOT auto-draw");
        }

        [Test]
        public void AutoMap_PreservesCustomManualFloorColor()
        {
            var floor = BuildTestFloor(5, 5, new GridCoord(2, 2), CardinalDirection.North);
            var map = new MapDrawingModel(5, 5, AutoMapMode.UnderfootFloorOnly);

            map.SetFloorColor(new GridCoord(2, 2), MapPaintColor.FloorSpecial);
            map.ApplyAutoMapUnderfoot(floor);

            Assert.AreEqual(MapPaintColor.FloorSpecial, map.GetCell(2, 2).FloorColor, "Auto-map must never clobber custom player paint");
        }

        [Test]
        public void InteractionRefresh_UpgradesClosedChestPinToOpenedAndSavesBeaconMemo()
        {
            var floor = BuildTestFloor(5, 5, new GridCoord(2, 2), CardinalDirection.North);
            var chestCell = floor.GetCell(2, 3);
            chestCell.Prop = DungeonPropKind.TreasureChest;
            floor.SetCell(2, 3, chestCell);

            var beaconCell = floor.GetCell(2, 2);
            beaconCell.Prop = DungeonPropKind.SignalBeacon;
            beaconCell.PropNote = "东侧裂隙对面有宝箱";
            floor.SetCell(2, 2, beaconCell);

            var map = new MapDrawingModel(5, 5);
            // Player manually marked chest as Closed beforehand
            map.SetPin(new GridCoord(2, 3), MapPinType.TreasureClosed);

            // Interact underfoot with beacon
            Assert.IsTrue(floor.TryInteractInFrontOrUnderfoot(out GridCoord beaconPos, out DungeonPropKind bProp, out _));
            map.ApplyInteractionRefresh(floor, beaconPos, bProp);
            Assert.AreEqual(MapPinType.EventExclamation, map.GetCell(2, 2).Pin);
            Assert.AreEqual("东侧裂隙对面有宝箱", map.GetCell(2, 2).Memo);

            // Clear underfoot prop to test interacting with chest directly in front
            var cleared = floor.GetCell(2, 2);
            cleared.Prop = DungeonPropKind.None;
            floor.SetCell(2, 2, cleared);

            Assert.IsTrue(floor.TryInteractInFrontOrUnderfoot(out GridCoord chestPos, out DungeonPropKind cProp, out _));
            map.ApplyInteractionRefresh(floor, chestPos, cProp);
            Assert.AreEqual(MapPinType.TreasureOpened, map.GetCell(2, 3).Pin, "Opening chest must upgrade map pin from Closed to Opened");
        }

        [Test]
        public void ManualWallAndStroke_MirrorsSymmetrically_SupportsUndoRedoAndJson()
        {
            var map = new MapDrawingModel(6, 6);

            map.BeginStroke();
            map.SetFloorColor(new GridCoord(1, 1), MapPaintColor.FloorHazard);
            map.SetWallEdge(new GridCoord(1, 1), CardinalDirection.East, true);
            map.SetMemo(new GridCoord(1, 1), "裂隙边缘");
            map.EndStroke();

            Assert.IsTrue(map.HasWallEdge(new GridCoord(1, 1), CardinalDirection.East));
            Assert.IsTrue(map.HasWallEdge(new GridCoord(2, 1), CardinalDirection.West), "Shared wall edge must mirror symmetrically");

            // Single stroke undoes all 3 edits atomically!
            Assert.IsTrue(map.Undo());
            Assert.AreEqual(MapPaintColor.None, map.GetCell(1, 1).FloorColor);
            Assert.IsFalse(map.HasWallEdge(new GridCoord(2, 1), CardinalDirection.West));

            // Redo restores all 3 edits!
            Assert.IsTrue(map.Redo());
            Assert.AreEqual(MapPaintColor.FloorHazard, map.GetCell(1, 1).FloorColor);
            Assert.IsTrue(map.HasWallEdge(new GridCoord(2, 1), CardinalDirection.West));
            Assert.AreEqual("裂隙边缘", map.GetCell(1, 1).Memo);

            // JSON round-trip
            string json = map.ToJson();
            var loaded = new MapDrawingModel(6, 6);
            Assert.IsTrue(loaded.LoadFromJson(json));
            Assert.AreEqual(MapPaintColor.FloorHazard, loaded.GetCell(1, 1).FloorColor);
            Assert.IsTrue(loaded.HasWallEdge(new GridCoord(2, 1), CardinalDirection.West));
            Assert.AreEqual("裂隙边缘", loaded.GetCell(1, 1).Memo);
        }

        [Test]
        public void EncounterRadar_AdvancesGreenYellowRedAndResetsOnEncounter()
        {
            // Fixed +25 per step so tiers are deterministic: 0->25(Green)->50(Yellow)->75(Red)->100(Trigger & reset to 0)
            var radar = new EncounterRadarModel(25, 25, (min, max) => 25);
            int triggers = 0;
            radar.OnEncounterTriggered += count => triggers = count;

            Assert.AreEqual(EncounterDangerTier.SafeGreen, radar.CurrentTier);
            Assert.IsFalse(radar.AdvanceStep()); // 25
            Assert.AreEqual(EncounterDangerTier.SafeGreen, radar.CurrentTier);

            Assert.IsFalse(radar.AdvanceStep()); // 50
            Assert.AreEqual(EncounterDangerTier.CautionYellow, radar.CurrentTier);

            Assert.IsFalse(radar.AdvanceStep()); // 75
            Assert.AreEqual(EncounterDangerTier.DangerRed, radar.CurrentTier);

            Assert.IsTrue(radar.AdvanceStep()); // 100 -> trigger & reset!
            Assert.AreEqual(1, triggers);
            Assert.AreEqual(0, radar.DangerValue);
            Assert.AreEqual(EncounterDangerTier.SafeGreen, radar.CurrentTier);
        }

        [Test]
        public void EncounterRadar_RespectsDangerLevel0Safe_Level1ThirtySteps_AndLevel5TenSteps()
        {
            // Midpoint deterministic RNG (t = 0.5) => exact expected step count!
            var safeRadar = EncounterRadarModel.ForDangerLevel(0, (min, max) => 50);
            for (int i = 0; i < 40; i++) Assert.IsFalse(safeRadar.AdvanceStep());
            Assert.AreEqual(0, safeRadar.DangerValue, "Danger Level 0 safe zone must never rise");

            var lv1 = EncounterRadarModel.ForDangerLevel(1, (min, max) => 50);
            int lv1Steps = 0;
            while (!lv1.AdvanceStep() && lv1Steps < 60) lv1Steps++;
            lv1Steps++; // include triggering step
            Assert.AreEqual(30, lv1Steps, "Danger Level 1 should trigger at ~30 steps");

            var lv5 = EncounterRadarModel.ForDangerLevel(5, (min, max) => 50);
            int lv5Steps = 0;
            while (!lv5.AdvanceStep() && lv5Steps < 30) lv5Steps++;
            lv5Steps++;
            Assert.AreEqual(10, lv5Steps, "Danger Level 5 should trigger at ~10 steps");
        }

        [Test]
        public void FleeEscape_FindsSafeStepAwayFromSingleEnemyWithoutOverlap()
        {
            var player = new GridCoord(2, 2);
            var floor = BuildTestFloor(5, 5, player, CardinalDirection.North);
            var enemy = new WanderingEnemyState("enemy", "暴走宇宙猫", 0, new GridCoord(2, 3), CardinalDirection.South);
            var enemies = new List<WanderingEnemyState> { enemy };

            Assert.IsTrue(DungeonFloorModel.TryFindFleeEscapeCoord(floor, enemy.Coord, null, enemies, out GridCoord escapeCoord));
            Assert.AreEqual(new GridCoord(2, 1), escapeCoord);
            Assert.AreNotEqual(player, escapeCoord);
            Assert.AreNotEqual(enemy.Coord, escapeCoord);
            Assert.IsTrue(floor.TryMove(CardinalDirection.South, out _));
            Assert.AreEqual(escapeCoord, floor.PlayerCoord);
            Assert.AreNotEqual(enemy.Coord, floor.PlayerCoord);
        }

        [Test]
        public void FleeEscape_RejectsSingleTileCorridorBlockedByTwoEnemies()
        {
            var floor = BuildTestFloor(5, 5, new GridCoord(2, 2), CardinalDirection.North);
            for (int y = 0; y < 5; y++)
            {
                for (int x = 0; x < 5; x++)
                {
                    var cell = floor.GetCell(x, y);
                    // Vertical 1-tile corridor at x=2, y=1..3 so North (2,3) and South (2,1) enemies form a true pincer!
                    cell.Floor = (x == 2 && y >= 1 && y <= 3) ? DungeonFloorKind.WarmStone : DungeonFloorKind.Void;
                    floor.SetCell(x, y, cell);
                }
            }

            var frontEnemy = new WanderingEnemyState("front", "前夹击宇宙猫", 0, new GridCoord(2, 3), CardinalDirection.South);
            var rearEnemy = new WanderingEnemyState("rear", "后夹击宇宙猫", 1, new GridCoord(2, 1), CardinalDirection.North);
            var enemies = new List<WanderingEnemyState> { frontEnemy, rearEnemy };

            Assert.IsFalse(DungeonFloorModel.TryFindFleeEscapeCoord(floor, frontEnemy.Coord, null, enemies, out _));
        }

        [Test]
        public void PatrollingFoe_LoopsAlongWaypointsAndDetectsCollision()
        {
            var floor = BuildTestFloor(10, 10, new GridCoord(5, 8), CardinalDirection.North);
            var waypoints = new List<GridCoord>
            {
                new GridCoord(4, 8),
                new GridCoord(6, 8),
                new GridCoord(6, 9),
                new GridCoord(4, 9)
            };

            var foe = new DungeonFoeModel("巨型暴走宇宙猫", waypoints, new GridCoord(4, 8));
            Assert.AreEqual(new GridCoord(4, 8), foe.Coord);

            // Step 1: (4,8) -> (5,8), which collides directly with player at (5,8)!
            bool hit = foe.StepOneTurn(floor);
            Assert.AreEqual(new GridCoord(5, 8), foe.Coord);
            Assert.IsTrue(hit, "FOE stepping onto PlayerCoord must report contact");

            // Step 2..6: continues smoothly around rectangular loop (6,8)->(6,9)->(5,9)->(4,9)->(4,8)
            foe.StepOneTurn(floor); Assert.AreEqual(new GridCoord(6, 8), foe.Coord);
            foe.StepOneTurn(floor); Assert.AreEqual(new GridCoord(6, 9), foe.Coord);
            foe.StepOneTurn(floor); Assert.AreEqual(new GridCoord(5, 9), foe.Coord);
            foe.StepOneTurn(floor); Assert.AreEqual(new GridCoord(4, 9), foe.Coord);
            foe.StepOneTurn(floor); Assert.AreEqual(new GridCoord(4, 8), foe.Coord);
        }

        [Test]
        public void WanderingEnemy_SpawnsFarOutOfSightInCalmPatrol_EntersAlertCloseUp_AndRemovesOnVictory()
        {
            var floor = BuildTestFloor(16, 16, new GridCoord(3, 3), CardinalDirection.North);
            DungeonFovCalculator.RecomputeVisibility(floor, viewDistance: 5);
            var mgr = new DungeonWanderingEnemyManager((min, max) => min);

            var spawned = mgr.TrySpawnNearPlayer(floor, new GridCoord(15, 15));
            Assert.IsNotNull(spawned, "Radar peak must spawn a wandering enemy");
            Assert.AreNotEqual(floor.PlayerCoord, spawned.Coord, "Must never spawn directly on top of player's face");
            Assert.AreEqual(WanderingEnemyAlertState.Patrol, spawned.AlertState, "Newly spawned enemy must start in calm Patrol state (no instant aggro)");
            Assert.AreNotEqual(TileVisibilityState.VisibleInFacingFov, floor.GetVisibility(spawned.Coord), "Must spawn outside player's immediate FOV so monsters never pop in on screen");
            int distSpawn = System.Math.Abs(spawned.Coord.X - 3) + System.Math.Abs(spawned.Coord.Y - 3);
            Assert.GreaterOrEqual(distSpawn, 6, "Must spawn far away (>= 6 tiles)");

            // Place enemy nearby (2 tiles east) -> enters Alert and stalks closer toward player!
            spawned.Coord = new GridCoord(5, 3);
            mgr.StepAllOneTurn(floor, new GridCoord(15, 15));
            Assert.AreEqual(WanderingEnemyAlertState.Alert, spawned.AlertState, "Close unobstructed enemy must switch to Alert");
            int distAfter = System.Math.Abs(spawned.Coord.X - 3) + System.Math.Abs(spawned.Coord.Y - 3);
            Assert.Less(distAfter, 2, "Alert enemy must stalk closer toward player");

            // Victory cleanup removes enemy cleanly
            Assert.IsTrue(mgr.RemoveEnemy(spawned.Id));
            Assert.AreEqual(0, mgr.Enemies.Count);
        }

        [Test]
        public void WanderingEnemy_NearbySecondEnemyTriggersReinforcementPull_WhileIsolatedEnemyDoesNot()
        {
            var floor = BuildTestFloor(20, 20, new GridCoord(10, 10), CardinalDirection.North);
            var mgr = new DungeonWanderingEnemyManager((min, max) => min);
            var primary = mgr.TrySpawnNearPlayer(floor, null);
            var second = mgr.TrySpawnNearPlayer(floor, null);

            Assert.IsNotNull(primary);
            Assert.IsNotNull(second);
            Assert.AreNotEqual(primary.Id, second.Id);

            primary.Coord = new GridCoord(1, 1);
            second.Coord = new GridCoord(19, 19);
            Assert.AreEqual(0, mgr.GetNearbyReinforcements(floor.PlayerCoord, primary.Id).Count,
                "An isolated wandering enemy must not pull reinforcements");

            second.Coord = new GridCoord(12, 10);
            var reinforcements = mgr.GetNearbyReinforcements(floor.PlayerCoord, primary.Id, maxManhattanDist: 2);

            Assert.AreEqual(1, reinforcements.Count);
            Assert.AreSame(second, reinforcements[0]);
        }
    }
}
