using System;
using System.Collections.Generic;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The one Key-to-Lock pairing rule (D30, D35), shared by the simulation and
    /// the stall search. A Key at board column x sits at the fraction
    /// (x + 0.5) / width, a Queue column c at (c + 0.5) / columns; the Key takes
    /// the free column whose fraction is nearest, ties to the left. Compared in
    /// integers (both sides scaled by 2 * width * columns), so it is exact.
    /// </summary>
    public static class KeyPairing
    {
        /// <summary>
        /// The column among those with <paramref name="isFree"/> true that is
        /// nearest to a Key at <paramref name="keyX"/> on a board
        /// <paramref name="boardWidth"/> wide, or -1 when none is free.
        /// </summary>
        public static int NearestColumn(int keyX, int boardWidth, IReadOnlyList<bool> isFree)
        {
            if (isFree == null)
            {
                throw new ArgumentNullException(nameof(isFree));
            }

            if (boardWidth < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(boardWidth), boardWidth, "Board width must be at least 1.");
            }

            var columnCount = isFree.Count;
            var best = -1;
            var bestDistance = long.MaxValue;
            for (var column = 0; column < columnCount; column++)
            {
                if (!isFree[column])
                {
                    continue;
                }

                // Ascending columns with a strict comparison keep the left one on a tie.
                var distance = Math.Abs((2L * keyX + 1) * columnCount - (2L * column + 1) * boardWidth);
                if (distance < bestDistance)
                {
                    best = column;
                    bestDistance = distance;
                }
            }

            return best;
        }
    }
}
