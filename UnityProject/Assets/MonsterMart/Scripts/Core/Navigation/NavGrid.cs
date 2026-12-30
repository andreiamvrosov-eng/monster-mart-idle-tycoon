using System;

namespace MonsterMart.Core
{
    /// <summary>Сетка проходимости: стены и мебель закрывают клетки, вдоль них проход «дороже».</summary>
    public sealed class NavGrid
    {
        public readonly float OriginX;
        public readonly float OriginZ;
        public readonly float Cell;
        public readonly int Columns;
        public readonly int Rows;

        private readonly bool[] _blocked;
        private readonly byte[] _penalty;

        public NavGrid(float originX, float originZ, float width, float depth, float cell)
        {
            OriginX = originX;
            OriginZ = originZ;
            Cell = cell;
            Columns = (int)Math.Ceiling(width / cell);
            Rows = (int)Math.Ceiling(depth / cell);
            _blocked = new bool[Columns * Rows];
            _penalty = new byte[Columns * Rows];
        }

        public int CellCount { get { return _blocked.Length; } }

        public int ColumnOf(float x) { return (int)Math.Floor((x - OriginX) / Cell); }
        public int RowOf(float z) { return (int)Math.Floor((z - OriginZ) / Cell); }

        public Vec2 CenterOf(int index)
        {
            return new Vec2(OriginX + (index % Columns + 0.5f) * Cell, OriginZ + (index / Columns + 0.5f) * Cell);
        }

        public bool Inside(int col, int row) { return col >= 0 && row >= 0 && col < Columns && row < Rows; }

        public bool IsWalkable(int col, int row) { return Inside(col, row) && !_blocked[row * Columns + col]; }

        public bool IsWalkable(Vec2 p) { return IsWalkable(ColumnOf(p.x), RowOf(p.z)); }

        public byte Penalty(int index) { return _penalty[index]; }

        /// <summary>Закрыть клетки, чьи центры попадают в прямоугольник, расширенный на <paramref name="margin"/>.</summary>
        public void Block(float x0, float z0, float x1, float z1, float margin)
        {
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Columns; col++)
                {
                    Vec2 c = CenterOf(row * Columns + col);
                    if (c.x > x0 - margin && c.x < x1 + margin && c.z > z0 - margin && c.z < z1 + margin)
                        _blocked[row * Columns + col] = true;
                }
            }
        }

        /// <summary>Клетки рядом с препятствиями делаются дороже, чтобы покупатели не тёрлись о мебель.</summary>
        public void BakePenalties()
        {
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Columns; col++)
                {
                    int near = 0;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (!IsWalkable(col + dx, row + dz)) near++;
                    _penalty[row * Columns + col] = (byte)(near > 0 ? 6 : 0);
                }
            }
        }

        public bool LineOfSight(Vec2 a, Vec2 b)
        {
            float distance = Vec2.Distance(a, b);
            int steps = Math.Max(1, (int)Math.Ceiling(distance / (Cell * 0.25f)));
            for (int i = 0; i <= steps; i++)
                if (!IsWalkable(Vec2.Lerp(a, b, i / (float)steps))) return false;
            return true;
        }

        /// <summary>Ближайшая проходимая клетка или -1, если таких нет.</summary>
        public int NearestWalkable(Vec2 p)
        {
            int col = Math.Max(0, Math.Min(Columns - 1, ColumnOf(p.x)));
            int row = Math.Max(0, Math.Min(Rows - 1, RowOf(p.z)));
            if (IsWalkable(col, row)) return row * Columns + col;

            int best = -1;
            float bestDistance = float.MaxValue;
            int maxRing = Math.Max(Columns, Rows);
            for (int ring = 1; ring <= maxRing; ring++)
            {
                for (int dz = -ring; dz <= ring; dz++)
                {
                    for (int dx = -ring; dx <= ring; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != ring || !IsWalkable(col + dx, row + dz)) continue;
                        int index = (row + dz) * Columns + col + dx;
                        float d = (CenterOf(index) - p).LengthSquared;
                        if (d >= bestDistance) continue;
                        bestDistance = d;
                        best = index;
                    }
                }

                if (best >= 0) return best;
            }

            return -1;
        }
    }
}
