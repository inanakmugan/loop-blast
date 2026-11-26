using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class EventDefsTests
    {
        private static readonly DateTime Start = MetaTime.Start;

        [Test]
        public void PixelPass_Default_KeepsStarsAndHasFreeAndPaidTracks()
        {
            var def = EventDefs.PixelPass("pass", Start, Start.AddDays(28));

            Assert.AreEqual(EventKind.PixelPass, def.Kind);
            Assert.AreEqual(EventDefs.DefaultStarsPerWin, def.Rule.PointsPerWin);
            Assert.AreEqual(LossRule.Keep, def.Rule.LossRule);
            Assert.AreEqual(10, def.Tiers.Count);
            foreach (var tier in def.Tiers)
            {
                Assert.IsNotEmpty(tier.Free);
                Assert.IsNotEmpty(tier.Paid);
            }
        }

        [Test]
        public void WinStreak_Default_CheckpointsAreTiers()
        {
            var def = EventDefs.WinStreak("streak", Start, Start.AddDays(7));

            Assert.AreEqual(EventKind.WinStreak, def.Kind);
            Assert.AreEqual(LossRule.ResetToZero, def.Rule.LossRule, "D71: a loss resets the streak to 0");
            Assert.IsTrue(def.Rule.RepeatsAfterTop, "D71: the top checkpoint starts the streak again at 0");
            CollectionAssert.AreEqual(new[] { 3, 6, 10 }, def.Rule.Checkpoints);
            Assert.AreEqual(3, def.Tiers.Count);
            for (var i = 0; i < def.Tiers.Count; i++)
            {
                Assert.AreEqual(def.Rule.Checkpoints[i], def.Tiers[i].Threshold);
                Assert.IsEmpty(def.Tiers[i].Paid);
            }
        }

        [Test]
        public void WinStreak_Default_OwnerChests()
        {
            var def = EventDefs.WinStreak("streak", Start, Start.AddDays(7));

            CollectionAssert.AreEqual(new[] { Reward.CoinReward(100) }, def.Tiers[0].Free);
            CollectionAssert.AreEqual(new[]
            {
                Reward.BoosterReward(BoosterId.AddTray, 1), Reward.BoosterReward(BoosterId.Hand, 1),
                Reward.BoosterReward(BoosterId.Shuffle, 1), Reward.BoosterReward(BoosterId.SuperShooter, 1)
            }, def.Tiers[1].Free);
            CollectionAssert.AreEqual(new[] { Reward.CoinReward(500), Reward.UnlimitedHearts(60) }, def.Tiers[2].Free);
        }

        [Test]
        public void WinStreak_CustomCheckpointsAndTiers_Used()
        {
            var def = EventDefs.WinStreak("streak", Start, Start.AddDays(7), new[] { 5 },
                new[] { new RewardTier(5, new[] { Reward.CoinReward(1) }) });

            CollectionAssert.AreEqual(new[] { 5 }, def.Rule.Checkpoints);
            Assert.AreEqual(5, def.Tiers[0].Threshold);
        }

        [Test]
        public void WinStreak_CustomCheckpointsWithoutTiers_Throws()
        {
            Assert.Throws<ArgumentException>(() => EventDefs.WinStreak("streak", Start, Start.AddDays(7), new[] { 5 }));
        }

        [Test]
        public void PixelPass_Default_TwoStarsPerTier()
        {
            var def = EventDefs.PixelPass("pass", Start, Start.AddDays(28));

            for (var i = 0; i < def.Tiers.Count; i++)
            {
                Assert.AreEqual(2 * (i + 1), def.Tiers[i].Threshold);
            }
        }
    }
}
