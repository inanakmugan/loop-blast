using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>A cumulative-days milestone of the daily rewards track.</summary>
    public sealed class DailyMilestone
    {
        private readonly Reward[] rewards;

        /// <summary>Creates a milestone; throws when days is below 1 or rewards are empty.</summary>
        public DailyMilestone(int days, IReadOnlyList<Reward> rewards)
        {
            if (days < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(days), days, "Milestone days must be at least 1.");
            }

            Days = days;
            this.rewards = MetaConfig.CopyRewards(rewards, $"milestone {days}");
        }

        /// <summary>Total claimed days at which the milestone pays out.</summary>
        public int Days { get; }

        /// <summary>What it pays.</summary>
        public IReadOnlyList<Reward> Rewards => rewards;
    }

    /// <summary>
    /// Every Meta tunable in one immutable object (CLAUDE.md: no magic numbers).
    /// Defaults come from MECHANICS 10, D25 and the owner's choices for the
    /// values the reference does not show (booster price, continue steps after
    /// 1900, calendar and milestone contents, day boundary).
    /// </summary>
    public sealed class MetaConfig
    {
        private readonly int[] continuePrices;
        private readonly Reward[][] dailyCalendar;
        private readonly DailyMilestone[] dailyMilestones;
        private readonly CoinPack[] coinPacks;

        /// <summary>
        /// Creates a config. Any argument left null or at its default takes the
        /// MECHANICS value. Throws on negative prices, an empty calendar,
        /// non-ascending milestones or a max heart count below 1.
        /// </summary>
        /// <param name="startingCoins">Coins of a new player (500).</param>
        /// <param name="winCoins">Coins per win (40).</param>
        /// <param name="adRewardMultiplier">Win reward multiplier for the ad button (2).</param>
        /// <param name="maxHearts">Heart cap (5).</param>
        /// <param name="heartRegenInterval">Time per regenerated heart (30 minutes).</param>
        /// <param name="heartRefillPrice">Full refill price in coins (900).</param>
        /// <param name="continuePrices">Paid continue steps per attempt (900, 1900, 2900); the last repeats.</param>
        /// <param name="isFirstContinueFree">First continue in the game is free (true).</param>
        /// <param name="boosterPackSize">Boosters per purchase (3).</param>
        /// <param name="boosterPackPrice">Price of one booster pack (1900).</param>
        /// <param name="boosterIntroGrant">Free boosters from the intro dialog (1).</param>
        /// <param name="dailyCalendar">Seven days of rewards (owner table, see the defaults).</param>
        /// <param name="dailyMilestones">Cumulative milestones at 8, 15, 23 days (owner table).</param>
        /// <param name="isDayBoundaryLocal">The daily day starts at the device's local midnight (true) or at UTC midnight (false).</param>
        /// <param name="dayStartOffset">Shift added after the local or UTC base, e.g. -4 h for a day that starts at 04:00 (0).</param>
        /// <param name="isCalendarResetOnMissedDay">A missed day restarts the 7-day calendar (false).</param>
        /// <param name="freeRestartLevels">Levels 1..N whose in-level restart records no loss (3, D65).</param>
        /// <param name="coinPacks">Demo shop packs, strictly ascending (1,000 to 100,000, D66; 5,000 Popular, 100,000 Best).</param>
        /// <param name="maxCoins">Wallet cap: credits stop here and packs that would pass it are disabled (9,999,999).</param>
        /// <param name="defaultPlayerName">A new player's name (Module 47, D82: "Player"); must be a clean name.</param>
        /// <param name="playerNameMaxLength">Most characters in a player name (12, D82).</param>
        /// <param name="freePlayBoosterCount">Uses of each unlocked booster a free play level starts with (3, Module 50); never saved.</param>
        public MetaConfig(
            int startingCoins = 500,
            int winCoins = 40,
            int adRewardMultiplier = 2,
            int maxHearts = 5,
            TimeSpan? heartRegenInterval = null,
            int heartRefillPrice = 900,
            IReadOnlyList<int> continuePrices = null,
            bool isFirstContinueFree = true,
            int boosterPackSize = 3,
            int boosterPackPrice = 1900,
            int boosterIntroGrant = 1,
            IReadOnlyList<IReadOnlyList<Reward>> dailyCalendar = null,
            IReadOnlyList<DailyMilestone> dailyMilestones = null,
            bool isDayBoundaryLocal = true,
            TimeSpan? dayStartOffset = null,
            bool isCalendarResetOnMissedDay = false,
            int freeRestartLevels = 3,
            IReadOnlyList<CoinPack> coinPacks = null,
            int maxCoins = 9999999,
            string defaultPlayerName = "Player",
            int playerNameMaxLength = 12,
            int freePlayBoosterCount = 3)
        {
            RequireAtLeast(playerNameMaxLength, 1, nameof(playerNameMaxLength));
            RequireAtLeast(freePlayBoosterCount, 0, nameof(freePlayBoosterCount));
            FreePlayBoosterCount = freePlayBoosterCount;
            if (!PlayerName.IsValid(defaultPlayerName, playerNameMaxLength))
            {
                throw new ArgumentException($"The default player name '{defaultPlayerName}' is not a clean name of 1 to {playerNameMaxLength} characters.",
                    nameof(defaultPlayerName));
            }

            DefaultPlayerName = defaultPlayerName;
            PlayerNameMaxLength = playerNameMaxLength;
            RequireAtLeast(startingCoins, 0, nameof(startingCoins));
            RequireAtLeast(winCoins, 0, nameof(winCoins));
            RequireAtLeast(adRewardMultiplier, 1, nameof(adRewardMultiplier));
            RequireAtLeast(maxHearts, 1, nameof(maxHearts));
            RequireAtLeast(heartRefillPrice, 0, nameof(heartRefillPrice));
            RequireAtLeast(boosterPackSize, 1, nameof(boosterPackSize));
            RequireAtLeast(boosterPackPrice, 0, nameof(boosterPackPrice));
            RequireAtLeast(boosterIntroGrant, 0, nameof(boosterIntroGrant));
            RequireAtLeast(freeRestartLevels, 0, nameof(freeRestartLevels));
            FreeRestartLevels = freeRestartLevels;
            RequireAtLeast(maxCoins, 1, nameof(maxCoins));
            RequireAtLeast(maxCoins, startingCoins, nameof(maxCoins));
            MaxCoins = maxCoins;

            var packs = coinPacks ?? DefaultCoinPacks();
            if (packs.Count == 0)
            {
                throw new ArgumentException("The shop needs at least one coin pack.", nameof(coinPacks));
            }

            this.coinPacks = new CoinPack[packs.Count];
            for (var i = 0; i < packs.Count; i++)
            {
                if (packs[i].Amount <= 0 || (i > 0 && packs[i].Amount <= packs[i - 1].Amount))
                {
                    throw new ArgumentException("Coin packs must be initialised and strictly ascending by amount.", nameof(coinPacks));
                }

                this.coinPacks[i] = packs[i];
            }

            StartingCoins = startingCoins;
            WinCoins = winCoins;
            AdRewardMultiplier = adRewardMultiplier;
            MaxHearts = maxHearts;
            HeartRegenInterval = heartRegenInterval ?? TimeSpan.FromMinutes(30);
            if (HeartRegenInterval <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(heartRegenInterval), HeartRegenInterval, "Regen interval must be positive.");
            }

            HeartRefillPrice = heartRefillPrice;
            IsFirstContinueFree = isFirstContinueFree;
            BoosterPackSize = boosterPackSize;
            BoosterPackPrice = boosterPackPrice;
            BoosterIntroGrant = boosterIntroGrant;
            IsDayBoundaryLocal = isDayBoundaryLocal;
            DayStartOffset = dayStartOffset ?? TimeSpan.Zero;
            IsCalendarResetOnMissedDay = isCalendarResetOnMissedDay;

            var prices = continuePrices ?? new[] { 900, 1900, 2900 };
            if (prices.Count == 0)
            {
                throw new ArgumentException("At least one continue price is needed.", nameof(continuePrices));
            }

            this.continuePrices = new int[prices.Count];
            for (var i = 0; i < prices.Count; i++)
            {
                RequireAtLeast(prices[i], 0, $"{nameof(continuePrices)}[{i}]");
                this.continuePrices[i] = prices[i];
            }

            var calendar = dailyCalendar ?? DefaultCalendar();
            if (calendar.Count == 0)
            {
                throw new ArgumentException("The daily calendar needs at least one day.", nameof(dailyCalendar));
            }

            this.dailyCalendar = new Reward[calendar.Count][];
            for (var i = 0; i < calendar.Count; i++)
            {
                this.dailyCalendar[i] = CopyRewards(calendar[i], $"calendar day {i + 1}");
            }

            var milestones = dailyMilestones ?? DefaultMilestones();
            this.dailyMilestones = new DailyMilestone[milestones.Count];
            for (var i = 0; i < milestones.Count; i++)
            {
                if (milestones[i] == null || (i > 0 && milestones[i].Days <= milestones[i - 1].Days))
                {
                    throw new ArgumentException("Milestones must be non-null and strictly ascending by days.", nameof(dailyMilestones));
                }

                this.dailyMilestones[i] = milestones[i];
            }
        }

        /// <summary>The MECHANICS 10 / D25 defaults.</summary>
        public static readonly MetaConfig Default = new MetaConfig();

        /// <summary>Coins of a new player.</summary>
        public int StartingCoins { get; }

        /// <summary>Coins per win.</summary>
        public int WinCoins { get; }

        /// <summary>Win reward multiplier when the player watches the ad.</summary>
        public int AdRewardMultiplier { get; }

        /// <summary>Heart cap; regeneration stops here.</summary>
        public int MaxHearts { get; }

        /// <summary>Time for one heart to regenerate.</summary>
        public TimeSpan HeartRegenInterval { get; }

        /// <summary>Coins for a full heart refill.</summary>
        public int HeartRefillPrice { get; }

        /// <summary>Paid continue prices per attempt, in order; the last repeats.</summary>
        public IReadOnlyList<int> ContinuePrices => continuePrices;

        /// <summary>Whether the very first continue in the game costs nothing.</summary>
        public bool IsFirstContinueFree { get; }

        /// <summary>Boosters credited by one purchase.</summary>
        public int BoosterPackSize { get; }

        /// <summary>Coins for one booster purchase.</summary>
        public int BoosterPackPrice { get; }

        /// <summary>Boosters granted by a booster's intro dialog.</summary>
        public int BoosterIntroGrant { get; }

        /// <summary>The calendar; day i (0-based) pays <c>DailyCalendar[i]</c>, then it cycles.</summary>
        public IReadOnlyList<IReadOnlyList<Reward>> DailyCalendar => dailyCalendar;

        /// <summary>Cumulative milestones, ascending by days; each pays once.</summary>
        public IReadOnlyList<DailyMilestone> DailyMilestones => dailyMilestones;

        /// <summary>Whether the daily day follows the device's local midnight (otherwise UTC midnight).</summary>
        public bool IsDayBoundaryLocal { get; }

        /// <summary>Shift added to the local (or UTC) time before taking the date that defines a "day".</summary>
        public TimeSpan DayStartOffset { get; }

        /// <summary>Whether missing a day restarts the calendar at day 1.</summary>
        public bool IsCalendarResetOnMissedDay { get; }

        /// <summary>
        /// Levels 1 to this number restart for free: an in-level restart there records
        /// no loss and costs no heart (D65). Above it a restart is a lost attempt.
        /// </summary>
        public int FreeRestartLevels { get; }

        /// <summary>The demo shop's packs, ascending by amount; the coin-pack card picks from them (D25, D66).</summary>
        public IReadOnlyList<CoinPack> CoinPacks => coinPacks;

        /// <summary>
        /// The most coins a wallet holds. Shop credits stop here, so the unlimited demo shop can never overflow
        /// the wallet; packs that would pass it are shown disabled.
        /// </summary>
        public int MaxCoins { get; }

        /// <summary>A new player's name, also what an older save without a name reads as (Module 47, D82).</summary>
        public string DefaultPlayerName { get; }

        /// <summary>The most characters (text elements) in a player name (<see cref="PlayerName"/>).</summary>
        public int PlayerNameMaxLength { get; }

        /// <summary>
        /// Uses of each booster unlocked at the level played that a free play level (Module 50) starts and restarts with.
        /// Free play never spends or saves them; the inventory is untouched.
        /// </summary>
        public int FreePlayBoosterCount { get; }

        private static IReadOnlyList<CoinPack> DefaultCoinPacks() => new[]
        {
            new CoinPack(1000, CoinPackRibbon.None),
            new CoinPack(5000, CoinPackRibbon.Popular),
            new CoinPack(10000, CoinPackRibbon.None),
            new CoinPack(25000, CoinPackRibbon.None),
            new CoinPack(50000, CoinPackRibbon.None),
            new CoinPack(100000, CoinPackRibbon.Best)
        };

        internal static Reward[] CopyRewards(IReadOnlyList<Reward> source, string owner)
        {
            if (source == null || source.Count == 0)
            {
                throw new ArgumentException($"Rewards of {owner} are empty.");
            }

            var copy = new Reward[source.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                if (source[i].Amount <= 0)
                {
                    throw new ArgumentException($"Reward {i} of {owner} is uninitialised.");
                }

                copy[i] = source[i];
            }

            return copy;
        }

        private static void RequireAtLeast(int value, int minimum, string name)
        {
            if (value < minimum)
            {
                throw new ArgumentOutOfRangeException(name, value, $"{name} must be at least {minimum}.");
            }
        }

        private static IReadOnlyList<IReadOnlyList<Reward>> DefaultCalendar() => new IReadOnlyList<Reward>[]
        {
            new[] { Reward.CoinReward(100) },
            new[] { Reward.BoosterReward(BoosterId.AddTray, 1) },
            new[] { Reward.CoinReward(150) },
            new[] { Reward.BoosterReward(BoosterId.Hand, 1) },
            new[] { Reward.CoinReward(200) },
            new[] { Reward.BoosterReward(BoosterId.Shuffle, 1) },
            new[] { Reward.CoinReward(500), Reward.BoosterReward(BoosterId.SuperShooter, 1), Reward.UnlimitedHearts(30) }
        };

        private static IReadOnlyList<DailyMilestone> DefaultMilestones() => new[]
        {
            new DailyMilestone(8, WithEachBooster(Reward.CoinReward(300), 1)),
            new DailyMilestone(15, new[] { Reward.CoinReward(600), Reward.UnlimitedHearts(60) }),
            new DailyMilestone(23, WithEachBooster(Reward.CoinReward(1000), 2))
        };

        /// <summary><paramref name="first"/> followed by <paramref name="count"/> of every booster in bar order.</summary>
        internal static Reward[] WithEachBooster(Reward? first, int count)
        {
            var list = new List<Reward>();
            if (first.HasValue)
            {
                list.Add(first.Value);
            }

            for (var i = 0; i < BoosterIds.Count; i++)
            {
                list.Add(Reward.BoosterReward((BoosterId)i, count));
            }

            return list.ToArray();
        }
    }
}
