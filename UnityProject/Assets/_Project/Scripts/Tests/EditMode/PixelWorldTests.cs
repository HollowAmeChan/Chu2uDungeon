using NUnit.Framework;
using UnityEngine;
using Chu2uDungeon.PixelWorld;

namespace Chu2uDungeon.Tests.EditMode
{
    public class PixelWorldTests
    {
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
