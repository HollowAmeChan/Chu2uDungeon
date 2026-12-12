using Chu2uDungeon.PixelWorld;
using NUnit.Framework;
using UnityEngine;

namespace Chu2uDungeon.Tests.EditMode
{
    public class PixelMobileTouchTests
    {
        [Test]
        public void ResponsiveDetectorDistinguishesDesktopPortraitAndLandscape()
        {
            Assert.AreEqual(
                PixelResponsiveLayoutMode.Desktop,
                PixelResponsiveLayoutDetector.Detect(1280, 720, isMobilePlatform: false, hasSeenTouch: false));

            // Desktop touchscreen laptops at 1280x720 must remain Desktop (never regress to MobileLandscape)
            Assert.AreEqual(
                PixelResponsiveLayoutMode.Desktop,
                PixelResponsiveLayoutDetector.Detect(1280, 720, isMobilePlatform: false, hasSeenTouch: true));

            Assert.AreEqual(
                PixelResponsiveLayoutMode.MobilePortrait,
                PixelResponsiveLayoutDetector.Detect(390, 844, isMobilePlatform: false, hasSeenTouch: false));

            Assert.AreEqual(
                PixelResponsiveLayoutMode.MobilePortrait,
                PixelResponsiveLayoutDetector.Detect(780, 1688, isMobilePlatform: true, hasSeenTouch: true));

            Assert.AreEqual(
                PixelResponsiveLayoutMode.MobileLandscape,
                PixelResponsiveLayoutDetector.Detect(844, 390, isMobilePlatform: false, hasSeenTouch: false));

            Assert.AreEqual(
                PixelResponsiveLayoutMode.MobileLandscape,
                PixelResponsiveLayoutDetector.Detect(1688, 780, isMobilePlatform: true, hasSeenTouch: true));

            Assert.AreEqual(
                PixelResponsiveLayoutMode.Desktop,
                PixelResponsiveLayoutDetector.Detect(390, 844, isMobilePlatform: true, hasSeenTouch: true, PixelLayoutModePreference.ForceDesktop));

            Assert.AreEqual(
                PixelResponsiveLayoutMode.MobileLandscape,
                PixelResponsiveLayoutDetector.Detect(1280, 720, isMobilePlatform: false, hasSeenTouch: false, PixelLayoutModePreference.ForceMobile));
        }

        [TestCase(390f / 844f, 0.58f, 2.0f, 0.58f)]
        [TestCase(390f / 844f, 0.58f, 2.0f, 1.0f)]
        [TestCase(390f / 844f, 0.58f, 2.0f, 2.0f)]
        [TestCase(844f / 390f, 0.65f, 2.0f, 1.0f)]
        public void AdaptivePixelViewportLocks53PxPerMeterAndRetainsGuardPixels(float aspect, float minZoom, float maxZoom, float zoom)
        {
            var vp = new PixelViewport(596, aspect, zoom, minZoom, maxZoom);
            Assert.That(2f * vp.HalfHeight / vp.Buffer.y, Is.EqualTo(1f / 53f).Within(1e-6f));
            Assert.That(vp.Origin.x, Is.GreaterThanOrEqualTo(PixelGrid.Overscan - 0.001f));
            Assert.That(vp.Origin.y, Is.GreaterThanOrEqualTo(PixelGrid.Overscan - 0.001f));
            Assert.That(vp.Origin.x + vp.Visible.x, Is.LessThanOrEqualTo(vp.Buffer.x - PixelGrid.Overscan + 0.001f));
            Assert.That(vp.Origin.y + vp.Visible.y, Is.LessThanOrEqualTo(vp.Buffer.y - PixelGrid.Overscan + 0.001f));
            Assert.That(vp.Visible.x / vp.Visible.y, Is.EqualTo(aspect).Within(1e-4f));
        }

