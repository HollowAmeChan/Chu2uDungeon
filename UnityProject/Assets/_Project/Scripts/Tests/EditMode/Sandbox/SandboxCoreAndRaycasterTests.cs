using System.Collections.Generic;
using Chu2uDungeon.Persistence;
using Chu2uDungeon.PixelWorld;
using Chu2uDungeon.PixelWorld.Sandbox;
using NUnit.Framework;
using UnityEngine;

namespace Chu2uDungeon.Tests.EditMode.Sandbox
{
    public class SandboxCoreAndRaycasterTests
    {
        [TestCase(0.75f)]
        [TestCase(1.0f)]
        [TestCase(1.5f)]
        [TestCase(1.65f)]
        public void PixelViewportRaycaster_BufferUvMappingMatchesOverscanViewportExactly(float zoom)
        {
            var viewport = new PixelViewport(596, 16f / 9f, zoom);
            var rect = new Rect(-640f, -360f, 1280f, 720f);
            var displayUvRect = new Rect(0f, 0f, 1f, 1f);
            var subpixelDelta = new Vector2(-0.37f, 0.41f);

            // Out-of-bounds point must be rejected cleanly
            Assert.IsFalse(PixelViewportRaycaster.TryComputeBufferUV(
                rect, displayUvRect, new Vector2(-641f, 0f), viewport, subpixelDelta, out _));

            Vector2[] testNormalized =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.25f, 0.75f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.9999f, 0.9999f)
            };

