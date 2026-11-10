using System.Collections.Generic;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 31 section 6 (D60): the tier table, the unlock schedule and the
    /// shipped level files agree on the campaign's 50 levels.
    /// </summary>
    public sealed class CampaignSizeTests
    {
        private static IReadOnlyList<string> CampaignFiles() =>
            SimTestHelpers.ShippedLevelNames().Where(name => name.StartsWith(CampaignLevels.Prefix, System.StringComparison.Ordinal)).ToList();

        [Test]
        public void TierTable_FiftyLevels()
        {
            Assert.AreEqual(50, LevelTierTable.Default.LevelCount);
        }

        [Test]
        public void LevelFiles_ExactlyLevelOneToTheTableCountWithoutGaps()
        {
            var expected = Enumerable.Range(1, LevelTierTable.Default.LevelCount).Select(CampaignLevels.IdOf).ToList();

            CollectionAssert.AreEqual(expected, CampaignFiles());
        }

        [Test]
        public void LevelFiles_EveryCampaignNameParses()
        {
            foreach (var name in CampaignFiles())
            {
                Assert.IsTrue(CampaignLevels.TryParse(name, out var level), name);
                Assert.That(level, Is.InRange(1, LevelTierTable.Default.LevelCount), name);
            }
        }

        [Test]
        public void UnlockSchedule_EveryFeatureWithinTheCampaign()
        {
            var schedule = UnlockSchedule.Default;
            foreach (Feature feature in System.Enum.GetValues(typeof(Feature)))
            {
                var level = schedule.LevelOf(feature);
                Assert.That(level, Is.LessThanOrEqualTo(LevelTierTable.Default.LevelCount), feature.ToString());
            }
        }
    }
}
