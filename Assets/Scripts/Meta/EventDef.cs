using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>The event types on the framework (D24); decides intro card, map medallion and unlock feature.</summary>
    public enum EventKind
    {
        /// <summary>Season pass: keys per win fill tiers on a free and a paid track.</summary>
        PixelPass = 0,

        /// <summary>Win streak with checkpoints; a loss falls back to the last checkpoint.</summary>
        WinStreak = 1
    }

    /// <summary>What a loss does to an event's points.</summary>
    public enum LossRule
    {
        /// <summary>Points are kept (Pixel Pass).</summary>
        Keep = 0,

        /// <summary>Points fall back to the highest checkpoint at or below them (Win Streak).</summary>
        FallBackToCheckpoint = 1,

        /// <summary>Points return to 0.</summary>
        ResetToZero = 2
    }

    /// <summary>How an event's points move: per win, and on a loss.</summary>
    public sealed class ProgressRule
    {
        private readonly int[] checkpoints;

        /// <summary>
        /// Creates a rule. Checkpoints must be positive and strictly ascending;
        /// throws otherwise or when points per win is below 1.
        /// </summary>
        public ProgressRule(int pointsPerWin, LossRule lossRule, IReadOnlyList<int> checkpoints = null)
        {
            if (pointsPerWin < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pointsPerWin), pointsPerWin, "Points per win must be at least 1.");
            }

            PointsPerWin = pointsPerWin;
            LossRule = lossRule;
            var source = checkpoints ?? new int[0];
            this.checkpoints = new int[source.Count];
            for (var i = 0; i < source.Count; i++)
            {
                if (source[i] < 1 || (i > 0 && source[i] <= source[i - 1]))
                {
                    throw new ArgumentException("Checkpoints must be positive and strictly ascending.", nameof(checkpoints));
                }

                this.checkpoints[i] = source[i];
            }
        }

        /// <summary>Points (Pixel Pass keys, Win Streak wins) added per win.</summary>
        public int PointsPerWin { get; }

        /// <summary>What a loss does.</summary>
        public LossRule LossRule { get; }

        /// <summary>Checkpoint point values, ascending.</summary>
        public IReadOnlyList<int> Checkpoints => checkpoints;

        /// <summary>Points after a loss from <paramref name="points"/>.</summary>
        public int PointsAfterLoss(int points)
        {
            switch (LossRule)
            {
                case LossRule.ResetToZero:
                    return 0;
                case LossRule.FallBackToCheckpoint:
                    var floor = 0;
                    foreach (var checkpoint in checkpoints)
                    {
                        if (checkpoint <= points)
                        {
                            floor = checkpoint;
                        }
                    }

                    return floor;
                default:
                    return points;
            }
        }
    }

    /// <summary>One step of a reward table: reached at a point threshold, pays a free and a paid list.</summary>
    public sealed class RewardTier
    {
        private readonly Reward[] free;
        private readonly Reward[] paid;

        /// <summary>Creates a tier; throws when the threshold is below 1. Either list may be empty.</summary>
        public RewardTier(int threshold, IReadOnlyList<Reward> free, IReadOnlyList<Reward> paid = null)
        {
            if (threshold < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(threshold), threshold, "Threshold must be at least 1.");
            }

            Threshold = threshold;
            this.free = Copy(free);
            this.paid = Copy(paid);
        }

        /// <summary>Points needed.</summary>
        public int Threshold { get; }

        /// <summary>Free-track rewards.</summary>
        public IReadOnlyList<Reward> Free => free;

        /// <summary>Paid-track rewards; paid out only with the paid track unlocked.</summary>
        public IReadOnlyList<Reward> Paid => paid;

        private static Reward[] Copy(IReadOnlyList<Reward> source)
        {
            if (source == null)
            {
                return new Reward[0];
            }

            var copy = new Reward[source.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                if (source[i].Amount <= 0)
                {
                    throw new ArgumentException($"Tier reward {i} is uninitialised.");
                }

                copy[i] = source[i];
            }

            return copy;
        }
    }

    /// <summary>
    /// An event as data (D24): id, kind, start and end time, progress rule and
    /// reward table. Active on [start, end). Immutable; progress lives in
    /// <see cref="EventProgress"/>.
    /// </summary>
    public sealed class EventDef
    {
        private readonly RewardTier[] tiers;

        /// <summary>
        /// Creates an event; throws on an empty id, end not after start, or tiers
        /// not strictly ascending by threshold.
        /// </summary>
        public EventDef(string id, EventKind kind, DateTime startUtc, DateTime endUtc, ProgressRule rule, IReadOnlyList<RewardTier> tiers)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Event id is empty.", nameof(id));
            }

            if (endUtc <= startUtc)
            {
                throw new ArgumentException($"Event {id} ends before it starts.", nameof(endUtc));
            }

            Id = id;
            Kind = kind;
            StartUtc = startUtc;
            EndUtc = endUtc;
            Rule = rule ?? throw new ArgumentNullException(nameof(rule));
            var source = tiers ?? new RewardTier[0];
            this.tiers = new RewardTier[source.Count];
            for (var i = 0; i < source.Count; i++)
            {
                if (source[i] == null || (i > 0 && source[i].Threshold <= source[i - 1].Threshold))
                {
                    throw new ArgumentException($"Tiers of event {id} must be non-null and strictly ascending.", nameof(tiers));
                }

                this.tiers[i] = source[i];
            }
        }

        /// <summary>Stable id; progress is keyed by it, so a new season needs a new id.</summary>
        public string Id { get; }

        /// <summary>Event type.</summary>
        public EventKind Kind { get; }

        /// <summary>First active moment.</summary>
        public DateTime StartUtc { get; }

        /// <summary>First moment after the event (exclusive end).</summary>
        public DateTime EndUtc { get; }

        /// <summary>How points move.</summary>
        public ProgressRule Rule { get; }

        /// <summary>The reward table, ascending by threshold.</summary>
        public IReadOnlyList<RewardTier> Tiers => tiers;

        /// <summary>True on [<see cref="StartUtc"/>, <see cref="EndUtc"/>).</summary>
        public bool IsActive(DateTime nowUtc) => nowUtc >= StartUtc && nowUtc < EndUtc;

        /// <summary>Time left while active, zero otherwise (medallion timer).</summary>
        public TimeSpan Remaining(DateTime nowUtc) => IsActive(nowUtc) ? EndUtc - nowUtc : TimeSpan.Zero;

        /// <summary>The unlock feature that gates this event's kind.</summary>
        public Feature UnlockFeature => Kind == EventKind.PixelPass ? Feature.PixelPass : Feature.WinStreak;
    }
}
