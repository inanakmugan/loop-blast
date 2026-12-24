using System;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.Platform;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class MetaSessionTests
    {
        private FakeClock clock;
        private InMemorySaveStore store;

        [SetUp]
        public void SetUp()
        {
            clock = new FakeClock(MetaTime.Start);
            store = new InMemorySaveStore();
        }

        private MetaSession NewSession(params EventDef[] events) =>
            new MetaSession(clock, store, MetaConfig.Default, UnlockSchedule.Default, LevelTierTable.Default, events);

        private static void WinLevels(MetaSession session, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var level = session.CurrentLevel;
                Assert.IsTrue(session.TryStartLevel(level));
                session.RecordWin(level, 100, false);
            }
        }

        [Test]
        public void Constructor_EmptyStore_CreatesAndSavesNewPlayer()
        {
            var session = NewSession();

            Assert.AreEqual(500, session.State.Wallet.Coins);
            Assert.AreEqual(1, store.SaveCount);
            Assert.IsTrue(store.TryLoad(out _));
        }

        [Test]
        public void Constructor_SavedState_LoadsIt()
        {
            var first = NewSession();
            first.CreditCoins(1000);

            var second = NewSession();

            Assert.AreEqual(1500, second.State.Wallet.Coins);
        }

        [Test]
        public void RecordWin_Level1_Credits40AndQueuesReward()
        {
            var session = NewSession();
            session.TryStartLevel(1);

            var grants = session.RecordWin(1, 300, false);

            Assert.AreEqual(540, session.State.Wallet.Coins);
            Assert.AreEqual(2, session.CurrentLevel);
            CollectionAssert.AreEqual(grants, session.Rewards.Items);
        }

        [Test]
        public void RecordLoss_TakesHeartAndRegensThroughClock()
        {
            var session = NewSession();
            session.TryStartLevel(1);
            session.RecordLoss(1);
            Assert.AreEqual(4, session.HeartCount);

            clock.Advance(TimeSpan.FromMinutes(30));

            Assert.AreEqual(5, session.HeartCount);
        }

        [Test]
        public void TryStartLevel_NoHearts_FailsUntilRegen()
        {
            var session = NewSession();
            for (var i = 0; i < 5; i++)
            {
                session.TryStartLevel(1);
                session.RecordLoss(1);
            }

            Assert.IsFalse(session.TryStartLevel(1));
            clock.Advance(TimeSpan.FromMinutes(30));
            Assert.IsTrue(session.TryStartLevel(1));
        }

        [Test]
        public void TryStartLevel_LockedLevel_Fails()
        {
            Assert.IsFalse(NewSession().TryStartLevel(2));
        }

        [Test]
        public void TryStartLevel_BoosterUnlockLevel_GrantsIntroBooster()
        {
            var session = NewSession();
            WinLevels(session, 3);

            session.TryStartLevel(4);

            Assert.AreEqual(1, session.State.Boosters.Count(BoosterId.AddTray));
            Assert.IsTrue(session.Rewards.Items.Any(g => g.Source == RewardSource.BoosterIntro));
        }

        [Test]
        public void TryBuyContinue_FirstFreeThen900_PerAttempt()
        {
            var session = NewSession();
            session.TryStartLevel(1);

            Assert.AreEqual(0, session.ContinuePrice);
            Assert.IsTrue(session.TryBuyContinue());
            Assert.AreEqual(900, session.ContinuePrice);
            session.CreditCoins(2000);
            Assert.IsTrue(session.TryBuyContinue());
            Assert.AreEqual(1900, session.ContinuePrice);

            session.RecordLoss(1);
            session.TryStartLevel(1);

            Assert.AreEqual(900, session.ContinuePrice);
        }

        [Test]
        public void TryBuyContinue_Short_FailsAndKeepsCoins()
        {
            var session = NewSession();
            session.TryStartLevel(1);
            session.TryBuyContinue();

            Assert.IsFalse(session.TryBuyContinue());
            Assert.AreEqual(500, session.State.Wallet.Coins);
        }

        [Test]
        public void TryClaimDaily_BeforeUnlock_Fails()
        {
            var session = NewSession();

            Assert.IsFalse(session.CanClaimDaily);
            Assert.IsFalse(session.TryClaimDaily());
        }

        [Test]
        public void TryClaimDaily_AfterLevel3_AppliesRewardOncePerDay()
        {
            var session = NewSession();
            WinLevels(session, 3);
            var coins = session.State.Wallet.Coins;

            Assert.IsTrue(session.TryClaimDaily());
            Assert.AreEqual(coins + 100, session.State.Wallet.Coins);
            Assert.IsFalse(session.TryClaimDaily());

            clock.Advance(TimeSpan.FromDays(1));
            Assert.IsTrue(session.TryClaimDaily());
            Assert.AreEqual(1, session.State.Boosters.Count(BoosterId.AddTray));
        }

        [Test]
        public void TryClaimDaily_LocalOffsetFromClock_DayFollowsLocalMidnight()
        {
            var session = NewSession();
            WinLevels(session, 3);
            clock.LocalUtcOffset = TimeSpan.FromHours(3);
            clock.Set(new DateTime(2026, 3, 2, 20, 30, 0, DateTimeKind.Utc));
            Assert.IsTrue(session.TryClaimDaily());

            clock.Advance(TimeSpan.FromMinutes(29));
            Assert.IsFalse(session.CanClaimDaily, "still 23:59 local");
            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.IsTrue(session.CanClaimDaily, "local midnight passed, UTC date unchanged");
        }

        [Test]
        public void TryBuyContinue_ThirdAndFourthPaid_Cost2900()
        {
            var session = NewSession();
            session.CreditCoins(10000);
            session.TryStartLevel(1);
            session.TryBuyContinue();
            session.TryBuyContinue();
            session.TryBuyContinue();

            Assert.AreEqual(2900, session.ContinuePrice);
            Assert.IsTrue(session.TryBuyContinue());
            Assert.AreEqual(2900, session.ContinuePrice);
            Assert.AreEqual(10500 - 900 - 1900 - 2900, session.State.Wallet.Coins);
        }

        [Test]
        public void RecordWin_StreakLockedBeforeLevel9_NoProgress()
        {
            var streak = EventDefs.WinStreak("s", MetaTime.Start, MetaTime.Start.AddDays(7));
            var session = NewSession(streak);

            WinLevels(session, 3);

            Assert.IsNull(session.State.EventOf("s"));
            Assert.IsEmpty(session.ActiveEvents());
        }

        [Test]
        public void RecordLoss_ActiveStreak_ResetsAndWarningListedAfterTheHeart()
        {
            var streak = EventDefs.WinStreak("s", MetaTime.Start, MetaTime.Start.AddDays(7));
            var session = NewSession(streak);
            WinLevels(session, 8);
            WinLevels(session, 5);
            Assert.AreEqual(5, session.State.EventOf("s").Points);

            var warning = session.PendingLossWarning();
            session.TryStartLevel(session.CurrentLevel);
            session.RecordLoss(session.CurrentLevel);

            Assert.AreEqual(2, warning.Items.Count);
            Assert.AreEqual(0, warning.Items[1].After, "D71: a loss resets the streak to 0");
            Assert.AreEqual(0, session.State.EventOf("s").Points);
            Assert.AreEqual(4, session.HeartCount);
        }

        [Test]
        public void RecordWin_StreakCheckpoint_AppliesChestRewards()
        {
            var streak = EventDefs.WinStreak("s", MetaTime.Start, MetaTime.Start.AddDays(7));
            var session = NewSession(streak);
            WinLevels(session, 8);
            var before = session.State.Wallet.Coins;

            WinLevels(session, 3);

            Assert.AreEqual(before + 3 * 40 + 100, session.State.Wallet.Coins);
        }

        [Test]
        public void RecordWin_EventExpired_NoProgress()
        {
            var streak = EventDefs.WinStreak("s", MetaTime.Start, MetaTime.Start.AddDays(1));
            var session = NewSession(streak);
            WinLevels(session, 8);

            clock.Advance(TimeSpan.FromDays(2));
            WinLevels(session, 2);

            Assert.IsNull(session.State.EventOf("s"));
        }

        [Test]
        public void TryUnlockPaidTrack_Pass_AppliesPaidRewards()
        {
            var pass = EventDefs.PixelPass("p", MetaTime.Start, MetaTime.Start.AddDays(28));
            var session = NewSession(pass);
            WinLevels(session, 16);
            Assert.AreEqual(2, session.State.EventOf("p").Points);
            var before = session.State.Wallet.Coins;

            Assert.IsTrue(session.TryUnlockPaidTrack("p"));

            Assert.AreEqual(before + 100, session.State.Wallet.Coins);
            Assert.IsFalse(session.TryUnlockPaidTrack("p"));
            Assert.IsFalse(session.TryUnlockPaidTrack("unknown"));
        }

        [Test]
        public void UnlimitedHeartsReward_ExpiresThroughClock()
        {
            var session = NewSession();
            WinLevels(session, 3);
            for (var day = 0; day < 15; day++)
            {
                Assert.IsTrue(session.TryClaimDaily(), $"day {day + 1}");
                clock.Advance(TimeSpan.FromDays(1));
            }

            clock.Advance(TimeSpan.FromDays(-1));
            Assert.IsTrue(session.IsUnlimitedHearts, "day 15 milestone grants 60 minutes");
            clock.Advance(TimeSpan.FromMinutes(61));
            Assert.IsFalse(session.IsUnlimitedHearts);
        }

        [Test]
        public void TryBuyAndUseBooster_SavesEachChange()
        {
            var session = NewSession();
            WinLevels(session, 5);
            session.CreditCoins(5000);
            var saves = store.SaveCount;

            Assert.IsTrue(session.TryBuyBooster(BoosterId.AddTray));
            Assert.IsTrue(session.TryUseBooster(BoosterId.AddTray));
            Assert.IsFalse(session.TryBuyBooster(BoosterId.SuperShooter));

            Assert.AreEqual(saves + 2, store.SaveCount);
            store.TryLoad(out var saved);
            Assert.AreEqual(1 + MetaConfig.Default.BoosterPackSize - 1, saved.Boosters.Count(BoosterId.AddTray));
        }

        [Test]
        public void TryDequeueReward_DrainsInOrder()
        {
            var session = NewSession();
            WinLevels(session, 2);

            Assert.IsTrue(session.TryDequeueReward(out var first));
            Assert.AreEqual(RewardSource.LevelWin, first.Source);
            Assert.IsTrue(session.TryDequeueReward(out _));
            Assert.IsFalse(session.TryDequeueReward(out _));
        }

        [Test]
        public void TryRefillHearts_AfterLosses_ChargesAndFills()
        {
            var session = NewSession();
            session.CreditCoins(500);
            session.TryStartLevel(1);
            session.RecordLoss(1);

            Assert.IsTrue(session.TryRefillHearts());
            Assert.AreEqual(5, session.HeartCount);
            Assert.AreEqual(100, session.State.Wallet.Coins);
        }

        [Test]
        public void Constructor_SaveFromShorterCampaign_ResizesProgression()
        {
            var shortTable = LevelTierTable.Build(5, new int[0], new int[0]);
            new MetaSession(clock, store, MetaConfig.Default, UnlockSchedule.Default, shortTable, EventCatalog.None);

            var session = NewSession();

            Assert.AreEqual(LevelTierTable.Default.LevelCount, session.State.Progression.LevelCount);
        }

        [Test]
        public void TryStartLevel_Started_PendingAttemptSaved()
        {
            var session = NewSession();

            session.TryStartLevel(1);

            Assert.AreEqual(1, session.State.PendingAttempt);
            Assert.IsTrue(store.TryLoad(out var saved));
            Assert.AreEqual(1, saved.PendingAttempt, "saved with the start, so closing the game cannot dodge the heart");
        }

        [Test]
        public void TryStartLevel_Refused_NoPendingAttempt()
        {
            var session = NewSession();

            Assert.IsFalse(session.TryStartLevel(2));
            Assert.AreEqual(MetaState.NoPendingAttempt, session.State.PendingAttempt);
        }

        [Test]
        public void RecordWin_ClearsPendingAttempt()
        {
            var session = NewSession();
            session.TryStartLevel(1);

            session.RecordWin(1, 100, false);

            Assert.AreEqual(MetaState.NoPendingAttempt, session.State.PendingAttempt);
        }

        [Test]
        public void RecordLoss_ClearsPendingAttempt()
        {
            var session = NewSession();
            session.TryStartLevel(1);

            session.RecordLoss(1);

            Assert.AreEqual(MetaState.NoPendingAttempt, session.State.PendingAttempt);
        }

        [Test]
        public void Constructor_LeftoverPendingAttempt_CostsExactlyOneHeart()
        {
            // The tab was closed during a level (or on its loss result): the next launch records that loss once. Level 4 is
            // the first level where leaving costs a heart (D90).
            var first = NewSession();
            WinLevels(first, 3);
            Assert.IsTrue(first.TryStartLevel(4));

            var second = NewSession();
            var third = NewSession();

            Assert.AreEqual(4, second.HeartCount);
            Assert.AreEqual(4, second.RecoveredLossLevel);
            Assert.AreEqual(1, second.State.Progression.RecordOf(4).Attempts);
            Assert.AreEqual(MetaState.NoPendingAttempt, second.State.PendingAttempt);
            Assert.AreEqual(4, third.HeartCount, "a third launch costs nothing more");
            Assert.AreEqual(MetaState.NoPendingAttempt, third.RecoveredLossLevel);
        }

        // Module 53 (D90): on levels 1 to 3, where Restart and Map are free, closing the game is free too.
        [Test]
        public void Constructor_LeftoverAttemptOnLevel3_DroppedForFree()
        {
            var first = NewSession();
            WinLevels(first, 2);
            Assert.IsTrue(first.TryStartLevel(3));
            var attempts = first.State.Progression.RecordOf(3).Attempts;

            var second = NewSession();

            Assert.AreEqual(first.HeartCount, second.HeartCount);
            Assert.AreEqual(MetaState.NoPendingAttempt, second.RecoveredLossLevel);
            Assert.AreEqual(MetaState.NoPendingAttempt, second.State.PendingAttempt);
            Assert.AreEqual(attempts, second.State.Progression.RecordOf(3).Attempts, "no loss is recorded");
            Assert.IsTrue(store.TryLoad(out var saved));
            Assert.AreEqual(MetaState.NoPendingAttempt, saved.PendingAttempt, "the save no longer holds it");
        }

        [Test]
        public void Constructor_NoPendingAttempt_NothingRecorded()
        {
            var first = NewSession();
            first.TryStartLevel(1);
            first.RecordWin(1, 100, false);

            var second = NewSession();

            Assert.AreEqual(5, second.HeartCount);
            Assert.AreEqual(MetaState.NoPendingAttempt, second.RecoveredLossLevel);
        }

        [Test]
        public void Constructor_DevRunsNeverStartAnAttempt_NothingRecorded()
        {
            // The level picker and Auto never call TryStartLevel: a session that only read the state leaves none.
            NewSession();

            var second = NewSession();

            Assert.AreEqual(5, second.HeartCount);
            Assert.AreEqual(MetaState.NoPendingAttempt, second.State.PendingAttempt);
        }

        [Test]
        public void Constructor_PendingLevelNotPlayable_DroppedWithoutLoss()
        {
            var first = NewSession();
            first.TryStartLevel(1);
            store.Save(first.State.WithPendingAttempt(45));

            var second = NewSession();

            Assert.AreEqual(5, second.HeartCount);
            Assert.AreEqual(MetaState.NoPendingAttempt, second.State.PendingAttempt);
        }

        [TestCase(1, true)]
        [TestCase(3, true)]
        [TestCase(4, false)]
        public void IsRestartFree_LevelsOneToThree(int level, bool expected)
        {
            Assert.AreEqual(expected, NewSession().IsRestartFree(level));
        }

        [Test]
        public void RecordRestart_FreeLevel_NoLossAttemptStaysPending()
        {
            var session = NewSession();
            session.TryStartLevel(1);

            session.RecordRestart(1);

            Assert.AreEqual(5, session.HeartCount);
            Assert.AreEqual(0, session.State.Progression.RecordOf(1).Attempts);
            Assert.AreEqual(1, session.State.PendingAttempt);
        }

        [Test]
        public void RecordRestart_LevelFour_IsALoss()
        {
            var session = NewSession();
            WinLevels(session, 3);
            session.TryStartLevel(4);

            session.RecordRestart(4);

            Assert.AreEqual(4, session.HeartCount);
            Assert.AreEqual(1, session.State.Progression.RecordOf(4).Attempts);
            Assert.AreEqual(MetaState.NoPendingAttempt, session.State.PendingAttempt);
        }

        // Module 32: a failed load (or a free Return to map) ends the attempt without a loss.
        [Test]
        public void CancelPendingAttempt_PendingLevel_ClearedWithoutLoss()
        {
            var session = NewSession();
            WinLevels(session, 3);
            session.TryStartLevel(4);

            Assert.IsTrue(session.CancelPendingAttempt(4));

            Assert.AreEqual(MetaState.NoPendingAttempt, session.State.PendingAttempt);
            Assert.AreEqual(5, session.HeartCount);
            Assert.AreEqual(0, session.State.Progression.RecordOf(4).Attempts);
            Assert.AreEqual(4, session.CurrentLevel);
        }

        [Test]
        public void CancelPendingAttempt_OtherLevelOrNone_ChangesNothing()
        {
            var session = NewSession();
            Assert.IsFalse(session.CancelPendingAttempt(1), "nothing pending");

            session.TryStartLevel(1);
            Assert.IsFalse(session.CancelPendingAttempt(2));
            Assert.AreEqual(1, session.State.PendingAttempt);
        }

        [Test]
        public void CancelPendingAttempt_KeepsTheIntroGrant()
        {
            var session = NewSession();
            WinLevels(session, 3);
            session.TryStartLevel(4);

            session.CancelPendingAttempt(4);

            Assert.AreEqual(1, session.State.Boosters.Count(BoosterId.AddTray));
            Assert.IsTrue(session.State.Boosters.IsIntroClaimed(BoosterId.AddTray));
        }

        // Plan answer 7: the demo shop is unlimited, so credits stop at MetaConfig.MaxCoins and never overflow.
        [Test]
        public void CreditCoins_StopsAtMaxCoins()
        {
            var session = new MetaSession(new FakeClock(MetaTime.Start), new InMemorySaveStore(), new MetaConfig(maxCoins: 2000),
                UnlockSchedule.Default, LevelTierTable.Default, EventCatalog.None);

            Assert.AreEqual(1000, session.CreditCoins(1000));
            Assert.AreEqual(500, session.CreditCoins(1000), "only up to the cap");
            Assert.AreEqual(0, session.CreditCoins(1000));
            Assert.AreEqual(2000, session.State.Wallet.Coins);
            Assert.IsFalse(session.CanCredit(1));
        }

        [Test]
        public void CreditCoins_NearIntMax_NeverThrows()
        {
            var session = new MetaSession(new FakeClock(MetaTime.Start), new InMemorySaveStore(), new MetaConfig(maxCoins: int.MaxValue),
                UnlockSchedule.Default, LevelTierTable.Default, EventCatalog.None);
            session.CreditCoins(int.MaxValue - 1000);

            Assert.DoesNotThrow(() => session.CreditCoins(100000));
            Assert.AreEqual(int.MaxValue, session.State.Wallet.Coins);
            Assert.IsFalse(session.CanCredit(1));
        }

        [Test]
        public void CreditCoins_Negative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NewSession().CreditCoins(-1));
        }

        // --- Module 33 ---

        [Test]
        public void TryTakeReward_AfterWinWithIntroGrant_TakesLevelWinLeavesBoosterIntro()
        {
            var session = NewSession();
            WinLevels(session, 3);
            Assert.IsTrue(session.TryStartLevel(4), "level 4 hands out the Add Tray intro grant");
            session.RecordWin(4, 100, false);
            var before = session.Rewards.Count;

            Assert.IsTrue(session.TryTakeReward(RewardSource.LevelWin, out var grant));

            Assert.AreEqual(new RewardGrant(RewardSource.LevelWin, Reward.CoinReward(40)), grant);
            Assert.AreEqual(before - 1, session.Rewards.Count);
            Assert.IsTrue(session.Rewards.Items.Any(g => g.Source == RewardSource.BoosterIntro), "the intro entry waits for Module 35");
        }

        [Test]
        public void TryTakeReward_NothingWaiting_False()
        {
            Assert.IsFalse(NewSession().TryTakeReward(RewardSource.LevelWin, out _));
        }

        [Test]
        public void CreditWinAdBonus_CreditsWinCoinsOnceMoreAndQueuesNothing()
        {
            var session = NewSession();
            WinLevels(session, 1);
            var queued = session.Rewards.Count;

            Assert.AreEqual(40, session.CreditWinAdBonus());

            Assert.AreEqual(580, session.State.Wallet.Coins);
            Assert.AreEqual(queued, session.Rewards.Count);
        }

        [Test]
        public void CreditWinAdBonus_NearWalletCap_StopsAtCap()
        {
            var session = NewSession();
            session.CreditCoins(MetaConfig.Default.MaxCoins - 500 - 10);

            Assert.AreEqual(10, session.CreditWinAdBonus());
            Assert.AreEqual(MetaConfig.Default.MaxCoins, session.State.Wallet.Coins);
        }

        [Test]
        public void DevSetCurrentLevel_Thirteen_CurrentAndSavedWithoutRewards()
        {
            var session = NewSession();

            session.DevSetCurrentLevel(13);

            Assert.AreEqual(13, session.CurrentLevel);
            Assert.AreEqual(500, session.State.Wallet.Coins, "no coins");
            Assert.IsTrue(session.Rewards.IsEmpty, "no rewards");
            Assert.AreEqual(5, session.HeartCount);
            Assert.AreEqual(13, NewSession().CurrentLevel, "saved");
        }

        [TestCase(0)]
        [TestCase(51)]
        public void DevSetCurrentLevel_OutsideCampaign_Throws(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NewSession().DevSetCurrentLevel(level));
        }
    }
}
