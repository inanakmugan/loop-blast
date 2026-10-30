using System;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The Level Editor's element value (Module 10).</summary>
    public sealed class DraftElementTests
    {
        private static readonly DraftElement Sample = new DraftElement(ElementType.HardPixel, 1, 2, 3, 3, 1, 6);

        [Test]
        public void Contains_InsideAndOutsideTheRectangle()
        {
            Assert.IsTrue(Sample.Contains(4, 3));
            Assert.IsFalse(Sample.Contains(5, 3));
            Assert.IsFalse(Sample.Contains(2, 4));
        }

        [Test]
        public void WithCopies_ChangeOneFieldOnly()
        {
            Assert.IsTrue(Sample.WithColor(2).ContentEquals(new DraftElement(ElementType.HardPixel, 2, 2, 3, 3, 1, 6)));
            Assert.IsTrue(Sample.WithHitCount(9).ContentEquals(new DraftElement(ElementType.HardPixel, 1, 2, 3, 3, 1, 9)));
            Assert.IsTrue(Sample.WithPosition(0, 0).ContentEquals(new DraftElement(ElementType.HardPixel, 1, 0, 0, 3, 1, 6)));
        }

        // Module 13: every copy keeps a Door's housing end; only WithHousingFlipped changes it.
        [Test]
        public void WithCopies_Door_KeepHousingEnd()
        {
            var door = new DraftElement(ElementType.Door, 1, 2, 3, 4, 1, 8, true);

            Assert.IsTrue(door.WithColor(2).HousingAtStart);
            Assert.IsTrue(door.WithHitCount(5).HousingAtStart);
            Assert.IsTrue(door.WithPosition(0, 0).HousingAtStart);
            Assert.IsFalse(door.WithHousingFlipped().HousingAtStart);
            Assert.IsFalse(door.ContentEquals(door.WithHousingFlipped()));
            Assert.IsTrue(door.WithHousingFlipped().WithHousingFlipped().ContentEquals(door));
        }

        [Test]
        public void ContentEquals_DifferentSize_False()
        {
            Assert.IsFalse(Sample.ContentEquals(new DraftElement(ElementType.HardPixel, 1, 2, 3, 2, 1, 6)));
            Assert.IsFalse(Sample.ContentEquals(null));
        }

        // An L-shaped Snake: head (3, 1), down to (3, 2), left to the nest (1, 2).
        private static readonly DraftElement LSnake = DraftElement.Snake(2, new[] { (3, 1), (3, 2), (2, 2), (1, 2) });

        // D44: the path is the source of truth; the rectangle is its bounding rectangle and no hit count is stored.
        [Test]
        public void Snake_Path_BoundingRectangleNoHitCountCellsInPathOrder()
        {
            Assert.AreEqual(ElementType.Snake, LSnake.Type);
            Assert.AreEqual((1, 1, 3, 2), (LSnake.X, LSnake.Y, LSnake.Width, LSnake.Height));
            Assert.AreEqual(0, LSnake.HitCount);
            Assert.IsTrue(LSnake.HasColor);
            Assert.IsFalse(LSnake.HasHitCount);
            CollectionAssert.AreEqual(new[] { (3, 1), (3, 2), (2, 2), (1, 2) }, LSnake.Cells);
            Assert.Throws<System.InvalidOperationException>(() => LSnake.WithHitCount(4));
            Assert.Throws<System.ArgumentException>(() => new DraftElement(ElementType.Snake, 0, 0, 0, 1, 1, 0));
        }

        [Test]
        public void Contains_Snake_PathCellsOnly()
        {
            Assert.IsTrue(LSnake.Contains(2, 2));
            Assert.IsFalse(LSnake.Contains(1, 1), "inside the rectangle, off the path");
        }

        // Module 11 moves and pastes: the path travels with the position; colour edits keep it.
        [Test]
        public void WithPositionAndColor_Snake_PathMovesAndIsKept()
        {
            var moved = LSnake.WithPosition(4, 0);

            CollectionAssert.AreEqual(new[] { (6, 0), (6, 1), (5, 1), (4, 1) }, moved.Path);
            Assert.AreEqual((4, 0), (moved.X, moved.Y));
            CollectionAssert.AreEqual(LSnake.Path, LSnake.WithColor(0).Path);
            Assert.AreEqual(0, LSnake.WithColor(0).ColorIndex);
        }

        // D44 editor: Reverse swaps head and nest; twice gives the same Snake.
        [Test]
        public void Reversed_Snake_HeadAndNestSwapped()
        {
            var reversed = LSnake.Reversed();

            CollectionAssert.AreEqual(new[] { (1, 2), (2, 2), (3, 2), (3, 1) }, reversed.Path);
            Assert.IsFalse(reversed.ContentEquals(LSnake), "the path is compared in order");
            Assert.IsTrue(reversed.Reversed().ContentEquals(LSnake));
            Assert.Throws<System.InvalidOperationException>(() => Sample.Reversed());
        }

        // Mirroring moves every Cell; the head stays the head.
        [Test]
        public void Mirrored_Snake_EveryCellMirroredHeadStaysFirst()
        {
            CollectionAssert.AreEqual(new[] { (1, 1), (1, 2), (2, 2), (3, 2) }, LSnake.MirroredHorizontal(5).Path);
            CollectionAssert.AreEqual(new[] { (3, 2), (3, 1), (2, 1), (1, 1) }, LSnake.MirroredVertical(4).Path);
        }

        // The anchor (top-most, then left-most Cell) names a Snake by Cell and survives a Reverse.
        [Test]
        public void Anchor_SnakeAndRectangle_TopLeftMostCell()
        {
            Assert.AreEqual((3, 1), LSnake.Anchor);
            Assert.AreEqual((3, 1), LSnake.Reversed().Anchor);
            Assert.AreEqual((Sample.X, Sample.Y), Sample.Anchor);
        }

        private static readonly DraftElement Chain = DraftElement.Pipe(
            1, 2, 3, 3, new[] { new DraftPipeStage(2, 10), new DraftPipeStage(0, 20), new DraftPipeStage(2, 5) });

        // D47: a chain's ColorIndex is its first stage and its HitCount the total.
        [Test]
        public void Pipe_Chain_ColorIndexFirstStageHitCountTotal()
        {
            Assert.AreEqual(ElementType.Pipe, Chain.Type);
            Assert.AreEqual(2, Chain.ColorIndex);
            Assert.AreEqual(35, Chain.HitCount);
            Assert.AreEqual(3, Chain.Stages.Count);
            Assert.IsTrue(Chain.UsesColor(0));
            Assert.IsFalse(Chain.UsesColor(1));
        }

        // D47: a Pipe from the rectangle constructor is a chain of one; other types have none.
        [Test]
        public void Constructor_PipeOneStageOthersNone()
        {
            var pipe = new DraftElement(ElementType.Pipe, 1, 0, 0, 3, 3, 10);

            Assert.AreEqual(1, pipe.Stages.Count);
            Assert.IsTrue(pipe.Stages[0].ContentEquals(new DraftPipeStage(1, 10)));
            Assert.AreEqual(0, Sample.Stages.Count);
        }

        // D47: moves and mirrors keep the stages; WithColor changes the first stage.
        [Test]
        public void Chain_MoveMirrorAndWithColor_KeepStages()
        {
            Assert.IsTrue(Chain.WithPosition(0, 0).ContentEquals(DraftElement.Pipe(0, 0, 3, 3, Chain.Stages)));
            Assert.AreEqual(3, Chain.MirroredHorizontal(10).Stages.Count);
            Assert.AreEqual(3, Chain.MirroredVertical(10).Stages.Count);
            var recolored = Chain.WithColor(1);
            Assert.AreEqual(1, recolored.Stages[0].ColorIndex);
            Assert.AreEqual(0, recolored.Stages[1].ColorIndex);
            Assert.AreEqual(35, recolored.HitCount);
        }

        // D47: a chain's capacity is set per stage; a one-stage Pipe's hit count is its capacity.
        [Test]
        public void WithHitCount_ChainThrowsOneStageSetsCapacity()
        {
            Assert.Throws<InvalidOperationException>(() => Chain.WithHitCount(5));
            var pipe = new DraftElement(ElementType.Pipe, 1, 0, 0, 3, 3, 10).WithHitCount(7);
            Assert.IsTrue(pipe.Stages[0].ContentEquals(new DraftPipeStage(1, 7)));
        }

        // D47: palette renumbering maps every stage's Color.
        [Test]
        public void Renumbered_Chain_EveryStageMapped()
        {
            var renumbered = Chain.Renumbered(new[] { 1, 2, 0 });

            CollectionAssert.AreEqual(new[] { 0, 1, 0 }, new[] { renumbered.Stages[0].ColorIndex, renumbered.Stages[1].ColorIndex, renumbered.Stages[2].ColorIndex });
            Assert.AreEqual(0, renumbered.ColorIndex);
        }

        [Test]
        public void ContentEquals_ChainsDifferingInOneStage_False()
        {
            var other = DraftElement.Pipe(1, 2, 3, 3, new[] { new DraftPipeStage(2, 10), new DraftPipeStage(0, 20), new DraftPipeStage(2, 6) });

            Assert.IsFalse(Chain.ContentEquals(other));
            Assert.IsTrue(Chain.ContentEquals(DraftElement.Pipe(1, 2, 3, 3, Chain.Stages)));
        }

        [Test]
        public void Pipe_EmptyStages_Throws()
        {
            Assert.Throws<ArgumentException>(() => DraftElement.Pipe(0, 0, 3, 3, new DraftPipeStage[0]));
        }
    }
}
