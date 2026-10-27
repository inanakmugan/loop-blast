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

        [Test]
        public void IsPickerActive_PlayerDevelopmentBuild_ReturnsTrue()
        {
            Assert.IsTrue(LevelSelection.IsPickerActive(false, true, false));
        }

        [Test]
        public void IsPickerActive_PlayerReleaseBuild_ReturnsFalse()
        {
            Assert.IsFalse(LevelSelection.IsPickerActive(false, false, false));
        }

        [Test]
        public void IsPickerActive_PlayerReleaseBuildWithFlag_ReturnsFalse()
        {
            // The Editor flag cannot reach a player, but it must not matter if it did.
            Assert.IsFalse(LevelSelection.IsPickerActive(false, false, true));
        }

        [Test]
        public void IsPickerActive_EditorWithFlag_ReturnsTrue()
        {
            Assert.IsTrue(LevelSelection.IsPickerActive(true, true, true));
        }

        [Test]
        public void IsPickerActive_EditorWithoutFlag_ReturnsFalseAlthoughDebugBuild()
        {
            // Debug.isDebugBuild is always true in the Editor; normal Play keeps today's behaviour.
            Assert.IsFalse(LevelSelection.IsPickerActive(true, true, false));
        }
    }
}
