using System;
using System.Linq;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class EventProgressTests
    {
        private static readonly DateTime Start = MetaTime.Start;
        private static readonly DateTime End = MetaTime.Start.AddDays(7);

        private static EventDef Pass() => EventDefs.PixelPass("pass-1", Start, End, 1, new[]
        {
            new RewardTier(1, new[] { Reward.CoinReward(10) }, new[] { Reward.CoinReward(100) }),
            new RewardTier(3, new[] { Reward.CoinReward(30) }, new[] { Reward.BoosterReward(BoosterId.Hand, 1) })
        });

        private static EventDef Streak() => EventDefs.WinStreak("streak-1", Start, End, new[] { 2, 4 }, new[]
        {
            new RewardTier(2, new[] { Reward.CoinReward(200) }),
            new RewardTier(4, new[] { Reward.CoinReward(400) })
        });

        [Test]
        public void RecordWin_Active_AddsPointsAndPaysReachedFreeTier()
        {
            var def = Pass();

            var progress = EventProgress.Start(def).RecordWin(def, Start.AddHours(1), out var grants);

            Assert.AreEqual(1, progress.Points);
            Assert.AreEqual(1, progress.FreeTiersPaid);
            CollectionAssert.AreEqual(new[] { new RewardGrant(RewardSource.EventFreeTier, Reward.CoinReward(10), "pass-1") }, grants);
        }

        [Test]
        public void RecordWin_BeforeStart_ChangesNothing()
        {
            var def = Pass();
            var start = EventProgress.Start(def);

            var progress = start.RecordWin(def, Start.AddTicks(-1), out var grants);

            Assert.AreSame(start, progress);
            Assert.IsEmpty(grants);
        }

        [Test]
        public void RecordWin_AtEnd_ChangesNothing()
        {
            // The window is [start, end).
            var def = Pass();

            var progress = EventProgress.Start(def).RecordWin(def, End, out var grants);

            Assert.AreEqual(0, progress.Points);
            Assert.IsEmpty(grants);
        }

        [Test]
        public void RecordWin_KeysPerWin_UsesRule()
        {
            var def = EventDefs.PixelPass("pass-3", Start, End, 3);

            var progress = EventProgress.Start(def).RecordWin(def, Start, out _);

            Assert.AreEqual(3, progress.Points);
        }

        [Test]
        public void RecordWin_WithoutPaidTrack_PaysFreeOnly()
        {
            var def = Pass();

            EventProgress.Start(def).RecordWin(def, Start, out var grants);

            Assert.IsTrue(grants.All(g => g.Source == RewardSource.EventFreeTier));
        }

        [Test]
        public void TryUnlockPaidTrack_AfterTiers_PaysPaidBacklogOnce()
        {
            var def = Pass();
            var progress = EventProgress.Start(def);
            for (var i = 0; i < 3; i++)
            {
                progress = progress.RecordWin(def, Start, out _);
            }

            var ok = progress.TryUnlockPaidTrack(def, out var paid, out var grants);

            Assert.IsTrue(ok);
            Assert.IsTrue(paid.HasPaidTrack);
            CollectionAssert.AreEqual(new[] { Reward.CoinReward(100), Reward.BoosterReward(BoosterId.Hand, 1) },
                grants.Select(g => g.Reward).ToArray());
            Assert.IsTrue(grants.All(g => g.Source == RewardSource.EventPaidTier));
            Assert.IsFalse(paid.TryUnlockPaidTrack(def, out _, out _));
        }

        [Test]
        public void RecordWin_PaidTrackOwned_PaysBothTracks()
        {
            var def = Pass();
            EventProgress.Start(def).TryUnlockPaidTrack(def, out var progress, out var none);
            Assert.IsEmpty(none);

            progress.RecordWin(def, Start, out var grants);

            Assert.AreEqual(2, grants.Count);
            Assert.AreEqual(RewardSource.EventFreeTier, grants[0].Source);
            Assert.AreEqual(RewardSource.EventPaidTier, grants[1].Source);
        }

        [Test]
        public void RecordLoss_PixelPass_KeepsKeys()
        {
            var def = Pass();
            var progress = EventProgress.Start(def).RecordWin(def, Start, out _);

            Assert.AreEqual(1, progress.RecordLoss(def, Start).Points);
        }

        [Test]
        public void RecordLoss_WinStreak_FallsBackToLastCheckpoint()
        {
            // D24: a loss falls back to the last checkpoint.
            var def = Streak();
            var progress = EventProgress.Start(def);
            for (var i = 0; i < 3; i++)
            {
                progress = progress.RecordWin(def, Start, out _);
            }

            Assert.AreEqual(2, progress.RecordLoss(def, Start).Points);
        }

        [Test]
        public void RecordLoss_WinStreakBeforeFirstCheckpoint_FallsToZero()
        {
            var def = Streak();
            var progress = EventProgress.Start(def).RecordWin(def, Start, out _);

            Assert.AreEqual(0, progress.RecordLoss(def, Start).Points);
        }

        [Test]
        public void RecordLoss_WinStreakOnCheckpoint_KeepsIt()
        {
            var def = Streak();
            var progress = EventProgress.Start(def).RecordWin(def, Start, out _).RecordWin(def, Start, out _);

            Assert.AreEqual(2, progress.RecordLoss(def, Start).Points);
        }

        [Test]
        public void RecordWin_StreakReclimbAfterFallback_DoesNotPayCheckpointTwice()
        {
            var def = Streak();
            var progress = EventProgress.Start(def);
            var paid = 0;
            foreach (var isWin in new[] { true, true, true, false, true, true })
            {
                if (isWin)
                {
                    progress = progress.RecordWin(def, Start, out var grants);
                    paid += grants.Sum(g => g.Reward.Amount);
                }
                else
                {
                    progress = progress.RecordLoss(def, Start);
                }
            }

            Assert.AreEqual(4, progress.Points);
            Assert.AreEqual(600, paid);
        }

        [Test]
        public void RecordLoss_AfterEnd_ChangesNothing()
        {
            var def = Streak();
            var progress = EventProgress.Start(def).RecordWin(def, Start, out _).RecordWin(def, Start, out _).RecordWin(def, Start, out _);

            Assert.AreEqual(3, progress.RecordLoss(def, End).Points);
            Assert.AreEqual(3, progress.PointsAfterLoss(def, End));
        }

        [Test]
        public void RecordWin_OtherEventsDef_Throws()
        {
            var progress = EventProgress.Start(Pass());

            Assert.Throws<ArgumentException>(() => progress.RecordWin(Streak(), Start, out _));
        }
    }
}
