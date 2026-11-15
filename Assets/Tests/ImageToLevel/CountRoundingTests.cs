using System;
using LoopBlast.Core;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class CountRoundingTests
    {
        [Test]
        public void Round_EveryCount_IsAMultipleOfTen()
        {
            var grid = new int[17, 13];
            var random = new Random(9);
            for (var y = 0; y < 13; y++)
            {
                for (var x = 0; x < 17; x++)
                {
                    grid[x, y] = random.Next(5) - 1;
                }
            }

            var result = CountRounding.Round(grid, 4, 10);

            foreach (var count in result.FinalCounts)
            {
                Assert.AreEqual(0, count % LevelValidator.AmmoUnit);
            }
        }

        [Test]
        public void Round_TakesCornersFromOppositeSides()
        {
            // 12 cells of colour 0: a 4x3 block. Two must go: a corner, then the corner farthest from it. Never one side only.
            var result = CountRounding.Round(Grid(
                "......",
                ".0000.",
                ".0000.",
                ".0000.",
                "......"), 1, 10);

            CollectionAssert.AreEqual(new[] { "......", "..000.", ".0000.", ".000..", "......" }, Rows(result.ToGrid()));
            Assert.AreEqual(2, result.RemovedPerColor[0]);
            Assert.AreEqual(10, result.FinalCounts[0]);
        }

        [Test]
        public void Round_ThinLine_ShortensFromBothEnds()
        {
            var result = CountRounding.Round(Grid("000000000000"), 1, 10);

            CollectionAssert.AreEqual(new[] { ".0000000000." }, Rows(result.ToGrid()));
        }

        [Test]
        public void Round_FourCellsOffASquare_OnePerCorner()
        {
            // 8x8 = 64 cells, four to go: the four corners, not a notch on one side.
            var rows = new string[8];
            for (var y = 0; y < 8; y++)
            {
                rows[y] = "00000000";
            }

            var grid = CountRounding.Round(Grid(rows), 1, 10).ToGrid();

            Assert.AreEqual(-1, grid[0, 0]);
            Assert.AreEqual(-1, grid[7, 0]);
            Assert.AreEqual(-1, grid[0, 7]);
            Assert.AreEqual(-1, grid[7, 7]);
        }

        [Test]
        public void Round_TipBeforeCorner()
        {
            // A 5x2 block with a one-cell tip on top: 11 cells, the tip goes.
            var result = CountRounding.Round(Grid(
                "..0..",
                "00000",
                "00000"), 1, 10);

            Assert.AreEqual(".....", Rows(result.ToGrid())[0]);
        }

        [Test]
        public void Round_ProtectedCells_AreSpared()
        {
            // The two ends are protected details: the cell goes from the unprotected ones.
            var protectedCells = new bool[11, 1];
            protectedCells[0, 0] = true;
            protectedCells[10, 0] = true;

            var grid = CountRounding.Round(Grid("00000000000"), 1, 10, protectedCells).ToGrid();

            Assert.AreEqual(0, grid[0, 0]);
            Assert.AreEqual(0, grid[10, 0]);
        }

        [Test]
        public void Round_SmallColour_MergesIntoItsNeighbour()
        {
            // Colour 1 has 3 cells inside colour 0 (27 cells): it joins colour 0, which then has 30.
            var result = CountRounding.Round(Grid(
                "000000",
                "001100",
                "000100",
                "000000",
                "000000"), 2, 10);

            Assert.AreEqual(3, result.MergedPerColor[1]);
            Assert.AreEqual(30, result.FinalCounts[0]);
            Assert.AreEqual(0, result.RemovedPerColor[0]);
            CollectionAssert.AreEqual(new[] { 1 }, result.DroppedColors);
        }

        [Test]
        public void Round_SmallColourWithColours_JoinsTheNearestNeighbourNotTheMajority()
        {
            // The mast (2, three cells) touches eight cells of sail (0) and two of flag (1). By majority it would join the
            // sail; in OKLab brown is nearer red than yellow, so it joins the flag.
            var grid = Grid(
                "0000021111",
                "0000021111",
                "0000020000",
                "0000000000");
            var labs = new[] { ColorSpace.ToOkLab(Yellow), ColorSpace.ToOkLab(Red), ColorSpace.ToOkLab("#8D6E63") };

            var byColour = CountRounding.Round(grid, 3, 4, null, labs);
            var byMajority = CountRounding.Round(grid, 3, 4);

            Assert.AreEqual(0, byColour.FinalCounts[2]);
            Assert.AreEqual(3, byColour.MergedPerColor[2]);
            Assert.AreEqual(1, byColour.MergedInto[2]);
            Assert.AreEqual(0, byMajority.MergedInto[2]);
        }

        [Test]
        public void Round_AlreadyMultiples_ChangesNothing()
        {
            var grid = Grid(
                "0000011111",
                "0000011111");

            var result = CountRounding.Round(grid, 2, 10);

            CollectionAssert.AreEqual(grid, result.ToGrid());
            Assert.AreEqual(0, result.RemovedTotal);
        }

        [Test]
        public void Round_SmallColourAlone_BecomesBackground()
        {
            var result = CountRounding.Round(Grid(
                "1..",
                "...",
                "..."), 2, 10);

            Assert.AreEqual(".", Rows(result.ToGrid())[0].Substring(0, 1));
            CollectionAssert.AreEqual(new[] { 0, 1 }, result.DroppedColors);
        }
    }
}
