using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Поиск пути A* по сетке с последующим спрямлением. Память выделяется один раз.</summary>
    public sealed class PathFinder
    {
        private const int Straight = 10;
        private const int Diagonal = 14;

        private static readonly int[] StepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] StepZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private readonly NavGrid _grid;
        private readonly int[] _cost;
        private readonly int[] _parent;
        private readonly int[] _openStamp;
        private readonly int[] _closedStamp;
        private readonly int[] _heap;
        private readonly int[] _heapKey;
        private int _heapCount;
        private int _stamp;
        private readonly List<Vec2> _raw = new List<Vec2>(64);

        public PathFinder(NavGrid grid)
        {
            _grid = grid;
            int n = grid.CellCount;
            _cost = new int[n];
            _parent = new int[n];
            _openStamp = new int[n];
            _closedStamp = new int[n];
            _heap = new int[n * 8 + 8];
            _heapKey = new int[n * 8 + 8];
        }

        public NavGrid Grid { get { return _grid; } }

        /// <summary>
        /// Строит путь и записывает его точки в <paramref name="result"/> (без начальной точки).
        /// Последняя точка — ровно цель, даже если она стоит вплотную к мебели. false — пути нет.
        /// </summary>
        public bool Find(Vec2 from, Vec2 to, List<Vec2> result)
        {
            result.Clear();
            int start = _grid.NearestWalkable(from);
            int goal = _grid.NearestWalkable(to);
            if (start < 0 || goal < 0) return false;
            if (start == goal || (_grid.IsWalkable(from) && _grid.IsWalkable(to) && _grid.LineOfSight(from, to)))
            {
                result.Add(to);
                return true;
            }

            if (!Search(start, goal)) return false;

            _raw.Clear();
            for (int cell = goal; cell != start; cell = _parent[cell]) _raw.Add(_grid.CenterOf(cell));
            _raw.Reverse();
            Smooth(from, to, result);
            return true;
        }

        private bool Search(int start, int goal)
        {
            _stamp++;
            _heapCount = 0;
            _cost[start] = 0;
            _parent[start] = start;
            _openStamp[start] = _stamp;
            Push(start, Heuristic(start, goal));

            int columns = _grid.Columns;
            while (_heapCount > 0)
            {
                int current = Pop();
                if (_closedStamp[current] == _stamp) continue;
                _closedStamp[current] = _stamp;
                if (current == goal) return true;

                int col = current % columns, row = current / columns;
                for (int i = 0; i < 8; i++)
                {
                    int nc = col + StepX[i], nr = row + StepZ[i];
                    if (!_grid.IsWalkable(nc, nr)) continue;
                    // По диагонали — только если обе соседние клетки свободны, иначе срежем угол мебели.
                    if (i >= 4 && (!_grid.IsWalkable(col, nr) || !_grid.IsWalkable(nc, row))) continue;
                    int next = nr * columns + nc;
                    if (_closedStamp[next] == _stamp) continue;
                    int cost = _cost[current] + (i >= 4 ? Diagonal : Straight) + _grid.Penalty(next);
                    if (_openStamp[next] == _stamp && cost >= _cost[next]) continue;
                    _openStamp[next] = _stamp;
                    _cost[next] = cost;
                    _parent[next] = current;
                    Push(next, cost + Heuristic(next, goal));
                }
            }

            return false;
        }

        private int Heuristic(int a, int b)
        {
            int dx = Math.Abs(a % _grid.Columns - b % _grid.Columns);
            int dz = Math.Abs(a / _grid.Columns - b / _grid.Columns);
            return Straight * (dx + dz) + (Diagonal - 2 * Straight) * Math.Min(dx, dz);
        }

        /// <summary>Убирает лишние повороты: идём к самой дальней точке, которую видно напрямую.</summary>
        private void Smooth(Vec2 from, Vec2 to, List<Vec2> result)
        {
            Vec2 anchor = _grid.IsWalkable(from) ? from : _raw[0];
            if (!_grid.IsWalkable(from)) result.Add(anchor);
            int i = 0;
            while (i < _raw.Count)
            {
                int far = i;
                for (int k = _raw.Count - 1; k > i; k--)
                {
                    if (!_grid.LineOfSight(anchor, _raw[k])) continue;
                    far = k;
                    break;
                }

                anchor = _raw[far];
                result.Add(anchor);
                i = far + 1;
            }

            if (result.Count > 0 && _grid.IsWalkable(to))
            {
                Vec2 before = result.Count > 1 ? result[result.Count - 2] : from;
                if (_grid.IsWalkable(before) && _grid.LineOfSight(before, to)) result.RemoveAt(result.Count - 1);
            }

            result.Add(to);
        }

        private void Push(int cell, int key)
        {
            if (_heapCount >= _heap.Length) return;
            int i = _heapCount++;
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (_heapKey[parent] <= key) break;
                _heap[i] = _heap[parent];
                _heapKey[i] = _heapKey[parent];
                i = parent;
            }

            _heap[i] = cell;
            _heapKey[i] = key;
        }

        private int Pop()
        {
            int top = _heap[0];
            _heapCount--;
            if (_heapCount == 0) return top;
            int cell = _heap[_heapCount], key = _heapKey[_heapCount];
            int i = 0;
            while (true)
            {
                int child = i * 2 + 1;
                if (child >= _heapCount) break;
                if (child + 1 < _heapCount && _heapKey[child + 1] < _heapKey[child]) child++;
                if (_heapKey[child] >= key) break;
                _heap[i] = _heap[child];
                _heapKey[i] = _heapKey[child];
                i = child;
            }

            _heap[i] = cell;
            _heapKey[i] = key;
            return top;
        }
    }
}
