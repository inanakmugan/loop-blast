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
            Assert.AreEqual(string.Empty, model.Note);
        }

        [Test]
        public void Model_BelowMaxEnoughCoins_BothEnabledAtConfigPrice()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);
            t.Session.CreditCoins(1000);

            var model = Presenter(t).Model();

            Assert.IsTrue(model.IsAdEnabled);
            Assert.IsTrue(model.IsRefillEnabled);
            Assert.AreEqual(900, model.RefillPrice);
            Assert.AreEqual("Refill 900", model.RefillText);
            Assert.AreEqual(string.Empty, model.Note);
        }

        [Test]
        public void Model_CoinsShort_RefillDisabledWithNote()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);

            var model = Presenter(t).Model();

            Assert.IsTrue(model.IsAdEnabled);
            Assert.IsFalse(model.IsRefillEnabled, "500 coins are short of 900");
            Assert.AreEqual(HeartRefillPresenter.NotEnoughCoinsNote, model.Note);
        }

        [Test]
        public void TapRefill_CoinsShort_None()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);

            Assert.AreEqual(RefillOutcome.None, Presenter(t).TapRefill());
            Assert.AreEqual(4, t.Session.HeartCount);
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
