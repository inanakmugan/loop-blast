using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The projectile size helper of ShotEffects (Module 30 projectile floor).</summary>
    public sealed class ShotEffectsTests
    {
        private const float Tolerance = 1e-4f;
        private const float SizeCells = 1.2f;
        private const float Floor = 0.5f;

        // On a 40x40 Board 1.2 Cells are 0.396 world units, under the floor, so the floor wins.
        [Test]
        public void ProjectileWorldSize_On40x40_FloorWins()
        {
            var cell = Layout.CellSize(40, 40);

            Assert.Less(SizeCells * cell, Floor);
            Assert.AreEqual(Floor, ShotEffects.ProjectileWorldSize(cell, SizeCells, Floor), Tolerance);
        }

        // Boards up to 31 Cells keep the owner's 1.2 Cells (30x30: 0.528; 20x20: 0.792; Level 1: 0.99).
        [TestCase(30, 30)]
        [TestCase(20, 20)]
        [TestCase(16, 15)]
        public void ProjectileWorldSize_SmallerBoards_CellSizeUnchanged(int width, int height)
        {
            var cell = Layout.CellSize(width, height);

            Assert.AreEqual(SizeCells * cell, ShotEffects.ProjectileWorldSize(cell, SizeCells, Floor), Tolerance);
        }

        // A floor of 0 turns it off.
        [Test]
        public void ProjectileWorldSize_ZeroFloor_AlwaysCellBased()
        {
            var cell = Layout.CellSize(40, 40);

            Assert.AreEqual(SizeCells * cell, ShotEffects.ProjectileWorldSize(cell, SizeCells, 0f), Tolerance);
        }
    }
}
