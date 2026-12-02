using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;

namespace LoopBlast.UI
{
    /// <summary>
    /// The words and numbers the event views share (Module 37): event names, the time left, and
    /// the merged rewards shown on the win screen's tier reward row and in the Pixel Pass unlock dialog. Pure
    /// functions; the texts are in the tone of STRINGS.md, our own wording.
    /// </summary>
    public static class EventTexts
    {
        /// <summary>The Win Streak's name.</summary>
        public const string WinStreakName = "Win Streak";

        /// <summary>The Pixel Pass's name.</summary>
        public const string PixelPassName = "Pixel Pass";

        /// <summary>Days and hours left; {0} days, {1} hours.</summary>
        public const string DaysHoursFormat = "{0}d {1}h";

        /// <summary>Hours and minutes left, under a day; {0} hours, {1} minutes.</summary>
        public const string HoursMinutesFormat = "{0}h {1}m";

        /// <summary>The name of <paramref name="kind"/>.</summary>
        public static string NameOf(EventKind kind) => kind == EventKind.WinStreak ? WinStreakName : PixelPassName;

        /// <summary>
        /// The time left as the medallion and the Pixel Pass header write it, rounded down: days and hours ("3d 4h"),
        /// or hours and minutes under a day ("5h 12m"). Negative times read as zero.
        /// </summary>
        public static string TimeLeftText(TimeSpan remaining)
        {
            var minutes = Math.Max(0L, (long)Math.Floor(remaining.TotalMinutes));
            return TimeLeftText(minutes);
        }

        /// <summary>The time left for a whole number of <paramref name="minutes"/>; see <see cref="TimeLeftText(TimeSpan)"/>.</summary>
        public static string TimeLeftText(long minutes)
        {
            minutes = Math.Max(0L, minutes);
            var days = minutes / MinutesPerDay;
            var hours = minutes % MinutesPerDay / MinutesPerHour;
            return days > 0
                ? string.Format(CultureInfo.InvariantCulture, DaysHoursFormat, days, hours)
                : string.Format(CultureInfo.InvariantCulture, HoursMinutesFormat, hours, minutes % MinutesPerHour);
        }

        /// <summary>Whole minutes left (the medallion redraws only when this changes).</summary>
        public static long WholeMinutes(TimeSpan remaining) => Math.Max(0L, (long)Math.Floor(remaining.TotalMinutes));

        private const long MinutesPerHour = 60;
        private const long MinutesPerDay = 24 * MinutesPerHour;
    }

    /// <summary>
    /// Merges event tier rewards for showing (Module 37): coins summed, each booster summed, unlimited heart minutes
    /// summed, in the order each kind first appears. One win, or one Pixel Pass unlock, is then at most
    /// <see cref="MaxCards"/> cards, so a row built once always fits.
    /// </summary>
    public static class EventRewardsPresenter
    {
        /// <summary>The most merged cards any set of grants gives: coins, unlimited hearts and one per booster.</summary>
        public const int MaxCards = 2 + BoosterIds.Count;

        /// <summary>The unlock dialog's title.</summary>
        public const string UnlockTitle = "Pass unlocked";

        /// <summary>The unlock dialog's line.</summary>
        public const string UnlockLine = "Your Pass rewards so far:";

        /// <summary>The unlock dialog's button.</summary>
        public const string CollectLabel = "Collect";

        /// <summary>The rewards of <paramref name="grants"/>, merged; empty for none.</summary>
        public static IReadOnlyList<Reward> Merge(IReadOnlyList<RewardGrant> grants)
        {
            var merged = new List<Reward>();
            if (grants == null)
            {
                return merged;
            }

            for (var i = 0; i < grants.Count; i++)
            {
                var reward = grants[i].Reward;
                var at = -1;
                for (var j = 0; j < merged.Count; j++)
                {
                    if (merged[j].Kind == reward.Kind && merged[j].Booster == reward.Booster)
                    {
                        at = j;
                        break;
                    }
                }

                if (at < 0)
                {
                    merged.Add(reward);
                }
                else
                {
                    merged[at] = new Reward(reward.Kind, checked(merged[at].Amount + reward.Amount), reward.Booster);
                }
            }

            return merged;
        }

        /// <summary>The amount line of a reward card ("1,000" coins, "x2" boosters, "1h" or "30m" of unlimited hearts).</summary>
        public static string AmountText(Reward reward) =>
            reward.Kind == RewardKind.Coins ? CoinOffer.Amount(reward.Amount) : DailyRewardsPresenter.AmountText(reward);

        /// <summary>A reward's gain on a win screen card (Module 41 follow-up): "+50" coins, "+1" of a booster, "+30m" of unlimited hearts.</summary>
        public static string GainText(Reward reward) =>
            GainPrefix + (reward.Kind == RewardKind.UnlimitedHeartsMinutes ? DailyRewardsPresenter.AmountText(reward)
                : reward.Kind == RewardKind.Coins ? CoinOffer.Amount(reward.Amount)
                : reward.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture));

        /// <summary>The sign in front of a gain.</summary>
        public const string GainPrefix = "+";

        /// <summary>A short line for a list of rewards on a Pixel Pass row or a Win Streak chest ("150 + Hand x1").</summary>
        public static string ListText(IReadOnlyList<Reward> rewards)
        {
            if (rewards == null || rewards.Count == 0)
            {
                return string.Empty;
            }

            var parts = new string[rewards.Count];
            for (var i = 0; i < parts.Length; i++)
            {
                var reward = rewards[i];
                switch (reward.Kind)
                {
                    case RewardKind.Booster:
                        parts[i] = BoosterPurchasePresenter.NameOf(reward.Booster) + " " + DailyRewardsPresenter.AmountText(reward);
                        break;
                    case RewardKind.UnlimitedHeartsMinutes:
                        parts[i] = DailyRewardsPresenter.AmountText(reward) + " hearts";
                        break;
                    default:
                        parts[i] = CoinOffer.Amount(reward.Amount) + " coins";
                        break;
                }
            }

            return string.Join(" + ", parts);
        }
    }
}
