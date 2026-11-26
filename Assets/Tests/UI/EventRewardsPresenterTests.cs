using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Merged event rewards (Module 37, review answer 4): coins summed, each booster summed, hearts summed.</summary>
    public sealed class EventRewardsPresenterTests
    {
        private static RewardGrant Free(Reward reward) => new RewardGrant(RewardSource.EventFreeTier, reward, "e");

        [Test]
        public void Merge_SameKindsSummedInFirstAppearanceOrder()
        {
            var merged = EventRewardsPresenter.Merge(new[]
            {
                Free(Reward.BoosterReward(BoosterId.Hand, 1)),
                Free(Reward.CoinReward(100)),
                Free(Reward.BoosterReward(BoosterId.Shuffle, 1)),
                Free(Reward.CoinReward(250)),
                Free(Reward.BoosterReward(BoosterId.Hand, 2)),
                Free(Reward.UnlimitedHearts(30)),
                Free(Reward.UnlimitedHearts(60))
            });

            CollectionAssert.AreEqual(new[]
            {
                Reward.BoosterReward(BoosterId.Hand, 3),
                Reward.CoinReward(350),
                Reward.BoosterReward(BoosterId.Shuffle, 1),
                Reward.UnlimitedHearts(90)
            }, merged);
        }

        [Test]
        public void Merge_EveryKind_AtMostMaxCards()
        {
            var grants = new System.Collections.Generic.List<RewardGrant>();
            for (var round = 0; round < 3; round++)
            {
                grants.Add(Free(Reward.CoinReward(10)));
                grants.Add(Free(Reward.UnlimitedHearts(15)));
                for (var b = 0; b < BoosterIds.Count; b++)
                {
                    grants.Add(Free(Reward.BoosterReward((BoosterId)b, 1)));
                }
            }

            Assert.AreEqual(EventRewardsPresenter.MaxCards, EventRewardsPresenter.Merge(grants).Count);
        }

        [Test]
        public void Merge_NullOrEmpty_Empty()
        {
            CollectionAssert.IsEmpty(EventRewardsPresenter.Merge(null));
            CollectionAssert.IsEmpty(EventRewardsPresenter.Merge(new RewardGrant[0]));
        }

        [Test]
        public void Texts_CoinsBoostersHearts()
        {
            Assert.AreEqual("1,000", EventRewardsPresenter.AmountText(Reward.CoinReward(1000)));
            Assert.AreEqual("x2", EventRewardsPresenter.AmountText(Reward.BoosterReward(BoosterId.Hand, 2)));
            Assert.AreEqual("1h", EventRewardsPresenter.AmountText(Reward.UnlimitedHearts(60)));
            Assert.AreEqual("1,000 coins + 1h hearts",
                EventRewardsPresenter.ListText(new[] { Reward.CoinReward(1000), Reward.UnlimitedHearts(60) }));
            Assert.AreEqual("Super Shooter x1", EventRewardsPresenter.ListText(new[] { Reward.BoosterReward(BoosterId.SuperShooter, 1) }));
        }
    }
}
