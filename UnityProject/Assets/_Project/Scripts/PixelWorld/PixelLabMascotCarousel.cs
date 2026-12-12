using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum MascotLabDisplayMode
    {
        StaticPose = 0,
        AutoCarousel = 1
    }

    /// <summary>
    /// Drives Zone 2 dual-copy fan/monster exhibition via ISandboxMascotRig:
    /// - StaticPose: locks onto the species' static ExpressionOnly pose for clean silhouette/color inspection.
    /// - AutoCarousel: automatically cycles through every animated motion, expression, and signature FX
    ///   while clamping local XZ locomotion drift so adjacent variants never overlap.
    /// </summary>
    [DefaultExecutionOrder(80)]
    public sealed class PixelLabMascotCarousel : MonoBehaviour
    {
        public MascotLabDisplayMode displayMode = MascotLabDisplayMode.AutoCarousel;
        public float motionCycleSeconds = 2.6f;
        public float phaseOffset = 0f;
        public float maxLocalDriftRadius = 0.36f;
        public bool cycleExpressionsWithMotion = true;
        public bool paused = false;

        private ISandboxMascotRig _rig;
        private readonly List<int> _animatedMotionIndices = new List<int>();
        private string[] _motionLabels = Array.Empty<string>();
        private string[] _expressionLabels = Array.Empty<string>();
        private int _staticMotionIndex = -1;
        private int _currentStep = 0;
        private float _elapsedInStep = 0f;
        private bool _initialized;

        public bool IsCarousel => displayMode == MascotLabDisplayMode.AutoCarousel;
        public bool IsPaused => paused;
        public int CurrentStepIndex => _currentStep;
        public int AnimatedMotionCount => _animatedMotionIndices.Count;

        public string CurrentMotionLabel
        {
            get
            {
                EnsureInitialized();
                if (!IsCarousel)
                    return "静置对照";
                if (_rig == null || _motionLabels.Length == 0)
                    return "轮播中";
                int idx = Mathf.Clamp(_rig.ActiveMotionIndex, 0, _motionLabels.Length - 1);
                return $"{_motionLabels[idx]} ({_currentStep + 1}/{Mathf.Max(1, _animatedMotionIndices.Count)})";
            }
        }

        public string CurrentExpressionLabel
        {
            get
            {
                EnsureInitialized();
                if (_rig == null || _expressionLabels.Length == 0)
                    return "默认";
                int idx = Mathf.Clamp(_rig.ActiveExpressionIndex, 0, _expressionLabels.Length - 1);
                return _expressionLabels[idx];
            }
        }

        private void Start()
        {
            EnsureInitialized();
            ApplyCurrentState();
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _rig = GetComponent<ISandboxMascotRig>() ?? GetComponentInChildren<ISandboxMascotRig>(true);
            if (_rig == null) return;

            _rig.SyncOriginLocalPosition(Vector3.zero);
            _motionLabels = _rig.GetMotionLabels() ?? Array.Empty<string>();
            _expressionLabels = _rig.GetExpressionLabels() ?? Array.Empty<string>();

            _staticMotionIndex = FindStaticExpressionOnlyIndex(_motionLabels);
            _animatedMotionIndices.Clear();

            var axolotl = GetComponent<PinkAxolotlPixelMotion>() ?? GetComponentInChildren<PinkAxolotlPixelMotion>(true);
            bool hasEggRig = axolotl != null && axolotl.eggTopLidPivot != null;

            for (int i = 0; i < _motionLabels.Length; i++)
            {
                if (i == _staticMotionIndex && _motionLabels.Length > 1)
                    continue;
                if (axolotl != null && !hasEggRig && i == (int)PinkAxolotlPixelMotion.MotionType.HatchingEgg)
                    continue;
                _animatedMotionIndices.Add(i);
            }

            if (_animatedMotionIndices.Count == 0 && _motionLabels.Length > 0)
                _animatedMotionIndices.Add(0);

            if (IsCarousel && _animatedMotionIndices.Count > 0)
            {
                float safePeriod = Mathf.Max(0.8f, motionCycleSeconds);
                int startStep = Mathf.Abs(Mathf.FloorToInt(phaseOffset / safePeriod)) % _animatedMotionIndices.Count;
                _currentStep = hasEggRig ? FindEggStepOrDefault(startStep) : startStep;
                _elapsedInStep = Mathf.Repeat(Mathf.Max(0f, phaseOffset), safePeriod);
            }
        }

        private int FindEggStepOrDefault(int fallback)
        {
            int idx = _animatedMotionIndices.IndexOf((int)PinkAxolotlPixelMotion.MotionType.HatchingEgg);
            return idx >= 0 ? idx : fallback;
        }

        private static int FindStaticExpressionOnlyIndex(string[] labels)
        {
            if (labels == null || labels.Length == 0) return 0;
            for (int i = labels.Length - 1; i >= 0; i--)
            {
                if (!string.IsNullOrEmpty(labels[i]) &&
                    (labels[i].Contains("仅表情") || labels[i].IndexOf("ExpressionOnly", StringComparison.OrdinalIgnoreCase) >= 0))
                    return i;
            }
            return labels.Length - 1;
        }

        private void Update()
        {
            EnsureInitialized();
            if (_rig == null || !IsCarousel || paused || _animatedMotionIndices.Count <= 1)
                return;

            float safePeriod = Mathf.Max(0.8f, motionCycleSeconds);
            _elapsedInStep += Time.deltaTime;
            if (_elapsedInStep >= safePeriod)
            {
                _elapsedInStep -= safePeriod;
                StepCarousel(1);
            }
        }

        private void LateUpdate()
        {
            if (_rig == null) return;

            var rigComp = _rig as Component;
            if (rigComp == null) return;

            if (!IsCarousel)
            {
                // Keep static copy strictly anchored at its slot center
                rigComp.transform.localPosition = Vector3.zero;
                return;
            }

            if (maxLocalDriftRadius > 0.01f)
            {
                Vector3 lp = rigComp.transform.localPosition;
                Vector2 xz = new Vector2(lp.x, lp.z);
                float mag = xz.magnitude;
                if (mag > maxLocalDriftRadius)
                {
                    xz *= (maxLocalDriftRadius / mag);
                    rigComp.transform.localPosition = new Vector3(xz.x, lp.y, xz.y);
                }
            }
        }

        public void SetPaused(bool isPaused)
        {
            paused = isPaused;
        }

        public void StepCarousel(int delta)
        {
            EnsureInitialized();
            if (_rig == null || !IsCarousel || _animatedMotionIndices.Count == 0)
                return;

            int count = _animatedMotionIndices.Count;
            _currentStep = ((_currentStep + delta) % count + count) % count;
            _elapsedInStep = 0f;
            ApplyCurrentState();
        }

        public void ApplyCurrentState()
        {
            EnsureInitialized();
            if (_rig == null) return;

            if (!IsCarousel)
            {
                _rig.SetMotionIndex(Mathf.Max(0, _staticMotionIndex));
                _rig.SetExpressionOverride(-1);
                // Keep special FX quiet on static inspection copy (without touching CosmicCat solid/jelly ToggleA!)
                if (!string.Equals(_rig.MascotSpeciesId, "CosmicCat", StringComparison.Ordinal) && _rig.HasSpecialToggleA)
                    _rig.SetSpecialToggleA(false);
                if (string.Equals(_rig.MascotSpeciesId, "CosmicCat", StringComparison.Ordinal) && _rig.HasSpecialToggleB)
                    _rig.SetSpecialToggleB(false);
                return;
            }

            if (_animatedMotionIndices.Count == 0)
                return;

            int motionIdx = _animatedMotionIndices[_currentStep % _animatedMotionIndices.Count];
            _rig.SetMotionIndex(motionIdx);

            if (cycleExpressionsWithMotion && _expressionLabels.Length > 0)
            {
                int exprIdx = _currentStep % _expressionLabels.Length;
                _rig.SetExpressionOverride(exprIdx);
            }

            // Toggle species emotion FX periodically so signature VFX are visible without altering solid/jelly materials
            if (string.Equals(_rig.MascotSpeciesId, "CosmicCat", StringComparison.Ordinal))
            {
                if (_rig.HasSpecialToggleB)
                    _rig.SetSpecialToggleB(motionIdx == (int)CosmicCatPixelMotion.MotionType.RadioWaveBroadcast);
            }
            else if (_rig.HasSpecialToggleA)
            {
                _rig.SetSpecialToggleA((_currentStep % 2) == 1);
            }
        }
    }
}
