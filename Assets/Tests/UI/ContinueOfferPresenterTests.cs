using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class ContinueOfferPresenterTests
    {
        private static ContinueOfferPresenter Offer(UiTestSession t, LossKind kind = LossKind.OutOfSpace) =>
            ContinueOfferPresenter.ForCampaign(t.Session, kind);

        // A started attempt of level 6, as when the continue offer shows in a level.
        private static UiTestSession InLevel()
        {
            var t = new UiTestSession();
            t.WinLevels(5);
            Assert.AreEqual(PlayOutcome.Started, new LevelLoopPresenter(t.Session).Play(6));
            return t;
        }

        [Test]
        public void Title_PerReason_OwnWording()
        {
            var t = InLevel();

            Assert.AreEqual(ContinueOfferPresenter.OutOfSpaceTitle, Offer(t, LossKind.OutOfSpace).Title);
            Assert.AreEqual(ContinueOfferPresenter.OutOfSpaceLine, Offer(t, LossKind.OutOfSpace).Line);
            Assert.AreEqual(ContinueOfferPresenter.LockedTitle, Offer(t, LossKind.Locked).Title);
            Assert.AreEqual(ContinueOfferPresenter.LockedLine, Offer(t, LossKind.Locked).Line);
        }

        // D25: the very first continue in the game is free.
        [Test]
        public void FirstContinueInGame_FreeAndAcceptedWithoutCoins()
        {
            var t = InLevel();
            var coins = t.Session.State.Wallet.Coins;
            var offer = Offer(t);

            Assert.AreEqual(0, offer.Price);
            Assert.AreEqual(ContinueOfferPresenter.FreeText, offer.PriceText);
            Assert.AreEqual(ContinueOutcome.Accepted, offer.TapContinue());
            Assert.AreEqual(coins, t.Session.State.Wallet.Coins);
        }

        // D25, D65: free, then 900, 1900, 2900, and 2900 again, unlimited per attempt.
        [Test]
        public void SeveralContinues_PriceSteps()
        {
            var t = InLevel();
            t.Session.CreditCoins(100000);
            var coins = t.Session.State.Wallet.Coins;
            var prices = new int[5];
            var labels = new string[5];
            for (var i = 0; i < prices.Length; i++)
            {
                var offer = Offer(t);
                prices[i] = offer.Price;
                labels[i] = offer.ContinueText;
                Assert.AreEqual(ContinueOutcome.Accepted, offer.TapContinue(), $"continue {i + 1}");
            }

            CollectionAssert.AreEqual(new[] { 0, 900, 1900, 2900, 2900 }, prices);
            CollectionAssert.AreEqual(new[] { "Continue Free", "Continue 900", "Continue 1,900", "Continue 2,900", "Continue 2,900" }, labels);
            Assert.AreEqual(coins - 900 - 1900 - 2900 - 2900, t.Session.State.Wallet.Coins);
        }

        [Test]
        public void NewAttempt_PricesStartAgainAtFirstPaidStep()
        {
            var t = InLevel();
            t.Session.CreditCoins(10000);
            Offer(t).TapContinue();
            Offer(t).TapContinue();
            Assert.AreEqual(1900, Offer(t).Price);

            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(6);

            Assert.AreEqual(900, Offer(t).Price, "a new attempt starts at 900; the free one is spent for good");
        }

        // D25: coins short opens the coin-pack card; after buying, Continue again succeeds.
        [Test]
        public void CoinsShort_NeedsCoinsThenCardThenAccepted()
        {
            var t = InLevel();
            Offer(t).TapContinue();
            var coins = t.Session.State.Wallet.Coins;
            Assert.That(coins, Is.LessThan(900), "the five wins leave too few coins for 900");
            var offer = Offer(t);

            Assert.AreEqual(ContinueOutcome.NeedsCoins, offer.TapContinue());
            Assert.AreEqual(900 - coins, offer.MissingCoins);
            Assert.AreEqual(coins, t.Session.State.Wallet.Coins, "nothing changed");

            var card = offer.CoinPackCard();
            Assert.AreEqual(900 - coins, card.MissingCoins);
            var bought = card.Buy(0);
            Assert.That(bought, Is.GreaterThan(0));

            Assert.AreEqual(0, offer.MissingCoins);
            Assert.AreEqual(ContinueOutcome.Accepted, offer.TapContinue());
            Assert.AreEqual(coins + bought - 900, t.Session.State.Wallet.Coins);
        }

        [Test]
        public void CoinsText_ShowsBalance()
        {
            var t = InLevel();
            t.Session.CreditCoins(1300);

            Assert.AreEqual("You have 2,000", Offer(t).CoinsText, "500 to start, 5 wins of 40, 1,300 bought");
        }

        [Test]
        public void ShowGame_HeldThenReleased_FlagFollows()
        {
            var offer = Offer(InLevel());

            offer.SetShowingGame(true);
            Assert.IsTrue(offer.IsShowingGame);
            offer.SetShowingGame(false);
            Assert.IsFalse(offer.IsShowingGame);
        }

        // Owner answer 4: a level list run's offer is free and never touches Meta.
        [Test]
        public void ForDevelopment_FreeAcceptedNoCard()
        {
            var offer = ContinueOfferPresenter.ForDevelopment(LossKind.Locked);

            Assert.IsTrue(offer.IsDevelopment);
            Assert.AreEqual(ContinueOfferPresenter.FreeText, offer.PriceText);
            Assert.AreEqual(ContinueOfferPresenter.DevNote, offer.CoinsText);
            Assert.AreEqual(ContinueOutcome.Accepted, offer.TapContinue());
            Assert.Throws<InvalidOperationException>(() => offer.CoinPackCard());
        }

        [Test]
        public void ForCampaign_NullSession_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ContinueOfferPresenter.ForCampaign(null, LossKind.OutOfSpace));
        }
    }
}
