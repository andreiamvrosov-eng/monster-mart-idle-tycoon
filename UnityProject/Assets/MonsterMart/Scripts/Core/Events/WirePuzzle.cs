using System;

namespace MonsterMart.Core
{
    /// <summary>
    /// Головоломка «почини проводку»: клетки с проводами поворачиваются на четверть оборота,
    /// нужно провести ток от левого края к правому. Решение всегда существует.
    /// </summary>
    public sealed class WirePuzzle
    {
        public const int North = 1, East = 2, South = 4, West = 8;

        public readonly int Size;
        private readonly int[] _links;
        private readonly bool[] _powered;

        public WirePuzzle(Rng random, int size)
        {
            Size = Math.Max(3, size);
            _links = new int[Size * Size];
            _powered = new bool[Size * Size];
            StartRow = random.Range(0, Size);
            Build(random);
        }

        public int StartRow { get; private set; }
        public int EndRow { get; private set; }
        public bool Solved { get; private set; }

        /// <summary>Провода клетки: сумма North, East, South, West.</summary>
        public int Links(int cell) { return _links[cell]; }
        public bool Powered(int cell) { return _powered[cell]; }

        private void Build(Rng random)
        {
            // Дорожка от левого края к правому: в каждом столбце немного вверх или вниз, затем вправо.
            int row = StartRow;
            for (int col = 0; col < Size; col++)
            {
                int target = col == Size - 1 ? row : random.Range(0, Size);
                int enter = West;
                while (row != target)
                {
                    int step = target > row ? 1 : -1;
                    _links[row * Size + col] = enter | (step > 0 ? North : South);
                    enter = step > 0 ? South : North;
                    row += step;
                }
                _links[row * Size + col] = enter | East;
            }
            EndRow = row;
            int[] shapes = { North | South, North | East, North | East | South, North | East };
            for (int i = 0; i < _links.Length; i++) if (_links[i] == 0) _links[i] = shapes[random.Range(0, shapes.Length)];
            do
            {
                for (int i = 0; i < _links.Length; i++)
                    for (int k = random.Range(0, 4); k > 0; k--) _links[i] = Turn(_links[i]);
                Trace();
            }
            while (Solved);
        }

        private static int Turn(int links) { return ((links << 1) & 15) | (links >> 3); }

        /// <summary>Повернуть клетку по часовой стрелке. Возвращает true, если цепь замкнулась.</summary>
        public bool Rotate(int cell)
        {
            if (Solved || cell < 0 || cell >= _links.Length) return Solved;
            _links[cell] = Turn(_links[cell]);
            Trace();
            return Solved;
        }

        private void Trace()
        {
            Array.Clear(_powered, 0, _powered.Length);
            Solved = false;
            int start = StartRow * Size;
            if ((_links[start] & West) != 0) Spread(start);
        }

        private void Spread(int cell)
        {
            if (_powered[cell]) return;
            _powered[cell] = true;
            int col = cell % Size, row = cell / Size, l = _links[cell];
            if (row == EndRow && col == Size - 1 && (l & East) != 0) Solved = true;
            if ((l & North) != 0 && row + 1 < Size && (_links[cell + Size] & South) != 0) Spread(cell + Size);
            if ((l & South) != 0 && row > 0 && (_links[cell - Size] & North) != 0) Spread(cell - Size);
            if ((l & East) != 0 && col + 1 < Size && (_links[cell + 1] & West) != 0) Spread(cell + 1);
            if ((l & West) != 0 && col > 0 && (_links[cell - 1] & East) != 0) Spread(cell - 1);
        }
    }
}
