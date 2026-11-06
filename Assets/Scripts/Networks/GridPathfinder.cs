using System.Collections.Generic;
using MarsColony.Building;
using UnityEngine;

namespace MarsColony.Networks
{
    /// <summary>
    /// Wyszukiwanie trasy po polach siatki (algorytm A*): od pola przy budynku A do pola przy budynku B,
    /// omijając zajęte pola. Ruch w 8 kierunkach, bez ścinania narożników budynków.
    /// Kable i rury mogą się krzyżować z innymi połączeniami.
    /// </summary>
    public static class GridPathfinder
    {
        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        /// <param name="slopeCost">Dodatkowy koszt za metr różnicy wysokości (tory nie lubią stromizn).</param>
        public static bool TryFindPath(BuildGrid grid, RectInt from, RectInt to, float slopeCost, List<Vector2Int> path)
        {
            path.Clear();
            int width = grid.Width;
            int count = width * grid.Depth;
            var cost = new float[count];
            var parent = new int[count];
            var closed = new bool[count];
            for (int i = 0; i < count; i++)
            {
                cost[i] = float.MaxValue;
                parent[i] = -1;
            }

            var goals = new HashSet<int>();
            foreach (Vector2Int cell in Neighbours(to))
            {
                if (grid.IsFree(cell)) goals.Add(Index(cell, width));
            }

            if (goals.Count == 0) return false;

            Vector2 goalCenter = to.center;
            var open = new MinHeap();
            foreach (Vector2Int cell in Neighbours(from))
            {
                if (!grid.IsFree(cell)) continue;
                int i = Index(cell, width);
                cost[i] = 0f;
                open.Push(i, Heuristic(cell, goalCenter));
            }

            int found = -1;
            while (open.Count > 0)
            {
                int current = open.Pop();
                if (closed[current]) continue;
                closed[current] = true;
                if (goals.Contains(current))
                {
                    found = current;
                    break;
                }

                var cell = new Vector2Int(current % width, current / width);
                float height = grid.CellCenterWorld(cell).y;
                foreach (Vector2Int dir in Directions)
                {
                    Vector2Int next = cell + dir;
                    if (!grid.IsFree(next)) continue;
                    // Po skosie tylko, gdy oba boczne pola są wolne (nie przechodzimy przez róg budynku).
                    if (dir.x != 0 && dir.y != 0 &&
                        (!grid.IsFree(new Vector2Int(cell.x + dir.x, cell.y)) || !grid.IsFree(new Vector2Int(cell.x, cell.y + dir.y))))
                    {
                        continue;
                    }

                    int n = Index(next, width);
                    if (closed[n]) continue;
                    float step = dir.x != 0 && dir.y != 0 ? 1.414f : 1f;
                    if (slopeCost > 0f) step += Mathf.Abs(grid.CellCenterWorld(next).y - height) * slopeCost;
                    float newCost = cost[current] + step;
                    if (newCost >= cost[n]) continue;
                    cost[n] = newCost;
                    parent[n] = current;
                    open.Push(n, newCost + Heuristic(next, goalCenter));
                }
            }

            if (found < 0) return false;
            for (int i = found; i >= 0; i = parent[i]) path.Add(new Vector2Int(i % width, i / width));
            path.Reverse();
            return true;
        }

        /// <summary>Pola stykające się z obszarem (bokiem).</summary>
        private static IEnumerable<Vector2Int> Neighbours(RectInt area)
        {
            for (int x = area.xMin; x < area.xMax; x++)
            {
                yield return new Vector2Int(x, area.yMin - 1);
                yield return new Vector2Int(x, area.yMax);
            }

            for (int y = area.yMin; y < area.yMax; y++)
            {
                yield return new Vector2Int(area.xMin - 1, y);
                yield return new Vector2Int(area.xMax, y);
            }
        }

        private static int Index(Vector2Int cell, int width) => cell.y * width + cell.x;

        private static float Heuristic(Vector2Int cell, Vector2 goal) => Vector2.Distance(cell + Vector2.one * 0.5f, goal);

        /// <summary>Prosta kolejka priorytetowa (najmniejszy klucz pierwszy).</summary>
        private class MinHeap
        {
            private readonly List<(int item, float key)> data = new List<(int, float)>();
            public int Count => data.Count;

            public void Push(int item, float key)
            {
                data.Add((item, key));
                int i = data.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (data[p].key <= data[i].key) break;
                    (data[p], data[i]) = (data[i], data[p]);
                    i = p;
                }
            }

            public int Pop()
            {
                int result = data[0].item;
                int last = data.Count - 1;
                data[0] = data[last];
                data.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, smallest = i;
                    if (l < data.Count && data[l].key < data[smallest].key) smallest = l;
                    if (r < data.Count && data[r].key < data[smallest].key) smallest = r;
                    if (smallest == i) break;
                    (data[smallest], data[i]) = (data[i], data[smallest]);
                    i = smallest;
                }

                return result;
            }
        }
    }
}
