using System;
using System.Collections.Generic;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// Helpers on a label grid indexed [x, y] where -1 is background and any
    /// other value a colour: 4-connected components and the majority colour
    /// around a set of cells. Shared by cleanup and count rounding so both
    /// merge by the same rule.
    /// </summary>
    public static class LabelGrid
    {
        /// <summary>Label of a background cell.</summary>
        public const int Background = -1;

        /// <summary>The 4-connected components of one colour, each in scan order of discovery, components in scan order of their first cell.</summary>
        public static List<List<(int X, int Y)>> Components(int[,] grid)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            var width = grid.GetLength(0);
            var height = grid.GetLength(1);
            var seen = new bool[width, height];
            var components = new List<List<(int, int)>>();
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (grid[x, y] != Background && !seen[x, y])
                    {
                        components.Add(Flood(grid, x, y, seen));
                    }
                }
            }

            return components;
        }

        /// <summary>The 4-connected component of the colour at (x, y), found from that cell.</summary>
        public static List<(int X, int Y)> ComponentAt(int[,] grid, int x, int y) =>
            Flood(grid, x, y, new bool[grid.GetLength(0), grid.GetLength(1)]);

        /// <summary>
        /// The colour most common among the foreground cells 4-adjacent to
        /// <paramref name="cells"/> but not in it, ignoring <paramref name="exclude"/>
        /// (each neighbouring cell counted once). Ties go to the colour with more
        /// cells on the whole grid, then the lower index. -1 when no such neighbour exists.
        /// </summary>
        public static int NeighbourMajority(int[,] grid, List<(int X, int Y)> cells, int exclude)
        {
            var width = grid.GetLength(0);
            var height = grid.GetLength(1);
            var inside = new HashSet<(int, int)>(cells);
            var counted = new HashSet<(int, int)>();
            var votes = new SortedDictionary<int, int>();
            foreach (var (x, y) in cells)
            {
                foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                {
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height || inside.Contains((nx, ny)) || !counted.Add((nx, ny)))
                    {
                        continue;
                    }

                    var label = grid[nx, ny];
                    if (label == Background || label == exclude)
                    {
                        continue;
                    }

                    votes.TryGetValue(label, out var count);
                    votes[label] = count + 1;
                }
            }

            if (votes.Count == 0)
            {
                return Background;
            }

            var totals = Totals(grid);
            var best = Background;
            var bestVotes = -1;
            foreach (var pair in votes)
            {
                var total = totals.TryGetValue(pair.Key, out var t) ? t : 0;
                var bestTotal = best == Background ? -1 : totals[best];
                if (pair.Value > bestVotes || (pair.Value == bestVotes && total > bestTotal))
                {
                    best = pair.Key;
                    bestVotes = pair.Value;
                }
            }

            return best;
        }

        /// <summary>
        /// Among the colours of the foreground cells 4-adjacent to <paramref name="cells"/>
        /// but not in it (ignoring <paramref name="exclude"/>), the one whose colour in
        /// <paramref name="labs"/> is nearest <paramref name="own"/> in OKLab. Ties go
        /// to the colour touching more cells, then the lower index. -1 when no such
        /// neighbour exists.
        /// </summary>
        public static int NeighbourNearest(int[,] grid, List<(int X, int Y)> cells, int exclude, IReadOnlyList<OkLabColor> labs, OkLabColor own)
        {
            if (labs == null)
            {
                throw new ArgumentNullException(nameof(labs));
            }

            var width = grid.GetLength(0);
            var height = grid.GetLength(1);
            var inside = new HashSet<(int, int)>(cells);
            var counted = new HashSet<(int, int)>();
            var votes = new SortedDictionary<int, int>();
            foreach (var (x, y) in cells)
            {
                foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                {
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height || inside.Contains((nx, ny)) || !counted.Add((nx, ny)))
                    {
                        continue;
                    }

                    var label = grid[nx, ny];
                    if (label < 0 || label == exclude || label >= labs.Count)
                    {
                        continue;
                    }

                    votes.TryGetValue(label, out var count);
                    votes[label] = count + 1;
                }
            }

            var best = Background;
            var bestDistance = long.MaxValue;
            var bestVotes = -1;
            foreach (var pair in votes)
            {
                var distance = labs[pair.Key].DistanceSquared(own);
                if (distance < bestDistance || (distance == bestDistance && pair.Value > bestVotes))
                {
                    best = pair.Key;
                    bestDistance = distance;
                    bestVotes = pair.Value;
                }
            }

            return best;
        }

        /// <summary>Cells per colour.</summary>
        public static Dictionary<int, int> Totals(int[,] grid)
        {
            var totals = new Dictionary<int, int>();
            foreach (var label in grid)
            {
                if (label != Background)
                {
                    totals.TryGetValue(label, out var count);
                    totals[label] = count + 1;
                }
            }

            return totals;
        }

        private static (int, int)[] Neighbours8(int x, int y) => new[]
        {
            (x - 1, y - 1), (x, y - 1), (x + 1, y - 1),
            (x - 1, y), (x + 1, y),
            (x - 1, y + 1), (x, y + 1), (x + 1, y + 1)
        };

        private static List<(int X, int Y)> Flood(int[,] grid, int startX, int startY, bool[,] seen)
        {
            var width = grid.GetLength(0);
            var height = grid.GetLength(1);
            var label = grid[startX, startY];
            var cells = new List<(int, int)>();
            var queue = new Queue<(int, int)>();
            seen[startX, startY] = true;
            queue.Enqueue((startX, startY));
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                cells.Add((x, y));
                foreach (var (nx, ny) in Neighbours8(x, y))
                {
                    if (nx >= 0 && ny >= 0 && nx < width && ny < height && !seen[nx, ny] && grid[nx, ny] == label)
                    {
                        seen[nx, ny] = true;
                        queue.Enqueue((nx, ny));
                    }
                }
            }

            return cells;
        }
    }
}
