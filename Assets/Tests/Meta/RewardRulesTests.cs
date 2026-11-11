using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class RewardRulesTests
    {
        private static readonly MetaConfig Config = MetaConfig.Default;

        [Test]
        public void WinCoins_NoAd_Is40()
        {
            // MECHANICS 10: 40 coins per win.
            Assert.AreEqual(40, RewardRules.WinCoins(Config, false));
        }

        [Test]
        public void WinCoins_AdDoubled_Is80()
        {
            Assert.AreEqual(80, RewardRules.WinCoins(Config, true));
        }

        // D67: x2 credits the win coins once more (the first 40 came at the Won event).
        [Test]
        public void AdBonusCoins_Default_IsTheWinCoinsOnceMore()
        {
            Assert.AreEqual(40, RewardRules.AdBonusCoins(Config));
        }

        [Test]
        public void AdBonusCoins_TripleMultiplier_TwiceTheWinCoins()
        {
            Assert.AreEqual(100, RewardRules.AdBonusCoins(new MetaConfig(winCoins: 50, adRewardMultiplier: 3)));
        }

        [Test]
        public void WinGrants_Default_OneCoinGrantFromLevelWin()
        {
            var grants = RewardRules.WinGrants(Config, false);

            CollectionAssert.AreEqual(new[] { new RewardGrant(RewardSource.LevelWin, Reward.CoinReward(40)) }, grants);
        }

        [Test]
        public void ContinuePrice_FirstEver_IsFree()
        {
            // D25: first continue in the game is free once.
            Assert.AreEqual(0, RewardRules.ContinuePrice(Config, ContinueTracker.New()));
        }

        [Test]
        public void ContinuePrice_AfterFreeUsed_StepsThen900Then1900()
        {
            // MECHANICS 7 / D25: 900 for the first continue of an attempt, 1900 for the second.
            var tracker = new ContinueTracker(true, 0);
            Assert.AreEqual(900, RewardRules.ContinuePrice(Config, tracker));
            Assert.AreEqual(1900, RewardRules.ContinuePrice(Config, new ContinueTracker(true, 1)));
        }

        [Test]
        public void ContinuePrice_ThirdStep_Is2900()
        {
            // Owner decision: 900, 1900, 2900, then 2900 repeating.
            Assert.AreEqual(2900, RewardRules.ContinuePrice(Config, new ContinueTracker(true, 2)));
        }

        [Test]
        public void ContinuePrice_PastLastStep_Repeats2900()
        {
            Assert.AreEqual(2900, RewardRules.ContinuePrice(Config, new ContinueTracker(true, 3)));
            Assert.AreEqual(2900, RewardRules.ContinuePrice(Config, new ContinueTracker(true, 9)));
        }

        [Test]
        public void ContinuePrice_NewAttempt_StartsAt900Again()
        {
            var tracker = new ContinueTracker(true, 2).NewAttempt();

            Assert.AreEqual(900, RewardRules.ContinuePrice(Config, tracker));
        }

        [Test]
        public void TryBuyContinue_FreeOne_ChargesNothingAndMarksUsed()
        {
            var ok = RewardRules.TryBuyContinue(Config, ContinueTracker.New(), new Wallet(0), out var tracker, out var wallet);

            Assert.IsTrue(ok);
            Assert.IsTrue(tracker.IsFreeContinueUsed);
            Assert.AreEqual(0, tracker.PaidThisAttempt);
            Assert.AreEqual(0, wallet.Coins);
            Assert.AreEqual(900, RewardRules.ContinuePrice(Config, tracker));
        }

        [Test]
        public void TryBuyContinue_Paid_ChargesAndAdvancesStep()
        {
            var ok = RewardRules.TryBuyContinue(Config, new ContinueTracker(true, 0), new Wallet(3000), out var tracker, out var wallet);

            Assert.IsTrue(ok);
            Assert.AreEqual(2100, wallet.Coins);
            Assert.AreEqual(1, tracker.PaidThisAttempt);
        }

        [Test]
        public void TryBuyContinue_Short_FailsUnchanged()
        {
            var before = new ContinueTracker(true, 0);

            var ok = RewardRules.TryBuyContinue(Config, before, new Wallet(899), out var tracker, out var wallet);

            Assert.IsFalse(ok);
            Assert.AreSame(before, tracker);
            Assert.AreEqual(899, wallet.Coins);
        }

        [Test]
        public void ContinuePrice_FreeDisabled_StartsAtFirstPrice()
        {
            var config = new MetaConfig(isFirstContinueFree: false, continuePrices: new[] { 100, 200, 300 });

            Assert.AreEqual(100, RewardRules.ContinuePrice(config, ContinueTracker.New()));
            Assert.AreEqual(300, RewardRules.ContinuePrice(config, new ContinueTracker(false, 2)));
        }
    }
}
