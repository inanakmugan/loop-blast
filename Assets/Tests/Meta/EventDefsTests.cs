using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class EventDefsTests
    {
        private static readonly DateTime Start = MetaTime.Start;

        [Test]
        public void PixelPass_Default_KeepsKeysAndHasFreeAndPaidTracks()
        {
            var def = EventDefs.PixelPass("pass", Start, Start.AddDays(28));

            Assert.AreEqual(EventKind.PixelPass, def.Kind);
            Assert.AreEqual(EventDefs.DefaultKeysPerWin, def.Rule.PointsPerWin);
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
            Assert.AreEqual(LossRule.FallBackToCheckpoint, def.Rule.LossRule);
            CollectionAssert.AreEqual(new[] { 3, 6, 10 }, def.Rule.Checkpoints);
            Assert.AreEqual(3, def.Tiers.Count);
            for (var i = 0; i < def.Tiers.Count; i++)
            {
                Assert.AreEqual(def.Rule.Checkpoints[i], def.Tiers[i].Threshold);
                Assert.IsEmpty(def.Tiers[i].Paid);
            }
        }

        [Test]
        public void WinStreak_CustomCheckpoints_Used()
        {
            var def = EventDefs.WinStreak("streak", Start, Start.AddDays(7), new[] { 5 });

            CollectionAssert.AreEqual(new[] { 5 }, def.Rule.Checkpoints);
            Assert.AreEqual(5, def.Tiers[0].Threshold);
        }
    }
}
