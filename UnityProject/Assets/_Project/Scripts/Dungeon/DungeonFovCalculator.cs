using System;

namespace Chu2uDungeon.Dungeon
{
    /// <summary>
    /// Computes wide-lateral directional FOV with thin-wall edge shadowcasting and smooth peripheral edge falloff.
    /// Guarantees:
    /// 1) Player's current tile is always visible (weight = 1.0).
    /// 2) Forward core cone (<= ~63 deg) is full bright (weight ~1.0); wide lateral peripheral band (up to +/-108 deg)
    ///    remains VisibleInFacingFov (so monsters & props on the flanks are spotted before strafing into them!)
    ///    while smoothly interpolating visibility weight [0.32 .. 1.0] toward explored-out-of-sight lighting.
    /// 3) Thin wall edges between adjacent tiles strictly block line of sight (including corner-pinch blocking).
    /// 4) Previously explored tiles outside FOV downgrade to ExploredOutOfSight (weight = 0.0).
    /// </summary>
    public static class DungeonFovCalculator
    {
        public const float DefaultWideHalfConeDegrees = 108f;
        private static readonly float[] SampleOffsetsX = { 0f, -0.26f, 0.26f, -0.26f, 0.26f };
        private static readonly float[] SampleOffsetsY = { 0f, -0.26f, -0.26f, 0.26f, 0.26f };

        public static void RecomputeVisibility(DungeonFloorModel model, int viewDistance = 5, float halfConeDegrees = DefaultWideHalfConeDegrees)
        {
            if (model == null) return;

            GridCoord origin = model.PlayerCoord;
            model.PlayerFacing.ToDelta(out int fdx, out int fdy);
            float outerHalfCone = Math.Max(30f, Math.Min(170f, halfConeDegrees));
            float coreHalfCone = outerHalfCone * 0.58f;
            float forwardReach = viewDistance + 0.35f;
            float lateralReach = Math.Min(forwardReach, Math.Max(2.35f, viewDistance * 0.68f));
            float rearFlankReach = Math.Min(lateralReach, Math.Max(1.65f, viewDistance * 0.45f));

            for (int y = 0; y < model.Height; y++)
            {
                for (int x = 0; x < model.Width; x++)
                {
                    var coord = new GridCoord(x, y);
                    if (coord == origin)
                    {
                        model.SetVisibilityInternal(x, y, TileVisibilityState.VisibleInFacingFov, 1f);
                        continue;
                    }

                    DungeonCellData cell = model.GetCell(x, y);
                    bool visible = false;
                    float weight = 0f;

                    if (cell.IsSightTransparent)
                    {
                        int dx = x - origin.X;
                        int dy = y - origin.Y;
                        int manhattan = Math.Abs(dx) + Math.Abs(dy);

                        // Minimum close-quarters awareness: the 4 orthogonal adjacent tiles (N/E/S/W) are ALWAYS visible
                        // unless blocked by an opaque thin wall (keeps chasing foes behind visible & supports Blindness debuff!).
                        if (manhattan == 1)
                        {
                            CardinalDirection adjDir = dx > 0 ? CardinalDirection.East
                                : (dx < 0 ? CardinalDirection.West
                                : (dy > 0 ? CardinalDirection.North : CardinalDirection.South));
                            visible = !model.IsEdgeOpaque(origin, adjDir);
                            if (visible)
                            {
                                int dotAdj = dx * fdx + dy * fdy;
                                weight = dotAdj > 0 ? 1f : (dotAdj == 0 ? 0.88f : 0.52f);
                            }
                        }
                        else if (viewDistance > 0)
                        {
                            float rx = dx;
                            float ry = dy;
                            float dist = (float)Math.Sqrt(rx * rx + ry * ry);
                            float cosAngle = (rx * fdx + ry * fdy) / dist;
                            if (cosAngle > 1f) cosAngle = 1f;
                            else if (cosAngle < -1f) cosAngle = -1f;
                            float angleDeg = (float)(Math.Acos(cosAngle) * (180.0 / Math.PI));

                            if (angleDeg <= outerHalfCone + 0.05f)
                            {
                                float effectiveReach = ComputeEffectiveReach(angleDeg, outerHalfCone, forwardReach, lateralReach, rearFlankReach);
                                if (dist <= effectiveReach && HasUnblockedLineOfSight(model, origin, coord))
                                {
                                    visible = true;
                                    weight = ComputeSoftVisibilityWeight(angleDeg, coreHalfCone, outerHalfCone, dist, effectiveReach);
                                }
                            }
                        }
                    }

                    if (visible)
                    {
                        model.SetVisibilityInternal(x, y, TileVisibilityState.VisibleInFacingFov, weight);
                    }
                    else
                    {
                        model.SetVisibilityInternal(x, y,
                            model.IsExplored(x, y)
                                ? TileVisibilityState.ExploredOutOfSight
                                : TileVisibilityState.Unexplored,
                            0f);
                    }
                }
            }
        }

