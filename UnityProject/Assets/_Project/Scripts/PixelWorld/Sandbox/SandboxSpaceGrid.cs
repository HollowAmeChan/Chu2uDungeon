using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    public enum SandboxGridSnapMode
    {
        Off = 0,
        HalfMeter = 1,
        OneMeter = 2
    }

    [Flags]
    public enum SandboxCellFlags : byte
    {
        Walkable = 0,
        BlockedByObstacle = 1 << 0,
        PoiSlot = 1 << 1
    }

    /// <summary>
    /// 20m x 20m (40 x 40 cells @ 0.5m resolution) logical space grid for Zone 5 Free Sandbox.
    /// Phase 1: boundary clamping, optional snap (Off / 0.5m / 1.0m), and spiral overlap-free spawn search.
    /// Phase 2: direct foundation for A* grid pathfinding and obstacle/POI occupancy.
    /// </summary>
    public sealed class SandboxSpaceGrid
    {
        public const float ArenaSizeMeters = 20.0f;
        public const float ArenaHalfExtent = 10.0f;
        public const float CellSizeMeters = 0.5f;
        public const int GridResolution = 40;
        public const float DefaultBoundaryMargin = 0.35f;

        private readonly SandboxCellFlags[] _cells = new SandboxCellFlags[GridResolution * GridResolution];

        public static string GetSnapModeLabel(SandboxGridSnapMode mode)
        {
            switch (mode)
            {
                case SandboxGridSnapMode.HalfMeter: return "0.5m";
                case SandboxGridSnapMode.OneMeter:  return "1.0m";
                default:                            return "关";
            }
        }

        public static float GetSnapStep(SandboxGridSnapMode mode)
        {
            switch (mode)
            {
                case SandboxGridSnapMode.HalfMeter: return 0.5f;
                case SandboxGridSnapMode.OneMeter:  return 1.0f;
                default:                            return 0f;
            }
        }

        public static Vector2 WorldToLocalXZ(Vector3 worldPosition, Vector3 zoneOrigin)
        {
            Vector3 rel = worldPosition - zoneOrigin;
            return new Vector2(rel.x, rel.z);
        }

        public static Vector3 LocalXZToWorld(Vector2 localXZ, Vector3 zoneOrigin, float worldYOffset = 0f)
        {
            return new Vector3(zoneOrigin.x + localXZ.x, zoneOrigin.y + worldYOffset, zoneOrigin.z + localXZ.y);
        }

        public static Vector2 ClampLocalXZ(Vector2 localXZ, float margin = DefaultBoundaryMargin)
        {
            float limit = Mathf.Max(0.5f, ArenaHalfExtent - Mathf.Max(0f, margin));
            return new Vector2(
                Mathf.Clamp(localXZ.x, -limit, limit),
                Mathf.Clamp(localXZ.y, -limit, limit));
        }

        public static Vector2 SnapAndClampLocalXZ(
            Vector2 localXZ,
            SandboxGridSnapMode snapMode,
            float margin = DefaultBoundaryMargin)
        {
            float limit = Mathf.Max(0.5f, ArenaHalfExtent - Mathf.Max(0f, margin));
            float x = Mathf.Clamp(localXZ.x, -limit, limit);
            float z = Mathf.Clamp(localXZ.y, -limit, limit);

            float step = GetSnapStep(snapMode);
            if (step > 0f)
            {
                x = SnapAxisWithinLimit(x, step, limit);
                z = SnapAxisWithinLimit(z, step, limit);
            }

            return new Vector2(x, z);
        }

        public static bool TryLocalXZToCell(Vector2 localXZ, out Vector2Int cell)
        {
            int gx = Mathf.FloorToInt((localXZ.x + ArenaHalfExtent) / CellSizeMeters);
            int gz = Mathf.FloorToInt((localXZ.y + ArenaHalfExtent) / CellSizeMeters);
            if (gx < 0 || gx >= GridResolution || gz < 0 || gz >= GridResolution)
            {
                cell = default;
                return false;
            }
            cell = new Vector2Int(gx, gz);
            return true;
        }

        public static Vector2 CellToLocalXZ(Vector2Int cell)
        {
            float x = -ArenaHalfExtent + (cell.x + 0.5f) * CellSizeMeters;
            float z = -ArenaHalfExtent + (cell.y + 0.5f) * CellSizeMeters;
            return new Vector2(x, z);
        }

        public void ClearAllFlags()
        {
            Array.Clear(_cells, 0, _cells.Length);
        }

        public SandboxCellFlags GetCellFlags(int gx, int gz)
        {
            if (gx < 0 || gx >= GridResolution || gz < 0 || gz >= GridResolution)
                return SandboxCellFlags.BlockedByObstacle;
            return _cells[gz * GridResolution + gx];
        }

        public void SetCellFlags(int gx, int gz, SandboxCellFlags flags)
        {
            if (gx < 0 || gx >= GridResolution || gz < 0 || gz >= GridResolution)
                return;
            _cells[gz * GridResolution + gx] = flags;
        }

        public bool IsCellWalkable(int gx, int gz)
        {
            if (gx < 0 || gx >= GridResolution || gz < 0 || gz >= GridResolution)
                return false;
            return (GetCellFlags(gx, gz) & SandboxCellFlags.BlockedByObstacle) == 0;
        }

        public bool IsLocalPointWalkable(Vector2 localXZ, float margin = DefaultBoundaryMargin)
        {
            float limit = Mathf.Max(0.5f, ArenaHalfExtent - Mathf.Max(0f, margin));
            if (Mathf.Abs(localXZ.x) > limit || Mathf.Abs(localXZ.y) > limit)
                return false;
            if (!TryLocalXZToCell(localXZ, out Vector2Int cell))
                return false;
            return IsCellWalkable(cell.x, cell.y);
        }

        /// <summary>
        /// Searches outward in concentric 0.5m rings to find the nearest unobstructed, non-overlapping spot.
        /// </summary>
        public Vector2 FindNearestFreeSpot(
            Vector2 desiredLocalXZ,
            float footprintRadius,
            IReadOnlyList<(Vector2 pos, float radius)> occupiedActors,
            SandboxGridSnapMode snapMode = SandboxGridSnapMode.HalfMeter,
            float margin = DefaultBoundaryMargin)
        {
            float safeRadius = Mathf.Max(0.25f, footprintRadius);
            Vector2 initial = SnapAndClampLocalXZ(desiredLocalXZ, snapMode, margin);
            if (IsSpotFree(initial, safeRadius, occupiedActors, margin))
                return initial;

            // Search discrete 0.5m (or 1.0m if OneMeter snap) spiral offsets
            float step = snapMode == SandboxGridSnapMode.OneMeter ? 1.0f : CellSizeMeters;
            int maxRing = Mathf.CeilToInt(ArenaSizeMeters / step);
            var ringCandidates = new List<(Vector2 pos, float distSq)>();

            for (int ring = 1; ring <= maxRing; ring++)
            {
                ringCandidates.Clear();
                for (int dz = -ring; dz <= ring; dz++)
                {
                    for (int dx = -ring; dx <= ring; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring)
                            continue;

                        Vector2 candidate = SnapAndClampLocalXZ(
                            initial + new Vector2(dx * step, dz * step),
                            snapMode == SandboxGridSnapMode.Off ? SandboxGridSnapMode.HalfMeter : snapMode,
                            margin);
                        float distSq = (candidate - initial).sqrMagnitude;
                        ringCandidates.Add((candidate, distSq));
                    }
                }

                ringCandidates.Sort((a, b) => a.distSq.CompareTo(b.distSq));
                for (int i = 0; i < ringCandidates.Count; i++)
                {
                    Vector2 c = ringCandidates[i].pos;
                    if (IsSpotFree(c, safeRadius, occupiedActors, margin))
                        return c;
                }
            }

            return initial;
        }

        private bool IsSpotFree(
            Vector2 candidate,
            float footprintRadius,
            IReadOnlyList<(Vector2 pos, float radius)> occupiedActors,
            float margin)
        {
            if (!IsLocalPointWalkable(candidate, margin))
                return false;

            if (occupiedActors == null)
                return true;

            for (int i = 0; i < occupiedActors.Count; i++)
            {
                float minDist = Mathf.Max(0.45f, footprintRadius + Mathf.Max(0.20f, occupiedActors[i].radius));
                if ((candidate - occupiedActors[i].pos).sqrMagnitude < minDist * minDist)
                    return false;
            }

            return true;
        }

        private static float SnapAxisWithinLimit(float value, float step, float limit)
        {
            float snapped = Mathf.Round(value / step) * step;
            if (snapped > limit)
                snapped -= step;
            else if (snapped < -limit)
                snapped += step;
            return Mathf.Clamp(snapped, -limit, limit);
        }
    }
}
