using System;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public enum TheaterPhysicsTrackMode
    {
        Stationary = 0,
        ShuttleSprintStop = 1,
        ContinuousHop = 2,
        KnockbackImpulse = 3,
        Spin16Dir = 4,
        FriendsWineBounce = 5
    }

    public enum TheaterCharacterCategory
    {
        Streamer = 0,
        SpHidden = 1,
        Fan = 2
    }

    [Serializable]
    public struct TheaterCharacterEntry
    {
        public string id;
        public string displayName;
        public TheaterCharacterCategory category;
        public GameObject actor;
        public Vector3 zone1FocusPosition;
        public bool hasZone1Focus;
    }

    /// <summary>
    /// Drives the Zone4 Action & Physics Theater in PixelStabilityLab:
    /// - Data-driven scalable character registry (supports Streamers, SP Hidden characters, and Fans)
    /// - Drives 5 Layer-1 physics motion tracks (Stationary, Shuttle Sprint+Stop, Continuous Hop, Knockback Impulse, 16-Dir Rapid Turn)
    ///   to stress-test PixelSpringBone twin-tails/tails & floor collision at locked 53 px/m.
    /// </summary>
    public sealed class PixelTheaterStageController : MonoBehaviour
    {
        public TheaterCharacterEntry[] characterEntries = Array.Empty<TheaterCharacterEntry>();
        public GameObject[] characterActors = Array.Empty<GameObject>();
        public int activeCharacterIndex = 1; // Default: Chu2u (twin-tails + tail)
        public TheaterPhysicsTrackMode trackMode = TheaterPhysicsTrackMode.Stationary;

        private float _trackTime;
        private float _lastKnockbackCycle = -1f;
        private int _spinStepIndex;
        private float _spinAccum;
        private PixelSpringBone[][] _actorSprings;
        private IPixelTheaterRig[] _actorRigs;

        public int ActiveCharacterIndex => activeCharacterIndex;
        public TheaterPhysicsTrackMode TrackMode => trackMode;

        public int CharacterCount
        {
            get
            {
                EnsureCached();
                return characterEntries != null ? characterEntries.Length : 0;
            }
        }

        public string ActiveCharacterDisplayName
        {
            get
            {
                EnsureCached();
                if (characterEntries == null || activeCharacterIndex < 0 || activeCharacterIndex >= characterEntries.Length)
                    return "未选择";
                return characterEntries[activeCharacterIndex].displayName;
            }
        }

        public TheaterCharacterCategory ActiveCharacterCategory
        {
            get
            {
                EnsureCached();
                if (characterEntries == null || activeCharacterIndex < 0 || activeCharacterIndex >= characterEntries.Length)
                    return TheaterCharacterCategory.Streamer;
                return characterEntries[activeCharacterIndex].category;
            }
        }

        public static string GetCategoryLabel(TheaterCharacterCategory category)
        {
            switch (category)
            {
                case TheaterCharacterCategory.Streamer: return "主播";
                case TheaterCharacterCategory.SpHidden: return "SP隐藏";
                case TheaterCharacterCategory.Fan:      return "粉丝";
                default:                                return "其他";
            }
        }

        public TheaterCharacterEntry GetCharacterEntry(int index)
        {
            EnsureCached();
            if (characterEntries == null || index < 0 || index >= characterEntries.Length)
                return default;
            return characterEntries[index];
        }

        public void GetIndicesByCategory(int categoryFilter, System.Collections.Generic.List<int> output)
        {
            output.Clear();
            EnsureCached();
            if (characterEntries == null) return;
            for (int i = 0; i < characterEntries.Length; i++)
            {
                if (categoryFilter < 0 || (int)characterEntries[i].category == categoryFilter)
                    output.Add(i);
            }
        }

        public void SelectNextCharacter(int delta)
        {
            EnsureCached();
            if (characterEntries == null || characterEntries.Length == 0) return;
            int count = characterEntries.Length;
            int next = ((activeCharacterIndex + delta) % count + count) % count;
            SelectCharacter(next);
        }

        public IPixelTheaterRig ActiveRig
        {
            get
            {
                EnsureCached();
                if (_actorRigs == null || activeCharacterIndex < 0 || activeCharacterIndex >= _actorRigs.Length)
                    return null;
                return _actorRigs[activeCharacterIndex];
            }
        }

        private void Awake()
        {
            EnsureCached();
            SelectCharacter(activeCharacterIndex);
        }

        private static string InferDisplayName(GameObject actor, int fallbackIndex)
        {
            if (actor == null) return $"角色 {fallbackIndex + 1}";
            string n = actor.name;
            if (n.IndexOf("Komatsu", StringComparison.OrdinalIgnoreCase) >= 0) return "小松绿";
            if (n.IndexOf("Chu2u", StringComparison.OrdinalIgnoreCase) >= 0) return "羽啾";
            if (n.IndexOf("Sumire", StringComparison.OrdinalIgnoreCase) >= 0) return "枝堇";
            if (n.IndexOf("Diudiu", StringComparison.OrdinalIgnoreCase) >= 0) return "丢丢不丢丢";
            return n;
        }

        private void EnsureCached()
        {
            bool hasEntries = characterEntries != null && characterEntries.Length > 0;
            bool hasActors = characterActors != null && characterActors.Length > 0;

            if (!hasEntries && hasActors)
            {
                characterEntries = new TheaterCharacterEntry[characterActors.Length];
                for (int i = 0; i < characterActors.Length; i++)
                {
                    var go = characterActors[i];
                    characterEntries[i] = new TheaterCharacterEntry
                    {
                        id = go != null ? go.name : $"char_{i}",
                        displayName = InferDisplayName(go, i),
                        category = TheaterCharacterCategory.Streamer,
                        actor = go,
                        hasZone1Focus = false
                    };
                }
                hasEntries = true;
            }
            else if (hasEntries && (!hasActors || characterActors.Length != characterEntries.Length))
            {
                characterActors = new GameObject[characterEntries.Length];
                for (int i = 0; i < characterEntries.Length; i++)
                    characterActors[i] = characterEntries[i].actor;
            }

            int n = hasEntries ? characterEntries.Length : 0;
            if (_actorRigs != null && _actorRigs.Length == n) return;
            _actorRigs = new IPixelTheaterRig[n];
            _actorSprings = new PixelSpringBone[n][];
            for (int i = 0; i < n; i++)
            {
                var go = characterEntries[i].actor;
                if (go == null) continue;
                _actorRigs[i] = go.GetComponent<IPixelTheaterRig>();
                _actorSprings[i] = go.GetComponentsInChildren<PixelSpringBone>(true);
            }
        }

        public void SelectCharacter(int index)
        {
            EnsureCached();
            if (characterEntries == null || characterEntries.Length == 0) return;
            activeCharacterIndex = Mathf.Clamp(index, 0, characterEntries.Length - 1);
            for (int i = 0; i < characterEntries.Length; i++)
            {
                var actor = characterEntries[i].actor;
                if (actor != null)
                {
                    bool isActive = i == activeCharacterIndex;
                    actor.SetActive(isActive);
                    actor.transform.localScale = Vector3.one;
                    if (_actorRigs[i] != null)
                    {
                        _actorRigs[i].SetAdditiveOverlay(isActive && trackMode == TheaterPhysicsTrackMode.FriendsWineBounce
                            ? (int)ChibiAdditiveOverlay.FriendsWineBounce
                            : (int)ChibiAdditiveOverlay.None);
                    }
                    if (isActive)
                    {
                        actor.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
                        if (_actorSprings[i] != null)
                        {
                            for (int s = 0; s < _actorSprings[i].Length; s++)
                            {
                                if (_actorSprings[i][s] != null) _actorSprings[i][s].ResetState();
                            }
                        }
                    }
                }
            }
            _trackTime = 0f;
            _lastKnockbackCycle = -1f;
            _spinStepIndex = 0;
            _spinAccum = 0f;
        }

        public void SetTrackMode(TheaterPhysicsTrackMode mode)
        {
            EnsureCached();
            trackMode = mode;
            _trackTime = 0f;
            _lastKnockbackCycle = -1f;
            _spinStepIndex = 0;
            _spinAccum = 0f;
            var actor = GetActiveActor();
            if (actor != null)
            {
                actor.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
                actor.transform.localScale = Vector3.one;
            }
            if (_actorRigs != null)
            {
                int overlayId = mode == TheaterPhysicsTrackMode.FriendsWineBounce
                    ? (int)ChibiAdditiveOverlay.FriendsWineBounce
                    : (int)ChibiAdditiveOverlay.None;
                for (int i = 0; i < _actorRigs.Length; i++)
                {
                    if (_actorRigs[i] != null)
                        _actorRigs[i].SetAdditiveOverlay(i == activeCharacterIndex ? overlayId : 0);
                }
            }
        }

        public void SetClockFpsAll(int fps)
        {
            EnsureCached();
            if (_actorRigs == null) return;
            for (int i = 0; i < _actorRigs.Length; i++)
            {
                _actorRigs[i]?.SetClockFps(fps);
                if (_actorSprings[i] != null)
                {
                    for (int s = 0; s < _actorSprings[i].Length; s++)
                        if (_actorSprings[i][s] != null) _actorSprings[i][s].SetClockFps(fps);
                }
            }
        }

        private GameObject GetActiveActor()
        {
            EnsureCached();
            if (characterEntries == null || activeCharacterIndex < 0 || activeCharacterIndex >= characterEntries.Length)
                return null;
            return characterEntries[activeCharacterIndex].actor;
        }

        private void Update()
        {
            var actor = GetActiveActor();
            if (actor == null || !actor.activeInHierarchy) return;

            var rig = ActiveRig;
            float speed = rig != null ? rig.PlaybackSpeed : 1f;
            bool paused = rig != null && rig.IsPlaybackPaused;
            if (!paused) _trackTime += Time.deltaTime * speed;

            Transform t = actor.transform;
            switch (trackMode)
            {
                case TheaterPhysicsTrackMode.Stationary:
                    t.localPosition = Vector3.zero;
                    t.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    break;

                case TheaterPhysicsTrackMode.ShuttleSprintStop:
                {
                    // 3.8s shuttle sprint (-2.2m <-> +2.2m) with sharp brakes so twin-tails whip on every launch & stop!
                    const float halfSpan = 2.2f;
                    const float sprintDur = 1.05f;
                    const float stopDur = 0.85f;
                    float cycle = Mathf.Repeat(_trackTime, (sprintDur + stopDur) * 2f);
                    float x;
                    float yaw;
                    if (cycle < sprintDur)
                    {
                        float u = cycle / sprintDur;
                        // Fast ease-in, crisp hard stop at +halfSpan
                        float s = 1f - Mathf.Pow(1f - u, 2.2f);
                        x = Mathf.Lerp(-halfSpan, halfSpan, s);
                        yaw = 90f; // Facing +X travel
                    }
                    else if (cycle < sprintDur + stopDur)
                    {
                        x = halfSpan;
                        yaw = 135f; // Turn slightly toward camera while braking
                    }
                    else if (cycle < sprintDur * 2f + stopDur)
                    {
                        float u = (cycle - (sprintDur + stopDur)) / sprintDur;
                        float s = 1f - Mathf.Pow(1f - u, 2.2f);
                        x = Mathf.Lerp(halfSpan, -halfSpan, s);
                        yaw = 270f; // Facing -X travel
                    }
                    else
                    {
                        x = -halfSpan;
                        yaw = 225f;
                    }
                    t.localPosition = new Vector3(x, 0f, 0f);
                    t.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    break;
                }

                case TheaterPhysicsTrackMode.ContinuousHop:
                {
                    // Rhythmic vertical bounce + gentle figure-8 patrol driving vertical hair bounce!
                    float hopPeriod = 0.62f;
                    float hopPhase = Mathf.Repeat(_trackTime, hopPeriod) / hopPeriod;
                    float y = Mathf.Sin(hopPhase * Mathf.PI) * 0.54f;
                    float x = Mathf.Sin(_trackTime * 1.65f) * 1.15f;
                    float z = Mathf.Sin(_trackTime * 3.30f) * 0.28f;
                    float yaw = 180f + Mathf.Cos(_trackTime * 1.65f) * 42f;
                    t.localPosition = new Vector3(x, y, z);
                    t.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    break;
                }

                case TheaterPhysicsTrackMode.KnockbackImpulse:
                {
                    // Every 1.65s: rapid backward impulse (+Z away from camera-facing -Z) then smooth recovery!
                    const float period = 1.65f;
                    float phase = Mathf.Repeat(_trackTime, period);
                    int cycleIdx = Mathf.FloorToInt(_trackTime / period);
                    if (cycleIdx != Mathf.RoundToInt(_lastKnockbackCycle))
                    {
                        _lastKnockbackCycle = cycleIdx;
                    }

                    float z;
                    float y = 0f;
                    if (phase < 0.14f)
                    {
                        float u = phase / 0.14f;
                        z = Mathf.Lerp(0f, 0.72f, 1f - (1f - u) * (1f - u));
                        y = Mathf.Sin(u * Mathf.PI) * 0.14f;
                    }
                    else if (phase < 0.85f)
                    {
                        z = 0.72f;
                    }
                    else if (phase < 1.35f)
                    {
                        float u = (phase - 0.85f) / 0.50f;
                        z = Mathf.Lerp(0.72f, 0f, u * u * (3f - 2f * u));
                    }
                    else
                    {
                        z = 0f;
                    }
                    t.localPosition = new Vector3(0f, y, z);
                    t.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    break;
                }

                case TheaterPhysicsTrackMode.Spin16Dir:
                {
                    // Rapid discrete 16-direction quantized turns (22.5 deg every ~0.12s, plus sharp 90-deg whip accents!)
                    if (!paused) _spinAccum += Time.deltaTime * speed;
                    while (_spinAccum >= 0.12f)
                    {
                        _spinAccum -= 0.12f;
                        _spinStepIndex = (_spinStepIndex + 1) % 16;
                    }
                    float yaw = 180f + _spinStepIndex * 22.5f;
                    t.localPosition = Vector3.zero;
                    t.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    t.localScale = Vector3.one;
                    break;
                }

                case TheaterPhysicsTrackMode.FriendsWineBounce:
                {
                    // Humanoid chibis compose 120 BPM additive squash-and-bounce inside ChibiArticulatedRig at 12 FPS;
                    // non-humanoid mascots (CosmicCat / Chlorophyll / PinkAxolotl) run the exact same 12 FPS 120 BPM squash-bounce on root!
                    if (rig != null)
                    {
                        if (rig.ActiveAdditiveOverlay != (int)ChibiAdditiveOverlay.FriendsWineBounce)
                            rig.SetAdditiveOverlay((int)ChibiAdditiveOverlay.FriendsWineBounce);
                        t.localPosition = Vector3.zero;
                        t.localRotation = Quaternion.Euler(0f, 180f, 0f);
                        t.localScale = Vector3.one;
                    }
                    else
                    {
                        const float Texel = 1f / PixelGrid.WorldPixelsPerMeter;
                        int local = Mathf.FloorToInt(_trackTime * 12f) % 6;
                        Vector3 sc = local switch
                        {
                            0 => new Vector3(1.18f, 0.70f, 1.10f),
                            1 => new Vector3(1.10f, 0.82f, 1.06f),
                            2 => new Vector3(0.94f, 1.10f, 0.96f),
                            3 => new Vector3(0.98f, 1.04f, 0.99f),
                            4 => new Vector3(0.96f, 1.07f, 0.98f),
                            _ => new Vector3(1.08f, 0.88f, 1.05f)
                        };
                        int jTex = local == 2 ? 4 : (local == 3 ? 6 : (local == 4 ? 3 : 0));
                        t.localPosition = new Vector3(0f, jTex * Texel, 0f);
                        t.localRotation = Quaternion.Euler(0f, 180f, 0f);
                        t.localScale = sc;
                    }
                    break;
                }
            }
        }
    }
}
