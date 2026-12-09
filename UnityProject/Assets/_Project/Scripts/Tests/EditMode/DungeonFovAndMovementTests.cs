using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Chu2uDungeon.MapDrawing;
using Chu2uDungeon.Presentation;
using Chu2uDungeon.Dungeon;

namespace Chu2uDungeon.Tests.EditMode
{
    public class DungeonFovAndMovementTests
    {
        private static DungeonFloorModel BuildOpenRoom(int w, int h, GridCoord start, CardinalDirection facing)
        {
            var cells = new DungeonCellData[w * h];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].Floor = DungeonFloorKind.WarmStone;
            }
            return new DungeonFloorModel(w, h, cells, start, facing);
        }

        private const string Floor01Path = "Assets/_Project/Data/Floor01_SignalAtrium.asset";
        private const string Floor02Path = "Assets/_Project/Data/Floor02_ViridisBioWing.asset";

        [Test]
        public void Viridis_LabAndConservatoryAreConnectedBothWays()
        {
            var asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(Floor02Path);
            Assert.NotNull(asset);
            Assert.AreEqual(20, asset.Width);
            Assert.AreEqual(20, asset.Height);
            var model = asset.CreateRuntimeModel();
            var garden = model.PlayerCoord;
            var lab = new GridCoord(16, 17);

            Assert.AreEqual(DungeonFloorKind.GardenPath, model.GetCell(garden).Floor);
            Assert.AreEqual(DungeonFloorKind.LabEpoxy, model.GetCell(lab).Floor);
            Assert.IsNotEmpty(DungeonPathfinder.FindPath(model, garden, lab, requireExplored: false));
            Assert.IsNotEmpty(DungeonPathfinder.FindPath(model, lab, garden, requireExplored: false));
            Assert.AreEqual(DungeonEdgeKind.OneWayShortcut, model.GetSharedEdge(new GridCoord(12, 12), CardinalDirection.North));
            Assert.IsFalse(model.CanMove(new GridCoord(12, 13), CardinalDirection.South, out _));
        }

        [Test]
        public void Viridis_StartIsSafeAndReturnStairsAreAdjacent()
        {
            var asset = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(Floor02Path);
            Assert.NotNull(asset);
            var model = asset.CreateRuntimeModel();
            GridCoord start = model.PlayerCoord;
            Assert.AreEqual(CardinalDirection.North, model.PlayerFacing);
            Assert.IsTrue(model.GetCell(start).IsWalkable);
            Assert.AreEqual(DungeonPropKind.None, model.GetCell(start).Prop);
            Assert.IsTrue(model.CanMove(start, CardinalDirection.North, out _));
            Assert.IsTrue(asset.TryFindProp(DungeonPropKind.StairsUp, out GridCoord stairs));
            Assert.AreEqual(start.Step(CardinalDirection.West), stairs);
            foreach (var hostile in asset.FoePatrolWaypoints)
                Assert.Greater(Mathf.Abs(hostile.X - start.X) + Mathf.Abs(hostile.Y - start.Y), 5);
            foreach (var hostile in asset.InitialWanderingEnemyCoords)
                Assert.Greater(Mathf.Abs(hostile.X - start.X) + Mathf.Abs(hostile.Y - start.Y), 5);
        }

        [Test]
        public void FloorSwitch_KeepsExplorationAndMapAndPairsBothStairs()
        {
            var office = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(Floor01Path);
            var viridis = AssetDatabase.LoadAssetAtPath<DungeonFloorAsset>(Floor02Path);
            Assert.NotNull(office);
            Assert.NotNull(viridis);

            var root = new GameObject("TestFloorSwitch");
            var testMaterial = new Material(Shader.Find("Chu2u/PixelToonLit"));
            try
            {
                var presenter = root.AddComponent<DungeonScenePresenter>();
                presenter.ConfigureMaterials(office, testMaterial, testMaterial, testMaterial, testMaterial, testMaterial,
                    testMaterial, testMaterial, testMaterial, testMaterial, testMaterial, testMaterial);
                presenter.ConfigureFloors(office, viridis);
                var controller = root.AddComponent<DungeonPlayerController>();
                controller.Configure(presenter, null, null);
                controller.InitializeRuntime();

                var officeModel = controller.Model;
                var officeMap = controller.MapModel;
                var chosen = new GridCoord(3, 2);
                Assert.IsTrue(officeModel.TryPlacePlayer(chosen));
                officeModel.SetFacing(CardinalDirection.East);
                officeModel.SetVisibilityInternal(chosen.X, chosen.Y, TileVisibilityState.VisibleInFacingFov);
                officeMap.SetMemo(chosen, "卧室笔记");

                controller.SuppressForBattle = true;
                Assert.IsFalse(controller.ToggleNextFloor());
                controller.SuppressForBattle = false;
                controller.SuppressForPartyMenu = true;
                Assert.IsFalse(controller.ToggleNextFloor());
                controller.SuppressForPartyMenu = false;

                Assert.IsTrue(controller.SwitchFloor(1));
                var viridisMap = controller.MapModel;
                viridisMap.SetMemo(viridis.StartCoord, "温室笔记");
                Assert.AreEqual(viridis.StartCoord, controller.Model.PlayerCoord);
                Assert.AreNotSame(officeMap, viridisMap);
                Assert.IsTrue(controller.ToggleNextFloor());
                Assert.AreSame(officeModel, controller.Model);
                Assert.AreSame(officeMap, controller.MapModel);
                Assert.AreEqual(chosen, controller.Model.PlayerCoord);
                Assert.AreEqual(CardinalDirection.East, controller.Model.PlayerFacing);
                Assert.IsTrue(controller.Model.IsExplored(chosen.X, chosen.Y));
                Assert.AreEqual("卧室笔记", controller.MapModel.GetCell(chosen).Memo);

                Assert.IsTrue(office.TryFindProp(DungeonPropKind.StairsDown, out GridCoord downstairs));
                Assert.IsTrue(viridis.TryFindProp(DungeonPropKind.StairsUp, out GridCoord upstairs));
                Assert.IsTrue(officeModel.TryPlacePlayer(downstairs.Step(CardinalDirection.South)));
                officeModel.SetFacing(CardinalDirection.North);
                Assert.IsFalse(controller.Interact(), "Stairs require standing on their tile.");
                Assert.AreEqual(0, controller.ActiveFloorIndex);
                Assert.IsTrue(officeModel.TryPlacePlayer(downstairs));
                Assert.IsTrue(controller.Interact());
                Assert.AreEqual(1, controller.ActiveFloorIndex);
                Assert.AreEqual(upstairs, controller.Model.PlayerCoord);
                Assert.AreSame(viridisMap, controller.MapModel);
                Assert.AreEqual("温室笔记", controller.MapModel.GetCell(viridis.StartCoord).Memo);
                Assert.AreEqual(MapPinType.Stairs, controller.MapModel.GetCell(upstairs).Pin);
                Assert.IsTrue(controller.Interact());
                Assert.AreEqual(0, controller.ActiveFloorIndex);
                Assert.AreEqual(downstairs, controller.Model.PlayerCoord);
                Assert.AreEqual(MapPinType.Stairs, controller.MapModel.GetCell(downstairs).Pin);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(testMaterial);
            }
        }

        [Test]
        public void FacingCone_SeesWideLateralFlanksWithSoftEdgeWeights_ExcludesFarBehind()
        {
            var model = BuildOpenRoom(7, 7, new GridCoord(3, 3), CardinalDirection.North);
            DungeonFovCalculator.RecomputeVisibility(model, viewDistance: 4);

            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 3), "Origin always visible");
            Assert.AreEqual(1f, model.GetVisibilityWeight(3, 3), 0.001f);
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 4), "Straight ahead visible");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 6), "3 tiles ahead visible");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(2, 4), "Front-left diagonal visible");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(4, 4), "Front-right diagonal visible");

            // Minimum 4-way adjacent awareness (reveals chasing monsters behind/beside!)
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 2), "Immediate rear neighbor must be visible via minimum 4-way sense");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(2, 3), "Immediate left neighbor must be visible via minimum 4-way sense");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(4, 3), "Immediate right neighbor must be visible via minimum 4-way sense");

            // Wide lateral peripheral vision: 2 tiles left/right MUST be visible (with soft interpolated weight < 1.0) so strafing avoids blind monster collisions!
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(1, 3), "2 tiles left must be visible in wide lateral peripheral vision");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(5, 3), "2 tiles right must be visible in wide lateral peripheral vision");
            Assert.Greater(model.GetVisibilityWeight(1, 3), 0.30f);
            Assert.Less(model.GetVisibilityWeight(1, 3), 0.90f, "Peripheral flank tile should softly interpolate toward unseen memory");
            Assert.Greater(model.GetVisibilityWeight(3, 4), model.GetVisibilityWeight(1, 3), "Core forward vision must stay brighter than lateral peripheral edge");

            // Far behind must remain unexplored outside the wide forward-biased FOV
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(3, 1), "2 tiles behind must NOT be visible");
            Assert.AreEqual(0f, model.GetVisibilityWeight(3, 1), 0.001f);
        }

        [Test]
        public void MinimumAdjacentSense_WorksWhenBlindZeroRange_StillBlockedByThinWall()
        {
            var model = BuildOpenRoom(5, 5, new GridCoord(2, 2), CardinalDirection.North);
            var cell = model.GetCell(2, 2);
            cell.SouthEdge = DungeonEdgeKind.SolidWall;
            model.SetCell(2, 2, cell);

            // Simulates future Blindness debuff (viewDistance = 0): only origin + unobstructed 4 adjacent tiles visible!
            DungeonFovCalculator.RecomputeVisibility(model, viewDistance: 0);

            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(2, 2));
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(2, 3), "Adjacent North visible when blind");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(1, 2), "Adjacent West visible when blind");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 2), "Adjacent East visible when blind");
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(2, 1), "Thin South wall must still block adjacent minimum sense");
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(2, 4), "2 tiles ahead must stay unseen when blind");
        }

        [Test]
        public void TurningAway_ConvertsPreviouslySeenTilesToExploredOutOfSight()
        {
            var model = BuildOpenRoom(7, 7, new GridCoord(3, 3), CardinalDirection.North);
            DungeonFovCalculator.RecomputeVisibility(model);
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 5));

            model.RotateRight(); // East -> South (180 deg turn away from North) — does NOT consume a turn!
            model.RotateRight();
            Assert.AreEqual(0, model.TurnCount, "Q/E rotation must not consume turns");
            DungeonFovCalculator.RecomputeVisibility(model);

            Assert.AreEqual(TileVisibilityState.ExploredOutOfSight, model.GetVisibility(3, 5), "Far behind North tile becomes stripped grey");
            Assert.AreEqual(0f, model.GetVisibilityWeight(3, 5), 0.001f);
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 1), "South tile becomes visible");
        }

        [Test]
        public void ThinWallEdge_StrictlyBlocksSightAndMovement()
        {
            var model = BuildOpenRoom(7, 7, new GridCoord(3, 2), CardinalDirection.North);
            var cell = model.GetCell(3, 2);
            cell.NorthEdge = DungeonEdgeKind.SolidWall;
            model.SetCell(3, 2, cell);

            DungeonFovCalculator.RecomputeVisibility(model);
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(3, 3), "Thin north wall must block sight immediately behind it");
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(3, 4), "Thin north wall must block distant tile behind it");

            Assert.IsFalse(model.TryMove(CardinalDirection.North, out string reason));
            Assert.AreEqual("Wall", reason);
            Assert.AreEqual(0, model.TurnCount, "Blocked bump must not increment turn count");
        }

        [Test]
        public void SightThroughChasm_AllowsSeeingChestAcrossGapWithoutWalkingIntoChasm()
        {
            var model = BuildOpenRoom(5, 6, new GridCoord(2, 1), CardinalDirection.North);
            var chasm = model.GetCell(2, 2);
            chasm.Floor = DungeonFloorKind.SightThroughChasm;
            model.SetCell(2, 2, chasm);

            var farTile = model.GetCell(2, 3);
            farTile.Prop = DungeonPropKind.TreasureChest;
            model.SetCell(2, 3, farTile);

            DungeonFovCalculator.RecomputeVisibility(model);
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(2, 2), "Chasm itself is visible");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(2, 3), "Chest across chasm MUST be visible");

            Assert.IsFalse(model.TryMove(CardinalDirection.North, out string reason));
            Assert.AreEqual("Chasm", reason);
        }

        [Test]
        public void OneWayShortcut_BlocksBacksideUntilUnlockedFromEntrySide()
        {
            var model = BuildOpenRoom(5, 5, new GridCoord(2, 2), CardinalDirection.North);
            // Entry side is (2, 3) facing South -> (2, 2). So from (2, 2) facing North it is locked!
            var northCell = model.GetCell(2, 3);
            northCell.SouthEdge = DungeonEdgeKind.OneWayShortcut;
            model.SetCell(2, 3, northCell);

            Assert.IsFalse(model.TryMove(CardinalDirection.North, out string reason));
            Assert.AreEqual("LockedShortcutBackside", reason);

            // Walk around to (2, 3) via East -> North -> West
            Assert.IsTrue(model.TryMove(CardinalDirection.East, out _));
            Assert.IsTrue(model.TryMove(CardinalDirection.North, out _));
            Assert.IsTrue(model.TryMove(CardinalDirection.West, out _));
            Assert.AreEqual(new GridCoord(2, 3), model.PlayerCoord);

            // Step South through entry side unlocks shortcut!
            Assert.IsTrue(model.TryMove(CardinalDirection.South, out _));
            Assert.AreEqual(new GridCoord(2, 2), model.PlayerCoord);
            Assert.IsTrue(model.IsShortcutUnlocked(new GridCoord(2, 2), CardinalDirection.North));

            // Now bidirectional!
            Assert.IsTrue(model.TryMove(CardinalDirection.North, out _));
            Assert.AreEqual(new GridCoord(2, 3), model.PlayerCoord);
        }

        [Test]
        public void StrafeMovement_PreservesFacingDirection()
        {
            var model = BuildOpenRoom(5, 5, new GridCoord(2, 2), CardinalDirection.North);
            Assert.IsTrue(model.TryMove(CardinalDirection.East, out _));
            Assert.AreEqual(new GridCoord(3, 2), model.PlayerCoord);
            Assert.AreEqual(CardinalDirection.North, model.PlayerFacing, "Strafe/backstep movement must preserve facing direction");
            Assert.AreEqual(1, model.TurnCount);
        }

        [Test]
        public void SetFacing_SweepsDirectionalVisionWithoutConsumingTurn()
        {
            var model = BuildOpenRoom(7, 7, new GridCoord(3, 3), CardinalDirection.North);
            DungeonFovCalculator.RecomputeVisibility(model, viewDistance: 4);
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(6, 3), "Far East (3 tiles sideways) starts unexplored");
            float peripheralEastWeight = model.GetVisibilityWeight(5, 3);
            Assert.Less(peripheralEastWeight, 0.90f, "2 tiles sideways starts softly feathered");

            // Turning East consumes 0 turns, opens far East, brightens East core, and dims far North
            model.SetFacing(CardinalDirection.East);
            DungeonFovCalculator.RecomputeVisibility(model, viewDistance: 4);

            Assert.AreEqual(0, model.TurnCount, "First-tap turn must consume 0 turns");
            Assert.AreEqual(CardinalDirection.East, model.PlayerFacing);
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(6, 3), "Far East must open immediately on turn");
            Assert.Greater(model.GetVisibilityWeight(5, 3), peripheralEastWeight, "East tile must brighten into core vision");
            Assert.AreEqual(TileVisibilityState.ExploredOutOfSight, model.GetVisibility(3, 6), "Far North becomes stripped grey");
        }

        [Test]
        public void WaitOneTurn_AdvancesTurnCountWithoutMovingOrTurning()
        {
            var model = BuildOpenRoom(5, 5, new GridCoord(2, 2), CardinalDirection.North);
            model.WaitOneTurn();

            Assert.AreEqual(1, model.TurnCount, "Waiting in place must consume exactly 1 dungeon turn");
            Assert.AreEqual(new GridCoord(2, 2), model.PlayerCoord, "Wait must not change player position");
            Assert.AreEqual(CardinalDirection.North, model.PlayerFacing, "Wait must not change player facing");
        }

        [Test]
        public void ClickPathfinder_FindsShortestExploredPathAroundChasm_RejectsUnexploredTiles()
        {
            var model = BuildOpenRoom(5, 5, new GridCoord(1, 1), CardinalDirection.North);
            // Put an impassable chasm straight ahead at (1, 2)
            var chasm = model.GetCell(1, 2);
            chasm.Floor = DungeonFloorKind.SightThroughChasm;
            model.SetCell(1, 2, chasm);

            // Reveal area around (1,1) -> (2,1) -> (2,2) -> (2,3) -> (1,3), leaving (4,4) unexplored
            DungeonFovCalculator.RecomputeVisibility(model, viewDistance: 3);

            var path = DungeonPathfinder.FindPath(model, new GridCoord(1, 1), new GridCoord(1, 3), requireExplored: true);
            Assert.GreaterOrEqual(path.Count, 4, "Shortest detour around chasm (1,2) requires at least 4 steps");

            // Walking the returned path must land cleanly on (1, 3) without hitting the chasm
            for (int i = 0; i < path.Count; i++)
            {
                Assert.IsTrue(model.TryMove(path[i], out _));
            }
            Assert.AreEqual(new GridCoord(1, 3), model.PlayerCoord);

            // Unexplored distant tile must be rejected when requireExplored = true
            var blocked = DungeonPathfinder.FindPath(model, model.PlayerCoord, new GridCoord(4, 4), requireExplored: true);
            Assert.AreEqual(0, blocked.Count, "Click-to-move must not route through unexplored tiles");
        }
    }
}
