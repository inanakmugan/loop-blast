using System;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 (answer 3): the dev levels ship inside the build data, because everything under Resources does, but a
    /// release build can never ask for one. The map asks only for CampaignLevels.IdOf(n) with n from 1 to the campaign's
    /// level count; the dev level list, the one place that lists Resources/Levels, exists only in development builds.
    /// These checks keep the campaign side of that true: every requestable name is a shipped campaign level and none is
    /// a dev level, and every shipped file is one or the other.
    /// </summary>
    public sealed class ReleaseLevelsTests
    {
        // The dev level prefix (the level catalog's DevPrefix); written out because that catalog is not engine-free.
        private const string DevPrefix = "dev_";

        [Test]
        public void CampaignIds_EveryRequestableLevel_ShippedAndNotDev()
        {
            var shipped = SimTestHelpers.ShippedLevelNames();
            var count = LevelTierTable.Default.LevelCount;

            for (var level = 1; level <= count; level++)
            {
                var id = CampaignLevels.IdOf(level);
                CollectionAssert.Contains(shipped, id, $"level {level} is a shipped file");
                Assert.IsFalse(id.StartsWith(DevPrefix, StringComparison.Ordinal), id);
                Assert.IsTrue(CampaignLevels.TryParse(id, out var parsed));
                Assert.AreEqual(level, parsed);
            }
        }

        [Test]
        public void ShippedLevels_EachCampaignInRangeOrDev()
        {
            var count = LevelTierTable.Default.LevelCount;
            foreach (var name in SimTestHelpers.ShippedLevelNames())
            {
                var isCampaign = CampaignLevels.TryParse(name, out var level) && level >= 1 && level <= count;
                var isDev = name.StartsWith(DevPrefix, StringComparison.Ordinal);
                Assert.IsTrue(isCampaign ^ isDev, $"{name} is either a campaign level in 1..{count} or a dev level");
            }
        }

        [Test]
        public void ShippedLevels_CampaignCountMatchesTheTierTable()
        {
            var campaign = SimTestHelpers.ShippedLevelNames().Count(name => CampaignLevels.TryParse(name, out _));

            Assert.AreEqual(LevelTierTable.Default.LevelCount, campaign);
        }

        [Test]
        public void TryParse_DevLevel_NeverACampaignLevel()
        {
            foreach (var name in SimTestHelpers.ShippedLevelNames().Where(name => name.StartsWith(DevPrefix, StringComparison.Ordinal)))
            {
                Assert.IsFalse(CampaignLevels.TryParse(name, out _), name);
            }
        }
    }
}
