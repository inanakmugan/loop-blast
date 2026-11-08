using System.Linq;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.Runtime;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The Level Editor's readability warnings (Module 28 follow-ups): an
    /// element warns when the count floor, not its own box, sizes its count,
    /// and names the smallest size that is not floored; a Door warns when its
    /// bar or housing covers a Cell that is not empty, and when its count is
    /// hidden at this Board size.
    /// </summary>
    public sealed class CountFitWarningsTests
    {
        // The game's rule: EffectsConfig defaults, Fredoka's widest digit (50.94 / capLine 63), its digits' drawn height
        // (65.44 / 63) and the count outline's reach (0.3 outline, gradient scale 10, bold weight 0.75), Layout.BoardInnerSize
        // (13.2), the Cube inset (0) and the count ceiling of 4 Cells (Module 30), written out so this class runs
        // without the Runtime views.
        internal static readonly CountFitRule Rule =
            new CountFitRule(
                0.7f, 0.3f, 0.6f, 0.35f, 0.3f, 0.2f, 50.9375f / 63f, 65.4375f / 63f,
                ElementMarks.OutlineReach(0.3f, 10f, 0.75f / 4f) / 63f, 13.2f, 0f, 1.2f, 0.35f, 1.6f, 0.5f, 4);

        private const string Beside = "keep the column beside it empty; the bar covers part of it";
        private const string BesideRow = "keep the row beside it empty; the bar covers part of it";

        // An empty Board with Cubes of colour A at the given Cells.
        private static LevelDraft Board(int width, int height, params (int X, int Y)[] cubes)
        {
            var rows = Enumerable.Range(0, height).Select(_ => new string('.', width).ToCharArray()).ToArray();
            foreach (var (x, y) in cubes)
            {
                rows[y][x] = 'A';
            }

            return Draft(rows.Select(r => new string(r)).ToArray());
        }

        private static int Pipe(LevelDraft draft, int x, int y, int side, int capacity)
        {
            var index = ElementTools.CreatePipe(draft, A, x, y, x + side - 1, y + side - 1);
            ElementTools.SetPipeStageCapacity(draft, index, 0, capacity);
            return index;
        }

        // A Door drawn from the press Cell, where its housing goes, with a one-digit count.
        private static int Door(LevelDraft draft, int pressX, int pressY, int endX, int endY)
        {
            var index = ElementTools.CreateDoor(draft, A, pressX, pressY, endX, endY);
            ElementTools.SetHitCount(draft, index, 5);
            return index;
        }

        // The owner's play test Board, unchanged: every element that reads badly on 40x40, in element order.
        [Test]
        public void For_DevBig40_ListsTheFlooredCountsAndTheDoor()
        {
            var draft = LevelDraft.FromLevel(SimTestHelpers.ShippedLevel("dev_big40"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "Pipe at (34, 34): count does not fit at this board size; use 4x4 or larger",
                    "Hard Pixel at (24, 1): count does not fit at this board size; use 2x2 or larger",
                    "Hard Pixel at (18, 22): count does not fit at this board size; use 2x2 or larger, or 6x2 at the same aspect",
                    "Door at (0, 0): " + Beside,
                    "Door at (0, 0): count is hidden at this board size; the bar length shows progress",
                },
                CountFitWarnings.For(draft, Rule));
        }

        // Every count fits on a small Board: nothing to say.
        [Test]
        public void For_SmallBoard_NoWarnings()
        {
            var draft = Board(8, 8);
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 0, 0, 25);
            Pipe(draft, 4, 4, 3, 120);
            ElementTools.CreateIce(draft, 0, 6, 2, 7, 40);

            CollectionAssert.IsEmpty(CountFitWarnings.For(draft, Rule));
        }

        // Walls and Keys show no count; a Door with empty Cells around it and a shown count is quiet.
        [Test]
        public void For_QuietDoorWallAndKey_NoWarnings()
        {
            var draft = Board(20, 20);
            ElementTools.CreateWall(draft, 5, 5, 5, 5);
            ElementTools.CreateKey(draft, 7, 7);
            Door(draft, 0, 19, 9, 19);

            CollectionAssert.IsEmpty(CountFitWarnings.For(draft, Rule));
        }

        // Decision 4: a Cube in the column the thicker bar overlaps.
        [Test]
        public void For_CubeBesideAVerticalDoor_Warns()
        {
            var draft = Board(20, 20, (1, 4));
            Door(draft, 0, 0, 0, 9);

            Assert.AreEqual("Door at (0, 0): " + Beside, CountFitWarnings.For(draft, Rule).Single());
        }

        // Any element counts, here a Wall beside a horizontal Door, and the line names the row.
        [Test]
        public void For_WallBesideAHorizontalDoor_WarnsAboutTheRow()
        {
            var draft = Board(20, 20);
            Door(draft, 0, 0, 9, 0);
            ElementTools.CreateWall(draft, 3, 1, 3, 1);

            Assert.AreEqual("Door at (0, 0): " + BesideRow, CountFitWarnings.For(draft, Rule).Single());
        }

        // Answer A: stacked Doors are intended, so a parallel Door is not a busy neighbour.
        [Test]
        public void For_StackedParallelDoors_NoWarnings()
        {
            var draft = Board(20, 20);
            Door(draft, 0, 0, 0, 9);
            Door(draft, 1, 0, 1, 9);

            CollectionAssert.IsEmpty(CountFitWarnings.For(draft, Rule));
        }

        // A crossing Door is not parallel, so it still counts.
        [Test]
        public void For_CrossingDoorBeside_Warns()
        {
            var draft = Board(20, 20);
            Door(draft, 0, 0, 0, 9);
            Door(draft, 1, 19, 10, 19);
            Door(draft, 1, 5, 10, 5);

            var lines = CountFitWarnings.For(draft, Rule);

            CollectionAssert.Contains(lines, "Door at (0, 0): " + Beside);
        }

        // Answer B: the Cell past the housing end and the two beside it are checked too.
        [Test]
        public void For_CubeBesideTheCellPastTheHousing_Warns()
        {
            var draft = Board(20, 20, (10, 1));
            Door(draft, 9, 0, 0, 0);

            Assert.AreEqual("Door at (0, 0): " + BesideRow, CountFitWarnings.For(draft, Rule).Single());
        }

        // One Cell further is beyond the housing and stays quiet; so is the far, housing-less end.
        [Test]
        public void For_CubeBeyondTheHousingReach_NoWarning()
        {
            var draft = Board(20, 20, (11, 1), (10, 0));
            Door(draft, 0, 0, 9, 0);

            CollectionAssert.IsEmpty(CountFitWarnings.For(draft, Rule));
        }

        // Decision 4: a two-digit Door count is hidden on Boards over 26 Cells.
        [Test]
        public void For_TwoDigitDoorOn30x30_CountHidden()
        {
            var draft = Board(30, 30);
            var index = Door(draft, 0, 29, 9, 29);
            ElementTools.SetHitCount(draft, index, 20);

            Assert.AreEqual(
                "Door at (0, 29): count is hidden at this board size; the bar length shows progress",
                CountFitWarnings.For(draft, Rule).Single());
        }

        // A square Hard Pixel gets the smallest square; three digits need three Cells across on 40x40.
        [Test]
        public void For_SquareHardPixelThreeDigits_SmallestSquare()
        {
            var draft = Board(40, 40);
            ElementTools.Create(draft, ElementType.HardPixel, A, 10, 10, 11, 11, 120);

            Assert.AreEqual(
                "Hard Pixel at (10, 10): count does not fit at this board size; use 3x3 or larger",
                CountFitWarnings.For(draft, Rule).Single());
        }

        // Third follow-up, answer A: a 1x1 Hard Pixel on 20x20 draws its count at 0.214, above the 0.2 Hard Pixel
        // warning, so it stays quiet though it is below the 0.3 count floor; on 22x22 (0.194) it warns.
        [Test]
        public void For_OneByOneHardPixel_WarnsOnlyBelowTheHardPixelThreshold()
        {
            var quiet = Board(20, 20);
            ElementTools.Create(quiet, ElementType.HardPixel, A, 5, 5, 5, 5, 25);
            var small = Board(22, 22);
            ElementTools.Create(small, ElementType.HardPixel, A, 5, 5, 5, 5, 25);

            CollectionAssert.IsEmpty(CountFitWarnings.For(quiet, Rule));
            Assert.AreEqual(
                "Hard Pixel at (5, 5): count does not fit at this board size; use 2x2 or larger",
                CountFitWarnings.For(small, Rule).Single());
        }

        // Three digits are limited by the width: a 1x1 on 20x20 needs two Cells across, so the square is 2x2.
        [Test]
        public void For_OneByOneHardPixelThreeDigitsOn20x20_Warns()
        {
            var draft = Board(20, 20);
            ElementTools.Create(draft, ElementType.HardPixel, A, 5, 5, 5, 5, 120);

            Assert.AreEqual(
                "Hard Pixel at (5, 5): count does not fit at this board size; use 2x2 or larger",
                CountFitWarnings.For(draft, Rule).Single());
        }

        // A tall Hard Pixel: the smallest square and the shape scaled by a whole factor.
        [Test]
        public void For_TallHardPixel_SquareAndSameAspect()
        {
            var draft = Board(40, 40);
            ElementTools.Create(draft, ElementType.HardPixel, A, 3, 4, 3, 6, 30);

            Assert.AreEqual(
                "Hard Pixel at (3, 4): count does not fit at this board size; use 2x2 or larger, or 2x6 at the same aspect",
                CountFitWarnings.For(draft, Rule).Single());
        }

        // When the scaled shape would leave the Board, only the square is offered.
        [Test]
        public void For_LongHardPixel_AspectOffBoard_SquareOnly()
        {
            var draft = Board(40, 40);
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 29, 0, 30);

            Assert.AreEqual(
                "Hard Pixel at (0, 0): count does not fit at this board size; use 2x2 or larger",
                CountFitWarnings.For(draft, Rule).Single());
        }

        // Decision 7: a 3x3 Pipe on 40x40 is floored (0.297 < 0.3) and needs 4x4.
        [Test]
        public void For_ThreeByThreePipeOn40x40_Warns()
        {
            var draft = Board(40, 40);
            Pipe(draft, 34, 34, 3, 35);

            Assert.AreEqual(
                "Pipe at (34, 34): count does not fit at this board size; use 4x4 or larger",
                CountFitWarnings.For(draft, Rule).Single());
        }

        // The suggested 4x4 is quiet.
        [Test]
        public void For_FourByFourPipeOn40x40_Fits()
        {
            var draft = Board(40, 40);
            Pipe(draft, 34, 34, 4, 35);

            CollectionAssert.IsEmpty(CountFitWarnings.For(draft, Rule));
        }

        // On a huge Board a Pipe needs a bigger side.
        [Test]
        public void For_ThreeByThreePipeOn80x80_BiggerSide()
        {
            var draft = Board(80, 80);
            Pipe(draft, 70, 70, 3, 35);

            Assert.AreEqual(
                "Pipe at (70, 70): count does not fit at this board size; use 7x7 or larger",
                CountFitWarnings.For(draft, Rule).Single());
        }

        // When even the largest Pipe is too small, the warning says so.
        [Test]
        public void For_PipeBeyondEight_SaysEvenEightDoesNotFit()
        {
            var draft = Board(200, 200);
            Pipe(draft, 0, 0, 3, 150);

            Assert.AreEqual(
                "Pipe at (0, 0): count does not fit at this board size; even 8x8 does not fit",
                CountFitWarnings.For(draft, Rule).Single());
        }

        // Ice and Plank grow only their short sides.
        [Test]
        public void For_FlatIceAndNarrowPlank_GrowTheShortSides()
        {
            var draft = Board(40, 40);
            ElementTools.CreateIce(draft, 0, 0, 9, 0, 400);
            ElementTools.CreatePlank(draft, 20, 20, 20, 29, 5);

            CollectionAssert.AreEqual(
                new[]
                {
                    "Ice at (0, 0): count does not fit at this board size; use 10x4 or larger",
                    "Plank at (20, 20): count does not fit at this board size; use 2x10 or larger",
                },
                CountFitWarnings.For(draft, Rule));
        }

        // The warnings use the same Cell size as the game: the Board's longer side decides.
        [Test]
        public void For_WideBoard_LongerSideDecides()
        {
            var narrow = Board(40, 10);
            var square = Board(10, 10);
            ElementTools.Create(narrow, ElementType.HardPixel, A, 0, 0, 0, 0, 5);
            ElementTools.Create(square, ElementType.HardPixel, A, 0, 0, 0, 0, 5);

            Assert.AreEqual(1, CountFitWarnings.For(narrow, Rule).Count);
            CollectionAssert.IsEmpty(CountFitWarnings.For(square, Rule));
        }

        // A size that only fits off the Board is not offered.
        [Test]
        public void For_NoSizeOnTheBoard_SaysSo()
        {
            var draft = Board(200, 1);
            ElementTools.CreateIce(draft, 0, 0, 0, 0, 10);

            Assert.AreEqual(
                "Ice at (0, 0): count does not fit at this board size; no size fits on this board",
                CountFitWarnings.For(draft, Rule).Single());
        }
    }
}
