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
        public void RecordWin_StarsPerWin_UsesRule()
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
        public void RecordLoss_PixelPass_KeepsStars()
        {
            var def = Pass();
            var progress = EventProgress.Start(def).RecordWin(def, Start, out _);

            Assert.AreEqual(1, progress.RecordLoss(def, Start).Points);
        }

        // D71 (amends D24): a loss resets the Win Streak to 0 and unpays its chests.
        [Test]
        public void RecordLoss_WinStreak_ResetsToZeroAndClearsThePaidChests()
        {
            var def = Streak();
            var progress = EventProgress.Start(def);
            for (var i = 0; i < 3; i++)
            {
                progress = progress.RecordWin(def, Start, out _);
            }

            Assert.AreEqual(1, progress.FreeTiersPaid, "the 2-win chest was paid");
            var after = progress.RecordLoss(def, Start);

            Assert.AreEqual(0, after.Points);
            Assert.AreEqual(0, after.FreeTiersPaid);
            Assert.AreEqual(0, after.PaidTiersPaid);
            Assert.AreEqual(0, progress.PointsAfterLoss(def, Start), "the loss warning reads 3 -> 0");
        }

        [Test]
        public void RecordLoss_WinStreakOnCheckpoint_StillResets()
        {
            var def = Streak();
            var progress = EventProgress.Start(def).RecordWin(def, Start, out _).RecordWin(def, Start, out _);

            Assert.AreEqual(0, progress.RecordLoss(def, Start).Points, "D71: no fallback to the checkpoint");
        }

        [Test]
        public void RecordLoss_WinStreakAtZero_Unchanged()
        {
            var def = Streak();
            var start = EventProgress.Start(def);

            Assert.AreSame(start, start.RecordLoss(def, Start));
        }

        // D71: each run pays its chests again.
        [Test]
        public void RecordWin_StreakAfterAReset_PaysTheChestAgain()
        {
            var def = Streak();
            var progress = EventProgress.Start(def);
            var paid = new System.Collections.Generic.List<int>();
            foreach (var isWin in new[] { true, true, true, false, true, true })
            {
                if (isWin)
                {
                    progress = progress.RecordWin(def, Start, out var grants);
                    paid.AddRange(grants.Select(g => g.Reward.Amount));
                }
                else
                {
                    progress = progress.RecordLoss(def, Start);
                }
            }

            Assert.AreEqual(2, progress.Points);
            CollectionAssert.AreEqual(new[] { 200, 200 }, paid);
        }

        [Test]
        public void RecordLoss_ResetToZero_KeepsThePaidTrackOwned()
        {
            var def = Streak();
            var progress = new EventProgress(def.Id, 3, 1, 1, true);

            var after = progress.RecordLoss(def, Start);

            Assert.IsTrue(after.HasPaidTrack);
            Assert.AreEqual(0, after.PaidTiersPaid);
        }

        // The D24 rule stays available for data (no event uses it since D71).
        [Test]
        public void RecordLoss_FallBackRule_FallsBackAndKeepsThePaidTiers()
        {
            var def = new EventDef("fall", EventKind.WinStreak, Start, End, new ProgressRule(1, LossRule.FallBackToCheckpoint, new[] { 2, 4 }),
                new[] { new RewardTier(2, new[] { Reward.CoinReward(200) }), new RewardTier(4, new[] { Reward.CoinReward(400) }) });
            var progress = EventProgress.Start(def);
            for (var i = 0; i < 3; i++)
            {
                progress = progress.RecordWin(def, Start, out _);
            }

            var after = progress.RecordLoss(def, Start);

            Assert.AreEqual(2, after.Points);
            Assert.AreEqual(1, after.FreeTiersPaid);
        }

        [Test]
        public void RecordLoss_AfterEnd_ChangesNothing()
        {
            var def = Streak();
            var progress = EventProgress.Start(def).RecordWin(def, Start, out _).RecordWin(def, Start, out _).RecordWin(def, Start, out _);

            Assert.AreEqual(3, progress.RecordLoss(def, End).Points);
            Assert.AreEqual(3, progress.PointsAfterLoss(def, End));
        }

        // D71: paying the top checkpoint starts the streak again at 0, and its checkpoints pay again.
        [Test]
        public void RecordWin_StreakTopPaid_StartsAgainAtZeroAndPaysAgain()
        {
            var def = Streak();
            var progress = EventProgress.Start(def);
            var paid = new System.Collections.Generic.List<int>();
            for (var i = 0; i < 4; i++)
            {
                progress = progress.RecordWin(def, Start, out var grants);
                paid.AddRange(grants.Select(g => g.Reward.Amount));
            }

            Assert.AreEqual(0, progress.Points, "the 4th win paid the top checkpoint");
            Assert.AreEqual(0, progress.FreeTiersPaid);
            for (var i = 0; i < 2; i++)
            {
                progress = progress.RecordWin(def, Start, out var grants);
                paid.AddRange(grants.Select(g => g.Reward.Amount));
            }

            CollectionAssert.AreEqual(new[] { 200, 400, 200 }, paid);
            Assert.AreEqual(2, progress.Points);
            Assert.AreEqual(1, progress.FreeTiersPaid);
        }

        [Test]
        public void RecordWin_NonRepeatingRuleTopPaid_KeepsCounting()
        {
            var def = new EventDef("plain", EventKind.WinStreak, Start, End, new ProgressRule(1, LossRule.Keep, new[] { 2, 4 }),
                new[] { new RewardTier(2, new[] { Reward.CoinReward(200) }), new RewardTier(4, new[] { Reward.CoinReward(400) }) });
            var progress = EventProgress.Start(def);
            for (var i = 0; i < 5; i++)
            {
                progress = progress.RecordWin(def, Start, out _);
            }

            Assert.AreEqual(5, progress.Points);
            Assert.AreEqual(2, progress.FreeTiersPaid);
        }

        [Test]
        public void RecordWin_Tier_PointsFollowTheRule()
        {
            var def = new EventDef("pass-t", EventKind.PixelPass, Start, End, new ProgressRule(new[] { 1, 2, 3 }, LossRule.Keep, null, false),
                new RewardTier[0]);

            Assert.AreEqual(2, EventProgress.Start(def).RecordWin(def, Start, DifficultyTier.Hard, out _).Points);
            Assert.AreEqual(3, EventProgress.Start(def).RecordWin(def, Start, DifficultyTier.VeryHard, out _).Points);
            Assert.AreEqual(1, EventProgress.Start(def).RecordWin(def, Start, out _).Points, "no tier: Normal");
        }

        [Test]
        public void AddPoints_BelowOne_Throws()
        {
            var def = Pass();

            Assert.Throws<ArgumentOutOfRangeException>(() => EventProgress.Start(def).AddPoints(def, Start, 0, out _));
        }

        [Test]
        public void Constructor_NegativePoints_Throws()
        {
            Assert.Throws<ArgumentException>(() => new EventProgress("e", -1, 0, 0, false));
        }

        [Test]
        public void RecordWin_OtherEventsDef_Throws()
        {
            var progress = EventProgress.Start(Pass());

            Assert.Throws<ArgumentException>(() => progress.RecordWin(Streak(), Start, out _));
        }

        // Module 47 (D82): the best win streak rises with the streak and is never lowered.
        [Test]
        public void BestPoints_RisesWithWins_StaysAfterALoss()
        {
            var def = Streak();
            var now = Start.AddHours(1);

            var progress = EventProgress.Start(def).RecordWin(def, now, out _).RecordWin(def, now, out _).RecordWin(def, now, out _);
            Assert.AreEqual(3, progress.BestPoints);

            progress = progress.RecordLoss(def, now);
            Assert.AreEqual(0, progress.Points);
            Assert.AreEqual(3, progress.BestPoints, "a loss keeps the best");

            progress = progress.RecordWin(def, now, out _);
            Assert.AreEqual(3, progress.BestPoints, "a shorter run does not lower it");
        }

        // Module 47: the streak starts again at 0 after its top checkpoint; the best keeps the top it reached.
        [Test]
        public void BestPoints_TopCheckpointRestart_KeepsTheTop()
        {
            var def = Streak();
            var now = Start.AddHours(1);
            var progress = EventProgress.Start(def);
            for (var i = 0; i < 4; i++)
            {
                progress = progress.RecordWin(def, now, out _);
            }

            Assert.AreEqual(0, progress.Points, "restarted after the top checkpoint");
            Assert.AreEqual(4, progress.BestPoints);
        }

        // Module 47: a new progress, and one built without a best (an older save), start the best at the points.
        [Test]
        public void BestPoints_Constructors_StartAtThePoints_RefuseBelow()
        {
            Assert.AreEqual(0, EventProgress.Start(Streak()).BestPoints);
            Assert.AreEqual(2, new EventProgress("streak-1", 2, 1, 0, false).BestPoints);
            Assert.AreEqual(5, new EventProgress("streak-1", 2, 1, 0, false, 5).BestPoints);
            Assert.Throws<ArgumentException>(() => new EventProgress("streak-1", 2, 1, 0, false, 1));
        }

        // Module 47: outside the window nothing changes, the best included.
        [Test]
        public void BestPoints_Inactive_Unchanged()
        {
            var def = Streak();
            var progress = new EventProgress("streak-1", 1, 0, 0, false, 3);

            Assert.AreSame(progress, progress.RecordWin(def, End, out _));
        }
    }
}
