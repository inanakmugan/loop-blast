using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 32: the Booster purchase dialog (x3 for 1,900, MetaConfig) with enough and too few coins, and the
    // coin-pack card's return path with the second tap (D25, D66).
    public sealed class BoosterPurchasePresenterTests
    {
        private static UiTestSession AtLevel(int currentLevel)
        {
            var t = new UiTestSession();
            t.WinLevels(currentLevel - 1);
            return t;
        }

        [Test]
        public void Model_ShowsNamePackPriceAndBalance()
        {
            var t = AtLevel(6);
            var presenter = new BoosterPurchasePresenter(t.Session, BoosterId.Hand);

            Assert.AreEqual("Hand", presenter.Name);
            Assert.IsNotEmpty(presenter.Description);
            Assert.AreEqual("x3", presenter.PackText);
            Assert.AreEqual(1900, presenter.Price);
            Assert.AreEqual("1,900", presenter.PriceText);
            Assert.AreEqual(t.Session.State.Wallet.Coins, presenter.Coins);
            Assert.AreEqual(CoinOffer.BalanceText(presenter.Coins), presenter.CoinsText);
        }

        [Test]
        public void TapBuy_EnoughCoins_BoughtThreeForTheConfigPrice()
        {
            var t = AtLevel(6);
            t.Session.CreditCoins(5000);
            var before = t.Session.State.Wallet.Coins;
            var presenter = new BoosterPurchasePresenter(t.Session, BoosterId.Hand);

            Assert.AreEqual(PurchaseOutcome.Bought, presenter.TapBuy());

            Assert.AreEqual(3, t.Session.State.Boosters.Count(BoosterId.Hand));
            Assert.AreEqual(before - 1900, t.Session.State.Wallet.Coins);
        }

        [Test]
        public void TapBuy_TooFewCoins_NeedsCoinsWithTheExactMissingAmountAndNothingChanged()
        {
            var t = AtLevel(6);
            var coins = t.Session.State.Wallet.Coins;
            var presenter = new BoosterPurchasePresenter(t.Session, BoosterId.Hand);

            Assert.AreEqual(PurchaseOutcome.NeedsCoins, presenter.TapBuy());

            Assert.AreEqual(1900 - coins, presenter.MissingCoins);
            Assert.AreEqual(0, t.Session.State.Boosters.Count(BoosterId.Hand));
            Assert.AreEqual(coins, t.Session.State.Wallet.Coins);
        }

        // D25: buying coins on the card returns to the dialog; the original purchase needs a second tap.
        [Test]
        public void TapBuy_ThroughTheCard_SecondTapBuys()
        {
            var t = AtLevel(6);
            var presenter = new BoosterPurchasePresenter(t.Session, BoosterId.Hand);
            Assert.AreEqual(PurchaseOutcome.NeedsCoins, presenter.TapBuy());

            var card = presenter.CoinPackCard();
            Assert.Greater(card.Buy(0), 0);
            Assert.AreEqual(0, t.Session.State.Boosters.Count(BoosterId.Hand), "the card buys coins only");
            Assert.AreEqual(0, presenter.MissingCoins);

            Assert.AreEqual(PurchaseOutcome.Bought, presenter.TapBuy());
            Assert.AreEqual(3, t.Session.State.Boosters.Count(BoosterId.Hand));
        }

        [Test]
        public void TapBuy_Locked_None()
        {
            var t = AtLevel(1);
            t.Session.CreditCoins(5000);

            Assert.AreEqual(PurchaseOutcome.None, new BoosterPurchasePresenter(t.Session, BoosterId.SuperShooter).TapBuy());
            Assert.AreEqual(0, t.Session.State.Boosters.Count(BoosterId.SuperShooter));
        }

        [TestCase(BoosterId.AddTray, "Add Tray")]
        [TestCase(BoosterId.Hand, "Hand")]
        [TestCase(BoosterId.Shuffle, "Shuffle")]
        [TestCase(BoosterId.SuperShooter, "Super Shooter")]
        public void NameOf_EveryBoosterHasANameAndALine(BoosterId id, string name)
        {
            Assert.AreEqual(name, BoosterPurchasePresenter.NameOf(id));
            Assert.IsNotEmpty(BoosterPurchasePresenter.DescriptionOf(id));
        }
    }
}
