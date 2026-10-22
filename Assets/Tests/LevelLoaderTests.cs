using System.IO;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LevelLoaderTests
    {
        [Test]
        public void Load_Level001_ReturnsLevel1()
        {
            var level = LevelLoader.Load("level_001");

            Assert.AreEqual("level_001", level.Id);
            Assert.AreEqual(16, level.Board.Width);
            Assert.AreEqual(15, level.Board.Height);
        }

        [Test]
        public void Load_MissingName_ThrowsWithName()
        {
            var exception = Assert.Throws<FileNotFoundException>(() => LevelLoader.Load("level_does_not_exist"));

            StringAssert.Contains("level_does_not_exist", exception.Message);
        }
    }
}
