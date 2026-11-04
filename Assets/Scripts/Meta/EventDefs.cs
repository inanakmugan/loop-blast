using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// Builders for the two D24 events with the owner's default reward tables;
    /// pass other tiers to replace them.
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
        /// reached. By default checkpoints at 3, 6 and 10 wins with the owner's
        /// chests (3: 100 coins; 6: one of each booster; 10: 500 coins and 60
        /// minutes of unlimited hearts). Custom checkpoints need their own tiers;
        /// throws when they are missing.
        /// </summary>
        public static EventDef WinStreak(string id, DateTime startUtc, DateTime endUtc,
            IReadOnlyList<int> checkpoints = null, IReadOnlyList<RewardTier> tiers = null)
        {
            if (checkpoints != null && tiers == null)
            {
                throw new ArgumentException($"Win Streak {id}: custom checkpoints need their own reward tiers.", nameof(tiers));
            }

            var points = checkpoints ?? DefaultStreakCheckpoints;
            return new EventDef(id, EventKind.WinStreak, startUtc, endUtc,
                new ProgressRule(1, LossRule.FallBackToCheckpoint, points), tiers ?? DefaultStreakTiers());
        }

        private static readonly IReadOnlyList<int> DefaultStreakCheckpoints = Array.AsReadOnly(new[] { 3, 6, 10 });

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

        private static IReadOnlyList<RewardTier> DefaultStreakTiers() => new[]
        {
            new RewardTier(DefaultStreakCheckpoints[0], new[] { Reward.CoinReward(100) }),
            new RewardTier(DefaultStreakCheckpoints[1], MetaConfig.WithEachBooster(null, 1)),
            new RewardTier(DefaultStreakCheckpoints[2], new[] { Reward.CoinReward(500), Reward.UnlimitedHearts(60) })
        };
    }
}
