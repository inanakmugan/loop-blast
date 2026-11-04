using System;
using System.Linq;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class DailyRewardsTests
    {
        private static readonly MetaConfig Config = MetaConfig.Default;
        private static readonly DateTime Day1 = new DateTime(2026, 3, 2, 23, 59, 0, DateTimeKind.Utc);

        [Test]
        public void TryClaim_FirstEver_PaysCalendarDay1()
        {
            var ok = DailyRewards.New().TryClaim(Config, Day1, out var daily, out var grants);

            Assert.IsTrue(ok);
            Assert.AreEqual(1, daily.ClaimedDays);
            Assert.AreEqual(1, daily.CalendarIndex);
            CollectionAssert.AreEqual(Config.DailyCalendar[0], grants.Select(g => g.Reward).ToArray());
            Assert.IsTrue(grants.All(g => g.Source == RewardSource.DailyCalendar));
        }

        [Test]
        public void TryClaim_SameDayTwice_SecondFails()
        {
            DailyRewards.New().TryClaim(Config, Day1, out var daily, out _);

            var ok = daily.TryClaim(Config, Day1.AddSeconds(30), out var after, out var grants);

            Assert.IsFalse(ok);
            Assert.AreSame(daily, after);
            Assert.IsEmpty(grants);
        }

        [Test]
        public void TryClaim_AcrossMidnight_IsNewDay()
        {
            DailyRewards.New().TryClaim(Config, Day1, out var daily, out _);

            Assert.IsTrue(daily.CanClaim(Config, Day1.AddMinutes(1)));
        }

        [Test]
        public void CanClaim_DayStartOffset_MovesBoundary()
        {
            // Istanbul midnight is 21:00 UTC.
            var config = new MetaConfig(dayStartOffset: TimeSpan.FromHours(3));
            var lateUtc = new DateTime(2026, 3, 2, 20, 0, 0, DateTimeKind.Utc);
            DailyRewards.New().TryClaim(config, lateUtc, out var daily, out _);

            Assert.IsFalse(daily.CanClaim(config, lateUtc.AddMinutes(59)));
            Assert.IsTrue(daily.CanClaim(config, lateUtc.AddHours(1)));
        }

        [Test]
        public void CanClaim_ClockSetBack_False()
        {
            DailyRewards.New().TryClaim(Config, Day1, out var daily, out _);

            Assert.IsFalse(daily.CanClaim(Config, Day1.AddDays(-3)));
        }

        [Test]
        public void TryClaim_SevenDays_CyclesCalendar()
        {
            var daily = DailyRewards.New();
            for (var day = 0; day < 7; day++)
            {
                daily.TryClaim(Config, Day1.AddDays(day), out daily, out _);
            }

            Assert.AreEqual(0, daily.CalendarIndex);
            daily.TryClaim(Config, Day1.AddDays(7), out daily, out var grants);
            CollectionAssert.AreEqual(Config.DailyCalendar[0], grants.Where(g => g.Source == RewardSource.DailyCalendar).Select(g => g.Reward).ToArray());
        }

        [Test]
        public void TryClaim_MissedDays_DefaultKeepsCalendarPosition()
        {
            DailyRewards.New().TryClaim(Config, Day1, out var daily, out _);
            daily.TryClaim(Config, Day1.AddDays(1), out daily, out _);

            daily.TryClaim(Config, Day1.AddDays(9), out daily, out var grants);

            Assert.AreEqual(3, daily.ClaimedDays);
            CollectionAssert.AreEqual(Config.DailyCalendar[2], grants.Select(g => g.Reward).ToArray());
        }

        [Test]
        public void TryClaim_MissedDayWithReset_RestartsAtDay1ButKeepsCumulative()
        {
            var config = new MetaConfig(isCalendarResetOnMissedDay: true);
            DailyRewards.New().TryClaim(config, Day1, out var daily, out _);
            daily.TryClaim(config, Day1.AddDays(1), out daily, out _);

            daily.TryClaim(config, Day1.AddDays(3), out daily, out var grants);

            Assert.AreEqual(3, daily.ClaimedDays);
            Assert.AreEqual(1, daily.CalendarIndex);
            CollectionAssert.AreEqual(config.DailyCalendar[0], grants.Select(g => g.Reward).ToArray());
        }

        [Test]
        public void TryClaim_ConsecutiveDayWithReset_DoesNotReset()
        {
            var config = new MetaConfig(isCalendarResetOnMissedDay: true);
            DailyRewards.New().TryClaim(config, Day1, out var daily, out _);

            daily.TryClaim(config, Day1.AddDays(1), out daily, out _);

            Assert.AreEqual(2, daily.CalendarIndex);
        }

        [Test]
        public void TryClaim_Milestones8And15And23_PayOnceEach()
        {
            // MECHANICS 10: cumulative-days track with milestones at 8 / 15 / 23.
            var daily = DailyRewards.New();
            var milestoneDays = new System.Collections.Generic.List<int>();
            for (var day = 0; day < 30; day++)
            {
                daily.TryClaim(Config, Day1.AddDays(day * 2), out daily, out var grants);
                if (grants.Any(g => g.Source == RewardSource.DailyMilestone))
                {
                    milestoneDays.Add(daily.ClaimedDays);
                }
            }

            CollectionAssert.AreEqual(new[] { 8, 15, 23 }, milestoneDays);
            Assert.IsNull(daily.NextMilestone(Config));
        }

        [Test]
        public void NextMilestone_New_IsDay8()
        {
            Assert.AreEqual(8, DailyRewards.New().NextMilestone(Config).Days);
        }
    }
}
