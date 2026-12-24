using System;
using System.Collections.Generic;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.Platform;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 37: the Win Streak and the Pixel Pass seasons through MetaSession over a fake clock: stars by tier, the
    /// streak reset on a loss and after the top checkpoint, unlocks by the highest level reached, the paid unlock, past seasons dropped, unlock levels, the leftover attempt,
    /// the win results, the tier reward queue and the Dev tools.
    /// </summary>
    public sealed class MetaSessionEventTests
    {
        private FakeClock clock;
        private InMemorySaveStore store;

        [SetUp]
        public void SetUp()
        {
            clock = new FakeClock(EventFixtures.SeasonStart.AddHours(1));
            store = new InMemorySaveStore();
        }

        private MetaSession NewSession() =>
            new MetaSession(clock, store, MetaConfig.Default, UnlockSchedule.Default, LevelTierTable.Default, EventFixtures.Catalog());

        // Wins the current level count times (each a new current level).
        private static List<RewardGrant> WinLevels(MetaSession session, int count)
        {
            var grants = new List<RewardGrant>();
            for (var i = 0; i < count; i++)
            {
                grants.AddRange(Win(session, session.CurrentLevel));
            }

            return grants;
        }

        private static IReadOnlyList<RewardGrant> Win(MetaSession session, int level)
        {
            Assert.IsTrue(session.TryStartLevel(level), $"level {level} starts");
            return session.RecordWin(level, 100, false);
        }

        private static void Lose(MetaSession session, int level)
        {
            Assert.IsTrue(session.TryStartLevel(level), $"level {level} starts");
            session.RecordLoss(level);
        }

        private static int Streak(MetaSession session) => session.State.EventOf(EventFixtures.StreakId)?.Points ?? 0;

        private static EventProgress Pass(MetaSession session) => session.ProgressOf(session.ActiveEventOf(EventKind.PixelPass));

        private static int[] StreakChests(IEnumerable<RewardGrant> grants) =>
            grants.Where(g => g.EventId == EventFixtures.StreakId).Select(g => g.Reward.Amount).ToArray();

        [Test]
        public void ActiveEventOf_BeforeTheUnlockLevels_Null()
        {
            var session = NewSession();
            WinLevels(session, 7);
            Assert.IsNull(session.ActiveEventOf(EventKind.WinStreak), "level 8: Win Streak unlocks at 9");

            WinLevels(session, 1);
            Assert.IsNotNull(session.ActiveEventOf(EventKind.WinStreak), "level 9");
            Assert.IsNull(session.ActiveEventOf(EventKind.PixelPass), "Pixel Pass unlocks at 15");

            WinLevels(session, 6);
            Assert.AreEqual(15, session.CurrentLevel);
            Assert.AreEqual("pixel-pass-1", session.ActiveEventOf(EventKind.PixelPass).Id);
        }

        // D71: stars per win follow the level's tier through LevelTierTable (Normal 1, Hard 2, Very Hard 3).
        [Test]
        public void RecordWin_StarsPerTier_NormalHardVeryHard()
        {
            var session = NewSession();
            WinLevels(session, 14);

            WinLevels(session, 3);
            Assert.AreEqual(3, Pass(session).Points, "levels 15 to 17 are Normal");
            Assert.AreEqual(DifficultyTier.Hard, LevelTierTable.Default.TierOf(18));

            Win(session, 18);
            Assert.AreEqual(5, Pass(session).Points, "level 18 is Hard: +2");
            Assert.AreEqual(2, session.LastWin.Single(r => r.Kind == EventKind.PixelPass).PointsAdded);
            Assert.AreEqual(1, session.LastWin.Single(r => r.Kind == EventKind.WinStreak).PointsAdded, "the Win Streak stays 1 per win");
        }

        // D71: every campaign win counts, replays included; a replayed Very Hard level gives 3 stars.
        [Test]
        public void RecordWin_ReplayOfAVeryHardLevel_ThreeStars()
        {
            var session = NewSession();
            WinLevels(session, 28);
            Assert.AreEqual(DifficultyTier.VeryHard, LevelTierTable.Default.TierOf(28));
            var before = Pass(session).Points;

            Win(session, 28);

            Assert.AreEqual(before + 3, Pass(session).Points);
            Assert.AreEqual(29, session.CurrentLevel, "a replay does not move the campaign");
        }

        // Item 3 of the owner's first Editor test (D71): unlocks follow the highest level reached, never the level
        // played. After reaching 15, a win on level 10 (Hard) adds 2 stars and both events count.
        [Test]
        public void RecordWin_ReplayOfLevel10AfterReaching15_BothEventsCountAndTwoStars()
        {
            var session = NewSession();
            session.DevSetCurrentLevel(15);
            Assert.AreEqual(DifficultyTier.Hard, LevelTierTable.Default.TierOf(10), "level 10 is Hard");

            Win(session, 10);

            CollectionAssert.AreEqual(new[] { EventKind.WinStreak, EventKind.PixelPass }, session.LastWin.Select(r => r.Kind).ToArray());
            Assert.AreEqual(2, Pass(session).Points);
            Assert.AreEqual(2, session.LastWin.Single(r => r.Kind == EventKind.PixelPass).PointsAdded);
            Assert.AreEqual(1, Streak(session));
            Assert.AreEqual(15, session.CurrentLevel, "the replay does not move the campaign");
        }

        // The same rule on the loss side: a replay below the unlock levels still resets the streak and warns about it.
        [Test]
        public void RecordLoss_ReplayBelowTheUnlockLevel_StreakResetAndWarned()
        {
            var session = NewSession();
            session.DevSetCurrentLevel(15);
            Win(session, 10);
            Win(session, 11);
            Assert.AreEqual(2, Streak(session));
            Assert.IsTrue(session.TryStartLevel(5));

            var items = session.PendingLossWarning().Items;
            session.RecordLoss(5);

            Assert.IsTrue(items.Any(i => !i.IsHeart && i.EventKind == EventKind.WinStreak && i.Before == 2 && i.After == 0));
            Assert.AreEqual(0, Streak(session));
        }

        // D71: the top checkpoint pays and the streak starts again at 0 with every chest unpaid; the next run pays again.
        [Test]
        public void RecordWin_StreakReachesTheTop_PaysEachChestOnceThenStartsAgainAndPaysAgain()
        {
            var session = NewSession();
            WinLevels(session, 8);

            var grants = WinLevels(session, 10);

            CollectionAssert.AreEqual(EventFixtures.ChestCoins.ToArray(), StreakChests(grants), "3, 6 and 10 pay once each");
            var progress = session.State.EventOf(EventFixtures.StreakId);
            Assert.AreEqual(0, progress.Points, "the streak starts again at 0 on the win that pays the top checkpoint");
            Assert.AreEqual(0, progress.FreeTiersPaid);
            var last = session.LastWin.Single(r => r.Kind == EventKind.WinStreak);
            Assert.AreEqual(9, last.PointsBefore);
            Assert.AreEqual(10, last.PointsAfter, "the card shows the top checkpoint reached");

            var again = WinLevels(session, 3);
            CollectionAssert.AreEqual(new[] { EventFixtures.ChestCoins[0] }, StreakChests(again), "the next run pays checkpoint 3 again");
            Assert.AreEqual(3, Streak(session));
        }

        // D71: a loss resets the streak to 0 and clears its paid chests, so the next run pays them again.
        [Test]
        public void RecordLoss_Streak7_ResetsToZeroThenChestsPayAgain()
        {
            var session = NewSession();
            WinLevels(session, 8);
            WinLevels(session, 7);
            Assert.AreEqual(7, Streak(session));

            Lose(session, session.CurrentLevel);

            var progress = session.State.EventOf(EventFixtures.StreakId);
            Assert.AreEqual(0, progress.Points);
            Assert.AreEqual(0, progress.FreeTiersPaid);
            var climb = WinLevels(session, 6);
            CollectionAssert.AreEqual(new[] { EventFixtures.ChestCoins[0], EventFixtures.ChestCoins[1] }, StreakChests(climb),
                "checkpoints 3 and 6 pay again");
        }

        // D71: a restart above the free levels is a lost attempt and resets the streak.
        [Test]
        public void RecordRestart_PaidLevel_StreakResets()
        {
            var session = NewSession();
            WinLevels(session, 8);
            WinLevels(session, 4);
            Assert.IsTrue(session.TryStartLevel(session.CurrentLevel));

            session.RecordRestart(session.CurrentLevel);

            Assert.AreEqual(0, Streak(session));
        }

        [Test]
        public void PendingLossWarning_Streak4_LineFallsTo0()
        {
            var session = NewSession();
            WinLevels(session, 8);
            WinLevels(session, 4);
            Assert.IsTrue(session.TryStartLevel(session.CurrentLevel));

            var items = session.PendingLossWarning().Items;

            Assert.AreEqual(2, items.Count);
            Assert.IsTrue(items[0].IsHeart);
            Assert.AreEqual(EventKind.WinStreak, items[1].EventKind);
            Assert.AreEqual(4, items[1].Before);
            Assert.AreEqual(0, items[1].After, "D71: Win Streak 4 -> 0");
        }

        // Review addition 2: the leftover attempt settled at load costs a heart and applies every active event's loss rule.
        [Test]
        public void Load_LeftoverAttempt_StreakResetsAndAHeartIsLost()
        {
            var session = NewSession();
            WinLevels(session, 8);
            WinLevels(session, 5);
            Assert.AreEqual(5, Streak(session));
            Assert.IsTrue(session.TryStartLevel(session.CurrentLevel));

            var next = NewSession();

            Assert.AreEqual(next.CurrentLevel, next.RecoveredLossLevel);
            Assert.AreEqual(0, Streak(next), "D71: the streak resets to 0");
            Assert.AreEqual(0, next.State.EventOf(EventFixtures.StreakId).FreeTiersPaid, "the 3-win chest pays again next run");
            Assert.AreEqual(MetaConfig.Default.MaxHearts - 1, next.HeartCount);
        }

        // Module 53 (D90): a leftover attempt on a level where leaving is free costs neither the heart nor the streak.
        [Test]
        public void Load_LeftoverAttemptOnAFreeLevel_StreakKept()
        {
            var session = NewSession();
            WinLevels(session, 13);
            Assert.AreEqual(5, Streak(session));
            Assert.IsTrue(session.TryStartLevel(1));

            var next = NewSession();

            Assert.AreEqual(MetaState.NoPendingAttempt, next.RecoveredLossLevel);
            Assert.AreEqual(5, Streak(next));
            Assert.AreEqual(MetaConfig.Default.MaxHearts, next.HeartCount);
        }

        // D71: the paid track is representative; Unlock pays every paid reward already reached, once.
        [Test]
        public void TryUnlockPaidTrack_PaysReachedTiersOnceAndLaterTiersPayBoth()
        {
            var session = NewSession();
            WinLevels(session, 18);
            Assert.AreEqual(5, Pass(session).Points, "tiers 2 and 4 reached");
            var coins = session.State.Wallet.Coins;
            var id = session.ActiveEventOf(EventKind.PixelPass).Id;
            session.TakeEventTierRewards();

            Assert.IsTrue(session.TryUnlockPaidTrack(id));

            Assert.AreEqual(coins + EventFixtures.PaidCoins[0] + EventFixtures.PaidCoins[1], session.State.Wallet.Coins);
            var paid = session.TakeRewards(RewardSource.EventPaidTier);
            CollectionAssert.AreEqual(new[] { EventFixtures.PaidCoins[0], EventFixtures.PaidCoins[1] }, paid.Select(g => g.Reward.Amount).ToArray());
            Assert.IsFalse(session.TryUnlockPaidTrack(id), "once");

            var grants = Win(session, session.CurrentLevel);
            var tier = grants.Where(g => g.EventId == id).Select(g => g.Reward.Amount).ToArray();
            CollectionAssert.AreEqual(new[] { EventFixtures.FreeCoins[2], EventFixtures.PaidCoins[2] }, tier, "tier 6: free and paid");
        }

        [Test]
        public void TryUnlockPaidTrack_PastSeason_False()
        {
            var session = NewSession();
            WinLevels(session, 15);
            clock.Advance(TimeSpan.FromDays(14));

            Assert.IsFalse(session.TryUnlockPaidTrack("pixel-pass-1"));
            Assert.IsTrue(session.TryUnlockPaidTrack("pixel-pass-2"));
        }

        // D71: progress of past seasons is dropped when a new season starts; the save format stays 2.
        [Test]
        public void Load_InANewSeason_PastSeasonDroppedStreakKept()
        {
            var session = NewSession();
            WinLevels(session, 16);
            Assert.IsNotNull(session.State.EventOf("pixel-pass-1"));
            clock.Advance(TimeSpan.FromDays(14));

            var next = NewSession();

            Assert.IsNull(next.State.EventOf("pixel-pass-1"));
            Assert.IsNull(store.TryLoad(out var saved) ? saved.EventOf("pixel-pass-1") : null, "dropped in the save too");
            Assert.AreEqual(8, Streak(next), "the Win Streak is kept");
            Assert.AreEqual(0, Pass(next).Points, "the new season starts at 0 stars");
            Assert.AreEqual(MetaState.CurrentFormatVersion, next.State.FormatVersion);
        }

        [Test]
        public void RecordWin_FirstWinOfANewSeason_DropsThePastSeason()
        {
            var session = NewSession();
            WinLevels(session, 16);
            clock.Advance(TimeSpan.FromDays(14));

            WinLevels(session, 1);

            Assert.IsNull(session.State.EventOf("pixel-pass-1"));
            Assert.AreEqual(1, session.State.EventOf("pixel-pass-2").Points);
        }

        [Test]
        public void BeforeTheStartDate_NoSeasonAndNothingDropped()
        {
            clock.Set(EventFixtures.SeasonStart.AddDays(-3));
            var session = NewSession();
            WinLevels(session, 16);

            Assert.IsNull(session.ActiveEventOf(EventKind.PixelPass));
            Assert.AreEqual(EventFixtures.SeasonStart, session.NextSeasonStartUtc);
            Assert.AreEqual(8, Streak(session), "the Win Streak still counts");
        }

        [Test]
        public void NextSeasonStartUtc_InSeasonOne_ItsEnd()
        {
            Assert.AreEqual(EventFixtures.SeasonStart.AddDays(14), NewSession().NextSeasonStartUtc);
        }

        [Test]
        public void LastWin_OnlyEventsThatCounted()
        {
            var session = NewSession();
            WinLevels(session, 8);
            CollectionAssert.IsEmpty(session.LastWin, "level 8: nothing unlocked");

            WinLevels(session, 1);
            Assert.AreEqual(9, session.LastWinLevel);
            CollectionAssert.AreEqual(new[] { EventKind.WinStreak }, session.LastWin.Select(r => r.Kind).ToArray());
        }

        [Test]
        public void TakeEventTierRewards_FreeAndPaidInQueueOrder_OthersKept()
        {
            var session = NewSession();
            WinLevels(session, 11);

            var taken = session.TakeEventTierRewards();

            Assert.IsTrue(taken.All(g => g.Source == RewardSource.EventFreeTier || g.Source == RewardSource.EventPaidTier));
            CollectionAssert.AreEqual(new[] { EventFixtures.ChestCoins[0] }, taken.Select(g => g.Reward.Amount).ToArray());
            Assert.IsTrue(session.Rewards.Items.Any(g => g.Source == RewardSource.LevelWin), "the LevelWin entries stay");
            CollectionAssert.IsEmpty(session.TakeEventTierRewards());
        }

        [Test]
        public void DevAddStreakWin_AppliesChestsWithoutQueuing()
        {
            var session = NewSession();
            Assert.IsFalse(session.DevAddStreakWin(out _), "locked before level 9");
            WinLevels(session, 8);
            session.TakeEventTierRewards();
            var coins = session.State.Wallet.Coins;
            var queued = session.Rewards.Count;

            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(session.DevAddStreakWin(out _));
            }

            Assert.AreEqual(3, Streak(session));
            Assert.AreEqual(coins + EventFixtures.ChestCoins[0], session.State.Wallet.Coins);
            Assert.AreEqual(queued, session.Rewards.Count, "nothing queued for a later win screen");
            Assert.AreEqual(8, session.State.Progression.HighestCompleted, "progression untouched");
        }

        [Test]
        public void DevAddStreakWin_UpToTen_StartsAgainAtZero()
        {
            var session = NewSession();
            WinLevels(session, 8);
            var paid = new List<RewardGrant>();
            for (var i = 0; i < 10; i++)
            {
                session.DevAddStreakWin(out var grants);
                paid.AddRange(grants);
            }

            CollectionAssert.AreEqual(EventFixtures.ChestCoins.ToArray(), StreakChests(paid));
            Assert.AreEqual(0, Streak(session));
            Assert.AreEqual(0, session.State.EventOf(EventFixtures.StreakId).FreeTiersPaid);
        }

        [Test]
        public void DevAddStar_OneStarPayingTiers()
        {
            var session = NewSession();
            Assert.IsFalse(session.DevAddStar(out _), "locked before level 15");
            WinLevels(session, 14);

            Assert.IsTrue(session.DevAddStar(out var first));
            Assert.IsTrue(session.DevAddStar(out var second));

            CollectionAssert.IsEmpty(first);
            Assert.AreEqual(EventFixtures.FreeCoins[0], second.Single().Reward.Amount);
            Assert.AreEqual(2, Pass(session).Points);
        }

        [Test]
        public void DevResetEvents_RemovesEveryEventProgress()
        {
            var session = NewSession();
            WinLevels(session, 16);

            session.DevResetEvents();

            CollectionAssert.IsEmpty(session.State.Events);
            Assert.AreEqual(0, Pass(session).Points);
        }
    }
}
