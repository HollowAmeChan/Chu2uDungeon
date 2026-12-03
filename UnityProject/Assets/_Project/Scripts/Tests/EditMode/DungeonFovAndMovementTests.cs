using NUnit.Framework;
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

        [Test]
        public void FacingCone_SeesForwardAndAdjacentMinimumSense_ExcludesFarBehindAndFarSide()
        {
            var model = BuildOpenRoom(7, 7, new GridCoord(3, 3), CardinalDirection.North);
            DungeonFovCalculator.RecomputeVisibility(model, viewDistance: 4);

            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 3), "Origin always visible");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 4), "Straight ahead visible");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 6), "3 tiles ahead visible");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(2, 4), "Front-left diagonal visible");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(4, 4), "Front-right diagonal visible");

            // Minimum 4-way adjacent awareness (reveals chasing monsters behind/beside!)
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(3, 2), "Immediate rear neighbor must be visible via minimum 4-way sense");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(2, 3), "Immediate left neighbor must be visible via minimum 4-way sense");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(4, 3), "Immediate right neighbor must be visible via minimum 4-way sense");

            // Far behind and far perpendicular sides must remain unexplored outside the cone
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(3, 1), "2 tiles behind must NOT be visible");
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(1, 3), "2 tiles left must NOT be visible until Q turn");
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(5, 3), "2 tiles right must NOT be visible until E turn");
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

            model.RotateRight(); // Now facing East — does NOT consume a turn!
            Assert.AreEqual(0, model.TurnCount, "Q/E rotation must not consume turns");
            DungeonFovCalculator.RecomputeVisibility(model);

            Assert.AreEqual(TileVisibilityState.ExploredOutOfSight, model.GetVisibility(3, 5), "North tile becomes stripped grey");
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(5, 3), "East tile becomes visible");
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
            Assert.AreEqual(TileVisibilityState.Unexplored, model.GetVisibility(5, 3), "East starts unexplored");

            // Scheme A first-tap D: faces East (0 turns) and immediately opens East vision while greying North
            model.SetFacing(CardinalDirection.East);
            DungeonFovCalculator.RecomputeVisibility(model, viewDistance: 4);

            Assert.AreEqual(0, model.TurnCount, "First-tap turn must consume 0 turns");
            Assert.AreEqual(CardinalDirection.East, model.PlayerFacing);
            Assert.AreEqual(TileVisibilityState.VisibleInFacingFov, model.GetVisibility(5, 3), "East must open immediately on first tap");
            Assert.AreEqual(TileVisibilityState.ExploredOutOfSight, model.GetVisibility(3, 5), "Previously seen North becomes stripped grey");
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
