using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>One reward as written in the event data file: kind, amount, and the booster for booster rewards.</summary>
    public readonly struct RewardSpec
    {
        /// <summary>Creates a spec; nothing is checked here (see <see cref="EventSettings.Validate"/>).</summary>
        public RewardSpec(RewardKind kind, int amount, BoosterId booster = BoosterId.AddTray)
        {
            Kind = kind;
            Amount = amount;
            Booster = booster;
        }

        /// <summary>What is handed out.</summary>
        public RewardKind Kind { get; }

        /// <summary>Coins, booster count or minutes.</summary>
        public int Amount { get; }

        /// <summary>The booster for <see cref="RewardKind.Booster"/>.</summary>
        public BoosterId Booster { get; }

        /// <summary>The reward; throws when the amount is not positive.</summary>
        public Reward ToReward() => new Reward(Kind, Amount, Booster);
    }

    /// <summary>One step of an event's reward table as written in the data file: a threshold, free and paid rewards.</summary>
    public sealed class EventTierSpec
    {
        private readonly RewardSpec[] free;
        private readonly RewardSpec[] paid;

        /// <summary>Creates a spec; nothing is checked here.</summary>
        public EventTierSpec(int threshold, IReadOnlyList<RewardSpec> free, IReadOnlyList<RewardSpec> paid)
        {
            Threshold = threshold;
            this.free = Copy(free);
            this.paid = Copy(paid);
        }

        /// <summary>Points (Win Streak wins, Pixel Pass stars) needed.</summary>
        public int Threshold { get; }

        /// <summary>Free-track rewards (a Win Streak checkpoint's chest).</summary>
        public IReadOnlyList<RewardSpec> Free => free;

        /// <summary>Paid-track rewards (Pixel Pass only).</summary>
        public IReadOnlyList<RewardSpec> Paid => paid;

        internal RewardTier ToTier()
        {
            var freeRewards = new Reward[free.Length];
            for (var i = 0; i < free.Length; i++)
            {
                freeRewards[i] = free[i].ToReward();
            }

            var paidRewards = new Reward[paid.Length];
            for (var i = 0; i < paid.Length; i++)
            {
                paidRewards[i] = paid[i].ToReward();
            }

            return new RewardTier(Threshold, freeRewards, paidRewards);
        }

        private static RewardSpec[] Copy(IReadOnlyList<RewardSpec> source)
        {
            if (source == null)
            {
                return new RewardSpec[0];
            }

            var copy = new RewardSpec[source.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }

    /// <summary>
    /// The event data of Module 37 (D71), read from Resources/Events/events.json: the Win Streak id and its
    /// checkpoints with their chests; the Pixel Pass season id prefix, the UTC start of season 1, the season length
    /// in days, the stars per win per level tier and the tier table (the same every season). Immutable;
    /// <see cref="Validate"/> lists every problem, and the builders throw on settings that do not validate.
    /// </summary>
    public sealed class EventSettings
    {
        private readonly EventTierSpec[] checkpoints;
        private readonly int[] starsPerTier;
        private readonly EventTierSpec[] passTiers;

        /// <summary>Creates settings; nothing is checked here (see <see cref="Validate"/>).</summary>
        public EventSettings(string winStreakId, IReadOnlyList<EventTierSpec> checkpoints, string seasonIdPrefix, DateTime seasonStartUtc,
            int seasonDays, IReadOnlyList<int> starsPerTier, IReadOnlyList<EventTierSpec> passTiers)
        {
            WinStreakId = winStreakId ?? string.Empty;
            this.checkpoints = Copy(checkpoints);
            SeasonIdPrefix = seasonIdPrefix ?? string.Empty;
            SeasonStartUtc = seasonStartUtc;
            SeasonDays = seasonDays;
            this.starsPerTier = new int[starsPerTier?.Count ?? 0];
            for (var i = 0; i < this.starsPerTier.Length; i++)
            {
                this.starsPerTier[i] = starsPerTier[i];
            }

            this.passTiers = Copy(passTiers);
        }

        /// <summary>The Win Streak's progress id (it never changes: the streak is always on).</summary>
        public string WinStreakId { get; }

        /// <summary>The Win Streak checkpoints, ascending; each pays its free rewards (the chest).</summary>
        public IReadOnlyList<EventTierSpec> Checkpoints => checkpoints;

        /// <summary>Season ids are this prefix plus the season number.</summary>
        public string SeasonIdPrefix { get; }

        /// <summary>The first moment of season 1 (UTC).</summary>
        public DateTime SeasonStartUtc { get; }

        /// <summary>Length of a season in days.</summary>
        public int SeasonDays { get; }

        /// <summary>Pixel Pass stars per win, indexed by <see cref="DifficultyTier"/>.</summary>
        public IReadOnlyList<int> StarsPerTier => starsPerTier;

        /// <summary>The Pixel Pass tier table, ascending by stars.</summary>
        public IReadOnlyList<EventTierSpec> PassTiers => passTiers;

        /// <summary>
        /// Every problem, named: an empty id, a Win Streak id that starts with the season prefix (old seasons are
        /// dropped by that prefix), no checkpoints or tiers, thresholds below 1 or not ascending, a checkpoint without
        /// a chest, a Win Streak checkpoint with paid rewards, a tier without rewards, a reward amount below 1, an
        /// unknown reward kind or booster, a start date that is not UTC, a season shorter than a day, stars per win not
        /// one value of at least 1 per tier. Empty when the settings are usable.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(WinStreakId))
            {
                errors.Add("The Win Streak id is empty.");
            }

            if (string.IsNullOrWhiteSpace(SeasonIdPrefix))
            {
                errors.Add("The Pixel Pass season id prefix is empty.");
            }
            else if (WinStreakId.StartsWith(SeasonIdPrefix, StringComparison.Ordinal))
            {
                errors.Add($"The Win Streak id '{WinStreakId}' starts with the season prefix '{SeasonIdPrefix}'.");
            }

            CheckTiers(checkpoints, "Win Streak checkpoint", true, errors);
            CheckTiers(passTiers, "Pixel Pass tier", false, errors);
            if (SeasonStartUtc.Kind != DateTimeKind.Utc)
            {
                errors.Add($"The season start {SeasonStartUtc:o} is not UTC.");
            }

            if (SeasonDays < 1)
            {
                errors.Add($"A season must last at least 1 day (has {SeasonDays}).");
            }

            if (starsPerTier.Length != ProgressRule.TierCount)
            {
                errors.Add($"Stars per win need {ProgressRule.TierCount} values, Normal, Hard and Very Hard (has {starsPerTier.Length}).");
            }

            for (var i = 0; i < starsPerTier.Length; i++)
            {
                if (starsPerTier[i] < 1)
                {
                    errors.Add($"Stars per win for {(DifficultyTier)i} must be at least 1 (is {starsPerTier[i]}).");
                }
            }

            return errors;
        }

        /// <summary>
        /// The always-on Win Streak (D71): one point per win; a loss resets it to 0 with every chest unpaid, and paying
        /// the top checkpoint starts it again at 0 the same way.
        /// </summary>
        public EventDef BuildWinStreak()
        {
            RequireValid();
            var thresholds = new int[checkpoints.Length];
            var tiers = new RewardTier[checkpoints.Length];
            for (var i = 0; i < checkpoints.Length; i++)
            {
                thresholds[i] = checkpoints[i].Threshold;
                tiers[i] = checkpoints[i].ToTier();
            }

            var rule = new ProgressRule(EventDefs.StreakPointsPerTier, LossRule.ResetToZero, thresholds, true);
            return new EventDef(WinStreakId, EventKind.WinStreak, EventCatalog.AlwaysStartUtc, EventCatalog.AlwaysEndUtc, rule, tiers);
        }

        /// <summary>The Pixel Pass seasons (D71): back to back from the start date, stars by tier, points kept on a loss.</summary>
        public PixelPassSeasons BuildSeasons()
        {
            RequireValid();
            var tiers = new RewardTier[passTiers.Length];
            for (var i = 0; i < passTiers.Length; i++)
            {
                tiers[i] = passTiers[i].ToTier();
            }

            var rule = new ProgressRule(starsPerTier, LossRule.Keep, null, false);
            return new PixelPassSeasons(SeasonIdPrefix, SeasonStartUtc, TimeSpan.FromDays(SeasonDays), rule, tiers);
        }

        /// <summary>The catalog of both events.</summary>
        public EventCatalog BuildCatalog() => new EventCatalog(BuildWinStreak(), BuildSeasons());

        private void RequireValid()
        {
            var errors = Validate();
            if (errors.Count > 0)
            {
                throw new InvalidOperationException($"The event settings are invalid: {string.Join(" ", errors)}");
            }
        }

        private static void CheckTiers(EventTierSpec[] tiers, string what, bool isStreak, List<string> errors)
        {
            if (tiers.Length == 0)
            {
                errors.Add($"There is no {what}.");
            }

            for (var i = 0; i < tiers.Length; i++)
            {
                var tier = tiers[i];
                var name = $"{what} {i + 1}";
                if (tier == null)
                {
                    errors.Add($"{name} is empty.");
                    continue;
                }

                if (tier.Threshold < 1)
                {
                    errors.Add($"{name} needs a threshold of at least 1 (has {tier.Threshold}).");
                }
                else if (i > 0 && tiers[i - 1] != null && tier.Threshold <= tiers[i - 1].Threshold)
                {
                    errors.Add($"{name} ({tier.Threshold}) is not above the one before it ({tiers[i - 1].Threshold}).");
                }

                if (isStreak && tier.Free.Count == 0)
                {
                    errors.Add($"{name} has no chest rewards.");
                }

                if (isStreak && tier.Paid.Count > 0)
                {
                    errors.Add($"{name} has paid rewards; the Win Streak has no paid track.");
                }

                if (!isStreak && tier.Free.Count == 0 && tier.Paid.Count == 0)
                {
                    errors.Add($"{name} has no rewards.");
                }

                CheckRewards(tier.Free, name + " free", errors);
                CheckRewards(tier.Paid, name + " paid", errors);
            }
        }

        private static void CheckRewards(IReadOnlyList<RewardSpec> rewards, string where, List<string> errors)
        {
            for (var i = 0; i < rewards.Count; i++)
            {
                var reward = rewards[i];
                if (!Enum.IsDefined(typeof(RewardKind), reward.Kind))
                {
                    errors.Add($"{where} reward {i + 1} has an unknown kind ({(int)reward.Kind}).");
                }

                if (reward.Kind == RewardKind.Booster && !Enum.IsDefined(typeof(BoosterId), reward.Booster))
                {
                    errors.Add($"{where} reward {i + 1} has an unknown booster ({(int)reward.Booster}).");
                }

                if (reward.Amount < 1)
                {
                    errors.Add($"{where} reward {i + 1} needs an amount of at least 1 (has {reward.Amount}).");
                }
            }
        }

        private static EventTierSpec[] Copy(IReadOnlyList<EventTierSpec> source)
        {
            if (source == null)
            {
                return new EventTierSpec[0];
            }

            var copy = new EventTierSpec[source.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }
}
