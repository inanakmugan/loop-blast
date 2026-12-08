using System;
using System.Linq;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class MetaConfigTests
    {
        [Test]
        public void Default_MechanicsValues()
        {
            // MECHANICS 10 and D25.
            var c = MetaConfig.Default;

            Assert.AreEqual(500, c.StartingCoins);
            Assert.AreEqual(40, c.WinCoins);
            Assert.AreEqual(2, c.AdRewardMultiplier);
            Assert.AreEqual(5, c.MaxHearts);
            Assert.AreEqual(TimeSpan.FromMinutes(30), c.HeartRegenInterval);
            Assert.AreEqual(900, c.HeartRefillPrice);
            CollectionAssert.AreEqual(new[] { 900, 1900, 2900 }, c.ContinuePrices);
            Assert.IsTrue(c.IsFirstContinueFree);
            Assert.AreEqual(1, c.BoosterIntroGrant);
        }

        [Test]
        public void Default_OwnerDecisions_BoosterPackAndDayBoundary()
        {
            var c = MetaConfig.Default;

            Assert.AreEqual(3, c.BoosterPackSize);
            Assert.AreEqual(1900, c.BoosterPackPrice);
            Assert.IsTrue(c.IsDayBoundaryLocal);
            Assert.AreEqual(TimeSpan.Zero, c.DayStartOffset);
            Assert.IsFalse(c.IsCalendarResetOnMissedDay);
        }

        [Test]
        public void Default_SevenDayCalendarAndMilestones8_15_23()
        {
            var c = MetaConfig.Default;

            Assert.AreEqual(7, c.DailyCalendar.Count);
            Assert.AreEqual(3, c.DailyMilestones.Count);
            Assert.AreEqual(8, c.DailyMilestones[0].Days);
            Assert.AreEqual(15, c.DailyMilestones[1].Days);
            Assert.AreEqual(23, c.DailyMilestones[2].Days);
        }

        [Test]
        public void Constructor_Overrides_AreKept()
        {
            var c = new MetaConfig(startingCoins: 10, winCoins: 5, continuePrices: new[] { 1 });

            Assert.AreEqual(10, c.StartingCoins);
            Assert.AreEqual(5, c.WinCoins);
            CollectionAssert.AreEqual(new[] { 1 }, c.ContinuePrices);
            Assert.AreEqual(5, c.MaxHearts);
        }

        [Test]
        public void Constructor_NegativeValue_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MetaConfig(winCoins: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MetaConfig(maxHearts: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MetaConfig(heartRegenInterval: TimeSpan.Zero));
        }

        [Test]
        public void Constructor_EmptyContinuePrices_Throws()
        {
            Assert.Throws<ArgumentException>(() => new MetaConfig(continuePrices: new int[0]));
        }

        [Test]
        public void Constructor_MilestonesNotAscending_Throws()
        {
            var milestones = new[]
            {
                new DailyMilestone(5, new[] { Reward.CoinReward(1) }),
                new DailyMilestone(5, new[] { Reward.CoinReward(1) })
            };

            Assert.Throws<ArgumentException>(() => new MetaConfig(dailyMilestones: milestones));
        }

        [Test]
        public void Default_FreeRestartLevels_Three()
        {
            // D65: restart on levels 1 to 3 records no loss.
            Assert.AreEqual(3, MetaConfig.Default.FreeRestartLevels);
        }

        [Test]
        public void Constructor_FreeRestartLevels_KeptAndValidated()
        {
            Assert.AreEqual(0, new MetaConfig(freeRestartLevels: 0).FreeRestartLevels);
            Assert.Throws<ArgumentOutOfRangeException>(() => new MetaConfig(freeRestartLevels: -1));
        }

        [Test]
        public void Constructor_EmptyCalendarDay_Throws()
        {
            Assert.Throws<ArgumentException>(() => new MetaConfig(dailyCalendar: new[] { new Reward[0] }));
        }

        // D66 and plan answer 6: six demo packs, 5,000 Popular and 100,000 Best.
        [Test]
        public void Default_CoinPacks_TheSixDemoPacks()
        {
            var packs = MetaConfig.Default.CoinPacks;

            CollectionAssert.AreEqual(new[] { 1000, 5000, 10000, 25000, 50000, 100000 }, packs.Select(p => p.Amount).ToArray());
            CollectionAssert.AreEqual(
                new[] { CoinPackRibbon.None, CoinPackRibbon.Popular, CoinPackRibbon.None, CoinPackRibbon.None, CoinPackRibbon.None, CoinPackRibbon.Best },
                packs.Select(p => p.Ribbon).ToArray());
        }

        [Test]
        public void Constructor_CoinPacks_EmptyOrNotAscending_Throws()
        {
            Assert.Throws<ArgumentException>(() => new MetaConfig(coinPacks: new CoinPack[0]));
            Assert.Throws<ArgumentException>(() => new MetaConfig(coinPacks: new[] { new CoinPack(5, CoinPackRibbon.None), new CoinPack(5, CoinPackRibbon.Best) }));
            Assert.Throws<ArgumentException>(() => new MetaConfig(coinPacks: new[] { default(CoinPack) }));
        }

        [Test]
        public void CoinPack_NotPositive_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CoinPack(0, CoinPackRibbon.None));
        }

        // Plan answer 7.
        [Test]
        public void Default_MaxCoins_9999999()
        {
            Assert.AreEqual(9999999, MetaConfig.Default.MaxCoins);
        }

        [Test]
        public void Constructor_MaxCoins_BelowOneOrStartingCoins_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MetaConfig(maxCoins: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MetaConfig(startingCoins: 500, maxCoins: 499));
        }

        // Module 50: the free play booster set.
        [Test]
        public void FreePlayBoosterCount_DefaultThreeKeptAndValidated()
        {
            Assert.AreEqual(3, MetaConfig.Default.FreePlayBoosterCount);
            Assert.AreEqual(0, new MetaConfig(freePlayBoosterCount: 0).FreePlayBoosterCount);
            Assert.Throws<ArgumentOutOfRangeException>(() => new MetaConfig(freePlayBoosterCount: -1));
        }
    }
}
