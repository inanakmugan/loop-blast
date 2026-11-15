using System.Collections.Generic;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    /// <summary>Small dark colours (eyes) cannot be a colour of their own (I1a): they take another colour of the Board.</summary>
    public sealed class DarkDetailsTests
    {
        // Colour 0 blue (the fill), 1 white, 2 the dark colour (mapped purple), 3 pink.
        private static readonly IReadOnlyList<NamedColor> Colors = new List<NamedColor>
        {
            Master[7], Master[13], Master[9], Master[10]
        };

        private static readonly bool[] Dark = { false, false, true, false };

        [Test]
        public void Reassign_SmallDarkPart_TakesTheDarkestOtherColourWithEnoughCells()
        {
            // The eye (2) sits in blue (0); white (1) has 12 cells, pink (3) has 10. Pink is darker than white.
            var grid = Grid(
                "000000001111",
                "002000001111",
                "000000001111",
                "3333333333..");

            var result = DarkDetails.Reassign(grid, Dark, Colors, 10, 0.08);

            Assert.AreEqual("003000001111", Rows(result.ToGrid())[1]);
            Assert.AreEqual(1, result.RecolouredCells);
            Assert.AreEqual(0, result.LostCells);
            Assert.IsTrue(result.ToMask()[2, 1], "The detail cell is protected from count rounding.");
        }

        [Test]
        public void Reassign_NoOtherColourWithEnoughCells_JoinsTheFillAndIsLost()
        {
            var grid = Grid(
                "0000000000",
                "0020000000");

            var result = DarkDetails.Reassign(grid, Dark, Colors, 10, 0.08);

            Assert.AreEqual("0000000000", Rows(result.ToGrid())[1]);
            Assert.AreEqual(1, result.LostCells);
            Assert.AreEqual(0, result.DetailCells);
        }

        [Test]
        public void Reassign_CandidateTooCloseToTheFill_IsSkipped()
        {
            // With a huge minimum distance no colour differs enough from the fill, so the eye is lost.
            var grid = Grid(
                "000000001111",
                "002000001111",
                "000000001111");

            var result = DarkDetails.Reassign(grid, Dark, Colors, 10, 5.0);

            Assert.AreEqual(1, result.LostCells);
        }

        [Test]
        public void Reassign_DarkColourWithEnoughCells_KeepsItsColourAndProtectsSmallParts()
        {
            // The dark colour has 11 cells: a block of 10 and a separate eye. Nothing is recoloured; only the eye is protected.
            var grid = Grid(
                "0000022222",
                "0200022222",
                "0000000000");

            var result = DarkDetails.Reassign(grid, Dark, Colors, 10, 0.08);

            CollectionAssert.AreEqual(grid, result.ToGrid());
            Assert.AreEqual(1, result.DetailCells);
            Assert.IsTrue(result.ToMask()[1, 1]);
            Assert.IsFalse(result.ToMask()[5, 0]);
        }

        [Test]
        public void Reassign_ColourThatIsNotDark_IsLeftToRounding()
        {
            var grid = Grid(
                "0000000000",
                "0030000000");

            var result = DarkDetails.Reassign(grid, Dark, Colors, 10, 0.08);

            CollectionAssert.AreEqual(grid, result.ToGrid());
            Assert.AreEqual(0, result.DetailCells);
        }
    }
}
