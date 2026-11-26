using System;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 36 (D65, D70): the calendar model for a sequence of days with a fake clock: claim, already claimed,
    /// missed day, a full round, before the unlock; the claim's grants leave the reward queue.
    /// </summary>
    public sealed class DailyRewardsPresenterTests
    {
        private static (UiTestSession Test, DailyRewardsPresenter Daily) At(int level)
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(level);
            return (test, new DailyRewardsPresenter(test.Session));
        }

        private static DailyDayState[] States(DailyRewardsPresenter daily) => daily.Days().Select(d => d.State).ToArray();

        [Test]
        public void BeforeUnlock_NotAvailableAndClaimPaysNothing()
        {
            var (test, daily) = At(3);
            var coins = test.Session.State.Wallet.Coins;

            Assert.IsFalse(daily.IsAvailable);
            Assert.IsFalse(daily.CanClaim);
            Assert.IsEmpty(daily.Claim());
            Assert.AreEqual(coins, test.Session.State.Wallet.Coins);
        }

        [Test]
        public void Day1_TodayFirstRestUpcoming_RewardsShownOpenly()
        {
            var (_, daily) = At(4);

            var days = daily.Days();

            Assert.AreEqual(7, days.Count);
            Assert.AreEqual(DailyDayState.Today, days[0].State);
            Assert.IsTrue(days.Skip(1).All(d => d.State == DailyDayState.Upcoming));
            Assert.AreEqual("Day 1", days[0].DayText);
            CollectionAssert.AreEqual(MetaConfig.Default.DailyCalendar[6], days[6].Rewards, "D65: every day's rewards shown");
            Assert.AreEqual(DailyRewardsPresenter.ClaimLabel, daily.ClaimText);
            Assert.AreEqual(0, daily.TodayIndex);
        }

        [Test]
        public void Claim_Day1_ChecksItAndPaysCoins()
        {
            var (test, daily) = At(4);
            var coins = test.Session.State.Wallet.Coins;

            var grants = daily.Claim();

            Assert.AreEqual(1, grants.Count);
            Assert.AreEqual(100, DailyRewardsPresenter.CoinsOf(grants));
            Assert.AreEqual(coins + 100, test.Session.State.Wallet.Coins);
            Assert.AreEqual(DailyDayState.Claimed, States(daily)[0]);
            Assert.AreEqual(DailyDayState.Upcoming, States(daily)[1]);
            Assert.AreEqual(0, daily.TodayIndex, "the day just paid stays highlighted as claimed");
            Assert.IsFalse(daily.CanClaim);
            Assert.AreEqual(DailyRewardsPresenter.ComeBackLabel, daily.ClaimText);
        }

        [Test]
        public void Claim_TakesItsGrantsOutOfTheRewardQueue()
        {
            var (test, daily) = At(4);

            daily.Claim();

            Assert.IsFalse(test.Session.TryTakeReward(RewardSource.DailyCalendar, out _), "never shown again on a win screen");
        }

        [Test]
        public void Claim_AlreadyClaimedToday_Empty()
        {
            var (test, daily) = At(4);
            daily.Claim();
            test.Clock.Advance(TimeSpan.FromHours(2));

            Assert.IsEmpty(daily.Claim());
        }

        [Test]
        public void NextDay_Day2Today_Day1Claimed()
        {
            var (test, daily) = At(4);
            daily.Claim();
            test.Clock.Advance(TimeSpan.FromDays(1));

            CollectionAssert.AreEqual(new[] { DailyDayState.Claimed, DailyDayState.Today, DailyDayState.Upcoming }, States(daily).Take(3));
            Assert.IsTrue(daily.CanClaim);
            var grants = daily.Claim();
            Assert.AreEqual(Reward.BoosterReward(BoosterId.AddTray, 1), grants[0].Reward);
            Assert.AreEqual(0, DailyRewardsPresenter.CoinsOf(grants), "no burst for a booster");
        }

        [Test]
        public void MissedDays_Default_CalendarGoesOn()
        {
            var (test, daily) = At(4);
            daily.Claim();
            test.Clock.Advance(TimeSpan.FromDays(4));

            Assert.AreEqual(1, daily.TodayIndex);
            Assert.AreEqual(DailyDayState.Claimed, States(daily)[0]);
        }

        [Test]
        public void FullRound_AllSevenClaimed_ThenNewRoundOnDay8()
        {
            var (test, daily) = At(4);
            for (var day = 0; day < 7; day++)
            {
                Assert.IsNotEmpty(daily.Claim(), $"day {day + 1}");
                if (day < 6)
                {
                    test.Clock.Advance(TimeSpan.FromDays(1));
                }
            }

            Assert.IsTrue(States(daily).All(s => s == DailyDayState.Claimed), "after day 7 every box is checked until tomorrow");
            Assert.AreEqual(6, daily.TodayIndex);
            test.Clock.Advance(TimeSpan.FromDays(1));
            Assert.AreEqual(DailyDayState.Today, States(daily)[0]);
            Assert.IsTrue(States(daily).Skip(1).All(s => s == DailyDayState.Upcoming));
            var grants = daily.Claim();
            Assert.IsTrue(grants.Any(g => g.Source == RewardSource.DailyMilestone), "day 8 is the first bonus");
            Assert.IsTrue(grants.First().Source == RewardSource.DailyCalendar, "calendar first, then the bonus");
        }

        // Plan review answer 2: one line under the calendar.
        [Test]
        public void TotalText_DaysAndNextBonus()
        {
            var (test, daily) = At(4);

            Assert.AreEqual("Days collected: 0. Next bonus on day 8", daily.TotalText);
            daily.Claim();
            test.Clock.Advance(TimeSpan.FromDays(1));
            daily.Claim();
            Assert.AreEqual("Days collected: 2. Next bonus on day 8", daily.TotalText);
        }

        [Test]
        public void TotalText_AfterTheLastBonus_DaysOnly()
        {
            var config = new MetaConfig(dailyMilestones: new[] { new DailyMilestone(1, new[] { Reward.CoinReward(5) }) });
            var test = new UiTestSession();
            var session = new LoopBlast.Platform.MetaSession(test.Clock, new InMemorySaveStore(), config, UnlockSchedule.Default,
                LevelTierTable.Default, EventCatalog.None);
            session.DevSetCurrentLevel(4);
            var daily = new DailyRewardsPresenter(session);

            daily.Claim();

            Assert.AreEqual("Days collected: 1", daily.TotalText);
        }

        [TestCase(RewardKind.Coins, 150, "150")]
        [TestCase(RewardKind.Booster, 1, "x1")]
        [TestCase(RewardKind.UnlimitedHeartsMinutes, 30, "30m")]
        [TestCase(RewardKind.UnlimitedHeartsMinutes, 60, "1h")]
        public void AmountText_ByKind(RewardKind kind, int amount, string expected)
        {
            Assert.AreEqual(expected, DailyRewardsPresenter.AmountText(new Reward(kind, amount)));
        }
    }
}
