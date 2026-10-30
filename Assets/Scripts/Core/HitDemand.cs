using System;
using System.Collections.Generic;

namespace LoopBlast.Core
{
    /// <summary>
    /// The one definition of Hit Demand (D21, I1): how many hits of each Color
    /// the Board needs before it is clear. The validator, the level editor's
    /// queue generator and the solver call this and nothing else. A Cube is a
    /// demand of 1 of its Color; every Board Element adds
    /// <see cref="ElementRules.HitDemand"/> to its Color, except a Pipe, which
    /// adds each stage's capacity to that stage's Color (D47).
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

            return PerColor(level.Board, level.Elements, level.Palette.Count);
        }

        /// <summary>
        /// Demand per Color of a Board and its elements, one entry per Color
        /// 0..paletteCount-1. Exists for the level editor, which works on drafts
        /// that may have no queue yet and so cannot be a LevelData. Cubes and
        /// elements whose Color is at or beyond <paramref name="paletteCount"/>
        /// are not counted. A new array on every call.
        /// </summary>
        public static int[] PerColor(Board board, IReadOnlyList<BoardElement> elements, int paletteCount)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (elements == null)
            {
                throw new ArgumentNullException(nameof(elements));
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

            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                if (element != null && element.Type == ElementType.Pipe)
                {
                    // D47: each stage's capacity is demand of its own Color.
                    foreach (var stage in element.Stages)
                    {
                        if (stage.Color.Value < paletteCount)
                        {
                            demand[stage.Color.Value] += stage.Capacity;
                        }
                    }

                    continue;
                }

                // Elements without a Color (Keys) have no demand to add.
                if (element != null && element.Color.HasValue && element.Color.Value.Value < paletteCount)
                {
                    demand[element.Color.Value.Value] += ElementRules.HitDemand(element);
                }
            }

            return demand;
        }

        /// <summary>Sum of <see cref="PerColor(LevelData)"/>: the hits a won level takes in total.</summary>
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
