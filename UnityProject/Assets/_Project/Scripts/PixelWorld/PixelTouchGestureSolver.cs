using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public static class PixelWebViewportBridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int Chu2uGetCssViewportWidth();

        [DllImport("__Internal")]
        private static extern int Chu2uGetCssViewportHeight();

        [DllImport("__Internal")]
        private static extern int Chu2uHasCoarsePointer();
#endif

        public static void GetLogicalViewport(out int width, out int height, out bool hasCoarsePointer)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            int cw = Chu2uGetCssViewportWidth();
            int ch = Chu2uGetCssViewportHeight();
            width = cw > 0 ? cw : Mathf.Max(1, Screen.width);
            height = ch > 0 ? ch : Mathf.Max(1, Screen.height);
            hasCoarsePointer = Chu2uHasCoarsePointer() != 0;
#else
            width = Mathf.Max(1, Screen.width);
            height = Mathf.Max(1, Screen.height);
            hasCoarsePointer = false;
#endif
        }
    }
    public enum PixelResponsiveLayoutMode
    {
        Desktop = 0,
        MobilePortrait = 1,
        MobileLandscape = 2
    }

    public enum PixelLayoutModePreference
    {
        Auto = 0,
        ForceDesktop = 1,
        ForceMobile = 2
    }

    public enum PixelSingleFingerAction
    {
        Pan = 0,
        Orbit = 1,
        Disabled = 2
    }

    public struct PixelTouchSample
    {
        public int id;
        public Vector2 position;
        public Vector2 delta;
    }

    public struct PixelGestureOutput
    {
        public Vector3 panWorldDelta;
        public float yawDeltaDeg;
        public float zoomMultiplier;
        public bool resetViewRequested;
        public int activeTouchCount;
    }

    public static class PixelResponsiveLayoutDetector
    {
        public const int CompactLandscapeMaxShortSidePx = 540;
        public const int TouchLandscapeMaxShortSidePx = 680;

        public static PixelResponsiveLayoutMode Detect(
            int screenWidth,
            int screenHeight,
            bool isMobilePlatform,
            bool hasSeenTouch,
            PixelLayoutModePreference preference = PixelLayoutModePreference.Auto)
        {
            int w = Mathf.Max(1, screenWidth);
            int h = Mathf.Max(1, screenHeight);
            bool portrait = w < h;

            if (preference == PixelLayoutModePreference.ForceDesktop)
                return PixelResponsiveLayoutMode.Desktop;

            if (preference == PixelLayoutModePreference.ForceMobile)
                return portrait ? PixelResponsiveLayoutMode.MobilePortrait : PixelResponsiveLayoutMode.MobileLandscape;

            if (portrait)
                return PixelResponsiveLayoutMode.MobilePortrait;

            int shortSide = Mathf.Min(w, h);
            if (isMobilePlatform || shortSide <= CompactLandscapeMaxShortSidePx)
                return PixelResponsiveLayoutMode.MobileLandscape;

            if (hasSeenTouch && shortSide <= TouchLandscapeMaxShortSidePx)
                return PixelResponsiveLayoutMode.MobileLandscape;

            return PixelResponsiveLayoutMode.Desktop;
        }

        public static bool IsMobile(PixelResponsiveLayoutMode mode)
            => mode != PixelResponsiveLayoutMode.Desktop;
    }

    /// <summary>
    /// Stateless-friendly multi-touch camera gesture solver for PixelStabilityLab:
    /// - Single-finger pan (ground-locked world delta) or orbit (Theater turntable)
    /// - Two-finger pinch zoom, twist yaw orbit, and midpoint pan
    /// - Two-finger quick tap to reset view
    /// - Finger-count transition guards to eliminate sudden camera jumps when lifting one finger
    /// </summary>
    public sealed class PixelTouchGestureSolver
    {
        public const float TwoFingerTapMaxDurationSec = 0.28f;
        public const float TwoFingerTapMaxTravelPx = 26f;
        public const float MinPinchDistancePx = 18f;
        public const float TwistDeadzoneDeg = 0.25f;

        int _prevCount;
        int _prevSingleId = int.MinValue;
        Vector2 _prevSinglePos;

        int _prevTwoId0 = int.MinValue;
        int _prevTwoId1 = int.MinValue;
        Vector2 _prevTwoMid;
        float _prevTwoDist;
        float _prevTwoAngle;

        bool _twoFingerCandidate;
        float _twoFingerStartTime;
        float _twoFingerAccumTravelPx;
        Vector2 _twoFingerStartP0;
        Vector2 _twoFingerStartP1;

        public void Reset()
        {
            _prevCount = 0;
            _prevSingleId = int.MinValue;
            _prevTwoId0 = int.MinValue;
            _prevTwoId1 = int.MinValue;
            _twoFingerCandidate = false;
            _twoFingerAccumTravelPx = 0f;
        }

        public PixelGestureOutput Evaluate(
            IReadOnlyList<PixelTouchSample> touches,
            PixelSingleFingerAction singleFingerAction,
            Vector3 cameraForward,
            Vector3 cameraRight,
            float cameraPitchDeg,
            float worldUnitsPerPixel,
            Vector2 visiblePixels,
            Vector2 displayRectPixels,
            float screenWidthPx,
            float currentTime)
        {
            var output = new PixelGestureOutput
            {
                zoomMultiplier = 1f,
                activeTouchCount = touches != null ? touches.Count : 0
            };

            if (touches == null || touches.Count == 0)
            {
                if (_twoFingerCandidate &&
                    (currentTime - _twoFingerStartTime) <= TwoFingerTapMaxDurationSec &&
                    _twoFingerAccumTravelPx <= TwoFingerTapMaxTravelPx)
                {
                    output.resetViewRequested = true;
                }
                Reset();
                return output;
            }

            if (touches.Count == 1)
            {
                var t = touches[0];
                // Coming down from a 2-finger gesture: re-anchor cleanly without emitting a jump delta.
                int wasCount = _prevCount;
                if (wasCount >= 2 || wasCount == 0 || _prevSingleId != t.id)
                {
                    _prevCount = 1;
                    _prevSingleId = t.id;
                    _prevSinglePos = t.position;
                    // Keep _twoFingerCandidate alive for brief stagger lift (<280ms) if travel stayed tiny.
                    if (wasCount < 2)
                        _twoFingerCandidate = false;
                    return output;
                }

                Vector2 frameDelta = t.position - _prevSinglePos;
                _prevSinglePos = t.position;
                if (_twoFingerCandidate)
                    _twoFingerAccumTravelPx += frameDelta.magnitude;

                if (singleFingerAction == PixelSingleFingerAction.Pan)
                {
                    output.panWorldDelta = ComputeGroundPanWorldDelta(
                        frameDelta,
                        cameraForward,
                        cameraRight,
                        cameraPitchDeg,
                        worldUnitsPerPixel,
                        visiblePixels,
                        displayRectPixels);
                }
                else if (singleFingerAction == PixelSingleFingerAction.Orbit)
                {
                    float widthNorm = Mathf.Max(320f, screenWidthPx);
                    output.yawDeltaDeg = frameDelta.x * (240f / widthNorm);
                }

                return output;
            }

            // Two or more fingers: use the first two active fingers.
            var p0 = touches[0];
            var p1 = touches[1];
            Vector2 mid = (p0.position + p1.position) * 0.5f;
            Vector2 vec = p1.position - p0.position;
            float dist = vec.magnitude;
            float angle = Mathf.Atan2(vec.y, vec.x) * Mathf.Rad2Deg;

            bool samePair = _prevCount >= 2 && _prevTwoId0 == p0.id && _prevTwoId1 == p1.id;
            if (!samePair)
            {
                _prevCount = 2;
                _prevTwoId0 = p0.id;
                _prevTwoId1 = p1.id;
                _prevTwoMid = mid;
                _prevTwoDist = dist;
                _prevTwoAngle = angle;

                _twoFingerCandidate = true;
                _twoFingerStartTime = currentTime;
                _twoFingerAccumTravelPx = 0f;
                _twoFingerStartP0 = p0.position;
                _twoFingerStartP1 = p1.position;
                return output;
            }

            Vector2 midDelta = mid - _prevTwoMid;
            float travel0 = (p0.position - _twoFingerStartP0).magnitude;
            float travel1 = (p1.position - _twoFingerStartP1).magnitude;
            _twoFingerAccumTravelPx = Mathf.Max(_twoFingerAccumTravelPx, Mathf.Max(travel0, travel1));

            // 1. Pinch zoom
            if (_prevTwoDist >= MinPinchDistancePx && dist >= MinPinchDistancePx)
            {
                float ratio = dist / _prevTwoDist;
                output.zoomMultiplier = Mathf.Clamp(ratio, 0.72f, 1.38f);
            }

            // 2. Twist yaw orbit
            if (_prevTwoDist >= MinPinchDistancePx && dist >= MinPinchDistancePx)
            {
                float dAngle = Mathf.DeltaAngle(_prevTwoAngle, angle);
                if (Mathf.Abs(dAngle) > TwistDeadzoneDeg)
                    output.yawDeltaDeg = -dAngle * 0.95f;
            }

            // 3. Two-finger midpoint pan (keeps map/sandbox feeling super natural while pinching)
            if (singleFingerAction != PixelSingleFingerAction.Orbit && midDelta.sqrMagnitude > 0.0001f)
            {
                output.panWorldDelta = ComputeGroundPanWorldDelta(
                    midDelta,
                    cameraForward,
                    cameraRight,
                    cameraPitchDeg,
                    worldUnitsPerPixel,
                    visiblePixels,
                    displayRectPixels);
            }

            _prevTwoMid = mid;
            _prevTwoDist = dist;
            _prevTwoAngle = angle;
            return output;
        }

        public static Vector3 ComputeGroundPanWorldDelta(
            Vector2 screenDeltaPx,
            Vector3 cameraForward,
            Vector3 cameraRight,
            float cameraPitchDeg,
            float worldUnitsPerPixel,
            Vector2 visiblePixels,
            Vector2 displayRectPixels)
        {
            if (screenDeltaPx.sqrMagnitude <= 1e-8f)
                return Vector3.zero;

            float rectW = Mathf.Max(1f, displayRectPixels.x);
            float rectH = Mathf.Max(1f, displayRectPixels.y);
            float unitsPerPx = worldUnitsPerPixel > 1e-5f ? worldUnitsPerPixel : (1f / PixelGrid.WorldPixelsPerMeter);

            float worldVisibleW = Mathf.Max(0.1f, visiblePixels.x) * unitsPerPx;
            float worldVisibleH = Mathf.Max(0.1f, visiblePixels.y) * unitsPerPx;

            float worldPerDisplayPxX = worldVisibleW / rectW;
            float pitchSin = Mathf.Clamp(Mathf.Sin(Mathf.Clamp(cameraPitchDeg, 12f, 85f) * Mathf.Deg2Rad), 0.35f, 1f);
            float worldPerDisplayPxY = worldVisibleH / (rectH * pitchSin);

            Vector3 flatRight = new Vector3(cameraRight.x, 0f, cameraRight.z);
            if (flatRight.sqrMagnitude < 1e-5f) flatRight = Vector3.right;
            else flatRight.Normalize();

            Vector3 flatForward = new Vector3(cameraForward.x, 0f, cameraForward.z);
            if (flatForward.sqrMagnitude < 1e-5f) flatForward = Vector3.forward;
            else flatForward.Normalize();

            return -flatRight * (screenDeltaPx.x * worldPerDisplayPxX)
                   - flatForward * (screenDeltaPx.y * worldPerDisplayPxY);
        }
    }
}
