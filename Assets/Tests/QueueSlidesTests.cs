using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>The Queue slide rule fed by QueueChanged.FirstMovedRow (R4, Module 30).</summary>
    public sealed class QueueSlidesTests
    {
        private const float Pitch = 2.5f;
        private const float Tolerance = 1e-5f;

        private static Vector2 Cell(int row) => new Vector2(0f, -row * Pitch);

        // Rows at or behind FirstMovedRow slide; the rows ahead, an entry off screen and one in a Shuffle lerp do not.
        [TestCase(0, 1, true, false, false)]
        [TestCase(1, 1, true, false, true)]
        [TestCase(3, 1, true, false, true)]
        [TestCase(3, 1, false, false, false)]
        [TestCase(3, 1, true, true, false)]
        public void Moves_RowAgainstFirstMovedRow(int row, int firstMovedRow, bool isShown, bool isLerping, bool expected)
        {
            Assert.AreEqual(expected, QueueSlides.Moves(row, firstMovedRow, isShown, isLerping));
        }

        // A front launch: the entry from row 2 is now in row 1 and starts its slide one row below that cell.
        [Test]
        public void Offset_OneRowUp_OneRowPitch()
        {
            Assert.AreEqual(Pitch, QueueSlides.Offset(Cell(2), Cell(1)).y * -1f, Tolerance);
        }

        // Module 30 condition: a Hand pick at row 2 and a front launch in one tick give two QueueChanged for the column
        // (FirstMovedRow 2, then 0). The entry first in row 3 is drawn at row 3 when the first event starts its slide
        // (its offset is then exactly what a single slide from row 3 to row 2 would be); the second event restarts it
        // from that drawn place to row 1, so it covers both rows in one slide and never jumps.
        [Test]
        public void Offset_TwoChangesOfOneColumnInOneTick_OneSlideFromWhereItWasDrawn()
        {
            var drawnAt = Cell(3);

            Assert.IsTrue(QueueSlides.Moves(2, 2, true, false), "after the Hand pick it is in row 2");
            var first = QueueSlides.Offset(drawnAt, Cell(2));
            var drawnAfterFirst = Cell(2) + first;
            Assert.AreEqual(drawnAt.y, drawnAfterFirst.y, Tolerance, "the first slide starts where it was drawn");

            Assert.IsTrue(QueueSlides.Moves(1, 0, true, false), "after the launch it is in row 1");
            var second = QueueSlides.Offset(drawnAfterFirst, Cell(1));

            Assert.AreEqual(2f * Pitch, -second.y, Tolerance, "one slide over two rows");
            Assert.AreEqual(drawnAt.y, (Cell(1) + second).y, Tolerance, "still starting from where it was drawn");
        }
    }
}
