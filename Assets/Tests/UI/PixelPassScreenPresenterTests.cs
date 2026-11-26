using System;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The Pixel Pass screen (Module 37): header, tier rows, the Demo unlock through the reward queue.</summary>
    public sealed class PixelPassScreenPresenterTests
    {
        private static UiTestSession Events() => new UiTestSession(events: EventFixtures.Catalog());

        [Test]
        public void BeforeLevel15_NotAvailable()
        {
            var t = Events();
            t.WinLevels(13);

            var screen = new PixelPassScreenPresenter(t.Session);

            Assert.IsFalse(screen.IsAvailable);
            Assert.IsFalse(screen.CanUnlock);
            CollectionAssert.IsEmpty(screen.Rows);
        }

        [Test]
        public void Rows_ReachedNextUpcomingAndPaidLocked()
        {
            var t = Events();
            t.WinLevels(18);

            var screen = new PixelPassScreenPresenter(t.Session);

            Assert.AreEqual(5, screen.Stars, "15, 16, 17 Normal and 18 Hard");
            Assert.AreEqual("5 stars", screen.StarsText);
            Assert.AreEqual(2, screen.NextIndex);
            CollectionAssert.AreEqual(new[] { PassTierState.Reached, PassTierState.Reached, PassTierState.Next, PassTierState.Upcoming },
                screen.Rows.Select(r => r.State).ToArray());
            Assert.IsTrue(screen.Rows.All(r => r.IsPaidLocked));
            Assert.AreEqual("2", screen.Rows[0].StarsText);
            Assert.AreEqual("Hand x1", screen.Rows[3].FreeText);
            Assert.IsTrue(screen.CanUnlock);
            Assert.AreEqual("Ends in 14d 0h", screen.EndsText);
        }

        [Test]
        public void Unlock_PaysReachedPaidRewardsOnceThroughTheQueue()
        {
            var t = Events();
            t.WinLevels(18);
            var screen = new PixelPassScreenPresenter(t.Session);
            var coins = t.Session.State.Wallet.Coins;

            var rewards = screen.Unlock();

            CollectionAssert.AreEqual(new[] { Reward.CoinReward(EventFixtures.PaidCoins[0] + EventFixtures.PaidCoins[1]) }, rewards, "merged");
            Assert.AreEqual(coins + EventFixtures.PaidCoins[0] + EventFixtures.PaidCoins[1], t.Session.State.Wallet.Coins);
            Assert.IsFalse(t.Session.Rewards.Items.Any(g => g.Source == RewardSource.EventPaidTier), "taken out of the queue");
            Assert.IsTrue(screen.HasPaidTrack);
            Assert.IsFalse(screen.CanUnlock);
            Assert.IsTrue(screen.Rows.All(r => !r.IsPaidLocked));
            Assert.IsNull(screen.Unlock(), "once");
        }

        [Test]
        public void Unlock_NothingReached_UnlocksWithNoRewards()
        {
            var t = Events();
            t.WinLevels(14);
            var screen = new PixelPassScreenPresenter(t.Session);

            var rewards = screen.Unlock();

            CollectionAssert.IsEmpty(rewards);
            Assert.IsTrue(screen.HasPaidTrack);
        }

        [Test]
        public void Unlock_AfterTheSeasonEnded_NotOffered()
        {
            var t = Events();
            t.WinLevels(16);
            var screen = new PixelPassScreenPresenter(t.Session);

            t.Clock.Advance(TimeSpan.FromDays(14));

            Assert.IsFalse(screen.CanUnlock, "only while the season is active");
            Assert.IsNull(screen.Unlock());
        }
    }
}
