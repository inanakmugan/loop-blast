using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class HudViewTests
    {
        [TestCase("level_001", "First Picture", "Level 1")]
        [TestCase("level_024", "Crown", "Level 24")]
        [TestCase("level_100", "Hundred", "Level 100")]
        [TestCase("level_000", "Zero", "Level 0")]
        public void LevelLabel_TrailingDigits_ShowsLevelNumber(string id, string name, string expected)
        {
            Assert.AreEqual(expected, HudView.LevelLabel(id, name));
        }

        [Test]
        public void LevelLabel_NoTrailingDigits_ShowsName()
        {
            Assert.AreEqual("Sandbox", HudView.LevelLabel("sandbox", "Sandbox"));
        }
    }
}
