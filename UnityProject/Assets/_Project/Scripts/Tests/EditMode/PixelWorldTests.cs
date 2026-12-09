using NUnit.Framework;
using UnityEngine;
using Chu2uDungeon.Rendering;
using Chu2uDungeon.Presentation;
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
            var viewport = new PixelViewport(360, 16f / 9f, zoom);
            Assert.AreEqual(new Vector2Int(858, 484), viewport.Buffer);
            Assert.AreEqual(1f / 32f, 2f * viewport.HalfHeight / viewport.Buffer.y);
            Assert.AreEqual(360f / zoom, viewport.Visible.y);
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
                    + Vector2.Scale(uv - Vector2.one * .5f, new Vector2(640f, 360f) / zoom);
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
                    Assert.AreEqual(Mathf.RoundToInt(360 / zoom), view.VisibleSize.y);
                    Assert.AreSame(texture, camera.targetTexture);
                    Assert.AreEqual(position, camera.transform.position);
                    Assert.AreEqual(1f / 32f, view.WorldUnitsPerPixel);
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
    }
}