        [Test]
        public void SingleFingerPanProducesGroundLockedOppositeWorldMovement()
        {
            var solver = new PixelTouchGestureSolver();
            var camRot = Quaternion.Euler(34f, 0f, 0f);
            Vector3 fwd = camRot * Vector3.forward;
            Vector3 right = camRot * Vector3.right;
            Vector2 vis = new Vector2(530f, 596f);
            Vector2 rect = new Vector2(390f, 844f);
            float units = 1f / 53f;

            // Touch down: anchor frame must emit zero delta
            var f0 = solver.Evaluate(
                new[] { new PixelTouchSample { id = 1, position = new Vector2(200f, 400f) } },
                PixelSingleFingerAction.Pan, fwd, right, 34f, units, vis, rect, 390f, 1.0f);
            Assert.AreEqual(Vector3.zero, f0.panWorldDelta);

            // Drag finger right (+39px = 10% of display width) -> camera focus moves left by 10% of visible world width (1.0m)
            var f1 = solver.Evaluate(
                new[] { new PixelTouchSample { id = 1, position = new Vector2(239f, 400f) } },
                PixelSingleFingerAction.Pan, fwd, right, 34f, units, vis, rect, 390f, 1.02f);
            Assert.That(f1.panWorldDelta.x, Is.EqualTo(-1.0f).Within(0.01f));
            Assert.That(f1.panWorldDelta.y, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(f1.panWorldDelta.z, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void TheaterSingleFingerOrbitRotatesYawWithoutPanning()
        {
            var solver = new PixelTouchGestureSolver();
            var f0 = solver.Evaluate(
                new[] { new PixelTouchSample { id = 1, position = new Vector2(100f, 300f) } },
                PixelSingleFingerAction.Orbit, Vector3.forward, Vector3.right, 26f, 1f / 53f,
                new Vector2(300f, 596f), new Vector2(390f, 844f), 390f, 1.0f);
            Assert.AreEqual(0f, f0.yawDeltaDeg);

            var f1 = solver.Evaluate(
                new[] { new PixelTouchSample { id = 1, position = new Vector2(195f, 300f) } },
                PixelSingleFingerAction.Orbit, Vector3.forward, Vector3.right, 26f, 1f / 53f,
                new Vector2(300f, 596f), new Vector2(390f, 844f), 390f, 1.02f);
            Assert.That(f1.yawDeltaDeg, Is.GreaterThan(50f));
            Assert.AreEqual(Vector3.zero, f1.panWorldDelta);
        }

        [Test]
        public void TwoFingerPinchTwistAndLiftGuardWorkCleanly()
        {
            var solver = new PixelTouchGestureSolver();
            Vector2 vis = new Vector2(300f, 596f);
            Vector2 rect = new Vector2(390f, 844f);

            // Frame 0: 2 fingers 100px apart horizontally
            solver.Evaluate(
                new[]
                {
                    new PixelTouchSample { id = 1, position = new Vector2(150f, 400f) },
                    new PixelTouchSample { id = 2, position = new Vector2(250f, 400f) }
                },
                PixelSingleFingerAction.Pan, Vector3.forward, Vector3.right, 34f, 1f / 53f, vis, rect, 390f, 2.0f);

            // Frame 1: spread to 120px apart (1.2x pinch zoom)
            var f1 = solver.Evaluate(
                new[]
                {
                    new PixelTouchSample { id = 1, position = new Vector2(140f, 400f) },
                    new PixelTouchSample { id = 2, position = new Vector2(260f, 400f) }
                },
                PixelSingleFingerAction.Pan, Vector3.forward, Vector3.right, 34f, 1f / 53f, vis, rect, 390f, 2.03f);
            Assert.That(f1.zoomMultiplier, Is.EqualTo(1.2f).Within(0.005f));

            // Frame 2: lift finger 2 -> transition guard MUST emit zero pan jump on remaining finger 1
            var f2 = solver.Evaluate(
                new[]
                {
                    new PixelTouchSample { id = 1, position = new Vector2(140f, 400f) }
                },
                PixelSingleFingerAction.Pan, Vector3.forward, Vector3.right, 34f, 1f / 53f, vis, rect, 390f, 2.05f);
            Assert.AreEqual(Vector3.zero, f2.panWorldDelta);
            Assert.AreEqual(1f, f2.zoomMultiplier);
        }

        [Test]
        public void QuickTwoFingerTapTriggersResetViewRequest()
        {
            var solver = new PixelTouchGestureSolver();
            Vector2 vis = new Vector2(300f, 596f);
            Vector2 rect = new Vector2(390f, 844f);

            solver.Evaluate(
                new[]
                {
                    new PixelTouchSample { id = 1, position = new Vector2(150f, 400f) },
                    new PixelTouchSample { id = 2, position = new Vector2(250f, 400f) }
                },
                PixelSingleFingerAction.Pan, Vector3.forward, Vector3.right, 34f, 1f / 53f, vis, rect, 390f, 5.00f);

            // Slight stagger lift of finger 2
            solver.Evaluate(
                new[] { new PixelTouchSample { id = 1, position = new Vector2(152f, 401f) } },
                PixelSingleFingerAction.Pan, Vector3.forward, Vector3.right, 34f, 1f / 53f, vis, rect, 390f, 5.10f);

            // All fingers lifted within 0.28s and < 26px travel -> reset view!
            var released = solver.Evaluate(
                System.Array.Empty<PixelTouchSample>(),
                PixelSingleFingerAction.Pan, Vector3.forward, Vector3.right, 34f, 1f / 53f, vis, rect, 390f, 5.14f);
            Assert.IsTrue(released.resetViewRequested);
        }

        [Test]
        public void ShiftWasdBoostsKeyboardCameraPanSpeed()
        {
            Assert.AreEqual(3f, PixelCameraDirector.ComputeKeyboardPanSpeed(3f, 7f, shiftHeld: false));
            Assert.AreEqual(21f, PixelCameraDirector.ComputeKeyboardPanSpeed(3f, 7f, shiftHeld: true));
            Assert.AreEqual(3f, PixelCameraDirector.ComputeKeyboardPanSpeed(3f, 0.5f, shiftHeld: true));
        }
    }
}
