using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class LabelGridTests
    {
        [Test]
        public void Components_DiagonalCells_AreOneComponent()
        {
            var grid = Grid(
                "0..",
                ".0.",
                "..0");

            var components = LabelGrid.Components(grid);

            Assert.AreEqual(1, components.Count);
            Assert.AreEqual(3, components[0].Count);
        }

        [Test]
        public void Components_ScanOrderOfFirstCell()
        {
            var components = LabelGrid.Components(Grid(
                "11.0",
                "....",
                "2..."));

            Assert.AreEqual(3, components.Count);
            Assert.AreEqual((0, 0), components[0][0]);
            Assert.AreEqual((3, 0), components[1][0]);
            Assert.AreEqual((0, 2), components[2][0]);
        }

        [Test]
        public void NeighbourMajority_CountsEachNeighbourOnce()
        {
            var grid = Grid(
                "111",
                "202",
                "222");

            Assert.AreEqual(2, LabelGrid.NeighbourMajority(grid, LabelGrid.ComponentAt(grid, 1, 1), 0));
        }

        [Test]
        public void NeighbourMajority_Tie_LargerColourThenLowerIndex()
        {
            var tieBySize = Grid(
                "222",
                ".0.",
                ".1.");
            Assert.AreEqual(2, LabelGrid.NeighbourMajority(tieBySize, LabelGrid.ComponentAt(tieBySize, 1, 1), 0));

            var tieByIndex = Grid(
                ".1.",
                ".03",
                "...");
            Assert.AreEqual(1, LabelGrid.NeighbourMajority(tieByIndex, LabelGrid.ComponentAt(tieByIndex, 1, 1), 0));
        }

        [Test]
        public void NeighbourNearest_TakesTheColourNearestInOkLab()
        {
            var grid = Grid(
                "111",
                "202",
                "222");
            var labs = new[] { ColorSpace.ToOkLab("#8D6E63"), ColorSpace.ToOkLab("#E53935"), ColorSpace.ToOkLab("#FDD835") };

            // One red neighbour against three yellow ones: brown is nearer red.
            Assert.AreEqual(1, LabelGrid.NeighbourNearest(grid, LabelGrid.ComponentAt(grid, 1, 1), 0, labs, labs[0]));
            Assert.AreEqual(2, LabelGrid.NeighbourMajority(grid, LabelGrid.ComponentAt(grid, 1, 1), 0));
        }

        [Test]
        public void NeighbourNearest_EqualColours_MoreTouchingCellsWins()
        {
            var grid = Grid(
                "111",
                "202",
                "222");
            var same = ColorSpace.ToOkLab("#E53935");

            Assert.AreEqual(2, LabelGrid.NeighbourNearest(grid, LabelGrid.ComponentAt(grid, 1, 1), 0, new[] { same, same, same }, same));
        }

        [Test]
        public void NeighbourNearest_OnlyBackground_IsBackground()
        {
            var grid = Grid("...", ".0.", "...");
            Assert.AreEqual(LabelGrid.Background, LabelGrid.NeighbourNearest(grid, LabelGrid.ComponentAt(grid, 1, 1), 0, new[] { default(OkLabColor) }, default));
        }

        [Test]
        public void NeighbourMajority_OnlyBackground_IsBackground()
        {
            var grid = Grid(
                "...",
                ".0.",
                "...");
            Assert.AreEqual(LabelGrid.Background, LabelGrid.NeighbourMajority(grid, LabelGrid.ComponentAt(grid, 1, 1), 0));
        }
    }
}
