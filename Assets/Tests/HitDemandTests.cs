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

        // D31, D37: a Door adds its hit count, not its length, to its Color.
        [Test]
        public void PerColor_Door_AddsHitCountToItsColor()
        {
            var level = new LevelBuilder()
                .WithCell(0, 0, '.').WithCell(1, 0, '.').WithCell(2, 0, '.')
                .WithDoor(LevelBuilder.A, 0, 0, 3, 1, 7, true)
                .Build();

            var demand = HitDemand.PerColor(level);

            Assert.AreEqual(27 + 7, demand[LevelBuilder.A.Value]);
            Assert.AreEqual(30, demand[LevelBuilder.B.Value]);
        }

        // D35: a Key has Hit Demand 0 and no Color, so it adds to no Color.
        [Test]
        public void PerColor_KeyOnBoard_AddsNothing()
        {
            var without = new LevelBuilder().WithCell(0, 0, '.').Build();
            var with = new LevelBuilder().WithCell(0, 0, '.').WithKey(0, 0).Build();

            CollectionAssert.AreEqual(HitDemand.PerColor(without), HitDemand.PerColor(with));
            Assert.AreEqual(HitDemand.Total(without), HitDemand.Total(with));
        }

        // The board-and-elements overload feeds the level editor's queue generator and live panel.
        [Test]
        public void PerColorBoard_Level001_SameAsLevelOverload()
        {
            var level = Level001();

            CollectionAssert.AreEqual(HitDemand.PerColor(level), HitDemand.PerColor(level.Board, level.Elements, level.Palette.Count));
        }

        [Test]
        public void PerColorBoard_LargerPaletteCount_ZeroForColorsWithoutCubes()
        {
            var level = new LevelBuilder().Build();

            CollectionAssert.AreEqual(new[] { 30, 30, 0 }, HitDemand.PerColor(level.Board, level.Elements, 3));
        }

        // D21: a Hard Pixel adds its hit count N to its Color.
        [Test]
        public void PerColor_HardPixel_AddsHitCountToItsColor()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 11).Build();

            var demand = HitDemand.PerColor(level);

            Assert.AreEqual(29 + 11, demand[LevelBuilder.A.Value]);
            Assert.AreEqual(30, demand[LevelBuilder.B.Value]);
            Assert.AreEqual(70, HitDemand.Total(level));
        }

        // A 3x3 Hard Pixel's demand is its number, not its 9 Cells.
        [Test]
        public void PerColorBoard_MultiCellHardPixel_CountsHitCountOnce()
        {
            var board = new LevelBuilder().WithEmptyBoard().WithCell(0, 0, 'A').Build().Board;
            var elements = new[] { new BoardElement(0, ElementType.HardPixel, LevelBuilder.B, 1, 1, 3, 3, 12) };

            CollectionAssert.AreEqual(new[] { 1, 12 }, HitDemand.PerColor(board, elements, 2));
        }

        // An element whose Color is outside the palette is reported by the validator, not counted.
        [Test]
        public void PerColorBoard_ElementColorOutsidePalette_Ignored()
        {
            var board = new LevelBuilder().Build().Board;
            var elements = new[] { new BoardElement(0, ElementType.HardPixel, new ColorId(5), 0, 0, 1, 1, 4) };

            CollectionAssert.AreEqual(new[] { 30, 30 }, HitDemand.PerColor(board, elements, 2));
        }

        // D21, D38: a Pipe adds its capacity, not its 9 Cells, to its Color.
        [Test]
        public void PerColor_Pipe_AddsCapacityToItsColor()
        {
            var level = new LevelBuilder().WithPipe(LevelBuilder.B, 3, 0, 14).Build();

            var demand = HitDemand.PerColor(level);

            Assert.AreEqual(30, demand[LevelBuilder.A.Value]);
            Assert.AreEqual(30 - 9 + 14, demand[LevelBuilder.B.Value]);
        }

        [Test]
        public void PerColor_UnusedPaletteColor_Zero()
        {
            var level = new LevelBuilder().WithExtraColor("gamma", 'G').Build();

            Assert.AreEqual(0, HitDemand.PerColor(level)[2]);
        }

        // D21, D44: a Snake adds its path length, nest included, to its Color; the Cubes it replaced leave.
        [Test]
        public void PerColor_BentSnake_AddsPathLengthNestIncluded()
        {
            var level = new LevelBuilder().WithSnake(LevelBuilder.B, (0, 0), (0, 1), (1, 1), (2, 1), (2, 2), (2, 3)).Build();

            var demand = HitDemand.PerColor(level);

            Assert.AreEqual(30 - 6, demand[LevelBuilder.A.Value], "the six A Cubes under the path are gone");
            Assert.AreEqual(30 + 6, demand[LevelBuilder.B.Value], "the B Snake adds its six Cells");
            Assert.AreEqual(60, HitDemand.Total(level));
        }

        // D47: each stage's capacity is demand of its own Color, not of the Pipe's first Color.
        [Test]
        public void PerColor_PipeChain_EachStageAddsToItsOwnColor()
        {
            var level = new LevelBuilder()
                .WithPipeChain(0, 0, (LevelBuilder.A, 4), (LevelBuilder.B, 7), (LevelBuilder.A, 2), (LevelBuilder.B, 1))
                .Build();

            var demand = HitDemand.PerColor(level);

            Assert.AreEqual(30 - 9 + 4 + 2, demand[LevelBuilder.A.Value], "the A Cubes under the Pipe are gone");
            Assert.AreEqual(30 + 7 + 1, demand[LevelBuilder.B.Value]);
            Assert.AreEqual(14, level.Elements[0].HitCount);
        }

        // D47: two Pipes of one Color both add to it.
        [Test]
        public void PerColor_TwoPipesOfOneColor_BothAdded()
        {
            var level = new LevelBuilder().WithPipe(LevelBuilder.B, 0, 0, 5).WithPipeChain(0, 3, (LevelBuilder.B, 6)).Build();

            Assert.AreEqual(30 + 11, HitDemand.PerColor(level)[LevelBuilder.B.Value]);
        }
    }
}
