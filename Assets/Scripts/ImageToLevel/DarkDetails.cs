using System;
using System.Collections.Generic;

namespace LoopBlast.ImageToLevel
{
    /// <summary>Outcome of <see cref="DarkDetails.Reassign"/>. Immutable.</summary>
    public sealed class DarkDetailResult
    {
        private readonly int[,] grid;
        private readonly bool[,] detailCells;

        /// <summary>Cells of a too-small dark colour that took another colour of the Board so they stay visible.</summary>
        public int RecolouredCells { get; }

        /// <summary>Cells of a too-small dark colour that found no other colour and joined the fill around them.</summary>
        public int LostCells { get; }

        /// <summary>Cells in small dark parts (fewer cells than one Shooter's Ammo), which count rounding must not remove.</summary>
        public int DetailCells { get; }

        internal DarkDetailResult(int[,] grid, bool[,] detailCells, int recoloured, int lost)
        {
            this.grid = grid;
            this.detailCells = detailCells;
            RecolouredCells = recoloured;
            LostCells = lost;
            var count = 0;
            foreach (var cell in detailCells)
            {
                if (cell)
                {
                    count++;
                }
            }

            DetailCells = count;
        }

        /// <summary>A copy of the grid, [x, y].</summary>
        public int[,] ToGrid() => (int[,])grid.Clone();

        /// <summary>A copy of the detail mask, [x, y].</summary>
        public bool[,] ToMask() => (bool[,])detailCells.Clone();
    }

    /// <summary>
    /// Keeps small dark details (eyes) on the Board. Every colour needs at
    /// least one Shooter's worth of cells (I1a), so a dark colour with fewer
    /// cells cannot stay a colour of its own: each of its parts takes the
    /// darkest other colour on the Board that has enough cells, is not the
    /// fill around the part, and is at least the minimum colour distance from
    /// that fill; a part with no such colour joins the fill and is reported
    /// as lost. Parts of any dark colour with fewer cells than that are marked
    /// so count rounding takes its cells elsewhere.
    /// </summary>
    public static class DarkDetails
    {
        /// <summary>
        /// Reassigns the too-small dark colours of <paramref name="labels"/>
        /// (indices into <paramref name="colors"/>); the input is not changed.
        /// </summary>
        public static DarkDetailResult Reassign(
            int[,] labels, IReadOnlyList<bool> isDark, IReadOnlyList<NamedColor> colors, int minColorCells, double minDistance)
        {
            if (labels == null || isDark == null || colors == null)
            {
                throw new ArgumentNullException(labels == null ? nameof(labels) : isDark == null ? nameof(isDark) : nameof(colors));
            }

            var grid = (int[,])labels.Clone();
            var mask = new bool[grid.GetLength(0), grid.GetLength(1)];
            var limit = OkLabColor.ThresholdSquared(minDistance);
            var recoloured = 0;
            var lost = 0;
            var counts = Counts(grid, colors.Count);
            var original = (int[])counts.Clone();
            foreach (var component in LabelGrid.Components(labels))
            {
                var (fx, fy) = component[0];
                var label = labels[fx, fy];
                if (!isDark[label] || component.Count >= minColorCells)
                {
                    continue;
                }

                foreach (var (x, y) in component)
                {
                    mask[x, y] = true;
                }

                if (original[label] >= minColorCells)
                {
                    continue;
                }

                var surround = LabelGrid.NeighbourMajority(grid, component, label);
                var target = LabelGrid.Background;
                for (var c = 0; c < colors.Count; c++)
                {
                    if (c == label || c == surround || counts[c] < minColorCells || original[c] < minColorCells)
                    {
                        continue;
                    }

                    if (surround >= 0 && colors[c].Lab.DistanceSquared(colors[surround].Lab) < limit)
                    {
                        continue;
                    }

                    if (target < 0 || colors[c].Lab.L < colors[target].Lab.L)
                    {
                        target = c;
                    }
                }

                var final = target >= 0 ? target : surround;
                foreach (var (x, y) in component)
                {
                    grid[x, y] = final;
                    if (final < 0 || target < 0)
                    {
                        mask[x, y] = false;
                    }
                }

                counts[label] -= component.Count;
                if (final >= 0)
                {
                    counts[final] += component.Count;
                }

                if (target >= 0)
                {
                    recoloured += component.Count;
                }
                else
                {
                    lost += component.Count;
                }
            }

            return new DarkDetailResult(grid, mask, recoloured, lost);
        }

        private static int[] Counts(int[,] grid, int colorCount)
        {
            var counts = new int[colorCount];
            foreach (var value in grid)
            {
                if (value >= 0)
                {
                    counts[value]++;
                }
            }

            return counts;
        }
    }
}
