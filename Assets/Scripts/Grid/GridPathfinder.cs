using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Grid
{
    /// <summary>
    /// Caminho a pé no grid (A* em 8 direções). Células de construção bloqueiam; estrada custa menos,
    /// então os moradores preferem andar por ela. Quando a linha reta está livre, nem roda o A*:
    /// a maior parte das viagens (floresta, sucata) é em campo aberto.
    /// A busca tem limite de nós; se estourar, devolve falso e quem pediu anda em linha reta desviando.
    /// </summary>
    public class GridPathfinder
    {
        private const float DiagonalCost = 1.41421356f;

        private static readonly int[] NeighborX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] NeighborY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private readonly GridManager _grid;
        private readonly Dictionary<int, float> _costSoFar = new Dictionary<int, float>();
        private readonly Dictionary<int, int> _cameFrom = new Dictionary<int, int>();
        private readonly HashSet<int> _closed = new HashSet<int>();
        private readonly List<HeapNode> _open = new List<HeapNode>();
        private readonly List<GridCoordinate> _rawPath = new List<GridCoordinate>();

        private struct HeapNode
        {
            public int Index;
            public float Priority;
        }

        public float RoadCostMultiplier { get; set; } = 0.6f;
        public int MaxSearchNodes { get; set; } = 6000;

        public GridPathfinder(GridManager grid)
        {
            _grid = grid;
        }

        /// <summary>
        /// Preenche "waypoints" com pontos no mundo de "from" até "to" (o último é o próprio destino).
        /// Falso quando não achou caminho dentro do limite de busca.
        /// </summary>
        public bool TryFindPath(Vector3 from, Vector3 to, List<Vector3> waypoints)
        {
            waypoints.Clear();
            if (_grid == null)
            {
                waypoints.Add(to);
                return true;
            }

            if (!_grid.TryWorldToGrid(from, out GridCoordinate start) || !_grid.TryWorldToGrid(to, out GridCoordinate goal))
            {
                waypoints.Add(to);
                return true;
            }

            if (HasClearLine(start, goal))
            {
                waypoints.Add(to);
                return true;
            }

            if (IsBlocked(goal))
            {
                goal = NearestWalkable(goal, 4);
            }

            if (!Search(start, goal))
            {
                return false;
            }

            Smooth(waypoints);
            waypoints.Add(to);
            return true;
        }

        public bool IsBlocked(GridCoordinate cell)
        {
            return _grid.TryGetCell(cell, out GridCellData data) && data.OccupancyType == OccupancyType.Building;
        }

        /// <summary>Linha reta entre duas células sem atravessar construção (Bresenham).</summary>
        public bool HasClearLine(GridCoordinate a, GridCoordinate b)
        {
            int x = a.X;
            int y = a.Y;
            int dx = Mathf.Abs(b.X - a.X);
            int dy = Mathf.Abs(b.Y - a.Y);
            int stepX = a.X < b.X ? 1 : -1;
            int stepY = a.Y < b.Y ? 1 : -1;
            int error = dx - dy;

            while (true)
            {
                if (!(x == a.X && y == a.Y) && IsBlocked(new GridCoordinate(x, y)))
                {
                    return false;
                }

                if (x == b.X && y == b.Y)
                {
                    return true;
                }

                int doubled = error * 2;
                if (doubled > -dy)
                {
                    error -= dy;
                    x += stepX;
                }

                if (doubled < dx)
                {
                    error += dx;
                    y += stepY;
                }
            }
        }

        private bool Search(GridCoordinate start, GridCoordinate goal)
        {
            _costSoFar.Clear();
            _cameFrom.Clear();
            _closed.Clear();
            _open.Clear();
            _rawPath.Clear();

            int startIndex = ToIndex(start);
            int goalIndex = ToIndex(goal);
            _costSoFar[startIndex] = 0f;
            Push(startIndex, Heuristic(start, goal));

            int expanded = 0;
            while (_open.Count > 0)
            {
                int current = Pop();
                if (current == goalIndex)
                {
                    BuildRawPath(startIndex, goalIndex);
                    return true;
                }

                if (!_closed.Add(current))
                {
                    continue;
                }

                if (++expanded > MaxSearchNodes)
                {
                    return false;
                }

                ExpandNeighbors(current, goal);
            }

            return false;
        }

        private void ExpandNeighbors(int currentIndex, GridCoordinate goal)
        {
            GridCoordinate current = FromIndex(currentIndex);
            float currentCost = _costSoFar[currentIndex];

            for (int i = 0; i < NeighborX.Length; i++)
            {
                GridCoordinate next = new GridCoordinate(current.X + NeighborX[i], current.Y + NeighborY[i]);
                if (!_grid.IsInsideGrid(next) || IsBlocked(next))
                {
                    continue;
                }

                bool diagonal = i >= 4;
                if (diagonal && (IsBlocked(new GridCoordinate(current.X + NeighborX[i], current.Y))
                                 || IsBlocked(new GridCoordinate(current.X, current.Y + NeighborY[i]))))
                {
                    continue;
                }

                int nextIndex = ToIndex(next);
                if (_closed.Contains(nextIndex))
                {
                    continue;
                }

                float step = (diagonal ? DiagonalCost : 1f) * (_grid.IsRoadCell(next) ? RoadCostMultiplier : 1f);
                float newCost = currentCost + step;
                if (_costSoFar.TryGetValue(nextIndex, out float known) && known <= newCost)
                {
                    continue;
                }

                _costSoFar[nextIndex] = newCost;
                _cameFrom[nextIndex] = currentIndex;
                Push(nextIndex, newCost + Heuristic(next, goal));
            }
        }

        private void BuildRawPath(int startIndex, int goalIndex)
        {
            int current = goalIndex;
            while (current != startIndex)
            {
                _rawPath.Add(FromIndex(current));
                if (!_cameFrom.TryGetValue(current, out current))
                {
                    break;
                }
            }

            _rawPath.Reverse();
        }

        /// <summary>Corta os zigue-zagues: pula para o ponto mais distante ainda visível em linha reta.</summary>
        private void Smooth(List<Vector3> waypoints)
        {
            if (_rawPath.Count == 0)
            {
                return;
            }

            int anchor = 0;
            while (anchor < _rawPath.Count - 1)
            {
                int farthest = anchor + 1;
                for (int i = _rawPath.Count - 1; i > anchor + 1; i--)
                {
                    if (HasClearLine(_rawPath[anchor], _rawPath[i]))
                    {
                        farthest = i;
                        break;
                    }
                }

                waypoints.Add(_grid.GridToWorld(_rawPath[farthest]));
                anchor = farthest;
            }
        }

        private GridCoordinate NearestWalkable(GridCoordinate cell, int maxRadius)
        {
            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    for (int y = -radius; y <= radius; y++)
                    {
                        GridCoordinate candidate = new GridCoordinate(cell.X + x, cell.Y + y);
                        if (_grid.IsInsideGrid(candidate) && !IsBlocked(candidate))
                        {
                            return candidate;
                        }
                    }
                }
            }

            return cell;
        }

        private static float Heuristic(GridCoordinate a, GridCoordinate b)
        {
            int dx = Mathf.Abs(a.X - b.X);
            int dy = Mathf.Abs(a.Y - b.Y);
            return Mathf.Max(dx, dy) + (DiagonalCost - 1f) * Mathf.Min(dx, dy);
        }

        private int ToIndex(GridCoordinate cell) => cell.Y * _grid.GridWidth + cell.X;

        private GridCoordinate FromIndex(int index) => new GridCoordinate(index % _grid.GridWidth, index / _grid.GridWidth);

        // ---------- Fila de prioridade (heap binário mínimo) ----------

        private void Push(int index, float priority)
        {
            _open.Add(new HeapNode { Index = index, Priority = priority });
            int child = _open.Count - 1;
            while (child > 0)
            {
                int parent = (child - 1) / 2;
                if (_open[parent].Priority <= _open[child].Priority)
                {
                    break;
                }

                (_open[parent], _open[child]) = (_open[child], _open[parent]);
                child = parent;
            }
        }

        private int Pop()
        {
            int result = _open[0].Index;
            int last = _open.Count - 1;
            _open[0] = _open[last];
            _open.RemoveAt(last);

            int parent = 0;
            while (true)
            {
                int left = parent * 2 + 1;
                if (left >= _open.Count)
                {
                    break;
                }

                int right = left + 1;
                int smallest = right < _open.Count && _open[right].Priority < _open[left].Priority ? right : left;
                if (_open[parent].Priority <= _open[smallest].Priority)
                {
                    break;
                }

                (_open[parent], _open[smallest]) = (_open[smallest], _open[parent]);
                parent = smallest;
            }

            return result;
        }
    }
}
