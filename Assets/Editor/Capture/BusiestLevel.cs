using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>What <see cref="BusiestLevel"/> needs to know of a campaign level.</summary>
    public readonly struct LevelSize
    {
        /// <summary>The size of campaign level <paramref name="number"/>.</summary>
        public LevelSize(int number, int cubes, int elements)
        {
            Number = number;
            Cubes = cubes;
            Elements = elements;
        }

        /// <summary>The level number, 1-based.</summary>
        public int Number { get; }

        /// <summary>Cubes on the Board at the start.</summary>
        public int Cubes { get; }

        /// <summary>Board Elements other than Cubes.</summary>
        public int Elements { get; }
    }

    /// <summary>
    /// Which level Measure Performance plays (Module 54). Cubes are most of what is drawn, but the levels with the most
    /// Cubes have few other Board Elements, so the choice is among the levels close to the largest: the one with the
    /// most elements. A rule instead of a number, so it stays right when levels change.
    /// </summary>
    public static class BusiestLevel
    {
        private const int WholePercent = 100;

        /// <summary>
        /// The level with the most elements among those with at least <paramref name="largestPercent"/> percent of the
        /// largest Cube count; ties go to more Cubes, then to the level listed first. Throws when there are no levels.
        /// </summary>
        public static LevelSize Pick(IReadOnlyList<LevelSize> levels, int largestPercent)
        {
            if (levels == null || levels.Count == 0)
            {
                throw new ArgumentException("There are no campaign levels to choose from.", nameof(levels));
            }

            var largest = 0;
            foreach (var level in levels)
            {
                largest = Math.Max(largest, level.Cubes);
            }

            LevelSize? best = null;
            foreach (var level in levels)
            {
                if (level.Cubes * WholePercent >= largest * largestPercent && (best == null || IsBusier(level, best.Value)))
                {
                    best = level;
                }
            }

            return best ?? throw new ArgumentOutOfRangeException(nameof(largestPercent), largestPercent, "Must be at most 100.");
        }

        private static bool IsBusier(LevelSize a, LevelSize b) =>
            a.Elements != b.Elements ? a.Elements > b.Elements : a.Cubes > b.Cubes;
    }
}
