using System;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class IslandCleanupTests
    {
        [Test]
        public void Clean_SingleCell_JoinsItsSurround()
        {
            var result = IslandCleanup.Clean(Grid(
                "0000",
                "0100",
                "0000"), 3);

            CollectionAssert.AreEqual(new[] { "0000", "0000", "0000" }, Rows(result.ToGrid()));
            Assert.AreEqual(1, result.ChangedCells);
            Assert.AreEqual(1, result.NoiseCells);
            Assert.AreEqual(1, result.IslandsMerged);
        }

        [Test]
        public void Clean_SpeckInBackground_BecomesBackground()
        {
            var result = IslandCleanup.Clean(Grid(
                "000..",
                "000..",
                "000.1"), 3);

            Assert.AreEqual("000..", Rows(result.ToGrid())[2]);
            Assert.AreEqual(1, result.SpecksRemoved);
        }

        [Test]
        public void Clean_IslandAtThreshold_Stays()
        {
            var grid = Grid(
                "00000",
                "01110",
                "00000");

            var result = IslandCleanup.Clean(grid, 3);

            CollectionAssert.AreEqual(grid, result.ToGrid());
            Assert.AreEqual(0, result.NoiseCells);
            Assert.AreEqual(0, result.Passes);
        }

        [Test]
        public void Clean_IslandBetweenTwoColours_JoinsTheMajority()
        {
            // Three of the island's four neighbours are colour 0, one is colour 2.
            var result = IslandCleanup.Clean(Grid(
                "0002222",
                "0012222",
                "0002222"), 2);

            Assert.AreEqual("0002222", Rows(result.ToGrid())[1]);
        }

        [Test]
        public void Clean_NoSmallIslandLeft()
        {
            var noise = new int[12, 12];
            var random = new Random(4);
            for (var y = 0; y < 12; y++)
            {
                for (var x = 0; x < 12; x++)
                {
                    noise[x, y] = random.Next(4);
                }
            }

            var result = IslandCleanup.Clean(noise, 4);

            foreach (var component in LabelGrid.Components(result.ToGrid()))
            {
                Assert.GreaterOrEqual(component.Count, 4);
            }
        }

        [Test]
        public void Clean_ProtectedColour_SmallIslandStaysAndIsNotNoise()
        {
            var grid = Grid(
                "0000",
                "0100",
                "0000");

            var result = IslandCleanup.Clean(grid, 3, new[] { false, true });

            CollectionAssert.AreEqual(grid, result.ToGrid());
            Assert.AreEqual(0, result.NoiseCells);
        }

        [Test]
        public void Clean_DoesNotChangeTheInput()
        {
            var grid = Grid("010");
            IslandCleanup.Clean(grid, 2);
            Assert.AreEqual(1, grid[1, 0]);
        }
    }
}
