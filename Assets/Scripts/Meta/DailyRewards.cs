using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// The daily rewards calendar and its cumulative-days track (MECHANICS 10,
    /// D24). One claim per day, where a day is the date of the device's local
    /// time (UTC plus the local offset the caller passes in, read from IClock by
    /// the Platform session) shifted by <see cref="MetaConfig.DayStartOffset"/>;
    /// with <see cref="MetaConfig.IsDayBoundaryLocal"/> off the base is UTC and
    /// the local offset is ignored. The calendar advances one entry
    /// per claim and cycles; the cumulative track counts claims and pays each
    /// milestone once. Module 36 adds <see cref="LastShownDay"/>: the calendar
    /// opens by itself on the first map open of a day, once. Immutable and clock-free.
    /// </summary>
    public sealed class DailyRewards
    {
        /// <summary>Value of <see cref="LastClaimDay"/> before the first claim.</summary>
        public const long NeverClaimed = long.MinValue;

        /// <summary>Value of <see cref="LastShownDay"/> before the calendar ever opened.</summary>
        public const long NeverShown = long.MinValue;

        /// <summary>Creates a state that was never shown; throws on negative values.</summary>
        public DailyRewards(int claimedDays, int calendarIndex, long lastClaimDay)
            : this(claimedDays, calendarIndex, lastClaimDay, NeverShown)
        {
        }

        /// <summary>Creates a state with the day the calendar last opened (Module 36); throws on negative values.</summary>
        public DailyRewards(int claimedDays, int calendarIndex, long lastClaimDay, long lastShownDay)
        {
            if (claimedDays < 0 || calendarIndex < 0)
            {
                throw new ArgumentException($"Invalid daily state: {claimedDays} days, calendar index {calendarIndex}.");
            }

            ClaimedDays = claimedDays;
            CalendarIndex = calendarIndex;
            LastClaimDay = lastClaimDay;
            LastShownDay = lastShownDay;
        }

        /// <summary>A new player's state.</summary>
        public static DailyRewards New() => new DailyRewards(0, 0, NeverClaimed, NeverShown);

        /// <summary>Day number on which the calendar last opened, or <see cref="NeverShown"/> (Module 36).</summary>
        public long LastShownDay { get; }

        /// <summary>
        /// Whether the calendar should open by itself now (Module 36, D70): today's reward is unclaimed and the
        /// calendar has not been shown today. A clock set back to an earlier day never opens it again.
        /// </summary>
        public bool ShouldAutoShow(MetaConfig config, DateTime nowUtc, TimeSpan localUtcOffset) =>
            CanClaim(config, nowUtc, localUtcOffset)
            && (LastShownDay == NeverShown || DayNumber(config, nowUtc, localUtcOffset) > LastShownDay);

        /// <summary>A copy that records the calendar as shown today; the same object when it already is.</summary>
        public DailyRewards WithShown(MetaConfig config, DateTime nowUtc, TimeSpan localUtcOffset)
        {
            var day = DayNumber(config, nowUtc, localUtcOffset);
            return day == LastShownDay ? this : new DailyRewards(ClaimedDays, CalendarIndex, LastClaimDay, day);
        }

        /// <summary>Total days claimed; the cumulative track.</summary>
        public int ClaimedDays { get; }

        /// <summary>0-based calendar entry the next claim pays.</summary>
        public int CalendarIndex { get; }

        /// <summary>Day number of the last claim, or <see cref="NeverClaimed"/>.</summary>
        public long LastClaimDay { get; }

        /// <summary>
        /// The day number of <paramref name="nowUtc"/>: whole days since 0001-01-01
        /// of local time (or UTC when the config says so) plus the shift.
        /// </summary>
        public static long DayNumber(MetaConfig config, DateTime nowUtc, TimeSpan localUtcOffset)
        {
            var baseOffset = config.IsDayBoundaryLocal ? localUtcOffset.Ticks : 0L;
            return (nowUtc.Ticks + baseOffset + config.DayStartOffset.Ticks) / TimeSpan.TicksPerDay;
        }

        /// <summary>
        /// Whether today's reward is still unclaimed. A clock set back to a day
        /// before the last claim never allows a second claim.
        /// </summary>
        public bool CanClaim(MetaConfig config, DateTime nowUtc, TimeSpan localUtcOffset) =>
            LastClaimDay == NeverClaimed || DayNumber(config, nowUtc, localUtcOffset) > LastClaimDay;

        /// <summary>The calendar entry the next claim will pay, after a missed-day reset if configured.</summary>
        public int NextCalendarIndex(MetaConfig config, DateTime nowUtc, TimeSpan localUtcOffset)
        {
            var isMissed = LastClaimDay != NeverClaimed && DayNumber(config, nowUtc, localUtcOffset) - LastClaimDay > 1;
            var index = config.IsCalendarResetOnMissedDay && isMissed ? 0 : CalendarIndex;
            return index % config.DailyCalendar.Count;
        }

        /// <summary>
        /// Claims today's reward: the calendar entry, plus the milestone whose day
        /// count this claim reaches. Fails, changing nothing, when already claimed today.
        /// </summary>
        public bool TryClaim(MetaConfig config, DateTime nowUtc, TimeSpan localUtcOffset,
            out DailyRewards result, out IReadOnlyList<RewardGrant> grants)
        {
            if (!CanClaim(config, nowUtc, localUtcOffset))
            {
                result = this;
                grants = new RewardGrant[0];
                return false;
            }

            var index = NextCalendarIndex(config, nowUtc, localUtcOffset);
            var days = ClaimedDays + 1;
            var list = new List<RewardGrant>();
            foreach (var reward in config.DailyCalendar[index])
            {
                list.Add(new RewardGrant(RewardSource.DailyCalendar, reward));
            }

            foreach (var milestone in config.DailyMilestones)
            {
                if (milestone.Days == days)
                {
                    foreach (var reward in milestone.Rewards)
                    {
                        list.Add(new RewardGrant(RewardSource.DailyMilestone, reward));
                    }
                }
            }

            result = new DailyRewards(days, (index + 1) % config.DailyCalendar.Count, DayNumber(config, nowUtc, localUtcOffset), LastShownDay);
            grants = list;
            return true;
        }

        /// <summary>The next milestone not yet reached, or null after the last one.</summary>
        public DailyMilestone NextMilestone(MetaConfig config)
        {
            foreach (var milestone in config.DailyMilestones)
            {
                if (milestone.Days > ClaimedDays)
                {
                    return milestone;
                }
            }

            return null;
        }
    }
}
