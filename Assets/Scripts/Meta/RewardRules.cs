using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// Economy formulas in one place (MECHANICS 10, D25): win reward, ad doubling
    /// and continue pricing. Pure functions over <see cref="MetaConfig"/>.
    /// </summary>
    public static class RewardRules
    {
        /// <summary>Coins for a win; times <see cref="MetaConfig.AdRewardMultiplier"/> when the ad was watched.</summary>
        public static int WinCoins(MetaConfig config, bool isAdDoubled) =>
            isAdDoubled ? config.WinCoins * config.AdRewardMultiplier : config.WinCoins;

        /// <summary>
        /// Coins the win screen's x2 adds after the representative ad (D67): the
        /// doubled win reward less the reward already credited at the Won event, so
        /// the win's coins come once more with the default multiplier of 2.
        /// </summary>
        public static int AdBonusCoins(MetaConfig config) => WinCoins(config, true) - WinCoins(config, false);

        /// <summary>The win reward as grants for the reward queue (empty when it is 0 coins).</summary>
        public static IReadOnlyList<RewardGrant> WinGrants(MetaConfig config, bool isAdDoubled)
        {
            var coins = WinCoins(config, isAdDoubled);
            return coins == 0
                ? new RewardGrant[0]
                : new[] { new RewardGrant(RewardSource.LevelWin, Reward.CoinReward(coins)) };
        }

        /// <summary>
        /// Price of the next continue: 0 while the game's first continue is unused
        /// (and the config makes it free), otherwise the paid step of this attempt.
        /// Steps past the end of the list repeat the last price (2900 by default).
        /// </summary>
        public static int ContinuePrice(MetaConfig config, ContinueTracker tracker)
        {
            if (config.IsFirstContinueFree && !tracker.IsFreeContinueUsed)
            {
                return 0;
            }

            var prices = config.ContinuePrices;
            var index = tracker.PaidThisAttempt < prices.Count ? tracker.PaidThisAttempt : prices.Count - 1;
            return prices[index];
        }

        /// <summary>
        /// Buys the next continue. The free one does not count as a paid step, so
        /// the next continue of that attempt still costs the first price. Fails,
        /// changing nothing, when the wallet is short (D25 opens the coin-pack card).
        /// </summary>
        public static bool TryBuyContinue(MetaConfig config, ContinueTracker tracker, Wallet wallet,
            out ContinueTracker trackerAfter, out Wallet walletAfter)
        {
            if (config.IsFirstContinueFree && !tracker.IsFreeContinueUsed)
            {
                trackerAfter = tracker.AfterFree();
                walletAfter = wallet;
                return true;
            }

            if (!wallet.TrySpend(ContinuePrice(config, tracker), out walletAfter))
            {
                trackerAfter = tracker;
                return false;
            }

            trackerAfter = tracker.AfterPaid();
            return true;
        }
    }
}
