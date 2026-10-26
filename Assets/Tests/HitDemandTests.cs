using LoopBlast.Core;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The one Hit Demand definition, D21 and I1.</summary>
    public sealed class HitDemandTests
    {
        // I1, VERIFIED on Level 1: pink 90/90, cyan 90/90.
        [Test]
        public void PerColor_Level001_NinetyEach()
        {
            var level = Level001();

            var demand = HitDemand.PerColor(level);

            Assert.AreEqual(2, demand.Length);
            Assert.AreEqual(90, demand[ColorOf(level, 'P').Value]);
            Assert.AreEqual(90, demand[ColorOf(level, 'C').Value]);
        }

        [Test]
        public void Total_Level001_OneHundredEighty()
        {
            Assert.AreEqual(180, HitDemand.Total(Level001()));
        }

        // A Cube is a demand of 1 of its Color; empty cells add nothing.
        [Test]
        public void PerColor_CubesOnly_OnePerCube()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithCell(5, 0, 'A').Build();

            var demand = HitDemand.PerColor(level);

            Assert.AreEqual(30, demand[LevelBuilder.A.Value]);
            Assert.AreEqual(29, demand[LevelBuilder.B.Value]);
            Assert.AreEqual(59, HitDemand.Total(level));
        }

        // The board overload feeds the level editor's queue generator (Module 07).
        [Test]
        public void PerColorBoard_Level001_SameAsLevelOverload()
        {
            var level = Level001();

            CollectionAssert.AreEqual(HitDemand.PerColor(level), HitDemand.PerColor(level.Board, level.Palette.Count));
        }

        [Test]
        public void PerColorBoard_LargerPaletteCount_ZeroForColorsWithoutCubes()
        {
            var level = new LevelBuilder().Build();

            CollectionAssert.AreEqual(new[] { 30, 30, 0 }, HitDemand.PerColor(level.Board, 3));
        }

        [Test]
        public void PerColor_UnusedPaletteColor_Zero()
        {
            var level = new LevelBuilder().WithExtraColor("gamma", 'G').Build();

            Assert.AreEqual(0, HitDemand.PerColor(level)[2]);
        }
    }
}
