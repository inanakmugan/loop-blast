using LoopBlast.Core;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>The count fit, icon size and Door size rules of Module 28 and its follow-ups (<see cref="ElementMarks"/>, <see cref="CountFitRule"/>).</summary>
    public sealed class ElementMarksTests
    {
        private const float Tolerance = 1e-4f;

        // Fredoka Bold's widest digit is about 0.81 of its digit height; the rule takes it as an input.
        private const float Advance = 0.8f;
        private const float WidthFraction = 0.7f;
        private const float HeightFraction = 0.3f;
        private const float Floor = 0.3f;

        // Fredoka's measured widest digit ('2', advance 50.94 against capLine 63).
        private const float FredokaAdvance = 50.9375f / 63f;

        private static float Fit(float width, float height, int digits, float floor = 0f) =>
            ElementMarks.CountHeight(width, height, digits, Advance, WidthFraction, HeightFraction, floor);

        // Fredoka's digits from the highest top (8, 63.45) to the lowest bottom (-1.98), against capLine 63.
        private const float FredokaInk = 65.4375f / 63f;

        // The count outline's reach on each side: 0.3 outline, gradient scale 10, bold weight 0.75 (TMP's ratio 0.9).
        private static readonly float FredokaOutline = ElementMarks.OutlineReach(0.3f, 10f, 0.75f / 4f) / 63f;

        // The game's rule with the EffectsConfig defaults of the third follow-up.
        private static CountFitRule GameRule() =>
            new CountFitRule(
                WidthFraction, HeightFraction, 0.6f, 0.35f, Floor, 0.2f, FredokaAdvance, FredokaInk, FredokaOutline,
                Layout.BoardInnerSize, 1f - Layout.CubeFillFraction, 1.2f, 0.35f, 1.6f, 0.5f, 4);

        private static float Cell(int side) => GameRule().CellSize(side, side);

        // Module 28 section 1: a one-digit count is limited by the height of its box.
        [Test]
        public void CountHeight_OneDigit_LimitedByTheHeight()
        {
            Assert.AreEqual(0.3f * 2f, Fit(2f, 2f, 1), Tolerance);
        }

        // Module 28 section 1: a three-digit count is limited by the width of its box.
        [Test]
        public void CountHeight_ThreeDigits_LimitedByTheWidth()
        {
            Assert.AreEqual(0.7f * 2f / (3 * Advance), Fit(2f, 2f, 3), Tolerance);
            Assert.Less(Fit(2f, 2f, 3), 0.3f * 2f);
        }

        // Two digits on a wide box are limited by the height, on a narrow one by the width.
        [Test]
        public void CountHeight_TwoDigits_WhicheverSideLimitsFirst()
        {
            Assert.AreEqual(0.3f * 1f, Fit(4f, 1f, 2), Tolerance, "a 4x1 box");
            Assert.AreEqual(0.7f * 1f / (2 * Advance), Fit(1f, 4f, 2), Tolerance, "a 1x4 box");
        }

        // Module 28 section 1: the floor decides for a small box on a 40x40 Board; at the floor the count overflows.
        [Test]
        public void CountHeight_OneByOneOn40x40_FloorWins()
        {
            var cell = Layout.CellSize(40, 40);

            var height = Fit(cell, cell, 2, Floor);

            Assert.Less(0.3f * cell, Floor);
            Assert.AreEqual(Floor, height, Tolerance);
        }

        // The box rule wins over the floor once the element is big enough.
        [Test]
        public void CountHeight_BigElement_BoxRuleAboveTheFloor()
        {
            var side = 3f * Layout.CellSize(16, 16);

            Assert.AreEqual(0.3f * side, Fit(side, side, 2, Floor), Tolerance);
            Assert.Greater(0.3f * side, Floor);
        }

        // Module 28: the result is the same on every screen aspect, because the Board keeps its world size (D61)
        // and the rule reads world units only.
        [Test]
        public void CountHeight_EveryAspect_SameShareOfTheBoard()
        {
            var tall = ScreenLayout.Compute(new Vector2(1080f, 2400f), new Rect(0f, 0f, 1080f, 2400f));
            var reference = ScreenLayout.Compute(new Vector2(1080f, 1920f), new Rect(0f, 0f, 1080f, 1920f));
            var wide = ScreenLayout.Compute(new Vector2(1536f, 2048f), new Rect(0f, 0f, 1536f, 2048f));

            foreach (var layout in new[] { tall, wide })
            {
                Assert.AreEqual(reference.BoardBlock.width, layout.BoardBlock.width, Tolerance);
                Assert.AreEqual(reference.BoardBlock.height, layout.BoardBlock.height, Tolerance);
            }
        }

        // A non-positive digit count fits like one digit.
        [Test]
        public void CountHeight_ZeroDigits_FitsLikeOne()
        {
            Assert.AreEqual(Fit(1f, 1f, 1), Fit(1f, 1f, 0), Tolerance);
        }

        // Module 28 section 2: above the floor an icon is a multiple of the Cell.
        [Test]
        public void IconSize_LargeCell_CellMultiple()
        {
            Assert.AreEqual(1.5f * 0.8f, ElementMarks.IconSize(0.8f, 1.5f, 1f), Tolerance);
        }

        // Module 28 section 2: below it, the floor (a Key on a 40x40 Board is 1 world unit, three Cells).
        [Test]
        public void IconSize_SmallCell_Floor()
        {
            Assert.AreEqual(1f, ElementMarks.IconSize(Layout.CellSize(40, 40), 1.5f, 1f), Tolerance);
        }

        // At the threshold both rules agree.
        [Test]
        public void IconSize_AtTheThreshold_Equal()
        {
            Assert.AreEqual(0.6f, ElementMarks.IconSize(0.6f, 1f, 0.6f), Tolerance);
        }

        // The editor's warnings and the game's counts use one Cell size (Module 28 follow-up).
        [TestCase(16, 16)]
        [TestCase(20, 20)]
        [TestCase(40, 40)]
        [TestCase(20, 24)]
        [TestCase(30, 12)]
        public void CountFitRule_CellSize_MatchesTheGame(int width, int height)
        {
            Assert.AreEqual(Layout.CellSize(width, height), GameRule().CellSize(width, height), Tolerance);
        }

        // Third follow-up: a Hard Pixel's outlined count uses 0.35 of its height and 0.6 of its width, without a floor.
        [TestCase(16, 1, 0.2670f)]
        [TestCase(16, 2, 0.2670f)]
        [TestCase(20, 1, 0.2136f)]
        [TestCase(20, 2, 0.2136f)]
        public void Height_OneByOneHardPixel_ScalesWithTheCell(int board, int digits, float expected)
        {
            Assert.AreEqual(expected, GameRule().Height(ElementType.HardPixel, 1, 1, digits, Cell(board)), 1e-3f);
            Assert.IsFalse(GameRule().FloorDecides(ElementType.HardPixel, 1, 1, digits, Cell(board)), "at or above the 0.2 warning");
        }

        // On 40x40 a 1x1 Hard Pixel's count stays proportional (no floor), below 0.2, so the editor warns.
        [Test]
        public void Height_OneByOneHardPixelOn40x40_ProportionalAndWarns()
        {
            var rule = GameRule();

            Assert.AreEqual(0.1068f, rule.Height(ElementType.HardPixel, 1, 1, 2, Cell(40)), 1e-3f);
            Assert.IsTrue(rule.FloorDecides(ElementType.HardPixel, 1, 1, 2, Cell(40)));
        }

        // A 3x3 Hard Pixel on 40x40: one, two and three digits, all above the warning.
        [TestCase(1, 0.3204f)]
        [TestCase(2, 0.3204f)]
        [TestCase(3, 0.2406f)]
        public void Height_ThreeByThreeHardPixelOn40x40_BoxRule(int digits, float expected)
        {
            Assert.AreEqual(expected, GameRule().Height(ElementType.HardPixel, 3, 3, digits, Cell(40)), 1e-3f);
            Assert.IsFalse(GameRule().FloorDecides(ElementType.HardPixel, 3, 3, digits, Cell(40)));
        }

        // Third follow-up: the outlined count, drawn digits and outline included, never reaches past its Hard Pixel.
        [Test]
        public void Height_HardPixel_OutlinedCountInsideTheElement([Values(16, 20, 40, 80)] int board, [Values(1, 2, 3)] int digits)
        {
            var rule = GameRule();
            var cell = Cell(board);
            foreach (var (w, h) in new[] { (1, 1), (3, 3), (3, 1), (1, 3), (6, 2) })
            {
                var height = rule.Height(ElementType.HardPixel, w, h, digits, cell);

                Assert.LessOrEqual(height * rule.TextHeightPerHeight(ElementType.HardPixel), 0.35f * h * cell + Tolerance, $"{w}x{h} height");
                Assert.LessOrEqual(height * rule.TextWidthPerHeight(ElementType.HardPixel, digits), 0.6f * w * cell + Tolerance, $"{w}x{h} width");
            }
        }

        // The other counts keep the digit-height fit and the floor: the outline only enters the Hard Pixel rule.
        [Test]
        public void TextSize_OtherTypes_DigitsOnly()
        {
            var rule = GameRule();

            Assert.AreEqual(1f, rule.TextHeightPerHeight(ElementType.Ice), Tolerance);
            Assert.AreEqual(2f * FredokaAdvance, rule.TextWidthPerHeight(ElementType.Pipe, 2), Tolerance);
            Assert.AreEqual(Floor, rule.FloorFor(ElementType.Plank), Tolerance);
            Assert.AreEqual(0f, rule.FloorFor(ElementType.HardPixel), Tolerance);
            Assert.AreEqual(0.2f, rule.WarnMinFor(ElementType.HardPixel), Tolerance);
        }

        // TMP centres an outline on the glyph edge: half of width x ratio x gradient scale lies outside. Fredoka's count
        // outline (0.3, scale 10, bold weight 0.75) reaches 1.35 font units, 0.021 of the digit height.
        [Test]
        public void OutlineReach_CountOutline_HalfTheShaderWidth()
        {
            Assert.AreEqual(1.35f, ElementMarks.OutlineReach(0.3f, 10f, 0.75f / 4f), Tolerance);
            Assert.AreEqual(0.5f * 1f * 9f / 11.875f * 10f, ElementMarks.OutlineReach(1f, 10f, 0.75f / 4f), Tolerance, "a thick outline lowers the ratio");
            Assert.AreEqual(0f, ElementMarks.OutlineReach(0f, 10f, 0f), Tolerance);
        }

        // A 3x3 Pipe keeps 0.3 x 0.7: fine on 20x20, floored (0.297 < 0.3) on 40x40.
        [Test]
        public void Height_ThreeByThreePipe_FlooredOnlyOn40x40()
        {
            var rule = GameRule();

            Assert.AreEqual(0.594f, rule.Height(ElementType.Pipe, 3, 3, 2, Cell(20)), 1e-3f);
            Assert.IsFalse(rule.FloorDecides(ElementType.Pipe, 3, 3, 2, Cell(20)));
            Assert.AreEqual(Floor, rule.Height(ElementType.Pipe, 3, 3, 2, Cell(40)), Tolerance);
            Assert.IsTrue(rule.FloorDecides(ElementType.Pipe, 3, 3, 2, Cell(40)));
        }

        // A 10x10 Ice on 20x20 keeps the Module 28 fractions for its box, but since Module 30 the count is no taller
        // than on a 4x4 Ice of the same Board: 0.3 x 4 Cells for two digits, the width fit for three.
        [Test]
        public void Height_TenByTenIceOn20x20_BoxFitUnchangedCountCappedAtTheFourCellSize()
        {
            var rule = GameRule();

            Assert.AreEqual(1.98f, rule.FittedHeight(ElementType.Ice, 10, 10, 2, Cell(20)), 1e-3f);
            Assert.AreEqual(1.9047f, rule.FittedHeight(ElementType.Ice, 10, 10, 3, Cell(20)), 1e-3f);
            Assert.AreEqual(0.3f * 4f * Cell(20), rule.Height(ElementType.Ice, 10, 10, 2, Cell(20)), 1e-3f);
            Assert.AreEqual(0.7f * 4f * Cell(20) / (3f * FredokaAdvance), rule.Height(ElementType.Ice, 10, 10, 3, Cell(20)), 1e-3f);
        }

        // Module 30 count ceiling: the 8x8 and 5x5 Pipes of dev_pipe_sizes get the 4-Cell size; the 3x3 Pipe keeps its own.
        [Test]
        public void Height_DevPipeSizesPipes_BigOnesGetTheFourCellSize()
        {
            var level = SimTestHelpers.DevPipeSizes();
            var cell = GameRule().CellSize(level.Board.Width, level.Board.Height);
            var sides = new System.Collections.Generic.List<int>();
            foreach (var element in level.Elements)
            {
                if (element.Type != ElementType.Pipe)
                {
                    continue;
                }

                var digits = ElementMarks.DigitCount(element.HitCount);
                var height = GameRule().Height(ElementType.Pipe, element.Width, element.Height, digits, cell);
                var ceiling = GameRule().CeilingHeight(ElementType.Pipe, digits, cell);
                var own = System.Math.Max(GameRule().FittedHeight(ElementType.Pipe, element.Width, element.Height, digits, cell), Floor);
                sides.Add(element.Width);
                if (element.Width > 4)
                {
                    Assert.AreEqual(ceiling, height, Tolerance, $"{element.Width}x{element.Height} Pipe");
                    Assert.Less(height, own, $"{element.Width}x{element.Height} Pipe is smaller than before");
                }
                else
                {
                    Assert.AreEqual(own, height, Tolerance, $"{element.Width}x{element.Height} Pipe unchanged");
                }
            }

            CollectionAssert.AreEquivalent(new[] { 8, 5, 3 }, sides, "dev_pipe_sizes holds Pipes of 8, 5 and 3");
        }

        // Module 30: a 6x6 Pipe on a LevelBuilder Board (6 x 10) gets the 4-Cell size too.
        [Test]
        public void Height_SixBySixPipeOnLevelBuilderBoard_GetsTheFourCellSize()
        {
            var level = new LevelBuilder().WithPipe(LevelBuilder.A, 0, 0, 23, 6, 6).Build();
            var pipe = level.Elements[0];
            var cell = GameRule().CellSize(level.Board.Width, level.Board.Height);

            var height = GameRule().Height(ElementType.Pipe, pipe.Width, pipe.Height, 2, cell);

            Assert.AreEqual(GameRule().CeilingHeight(ElementType.Pipe, 2, cell), height, Tolerance);
            Assert.AreEqual(GameRule().Height(ElementType.Pipe, 4, 4, 2, cell), height, Tolerance);
            Assert.Less(height, GameRule().FittedHeight(ElementType.Pipe, 6, 6, 2, cell));
        }

        // Module 30: small elements keep their size; the ceiling binds only above 4 Cells.
        [TestCase(ElementType.HardPixel, 1, 1)]
        [TestCase(ElementType.HardPixel, 2, 2)]
        [TestCase(ElementType.HardPixel, 3, 3)]
        [TestCase(ElementType.HardPixel, 6, 2)]
        [TestCase(ElementType.Pipe, 3, 3)]
        [TestCase(ElementType.Pipe, 4, 4)]
        [TestCase(ElementType.Ice, 2, 3)]
        [TestCase(ElementType.Plank, 4, 2)]
        public void Height_SmallElement_UnchangedByTheCeiling(ElementType type, int width, int height)
        {
            var rule = GameRule();
            foreach (var board in new[] { 16, 20, 40 })
            {
                for (var digits = 1; digits <= 2; digits++)
                {
                    var own = System.Math.Max(rule.FittedHeight(type, width, height, digits, Cell(board)), rule.FloorFor(type));
                    Assert.AreEqual(own, rule.Height(type, width, height, digits, Cell(board)), Tolerance, $"{board}x{board}, {digits} digits");
                }
            }
        }

        // Module 30: a Door housing's count never exceeds the Ice, Plank and Pipe ceiling (it does not bind today).
        [Test]
        public void DoorCountHeight_EveryBoard_NoTallerThanTheCeiling([Values(10, 16, 20, 40)] int board, [Values(1, 2, 3)] int digits)
        {
            var rule = GameRule();

            Assert.LessOrEqual(rule.DoorCountHeight(Cell(board), digits), rule.CeilingHeight(ElementType.Pipe, digits, Cell(board)) + Tolerance);
        }

        // The editor's suggested sizes use the same test: the fewest Cells that are not floored.
        [Test]
        public void MinCells_On40x40_PerType()
        {
            var rule = GameRule();
            var cell = Cell(40);

            Assert.AreEqual(2, rule.MinCellsTall(ElementType.HardPixel, cell));
            Assert.AreEqual(2, rule.MinCellsWide(ElementType.HardPixel, cell, 2));
            Assert.AreEqual(3, rule.MinCellsWide(ElementType.HardPixel, cell, 3));
            Assert.AreEqual(4, rule.MinCellsTall(ElementType.Pipe, cell));
            Assert.AreEqual(3, rule.MinCellsWide(ElementType.Pipe, cell, 2));
            Assert.IsFalse(rule.FloorDecides(ElementType.Pipe, 4, 4, 2, cell), "the suggested 4x4 is not floored");
        }

        // A count that already fits in one Cell needs one.
        [Test]
        public void MinCells_LargeCell_One()
        {
            var rule = GameRule();

            Assert.AreEqual(1, rule.MinCellsTall(ElementType.HardPixel, 2f));
            Assert.AreEqual(1, rule.MinCellsWide(ElementType.HardPixel, 2f, 2));
        }

        // Decision 1: the bar is 1.2 Cells, never below 0.35 world; decision 2: the housing is 1.6 bars.
        [TestCase(16, 0.99f)]
        [TestCase(20, 0.792f)]
        [TestCase(40, 0.396f)]
        [TestCase(60, 0.35f)]
        public void DoorSizes_BarAndHousing(int board, float bar)
        {
            var rule = GameRule();

            Assert.AreEqual(bar, rule.DoorBarThickness(Cell(board)), 1e-3f);
            Assert.AreEqual(1.6f * bar, rule.DoorHousingSide(Cell(board)), 1e-3f);
        }

        // Decision 3: the count fills the housing's face, as tall as it allows for one digit.
        [Test]
        public void DoorCountHeight_On20x20_FitsTheFace()
        {
            var rule = GameRule();
            var face = 0.5f * rule.DoorHousingSide(Cell(20));

            Assert.AreEqual(face, rule.DoorCountHeight(Cell(20), 1), Tolerance);
            Assert.AreEqual(face / (2 * FredokaAdvance), rule.DoorCountHeight(Cell(20), 2), Tolerance);
        }

        // Decision 3: a count is shown on Boards up to 42 Cells for one digit, 26 for two and 17 for three.
        [TestCase(42, 1, true)]
        [TestCase(43, 1, false)]
        [TestCase(26, 2, true)]
        [TestCase(27, 2, false)]
        [TestCase(17, 3, true)]
        [TestCase(18, 3, false)]
        public void IsDoorCountShown_BoardSize(int board, int digits, bool isShown)
        {
            Assert.AreEqual(isShown, GameRule().IsDoorCountShown(Cell(board), digits));
        }

        [TestCase(0, 1)]
        [TestCase(9, 1)]
        [TestCase(10, 2)]
        [TestCase(99, 2)]
        [TestCase(100, 3)]
        [TestCase(110, 3)]
        [TestCase(-5, 2)]
        public void DigitCount_Value_DecimalDigits(int value, int digits)
        {
            Assert.AreEqual(digits, ElementMarks.DigitCount(value));
        }
    }
}
