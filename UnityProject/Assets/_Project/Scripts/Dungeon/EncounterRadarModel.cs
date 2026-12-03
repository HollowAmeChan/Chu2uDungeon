using System;

namespace Chu2uDungeon.Dungeon
{
    /// <summary>
    /// Classic Etrian Odyssey 3-stage encounter radar (Green -> Yellow -> Red -> Encounter!).
    /// Pure C# with injectable RNG for 100% deterministic unit testing.
    /// </summary>
    public class EncounterRadarModel
    {
        public const int CautionThreshold = 45;
        public const int DangerThreshold = 75;
        public const int TriggerThreshold = 100;

        private int _dangerLevel;
        private float _minStepDelta;
        private float _maxStepDelta;
        private float _accumulatedDanger;
        private readonly Func<int, int, int> _rngRange;

        public int DangerLevel => _dangerLevel;
        public int DangerValue => (int)Math.Min(TriggerThreshold, Math.Floor(_accumulatedDanger + 1e-4f));
        public int EncounterCount { get; private set; }
        public float NormalizedFill => Math.Clamp(_accumulatedDanger / TriggerThreshold, 0f, 1f);

        public EncounterDangerTier CurrentTier
        {
            get
            {
                int val = DangerValue;
                if (val >= DangerThreshold) return EncounterDangerTier.DangerRed;
                if (val >= CautionThreshold) return EncounterDangerTier.CautionYellow;
                return EncounterDangerTier.SafeGreen;
            }
        }

        public event Action<EncounterDangerTier, int> OnRadarUpdated;
        public event Action<int> OnEncounterTriggered;

        public EncounterRadarModel(int minStepDelta = 3, int maxStepDelta = 4, Func<int, int, int> rngInclusive = null)
        {
            _dangerLevel = 1;
            _minStepDelta = Math.Max(0f, minStepDelta);
            _maxStepDelta = Math.Max(_minStepDelta, maxStepDelta);
            if (rngInclusive != null)
            {
                _rngRange = rngInclusive;
            }
            else
            {
                var sysRng = new Random();
                _rngRange = (min, max) => sysRng.Next(min, max + 1);
            }
        }

        /// <summary>
        /// Creates a radar tuned to a floor/zone Danger Level (0..5):
        /// - Lv.0: Safe zone (never rises)
        /// - Lv.1: ~30 steps per spawn (~3.33%/step)
        /// - Lv.2: ~24 steps per spawn (~4.17%/step)
        /// - Lv.3: ~19 steps per spawn (~5.26%/step)
        /// - Lv.4: ~14 steps per spawn (~7.14%/step)
        /// - Lv.5: ~10 steps per spawn (~10.0%/step)
        /// </summary>
        public static EncounterRadarModel ForDangerLevel(int dangerLevel, Func<int, int, int> rngInclusive = null)
        {
            var radar = new EncounterRadarModel(0, 0, rngInclusive);
            radar.SetDangerLevel(dangerLevel);
            return radar;
        }

        public void SetDangerLevel(int dangerLevel)
        {
            _dangerLevel = Math.Clamp(dangerLevel, 0, 5);
            if (_dangerLevel == 0)
            {
                _minStepDelta = 0f;
                _maxStepDelta = 0f;
                return;
            }

            // Expected steps: Lv1=30, Lv2=24, Lv3=19, Lv4=14, Lv5=10 (with mild +/-15% natural variance)
            float expectedSteps = _dangerLevel switch
            {
                1 => 30f,
                2 => 24f,
                3 => 19f,
                4 => 14f,
                _ => 10f
            };
            float basePerStep = TriggerThreshold / expectedSteps;
            _minStepDelta = basePerStep * 0.85f;
            _maxStepDelta = basePerStep * 1.15f;
        }

        /// <summary>
        /// Advances the radar by one valid movement step. Returns true when an encounter triggers
        /// (at which point the radar resets cleanly to SafeGreen).
        /// </summary>
        public bool AdvanceStep()
        {
            if (_maxStepDelta <= 0.0001f)
            {
                return false;
            }

            float delta;
            if (Math.Abs(_maxStepDelta - _minStepDelta) < 0.001f)
            {
                delta = _minStepDelta;
            }
            else
            {
                // Preserve exact deterministic integer sampling when rngInclusive is injected in unit tests!
                int sample = _rngRange(0, 100);
                float t = Math.Clamp(sample / 100f, 0f, 1f);
                delta = _minStepDelta + (_maxStepDelta - _minStepDelta) * t;
            }

            _accumulatedDanger += Math.Max(0.1f, delta);

            if (_accumulatedDanger >= TriggerThreshold - 1e-4f)
            {
                EncounterCount++;
                _accumulatedDanger = 0f;
                OnRadarUpdated?.Invoke(CurrentTier, DangerValue);
                OnEncounterTriggered?.Invoke(EncounterCount);
                return true;
            }

            OnRadarUpdated?.Invoke(CurrentTier, DangerValue);
            return false;
        }

        public void Reset()
        {
            _accumulatedDanger = 0f;
            OnRadarUpdated?.Invoke(CurrentTier, DangerValue);
        }
    }
}
