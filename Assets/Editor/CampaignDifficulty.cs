using System;
using System.Globalization;
using LoopBlast.ImageToLevel;
using LoopBlast.Meta;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// The D60 verdict on one campaign level's measured mistake-loss rate: its
    /// tier from the tier table and the range the rate must fall in. That range
    /// is the tier's band from the Image to Level settings (the one place the
    /// bands are data), except for levels 1 to 9 and feature intro levels,
    /// which D60 holds to at most 20% (the Normal band's top) instead. The
    /// first Hard and first Very Hard levels are judged by their band only
    /// (Module 38). UI-free, so the Difficulty Report command stays thin.
    /// Immutable.
    /// </summary>
    public sealed class CampaignDifficulty
    {
        /// <summary>Levels up to this one are capped whatever they introduce (D60: levels 1 to 9).</summary>
        public const int LastEarlyLevel = 9;

        /// <summary>The level, 1-based.</summary>
        public int Level { get; }

        /// <summary>The level's tier in the table.</summary>
        public DifficultyTier Tier { get; }

        /// <summary>The measured mistake-loss percent.</summary>
        public int MistakeLossPercent { get; }

        /// <summary>Lowest percent allowed: the tier band's bottom, or 0 for a capped level.</summary>
        public int RangeMin { get; }

        /// <summary>Highest percent allowed: the tier band's top, or the cap for a capped level.</summary>
        public int RangeMax { get; }

        /// <summary>True when the 20% rule replaces the band (levels 1 to 9 and feature intro levels, not a tier's first level).</summary>
        public bool IsCapped { get; }

        /// <summary>True when the rate is inside <see cref="RangeMin"/>..<see cref="RangeMax"/>, ends included.</summary>
        public bool IsIn => MistakeLossPercent >= RangeMin && MistakeLossPercent <= RangeMax;

        private CampaignDifficulty(int level, DifficultyTier tier, int rate, int rangeMin, int rangeMax, bool isCapped)
        {
            Level = level;
            Tier = tier;
            MistakeLossPercent = rate;
            RangeMin = rangeMin;
            RangeMax = rangeMax;
            IsCapped = isCapped;
        }

        /// <summary>Judges <paramref name="mistakeLossPercent"/> for campaign level <paramref name="level"/>; throws outside the table.</summary>
        public static CampaignDifficulty Judge(
            int level, int mistakeLossPercent, LevelTierTable tiers, UnlockSchedule schedule, ImageToLevelSettings settings)
        {
            if (tiers == null)
            {
                throw new ArgumentNullException(nameof(tiers));
            }

            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var tier = tiers.TierOf(level);
            if (IsCappedLevel(level, tiers, schedule))
            {
                return new CampaignDifficulty(level, tier, mistakeLossPercent, 0, settings.BandMax(TargetTier.Normal), true);
            }

            var target = ToTarget(tier);
            return new CampaignDifficulty(level, tier, mistakeLossPercent, settings.BandMin(target), settings.BandMax(target), false);
        }

        /// <summary>
        /// True for levels 1 to <see cref="LastEarlyLevel"/> and for levels that
        /// introduce a booster, Queue feature or Board Element, except the first
        /// Hard and first Very Hard levels of <paramref name="tiers"/>.
        /// </summary>
        public static bool IsCappedLevel(int level, LevelTierTable tiers, UnlockSchedule schedule)
        {
            if (tiers == null)
            {
                throw new ArgumentNullException(nameof(tiers));
            }

            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            if (level == tiers.FirstLevelOf(DifficultyTier.Hard) || level == tiers.FirstLevelOf(DifficultyTier.VeryHard))
            {
                return false;
            }

            if (level <= LastEarlyLevel)
            {
                return true;
            }

            foreach (var feature in schedule.IntroducedAt(level))
            {
                var category = UnlockSchedule.CategoryOf(feature);
                if (category == FeatureCategory.Booster || category == FeatureCategory.QueueFeature || category == FeatureCategory.BoardElement)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>One report line: level, tier, rate, the allowed range with its source, and IN or OUT.</summary>
        public string ToText() =>
            string.Format(
                CultureInfo.InvariantCulture, "level {0:000} {1} mistakeLoss {2}% {3} {4}-{5}% {6}",
                Level, Tier, MistakeLossPercent, IsCapped ? "introCap" : "band", RangeMin, RangeMax, IsIn ? "IN" : "OUT");

        private static TargetTier ToTarget(DifficultyTier tier)
        {
            switch (tier)
            {
                case DifficultyTier.Normal:
                    return TargetTier.Normal;
                case DifficultyTier.Hard:
                    return TargetTier.Hard;
                case DifficultyTier.VeryHard:
                    return TargetTier.VeryHard;
                default:
                    throw new ArgumentOutOfRangeException(nameof(tier), tier, "Unknown tier.");
            }
        }
    }
}
