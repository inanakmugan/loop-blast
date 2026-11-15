using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.ImageToLevel
{
    /// <summary>Outcome of step 6b. Immutable.</summary>
    public sealed class RoundingResult
    {
        private readonly int[,] grid;

        /// <summary>Cells removed per colour (input colour order) to reach a multiple of 10.</summary>
        public IReadOnlyList<int> RemovedPerColor { get; }

        /// <summary>Cells per colour (input order) moved to neighbours because the colour had too few cells.</summary>
        public IReadOnlyList<int> MergedPerColor { get; }

        /// <summary>Cells per colour (input order) after rounding; every value a multiple of 10.</summary>
        public IReadOnlyList<int> FinalCounts { get; }

        /// <summary>Colours (input order) left with no cell, dropped from the palette.</summary>
        public IReadOnlyList<int> DroppedColors { get; }

        /// <summary>Cells removed in total.</summary>
        public int RemovedTotal { get; }

        /// <summary>
        /// Per colour (input order) the colour its first merged part joined; -1 when that part became background or
        /// nothing was merged (see <see cref="MergedPerColor"/>).
        /// </summary>
        public IReadOnlyList<int> MergedInto { get; }

        internal RoundingResult(int[,] grid, int[] removed, int[] merged, int[] final, List<int> dropped, int[] mergedInto)
        {
            MergedInto = Array.AsReadOnly(mergedInto);
            this.grid = grid;
            RemovedPerColor = Array.AsReadOnly(removed);
            MergedPerColor = Array.AsReadOnly(merged);
            FinalCounts = Array.AsReadOnly(final);
            DroppedColors = dropped.AsReadOnly();
            var total = 0;
            foreach (var r in removed)
            {
                total += r;
            }

            RemovedTotal = total;
        }

        /// <summary>A copy of the rounded grid, [x, y], -1 for background, input colour indices.</summary>
        public int[,] ToGrid() => (int[,])grid.Clone();
    }

    /// <summary>
    /// Step 6b: every colour's cell count becomes a multiple of
    /// <see cref="LevelValidator.AmmoUnit"/>, because Queue Ammo comes in tens
    /// (I1a) and the queue generator rounds nothing. A colour with fewer cells
    /// than the minimum first joins its neighbours (whole components, smallest
    /// colour first, by <see cref="LabelGrid.NeighbourMajority"/>; with no
    /// coloured neighbour it becomes background). Then each colour loses its
    /// remainder (0 to 9 cells) one cell at a time, spread around its
    /// silhouette: of its outline cells (those with a background or off-Board
    /// 4-neighbour) the next to go is a single-cell tip before a diagonal
    /// corner before a straight edge, never by choice a cell that joins two
    /// parts; among equals the cell farthest from the cells this colour has
    /// already lost (for the first, farthest from the colour's centre), then
    /// scan order. So corners are trimmed all round the shape and a thin line
    /// shortens from both ends; cells are never all taken from one side.
    /// Protected cells (dark details) go only when nothing else is left.
    /// Integer arithmetic only.
    /// </summary>
    public static class CountRounding
    {
        private const int TipScore = 3;
        private const int CornerScore = 2;
        private const int EdgeScore = 1;
        private const int BridgeScore = 0;
        private const int CandidateTiers = 4;

        /// <summary>Rounds <paramref name="labels"/> with <paramref name="colorCount"/> colours; the input is not changed.</summary>
        public static RoundingResult Round(int[,] labels, int colorCount, int minColorCells) => Round(labels, colorCount, minColorCells, null);

        /// <summary>As <see cref="Round(int[,], int, int)"/>, sparing the cells set in <paramref name="protectedCells"/> while others can be taken.</summary>
        public static RoundingResult Round(int[,] labels, int colorCount, int minColorCells, bool[,] protectedCells) =>
            Round(labels, colorCount, minColorCells, protectedCells, null);

        /// <summary>
        /// As <see cref="Round(int[,], int, int, bool[,])"/>; with <paramref name="colorLabs"/>
        /// (one OKLab colour per input colour) a colour with too few cells joins the
        /// neighbouring colour nearest to it in OKLab (<see cref="LabelGrid.NeighbourNearest"/>),
        /// not the neighbouring majority, so a brown mast between red and yellow joins
        /// the colour it looks most like, not the one with the most cells beside it.
        /// </summary>
        public static RoundingResult Round(int[,] labels, int colorCount, int minColorCells, bool[,] protectedCells, IReadOnlyList<OkLabColor> colorLabs)
        {
            if (labels == null)
            {
                throw new ArgumentNullException(nameof(labels));
            }

            if (colorCount < 0 || minColorCells < 1)
            {
                throw new ArgumentOutOfRangeException(colorCount < 0 ? nameof(colorCount) : nameof(minColorCells));
            }

            var grid = (int[,])labels.Clone();
            var removed = new int[colorCount];
            var merged = new int[colorCount];
            var mergedInto = new int[colorCount];
            for (var c = 0; c < colorCount; c++)
            {
                mergedInto[c] = LabelGrid.Background;
            }

            // Small colours, fewest cells first (lower index on a tie), each component to its neighbouring majority.
            var counts = Counts(grid, colorCount);
            var small = new List<int>();
            for (var c = 0; c < colorCount; c++)
            {
                if (counts[c] > 0 && counts[c] < minColorCells)
                {
                    small.Add(c);
                }
            }

            small.Sort((a, b) =>
            {
                var byCount = counts[a].CompareTo(counts[b]);
                return byCount != 0 ? byCount : a.CompareTo(b);
            });

            foreach (var color in small)
            {
                var live = Counts(grid, colorCount)[color];
                if (live == 0 || live >= minColorCells)
                {
                    continue;
                }

                foreach (var component in LabelGrid.Components(grid))
                {
                    var (fx, fy) = component[0];
                    if (grid[fx, fy] != color)
                    {
                        continue;
                    }

                    var target = colorLabs != null && color < colorLabs.Count
                        ? LabelGrid.NeighbourNearest(grid, component, color, colorLabs, colorLabs[color])
                        : LabelGrid.NeighbourMajority(grid, component, color);
                    foreach (var (x, y) in component)
                    {
                        grid[x, y] = target;
                    }

                    if (merged[color] == 0)
                    {
                        mergedInto[color] = target;
                    }

                    merged[color] += component.Count;
                }
            }

            counts = Counts(grid, colorCount);
            for (var c = 0; c < colorCount; c++)
            {
                var remainder = counts[c] % LevelValidator.AmmoUnit;
                if (remainder == 0)
                {
                    continue;
                }

                Trim(grid, c, remainder, protectedCells);
                removed[c] = remainder;
            }

            var final = Counts(grid, colorCount);
            var dropped = new List<int>();
            for (var c = 0; c < colorCount; c++)
            {
                if (final[c] == 0)
                {
                    dropped.Add(c);
                }
            }

            return new RoundingResult(grid, removed, merged, final, dropped, mergedInto);
        }

        // Removes `remainder` cells of `color`, one at a time, each chosen on the grid as it then stands.
        private static void Trim(int[,] grid, int color, int remainder, bool[,] protectedCells)
        {
            var width = grid.GetLength(0);
            var height = grid.GetLength(1);
            long count = 0;
            long sumX = 0;
            long sumY = 0;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (grid[x, y] == color)
                    {
                        count++;
                        sumX += x;
                        sumY += y;
                    }
                }
            }

            var taken = new List<(int X, int Y)>();
            for (var i = 0; i < remainder; i++)
            {
                var found = false;
                for (var tier = 0; tier < CandidateTiers && !found; tier++)
                {
                    var bestX = -1;
                    var bestY = -1;
                    var bestScore = -1;
                    long bestSpread = -1;
                    for (var y = 0; y < height; y++)
                    {
                        for (var x = 0; x < width; x++)
                        {
                            if (grid[x, y] != color || !IsCandidate(grid, x, y, color, tier, protectedCells))
                            {
                                continue;
                            }

                            var score = Score(grid, x, y);
                            var spread = Spread(x, y, taken, count, sumX, sumY);
                            if (score > bestScore || (score == bestScore && spread > bestSpread))
                            {
                                bestX = x;
                                bestY = y;
                                bestScore = score;
                                bestSpread = spread;
                            }
                        }
                    }

                    if (bestX >= 0)
                    {
                        grid[bestX, bestY] = LabelGrid.Background;
                        taken.Add((bestX, bestY));
                        found = true;
                    }
                }
            }
        }

        // Tier 0: an outline cell that is not protected. Tier 1: an unprotected cell beside another colour. Tier 2: any
        // unprotected cell. Tier 3: any cell.
        private static bool IsCandidate(int[,] grid, int x, int y, int color, int tier, bool[,] protectedCells)
        {
            var isProtected = protectedCells != null && protectedCells[x, y];
            switch (tier)
            {
                case 0:
                    return !isProtected && OpenSides(grid, x, y) > 0;
                case 1:
                    return !isProtected && HasOtherNeighbour(grid, x, y, color);
                case 2:
                    return !isProtected;
                default:
                    return true;
            }
        }

        // How far the cell is from the cells already taken (the least squared distance); before any is taken, its squared
        // distance from the colour's centre, in coordinates scaled by the cell count so the centre is an integer point.
        private static long Spread(int x, int y, List<(int X, int Y)> taken, long count, long sumX, long sumY)
        {
            if (taken.Count == 0)
            {
                var dx = x * count - sumX;
                var dy = y * count - sumY;
                return dx * dx + dy * dy;
            }

            var least = long.MaxValue;
            foreach (var (tx, ty) in taken)
            {
                long dx = x - tx;
                long dy = y - ty;
                least = Math.Min(least, dx * dx + dy * dy);
            }

            return least;
        }

        // Tip (three or four open sides) before corner (two adjacent open sides) before edge (one) before a cell whose two
        // open sides are opposite, which joins two parts of the picture.
        private static int Score(int[,] grid, int x, int y)
        {
            var left = IsOpen(grid, x - 1, y);
            var right = IsOpen(grid, x + 1, y);
            var up = IsOpen(grid, x, y - 1);
            var down = IsOpen(grid, x, y + 1);
            var open = (left ? 1 : 0) + (right ? 1 : 0) + (up ? 1 : 0) + (down ? 1 : 0);
            if (open >= 3)
            {
                return TipScore;
            }

            if (open == 2)
            {
                return (left && right) || (up && down) ? BridgeScore : CornerScore;
            }

            return open == 1 ? EdgeScore : BridgeScore;
        }

        private static int[] Counts(int[,] grid, int colorCount)
        {
            var counts = new int[colorCount];
            foreach (var label in grid)
            {
                if (label >= 0 && label < colorCount)
                {
                    counts[label]++;
                }
            }

            return counts;
        }

        private static bool IsOpen(int[,] grid, int x, int y) =>
            x < 0 || y < 0 || x >= grid.GetLength(0) || y >= grid.GetLength(1) || grid[x, y] == LabelGrid.Background;

        // 4-neighbours that are background or off the Board.
        private static int OpenSides(int[,] grid, int x, int y) =>
            (IsOpen(grid, x - 1, y) ? 1 : 0) + (IsOpen(grid, x + 1, y) ? 1 : 0) + (IsOpen(grid, x, y - 1) ? 1 : 0) + (IsOpen(grid, x, y + 1) ? 1 : 0);

        private static bool HasOtherNeighbour(int[,] grid, int x, int y, int color)
        {
            foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
            {
                if (IsOpen(grid, nx, ny) || grid[nx, ny] != color)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
