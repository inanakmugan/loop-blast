using System;
using System.Linq;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class DailyRewardsTests
    {
        private static readonly MetaConfig Config = MetaConfig.Default;
        private static readonly TimeSpan Utc = TimeSpan.Zero;
        private static readonly TimeSpan Istanbul = TimeSpan.FromHours(3);
        private static readonly DateTime Day1 = new DateTime(2026, 3, 2, 23, 59, 0, DateTimeKind.Utc);

        [Test]
        public void TryClaim_FirstEver_PaysCalendarDay1()
        {
            var ok = DailyRewards.New().TryClaim(Config, Day1, Utc, out var daily, out var grants);

            Assert.IsTrue(ok);
            Assert.AreEqual(1, daily.ClaimedDays);
            Assert.AreEqual(1, daily.CalendarIndex);
            CollectionAssert.AreEqual(new[] { Reward.CoinReward(100) }, grants.Select(g => g.Reward).ToArray());
            Assert.IsTrue(grants.All(g => g.Source == RewardSource.DailyCalendar));
        }

        [Test]
        public void TryClaim_SameDayTwice_SecondFails()
        {
            DailyRewards.New().TryClaim(Config, Day1, Utc, out var daily, out _);

            var ok = daily.TryClaim(Config, Day1.AddSeconds(30), Utc, out var after, out var grants);

            Assert.IsFalse(ok);
            Assert.AreSame(daily, after);
            Assert.IsEmpty(grants);
        }

        [Test]
        public void CanClaim_AcrossMidnight_IsNewDay()
        {
            DailyRewards.New().TryClaim(Config, Day1, Utc, out var daily, out _);

            Assert.IsTrue(daily.CanClaim(Config, Day1.AddMinutes(1), Utc));
        }

        [Test]
        public void CanClaim_LocalOffset_DayStartsAtLocalMidnight()
        {
            // Owner decision: the day starts at the player's local midnight. Istanbul midnight is 21:00 UTC.
            var lateUtc = new DateTime(2026, 3, 2, 20, 0, 0, DateTimeKind.Utc);
            DailyRewards.New().TryClaim(Config, lateUtc, Istanbul, out var daily, out _);

            Assert.IsFalse(daily.CanClaim(Config, lateUtc.AddMinutes(59), Istanbul));
            Assert.IsTrue(daily.CanClaim(Config, lateUtc.AddHours(1), Istanbul));
        }

        [Test]
        public void CanClaim_UtcBoundaryConfig_IgnoresLocalOffset()
        {
            var config = new MetaConfig(isDayBoundaryLocal: false);
            var lateUtc = new DateTime(2026, 3, 2, 20, 0, 0, DateTimeKind.Utc);
            DailyRewards.New().TryClaim(config, lateUtc, Istanbul, out var daily, out _);

            Assert.IsFalse(daily.CanClaim(config, lateUtc.AddHours(1), Istanbul));
            Assert.IsTrue(daily.CanClaim(config, lateUtc.AddHours(4), Istanbul));
        }

        [Test]
        public void CanClaim_DayStartShift_MovesBoundaryAfterLocalBase()
        {
            // A day that starts at 04:00 local time.
            var config = new MetaConfig(dayStartOffset: TimeSpan.FromHours(-4));
            var localMidnightUtc = new DateTime(2026, 3, 2, 21, 0, 0, DateTimeKind.Utc);
            DailyRewards.New().TryClaim(config, localMidnightUtc.AddHours(-1), Istanbul, out var daily, out _);

            Assert.IsFalse(daily.CanClaim(config, localMidnightUtc.AddHours(3).AddMinutes(59), Istanbul));
            Assert.IsTrue(daily.CanClaim(config, localMidnightUtc.AddHours(4), Istanbul));
        }

        [Test]
        public void CanClaim_ClockSetBack_False()
        {
            DailyRewards.New().TryClaim(Config, Day1, Utc, out var daily, out _);

            Assert.IsFalse(daily.CanClaim(Config, Day1.AddDays(-3), Utc));
        }

        [Test]
        public void TryClaim_SevenDays_PaysOwnerCalendarThenCycles()
        {
            var expected = new[]
            {
                new[] { Reward.CoinReward(100) },
                new[] { Reward.BoosterReward(BoosterId.AddTray, 1) },
                new[] { Reward.CoinReward(150) },
                new[] { Reward.BoosterReward(BoosterId.Hand, 1) },
                new[] { Reward.CoinReward(200) },
                new[] { Reward.BoosterReward(BoosterId.Shuffle, 1) },
                new[] { Reward.CoinReward(500), Reward.BoosterReward(BoosterId.SuperShooter, 1), Reward.UnlimitedHearts(30) }
            };
            var daily = DailyRewards.New();
            for (var day = 0; day < 7; day++)
            {
                daily.TryClaim(Config, Day1.AddDays(day), Utc, out daily, out var grants);
                CollectionAssert.AreEqual(expected[day], grants.Select(g => g.Reward).ToArray(), $"day {day + 1}");
            }

            Assert.AreEqual(0, daily.CalendarIndex);
            daily.TryClaim(Config, Day1.AddDays(7), Utc, out daily, out var day8);
            CollectionAssert.AreEqual(expected[0], day8.Where(g => g.Source == RewardSource.DailyCalendar).Select(g => g.Reward).ToArray());
        }

        [Test]
        public void TryClaim_MissedDays_DefaultKeepsCalendarPosition()
        {
            // Owner decision: missing a day does not reset the calendar.
            DailyRewards.New().TryClaim(Config, Day1, Utc, out var daily, out _);
            daily.TryClaim(Config, Day1.AddDays(1), Utc, out daily, out _);

            daily.TryClaim(Config, Day1.AddDays(9), Utc, out daily, out var grants);

            Assert.AreEqual(3, daily.ClaimedDays);
            CollectionAssert.AreEqual(Config.DailyCalendar[2], grants.Select(g => g.Reward).ToArray());
        }

        [Test]
        public void TryClaim_MissedDayWithReset_RestartsAtDay1ButKeepsCumulative()
        {
            var config = new MetaConfig(isCalendarResetOnMissedDay: true);
            DailyRewards.New().TryClaim(config, Day1, Utc, out var daily, out _);
            daily.TryClaim(config, Day1.AddDays(1), Utc, out daily, out _);

            daily.TryClaim(config, Day1.AddDays(3), Utc, out daily, out var grants);

            Assert.AreEqual(3, daily.ClaimedDays);
            Assert.AreEqual(1, daily.CalendarIndex);
            CollectionAssert.AreEqual(config.DailyCalendar[0], grants.Select(g => g.Reward).ToArray());
        }

        [Test]
        public void TryClaim_ConsecutiveDayWithReset_DoesNotReset()
        {
            var config = new MetaConfig(isCalendarResetOnMissedDay: true);
            DailyRewards.New().TryClaim(config, Day1, Utc, out var daily, out _);

            daily.TryClaim(config, Day1.AddDays(1), Utc, out daily, out _);

            Assert.AreEqual(2, daily.CalendarIndex);
        }

        [Test]
        public void TryClaim_Milestones8And15And23_PayOwnerRewardsOnceEach()
        {
            // MECHANICS 10: cumulative-days track with milestones at 8 / 15 / 23; contents by the owner.
            var expected = new[]
            {
                new[]
                {
                    Reward.CoinReward(300), Reward.BoosterReward(BoosterId.AddTray, 1), Reward.BoosterReward(BoosterId.Hand, 1),
                    Reward.BoosterReward(BoosterId.Shuffle, 1), Reward.BoosterReward(BoosterId.SuperShooter, 1)
                },
                new[] { Reward.CoinReward(600), Reward.UnlimitedHearts(60) },
                new[]
                {
                    Reward.CoinReward(1000), Reward.BoosterReward(BoosterId.AddTray, 2), Reward.BoosterReward(BoosterId.Hand, 2),
                    Reward.BoosterReward(BoosterId.Shuffle, 2), Reward.BoosterReward(BoosterId.SuperShooter, 2)
                }
            };
            var daily = DailyRewards.New();
            var milestoneDays = new System.Collections.Generic.List<int>();
            for (var day = 0; day < 30; day++)
            {
                daily.TryClaim(Config, Day1.AddDays(day * 2), Utc, out daily, out var grants);
                var milestone = grants.Where(g => g.Source == RewardSource.DailyMilestone).Select(g => g.Reward).ToArray();
                if (milestone.Length > 0)
                {
                    CollectionAssert.AreEqual(expected[milestoneDays.Count], milestone);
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

        // Module 36 (D70): the calendar opens by itself on the first map open of a local day.
        [Test]
        public void ShouldAutoShow_New_True()
        {
            Assert.IsTrue(DailyRewards.New().ShouldAutoShow(Config, Day1, Utc));
            Assert.AreEqual(DailyRewards.NeverShown, DailyRewards.New().LastShownDay);
        }

        [Test]
        public void ShouldAutoShow_ShownToday_FalseUntilTomorrow()
        {
            var shown = DailyRewards.New().WithShown(Config, Day1.AddHours(-12), Utc);

            Assert.IsFalse(shown.ShouldAutoShow(Config, Day1, Utc), "second map open the same day");
            Assert.IsTrue(shown.ShouldAutoShow(Config, Day1.AddMinutes(1), Utc), "after midnight");
        }

        [Test]
        public void ShouldAutoShow_ClaimedToday_False()
        {
            DailyRewards.New().TryClaim(Config, Day1, Utc, out var daily, out _);

            Assert.IsFalse(daily.ShouldAutoShow(Config, Day1, Utc));
            Assert.IsTrue(daily.ShouldAutoShow(Config, Day1.AddDays(1), Utc));
        }

        [Test]
        public void ShouldAutoShow_ClockSetBack_False()
        {
            var shown = DailyRewards.New().WithShown(Config, Day1, Utc);

            Assert.IsFalse(shown.ShouldAutoShow(Config, Day1.AddDays(-2), Utc));
        }

        [Test]
        public void ShouldAutoShow_LocalOffset_DayFollowsLocalMidnight()
        {
            // Istanbul midnight is 21:00 UTC: shown at 20:00 UTC, the next local day starts an hour later.
            var lateUtc = new DateTime(2026, 3, 2, 20, 0, 0, DateTimeKind.Utc);
            var shown = DailyRewards.New().WithShown(Config, lateUtc, Istanbul);

            Assert.IsFalse(shown.ShouldAutoShow(Config, lateUtc.AddMinutes(59), Istanbul));
            Assert.IsTrue(shown.ShouldAutoShow(Config, lateUtc.AddHours(1), Istanbul));
        }

        [Test]
        public void WithShown_SameDay_SameObject()
        {
            var shown = DailyRewards.New().WithShown(Config, Day1, Utc);

            Assert.AreSame(shown, shown.WithShown(Config, Day1.AddMinutes(-5), Utc));
        }

        [Test]
        public void TryClaim_KeepsLastShownDay()
        {
            var shown = DailyRewards.New().WithShown(Config, Day1, Utc);

            shown.TryClaim(Config, Day1, Utc, out var claimed, out _);

            Assert.AreEqual(shown.LastShownDay, claimed.LastShownDay);
        }
    }
}
