using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class CampaignLevelsTests
    {
        [TestCase(1, "level_001")]
        [TestCase(42, "level_042")]
        [TestCase(50, "level_050")]
        public void IdOf_LevelNumber_FileName(int level, string expected)
        {
            Assert.AreEqual(expected, CampaignLevels.IdOf(level));
        }

        [TestCase("level_001", 1)]
        [TestCase("level_050", 50)]
        public void TryParse_CampaignName_Number(string id, int expected)
        {
            Assert.IsTrue(CampaignLevels.TryParse(id, out var level));
            Assert.AreEqual(expected, level);
        }

        [TestCase("dev_links")]
        [TestCase("level_000")]
        [TestCase("level_01")]
        [TestCase("level_0001")]
        [TestCase("level_0a1")]
        [TestCase("")]
        [TestCase(null)]
        public void TryParse_OtherName_False(string id)
        {
            Assert.IsFalse(CampaignLevels.TryParse(id, out var level));
            Assert.AreEqual(0, level);
        }
    }
}
