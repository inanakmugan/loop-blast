using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 32: the coin-pack card (D25, D66): the smallest demo pack covering the missing amount and the next one,
    // only the largest when it covers or none does (plan answer 5), and the MetaConfig.MaxCoins cap.
    public sealed class CoinPackCardPresenterTests
    {
        [TestCase(1, 1000, 5000)]
        [TestCase(400, 1000, 5000)]
        [TestCase(1000, 1000, 5000)]
        [TestCase(1001, 5000, 10000)]
        [TestCase(4999, 5000, 10000)]
        [TestCase(25000, 25000, 50000)]
        [TestCase(60000, 100000, 0)]
        [TestCase(100000, 100000, 0)]
        [TestCase(150000, 100000, 0)]
        public void Offers_PackChoiceForTheMissingAmount(int missing, int first, int second)
        {
            var t = new UiTestSession();
            var offers = new CoinPackCardPresenter(t.Session, missing).Offers();

            Assert.AreEqual(first, offers[0].Pack.Amount);
            if (second == 0)
            {
                Assert.AreEqual(1, offers.Count, "only the largest pack");
            }
            else
            {
                Assert.AreEqual(2, offers.Count);
                Assert.AreEqual(second, offers[1].Pack.Amount);
            }
        }

        [Test]
        public void Model_TitleMissingAndRibbons()
        {
            var t = new UiTestSession();
            var card = new CoinPackCardPresenter(t.Session, 1400);
            var offers = card.Offers();

            Assert.AreEqual("You need 1,400 more", card.MissingText);
            Assert.AreEqual("5,000", offers[0].AmountText);
            Assert.AreEqual(CoinOffer.PopularText, offers[0].RibbonText, "5,000 is Popular (plan answer 6)");
            Assert.AreEqual(string.Empty, offers[1].RibbonText);
        }

        [Test]
        public void Buy_CreditsThePackAndChangesNothingElse()
        {
            var t = new UiTestSession();
            var coins = t.Session.State.Wallet.Coins;
            var hearts = t.Session.HeartCount;

            Assert.AreEqual(5000, new CoinPackCardPresenter(t.Session, 1400).Buy(0));

            Assert.AreEqual(coins + 5000, t.Session.State.Wallet.Coins);
            Assert.AreEqual(hearts, t.Session.HeartCount);
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void Buy_OutOfRange_Nothing(int offer)
        {
            var t = new UiTestSession();
            var coins = t.Session.State.Wallet.Coins;

            Assert.AreEqual(0, new CoinPackCardPresenter(t.Session, 100).Buy(offer));
            Assert.AreEqual(coins, t.Session.State.Wallet.Coins);
        }

        // Closing the card is just not buying: nothing is credited (the view closes it).
        [Test]
        public void Closing_WithoutBuying_LeavesTheWallet()
        {
            var t = new UiTestSession();
            var coins = t.Session.State.Wallet.Coins;

            var card = new CoinPackCardPresenter(t.Session, 100);
            card.Offers();

            Assert.AreEqual(coins, t.Session.State.Wallet.Coins);
        }

        [Test]
        public void Offers_PackPastTheWalletCap_Disabled()
        {
            var t = new UiTestSession();
            t.Session.CreditCoins(t.Session.Config.MaxCoins - t.Session.State.Wallet.Coins - 3000);
            var offers = new CoinPackCardPresenter(t.Session, 1).Offers();

            Assert.IsTrue(offers[0].IsEnabled, "1,000 still fits");
            Assert.IsFalse(offers[1].IsEnabled, "5,000 would pass the cap");
            Assert.AreEqual(0, new CoinPackCardPresenter(t.Session, 1).Buy(1));
        }

        [Test]
        public void Choose_SinglePack_AlwaysThatOne()
        {
            var packs = new[] { new CoinPack(500, CoinPackRibbon.None) };

            CollectionAssert.AreEqual(new[] { 0 }, CoinPackCardPresenter.Choose(packs, 1));
            CollectionAssert.AreEqual(new[] { 0 }, CoinPackCardPresenter.Choose(packs, 9999));
        }

        [Test]
        public void Constructor_MissingBelowOne_ReadsAsOne()
        {
            Assert.AreEqual(1, new CoinPackCardPresenter(new UiTestSession().Session, 0).MissingCoins);
        }
    }
}
