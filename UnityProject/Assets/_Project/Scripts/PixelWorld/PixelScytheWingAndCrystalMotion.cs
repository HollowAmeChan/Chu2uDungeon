using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Lightweight, allocation-free, WebGL2-native 12 FPS motion controller for Mei's Signature Scythe (`MeiScythe`):
    /// 1. Gentle floating holy diamond crystal hover & shimmer roll above the scythe collar.
    /// 2. Soft 12 FPS butterfly wing-flutter breathing on upper, lower, and petal wings.
    /// </summary>
    [DefaultExecutionOrder(44)]
    public sealed class PixelScytheWingAndCrystalMotion : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Transform crystalsRoot;
        [SerializeField] private Transform wingUpper;
        [SerializeField] private Transform wingLower;
        [SerializeField] private Transform wingPetal;

        [Header("Floating Crystals")]
        [Range(0f, 0.06f)] [SerializeField] private float crystalHoverAmpY = 0.018f;
        [Range(0f, 15f)] [SerializeField] private float crystalRollDeg = 4.5f;
        [Range(0.5f, 6f)] [SerializeField] private float crystalSpeed = 1.9f;

        [Header("Butterfly Wing Flutter Breathing")]
        [Range(0f, 25f)] [SerializeField] private float wingFlapYawDeg = 11f;
        [Range(0f, 12f)] [SerializeField] private float wingFlapRollDeg = 4.5f;
        [Range(0.5f, 8f)] [SerializeField] private float wingFlapSpeed = 2.6f;
        [SerializeField] private float phaseOffset = 0.25f;

        [Header("12 FPS Pixel Clock")]
        [SerializeField] private bool quantizeTo12Fps = true;
        public ActorAnimationClock clock = new ActorAnimationClock();

        private Vector3 _baseCrystalsPos;
        private Quaternion _baseCrystalsRot = Quaternion.identity;
        private Quaternion _baseWingUpperRot = Quaternion.identity;
        private Quaternion _baseWingLowerRot = Quaternion.identity;
        private Vector3 _baseWingPetalPos;
        private Quaternion _baseWingPetalRot = Quaternion.identity;
        private float _simTime;
        private int _lastCommittedFrame = int.MinValue;
        private bool _initialized;
        private bool _hasWrittenPose;

        public void Configure(
            Transform crystals,
            Transform upperWing,
            Transform lowerWing,
            Transform petalWing,
            float hoverAmpY = 0.018f,
            float rollDeg = 4.5f,
            float flapYaw = 11f,
            float flapRoll = 4.5f,
            float flapSpeed = 2.6f,
            float phase = 0.25f)
        {
            crystalsRoot = crystals;
            wingUpper = upperWing;
            wingLower = lowerWing;
            wingPetal = petalWing;
            crystalHoverAmpY = Mathf.Clamp(hoverAmpY, 0f, 0.06f);
            crystalRollDeg = Mathf.Clamp(rollDeg, 0f, 15f);
            wingFlapYawDeg = Mathf.Clamp(flapYaw, 0f, 25f);
            wingFlapRollDeg = Mathf.Clamp(flapRoll, 0f, 12f);
            wingFlapSpeed = Mathf.Clamp(flapSpeed, 0.5f, 8f);
            phaseOffset = phase;
            _initialized = false;
            EnsureInitialized();
        }

        public void ResetState()
        {
            if (_initialized)
            {
                if (crystalsRoot != null)
                {
                    crystalsRoot.localPosition = _baseCrystalsPos;
                    crystalsRoot.localRotation = _baseCrystalsRot;
                }
                if (wingUpper != null) wingUpper.localRotation = _baseWingUpperRot;
                if (wingLower != null) wingLower.localRotation = _baseWingLowerRot;
                if (wingPetal != null)
                {
                    wingPetal.localPosition = _baseWingPetalPos;
                    wingPetal.localRotation = _baseWingPetalRot;
                }
            }
            _initialized = false;
            EnsureInitialized();
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            ResetState();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            StepMotion(dt, Time.time);
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            if (crystalsRoot != null)
            {
                _baseCrystalsPos = crystalsRoot.localPosition;
                _baseCrystalsRot = crystalsRoot.localRotation;
            }
            if (wingUpper != null) _baseWingUpperRot = wingUpper.localRotation;
            if (wingLower != null) _baseWingLowerRot = wingLower.localRotation;
            if (wingPetal != null)
            {
                _baseWingPetalPos = wingPetal.localPosition;
                _baseWingPetalRot = wingPetal.localRotation;
            }
            _simTime = 0f;
            _lastCommittedFrame = int.MinValue;
            _hasWrittenPose = false;
            _initialized = true;
        }

        public void StepMotion(float dt, float sampleTime)
        {
            EnsureInitialized();
            _simTime += Mathf.Clamp(dt, 0.0001f, 0.05f);

            bool shouldCommit = !quantizeTo12Fps || clock.timeMode == PixelTimeMode.Continuous || clock.fps <= 0;
            if (!shouldCommit)
            {
                clock.Advance(sampleTime);
                int frame = clock.FrameIndex;
                if (frame != _lastCommittedFrame)
                {
                    _lastCommittedFrame = frame;
                    shouldCommit = true;
                }
            }

            if (!shouldCommit && _hasWrittenPose) return;
            _hasWrittenPose = true;

            float tc = _simTime * crystalSpeed + phaseOffset;
            if (crystalsRoot != null)
            {
                float dy = Mathf.Sin(tc) * crystalHoverAmpY;
                float dx = Mathf.Cos(tc * 0.72f) * (crystalHoverAmpY * 0.28f);
                crystalsRoot.localPosition = _baseCrystalsPos + new Vector3(dx, dy, 0f);
                crystalsRoot.localRotation = _baseCrystalsRot * Quaternion.Euler(0f, Mathf.Sin(tc * 0.65f) * (crystalRollDeg * 0.8f), Mathf.Cos(tc * 0.85f) * crystalRollDeg);
            }

            float tw = _simTime * wingFlapSpeed + phaseOffset;
            if (wingUpper != null)
            {
                float sU = Mathf.Sin(tw);
                wingUpper.localRotation = _baseWingUpperRot * Quaternion.Euler(0f, sU * wingFlapYawDeg, sU * wingFlapRollDeg);
            }
            if (wingLower != null)
            {
                float sL = Mathf.Sin(tw - 0.55f);
                wingLower.localRotation = _baseWingLowerRot * Quaternion.Euler(0f, sL * (wingFlapYawDeg * 0.82f), sL * (wingFlapRollDeg * 0.90f));
            }
            if (wingPetal != null)
            {
                float sP = Mathf.Sin(tw - 1.15f);
                wingPetal.localPosition = _baseWingPetalPos + new Vector3(0f, Mathf.Cos(tw * 0.9f) * 0.010f, 0f);
                wingPetal.localRotation = _baseWingPetalRot * Quaternion.Euler(0f, sP * (wingFlapYawDeg * 1.10f), sP * (wingFlapRollDeg * 1.15f));
            }
        }
    }
}
