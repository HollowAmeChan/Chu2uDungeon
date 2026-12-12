using NUnit.Framework;
using UnityEngine;
using Chu2uDungeon.Rendering;
using Chu2uDungeon.Presentation;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.PixelWorld;

namespace Chu2uDungeon.Tests.EditMode
{
    public class PixelWorldTests
    {
        [Test]
        public void DungeonOrbitSnapsToQuarterTurnsAndWrapsInBothDirections()
        {
            var go = new GameObject("orbit", typeof(Camera));
            try
            {
                var view = go.AddComponent<FixedOriginPixelCamera>();
                for (int step = 0; step < 4; step++)
                {
                    view.SnapCameraNow(true);
                    Assert.AreEqual(step, view.QuarterTurnIndex);
                    Assert.That(Mathf.DeltaAngle(view.ExploreYawDegrees, 14 + 90 * step), Is.EqualTo(0).Within(.001f));
                    Assert.AreEqual(step, view.ScreenQuarterTurns);
                    view.SetOrbitDragPreview(16);
                    Assert.AreEqual(step, view.QuarterTurnIndex);
                    view.RotateQuarterTurn(1);
                }
                Assert.AreEqual(0, view.QuarterTurnIndex);
                view.RotateQuarterTurn(-1);
                Assert.AreEqual(3, view.QuarterTurnIndex);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(.75f)] [TestCase(1f)] [TestCase(1.5f)] [TestCase(1.65f)]
        public void WorldLockedZoomKeepsGuardsAndPickingAligned(float zoom)
        {
            var viewport = new PixelViewport(596, 16f / 9f, zoom);
            Assert.AreEqual(new Vector2Int(1417, 799), viewport.Buffer);
            Assert.AreEqual(1f / 53f, 2f * viewport.HalfHeight / viewport.Buffer.y);
            Assert.AreEqual(596f / zoom, viewport.Visible.y);
            Assert.That(viewport.Origin.x, Is.GreaterThanOrEqualTo(2f));
            Assert.That(viewport.Origin.y, Is.GreaterThanOrEqualTo(2f));
            Assert.That(viewport.Origin.x + viewport.Visible.x, Is.LessThanOrEqualTo(viewport.Buffer.x - 2f));
            Assert.That(viewport.Origin.y + viewport.Visible.y, Is.LessThanOrEqualTo(viewport.Buffer.y - 2f));

            var delta = new Vector2(-.4f, .3f);
            foreach (var uv in new[] { Vector2.zero, new Vector2(.31f, .76f), Vector2.one })
            {
                var normalized = viewport.BufferUV(uv, delta);
                var source = Vector2.Scale(normalized, viewport.Buffer);
                var expected = (Vector2)viewport.Buffer * .5f + delta
                    + Vector2.Scale(uv - Vector2.one * .5f, new Vector2(596f * 16f / 9f, 596f) / zoom);
                Assert.Less((source - expected).magnitude, .0002f);
            }
        }

        [Test]
        public void ExploringAndEnteringBattleReuseTextureAndProjection()
        {
            var go = new GameObject("world camera", typeof(Camera));
            try
            {
                var view = go.AddComponent<FixedOriginPixelCamera>();
                var camera = view.WorldCamera;
                var texture = camera.targetTexture;
                Assert.IsNotNull(texture);
                var position = camera.transform.position;
                foreach (float zoom in new[] { .75f, 1f, 1.5f, 1.65f })
                {
                    view.SetExploreZoom(zoom);
                    view.SnapCameraNow(true);
                    Assert.AreEqual(Mathf.RoundToInt(596 / zoom), view.VisibleSize.y);
                    Assert.AreSame(texture, camera.targetTexture);
                    Assert.AreEqual(position, camera.transform.position);
                    Assert.AreEqual(1f / 53f, view.WorldUnitsPerPixel);
                    Assert.AreEqual(view.WorldUnitsPerPixel, 2f * camera.orthographicSize / texture.height);
                }
                view.SetBattleView(true, Vector3.zero, instant: true);
                Assert.AreSame(texture, camera.targetTexture);
                Assert.AreEqual(view.WorldUnitsPerPixel, 2f * camera.orthographicSize / texture.height);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void BounceHoldsPoseForOneTwelfthSecondAndPreservesAuthoredScale()
        {
            var go = new GameObject("FOE");
            try
            {
                go.transform.localScale = Vector3.one * 2.15f;
                var motion = go.AddComponent<ProceduralBounceMotion>();
                motion.Configure(go.transform, 6f, .08f, .1f, 4, 0);
                motion.Sample(.21f);
                Vector3 heldPosition = go.transform.localPosition;
                Vector3 heldScale = go.transform.localScale;
                Assert.That(heldScale.y, Is.EqualTo(2.15f * 1.07f).Within(.00001f));
                motion.Sample(.24f);
                Assert.AreEqual(heldPosition, go.transform.localPosition);
                Assert.AreEqual(heldScale, go.transform.localScale);
                motion.Sample(.26f);
                Assert.AreNotEqual(heldPosition, go.transform.localPosition);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void RegistryResolvesOnlyTheRequestedEnabledWorldCamera()
        {
            var lab = new GameObject("lab", typeof(Camera));
            var dungeon = new GameObject("dungeon", typeof(Camera));
            try
            {
                var director = lab.AddComponent<PixelCameraDirector>();
                PixelCameraRegistry.Register(lab.GetComponent<Camera>(), director);
                var view = dungeon.AddComponent<FixedOriginPixelCamera>();
                Assert.IsTrue(PixelCameraRegistry.TryGet(lab.GetComponent<Camera>(), out var first));
                Assert.AreSame(director, first);
                Assert.IsTrue(PixelCameraRegistry.TryGet(dungeon.GetComponent<Camera>(), out var second));
                Assert.AreSame(view, second);
                view.enabled = false;
                Assert.IsFalse(PixelCameraRegistry.TryGet(dungeon.GetComponent<Camera>(), out _));
                Assert.IsTrue(PixelCameraRegistry.TryGet(lab.GetComponent<Camera>(), out _));
            }
            finally
            {
                PixelCameraRegistry.Unregister(lab.GetComponent<Camera>(), lab.GetComponent<PixelCameraDirector>());
                Object.DestroyImmediate(dungeon);
                Object.DestroyImmediate(lab);
            }
        }

        [TestCase(270)] [TestCase(360)] [TestCase(480)]
        public void OverscanPreservesWorldUnitsPerPixel(int h)
        {
            Assert.That(PixelGrid.Units(PixelGrid.ExpandedHeight(4.8f,h),h+4),Is.EqualTo(PixelGrid.Units(4.8f,h)).Within(.000001f));
        }
        [Test]
        public void ObliqueResidualIsBoundedAndSnappedPointStaysOnGrid()
        {
            var axes=Quaternion.Euler(34,14,0);
            for(int i=-85;i<=85;i++)
            {
                var p=new Vector3(i*.17f,2,-i*.213f);
                var e=PixelGrid.Residual(p,axes,.03f);
                Assert.LessOrEqual(Mathf.Max(Mathf.Abs(e.x),Mathf.Abs(e.y)),.015001f);
                Assert.Less(PixelGrid.Residual(p-axes*(Vector3)e,axes,.03f).magnitude,.00001f);
            }
        }
        [Test]
        public void HoldRetainsContinuousFxTime()
        {
            var clock=new ActorAnimationClock { fps=12 };
            clock.Tick(.132f);
            Assert.AreEqual(1/12f,clock.SampledTime);
            Assert.AreEqual(.132f,clock.ContinuousTime);
            clock.fps=0;
            Assert.AreEqual(.132f,clock.SampledTime);
        }
        [Test]
        public void InheritingChildFollowsParentGridAndRestoresInReverseRegistrationOrder()
        {
            var camera = new GameObject("camera", typeof(Camera));
            camera.SetActive(false);
            var root = new GameObject("logical actor");
            try
            {
                var manager = camera.AddComponent<PixelTransformManager>();
                var parent = root.AddComponent<PixelPolicyNode>();
                parent.positionMode = PixelPositionMode.SnapToCameraGrid;
                var child = new GameObject("accessory").AddComponent<PixelPolicyNode>();
                child.transform.SetParent(root.transform,false);
                child.positionMode = PixelPositionMode.InheritParentGrid;
                root.transform.position = new Vector3(.13f,.37f,2);
                child.transform.localPosition = new Vector3(.04f,.22f,0);
                var before = root.transform.position;
                var local = child.transform.localPosition;
                manager.nodes = new[]{child,parent};
                manager.ApplyPolicies(Vector3.zero,Quaternion.identity,.1f);
                Assert.That((child.transform.position - new Vector3(.14f,.62f,2)).magnitude, Is.LessThan(.00001f));
                manager.Restore();
                Assert.AreEqual(before,root.transform.position);
                Assert.AreEqual(local,child.transform.localPosition);
            }
            finally { Object.DestroyImmediate(camera); Object.DestroyImmediate(root); }
        }

        [TestCase(PixelRotationMode.Quantized8Dir,45f)]
        [TestCase(PixelRotationMode.Quantized16Dir,22.5f)]
        public void PolicyQuantizesAndRestoresLocalPose(PixelRotationMode mode,float expected)
        {
            var parent=new GameObject("gameplay");
            try
            {
                var child=new GameObject("visual").transform;
                child.SetParent(parent.transform,false);
                parent.transform.position=Vector3.one;
                child.localPosition=new Vector3(.123f,.345f,.567f);
                child.localRotation=Quaternion.Euler(0,30,0);
                child.localScale=new Vector3(.96f,1.052f,.96f);
                var p=child.gameObject.AddComponent<PixelPolicyNode>();
                p.rotationMode=mode; p.scaleMode=PixelScaleMode.DiscreteLevels; p.positionMode=PixelPositionMode.SnapToCameraGrid;
                var pos=child.localPosition; var rot=child.localRotation; var scale=child.localScale;
                var original=new PixelTransformManager.PoseScale(child);
                p.Apply(Vector3.zero,Quaternion.identity,.1f);
                Assert.That(child.eulerAngles.y,Is.EqualTo(expected).Within(.001f));
                Assert.AreEqual(new Vector3(.95f,1.06f,.95f),child.localScale);
                original.Restore(child);
                Assert.AreEqual(pos,child.localPosition);
                Assert.Less(Quaternion.Angle(rot,child.localRotation),.001f);
                Assert.AreEqual(scale,child.localScale);
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void TotalOffsetRmbDrag_UsesLowSensitivityAndSnapsToNearestQuarterOnRelease()
        {
            // On 1280px screen, 24% width = 307.2px per 90 degrees -> small 60px twitch turns < 20 deg and springs back to 0!
            float smallDrag = FixedOriginPixelCamera.ComputeTotalDragOrbitDegrees(0f, 60f, 1280f);
            Assert.Less(Mathf.Abs(smallDrag), 20f);

            float quarterDrag = FixedOriginPixelCamera.ComputeTotalDragOrbitDegrees(0f, 307.2f, 1280f);
            Assert.That(quarterDrag, Is.EqualTo(90f).Within(0.05f));

            var go = new GameObject("rmbDrag", typeof(Camera));
            try
            {
                var cam = go.AddComponent<FixedOriginPixelCamera>();
                cam.SnapCameraNow(true);
                cam.BeginOrbitDrag();
                cam.UpdateOrbitDragTarget(18f);
                cam.SnapCameraNow(true);
                Assert.AreEqual(0, cam.EndOrbitDragAndSnapToNearestQuarter());

                cam.BeginOrbitDrag();
                cam.UpdateOrbitDragTarget(62f);
                cam.SnapCameraNow(true);
                Assert.AreEqual(1, cam.EndOrbitDragAndSnapToNearestQuarter());
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void BattleArenaExpansion_NarrowHallway_FillsOnlyVoidAndEnclosesAllNonCorridorPerimeterEdges()
        {
            const int w = 12, h = 12;
            var cells = new DungeonCellData[w * h];
            // Build a 1-tile-wide vertical hallway along x=5, y=1..10
            for (int y = 1; y <= 10; y++)
            {
                cells[y * w + 5].Floor = DungeonFloorKind.WarmStone;
            }
            var floor = new DungeonFloorModel(w, h, cells, new GridCoord(5, 5), CardinalDirection.North);

            var plan = BattleArenaExpansionSolver.Solve(floor, new GridCoord(5, 5), CardinalDirection.North);
            Assert.AreEqual(16, plan.ArenaCells.Count); // 4x4 compact footprint
            // 4 existing hallway tiles reused -> exactly 12 void cells need rising fill floors!
            Assert.AreEqual(12, plan.FillFloorCells.Count);

            // Both open hallway ends ((5,7) North -> (5,8) and (5,4) South -> (5,3)) stay open;
            // every other perimeter edge (16 perimeter edges - 2 open corridor portals = 14) MUST be enclosed!
            Assert.AreEqual(14, plan.AllEnclosedPerimeterEdges.Count);
            // Original hallway East/West walls inside A must be hidden so the arena widens seamlessly!
            Assert.IsTrue(plan.HiddenOriginalWalls.Contains(new DungeonWallKey(new GridCoord(5, 5), CardinalDirection.East)));
            Assert.IsTrue(plan.HiddenOriginalWalls.Contains(new DungeonWallKey(new GridCoord(5, 5), CardinalDirection.West)));
        }

        [Test]
        public void BattleArenaExpansion_MapEdgeAndOOB_EnclosesEveryBoundaryWithZeroGaps()
        {
            const int w = 6, h = 6;
            var cells = new DungeonCellData[w * h];
            cells[0].Floor = DungeonFloorKind.WarmStone;
            cells[1].Floor = DungeonFloorKind.WarmStone;
            var floor = new DungeonFloorModel(w, h, cells, new GridCoord(0, 0), CardinalDirection.South);

            // Facing South right at map bottom-left corner pushes arena cells out-of-bounds cleanly!
            var plan = BattleArenaExpansionSolver.Solve(floor, new GridCoord(0, 0), CardinalDirection.South);
            Assert.AreEqual(16, plan.ArenaCells.Count);
            Assert.AreEqual(14, plan.FillFloorCells.Count);
            // Perimeter of 4x4 rectangle = 2*(4+4) = 16 edges; zero open neighbors outside A -> ALL 16 edges enclosed!
            Assert.AreEqual(16, plan.AllEnclosedPerimeterEdges.Count);
            Assert.Greater(plan.PushedPerimeterWalls.Count, 0);
        }

        [Test]
        public void BattleArenaExpansion_OpenRoom_ReusesWalkableFloorWithZeroUnnecessaryFills()
        {
            const int w = 12, h = 12;
            var cells = new DungeonCellData[w * h];
            for (int y = 1; y <= 10; y++)
                for (int x = 1; x <= 10; x++)
                    cells[y * w + x].Floor = DungeonFloorKind.WarmStone;
            var floor = new DungeonFloorModel(w, h, cells, new GridCoord(5, 4), CardinalDirection.North);

            var plan = BattleArenaExpansionSolver.Solve(floor, new GridCoord(5, 4), CardinalDirection.North);
            Assert.AreEqual(16, plan.ArenaCells.Count);
            Assert.AreEqual(0, plan.FillFloorCells.Count);
            Assert.AreEqual(0, plan.PushedPerimeterWalls.Count);
            Assert.AreEqual(0, plan.AllEnclosedPerimeterEdges.Count);
        }

        [Test]
        public void BattleArenaExpansion_Bedroom4Deep_FitsWithoutBreakingNorthBedroomWall()
        {
            const int w = 10, h = 10;
            var cells = new DungeonCellData[w * h];
            // 0F Bedroom (x=2..6, y=1..4) with north wall + doorway at (4,4) North, corridor above (y=5)
            for (int y = 1; y <= 5; y++)
                for (int x = 2; x <= 6; x++)
                    cells[y * w + x].Floor = DungeonFloorKind.WarmStone;
            for (int x = 2; x <= 6; x++)
            {
                cells[4 * w + x].NorthEdge = x == 4 ? DungeonEdgeKind.Door : DungeonEdgeKind.SolidWall;
                cells[5 * w + x].SouthEdge = x == 4 ? DungeonEdgeKind.Door : DungeonEdgeKind.SolidWall;
            }
            var floor = new DungeonFloorModel(w, h, cells, new GridCoord(4, 2), CardinalDirection.North);

            var plan = BattleArenaExpansionSolver.Solve(floor, new GridCoord(4, 2), CardinalDirection.North);
            Assert.AreEqual(16, plan.ArenaCells.Count);
            Assert.AreEqual(0, plan.FillFloorCells.Count);
            Assert.AreEqual(0, plan.PushedPerimeterWalls.Count);
            Assert.IsFalse(plan.HiddenOriginalWalls.Contains(new DungeonWallKey(new GridCoord(2, 4), CardinalDirection.North)));
            Assert.IsFalse(plan.HiddenOriginalWalls.Contains(new DungeonWallKey(new GridCoord(3, 4), CardinalDirection.North)));
            Assert.IsFalse(plan.HiddenOriginalWalls.Contains(new DungeonWallKey(new GridCoord(5, 4), CardinalDirection.North)));
        }

        [Test]
        public void Unified12FpsAnimationClock_SynchronizesFrameBeatsAcrossIndependentActors()
        {
            var clockA = new ActorAnimationClock();
            var clockB = new ActorAnimationClock();

            // Two independent clocks advancing on the same Time.time MUST step on identical 12 FPS boundaries!
            Assert.Greater(clockA.Advance(0.09f), 0f);
            Assert.Greater(clockB.Advance(0.09f), 0f);
            Assert.AreEqual(clockA.FrameIndex, clockB.FrameIndex);
            Assert.AreEqual(clockA.SampledTime, clockB.SampledTime, 0.0001f);

            // Within the same 1/12s window (0.09s -> 0.14s both in frame 1), neither clock fires an art step!
            Assert.AreEqual(0f, clockA.Advance(0.14f), 0.0001f);
            Assert.AreEqual(0f, clockB.Advance(0.14f), 0.0001f);

            // Crossing 2/12s (0.1667s -> 0.17s) fires both clocks in strict lockstep!
            Assert.Greater(clockA.Advance(0.17f), 0f);
            Assert.Greater(clockB.Advance(0.17f), 0f);
            Assert.AreEqual(2, clockA.FrameIndex);
            Assert.AreEqual(clockA.FrameIndex, clockB.FrameIndex);
        }

        [Test]
        public void ChibiArticulatedRig_StepsJointsAndExpressionsInUnified12FpsLockstep()
        {
            var root = new GameObject("KomatsuTest");
            try
            {
                var torso = new GameObject("Torso").transform; torso.SetParent(root.transform, false);
                var head  = new GameObject("Head").transform;  head.SetParent(torso, false);
                var armL  = new GameObject("ArmL").transform;  armL.SetParent(torso, false);
                var armR  = new GameObject("ArmR").transform;  armR.SetParent(torso, false);
                var legL  = new GameObject("LegL").transform;  legL.SetParent(root.transform, false);
                var legR  = new GameObject("LegR").transform;  legR.SetParent(root.transform, false);

                var rig = root.AddComponent<ChibiArticulatedRig>();
                rig.Configure(torso, head, armL, armR, legL, legR, null, 0f);
                rig.SetPose(ChibiRigPose.Walk);

                // Sample within the same 1/12s beat (0.20s and 0.24s both in frame 2): joints MUST stay frozen!
                rig.SampleAtTime(0.20f);
                Quaternion heldArmL = armL.localRotation;
                Quaternion heldLegL = legL.localRotation;
                rig.SampleAtTime(0.24f);
                Assert.AreEqual(heldArmL, armL.localRotation);
                Assert.AreEqual(heldLegL, legL.localRotation);

                // Crossing into frame 3 (0.26s) steps the articulated walk limbs!
                rig.SampleAtTime(0.26f);
                Assert.AreNotEqual(heldLegL, legL.localRotation);

                // Cycling expressions advances cleanly across all 8 slots!
                Assert.AreEqual(ChibiExpression.Blink, rig.CycleExpression());
                Assert.AreEqual(ChibiExpression.Happy, rig.CycleExpression());
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PixelSpringBone_RootImpulseSwingsAndDampsSmoothlyBackToRestPose()
        {
            var root = new GameObject("SpringRoot");
            try
            {
                var bone = new GameObject("TwinTailL").transform;
                bone.SetParent(root.transform, false);
                bone.localPosition = new Vector3(0f, 0.70f, 0f);
                var sb = bone.gameObject.AddComponent<PixelSpringBone>();
                sb.ConfigureSingleBone(bone, new Vector3(0f, -0.50f, 0f), springStiffness: 0.50f, dampingRatio: 0.35f,
                    gravity: 0f, maxConeDeg: 35f, breezeAmplitude: 0f);
                sb.QuantizeTo12Fps = false;

                // Prime at rest
                sb.StepSimulation(1f / 60f, 0.016f);
                Assert.Less(sb.GetCurrentSwingAngleDeg(), 0.25f);

                // Sudden sideways root impulse (within teleport threshold) induces real swing!
                root.transform.position = new Vector3(0.28f, 0f, 0f);
                sb.StepSimulation(1f / 60f, 0.032f);
                float peakSwing = sb.GetCurrentSwingAngleDeg();
                Assert.Greater(peakSwing, 10f);

                // Hold root still for 3 seconds: damped spring must converge cleanly back near rest pose!
                float t = 0.032f;
                for (int i = 0; i < 180; i++)
                {
                    t += 1f / 60f;
                    sb.StepSimulation(1f / 60f, t);
                }
                Assert.Less(sb.GetCurrentSwingAngleDeg(), 0.5f);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PixelSpringBone_ConeClampStrictlyEnforcesMaxAngle()
        {
            var root = new GameObject("ConeRoot");
            try
            {
                var bone = new GameObject("Ribbon").transform;
                bone.SetParent(root.transform, false);
                bone.localPosition = new Vector3(0f, 0.70f, 0f);
                var sb = bone.gameObject.AddComponent<PixelSpringBone>();
                sb.ConfigureSingleBone(bone, new Vector3(0f, -0.45f, 0f), springStiffness: 0.30f, dampingRatio: 0.20f,
                    gravity: 0f, maxConeDeg: 20f, breezeAmplitude: 0f);
                sb.QuantizeTo12Fps = false;

                sb.StepSimulation(1f / 60f, 0.016f);
                float t = 0.016f;
                for (int i = 0; i < 30; i++)
                {
                    // Rapid violent oscillation back and forth below teleport guard
                    root.transform.position = new Vector3((i % 2 == 0 ? 0.40f : -0.40f), 0f, 0f);
                    t += 1f / 60f;
                    sb.StepSimulation(1f / 60f, t);
                    Assert.LessOrEqual(sb.GetCurrentSwingAngleDeg(), 20.05f);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PixelSpringBone_TeleportGuardPreventsExplosionOnLargeWarp()
        {
            var root = new GameObject("WarpRoot");
            try
            {
                var bone = new GameObject("Tail").transform;
                bone.SetParent(root.transform, false);
                bone.localPosition = new Vector3(0f, 0.70f, 0f);
                var sb = bone.gameObject.AddComponent<PixelSpringBone>();
                sb.ConfigureSingleBone(bone, new Vector3(0f, -0.45f, -0.25f), springStiffness: 0.55f, dampingRatio: 0.35f,
                    gravity: 0f, maxConeDeg: 35f, breezeAmplitude: 0f);
                sb.QuantizeTo12Fps = false;

                sb.StepSimulation(1f / 60f, 0.016f);
                // Instant floor/battle warp 50 meters away must shift particles cleanly without velocity blowup!
                root.transform.position = new Vector3(50f, 0f, -35f);
                sb.StepSimulation(1f / 60f, 0.032f);
                Assert.Less(sb.GetCurrentSwingAngleDeg(), 0.5f);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PixelSpringBone_MultiBoneChainPropagatesSwayFromRootKeyframes()
        {
            var root = new GameObject("TentacleRoot");
            try
            {
                var b0 = new GameObject("Seg0").transform; b0.SetParent(root.transform, false);
                var b1 = new GameObject("Seg1").transform; b1.SetParent(b0, false); b1.localPosition = new Vector3(0f, -0.25f, 0f);
                var b2 = new GameObject("Seg2").transform; b2.SetParent(b1, false); b2.localPosition = new Vector3(0f, -0.25f, 0f);

                var sb = root.AddComponent<PixelSpringBone>();
                sb.ConfigureChain(new[] { b0, b1, b2 }, new Vector3(0f, -0.25f, 0f),
                    springStiffness: 0.45f, dampingRatio: 0.32f, gravity: 0f, maxConeDeg: 40f,
                    tipScale: 0.55f, excludeRoot: true);
                sb.QuantizeTo12Fps = false;

                sb.StepSimulation(1f / 60f, 0.016f);

                // Animator keys ONLY root bone b0 -> b0 stays exact while downstream b1 & b2 trail dynamically!
                Quaternion keyedRoot = Quaternion.Euler(0f, 0f, 32f);
                b0.localRotation = keyedRoot;
                sb.StepSimulation(1f / 60f, 0.032f);

                Assert.Less(Quaternion.Angle(b0.localRotation, keyedRoot), 0.01f);
                Assert.Greater(sb.GetCurrentSwingAngleDeg(1), 2f);
                Assert.Greater(sb.GetCurrentSwingAngleDeg(2), 2f);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PixelSpringBone_12FpsLockstepHoldsBetweenBeatsAndUpdatesOnNextTick()
        {
            var root = new GameObject("ClockSpringRoot");
            try
            {
                var bone = new GameObject("TwinTailR").transform;
                bone.SetParent(root.transform, false);
                bone.localPosition = new Vector3(0f, 0.70f, 0f);
                var sb = bone.gameObject.AddComponent<PixelSpringBone>();
                sb.ConfigureSingleBone(bone, new Vector3(0.20f, -0.45f, 0f), springStiffness: 0.48f, dampingRatio: 0.30f,
                    gravity: 0f, maxConeDeg: 32f, breezeAmplitude: 0f);
                sb.SetClockFps(12);

                // Commit initial pose inside frame 2 (0.20s)
                sb.StepSimulation(1f / 60f, 0.20f);
                // Move root strongly inside the SAME 1/12s window (0.20s -> 0.24s, still frame 2): visual bone MUST stay frozen!
                Quaternion held = bone.localRotation;
                root.transform.position = new Vector3(0.25f, 0f, 0f);
                sb.StepSimulation(1f / 60f, 0.22f);
                Assert.AreEqual(held, bone.localRotation);
                sb.StepSimulation(1f / 60f, 0.24f);
                Assert.AreEqual(held, bone.localRotation);

                // Crossing into frame 3 (0.26s) commits the swung pose in crisp 12 FPS lockstep!
                sb.StepSimulation(1f / 60f, 0.26f);
                Assert.Greater(Quaternion.Angle(held, bone.localRotation), 3f);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PixelSpringBone_FloorCollisionPreventsPenetrationWhenProneAndFollowsRootY()
        {
            var root = new GameObject("ProneRoot");
            try
            {
                var headPivot = new GameObject("HeadPivot").transform;
                headPivot.SetParent(root.transform, false);
                headPivot.localPosition = new Vector3(0f, 0.24f, 0f);
                headPivot.localRotation = Quaternion.Euler(-82f, 0f, 35f);

                var twinTail = new GameObject("TwinTailL").transform;
                twinTail.SetParent(headPivot, false);
                twinTail.localPosition = new Vector3(-0.22f, 0.02f, -0.05f);

                var sb = twinTail.gameObject.AddComponent<PixelSpringBone>();
                Vector3 tipOffset = new Vector3(-0.18f, -0.48f, -0.10f);
                float expectedLen = tipOffset.magnitude;
                const float floorOffset = 0.02f;
                const float tipRad = 0.045f;
                sb.ConfigureSingleBone(twinTail, tipOffset, springStiffness: 0.40f, dampingRatio: 0.27f,
                    gravity: 9.8f, maxConeDeg: 32f, colliders: null, colliderTipRadius: tipRad,
                    breezeAmplitude: 0f, breezePhase: 0f, floorCollision: true, floorRef: root.transform, floorOffsetY: floorOffset);
                sb.QuantizeTo12Fps = false;

                float t = 0f;
                for (int i = 0; i < 60; i++)
                {
                    t += 1f / 60f;
                    sb.StepSimulation(1f / 60f, t);
                }

                Vector3 tipWS = sb.GetSimulatedTipWorldPos();
                Assert.GreaterOrEqual(tipWS.y, floorOffset + tipRad - 0.001f);
                Assert.That(Vector3.Distance(twinTail.position, tipWS), Is.EqualTo(expectedLen).Within(0.002f));

                // Elevate root to an upper floor (Y = 3.0m) -> floor plane moves to 3.02m cleanly!
                root.transform.position = new Vector3(0f, 3.0f, 0f);
                t += 1f / 60f;
                sb.StepSimulation(1f / 60f, t);
                for (int i = 0; i < 30; i++)
                {
                    t += 1f / 60f;
                    sb.StepSimulation(1f / 60f, t);
                }
                Assert.GreaterOrEqual(sb.GetSimulatedTipWorldPos().y, 3.0f + floorOffset + tipRad - 0.001f);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ChibiAnimLibrary_ResolvesAll20UniversalClips_AndExecutesOneShotHoldAndOverrides()
        {
            var lib = ChibiAnimLibrary.RuntimeFallback;
            Assert.IsNotNull(lib);
            for (int i = 0; i < 20; i++)
            {
                var clip = lib.GetClip((ChibiAnimId)i);
                Assert.IsNotNull(clip, $"Missing universal clip {(ChibiAnimId)i}");
                Assert.GreaterOrEqual(clip.FrameCount, 2, $"Clip {(ChibiAnimId)i} needs at least 2 keyframes");
            }

            var root = new GameObject("TheaterRigTest");
            var overrideSet = ScriptableObject.CreateInstance<ChibiAnimOverrideSet>();
            try
            {
                overrideSet.characterId = "Sumire";
                overrideSet.expressionOverrides = new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 16 }
                };

                var visuals = new GameObject("Visuals").transform; visuals.SetParent(root.transform, false);
                var rigRoot = new GameObject("RigRoot").transform; rigRoot.SetParent(visuals, false);
                var torso = new GameObject("Torso").transform; torso.SetParent(rigRoot, false);
                var head  = new GameObject("Head").transform;  head.SetParent(torso, false);
                var armL  = new GameObject("ArmL").transform;  armL.SetParent(torso, false);
                var armR  = new GameObject("ArmR").transform;  armR.SetParent(torso, false);
                var legL  = new GameObject("LegL").transform;  legL.SetParent(rigRoot, false);
                var legR  = new GameObject("LegR").transform;  legR.SetParent(rigRoot, false);
                var handRProp = new GameObject("PropR"); handRProp.transform.SetParent(armR, false);
                var handLProp = new GameObject("PropL"); handLProp.transform.SetParent(armL, false);
                var itemProp  = new GameObject("PropItem"); itemProp.transform.SetParent(torso, false);

                var rig = root.AddComponent<ChibiArticulatedRig>();
                rig.Configure(torso, head, armL, armR, legL, legR, null, 0f);
                rig.ConfigureSocketsAndTheater("Sumire", rigRoot, lib, overrideSet,
                    armR, armL, torso, head, handRProp, handLProp, itemProp, null, null, null);

                int slashEvents = 0;
                rig.OnAnimEvent += (id, evt) => { if (evt == "Slash") slashEvents++; };

                // 1. OneShot AttackMelee activates weapon prop, moves RigRoot forward with integer texel Y, fires Slash event, and returns to BattleIdle!
                rig.PlayAnim(ChibiAnimId.AttackMelee, loopOverride: false);
                Assert.IsTrue(handRProp.activeSelf);
                float lungeMaxZ = 0f;
                const float Texel = 1f / PixelGrid.WorldPixelsPerMeter;
                for (int beat = 1; beat <= 14; beat++)
                {
                    rig.SampleAtTime(beat * (1f / 12f) + 0.005f);
                    lungeMaxZ = Mathf.Max(lungeMaxZ, rigRoot.localPosition.z);
                    float yRem = Mathf.Abs(rigRoot.localPosition.y / Texel - Mathf.Round(rigRoot.localPosition.y / Texel));
                    Assert.Less(yRem, 0.001f, "Vertical rootOffsetLocal MUST step in exact integer texels!");
                }
                Assert.Greater(lungeMaxZ, 0.25f);
                Assert.GreaterOrEqual(slashEvents, 1);
                Assert.AreEqual((int)ChibiAnimId.BattleIdle, rig.ActiveAnimId);

                // 2. Defeat (HoldLastFrame) collapses flat and holds DefeatKO (12) on last frame
                rig.PlayAnim(ChibiAnimId.Defeat, loopOverride: false);
                for (int beat = 1; beat <= 15; beat++)
                    rig.SampleAtTime(2f + beat * (1f / 12f) + 0.005f);
                Assert.AreEqual((int)ChibiAnimId.Defeat, rig.ActiveAnimId);
                Assert.AreEqual(ChibiExpression.DefeatKO, rig.CurrentExpression);
                Assert.Less(rigRoot.localEulerAngles.x > 180f ? rigRoot.localEulerAngles.x - 360f : rigRoot.localEulerAngles.x, -60f);

                // 3. GetItem enables overhead item prop & Starry (14) expression
                rig.PlayAnim(ChibiAnimId.GetItem, loopOverride: true);
                rig.StepSingleFrame(1);
                Assert.IsTrue(itemProp.activeSelf);
                Assert.AreEqual(ChibiExpression.Starry, rig.CurrentExpression);

                // 4. Character override remaps Victory -> 16 (Sumire BigTeethGrin)
                rig.PlayAnim(ChibiAnimId.Victory, loopOverride: true);
                Assert.AreEqual(16, rig.ActiveExpressionIndex);

                // 5. Dual-Atlas expression override accepts all 24 slots (Common 0..15 & Unique 16..23)
                rig.SetExpressionOverride(11);
                Assert.AreEqual(11, rig.ActiveExpressionIndex);
                rig.SetExpressionOverride(23);
                Assert.AreEqual(23, rig.ActiveExpressionIndex);

                // 6. SkillCast target side switches cleanly between AllyBuffBlue and EnemyAttackRed
                Assert.AreEqual(SkillCastTargetSide.AllyBuffBlue, rig.CastTargetSide);
                rig.SetSkillCastTargetSide(SkillCastTargetSide.EnemyAttackRed);
                Assert.AreEqual(SkillCastTargetSide.EnemyAttackRed, rig.CastTargetSide);

                // 7. Hurt / SurprisedJump / Defeat / Faint / Revive keep HeadPivot tucked tightly to avoid long-neck gap
                rig.PlayAnim(ChibiAnimId.Hurt, loopOverride: true);
                Assert.Less(head.localPosition.y, -0.02f);
            }
            finally
            {
                Object.DestroyImmediate(overrideSet);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void PixelSpringBone_ThreeBoneChainWithBreezeProducesFlexibleSWaveAndRespectsFloor()
        {
            var root = new GameObject("TwinTail3SegRoot");
            try
            {
                var head = new GameObject("Head").transform; head.SetParent(root.transform, false); head.localPosition = new Vector3(0f, 0.69f, 0f);
                var seg0 = new GameObject("TwinTailL_0").transform; seg0.SetParent(head, false); seg0.localPosition = new Vector3(-0.23f, 0f, -0.09f);
                var seg1 = new GameObject("TwinTailL_1").transform; seg1.SetParent(seg0, false); seg1.localPosition = new Vector3(-0.08f, -0.17f, -0.05f);
                var seg2 = new GameObject("TwinTailL_2").transform; seg2.SetParent(seg1, false); seg2.localPosition = new Vector3(-0.08f, -0.17f, -0.05f);

                var sb = seg0.gameObject.AddComponent<PixelSpringBone>();
                sb.ConfigureChain(
                    new[] { seg0, seg1, seg2 }, new Vector3(-0.03f, -0.13f, -0.01f),
                    springStiffness: 0.31f, dampingRatio: 0.23f, gravity: 0.85f, maxConeDeg: 32f,
                    tipScale: 0.42f, excludeRoot: false, colliders: null, colliderTipRadius: 0.045f,
                    floorCollision: true, floorRef: root.transform, floorOffsetY: 0.02f,
                    breezeAmplitude: 0.72f, breezePhase: 0f);
                sb.QuantizeTo12Fps = false;

                sb.StepSimulation(1f / 60f, 0.016f);
                // Sudden lateral brake impulse induces clear multi-segment cascading bend (tip deflects more than root!)
                root.transform.position = new Vector3(0.32f, 0f, 0f);
                float t = 0.016f;
                for (int i = 0; i < 6; i++)
                {
                    t += 1f / 60f;
                    sb.StepSimulation(1f / 60f, t);
                }
                Assert.Greater(sb.GetCurrentSwingAngleDeg(0), 2f);
                Assert.Greater(sb.GetCurrentSwingAngleDeg(1), 4f);
                Assert.Greater(sb.GetCurrentSwingAngleDeg(2), 4f);
                Assert.GreaterOrEqual(sb.GetSimulatedTipWorldPos(2).y, 0.02f + 0.045f - 0.002f);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void RosterStudioPreviewController_UsesHighDensityPixelatedPointRtAndExperimentEOutline()
        {
            var go = new GameObject("StudioPreviewTest");
            try
            {
                var ctrl = go.AddComponent<RosterStudioPreviewController>();
                ctrl.EnsureInitialized();

                Assert.IsNotNull(ctrl.Texture);
                Assert.AreEqual(FilterMode.Point, ctrl.Texture.filterMode, "3D preview MUST stay Point-filtered (zero bilinear HD blur)");
                Assert.AreEqual(1, ctrl.Texture.antiAliasing, "3D preview MUST disable MSAA to preserve crisp pixel edges");
                Assert.IsTrue(ctrl.LowResolution);
                Assert.IsTrue(ctrl.ShouldRenderPixelOutline);
                Assert.AreEqual(PixelOutlineMode.DepthAndCrease, ctrl.Outline);

                // Higher pixel precision than main world (53 px/m) while remaining genuinely pixelated (~80-110 px/m)
                float previewPpm = 1f / ctrl.WorldUnitsPerPixel;
                Assert.Greater(previewPpm, PixelGrid.WorldPixelsPerMeter * 1.35f);
                Assert.Less(previewPpm, PixelGrid.WorldPixelsPerMeter * 2.5f);

                var cam = go.GetComponentInChildren<Camera>(true);
                Assert.IsNotNull(cam);
                Assert.IsTrue(cam.orthographic);
                Assert.IsTrue(PixelCameraRegistry.TryGet(cam, out var registered));
                Assert.AreSame(ctrl, registered);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PixelTheaterStageController_RegistryFiltersCategoriesAndWrapsSelectionCleanly()
        {
            var root = new GameObject("TheaterRegistryTest");
            try
            {
                var a0 = new GameObject("Theater_00_KomatsuMidori"); a0.transform.SetParent(root.transform);
                var a1 = new GameObject("Theater_01_Chu2u");         a1.transform.SetParent(root.transform);
                var a2 = new GameObject("Theater_02_Diudiu");        a2.transform.SetParent(root.transform);
                var a3 = new GameObject("Theater_03_CosmicCat");     a3.transform.SetParent(root.transform);

                var ctrl = root.AddComponent<PixelTheaterStageController>();
                ctrl.characterEntries = new[]
                {
                    new TheaterCharacterEntry { id = "KomatsuMidori", displayName = "小松绿", category = TheaterCharacterCategory.Streamer, actor = a0, hasZone1Focus = true },
                    new TheaterCharacterEntry { id = "Chu2u",         displayName = "羽啾",   category = TheaterCharacterCategory.Streamer, actor = a1, hasZone1Focus = true },
                    new TheaterCharacterEntry { id = "Diudiu",        displayName = "丢丢不丢丢", category = TheaterCharacterCategory.SpHidden, actor = a2, hasZone1Focus = true },
                    new TheaterCharacterEntry { id = "CosmicCat",     displayName = "宇宙猫", category = TheaterCharacterCategory.Fan,      actor = a3, hasZone1Focus = false }
                };

                Assert.AreEqual(4, ctrl.CharacterCount);
                ctrl.SelectCharacter(2);
                Assert.AreEqual("丢丢不丢丢", ctrl.ActiveCharacterDisplayName);
                Assert.AreEqual(TheaterCharacterCategory.SpHidden, ctrl.ActiveCharacterCategory);
                Assert.IsTrue(a2.activeSelf);
                Assert.IsFalse(a0.activeSelf);

                var filtered = new System.Collections.Generic.List<int>();
                ctrl.GetIndicesByCategory((int)TheaterCharacterCategory.Streamer, filtered);
                CollectionAssert.AreEqual(new[] { 0, 1 }, filtered);
                ctrl.GetIndicesByCategory((int)TheaterCharacterCategory.SpHidden, filtered);
                CollectionAssert.AreEqual(new[] { 2 }, filtered);
                ctrl.GetIndicesByCategory(-1, filtered);
                Assert.AreEqual(4, filtered.Count);

                // Wrap-around cycling works smoothly at boundaries
                ctrl.SelectCharacter(3);
                ctrl.SelectNextCharacter(1);
                Assert.AreEqual(0, ctrl.ActiveCharacterIndex);
                ctrl.SelectNextCharacter(-1);
                Assert.AreEqual(3, ctrl.ActiveCharacterIndex);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void AuraNoiseVfx_MaterialUsesTranslucentNoiseShaderAndCompilesCleanly()
        {
            var shader = Shader.Find("Chu2u/PixelAuraNoiseVfx");
            Assert.IsNotNull(shader, "Chu2u/PixelAuraNoiseVfx shader must exist for translucent noise flames & staggered pillars");
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader), "Chu2u/PixelAuraNoiseVfx must compile with zero errors");

            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Palettes/M_Chu2u_VfxAuraCylinder.mat");
            Assert.IsNotNull(mat);
            Assert.AreSame(shader, mat.shader);
            Assert.Less(mat.GetFloat("_PillarAlpha"), 0.75f, "LevelUp pillars must stay genuinely translucent over the character");
            Assert.Less(mat.GetFloat("_FlameAlpha"), 0.80f, "SkillCast noise flames must stay semi-transparent");
            Assert.Less(mat.GetFloat("_FrontAlphaScale"), 0.88f, "Front cylinder wall must stay softer than back wall for readability");
        }

        [Test]
        public void CharacterWeaponCatalog_ResolvesAllHeroBindingsAndSharedSkinsCleanly()
        {
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterWeaponCatalog>(
                "Assets/_Project/Data/Weapons/CharacterWeaponCatalog_Default.asset");
            Assert.IsNotNull(catalog, "CharacterWeaponCatalog_Default.asset must exist");
            Assert.GreaterOrEqual(catalog.weapons.Length, 7);
            Assert.IsNull(catalog.GetWeapon("MiniShield"), "Physical MiniShield must be retired in favor of Force-Field Guard Barrier VFX");

            // Confirmed official signature weapons (all 6 canonical archetypes!)
            Assert.IsTrue(catalog.TryResolveForCharacter("Chu2u", null, out var chuR, out var chuL));
            Assert.AreEqual("CosmicCatPillow", chuR.weaponId);
            Assert.IsNull(chuL, "Left hand stays cleanly empty by default");
            Assert.IsNotNull(chuR.weaponPrefab);
            Assert.IsTrue(catalog.TryResolveForCharacter("Chu2uAlien", "Chu2u", out var alienR, out _));
            Assert.AreEqual("CosmicCatPillow", alienR.weaponId);
            Assert.IsNotNull(alienR.weaponPrefab);

            Assert.IsTrue(catalog.TryResolveForCharacter("KomatsuMidori", null, out var komR, out _));
            Assert.AreEqual("WateringCan", komR.weaponId);
            Assert.IsNotNull(komR.weaponPrefab);

            Assert.IsTrue(catalog.TryResolveForCharacter("Sumire", null, out var sumR, out _));
            Assert.AreEqual("WisteriaGrimoire", sumR.weaponId);
            Assert.IsNotNull(sumR.weaponPrefab);

            Assert.IsTrue(catalog.TryResolveForCharacter("Diudiu", null, out var diuR, out _));
            Assert.AreEqual("GiantSteelSpoon", diuR.weaponId);
            Assert.IsNotNull(diuR.weaponPrefab);

            // Buxianghuola original = GreatGohei; Swimsuit = KaguraSuzu (no physical left-hand shield!)
            Assert.IsTrue(catalog.TryResolveForCharacter("Buxianghuola", null, out var buxR, out var buxL));
            Assert.AreEqual("GreatGohei", buxR.weaponId);
            Assert.IsNull(buxL);
            Assert.IsNotNull(buxR.weaponPrefab);

            Assert.IsTrue(catalog.TryResolveForCharacter("BuxianghuolaSwimsuit", null, out var swimR, out _));
            Assert.AreEqual("KaguraSuzu", swimR.weaponId);
            Assert.IsNotNull(swimR.weaponPrefab);

            // Unassigned future characters cleanly fall back to PlaceholderWand!
            Assert.IsTrue(catalog.TryResolveForCharacter("UnassignedFutureGuest", null, out var guestR, out _));
            Assert.AreEqual("PlaceholderWand", guestR.weaponId);

            // Shared weapon palette material must enable double-sided rendering (_Cull == 0)
            var weaponMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Palettes/M_Weapons_Palette.mat");
            Assert.IsNotNull(weaponMat);
            Assert.AreEqual(0f, weaponMat.GetFloat("_Cull"), 0.01f, "M_Weapons_Palette must be double-sided (_Cull = 0)");

            // Dedicated CosmicCatPillow pixel fabric cover material must exist cleanly
            var pillowMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Palettes/M_Weapon_CosmicCatPillow.mat");
            Assert.IsNotNull(pillowMat);
            Assert.IsNotNull(pillowMat.GetTexture("_BaseMap"));
        }

        [Test]
        public void KaguraSuzu_PrefabHasDualThreeSegmentRibbonSpringChainsWithFloorCollision()
        {
            // Verify Swimsuit KaguraSuzu prefab has dual 3-segment 5-color silk ribbon spring chains
            var suzuPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Weapons/PF_Weapon_KaguraSuzu.prefab");
            Assert.IsNotNull(suzuPrefab, "PF_Weapon_KaguraSuzu.prefab must exist");
            var suzuSprings = suzuPrefab.GetComponentsInChildren<PixelSpringBone>(true);
            Assert.AreEqual(2, suzuSprings.Length, "KaguraSuzu must mount dual staggered 3-segment ribbon spring chains (A + B)");
            for (int i = 0; i < suzuSprings.Length; i++)
            {
                Assert.IsTrue(suzuSprings[i].QuantizeTo12Fps, "KaguraSuzu ribbons must commit strictly on 12 FPS beats");
                Assert.IsTrue(suzuSprings[i].EnableFloorCollision, "KaguraSuzu ribbons must enable floor collision");
            }

            // Verify Original Buxianghuola mounts tall GreatGohei with 3 dynamic spring chains (ShideL + ShideR + Top Crimson Ribbons) bound to root!
            var buxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/PF_Unit_Buxianghuola.prefab");
            Assert.IsNotNull(buxPrefab);
            var rig = buxPrefab.GetComponent<ChibiArticulatedRig>();
            Assert.IsNotNull(rig);
            Assert.AreEqual("GreatGohei", rig.EquippedRightWeaponId);
            Assert.IsNotNull(rig.RightHandPropRoot);
            var mountedSprings = rig.RightHandPropRoot.GetComponentsInChildren<PixelSpringBone>(true);
            Assert.AreEqual(3, mountedSprings.Length, "Tall GreatGohei must mount 3 PixelSpringBone chains (ShideL + ShideR + Top Crimson Ribbons)");
            for (int i = 0; i < mountedSprings.Length; i++)
            {
                Assert.AreSame(buxPrefab.transform, mountedSprings[i].FloorReferenceTransform,
                    "Mounted weapon PixelSpringBone must bind FloorReferenceTransform to character root");
            }

            // Verify Swimsuit Buxianghuola mounts KaguraSuzu with dual 3-segment 5-color silk ribbons bound to root!
            var swimPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/PF_Unit_BuxianghuolaSwimsuit.prefab");
            Assert.IsNotNull(swimPrefab);
            var swimRig = swimPrefab.GetComponent<ChibiArticulatedRig>();
            Assert.IsNotNull(swimRig);
            Assert.AreEqual("KaguraSuzu", swimRig.EquippedRightWeaponId);
            var swimSprings = swimRig.RightHandPropRoot.GetComponentsInChildren<PixelSpringBone>(true);
            Assert.AreEqual(2, swimSprings.Length);
            Assert.AreSame(swimPrefab.transform, swimSprings[0].FloorReferenceTransform);

            // Verify dedicated WeaponShowcase animation clip (ID 20) exists & shows right-hand prop cleanly!
            var wsClip = ChibiAnimLibrary.RuntimeFallback.GetClip(ChibiAnimId.WeaponShowcase);
            Assert.IsNotNull(wsClip);
            Assert.Greater(wsClip.FrameCount, 0);
            Assert.IsTrue(wsClip.frames[0].showRightHandProp, "WeaponShowcase idle clip must display right-hand weapon");
        }

        [Test]
        public void ChibiArticulatedRig_EquipWeaponHotSwapsPropUpdatesSlashTintAndBindsFloorRef()
        {
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterWeaponCatalog>(
                "Assets/_Project/Data/Weapons/CharacterWeaponCatalog_Default.asset");
            var chu2uPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/PF_Unit_Chu2u.prefab");
            Assert.IsNotNull(catalog);
            Assert.IsNotNull(chu2uPrefab);

            var inst = Object.Instantiate(chu2uPrefab);
            try
            {
                var rig = inst.GetComponent<ChibiArticulatedRig>();
                Assert.AreEqual("CosmicCatPillow", rig.EquippedRightWeaponId);

                var suzuDef = catalog.GetWeapon("KaguraSuzu");
                var swapped = rig.EquipWeapon(suzuDef);
                Assert.IsNotNull(swapped);
                Assert.AreEqual("KaguraSuzu", rig.EquippedRightWeaponId);
                Assert.AreEqual("sfx_kagura_bell", rig.WeaponSfxTag);
                Assert.AreEqual(suzuDef.slashTintColor, rig.WeaponSlashTint);

                var springs = swapped.GetComponentsInChildren<PixelSpringBone>(true);
                Assert.AreEqual(2, springs.Length);
                Assert.AreSame(inst.transform, springs[0].FloorReferenceTransform);
                Assert.AreSame(inst.transform, springs[1].FloorReferenceTransform);
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        [Test]
        public void CosmicCatPillow_ZeroGravitySoftPhysicsAndPlushSquishOperateAt12Fps()
        {
            var pillowPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Weapons/PF_Weapon_CosmicCatPillow.prefab");
            Assert.IsNotNull(pillowPrefab, "PF_Weapon_CosmicCatPillow.prefab must exist");

            var springs = pillowPrefab.GetComponentsInChildren<PixelSpringBone>(true);
            Assert.AreEqual(4, springs.Length, "CosmicCatPillow must mount 4 zero-gravity spring chains (Top, Bot, AntL, AntR)");
            for (int i = 0; i < springs.Length; i++)
            {
                Assert.AreEqual(0f, springs[i].GravityPower, 0.001f, "All CosmicCatPillow spring chains must be zero-gravity");
                Assert.IsTrue(springs[i].ZeroGravityFloat, "All CosmicCatPillow spring chains must enable 3D zero-G orbital float");
                Assert.IsTrue(springs[i].QuantizeTo12Fps, "All CosmicCatPillow spring chains must commit strictly at 12 FPS");
            }

            var plush = pillowPrefab.GetComponent<PixelZeroGPlushMotion>();
            Assert.IsNotNull(plush, "CosmicCatPillow must carry PixelZeroGPlushMotion");
            Assert.AreEqual(5, plush.SquishLeafCount, "All 5 visual bolster leaf segments must receive volume-preserving plush squish");

            // Both Chu2u skins mount CosmicCatPillow with every spring chain bound to character root floor!
            foreach (string path in new[]
            {
                "Assets/_Project/Prefabs/Characters/PF_Unit_Chu2u.prefab",
                "Assets/_Project/Prefabs/Characters/PF_Unit_Chu2uAlien.prefab"
            })
            {
                var charPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(charPrefab);
                var rig = charPrefab.GetComponent<ChibiArticulatedRig>();
                Assert.IsNotNull(rig);
                Assert.AreEqual("CosmicCatPillow", rig.EquippedRightWeaponId);
                var mountedSprings = rig.RightHandPropRoot.GetComponentsInChildren<PixelSpringBone>(true);
                Assert.AreEqual(4, mountedSprings.Length);
                for (int i = 0; i < mountedSprings.Length; i++)
                    Assert.AreSame(charPrefab.transform, mountedSprings[i].FloorReferenceTransform);
            }

            // Deterministic 12 FPS hold + volume-preserving marshmallow squish check on a live instance
            var inst = Object.Instantiate(pillowPrefab);
            try
            {
                var livePlush = inst.GetComponent<PixelZeroGPlushMotion>();
                var floatRoot = inst.transform.Find("PlushFloatRoot");
                var leafCore = floatRoot.Find("Mesh_PillowCore");
                Assert.IsNotNull(floatRoot);
                Assert.IsNotNull(leafCore);

                livePlush.StepMotion(1f / 60f, 0.20f); // Frame 2
                Vector3 heldPos = floatRoot.localPosition;
                Vector3 heldScale = leafCore.localScale;

                // Accelerate strongly inside same 1/12s beat (0.22s): visual transforms MUST stay frozen at 12 FPS!
                inst.transform.position = new Vector3(0f, 0.28f, 0f);
                livePlush.StepMotion(1f / 60f, 0.22f);
                Assert.AreEqual(heldPos, floatRoot.localPosition);
                Assert.AreEqual(heldScale, leafCore.localScale);

                // Crossing into frame 3 (0.26s) commits smooth zero-G hover + volume-preserving squish!
                livePlush.StepMotion(1f / 60f, 0.26f);
                Assert.Greater(Vector3.Distance(heldPos, floatRoot.localPosition), 0.0005f);
                Vector3 s = leafCore.localScale;
                float vol = s.x * s.y * s.z;
                Assert.That(vol, Is.EqualTo(1f).Within(0.02f), "Marshmallow squash-and-stretch must preserve plush volume");
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        [Test]
        public void GuardBarrierVfx_TwoHandedBraceProjectsTranslucentHexShieldWithNoLeftHandShield()
        {
            var shader = Shader.Find("Chu2u/PixelGuardBarrierVfx");
            Assert.IsNotNull(shader, "Chu2u/PixelGuardBarrierVfx shader must exist");
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader), "Chu2u/PixelGuardBarrierVfx must compile cleanly");

            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Palettes/M_Chu2u_VfxGuardBarrier.mat");
            Assert.IsNotNull(mat, "M_Chu2u_VfxGuardBarrier.mat must exist");
            Assert.AreSame(shader, mat.shader);
            Assert.Less(mat.GetFloat("_FillAlpha"), 0.45f, "Force-field interior must stay translucent so bracing character remains crisp");
            Assert.Greater(mat.GetFloat("_RimAlpha"), 0.70f, "Force-field perimeter rim must read cleanly at 53 px/m");

            var guardClip = ChibiAnimLibrary.RuntimeFallback.GetClip(ChibiAnimId.Guard);
            Assert.IsNotNull(guardClip);
            Assert.GreaterOrEqual(guardClip.FrameCount, 4);
            for (int i = 0; i < guardClip.FrameCount; i++)
            {
                Assert.IsFalse(guardClip.frames[i].showLeftHandProp, "Guard must not mount a physical left-hand shield");
                Assert.IsFalse(guardClip.frames[i].showRightHandProp, "Guard uses clean two-handed brace without weapon clutter");
                Assert.AreEqual(ChibiVfxTrigger.GuardBarrier, guardClip.frames[i].vfxTrigger, "Guard must project Force-Field Barrier VFX");
            }

            foreach (string path in new[]
            {
                "Assets/_Project/Prefabs/Characters/PF_Unit_Chu2u.prefab",
                "Assets/_Project/Prefabs/Characters/PF_Unit_Chu2uAlien.prefab",
                "Assets/_Project/Prefabs/Characters/PF_Unit_KomatsuMidori.prefab",
                "Assets/_Project/Prefabs/Characters/PF_Unit_Sumire.prefab",
                "Assets/_Project/Prefabs/Characters/PF_Unit_Diudiu.prefab",
                "Assets/_Project/Prefabs/Characters/PF_Unit_Buxianghuola.prefab",
                "Assets/_Project/Prefabs/Characters/PF_Unit_BuxianghuolaSwimsuit.prefab",
            })
            {
                var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(pf, $"Missing hero prefab {path}");
                var rig = pf.GetComponent<ChibiArticulatedRig>();
                Assert.IsNotNull(rig);
                Assert.IsNull(rig.LeftHandPropRoot, $"{path} must not mount a physical left-hand shield");
                Assert.IsNotNull(rig.GuardBarrierPlayer, $"{path} must wire GuardBarrierPlayer for Force-Field defense");
            }
        }

        [Test]
        public void FriendsWineBounce_AdditiveOverlayStacksOverAnyPoseAndWeaponAtExact120Bpm()
        {
            var chu2uPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/PF_Unit_Chu2u.prefab");
            Assert.IsNotNull(chu2uPrefab);
            var inst = Object.Instantiate(chu2uPrefab);
            try
            {
                var rig = inst.GetComponent<ChibiArticulatedRig>();
                var rigRoot = inst.transform.Find("Visuals/RigRoot");
                Assert.IsNotNull(rig);
                Assert.IsNotNull(rigRoot);

                // Regression check: PlayAnimById(20) MUST NOT clamp to 19; it must activate WeaponShowcase (ID 20)!
                rig.PlayAnimById(20, true);
                Assert.AreEqual((int)ChibiAnimId.WeaponShowcase, rig.ActiveAnimId, "PlayAnimById(20) must activate WeaponShowcase");
                Assert.IsTrue(rig.RightHandPropRoot.activeSelf, "WeaponShowcase must display signature CosmicCatPillow");

                // Enable additive 120 BPM FriendsWineBounce overlay ON TOP OF WeaponShowcase:
                // Weapon stays active while Tick 0 squishes tastefully (no over-crushing or L/R tilt!)
                rig.SetAdditiveOverlay(ChibiAdditiveOverlay.FriendsWineBounce);
                Assert.AreEqual((int)ChibiAdditiveOverlay.FriendsWineBounce, rig.ActiveAdditiveOverlay);
                Assert.IsTrue(rig.RightHandPropRoot.activeSelf, "Additive overlay must preserve active weapon prop");
                Assert.LessOrEqual(rigRoot.localScale.y, 0.75f, "120 BPM downbeat must squish noticeably");
                Assert.GreaterOrEqual(rigRoot.localScale.y, 0.65f, "Squish must stay tasteful without crushing face");
                Assert.GreaterOrEqual(rigRoot.localScale.x, 1.14f, "120 BPM downbeat must widen slightly");

                // Tick 2 (+167ms): crisp vertical pop-up without excessive skinny head pinch!
                rig.StepSingleFrame(2);
                Assert.GreaterOrEqual(rigRoot.localScale.y, 1.08f, "Launch tick must pop vertically");
                Assert.GreaterOrEqual(rigRoot.localScale.x, 0.90f, "Launch tick must never pinch head overly skinny");
                Assert.Greater(rigRoot.localPosition.y, 0.04f, "Launch tick must hop cleanly off the ground");
                Assert.IsTrue(rig.RightHandPropRoot.activeSelf, "Weapon remains active throughout additive bounce");

                // Verify exact 6-tick 120 BPM cycle with ZERO left/right rotation!
                ChibiArticulatedRig.EvaluateFriendsWineOverlay(0, out var sc0, out int j0, out var r0, out var h0);
                ChibiArticulatedRig.EvaluateFriendsWineOverlay(6, out var sc6, out int j6, out var r6, out var h6);
                Assert.AreEqual(sc0, sc6, "6 ticks @ 12 FPS must repeat cleanly at exact 120 BPM");
                Assert.AreEqual(Vector3.zero, r0, "FriendsWineBounce must stay purely vertical with zero L/R rotation");
                Assert.AreEqual(Vector3.zero, h0, "FriendsWineBounce must add zero head tilt");
                Assert.AreEqual(Vector3.zero, r6);
                Assert.AreEqual(Vector3.zero, h6);
                Assert.AreEqual(0, j0);
                Assert.AreEqual(0, j6);

                // Disabling additive overlay cleanly restores RigRoot scale to (1,1,1) while keeping WeaponShowcase!
                rig.SetAdditiveOverlay(ChibiAdditiveOverlay.None);
                Assert.AreEqual(Vector3.one, rigRoot.localScale, "Clearing additive overlay must restore exact (1,1,1) scale");
                Assert.AreEqual((int)ChibiAnimId.WeaponShowcase, rig.ActiveAnimId, "Clearing overlay must keep base WeaponShowcase");
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        [Test]
        public void Mizuki_FloatingBunnyEarsAndPrimogemWeaponOperateAt12Fps()
        {
            var mizukiPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/PF_Unit_Mizuki.prefab");
            Assert.IsNotNull(mizukiPrefab, "PF_Unit_Mizuki.prefab must exist");

            var rig = mizukiPrefab.GetComponent<ChibiArticulatedRig>();
            Assert.IsNotNull(rig);
            Assert.AreEqual("PrimogemCrystal", rig.EquippedRightWeaponId, "Mizuki must equip her signature PrimogemCrystal weapon");
            Assert.IsNull(rig.LeftHandPropRoot, "Left hand stays empty; defense uses GuardBarrier force-field");
            Assert.IsNotNull(rig.GuardBarrierPlayer, "Mizuki must wire GuardBarrierPlayer");

            var gemMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Palettes/M_Weapon_PrimogemCrystal.mat");
            Assert.IsNotNull(gemMat, "M_Weapon_PrimogemCrystal.mat must exist");
            Assert.AreEqual(0.25f, gemMat.GetFloat("_InternalOutlineMask"), 0.01f, "PrimogemCrystal must use SoftChromaticActor (0.25) crystalline outline profile");

            var floatEars = mizukiPrefab.GetComponentsInChildren<PixelFloatingFollowNode>(true);
            Assert.AreEqual(2, floatEars.Length, "Mizuki must mount 2 floating soft-follow mechanical bunny ears (EarLPivot & EarRPivot)");
            for (int i = 0; i < floatEars.Length; i++)
            {
                Assert.IsTrue(floatEars[i].QuantizeTo12Fps, "Floating ears must commit strictly at 12 FPS");
                Assert.IsTrue(floatEars[i].EnableFloorCollision, "Floating ears must enable floor collision");
                Assert.AreSame(mizukiPrefab.transform, floatEars[i].FloorReferenceTransform, "Floating ear floor reference must bind to character root");
            }

            var inst = Object.Instantiate(mizukiPrefab);
            try
            {
                var instRig = inst.GetComponent<ChibiArticulatedRig>();
                Assert.IsNotNull(instRig.RightHandPropRoot, "Mizuki must have PrimogemCrystal mounted under HandRSocket");
                var gemMotion = instRig.RightHandPropRoot.GetComponentInChildren<PixelFloatingGemMotion>(true);
                Assert.IsNotNull(gemMotion, "PrimogemCrystal prefab must include PixelFloatingGemMotion");
                Assert.AreEqual(2, gemMotion.OrbitShardCount, "PrimogemCrystal must include 2 orbiting diamond shards");

                // Verify 12 FPS quantized snappy floating-follow crystal motion: local transform stays frozen mid-beat, commits snappy follow on next beat
                Assert.IsTrue(gemMotion.FaceTopDownCamera, "PrimogemCrystal must face top-down camera cleanly");
                Assert.GreaterOrEqual(gemMotion.FollowStiffness, 20f, "PrimogemCrystal must use snappy floating follow stiffness");
                gemMotion.StepMotion(1f / 60f, 0.20f); // Beat 2
                Vector3 heldGemLocalPos = gemMotion.GemPivot.localPosition;
                inst.transform.position = new Vector3(0.30f, 0f, 0f);
                gemMotion.StepMotion(1f / 60f, 0.22f); // Still Beat 2 (local transform frozen between 12 FPS beats)
                Assert.AreEqual(heldGemLocalPos, gemMotion.GemPivot.localPosition, "PrimogemCrystal must stay frozen between 12 FPS beats");
                gemMotion.StepMotion(1f / 60f, 0.27f); // Beat 3 (snappy follow commit!)
                Assert.Greater(Vector3.Distance(heldGemLocalPos, gemMotion.GemPivot.localPosition), 0.01f, "PrimogemCrystal must snappily follow hand movement on new 12 FPS beat");
                // Teleport guard snaps cleanly on huge jump
                inst.transform.position = new Vector3(10f, 0f, 0f);
                gemMotion.StepMotion(1f / 60f, 0.35f);
                Assert.Greater(gemMotion.SimulatedWorldPosition.x, 9.5f, "Teleport guard must snap floating crystal cleanly");
                inst.transform.position = Vector3.zero;
                gemMotion.ResetState();

                // Verify WeaponShowcase displays PrimogemCrystal while Victory & Guard cleanly hide it
                instRig.PlayAnimById((int)ChibiAnimId.WeaponShowcase, true);
                Assert.IsTrue(instRig.RightHandPropRoot.activeSelf, "WeaponShowcase must display PrimogemCrystal");
                instRig.PlayAnimById((int)ChibiAnimId.Victory, true);
                Assert.IsFalse(instRig.RightHandPropRoot.activeSelf, "Victory must hide PrimogemCrystal (showDuringVictory=false)");

                var ears = inst.GetComponentsInChildren<PixelFloatingFollowNode>(true);
                var ear = ears[0];
                ear.StepMotion(1f / 60f, 0.20f); // Beat 2
                Vector3 heldLocalPos = ear.transform.localPosition;

                // Dash horizontally within the same 1/12s beat (0.22s): local transform stays frozen at 12 FPS!
                inst.transform.position = new Vector3(0.35f, 0f, 0f);
                ear.StepMotion(1f / 60f, 0.22f);
                Assert.AreEqual(heldLocalPos, ear.transform.localPosition, "Floating ear must stay frozen between 12 FPS beats");

                // Crossing into beat 3 (0.26s): commits soft trailing position lag clamped within MaxDriftRadius!
                ear.StepMotion(1f / 60f, 0.26f);
                float committedLag = Vector3.Distance(heldLocalPos, ear.transform.localPosition);
                Assert.Greater(committedLag, 0.005f, "Floating ear must trail behind sudden head movement");
                Assert.LessOrEqual(committedLag, ear.MaxDriftRadius + 0.03f, "Floating ear drift must stay clamped within safe bounds");

                // Teleport guard: huge jump snaps cleanly without explosion
                inst.transform.position = new Vector3(12f, 0f, 0f);
                ear.StepMotion(1f / 60f, 0.35f);
                Assert.Less(Vector3.Distance(ear.SimulatedWorldPosition, ear.transform.parent.TransformPoint(heldLocalPos)), 0.08f,
                    "Teleport guard must snap floating ear cleanly on large position jump");
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        [Test]
        public void PixelOutlineRendererFeature_InjectsBeforeTransparentsSoBubblesAndVfxOccludeOutlines()
        {
            var feature = ScriptableObject.CreateInstance<PixelOutlineRendererFeature>();
            try
            {
                feature.outlineCompositeShader = Shader.Find("Hidden/Chu2u/PixelOutlineComposite");
                Assert.IsNotNull(feature.outlineCompositeShader, "Hidden/Chu2u/PixelOutlineComposite shader must exist");
                feature.Create();
                Assert.AreEqual(
                    UnityEngine.Rendering.Universal.RenderPassEvent.BeforeRenderingTransparents,
                    feature.OutlinePassEvent,
                    "PixelOutlinePass must run at BeforeRenderingTransparents so emotion bubbles, VFX strips, translucent veils & FacePlate occlude opaque outlines cleanly");
            }
            finally
            {
                Object.DestroyImmediate(feature);
            }
        }
    }
}
