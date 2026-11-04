using System;

namespace LoopBlast.Meta
{
    /// <summary>What a <see cref="Reward"/> hands out.</summary>
    public enum RewardKind
    {
        /// <summary>Coins; Amount is the coin count.</summary>
        Coins = 0,

        /// <summary>Boosters; Amount is the count, Booster says which.</summary>
        Booster = 1,

        /// <summary>Unlimited hearts; Amount is the duration in minutes.</summary>
        UnlimitedHeartsMinutes = 2
    }

    /// <summary>
    /// One unit of reward from any source (win, daily calendar, event tier).
    /// Plain data so reward tables can be authored and compared in tests.
    /// </summary>
    public readonly struct Reward : IEquatable<Reward>
    {
        /// <summary>Creates a reward; throws when the amount is not positive.</summary>
        public Reward(RewardKind kind, int amount, BoosterId booster = BoosterId.AddTray)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Reward amount must be positive.");
            }

            Kind = kind;
            Amount = amount;
            Booster = kind == RewardKind.Booster ? booster : BoosterId.AddTray;
        }

        /// <summary>What is handed out.</summary>
        public RewardKind Kind { get; }

        /// <summary>Coins, booster count or minutes, by <see cref="Kind"/>.</summary>
        public int Amount { get; }

        /// <summary>The booster for <see cref="RewardKind.Booster"/>; AddTray otherwise.</summary>
        public BoosterId Booster { get; }

        /// <summary>A coin reward.</summary>
        public static Reward CoinReward(int amount) => new Reward(RewardKind.Coins, amount);

        /// <summary>A booster reward.</summary>
        public static Reward BoosterReward(BoosterId booster, int amount) => new Reward(RewardKind.Booster, amount, booster);

        /// <summary>An unlimited-hearts reward of the given minutes.</summary>
        public static Reward UnlimitedHearts(int minutes) => new Reward(RewardKind.UnlimitedHeartsMinutes, minutes);

        /// <inheritdoc />
        public bool Equals(Reward other) => Kind == other.Kind && Amount == other.Amount && Booster == other.Booster;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is Reward other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => ((int)Kind * 397 ^ Amount) * 31 + (int)Booster;

        /// <inheritdoc />
        public override string ToString() =>
            Kind == RewardKind.Booster ? $"{Booster} x{Amount}" : $"{Kind} {Amount}";
    }

    /// <summary>Where a reward was earned; the presentation picks its card by this.</summary>
    public enum RewardSource
    {
        /// <summary>Coins for winning a level, ad doubling included.</summary>
        LevelWin = 0,

        /// <summary>A day of the 7-day calendar.</summary>
        DailyCalendar = 1,

        /// <summary>A cumulative-days milestone.</summary>
        DailyMilestone = 2,

        /// <summary>A free-track event tier.</summary>
        EventFreeTier = 3,

        /// <summary>A paid-track event tier.</summary>
        EventPaidTier = 4,

        /// <summary>The free booster that comes with a booster's intro dialog.</summary>
        BoosterIntro = 5
    }

    /// <summary>A reward plus where it came from, the unit stored in <see cref="RewardQueue"/>.</summary>
    public readonly struct RewardGrant : IEquatable<RewardGrant>
    {
        /// <summary>Creates a grant. <paramref name="eventId"/> is null unless the source is an event.</summary>
        public RewardGrant(RewardSource source, Reward reward, string eventId = null)
        {
            Source = source;
            Reward = reward;
            EventId = eventId;
        }

        /// <summary>Where it was earned.</summary>
        public RewardSource Source { get; }

        /// <summary>What was earned.</summary>
        public Reward Reward { get; }

        /// <summary>The event id for event tiers, otherwise null.</summary>
        public string EventId { get; }

        /// <inheritdoc />
        public bool Equals(RewardGrant other) =>
            Source == other.Source && Reward.Equals(other.Reward) && string.Equals(EventId, other.EventId, StringComparison.Ordinal);

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is RewardGrant other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => ((int)Source * 397) ^ Reward.GetHashCode() ^ (EventId?.GetHashCode() ?? 0);

        /// <inheritdoc />
        public override string ToString() => EventId == null ? $"{Source}: {Reward}" : $"{Source}({EventId}): {Reward}";
    }
}
