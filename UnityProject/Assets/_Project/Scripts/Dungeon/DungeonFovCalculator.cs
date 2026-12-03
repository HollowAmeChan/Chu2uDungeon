using System;

namespace Chu2uDungeon.Dungeon
{
    /// <summary>
    /// Computes directional facing-cone FOV with thin-wall edge shadowcasting.
    /// Guarantees:
    /// 1) Player's current tile is always visible.
    /// 2) Only tiles within the forward facing cone (e.g. +/- 56 deg) and viewDistance can become visible.
    /// 3) Thin wall edges between adjacent tiles strictly block line of sight (including corner-pinch blocking).
    /// 4) Previously explored tiles outside current facing FOV downgrade to ExploredOutOfSight (grey geometry only).
    /// </summary>
    public static class DungeonFovCalculator
    {
        private static readonly float[] SampleOffsetsX = { 0f, -0.26f, 0.26f, -0.26f, 0.26f };
        private static readonly float[] SampleOffsetsY = { 0f, -0.26f, -0.26f, 0.26f, 0.26f };

        public static void RecomputeVisibility(DungeonFloorModel model, int viewDistance = 5, float halfConeDegrees = 56f)
        {
            if (model == null) return;

            GridCoord origin = model.PlayerCoord;
            model.PlayerFacing.ToDelta(out int fdx, out int fdy);
            float cosThreshold = (float)Math.Cos(halfConeDegrees * (Math.PI / 180.0));
            float maxDistSq = (viewDistance + 0.35f) * (viewDistance + 0.35f);

            for (int y = 0; y < model.Height; y++)
            {
                for (int x = 0; x < model.Width; x++)
                {
                    var coord = new GridCoord(x, y);
                    if (coord == origin)
                    {
                        model.SetVisibilityInternal(x, y, TileVisibilityState.VisibleInFacingFov);
                        continue;
                    }

                    DungeonCellData cell = model.GetCell(x, y);
                    bool visible = false;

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
                        }
                        else if (viewDistance > 0)
                        {
                            float rx = dx;
                            float ry = dy;
                            float distSq = rx * rx + ry * ry;

                            if (distSq <= maxDistSq)
                            {
                                float dist = (float)Math.Sqrt(distSq);
                                float dot = (rx * fdx + ry * fdy) / dist;
                                if (dot >= cosThreshold - 1e-4f)
                                {
                                    visible = HasUnblockedLineOfSight(model, origin, coord);
                                }
                            }
                        }
                    }

                    if (visible)
                    {
                        model.SetVisibilityInternal(x, y, TileVisibilityState.VisibleInFacingFov);
                    }
                    else
                    {
                        model.SetVisibilityInternal(x, y,
                            model.IsExplored(x, y)
                                ? TileVisibilityState.ExploredOutOfSight
                                : TileVisibilityState.Unexplored);
                    }
                }
            }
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
