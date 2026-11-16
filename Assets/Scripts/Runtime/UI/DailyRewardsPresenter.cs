using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>How a calendar day is drawn.</summary>
    public enum DailyDayState
    {
        /// <summary>Already claimed in this round of the calendar: dimmed with a check.</summary>
        Claimed,

        /// <summary>Today's day: highlighted; Claim pays it while it is unclaimed.</summary>
        Today,

        /// <summary>A later day: plain, its rewards shown openly (D65).</summary>
        Upcoming
    }

    /// <summary>One day box of the calendar.</summary>
    public readonly struct DailyDay
    {
        /// <summary>Creates a day.</summary>
        public DailyDay(int index, DailyDayState state, IReadOnlyList<Reward> rewards)
        {
            Index = index;
            State = state;
            Rewards = rewards;
        }

        /// <summary>0-based calendar index.</summary>
        public int Index { get; }

        /// <summary>How it is drawn.</summary>
        public DailyDayState State { get; }

        /// <summary>What it pays, in calendar order.</summary>
        public IReadOnlyList<Reward> Rewards { get; }

        /// <summary>"Day N".</summary>
        public string DayText => string.Format(CultureInfo.InvariantCulture, DailyRewardsPresenter.DayFormat, Index + 1);
    }

    /// <summary>
    /// The daily rewards calendar (Module 36, D65, D70): every day with its rewards shown openly, the days claimed in
    /// this round checked, today's highlighted with Claim, and one line with the days collected and the next bonus.
    /// The day rule, the missed-day rule and the rewards are the Meta core's (DailyRewards, MetaConfig) through
    /// MetaSession and its IClock. A claim credits through MetaSession and takes this claim's daily grants out of
    /// the reward queue, so they are shown here and never again on a win screen.
    /// </summary>
    public sealed class DailyRewardsPresenter
    {
        /// <summary>Title.</summary>
        public const string Title = "Daily Rewards";

        /// <summary>A day box; {0} is the day number.</summary>
        public const string DayFormat = "Day {0}";

        /// <summary>The Claim button while today's reward waits.</summary>
        public const string ClaimLabel = "Claim";

        /// <summary>The Claim button after today's claim.</summary>
        public const string ComeBackLabel = "Come back tomorrow";

        /// <summary>The line under the calendar; {0} days collected, {1} the next bonus day.</summary>
        public const string TotalFormat = "Days collected: {0}. Next bonus on day {1}";

        /// <summary>The line once every bonus is collected; {0} days collected.</summary>
        public const string TotalDoneFormat = "Days collected: {0}";

        private readonly MetaSession session;

        /// <summary>Creates the calendar over <paramref name="session"/>.</summary>
        public DailyRewardsPresenter(MetaSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>Whether daily rewards are unlocked (before that the map button is hidden and nothing opens).</summary>
        public bool IsAvailable => session.IsDailyUnlocked;

        /// <summary>Whether Claim pays now.</summary>
        public bool CanClaim => session.CanClaimDaily;

        /// <summary>The Claim button's label.</summary>
        public string ClaimText => session.IsDailyClaimedToday ? ComeBackLabel : ClaimLabel;

        /// <summary>Days in the calendar.</summary>
        public int DayCount => session.Config.DailyCalendar.Count;

        /// <summary>
        /// The highlighted day: the one Claim pays while today is unclaimed, else the one today's claim paid.
        /// </summary>
        public int TodayIndex
        {
            get
            {
                var count = DayCount;
                return session.IsDailyClaimedToday ? (session.State.Daily.CalendarIndex - 1 + count) % count : session.DailyNextCalendarIndex;
            }
        }

        /// <summary>
        /// Every day box. While today is unclaimed, the days before today's in this round are claimed (none after a
        /// missed-day reset); after today's claim every day up to the one it paid is claimed.
        /// </summary>
        public IReadOnlyList<DailyDay> Days()
        {
            var calendar = session.Config.DailyCalendar;
            var today = TodayIndex;
            var isClaimedToday = session.IsDailyClaimedToday;
            var days = new DailyDay[calendar.Count];
            for (var i = 0; i < days.Length; i++)
            {
                DailyDayState state;
                if (i < today)
                {
                    state = DailyDayState.Claimed;
                }
                else if (i == today)
                {
                    state = isClaimedToday ? DailyDayState.Claimed : DailyDayState.Today;
                }
                else
                {
                    state = DailyDayState.Upcoming;
                }

                days[i] = new DailyDay(i, state, calendar[i]);
            }

            return days;
        }

        /// <summary>"Days collected: N. Next bonus on day M", or only the days once every bonus is collected.</summary>
        public string TotalText
        {
            get
            {
                var daily = session.State.Daily;
                var next = daily.NextMilestone(session.Config);
                return next == null
                    ? string.Format(CultureInfo.InvariantCulture, TotalDoneFormat, daily.ClaimedDays)
                    : string.Format(CultureInfo.InvariantCulture, TotalFormat, daily.ClaimedDays, next.Days);
            }
        }

        /// <summary>
        /// Claims today's reward. Returns this claim's grants (calendar first, then a milestone), taken out of the
        /// reward queue; empty, changing nothing, when Claim does not pay now.
        /// </summary>
        public IReadOnlyList<RewardGrant> Claim()
        {
            var taken = new List<RewardGrant>();
            if (!session.TryClaimDaily())
            {
                return taken;
            }

            Take(RewardSource.DailyCalendar, taken);
            Take(RewardSource.DailyMilestone, taken);
            return taken;
        }

        /// <summary>The coins among <paramref name="grants"/> (the burst flies when it is above 0).</summary>
        public static int CoinsOf(IReadOnlyList<RewardGrant> grants)
        {
            var coins = 0;
            if (grants == null)
            {
                return coins;
            }

            for (var i = 0; i < grants.Count; i++)
            {
                if (grants[i].Reward.Kind == RewardKind.Coins)
                {
                    coins += grants[i].Reward.Amount;
                }
            }

            return coins;
        }

        /// <summary>The amount line under a reward icon: the coins, "x1" for boosters, "30m" or "1h" for unlimited hearts.</summary>
        public static string AmountText(Reward reward)
        {
            switch (reward.Kind)
            {
                case RewardKind.Booster:
                    return "x" + reward.Amount.ToString(CultureInfo.InvariantCulture);
                case RewardKind.UnlimitedHeartsMinutes:
                    return reward.Amount % MinutesPerHour == 0
                        ? (reward.Amount / MinutesPerHour).ToString(CultureInfo.InvariantCulture) + "h"
                        : reward.Amount.ToString(CultureInfo.InvariantCulture) + "m";
                default:
                    return reward.Amount.ToString(CultureInfo.InvariantCulture);
            }
        }

        private const int MinutesPerHour = 60;

        // The queue gives the newest entry of a source first; inserting each at the same place keeps earn order.
        private void Take(RewardSource source, List<RewardGrant> into)
        {
            var at = into.Count;
            while (session.TryTakeReward(source, out var grant))
            {
                into.Insert(at, grant);
            }
        }
    }
}
