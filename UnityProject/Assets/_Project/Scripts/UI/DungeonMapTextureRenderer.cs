using UnityEngine;
using Chu2uDungeon.Core;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.MapDrawing;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// High-resolution procedural cartography renderer producing a razor-sharp 576x576 (48px/cell for 12x12)
    /// Texture2D for the Etrian Odyssey-style manual map canvas. Draws painted floors, symmetric chalk-white
    /// hand-drawn wall lines, 8 distinct pin icons, memo corner badges, and live hover/selection highlights.
    /// </summary>
    public class DungeonMapTextureRenderer
    {
        private readonly int _pixelsPerCell;
        private readonly int _gridW;
        private readonly int _gridH;
        private readonly int _texW;
        private readonly int _texH;
        private readonly Color32[] _pixels;
        private Texture2D _texture;

        public int PixelsPerCell => _pixelsPerCell;

        // Palette colors (matching Chu2uPalette aesthetic)
        private static readonly Color32 ColBg         = new Color32(22, 27, 38, 255);
        private static readonly Color32 ColGridMinor  = new Color32(43, 52, 72, 255);
        private static readonly Color32 ColGridMajor  = new Color32(62, 75, 102, 255);

        private static readonly Color32 ColFloorStd   = new Color32(214, 207, 188, 255);
        private static readonly Color32 ColFloorSafe  = new Color32(138, 214, 158, 255);
        private static readonly Color32 ColFloorHaz   = new Color32(94, 168, 230, 255);
        private static readonly Color32 ColFloorSpec  = new Color32(236, 196, 91, 255);

        private static readonly Color32 ColWallFill   = new Color32(246, 249, 252, 255);
        private static readonly Color32 ColWallInk    = new Color32(14, 18, 26, 255);
        private static readonly Color32 ColLime       = new Color32(212, 218, 123, 255);
        private static readonly Color32 ColHover      = new Color32(124, 232, 117, 255);
        private static readonly Color32 ColSelected   = new Color32(252, 228, 104, 255);

        private static readonly Color32 ColPinDoor    = new Color32(96, 174, 240, 255);
        private static readonly Color32 ColPinShort   = new Color32(124, 232, 117, 255);
        private static readonly Color32 ColPinChest   = new Color32(245, 196, 68, 255);
        private static readonly Color32 ColPinChestOp = new Color32(140, 148, 164, 255);
        private static readonly Color32 ColPinStairs  = new Color32(114, 212, 248, 255);
        private static readonly Color32 ColPinFoe     = new Color32(240, 91, 108, 255);
        private static readonly Color32 ColPinEvent   = new Color32(255, 224, 92, 255);
        private static readonly Color32 ColPinGather  = new Color32(120, 240, 175, 255);
        private static readonly Color32 ColPinDark    = new Color32(26, 30, 40, 255);

        public Texture2D Texture => _texture;
        public int TextureWidth => _texW;
        public int TextureHeight => _texH;

        public DungeonMapTextureRenderer(int gridW, int gridH)
        {
            _gridW = Mathf.Max(1, gridW);
            _gridH = Mathf.Max(1, gridH);
            // Adaptive texel budget: 48px/cell for <=16x16, 32px/cell for larger 20x20..24x24 floors (crisp 640..768px texture!)
            _pixelsPerCell = (_gridW >= 18 || _gridH >= 18) ? 32 : 48;
            _texW = _gridW * _pixelsPerCell;
            _texH = _gridH * _pixelsPerCell;
            _pixels = new Color32[_texW * _texH];

            _texture = new Texture2D(_texW, _texH, TextureFormat.RGBA32, mipChain: false)
            {
                name = $"Tex_MapCanvas_{_gridW}x{_gridH}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        public void Dispose()
        {
            if (_texture != null)
            {
                if (Application.isPlaying) Object.Destroy(_texture);
                else Object.DestroyImmediate(_texture);
                _texture = null;
            }
        }

        public void Redraw(
            MapDrawingModel map,
            GridCoord? hoveredCell,
            CardinalDirection? hoveredWallEdge,
            GridCoord? selectedMemoCell)
        {
            if (_texture == null) return;

            // 1. Clear background
            for (int i = 0; i < _pixels.Length; i++)
            {
                _pixels[i] = ColBg;
            }

            // 2. Painted floor fills
            if (map != null)
            {
                for (int y = 0; y < _gridH; y++)
                {
                    for (int x = 0; x < _gridW; x++)
                    {
                        var cell = map.GetCell(x, y);
                        if (cell.FloorColor != MapPaintColor.None)
                        {
                            Color32 fill = GetFloorColor(cell.FloorColor);
                            int px = x * PixelsPerCell;
                            int py = y * PixelsPerCell;
                            FillRect(px + 2, py + 2, PixelsPerCell - 4, PixelsPerCell - 4, fill);
                            // Subtle top-left inner highlight for clean paper-card feel
                            Color32 hi = Lighten(fill, 18);
                            FillRect(px + 3, py + PixelsPerCell - 4, PixelsPerCell - 6, 1, hi);
                            FillRect(px + 3, py + 3, 1, PixelsPerCell - 6, hi);
                        }
                    }
                }
            }

            // 3. Crisp coordinate grid lines + outer frame
            for (int x = 0; x <= _gridW; x++)
            {
                int gx = Mathf.Clamp(x * PixelsPerCell, 0, _texW - 1);
                Color32 gc = (x % 4 == 0) ? ColGridMajor : ColGridMinor;
                FillRect(gx, 0, 1, _texH, gc);
            }
            for (int y = 0; y <= _gridH; y++)
            {
                int gy = Mathf.Clamp(y * PixelsPerCell, 0, _texH - 1);
                Color32 gc = (y % 4 == 0) ? ColGridMajor : ColGridMinor;
                FillRect(0, gy, _texW, 1, gc);
            }
            DrawRectOutline(0, 0, _texW, _texH, 2, ColGridMajor);

            // 4. Pins & Memo corner badges
            if (map != null)
            {
                for (int y = 0; y < _gridH; y++)
                {
                    for (int x = 0; x < _gridW; x++)
                    {
                        var cell = map.GetCell(x, y);
                        int px = x * PixelsPerCell;
                        int py = y * PixelsPerCell;

                        if (cell.Pin != MapPinType.None)
                        {
                            DrawPinIcon(px, py, cell.Pin);
                        }

                        if (!string.IsNullOrEmpty(cell.Memo))
                        {
                            // Folded lime memo triangle in top-right corner of the cell
                            for (int row = 0; row < 9; row++)
                            {
                                FillRect(px + PixelsPerCell - 3 - row, py + PixelsPerCell - 3 - (8 - row), row + 1, 1, ColLime);
                            }
                            FillRect(px + PixelsPerCell - 12, py + PixelsPerCell - 12, 2, 2, ColPinDark);
                        }
                    }
                }

                // 5. Hand-drawn symmetric wall lines (drawn over grid & floors for unmistakable silhouette!)
                for (int y = 0; y < _gridH; y++)
                {
                    for (int x = 0; x < _gridW; x++)
                    {
                        WallEdgeMask w = map.GetCell(x, y).Walls;
                        if (w == WallEdgeMask.None) continue;

                        int px = x * PixelsPerCell;
                        int py = y * PixelsPerCell;
                        if ((w & WallEdgeMask.North) != 0) DrawWallBarHorizontal(px, py + PixelsPerCell - 3, ColWallFill, ColWallInk);
                        if ((w & WallEdgeMask.South) != 0) DrawWallBarHorizontal(px, py - 1, ColWallFill, ColWallInk);
                        if ((w & WallEdgeMask.East)  != 0) DrawWallBarVertical(px + PixelsPerCell - 3, py, ColWallFill, ColWallInk);
                        if ((w & WallEdgeMask.West)  != 0) DrawWallBarVertical(px - 1, py, ColWallFill, ColWallInk);
                    }
                }
            }

            // 6. Selected Memo cell frame
            if (selectedMemoCell.HasValue)
            {
                var sc = selectedMemoCell.Value;
                if (sc.X >= 0 && sc.X < _gridW && sc.Y >= 0 && sc.Y < _gridH)
                {
                    DrawRectOutline(sc.X * PixelsPerCell + 2, sc.Y * PixelsPerCell + 2, PixelsPerCell - 4, PixelsPerCell - 4, 2, ColSelected);
                }
            }

            // 7. Live hover highlight (edge highlight in Wall Pen mode, cell frame otherwise)
            if (hoveredCell.HasValue)
            {
                var hc = hoveredCell.Value;
                if (hc.X >= 0 && hc.X < _gridW && hc.Y >= 0 && hc.Y < _gridH)
                {
                    int px = hc.X * PixelsPerCell;
                    int py = hc.Y * PixelsPerCell;
                    if (hoveredWallEdge.HasValue)
                    {
                        switch (hoveredWallEdge.Value)
                        {
                            case CardinalDirection.North: FillRect(px, py + PixelsPerCell - 4, PixelsPerCell, 5, ColHover); break;
                            case CardinalDirection.South: FillRect(px, py - 1, PixelsPerCell, 5, ColHover); break;
                            case CardinalDirection.East:  FillRect(px + PixelsPerCell - 4, py, 5, PixelsPerCell, ColHover); break;
                            default:                      FillRect(px - 1, py, 5, PixelsPerCell, ColHover); break;
                        }
                    }
                    else
                    {
                        DrawRectOutline(px + 1, py + 1, PixelsPerCell - 2, PixelsPerCell - 2, 2, ColHover);
                    }
                }
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        }

        private void DrawWallBarHorizontal(int px, int py, Color32 fill, Color32 ink)
        {
            int t = _pixelsPerCell >= 40 ? 4 : 3;
            FillRect(px - 1, py - 1, _pixelsPerCell + 2, t + 2, ink);
            FillRect(px, py, _pixelsPerCell, t, fill);
        }

        private void DrawWallBarVertical(int px, int py, Color32 fill, Color32 ink)
        {
            int t = _pixelsPerCell >= 40 ? 4 : 3;
            FillRect(px - 1, py - 1, t + 2, _pixelsPerCell + 2, ink);
            FillRect(px, py, t, _pixelsPerCell, fill);
        }

        private void DrawPinIcon(int px, int py, MapPinType pin)
        {
            int cx = px + _pixelsPerCell / 2;
            int cy = py + _pixelsPerCell / 2;
            float k = _pixelsPerCell / 48f;
            int S(float v) => Mathf.Max(1, Mathf.RoundToInt(v * k));
            int O(float v) => Mathf.RoundToInt(v * k);

            switch (pin)
            {
                case MapPinType.Door:
                    FillRect(cx - O(9), cy - O(11), S(18), S(22), ColPinDark);
                    FillRect(cx - O(7), cy - O(9), S(14), S(18), ColPinDoor);
                    FillRect(cx + O(2), cy - O(1), S(3), S(3), ColWallFill);
                    break;

                case MapPinType.OneWayShortcut:
                    FillRect(cx - O(11), cy - O(8), S(22), S(16), ColPinDark);
                    FillRect(cx - O(9), cy - O(3), S(12), S(6), ColPinShort);
                    int tipLen = S(7);
                    for (int i = 0; i < tipLen; i++)
                    {
                        int halfH = Mathf.Max(0, tipLen - 1 - i);
                        FillRect(cx + O(2) + i, cy - halfH, 1, halfH * 2 + 1, ColPinShort);
                    }
                    break;

                case MapPinType.TreasureClosed:
                    FillRect(cx - O(11), cy - O(9), S(22), S(18), ColPinDark);
                    FillRect(cx - O(9), cy - O(7), S(18), S(14), ColPinChest);
                    FillRect(cx - O(9), cy + O(1), S(18), S(2), ColPinDark);
                    FillRect(cx - O(2), cy - O(2), S(4), S(6), ColWallFill);
                    break;

                case MapPinType.TreasureOpened:
                    FillRect(cx - O(11), cy - O(9), S(22), S(16), ColPinDark);
                    FillRect(cx - O(9), cy - O(7), S(18), S(10), ColPinChestOp);
                    FillRect(cx - O(9), cy + O(3), S(18), S(3), ColWallFill);
                    FillRect(cx - O(4), cy - O(3), S(3), S(3), ColPinShort);
                    FillRect(cx - O(1), cy - O(5), S(3), S(3), ColPinShort);
                    FillRect(cx + O(2), cy - O(2), S(4), S(4), ColPinShort);
                    break;

                case MapPinType.Stairs:
                    FillRect(cx - O(11), cy - O(11), S(22), S(22), ColPinDark);
                    FillRect(cx - O(9), cy - O(9), S(18), S(4), ColPinStairs);
                    FillRect(cx - O(5), cy - O(4), S(14), S(4), ColPinStairs);
                    FillRect(cx - O(1), cy + O(1), S(10), S(4), ColPinStairs);
                    FillRect(cx + O(3), cy + O(6), S(6), S(3), ColPinStairs);
                    break;

                case MapPinType.FoeMarker:
                    DrawDiamond(cx, cy, S(12), ColPinDark);
                    DrawDiamond(cx, cy, S(10), ColPinFoe);
                    DrawDiamond(cx, cy, S(4), ColWallFill);
                    break;

                case MapPinType.EventExclamation:
                    FillRect(cx - O(9), cy - O(11), S(18), S(22), ColPinDark);
                    FillRect(cx - O(3), cy - O(1), S(6), S(10), ColPinEvent);
                    FillRect(cx - O(3), cy - O(8), S(6), S(5), ColPinEvent);
                    break;

                case MapPinType.GatherPoint:
                    DrawDiamond(cx, cy, S(11), ColPinDark);
                    FillRect(cx - O(2), cy - O(9), S(4), S(18), ColPinGather);
                    FillRect(cx - O(9), cy - O(2), S(18), S(4), ColPinGather);
                    FillRect(cx - O(4), cy - O(4), S(8), S(8), ColWallFill);
                    break;
            }
        }

        private void DrawDiamond(int cx, int cy, int r, Color32 col)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                int span = r - Mathf.Abs(dy);
                FillRect(cx - span, cy + dy, span * 2 + 1, 1, col);
            }
        }

        private void DrawRectOutline(int x, int y, int w, int h, int thickness, Color32 col)
        {
            FillRect(x, y, w, thickness, col);
            FillRect(x, y + h - thickness, w, thickness, col);
            FillRect(x, y, thickness, h, col);
            FillRect(x + w - thickness, y, thickness, h, col);
        }

        private void FillRect(int x, int y, int w, int h, Color32 col)
        {
            int x0 = Mathf.Max(0, x);
            int y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(_texW, x + w);
            int y1 = Mathf.Min(_texH, y + h);
            for (int py = y0; py < y1; py++)
            {
                int rowOffset = py * _texW;
                for (int px = x0; px < x1; px++)
                {
                    _pixels[rowOffset + px] = col;
                }
            }
        }

        private static Color32 GetFloorColor(MapPaintColor c)
        {
            switch (c)
            {
                case MapPaintColor.FloorSafe:    return ColFloorSafe;
                case MapPaintColor.FloorHazard:  return ColFloorHaz;
                case MapPaintColor.FloorSpecial: return ColFloorSpec;
                default:                         return ColFloorStd;
            }
        }

        private static Color32 Lighten(Color32 c, int delta)
        {
            return new Color32(
                (byte)Mathf.Clamp(c.r + delta, 0, 255),
                (byte)Mathf.Clamp(c.g + delta, 0, 255),
                (byte)Mathf.Clamp(c.b + delta, 0, 255),
                c.a
            );
        }

        /// <summary>
        /// Generates a crisp 32x32 upward-pointing directional chevron sprite for the live Player arrow overlay.
        /// </summary>
        public static Sprite CreatePlayerArrowSprite()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Spr_MapPlayerArrow",
                filterMode = FilterMode.Point
            };
            var px = new Color32[size * size];
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            Color32 outline = new Color32(18, 22, 30, 255);
            Color32 fill = Chu2uPalette.UiAccentLime;
            Color32 tip = new Color32(255, 255, 255, 255);

            for (int y = 4; y < 29; y++)
            {
                float t = (y - 4f) / 24f;
                int halfW = Mathf.RoundToInt((1f - t) * 11f);
                int cutout = y < 11 ? Mathf.RoundToInt((11 - y) * 0.7f) : -1;
                for (int x = 16 - halfW - 2; x <= 16 + halfW + 2; x++)
                {
                    if (x < 0 || x >= size) continue;
                    int dx = Mathf.Abs(x - 16);
                    if (dx <= cutout) continue;
                    bool isInner = dx <= halfW && y > 5 && y < 27 && (cutout < 0 || dx > cutout + 1);
                    px[y * size + x] = isInner ? (y > 22 ? tip : fill) : outline;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        /// <summary>
        /// Generates a crisp 32x32 crimson diamond-eye sprite for the live visible FOE blip overlay.
        /// </summary>
        public static Sprite CreateFoeBlipSprite()
        {
            return CreateDiamondBlipSprite("Spr_MapFoeBlip", Chu2uPalette.RadarDangerRed, new Color32(255, 232, 130, 255));
        }

        /// <summary>
        /// Generates a crisp 32x32 amber-gold diamond sprite for Refrain-style wandering dungeon enemies.
        /// </summary>
        public static Sprite CreateWanderingBlipSprite()
        {
            return CreateDiamondBlipSprite("Spr_MapWanderingBlip", Chu2uPalette.RadarWarnYellow, new Color32(255, 255, 255, 255));
        }

        private static Sprite CreateDiamondBlipSprite(string name, Color32 mainCol, Color32 coreCol)
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point
            };
            var px = new Color32[size * size];
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            Color32 outline = new Color32(22, 18, 28, 255);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dist = Mathf.Abs(x - 16) + Mathf.Abs(y - 16);
                    if (dist <= 13)
                    {
                        if (dist <= 4) px[y * size + x] = coreCol;
                        else if (dist <= 10) px[y * size + x] = mainCol;
                        else px[y * size + x] = outline;
                    }
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
