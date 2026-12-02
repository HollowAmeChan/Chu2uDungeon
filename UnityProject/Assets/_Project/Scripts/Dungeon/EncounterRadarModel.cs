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

        private readonly int _minStepDelta;
        private readonly int _maxStepDelta;
        private readonly Func<int, int, int> _rngRange;

        public int DangerValue { get; private set; }
        public int EncounterCount { get; private set; }
        public float NormalizedFill => Math.Clamp(DangerValue / (float)TriggerThreshold, 0f, 1f);

        public EncounterDangerTier CurrentTier
        {
            get
            {
                if (DangerValue >= DangerThreshold) return EncounterDangerTier.DangerRed;
                if (DangerValue >= CautionThreshold) return EncounterDangerTier.CautionYellow;
                return EncounterDangerTier.SafeGreen;
            }
        }

        public event Action<EncounterDangerTier, int> OnRadarUpdated;
        public event Action<int> OnEncounterTriggered;

        public EncounterRadarModel(int minStepDelta = 8, int maxStepDelta = 14, Func<int, int, int> rngInclusive = null)
        {
            _minStepDelta = Math.Max(1, minStepDelta);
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
        /// Advances the radar by one valid movement step. Returns true when an encounter triggers
        /// (at which point the radar resets cleanly to SafeGreen).
        /// </summary>
        public bool AdvanceStep()
        {
            int delta = _rngRange(_minStepDelta, _maxStepDelta);
            DangerValue += Math.Max(1, delta);

            if (DangerValue >= TriggerThreshold)
            {
                EncounterCount++;
                DangerValue = 0;
                OnRadarUpdated?.Invoke(CurrentTier, DangerValue);
                OnEncounterTriggered?.Invoke(EncounterCount);
                return true;
            }

            OnRadarUpdated?.Invoke(CurrentTier, DangerValue);
            return false;
        }

        public void Reset()
        {
            DangerValue = 0;
            OnRadarUpdated?.Invoke(CurrentTier, DangerValue);
        }
    }
}
