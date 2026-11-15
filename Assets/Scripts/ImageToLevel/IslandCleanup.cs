using System;
using System.Collections.Generic;

namespace LoopBlast.ImageToLevel
{
    /// <summary>Outcome of step 6. Immutable.</summary>
    public sealed class CleanupResult
    {
        private readonly int[,] grid;

        /// <summary>Cells in islands below the size threshold before cleanup (the noise measure of step 7).</summary>
        public int NoiseCells { get; }

        /// <summary>Cells whose colour changed or that became background.</summary>
        public int ChangedCells { get; }

        /// <summary>Islands that joined a neighbouring colour.</summary>
        public int IslandsMerged { get; }

        /// <summary>Islands with no coloured neighbour that became background.</summary>
        public int SpecksRemoved { get; }

        /// <summary>Passes until no island below the threshold was left.</summary>
        public int Passes { get; }

        internal CleanupResult(int[,] grid, int noise, int changed, int merged, int specks, int passes)
        {
            this.grid = grid;
            NoiseCells = noise;
            ChangedCells = changed;
            IslandsMerged = merged;
            SpecksRemoved = specks;
            Passes = passes;
        }

        /// <summary>A copy of the cleaned grid, [x, y], -1 for background.</summary>
        public int[,] ToGrid() => (int[,])grid.Clone();
    }

    /// <summary>
    /// Step 6: islands of one colour smaller than the threshold join the
    /// colour most common around them (<see cref="LabelGrid.NeighbourMajority"/>);
    /// an island with no coloured neighbour is a speck and becomes background.
    /// Islands are handled smallest first, then by first cell in scan order,
    /// against the live grid (an island that has grown past the threshold
    /// through an earlier merge is left alone), and passes repeat until none is
    /// left. A single isolated cell is an island of size 1, so a threshold of 2
    /// or more always removes it.
    /// </summary>
    public static class IslandCleanup
    {
        /// <summary>Cleans <paramref name="labels"/> (indexed [x, y], -1 background); the input is not changed.</summary>
        public static CleanupResult Clean(int[,] labels, int minIslandSize) => Clean(labels, minIslandSize, null);

        /// <summary>
        /// As <see cref="Clean(int[,], int)"/>, but islands of a colour whose entry in
        /// <paramref name="protectedLabels"/> is true are left alone and not counted
        /// as noise (dark details such as eyes are small on purpose).
        /// </summary>
        public static CleanupResult Clean(int[,] labels, int minIslandSize, IReadOnlyList<bool> protectedLabels)
        {
            if (labels == null)
            {
                throw new ArgumentNullException(nameof(labels));
            }

            if (minIslandSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(minIslandSize), minIslandSize, "Must be positive.");
            }

            var original = (int[,])labels.Clone();
            var grid = (int[,])labels.Clone();
            var noise = 0;
            var merged = 0;
            var specks = 0;
            var passes = 0;
            var limit = grid.Length + 1;
            while (passes < limit)
            {
                var small = new List<List<(int X, int Y)>>();
                foreach (var component in LabelGrid.Components(grid))
                {
                    var componentLabel = grid[component[0].X, component[0].Y];
                    var isProtected = protectedLabels != null && componentLabel < protectedLabels.Count && protectedLabels[componentLabel];
                    if (component.Count < minIslandSize && !isProtected)
                    {
                        small.Add(component);
                    }
                }

                if (passes == 0)
                {
                    foreach (var island in small)
                    {
                        noise += island.Count;
                    }
                }

                if (small.Count == 0)
                {
                    break;
                }

                passes++;
                small.Sort((a, b) =>
                {
                    var bySize = a.Count.CompareTo(b.Count);
                    return bySize != 0 ? bySize : ScanIndex(a[0], grid).CompareTo(ScanIndex(b[0], grid));
                });

                foreach (var island in small)
                {
                    var (fx, fy) = island[0];
                    var label = grid[fx, fy];
                    if (label == LabelGrid.Background)
                    {
                        continue;
                    }

                    var live = LabelGrid.ComponentAt(grid, fx, fy);
                    if (live.Count >= minIslandSize)
                    {
                        continue;
                    }

                    var target = LabelGrid.NeighbourMajority(grid, live, label);
                    foreach (var (x, y) in live)
                    {
                        grid[x, y] = target;
                    }

                    if (target == LabelGrid.Background)
                    {
                        specks++;
                    }
                    else
                    {
                        merged++;
                    }
                }
            }

            var changed = 0;
            for (var y = 0; y < grid.GetLength(1); y++)
            {
                for (var x = 0; x < grid.GetLength(0); x++)
                {
                    if (grid[x, y] != original[x, y])
                    {
                        changed++;
                    }
                }
            }

            return new CleanupResult(grid, noise, changed, merged, specks, passes);
        }

        private static int ScanIndex((int X, int Y) cell, int[,] grid) => cell.Y * grid.GetLength(0) + cell.X;
    }
}
