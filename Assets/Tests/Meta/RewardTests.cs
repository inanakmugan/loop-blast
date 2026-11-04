using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class RewardTests
    {
        [Test]
        public void Constructor_NonPositiveAmount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Reward.CoinReward(0));
        }

        [Test]
        public void Equals_SameValues_AreEqual()
        {
            Assert.AreEqual(Reward.BoosterReward(BoosterId.Hand, 2), Reward.BoosterReward(BoosterId.Hand, 2));
            Assert.AreNotEqual(Reward.BoosterReward(BoosterId.Hand, 2), Reward.BoosterReward(BoosterId.Shuffle, 2));
        }

        [Test]
        public void Constructor_NonBoosterKind_IgnoresBoosterArgument()
        {
            Assert.AreEqual(Reward.CoinReward(5), new Reward(RewardKind.Coins, 5, BoosterId.SuperShooter));
        }

        [Test]
        public void FeatureOf_EveryBooster_IsBoosterCategory()
        {
            for (var i = 0; i < BoosterIds.Count; i++)
            {
                Assert.AreEqual(FeatureCategory.Booster, UnlockSchedule.CategoryOf(BoosterIds.FeatureOf((BoosterId)i)));
            }
        }
    }
}
