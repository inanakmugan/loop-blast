using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class EventDefTests
    {
        private static readonly DateTime Start = MetaTime.Start;

        [Test]
        public void IsActive_Window_IsHalfOpen()
        {
            var def = EventDefs.PixelPass("p", Start, Start.AddDays(1));

            Assert.IsFalse(def.IsActive(Start.AddTicks(-1)));
            Assert.IsTrue(def.IsActive(Start));
            Assert.IsTrue(def.IsActive(Start.AddDays(1).AddTicks(-1)));
            Assert.IsFalse(def.IsActive(Start.AddDays(1)));
        }

        [Test]
        public void Remaining_ActiveAndAfter_CountsDownToZero()
        {
            var def = EventDefs.PixelPass("p", Start, Start.AddHours(10));

            Assert.AreEqual(TimeSpan.FromHours(4), def.Remaining(Start.AddHours(6)));
            Assert.AreEqual(TimeSpan.Zero, def.Remaining(Start.AddHours(11)));
        }

        [Test]
        public void Constructor_EndBeforeStart_Throws()
        {
            Assert.Throws<ArgumentException>(() => EventDefs.PixelPass("p", Start, Start));
        }

        [Test]
        public void Constructor_TiersNotAscending_Throws()
        {
            var tiers = new[] { new RewardTier(3, new[] { Reward.CoinReward(1) }), new RewardTier(3, new[] { Reward.CoinReward(1) }) };

            Assert.Throws<ArgumentException>(() => new EventDef("p", EventKind.PixelPass, Start, Start.AddDays(1),
                new ProgressRule(1, LossRule.Keep), tiers));
        }

        [Test]
        public void Constructor_EmptyId_Throws()
        {
            Assert.Throws<ArgumentException>(() => EventDefs.WinStreak("", Start, Start.AddDays(1)));
        }

        [Test]
        public void UnlockFeature_ByKind_MapsToMetaFeature()
        {
            Assert.AreEqual(Feature.PixelPass, EventDefs.PixelPass("p", Start, Start.AddDays(1)).UnlockFeature);
            Assert.AreEqual(Feature.WinStreak, EventDefs.WinStreak("s", Start, Start.AddDays(1)).UnlockFeature);
        }

        [Test]
        public void PointsAfterLoss_ResetToZero_ReturnsZero()
        {
            Assert.AreEqual(0, new ProgressRule(1, LossRule.ResetToZero).PointsAfterLoss(7));
        }

        [Test]
        public void ProgressRule_CheckpointsNotAscending_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ProgressRule(1, LossRule.FallBackToCheckpoint, new[] { 5, 3 }));
        }

        [Test]
        public void RewardTier_UninitialisedReward_Throws()
        {
            Assert.Throws<ArgumentException>(() => new RewardTier(1, new[] { default(Reward) }));
        }
    }
}
