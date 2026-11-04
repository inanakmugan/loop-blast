using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// Builders for the two D24 events with default reward tables. The tables are
    /// first guesses (ASSUMED: the reference's exact tiers are not recorded) and
    /// can be replaced by passing other tiers.
    /// </summary>
    public static class EventDefs
    {
        /// <summary>Default Pixel Pass keys per win.</summary>
        public const int DefaultKeysPerWin = 1;

        /// <summary>
        /// A Pixel Pass: keys per win, points kept on a loss, ten tiers every two
        /// keys unless <paramref name="tiers"/> is given.
        /// </summary>
        public static EventDef PixelPass(string id, DateTime startUtc, DateTime endUtc,
            int keysPerWin = DefaultKeysPerWin, IReadOnlyList<RewardTier> tiers = null) =>
            new EventDef(id, EventKind.PixelPass, startUtc, endUtc,
                new ProgressRule(keysPerWin, LossRule.Keep), tiers ?? DefaultPassTiers());

        /// <summary>
        /// A Win Streak: one point per win, a loss falls back to the last checkpoint
        /// reached; by default checkpoints at 3, 6 and 10 wins, each with a chest.
        /// </summary>
        public static EventDef WinStreak(string id, DateTime startUtc, DateTime endUtc,
            IReadOnlyList<int> checkpoints = null, IReadOnlyList<RewardTier> tiers = null)
        {
            var points = checkpoints ?? new[] { 3, 6, 10 };
            return new EventDef(id, EventKind.WinStreak, startUtc, endUtc,
                new ProgressRule(1, LossRule.FallBackToCheckpoint, points), tiers ?? DefaultStreakTiers(points));
        }

        private static IReadOnlyList<RewardTier> DefaultPassTiers()
        {
            var tiers = new RewardTier[10];
            for (var i = 0; i < tiers.Length; i++)
            {
                var booster = (BoosterId)(i % BoosterIds.Count);
                var free = i % 2 == 0
                    ? new[] { Reward.CoinReward(50 + 25 * i) }
                    : new[] { Reward.BoosterReward(booster, 1) };
                var paid = i == tiers.Length - 1
                    ? new[] { Reward.CoinReward(1000), Reward.UnlimitedHearts(60) }
                    : new[] { Reward.CoinReward(100 + 50 * i), Reward.BoosterReward(booster, 1) };
                tiers[i] = new RewardTier(2 * (i + 1), free, paid);
            }

            return tiers;
        }

        private static IReadOnlyList<RewardTier> DefaultStreakTiers(IReadOnlyList<int> checkpoints)
        {
            var tiers = new RewardTier[checkpoints.Count];
            for (var i = 0; i < tiers.Length; i++)
            {
                tiers[i] = new RewardTier(checkpoints[i], new[]
                {
                    Reward.CoinReward(100 * (i + 1)),
                    Reward.BoosterReward((BoosterId)(i % BoosterIds.Count), 1)
                });
            }

            return tiers;
        }
    }
}
