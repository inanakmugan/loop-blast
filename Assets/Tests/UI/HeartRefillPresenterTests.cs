using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class HeartRefillPresenterTests
    {
        private const float AdWait = 1.5f;

        private static HeartRefillPresenter Presenter(UiTestSession t, int playLevel = 0) =>
            new HeartRefillPresenter(t.Session, t.Clock, AdWait, playLevel);

        [Test]
        public void Model_FullHearts_MaxAndBothDisabled()
        {
            var model = Presenter(new UiTestSession()).Model();

            Assert.AreEqual(TopBarPresenter.MaxText, model.Hearts.TimerText);
            Assert.IsFalse(model.IsAdEnabled);
            Assert.IsFalse(model.IsRefillEnabled);
        }

        [Test]
        public void Model_BelowMaxEnoughCoins_BothEnabledAtConfigPriceWithBalance()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);
            t.Session.CreditCoins(1000);

            var model = Presenter(t).Model();

            Assert.IsTrue(model.IsAdEnabled);
            Assert.IsTrue(model.IsRefillEnabled);
            Assert.AreEqual(900, model.RefillPrice);
            Assert.AreEqual("Refill 900", model.RefillText);
            Assert.AreEqual(1500, model.Coins);
            Assert.AreEqual("You have 1,500", model.CoinsText, "dialogs that spend coins show the balance (D66)");
        }

        // Module 32: Refill stays enabled with too few coins; the tap opens the coin-pack card instead.
        [Test]
        public void Model_CoinsShort_RefillStillEnabled()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);

            var model = Presenter(t).Model();

            Assert.IsTrue(model.IsAdEnabled);
            Assert.IsTrue(model.IsRefillEnabled, "500 coins are short of 900, but the button opens the card");
        }

        [Test]
        public void TapRefill_CoinsShort_NeedsCoinsChangesNothing()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);
            var presenter = Presenter(t);

            Assert.AreEqual(RefillOutcome.NeedsCoins, presenter.TapRefill());
            Assert.AreEqual(400, presenter.MissingCoins);
            Assert.AreEqual(4, t.Session.HeartCount);
            Assert.AreEqual(500, t.Session.State.Wallet.Coins);
        }

        // D25: the card buys coins, the dialog stays, and a second tap on Refill completes the refill.
        [Test]
        public void TapRefill_CoinsShort_CardThenSecondTapRefills()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);
            var presenter = Presenter(t);
            Assert.AreEqual(RefillOutcome.NeedsCoins, presenter.TapRefill());

            var card = presenter.CoinPackCard();
            Assert.AreEqual(400, card.MissingCoins);
            Assert.AreEqual(1000, card.Buy(0), "the smallest pack covers 400");
            Assert.AreEqual(4, t.Session.HeartCount, "buying coins does not refill by itself");

            Assert.AreEqual(RefillOutcome.HeartsAdded, presenter.TapRefill());
            Assert.AreEqual(5, t.Session.HeartCount);
            Assert.AreEqual(600, t.Session.State.Wallet.Coins);
        }

        [Test]
        public void TapRefill_FullHearts_None()
        {
            Assert.AreEqual(RefillOutcome.None, Presenter(new UiTestSession()).TapRefill());
        }

        [Test]
        public void TapRefill_FromTopBar_FullAndStaysOpen()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 2);
            t.Session.CreditCoins(1000);

            Assert.AreEqual(RefillOutcome.HeartsAdded, Presenter(t).TapRefill());
            Assert.AreEqual(5, t.Session.HeartCount);
            Assert.AreEqual(600, t.Session.State.Wallet.Coins);
        }

        [Test]
        public void TapRefill_FromPlay_StartLevel()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 5);
            t.Session.CreditCoins(1000);

            Assert.AreEqual(RefillOutcome.StartLevel, Presenter(t, 1).TapRefill());
        }

        [Test]
        public void TapAd_WaitsThenAddsExactlyOneHeart()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 2);
            var presenter = Presenter(t);

            Assert.IsTrue(presenter.TapAd());
            Assert.IsTrue(presenter.Model().IsAdBusy);
            Assert.IsFalse(presenter.Model().IsAdEnabled, "no second ad while one plays");
            Assert.IsFalse(presenter.TapAd());
            Assert.AreEqual(RefillOutcome.None, presenter.Advance(AdWait - 0.1f));
            Assert.AreEqual(3, t.Session.HeartCount);

            Assert.AreEqual(RefillOutcome.HeartsAdded, presenter.Advance(0.2f));
            Assert.AreEqual(RefillOutcome.None, presenter.Advance(AdWait));

            Assert.AreEqual(4, t.Session.HeartCount);
            Assert.IsFalse(presenter.IsAdBusy);
        }

        [Test]
        public void TapAd_FromPlay_StartLevelAfterWait()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 5);
            var presenter = Presenter(t, 1);

            presenter.TapAd();

            Assert.AreEqual(RefillOutcome.StartLevel, presenter.Advance(AdWait));
            Assert.AreEqual(1, t.Session.HeartCount);
        }

        [Test]
        public void TapAd_FullHearts_Refused()
        {
            Assert.IsFalse(Presenter(new UiTestSession()).TapAd());
        }

        [Test]
        public void Model_WhileAdPlays_RefillDisabled()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);
            t.Session.CreditCoins(1000);
            var presenter = Presenter(t);

            presenter.TapAd();

            Assert.IsFalse(presenter.Model().IsRefillEnabled);
        }

        [Test]
        public void Constructor_NegativeAdWait_Throws()
        {
            var t = new UiTestSession();

            Assert.Throws<System.ArgumentOutOfRangeException>(() => new HeartRefillPresenter(t.Session, t.Clock, -1f, 0));
        }
    }
}
