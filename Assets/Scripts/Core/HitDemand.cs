using System;

namespace LoopBlast.Core
{
    /// <summary>
    /// The one definition of Hit Demand (D21, I1): how many hits of each Color
    /// the Board needs before it is clear. The validator, the level editor's
    /// queue generator and the solver call this and nothing else. Every Board
    /// Element type adds its demand here and nowhere else; a new type is added
    /// by first writing the test of its demand. Today the Board holds Cubes
    /// only, each a demand of 1 of its Color.
    /// </summary>
    public static class HitDemand
    {
        /// <summary>Demand per Color, indexed by ColorId value, one entry per palette Color. A new array on every call.</summary>
        public static int[] PerColor(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            return PerColor(level.Board, level.Palette.Count);
        }

        /// <summary>
        /// Demand per Color of a Board alone, one entry per Color 0..paletteCount-1.
        /// Exists for the level editor's queue generator, which works on drafts that
        /// have no queue yet and so cannot be a LevelData. Colors on the Board at or
        /// beyond <paramref name="paletteCount"/> are not counted. A new array on every call.
        /// </summary>
        public static int[] PerColor(Board board, int paletteCount)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (paletteCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(paletteCount), paletteCount, "Palette count must not be negative.");
            }

            var demand = new int[paletteCount];
            for (var c = 0; c < demand.Length; c++)
            {
                demand[c] = board.CubeCount(new ColorId(c));
            }

            return demand;
        }

        /// <summary>Sum of <see cref="PerColor"/>: the hits a won level takes in total.</summary>
        public static int Total(LevelData level)
        {
            var demand = PerColor(level);
            var total = 0;
            for (var c = 0; c < demand.Length; c++)
            {
                total += demand[c];
            }

            return total;
        }
    }
}
