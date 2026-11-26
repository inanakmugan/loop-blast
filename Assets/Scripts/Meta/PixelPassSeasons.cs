using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.Meta
{
    /// <summary>
    /// The Pixel Pass seasons (Module 37, D71): back to back from a fixed UTC start, each the same length and with
    /// the same tier table; season n (1-based) runs on [start + (n - 1) x length, start + n x length) and its id is
    /// the prefix plus n. Before the start there is no season. Pure functions of the time, in integer ticks.
    /// </summary>
    public sealed class PixelPassSeasons
    {
        /// <summary>The season number before the start date: no season.</summary>
        public const int NoSeason = 0;

        private readonly RewardTier[] tiers;

        /// <summary>Creates the seasons; throws on an empty prefix, a length below one tick or a missing rule.</summary>
        public PixelPassSeasons(string idPrefix, DateTime startUtc, TimeSpan length, ProgressRule rule, IReadOnlyList<RewardTier> tiers)
        {
            if (string.IsNullOrEmpty(idPrefix))
            {
                throw new ArgumentException("The season id prefix is empty.", nameof(idPrefix));
            }

            if (length <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(length), length, "A season must have a length.");
            }

            IdPrefix = idPrefix;
            StartUtc = startUtc;
            Length = length;
            Rule = rule ?? throw new ArgumentNullException(nameof(rule));
            var source = tiers ?? new RewardTier[0];
            this.tiers = new RewardTier[source.Count];
            for (var i = 0; i < source.Count; i++)
            {
                this.tiers[i] = source[i];
            }
        }

        /// <summary>Season ids start with this.</summary>
        public string IdPrefix { get; }

        /// <summary>The first moment of season 1.</summary>
        public DateTime StartUtc { get; }

        /// <summary>The length of every season.</summary>
        public TimeSpan Length { get; }

        /// <summary>The stars rule of every season.</summary>
        public ProgressRule Rule { get; }

        /// <summary>The tier table of every season.</summary>
        public IReadOnlyList<RewardTier> Tiers => tiers;

        /// <summary>The season running at <paramref name="nowUtc"/>, 1-based, or <see cref="NoSeason"/> before the start.</summary>
        public int SeasonAt(DateTime nowUtc)
        {
            if (nowUtc < StartUtc)
            {
                return NoSeason;
            }

            return checked((int)((nowUtc.Ticks - StartUtc.Ticks) / Length.Ticks + 1));
        }

        /// <summary>The id of season <paramref name="season"/>; throws below 1.</summary>
        public string IdOf(int season) => IdPrefix + RequireSeason(season).ToString(CultureInfo.InvariantCulture);

        /// <summary>The first moment of season <paramref name="season"/>; throws below 1.</summary>
        public DateTime StartOf(int season) => new DateTime(StartUtc.Ticks + (RequireSeason(season) - 1L) * Length.Ticks, DateTimeKind.Utc);

        /// <summary>The first moment after season <paramref name="season"/> (exclusive end); throws below 1.</summary>
        public DateTime EndOf(int season) => new DateTime(StartUtc.Ticks + (long)RequireSeason(season) * Length.Ticks, DateTimeKind.Utc);

        /// <summary>The definition of season <paramref name="season"/>; throws below 1.</summary>
        public EventDef DefinitionOf(int season) =>
            new EventDef(IdOf(season), EventKind.PixelPass, StartOf(season), EndOf(season), Rule, tiers);

        /// <summary>The definition of the season running at <paramref name="nowUtc"/>, or null before the start.</summary>
        public EventDef DefinitionAt(DateTime nowUtc)
        {
            var season = SeasonAt(nowUtc);
            return season == NoSeason ? null : DefinitionOf(season);
        }

        /// <summary>Whether <paramref name="eventId"/> is a season's id (starts with the prefix).</summary>
        public bool IsSeasonId(string eventId) => eventId != null && eventId.StartsWith(IdPrefix, StringComparison.Ordinal);

        private static int RequireSeason(int season)
        {
            if (season < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(season), season, "Seasons are counted from 1.");
            }

            return season;
        }
    }
}
