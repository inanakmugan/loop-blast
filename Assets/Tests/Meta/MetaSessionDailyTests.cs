using System;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.Platform;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 36: the daily rewards through MetaSession over a fake clock, for a sequence of days: unlock at level 4,
    /// claim, already claimed, missed days, the auto-open once per local day, saving and the Dev reset.
    /// </summary>
    public sealed class MetaSessionDailyTests
    {
        private FakeClock clock;
        private InMemorySaveStore store;

        [SetUp]
        public void SetUp()
        {
            clock = new FakeClock(MetaTime.Start);
            store = new InMemorySaveStore();
        }

        private MetaSession NewSession(MetaConfig config = null) =>
            new MetaSession(clock, store, config ?? MetaConfig.Default, UnlockSchedule.Default, LevelTierTable.Default, EventCatalog.None);

        private static MetaSession AtLevel(MetaSession session, int level)
        {
            session.DevSetCurrentLevel(level);
            return session;
        }

        [Test]
        public void BeforeUnlock_Level3_NoClaimNoAutoShow()
        {
            var session = AtLevel(NewSession(), 3);

            Assert.IsFalse(session.IsDailyUnlocked);
            Assert.IsFalse(session.CanClaimDaily);
            Assert.IsFalse(session.ShouldAutoShowDaily);
            Assert.IsFalse(session.TryClaimDaily());
        }

        [Test]
        public void AtUnlock_Level4_ClaimableAndAutoShows()
        {
            var session = AtLevel(NewSession(), UnlockSchedule.Default.LevelOf(Feature.DailyRewards));

            Assert.IsTrue(session.IsDailyUnlocked);
            Assert.IsTrue(session.CanClaimDaily);
            Assert.IsTrue(session.ShouldAutoShowDaily);
            Assert.AreEqual(0, session.DailyNextCalendarIndex);
        }

        [Test]
        public void Claim_Day1_CreditsCoinsAndQueuesTheGrant()
        {
            var session = AtLevel(NewSession(), 4);
            var coins = session.State.Wallet.Coins;

            Assert.IsTrue(session.TryClaimDaily());

            Assert.AreEqual(coins + 100, session.State.Wallet.Coins);
            Assert.IsTrue(session.IsDailyClaimedToday);
            Assert.IsTrue(session.TryTakeReward(RewardSource.DailyCalendar, out var grant));
            Assert.AreEqual(Reward.CoinReward(100), grant.Reward);
        }

        [Test]
        public void Claim_SameDayTwice_SecondFails()
        {
            var session = AtLevel(NewSession(), 4);
            session.TryClaimDaily();
            var coins = session.State.Wallet.Coins;

            clock.Advance(TimeSpan.FromHours(1));

            Assert.IsFalse(session.TryClaimDaily());
            Assert.IsFalse(session.CanClaimDaily);
            Assert.AreEqual(coins, session.State.Wallet.Coins);
        }

        [Test]
        public void Claim_NextDay_PaysDay2Booster()
        {
            var session = AtLevel(NewSession(), 4);
            session.TryClaimDaily();
            clock.Advance(TimeSpan.FromDays(1));

            Assert.AreEqual(1, session.DailyNextCalendarIndex);
            Assert.IsTrue(session.TryClaimDaily());
            Assert.AreEqual(1, session.State.Boosters.Count(BoosterId.AddTray));
        }

        // Answer 3 of the plan review: a booster not yet unlocked at the current level is granted like any other.
        [Test]
        public void Claim_Day4AtLevel5_GrantsHandBeforeItsUnlock()
        {
            var session = AtLevel(NewSession(), 5);
            for (var day = 0; day < 4; day++)
            {
                Assert.IsTrue(session.TryClaimDaily(), $"day {day + 1}");
                clock.Advance(TimeSpan.FromDays(1));
            }

            Assert.Less(5, UnlockSchedule.Default.LevelOf(Feature.Hand));
            Assert.AreEqual(1, session.State.Boosters.Count(BoosterId.Hand));
        }

        [Test]
        public void MissedDays_Default_CalendarGoesOn()
        {
            var session = AtLevel(NewSession(), 4);
            session.TryClaimDaily();
            clock.Advance(TimeSpan.FromDays(5));

            Assert.AreEqual(1, session.DailyNextCalendarIndex);
        }

        [Test]
        public void MissedDays_ResetConfig_BackToDay1()
        {
            var session = AtLevel(NewSession(new MetaConfig(isCalendarResetOnMissedDay: true)), 4);
            session.TryClaimDaily();
            clock.Advance(TimeSpan.FromDays(1));
            session.TryClaimDaily();
            clock.Advance(TimeSpan.FromDays(3));

            Assert.AreEqual(0, session.DailyNextCalendarIndex);
        }

        [Test]
        public void MarkDailyShown_SameDay_NoAutoShowThenNextDayAgain()
        {
            var session = AtLevel(NewSession(), 4);

            session.MarkDailyShown();

            Assert.IsFalse(session.ShouldAutoShowDaily);
            Assert.IsTrue(session.CanClaimDaily, "shown, not claimed: the button still claims");
            clock.Advance(TimeSpan.FromDays(1));
            Assert.IsTrue(session.ShouldAutoShowDaily);
        }

        [Test]
        public void MarkDailyShown_Saved_NextLaunchRemembers()
        {
            var session = AtLevel(NewSession(), 4);
            session.MarkDailyShown();

            var next = NewSession();

            Assert.IsFalse(next.ShouldAutoShowDaily);
        }

        [Test]
        public void MarkDailyShown_Twice_SavesOnce()
        {
            var session = AtLevel(NewSession(), 4);
            session.MarkDailyShown();
            var saves = store.SaveCount;

            session.MarkDailyShown();

            Assert.AreEqual(saves, store.SaveCount);
        }

        [Test]
        public void LocalOffset_AutoShowFollowsLocalMidnight()
        {
            // 20:00 UTC is 23:00 in a UTC+3 zone; the next local day begins at 21:00 UTC.
            clock.Set(new DateTime(2026, 3, 2, 20, 0, 0, DateTimeKind.Utc));
            clock.LocalUtcOffset = TimeSpan.FromHours(3);
            var session = AtLevel(NewSession(), 4);
            session.MarkDailyShown();

            clock.Advance(TimeSpan.FromMinutes(59));
            Assert.IsFalse(session.ShouldAutoShowDaily);
            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.IsTrue(session.ShouldAutoShowDaily);
        }

        [Test]
        public void Claim_Day8_MilestoneQueuedToo()
        {
            var session = AtLevel(NewSession(), 4);
            for (var day = 0; day < 7; day++)
            {
                session.TryClaimDaily();
                clock.Advance(TimeSpan.FromDays(1));
            }

            while (session.TryDequeueReward(out _))
            {
            }

            Assert.IsTrue(session.TryClaimDaily());
            var sources = new System.Collections.Generic.List<RewardSource>();
            while (session.TryDequeueReward(out var grant))
            {
                sources.Add(grant.Source);
            }

            Assert.IsTrue(sources.Contains(RewardSource.DailyCalendar));
            Assert.IsTrue(sources.Contains(RewardSource.DailyMilestone));
            Assert.AreEqual(8, session.State.Daily.ClaimedDays);
        }

        [Test]
        public void DevResetDaily_ClaimedAndShown_ClaimableAndAutoShowsAgain()
        {
            var session = AtLevel(NewSession(), 4);
            session.MarkDailyShown();
            session.TryClaimDaily();

            session.DevResetDaily();

            Assert.IsTrue(session.CanClaimDaily);
            Assert.IsTrue(session.ShouldAutoShowDaily);
            Assert.AreEqual(0, session.State.Daily.ClaimedDays);
            Assert.IsFalse(NewSession().State.Daily.ClaimedDays > 0, "saved");
        }

        [Test]
        public void ClaimedDays_CountAcrossAWeek()
        {
            var session = AtLevel(NewSession(), 4);
            var claimed = Enumerable.Range(0, 7).Count(day =>
            {
                var ok = session.TryClaimDaily();
                clock.Advance(TimeSpan.FromDays(1));
                return ok;
            });

            Assert.AreEqual(7, claimed);
            Assert.AreEqual(0, session.DailyNextCalendarIndex, "the calendar cycles after day 7");
        }
    }
}
