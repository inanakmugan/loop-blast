using System;
using LoopBlast.EditorTools.Capture;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 54: which level Measure Performance plays.</summary>
    public sealed class BusiestLevelTests
    {
        private const int LargestPercent = 95;

        [Test]
        public void Pick_MostElementsAmongLargest_Wins()
        {
            var levels = new[] { new LevelSize(1, 480, 1), new LevelSize(2, 470, 6), new LevelSize(3, 460, 5) };
            Assert.AreEqual(2, BusiestLevel.Pick(levels, LargestPercent).Number);
        }

        [Test]
        public void Pick_SmallLevelWithManyElements_Loses()
        {
            var levels = new[] { new LevelSize(1, 480, 1), new LevelSize(2, 455, 9) };
            Assert.AreEqual(1, BusiestLevel.Pick(levels, LargestPercent).Number);
        }

        [Test]
        public void Pick_ExactlyAtTheShare_IsACandidate()
        {
            var levels = new[] { new LevelSize(1, 480, 1), new LevelSize(2, 456, 9) };
            Assert.AreEqual(2, BusiestLevel.Pick(levels, LargestPercent).Number);
        }

        [Test]
        public void Pick_Tie_MoreCubesWins()
        {
            var levels = new[] { new LevelSize(1, 470, 4), new LevelSize(2, 480, 4), new LevelSize(3, 480, 4) };
            Assert.AreEqual(2, BusiestLevel.Pick(levels, LargestPercent).Number);
        }

        [Test]
        public void Pick_NoLevels_Throws() =>
            Assert.Throws<ArgumentException>(() => BusiestLevel.Pick(Array.Empty<LevelSize>(), LargestPercent));
    }
}
