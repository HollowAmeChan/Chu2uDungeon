using System.Collections.Generic;
using UnityEngine;

namespace Chu2uDungeon.Dungeon
{
    [CreateAssetMenu(fileName = "Floor01_SignalAtrium", menuName = "Chu2uDungeon/Dungeon Floor Asset")]
    public class DungeonFloorAsset : ScriptableObject
    {
        public string FloorDisplayName = "1F · 异常信号中庭";
        [Header("Safe Floor & Biome Theme")]
        public bool IsSafeFloor = false;
        public DungeonBiomeTheme BiomeTheme = DungeonBiomeTheme.OfficeSignalAtrium;
        [Range(0, 5)] public int DangerLevel = 1; // 0=Safe(0), 1=~30 steps, 5=~10 steps
        public int Width = 12;
        public int Height = 12;
        public GridCoord StartCoord = new GridCoord(2, 1);
        public CardinalDirection StartFacing = CardinalDirection.North;
        public DungeonCellData[] Cells = new DungeonCellData[144];
        public List<GridCoord> FoePatrolWaypoints = new List<GridCoord>();

        public List<GridCoord> InitialWanderingEnemyCoords = new List<GridCoord>();

        public bool TryFindProp(DungeonPropKind kind, out GridCoord coord)
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                var cell = GetCell(x, y);
                if (cell.Prop == kind && cell.IsWalkable)
                {
                    coord = new GridCoord(x, y);
                    return true;
                }
            }
            coord = default;
            return false;
        }

        public void EnsureSize(int w, int h)
        {
            w = Mathf.Clamp(w, 4, 48);
            h = Mathf.Clamp(h, 4, 48);
            if (Cells != null && Cells.Length == w * h && Width == w && Height == h) return;

            var next = new DungeonCellData[w * h];
            if (Cells != null)
            {
                int minW = Mathf.Min(Width, w);
                int minH = Mathf.Min(Height, h);
                for (int y = 0; y < minH; y++)
                {
                    for (int x = 0; x < minW; x++)
                    {
                        int oldIdx = y * Width + x;
                        if (oldIdx < Cells.Length) next[y * w + x] = Cells[oldIdx];
                    }
                }
            }
            Width = w;
            Height = h;
            Cells = next;
        }

        public DungeonCellData GetCell(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height || Cells == null) return default;
            return Cells[y * Width + x];
        }

        public void SetCell(int x, int y, DungeonCellData cell)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height || Cells == null) return;
            Cells[y * Width + x] = cell;
        }

        public void SetSymmetricEdge(int x, int y, CardinalDirection dir, DungeonEdgeKind kind)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;
            var c = GetCell(x, y);
            c.SetEdge(dir, kind);
            SetCell(x, y, c);

            dir.ToDelta(out int dx, out int dy);
            int nx = x + dx;
            int ny = y + dy;
            if (nx >= 0 && nx < Width && ny >= 0 && ny < Height)
            {
                var n = GetCell(nx, ny);
                // OneWayShortcut is stored on entry side only; other edge types mirror symmetrically
                if (kind == DungeonEdgeKind.OneWayShortcut)
                {
                    n.SetEdge(dir.Opposite(), DungeonEdgeKind.SolidWall);
                }
                else
                {
                    n.SetEdge(dir.Opposite(), kind);
                }
                SetCell(nx, ny, n);
            }
        }

        public DungeonFloorModel CreateRuntimeModel()
        {
            EnsureSize(Width, Height);
            var model = new DungeonFloorModel(Width, Height, Cells, StartCoord, StartFacing, IsSafeFloor);
            DungeonFovCalculator.RecomputeVisibility(model);
            return model;
        }
    }
}
