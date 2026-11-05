using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class WalletTests
    {
        [Test]
        public void Starting_DefaultConfig_Has500Coins()
        {
            // MECHANICS 10: starting coins 500.
            Assert.AreEqual(500, Wallet.Starting(MetaConfig.Default).Coins);
        }

        [Test]
        public void Credit_PositiveAmount_AddsCoins()
        {
            var wallet = new Wallet(100).Credit(40);

            Assert.AreEqual(140, wallet.Coins);
        }

        [Test]
        public void Credit_NegativeAmount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(100).Credit(-1));
        }

        [Test]
        public void TrySpend_Affordable_DeductsAndReturnsTrue()
        {
            var ok = new Wallet(900).TrySpend(900, out var after);

            Assert.IsTrue(ok);
            Assert.AreEqual(0, after.Coins);
        }

        [Test]
        public void TrySpend_Short_ReturnsFalseAndKeepsBalance()
        {
            var wallet = new Wallet(899);

            var ok = wallet.TrySpend(900, out var after);

            Assert.IsFalse(ok);
            Assert.AreSame(wallet, after);
            Assert.AreEqual(899, wallet.Coins);
        }

        [Test]
        public void Constructor_NegativeCoins_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(-5));
        }
    }
}