        private static float ComputeEffectiveReach(float angleDeg, float outerHalfCone, float forwardReach, float lateralReach, float rearFlankReach)
        {
            if (angleDeg <= 45f) return forwardReach;
            if (angleDeg <= 90f)
            {
                float t = SmoothStep((angleDeg - 45f) / 45f);
                return forwardReach + (lateralReach - forwardReach) * t;
            }
            float span = Math.Max(1f, outerHalfCone - 90f);
            float tRear = SmoothStep((angleDeg - 90f) / span);
            return lateralReach + (rearFlankReach - lateralReach) * tRear;
        }

        private static float ComputeSoftVisibilityWeight(float angleDeg, float coreHalfCone, float outerHalfCone, float dist, float effectiveReach)
        {
            float angWeight = 1f;
            if (angleDeg > coreHalfCone)
            {
                float span = Math.Max(1f, outerHalfCone - coreHalfCone);
                float t = SmoothStep((angleDeg - coreHalfCone) / span);
                angWeight = 1f + (0.36f - 1f) * t;
            }

            float distWeight = 1f;
            float featherStart = Math.Max(1.0f, effectiveReach - 1.65f);
            if (dist > featherStart)
            {
                float span = Math.Max(0.25f, effectiveReach - featherStart);
                float t = SmoothStep((dist - featherStart) / span);
                distWeight = 1f + (0.42f - 1f) * t;
            }

            float combined = angWeight * distWeight;
            if (combined < 0.32f) return 0.32f;
            if (combined > 1f) return 1f;
            return combined;
        }

        private static float SmoothStep(float x)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;
            return x * x * (3f - 2f * x);
        }

        private static bool HasUnblockedLineOfSight(DungeonFloorModel model, GridCoord origin, GridCoord target)
        {
            float ox = origin.X + 0.5f;
            float oy = origin.Y + 0.5f;

            for (int i = 0; i < SampleOffsetsX.Length; i++)
            {
                float tx = target.X + 0.5f + SampleOffsetsX[i];
                float ty = target.Y + 0.5f + SampleOffsetsY[i];
                if (TraceGridRay(model, origin, ox, oy, target, tx, ty))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Exact Amanatides-Woo grid DDA ray traversal checking thin shared walls on every grid edge crossing.
        /// </summary>
        private static bool TraceGridRay(DungeonFloorModel model, GridCoord start, float x0, float y0, GridCoord goal, float x1, float y1)
        {
            int cx = start.X;
            int cy = start.Y;

            float dx = x1 - x0;
            float dy = y1 - y0;

            int stepX = dx > 0f ? 1 : (dx < 0f ? -1 : 0);
            int stepY = dy > 0f ? 1 : (dy < 0f ? -1 : 0);

            CardinalDirection dirX = stepX > 0 ? CardinalDirection.East : CardinalDirection.West;
            CardinalDirection dirY = stepY > 0 ? CardinalDirection.North : CardinalDirection.South;

            float tDeltaX = stepX != 0 ? Math.Abs(1f / dx) : float.PositiveInfinity;
            float tDeltaY = stepY != 0 ? Math.Abs(1f / dy) : float.PositiveInfinity;

            float nextBoundaryX = stepX > 0 ? (cx + 1f) : cx;
            float nextBoundaryY = stepY > 0 ? (cy + 1f) : cy;

            float tMaxX = stepX != 0 ? (nextBoundaryX - x0) / dx : float.PositiveInfinity;
            float tMaxY = stepY != 0 ? (nextBoundaryY - y0) / dy : float.PositiveInfinity;

            const int maxSteps = 64;
            for (int iter = 0; iter < maxSteps; iter++)
            {
                if (cx == goal.X && cy == goal.Y)
                {
                    return true;
                }

                var curr = new GridCoord(cx, cy);
                const float eps = 1e-4f;

                if (Math.Abs(tMaxX - tMaxY) < eps)
                {
                    // Exact diagonal corner crossing: require BOTH L-paths to be unobstructed so vision never leaks through solid wall corners
                    bool xBlocked = model.IsEdgeOpaque(curr, dirX);
                    bool yBlocked = model.IsEdgeOpaque(curr, dirY);
                    if (xBlocked || yBlocked) return false;

                    var sideX = new GridCoord(cx + stepX, cy);
                    var sideY = new GridCoord(cx, cy + stepY);
                    if (!model.InBounds(sideX) || !model.InBounds(sideY)) return false;
                    if (!model.GetCell(sideX).IsSightTransparent || !model.GetCell(sideY).IsSightTransparent) return false;
                    if (model.IsEdgeOpaque(sideX, dirY) || model.IsEdgeOpaque(sideY, dirX)) return false;

                    cx += stepX;
                    cy += stepY;
                    tMaxX += tDeltaX;
                    tMaxY += tDeltaY;
                }
                else if (tMaxX < tMaxY)
                {
                    if (model.IsEdgeOpaque(curr, dirX)) return false;
                    cx += stepX;
                    tMaxX += tDeltaX;
                }
                else
                {
                    if (model.IsEdgeOpaque(curr, dirY)) return false;
                    cy += stepY;
                    tMaxY += tDeltaY;
                }

                if (!model.InBounds(cx, cy)) return false;
                if (!model.GetCell(cx, cy).IsSightTransparent) return false;
            }

            return false;
        }
    }
}