            foreach (Vector2 uv in testNormalized)
            {
                Vector2 localPt = Rect.NormalizedToPoint(rect, uv);
                bool ok = PixelViewportRaycaster.TryComputeBufferUV(
                    rect, displayUvRect, localPt, viewport, subpixelDelta, out Vector2 actualBufferUv);

                Assert.IsTrue(ok);
                Vector2 expectedBufferUv = viewport.BufferUV(uv, subpixelDelta);
                Assert.That((actualBufferUv - expectedBufferUv).magnitude, Is.LessThan(0.0001f));
            }
        }

        [Test]
        public void PixelViewportRaycaster_GroundPlaneHitIntersectsZone5Floor()
        {
            var ray = new Ray(new Vector3(-76f, 8f, -8f), new Vector3(0f, -1f, 1f).normalized);
            bool hit = PixelViewportRaycaster.TryRaycastGroundPlane(ray, 0f, out Vector3 worldPt);
            Assert.IsTrue(hit);
            Assert.That(worldPt.x, Is.EqualTo(-76f).Within(0.001f));
            Assert.That(worldPt.y, Is.EqualTo(0f).Within(0.001f));
            Assert.That(worldPt.z, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void SandboxSpaceGrid_SnapsAndClampsStrictlyInsideArenaBounds()
        {
            Vector2 clampedOff = SandboxSpaceGrid.SnapAndClampLocalXZ(
                new Vector2(14.2f, -12.8f), SandboxGridSnapMode.Off);
            Assert.That(clampedOff.x, Is.EqualTo(9.65f).Within(0.001f));
            Assert.That(clampedOff.y, Is.EqualTo(-9.65f).Within(0.001f));

            Vector2 snappedHalf = SandboxSpaceGrid.SnapAndClampLocalXZ(
                new Vector2(1.27f, -2.74f), SandboxGridSnapMode.HalfMeter);
            Assert.That(snappedHalf.x, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(snappedHalf.y, Is.EqualTo(-2.5f).Within(0.001f));

            // Extreme coordinate snapped to 1.0m must still stay inside [-9.65, 9.65] -> 9.0m
            Vector2 extremeOne = SandboxSpaceGrid.SnapAndClampLocalXZ(
                new Vector2(15.0f, -15.0f), SandboxGridSnapMode.OneMeter);
            Assert.That(extremeOne.x, Is.EqualTo(9.0f).Within(0.001f));
            Assert.That(extremeOne.y, Is.EqualTo(-9.0f).Within(0.001f));
        }

        [Test]
        public void SandboxSpaceGrid_CellRoundTripCoversAll40x40Cells()
        {
            for (int gz = 0; gz < SandboxSpaceGrid.GridResolution; gz++)
            {
                for (int gx = 0; gx < SandboxSpaceGrid.GridResolution; gx++)
                {
                    var cell = new Vector2Int(gx, gz);
                    Vector2 localXZ = SandboxSpaceGrid.CellToLocalXZ(cell);
                    Assert.IsTrue(SandboxSpaceGrid.TryLocalXZToCell(localXZ, out Vector2Int roundTrip));
                    Assert.AreEqual(cell, roundTrip);
                }
            }
        }

        [Test]
        public void SandboxSpaceGrid_SpiralSearchAvoidsOccupiedActorsAndBlockedCells()
        {
            var grid = new SandboxSpaceGrid();
            Assert.IsTrue(SandboxSpaceGrid.TryLocalXZToCell(new Vector2(0.5f, 0f), out Vector2Int blockedCell));
            grid.SetCellFlags(blockedCell.x, blockedCell.y, SandboxCellFlags.BlockedByObstacle);

            var occupied = new List<(Vector2 pos, float radius)>
            {
                (new Vector2(0f, 0f), 0.45f)
            };

            Vector2 found = grid.FindNearestFreeSpot(
                Vector2.zero,
                footprintRadius: 0.45f,
                occupiedActors: occupied,
                snapMode: SandboxGridSnapMode.HalfMeter);

            Assert.That(found.magnitude, Is.GreaterThanOrEqualTo(0.89f));
            Assert.IsTrue(grid.IsLocalPointWalkable(found));
            Assert.IsFalse(SandboxSpaceGrid.TryLocalXZToCell(found, out Vector2Int foundCell) && foundCell == blockedCell);
        }

        [Test]
        public void SandboxActorCatalog_FiltersByCategorySearchAndVariantGroup()
        {
            var catalog = ScriptableObject.CreateInstance<SandboxActorCatalog>();
            var dummyPrefab = new GameObject("DummyPrefab");
            try
            {
                catalog.definitions = new List<SandboxActorDefinition>
                {
                    new SandboxActorDefinition
                    {
                        actorId = "Chu2u",
                        displayName = "羽啾",
                        category = SandboxActorCategory.Streamer,
                        speciesGroupId = "Chu2u",
                        prefab = dummyPrefab
                    },
                    new SandboxActorDefinition
                    {
                        actorId = "Xiaobotu",
                        displayName = "小博兔(博士帽)",
                        category = SandboxActorCategory.Fan,
                        speciesGroupId = "Xiaobotu",
                        affiliatedStreamerId = "Mizuki",
                        prefab = dummyPrefab
                    },
                    new SandboxActorDefinition
                    {
                        actorId = "Xiaobotu_Witch",
                        displayName = "小博兔(魔女帽)",
                        category = SandboxActorCategory.Fan,
                        speciesGroupId = "Xiaobotu",
                        affiliatedStreamerId = "Mizuki",
                        prefab = dummyPrefab
                    }
                };
                catalog.InvalidateCache();

                Assert.IsTrue(catalog.ContainsActorId("Xiaobotu_Witch"));
                Assert.IsFalse(catalog.ContainsActorId("Unknown"));

                var fans = new List<SandboxActorDefinition>();
                catalog.GetDefinitionsByCategory((int)SandboxActorCategory.Fan, fans);
                Assert.AreEqual(2, fans.Count);

                var search = new List<SandboxActorDefinition>();
                catalog.GetDefinitionsByCategory(-1, search, "魔女");
                Assert.AreEqual(1, search.Count);
                Assert.AreEqual("Xiaobotu_Witch", search[0].actorId);

                var variants = new List<SandboxActorDefinition>();
                catalog.GetVariantSiblings("Xiaobotu", variants);
                Assert.AreEqual(2, variants.Count);
            }
            finally
            {
                Object.DestroyImmediate(dummyPrefab);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void SandboxActorState_DtoRoundTripPreservesAllFields()
        {
            var state = new SandboxActorState
            {
                instanceId = "inst_42",
                actorId = "Hazel",
                customLabel = "满老板",
                localPosition = new Vector2(-3.5f, 4.25f),
                facingStep16 = 12,
                scale = 1.25f,
                animIndex = 20,
                loopAnim = false,
                paused = true,
                playbackSpeed = 0.5f,
                expressionIndex = 18,
                emotionBubbleId = 5,
                additiveOverlayId = 1,
                showRightHandProp = false,
                showOverheadItem = true,
                castTargetSide = 1,
                specialToggleA = true,
                specialToggleB = true,
                brainModeId = "manual"
            };

            SandboxActorRecordDto dto = state.ToDto();
            SandboxActorState restored = SandboxActorState.FromDto(dto);

            Assert.AreEqual(state.instanceId, restored.instanceId);
            Assert.AreEqual(state.actorId, restored.actorId);
            Assert.AreEqual(state.customLabel, restored.customLabel);
            Assert.AreEqual(state.localPosition, restored.localPosition);
            Assert.AreEqual(state.facingStep16, restored.facingStep16);
            Assert.AreEqual(state.scale, restored.scale);
            Assert.AreEqual(state.animIndex, restored.animIndex);
            Assert.AreEqual(state.loopAnim, restored.loopAnim);
            Assert.AreEqual(state.paused, restored.paused);
            Assert.AreEqual(state.playbackSpeed, restored.playbackSpeed);
            Assert.AreEqual(state.expressionIndex, restored.expressionIndex);
            Assert.AreEqual(state.emotionBubbleId, restored.emotionBubbleId);
            Assert.AreEqual(state.additiveOverlayId, restored.additiveOverlayId);
            Assert.AreEqual(state.showRightHandProp, restored.showRightHandProp);
            Assert.AreEqual(state.showOverheadItem, restored.showOverheadItem);
            Assert.AreEqual(state.castTargetSide, restored.castTargetSide);
            Assert.AreEqual(state.specialToggleA, restored.specialToggleA);
            Assert.AreEqual(state.specialToggleB, restored.specialToggleB);
            Assert.AreEqual(state.brainModeId, restored.brainModeId);
        }
    }
}
