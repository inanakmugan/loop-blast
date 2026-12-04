using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 32: the demo shop (D66): six packs, "Popular" on 5,000 and "Best" on 100,000, the demo note,
    // a tap credits at once, and the MetaConfig.MaxCoins cap keeps the unlimited shop from overflowing the wallet.
    public sealed class ShopPresenterTests
    {
        [Test]
        public void Offers_SixPacksWithTheirRibbons()
        {
            var offers = new ShopPresenter(new UiTestSession().Session).Offers();

            var amounts = new[] { 1000, 5000, 10000, 25000, 50000, 100000 };
            Assert.AreEqual(amounts.Length, offers.Count);
            for (var i = 0; i < amounts.Length; i++)
            {
                Assert.AreEqual(amounts[i], offers[i].Pack.Amount);
                Assert.AreEqual(i, offers[i].Index);
                Assert.IsTrue(offers[i].IsEnabled);
            }

            Assert.AreEqual(CoinPackRibbon.Popular, offers[1].Pack.Ribbon);
            Assert.AreEqual(CoinPackRibbon.Best, offers[5].Pack.Ribbon);
            Assert.AreEqual(CoinOffer.BestText, offers[5].RibbonText);
            Assert.AreEqual("100,000", offers[5].AmountText);
            Assert.AreEqual(CoinPackCardPresenter.DemoLabel, ShopPresenter.DemoLabel, "the card shares the shop's note");
        }

        // Module 42 (D76): made-up store prices, so the note says they are for demo only and nothing is charged.
        [Test]
        public void DemoLabel_SaysPricesAreDemoAndPurchasesFree()
        {
            Assert.AreEqual("Prices are for demo only. Purchases are free.", ShopPresenter.DemoLabel);
        }

        [Test]
        public void Buy_CreditsAtOnceAndSaves()
        {
            var t = new UiTestSession();
            var shop = new ShopPresenter(t.Session);
            var coins = shop.Coins;

            Assert.AreEqual(10000, shop.Buy(2));

            Assert.AreEqual(coins + 10000, t.Session.State.Wallet.Coins);
            Assert.AreEqual(coins + 10000, t.NewSession().State.Wallet.Coins, "saved with the commit");
        }

        [Test]
        public void Buy_Unlimited_EveryTapCredits()
        {
            var t = new UiTestSession();
            var shop = new ShopPresenter(t.Session);
            var coins = shop.Coins;

            shop.Buy(0);
            shop.Buy(0);
            shop.Buy(0);

            Assert.AreEqual(coins + 3000, shop.Coins);
        }

        [TestCase(-1)]
        [TestCase(6)]
        public void Buy_OutOfRange_Nothing(int index)
        {
            var t = new UiTestSession();
            var shop = new ShopPresenter(t.Session);
            var coins = shop.Coins;

            Assert.AreEqual(0, shop.Buy(index));
            Assert.AreEqual(coins, shop.Coins);
        }

        [Test]
        public void Buy_AtTheWalletCap_DisabledAndNeverOverflows()
        {
            var t = new UiTestSession();
            var shop = new ShopPresenter(t.Session);
            var cap = t.Session.Config.MaxCoins;
            for (var i = 0; i < cap / 100000 + 2; i++)
            {
                shop.Buy(5);
            }

            Assert.LessOrEqual(shop.Coins, cap);
            Assert.IsFalse(shop.Offers()[5].IsEnabled);
            Assert.AreEqual(0, shop.Buy(5));
        }
    }
}
