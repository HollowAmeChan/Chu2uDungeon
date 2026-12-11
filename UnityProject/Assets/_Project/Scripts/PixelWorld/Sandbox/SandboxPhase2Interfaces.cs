using System.Collections.Generic;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    public enum SandboxPoiRole
    {
        None = 0,
        SleepSpot = 1,
        Seat = 2,
        Stage = 3
    }

    public sealed class SandboxPoiSlot
    {
        public string slotId;
        public SandboxPoiRole role;
        public Vector2 localXZ;
        public int facingStep16;
        public string occupiedByInstanceId;

        public bool IsAvailable => string.IsNullOrEmpty(occupiedByInstanceId);
    }

    /// <summary>
    /// Phase 2 Group 1: Locomotion contract (Phase 1 = TeleportSnapLocomotion; Phase 2 = GridAStarLocomotion).
    /// </summary>
    public interface ISandboxLocomotion
    {
        bool IsMoving { get; }
        void MoveToLocalXZ(Vector2 targetLocalXZ, bool instant);
        void SetFacingStep16(int step16);
        void Stop();
    }

    /// <summary>
    /// Phase 2 Group 2: Social & POI query context consumed by Phase 2 AI brains.
    /// </summary>
    public interface ISandboxSocialQuery
    {
        SandboxActorAgent FindNearestActor(SandboxActorAgent self, float maxRadius);
        SandboxActorAgent FindAffiliatedStreamer(SandboxActorAgent fanAgent);
        SandboxPoiSlot FindAvailablePoi(Vector2 fromLocalXZ, SandboxPoiRole preferredRole);
    }

    /// <summary>
    /// Phase 2 Group 2: Autonomy brain contract (Phase 1 = ManualSandboxBrain; Phase 2 = FollowStreamer/Wander/Social).
    /// </summary>
    public interface ISandboxBrain
    {
        string BrainModeId { get; }
        void TickBrain(SandboxActorAgent agent, ISandboxSocialQuery socialQuery, float deltaTime);
        void OnSelected(SandboxActorAgent agent);
        void OnDeselected(SandboxActorAgent agent);
    }

    /// <summary>
    /// Phase 2 Group 3: Placeable props / furniture exposing grid footprints and interactive POI slots.
    /// </summary>
    public interface ISandboxPlaceable
    {
        string PlaceableId { get; }
        string InstanceId { get; }
        Vector2 LocalXZ { get; }
        IReadOnlyList<Vector2Int> OccupiedCells { get; }
        IReadOnlyList<SandboxPoiSlot> GetPoiSlots();
    }

    /// <summary>
    /// Phase 2 Group 4: Toy-like tactile interaction hooks (poke, pickup lift, drag dangle, drop bounce).
    /// </summary>
    public interface ISandboxToyReaction
    {
        void OnPoked(SandboxActorAgent agent);
        void OnPickUpStart(SandboxActorAgent agent);
        void OnPickUpDrag(SandboxActorAgent agent, Vector2 localXZ);
        void OnDropLand(SandboxActorAgent agent, Vector2 localXZ);
    }

    public sealed class TeleportSnapLocomotion : ISandboxLocomotion
    {
        private readonly SandboxActorAgent _agent;

        public bool IsMoving => false;

        public TeleportSnapLocomotion(SandboxActorAgent agent)
        {
            _agent = agent;
        }

        public void MoveToLocalXZ(Vector2 targetLocalXZ, bool instant)
        {
            _agent?.ApplyLocalPositionDirect(targetLocalXZ, resetSprings: instant);
        }

        public void SetFacingStep16(int step16)
        {
            _agent?.SetFacingStep16(step16);
        }

        public void Stop() { }
    }

    public sealed class ManualSandboxBrain : ISandboxBrain
    {
        public string BrainModeId => "manual";

        public void TickBrain(SandboxActorAgent agent, ISandboxSocialQuery socialQuery, float deltaTime) { }
        public void OnSelected(SandboxActorAgent agent) { }
        public void OnDeselected(SandboxActorAgent agent) { }
    }

    public sealed class SandboxToyReactionDefault : ISandboxToyReaction
    {
        public void OnPoked(SandboxActorAgent agent) { }

        public void OnPickUpStart(SandboxActorAgent agent)
        {
            // Subtle 1-texel visual lift reserved cleanly for Phase 2 pickup dangle expansion.
        }

        public void OnPickUpDrag(SandboxActorAgent agent, Vector2 localXZ) { }

        public void OnDropLand(SandboxActorAgent agent, Vector2 localXZ)
        {
            agent?.ResetSecondarySprings();
        }
    }
}
