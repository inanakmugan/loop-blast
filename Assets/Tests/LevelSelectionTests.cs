using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LevelSelectionTests
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void Resolve_NoOverride_ReturnsSerializedName(string overrideName)
        {
            var resolved = LevelSelection.Resolve("level_001", overrideName);

            Assert.AreEqual("level_001", resolved);
        }

        [Test]
        public void Resolve_NonEmptyOverride_ReturnsOverride()
        {
            var resolved = LevelSelection.Resolve("level_001", "dev_lose");

            Assert.AreEqual("dev_lose", resolved);
        }
    }
}
