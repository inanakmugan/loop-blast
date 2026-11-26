using System;
using System.Collections.Generic;
using LoopBlast.Meta;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 37 fixtures: event settings shaped like the shipped events.json (Win Streak checkpoints 3, 6 and 10;
    /// Pixel Pass seasons of 14 days, stars 1 / 2 / 3 by tier, tiers every 2 stars) with small, distinct rewards.
    /// </summary>
    public static class EventFixtures
    {
        /// <summary>The Win Streak id of the fixtures.</summary>
        public const string StreakId = "win-streak";

        /// <summary>The season id prefix of the fixtures.</summary>
        public const string Prefix = "pixel-pass-";

        /// <summary>Season 1 starts on <see cref="MetaTime.Start"/>.</summary>
        public static DateTime SeasonStart => MetaTime.Start;

        /// <summary>The chest coins of checkpoint <c>i</c> (3, 6, 10 wins).</summary>
        public static readonly IReadOnlyList<int> ChestCoins = Array.AsReadOnly(new[] { 100, 200, 500 });

        /// <summary>The free coins of the first tiers (2, 4, 6 stars); tier 4 (8 stars) pays a Hand.</summary>
        public static readonly IReadOnlyList<int> FreeCoins = Array.AsReadOnly(new[] { 50, 60, 70 });

        /// <summary>The paid coins of the four tiers.</summary>
        public static readonly IReadOnlyList<int> PaidCoins = Array.AsReadOnly(new[] { 100, 150, 200, 250 });

        /// <summary>Settings with the fixture tables; override any value to break them.</summary>
        public static EventSettings Settings(string streakId = StreakId, string prefix = Prefix, DateTime? start = null, int seasonDays = 14,
            int[] starsPerTier = null, EventTierSpec[] checkpoints = null, EventTierSpec[] passTiers = null) =>
            new EventSettings(streakId, checkpoints ?? Checkpoints(), prefix, start ?? SeasonStart, seasonDays, starsPerTier ?? new[] { 1, 2, 3 },
                passTiers ?? PassTiers());

        /// <summary>The fixture checkpoints: 3, 6 and 10 wins, a coin chest each.</summary>
        public static EventTierSpec[] Checkpoints() => new[]
        {
            new EventTierSpec(3, new[] { Coins(ChestCoins[0]) }, null),
            new EventTierSpec(6, new[] { Coins(ChestCoins[1]) }, null),
            new EventTierSpec(10, new[] { Coins(ChestCoins[2]) }, null)
        };

        /// <summary>The fixture tiers: 2, 4, 6 and 8 stars.</summary>
        public static EventTierSpec[] PassTiers() => new[]
        {
            new EventTierSpec(2, new[] { Coins(FreeCoins[0]) }, new[] { Coins(PaidCoins[0]) }),
            new EventTierSpec(4, new[] { Coins(FreeCoins[1]) }, new[] { Coins(PaidCoins[1]) }),
            new EventTierSpec(6, new[] { Coins(FreeCoins[2]) }, new[] { Coins(PaidCoins[2]) }),
            new EventTierSpec(8, new[] { new RewardSpec(RewardKind.Booster, 1, BoosterId.Hand) }, new[] { Coins(PaidCoins[3]) })
        };

        /// <summary>The fixture catalog.</summary>
        public static EventCatalog Catalog() => Settings().BuildCatalog();

        /// <summary>A coin reward spec.</summary>
        public static RewardSpec Coins(int amount) => new RewardSpec(RewardKind.Coins, amount);
    }
}
