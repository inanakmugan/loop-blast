using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>Difficulty tier of a level; recolours the level UI (MECHANICS 10).</summary>
    public enum DifficultyTier
    {
        /// <summary>Normal (blue).</summary>
        Normal = 0,

        /// <summary>Hard (purple).</summary>
        Hard = 1,

        /// <summary>Very Hard (red).</summary>
        VeryHard = 2
    }

    /// <summary>
    /// The campaign's level count and the tier of each level, as data. Level files
    /// have no tier field yet (Module 26), so the table is the single source.
    /// </summary>
    public sealed class LevelTierTable
    {
        private readonly DifficultyTier[] tiers;

        /// <summary>Builds a table; index 0 is level 1. Throws when empty.</summary>
        public LevelTierTable(IReadOnlyList<DifficultyTier> tiersByLevel)
        {
            if (tiersByLevel == null || tiersByLevel.Count == 0)
            {
                throw new ArgumentException("A tier table needs at least one level.", nameof(tiersByLevel));
            }

            tiers = new DifficultyTier[tiersByLevel.Count];
            for (var i = 0; i < tiers.Length; i++)
            {
                tiers[i] = tiersByLevel[i];
            }
        }

        /// <summary>
        /// The 50-level campaign (D60): the Module 26 tiers for 1 to 40 (Hard 10, 14,
        /// 18, 21, 24, 27, 30, 34; Very Hard 28, 32, 36, 40) and for 41 to 50 the D60
        /// tiers with the Module 38 moves to the band each level measures in (D72:
        /// 045 Hard to Very Hard, 048 Very Hard to Hard), so Hard 42, 47, 48, 49 and
        /// Very Hard 44, 45, 50.
        /// </summary>
        public static readonly LevelTierTable Default = Build(50,
            new[] { 10, 14, 18, 21, 24, 27, 30, 34, 42, 47, 48, 49 },
            new[] { 28, 32, 36, 40, 44, 45, 50 });

        /// <summary>Number of levels in the campaign.</summary>
        public int LevelCount => tiers.Length;

        /// <summary>Tier of <paramref name="level"/> (1-based); throws outside the campaign.</summary>
        public DifficultyTier TierOf(int level)
        {
            if (level < 1 || level > tiers.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be 1..{tiers.Length}.");
            }

            return tiers[level - 1];
        }

        /// <summary>First level of <paramref name="tier"/>, or 0 when none.</summary>
        public int FirstLevelOf(DifficultyTier tier)
        {
            for (var i = 0; i < tiers.Length; i++)
            {
                if (tiers[i] == tier)
                {
                    return i + 1;
                }
            }

            return 0;
        }

        /// <summary>Builds a table of <paramref name="levelCount"/> Normal levels with the listed exceptions.</summary>
        public static LevelTierTable Build(int levelCount, IEnumerable<int> hardLevels, IEnumerable<int> veryHardLevels)
        {
            if (levelCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(levelCount), levelCount, "Level count must be at least 1.");
            }

            var list = new DifficultyTier[levelCount];
            Mark(list, hardLevels, DifficultyTier.Hard);
            Mark(list, veryHardLevels, DifficultyTier.VeryHard);
            return new LevelTierTable(list);
        }

        private static void Mark(DifficultyTier[] list, IEnumerable<int> levels, DifficultyTier tier)
        {
            foreach (var level in levels)
            {
                if (level < 1 || level > list.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(levels), level, $"{tier} level outside 1..{list.Length}.");
                }

                if (list[level - 1] != DifficultyTier.Normal)
                {
                    throw new ArgumentException($"Level {level} has two tiers.", nameof(levels));
                }

                list[level - 1] = tier;
            }
        }
    }
}
