using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class HeartsTests
    {
        private static readonly MetaConfig Config = MetaConfig.Default;
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

        [Test]
        public void Full_DefaultConfig_HasFiveHearts()
        {
            // MECHANICS 10: hearts 5 max.
            Assert.AreEqual(5, Hearts.Full(Config, MetaTime.Start).Count);
        }

        [Test]
        public void Lose_FromFull_TakesOneAndStartsTimer()
        {
            var hearts = Hearts.Full(Config, MetaTime.Start).Lose(Config, MetaTime.Start);

            Assert.AreEqual(4, hearts.Count);
            Assert.AreEqual(MetaTime.Start + Interval, hearts.NextHeartAtUtc(Config, MetaTime.Start));
        }

        [Test]
        public void Settle_OneIntervalLater_RegensOneHeart()
        {
            // MECHANICS 10: one heart every 30 minutes.
            var hearts = new Hearts(2, MetaTime.Start, DateTime.MinValue);

            Assert.AreEqual(2, hearts.CountAt(Config, MetaTime.Start + Interval - TimeSpan.FromSeconds(1)));
            Assert.AreEqual(3, hearts.CountAt(Config, MetaTime.Start + Interval));
        }

        [Test]
        public void Settle_ManyIntervals_CapsAtMax()
        {
            var hearts = new Hearts(0, MetaTime.Start, DateTime.MinValue);

            var settled = hearts.Settle(Config, MetaTime.Start + TimeSpan.FromDays(3));

            Assert.AreEqual(5, settled.Count);
            Assert.IsNull(settled.NextHeartAtUtc(Config, MetaTime.Start + TimeSpan.FromDays(3)));
        }

        [Test]
        public void Settle_PartialIntervals_KeepsRemainderOnAnchor()
        {
            var hearts = new Hearts(1, MetaTime.Start, DateTime.MinValue);
            var now = MetaTime.Start + TimeSpan.FromMinutes(75);

            var settled = hearts.Settle(Config, now);

            Assert.AreEqual(3, settled.Count);
            Assert.AreEqual(MetaTime.Start + TimeSpan.FromMinutes(90), settled.NextHeartAtUtc(Config, now));
        }

        [Test]
        public void Settle_StepwiseAndAtOnce_GiveSameCount()
        {
            var start = new Hearts(0, MetaTime.Start, DateTime.MinValue);
            var stepwise = start;
            for (var minute = 7; minute <= 140; minute += 7)
            {
                stepwise = stepwise.Settle(Config, MetaTime.Start + TimeSpan.FromMinutes(minute));
            }

            var atOnce = start.Settle(Config, MetaTime.Start + TimeSpan.FromMinutes(140));

            Assert.AreEqual(atOnce.Count, stepwise.Count);
            Assert.AreEqual(atOnce.RegenAnchorUtc, stepwise.RegenAnchorUtc);
        }

        [Test]
        public void Settle_ClockMovedBack_GrantsNothingAndRestartsInterval()
        {
            var hearts = new Hearts(2, MetaTime.Start, DateTime.MinValue);
            var earlier = MetaTime.Start - TimeSpan.FromHours(5);

            var settled = hearts.Settle(Config, earlier);

            Assert.AreEqual(2, settled.Count);
            Assert.AreEqual(earlier, settled.RegenAnchorUtc);
        }

        [Test]
        public void Lose_WhileUnlimited_KeepsHearts()
        {
            var hearts = new Hearts(3, MetaTime.Start, DateTime.MinValue).GrantUnlimited(MetaTime.Start, TimeSpan.FromMinutes(15));

            var after = hearts.Lose(Config, MetaTime.Start + TimeSpan.FromMinutes(10));

            Assert.AreEqual(3, after.Count);
        }

        [Test]
        public void Lose_AfterUnlimitedExpires_TakesHeart()
        {
            var hearts = new Hearts(3, MetaTime.Start, DateTime.MinValue).GrantUnlimited(MetaTime.Start, TimeSpan.FromMinutes(15));
            var now = MetaTime.Start + TimeSpan.FromMinutes(15);

            Assert.IsFalse(hearts.IsUnlimited(now));
            Assert.AreEqual(2, hearts.Lose(Config, now).Count);
        }

        [Test]
        public void GrantUnlimited_WhileRunning_ExtendsFromCurrentEnd()
        {
            var hearts = Hearts.Full(Config, MetaTime.Start)
                .GrantUnlimited(MetaTime.Start, TimeSpan.FromMinutes(30))
                .GrantUnlimited(MetaTime.Start + TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(60));

            Assert.AreEqual(MetaTime.Start + TimeSpan.FromMinutes(90), hearts.UnlimitedUntilUtc);
        }

        [Test]
        public void CanPlay_ZeroHearts_FalseUntilRegenOrUnlimited()
        {
            var hearts = new Hearts(0, MetaTime.Start, DateTime.MinValue);

            Assert.IsFalse(hearts.CanPlay(Config, MetaTime.Start));
            Assert.IsTrue(hearts.CanPlay(Config, MetaTime.Start + Interval));
            Assert.IsTrue(hearts.GrantUnlimited(MetaTime.Start, Interval).CanPlay(Config, MetaTime.Start));
        }

        [Test]
        public void Lose_AtZero_StaysZero()
        {
            var hearts = new Hearts(0, MetaTime.Start, DateTime.MinValue);

            Assert.AreEqual(0, hearts.Lose(Config, MetaTime.Start).Count);
        }

        [Test]
        public void TryRefill_EnoughCoins_FillsAndCharges900()
        {
            // MECHANICS 10: full refill for 900 coins.
            var hearts = new Hearts(1, MetaTime.Start, DateTime.MinValue);

            var ok = hearts.TryRefill(Config, MetaTime.Start, new Wallet(1000), out var full, out var wallet);

            Assert.IsTrue(ok);
            Assert.AreEqual(5, full.Count);
            Assert.AreEqual(100, wallet.Coins);
        }

        [Test]
        public void TryRefill_AlreadyFull_FailsWithoutCharge()
        {
            var hearts = Hearts.Full(Config, MetaTime.Start);
            var wallet = new Wallet(1000);

            var ok = hearts.TryRefill(Config, MetaTime.Start, wallet, out _, out var after);

            Assert.IsFalse(ok);
            Assert.AreEqual(1000, after.Coins);
        }

        [Test]
        public void TryRefill_ShortOfCoins_Fails()
        {
            var hearts = new Hearts(1, MetaTime.Start, DateTime.MinValue);

            var ok = hearts.TryRefill(Config, MetaTime.Start, new Wallet(899), out var after, out var wallet);

            Assert.IsFalse(ok);
            Assert.AreEqual(1, after.Count);
            Assert.AreEqual(899, wallet.Coins);
        }

        [Test]
        public void AddOne_BelowMax_AddsHeartAndKeepsTimer()
        {
            var hearts = new Hearts(3, MetaTime.Start, DateTime.MinValue);
            var now = MetaTime.Start + TimeSpan.FromMinutes(10);

            var after = hearts.AddOne(Config, now);

            Assert.AreEqual(4, after.Count);
            Assert.AreEqual(MetaTime.Start + Interval, after.NextHeartAtUtc(Config, now));
        }

        [Test]
        public void AddOne_AtMax_StaysAtMax()
        {
            Assert.AreEqual(5, Hearts.Full(Config, MetaTime.Start).AddOne(Config, MetaTime.Start).Count);
        }

        [Test]
        public void Settle_CustomInterval_UsesConfig()
        {
            var config = new MetaConfig(maxHearts: 3, heartRegenInterval: TimeSpan.FromMinutes(5));
            var hearts = new Hearts(0, MetaTime.Start, DateTime.MinValue);

            Assert.AreEqual(2, hearts.CountAt(config, MetaTime.Start + TimeSpan.FromMinutes(10)));
            Assert.AreEqual(3, hearts.CountAt(config, MetaTime.Start + TimeSpan.FromMinutes(100)));
        }
    }
}
