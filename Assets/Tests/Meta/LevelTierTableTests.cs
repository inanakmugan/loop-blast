using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LevelTierTableTests
    {
        [Test]
        public void Default_FiftyLevels()
        {
            // D60: the campaign has 50 levels (Module 31; D57 had 40).
            Assert.AreEqual(50, LevelTierTable.Default.LevelCount);
        }

        [Test]
        public void Default_LevelsFortyOneToFifty_D60TiersWithModule38Moves()
        {
            var table = LevelTierTable.Default;

            // D72: 045 Hard to Very Hard, 048 Very Hard to Hard (Module 38 measure); 043 stays Normal after its Door edit.
            foreach (var level in new[] { 42, 47, 48, 49 })
            {
                Assert.AreEqual(DifficultyTier.Hard, table.TierOf(level), $"level {level}");
            }

            foreach (var level in new[] { 44, 45, 50 })
            {
                Assert.AreEqual(DifficultyTier.VeryHard, table.TierOf(level), $"level {level}");
            }

            foreach (var level in new[] { 41, 43, 46 })
            {
                Assert.AreEqual(DifficultyTier.Normal, table.TierOf(level), $"level {level}");
            }
        }

        [Test]
        public void Default_FirstTierLevels_MatchUnlockSchedule()
        {
            var table = LevelTierTable.Default;
            var schedule = UnlockSchedule.Default;

            Assert.AreEqual(schedule.LevelOf(Feature.HardTier), table.FirstLevelOf(DifficultyTier.Hard));
            Assert.AreEqual(schedule.LevelOf(Feature.VeryHardTier), table.FirstLevelOf(DifficultyTier.VeryHard));
        }

        [Test]
        public void Default_SuggestedTiers_AreSet()
        {
            var table = LevelTierTable.Default;

            foreach (var level in new[] { 10, 14, 18, 21, 24, 27, 30, 34 })
            {
                Assert.AreEqual(DifficultyTier.Hard, table.TierOf(level), $"level {level}");
            }

            foreach (var level in new[] { 28, 32, 36, 40 })
            {
                Assert.AreEqual(DifficultyTier.VeryHard, table.TierOf(level), $"level {level}");
            }

            Assert.AreEqual(DifficultyTier.Normal, table.TierOf(9));
        }

        [Test]
        public void TierOf_OutsideCampaign_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelTierTable.Default.TierOf(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelTierTable.Default.TierOf(51));
        }

        [Test]
        public void Build_LevelInTwoTiers_Throws()
        {
            Assert.Throws<ArgumentException>(() => LevelTierTable.Build(5, new[] { 2 }, new[] { 2 }));
        }
    }
}
