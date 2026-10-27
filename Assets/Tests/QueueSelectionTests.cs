using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class QueueSelectionTests
    {
        [Test]
        public void Select_AfterOtherCells_OnlyThatCell()
        {
            var selection = new QueueSelection();
            selection.Select((0, 0));
            selection.Add((1, 0));

            selection.Select((2, 1));

            CollectionAssert.AreEqual(new[] { (2, 1) }, selection.Cells);
            Assert.AreEqual((2, 1), selection.Primary);
        }

        [Test]
        public void Add_NewAndAlreadySelectedCells_NoDuplicatesLastIsPrimary()
        {
            var selection = new QueueSelection();
            selection.Select((0, 0));

            selection.Add((1, 0));
            selection.Add((0, 0));

            CollectionAssert.AreEqual(new[] { (1, 0), (0, 0) }, selection.Cells);
            Assert.AreEqual((0, 0), selection.Primary);
        }

        [Test]
        public void Clamp_RemovedColumnAndRows_DroppedPlaceholderKept()
        {
            var draft = Draft("A").WithQueue("A10 B10", "A10");
            var selection = new QueueSelection();
            selection.Select((0, 2));
            selection.Add((0, 3));
            selection.Add((1, 0));
            selection.Add((2, 0));

            selection.Clamp(draft);

            CollectionAssert.AreEqual(new[] { (0, 2), (1, 0) }, selection.Cells);
        }

        [Test]
        public void Shooters_PlaceholderSelected_OnlyShooterCells()
        {
            var draft = Draft("A").WithQueue("A10", "B10");
            var selection = new QueueSelection();
            selection.Select((0, 0));
            selection.Add((0, 1));
            selection.Add((1, 0));

            var shooters = selection.Shooters(draft);

            CollectionAssert.AreEqual(new[] { (0, 0), (1, 0) }, shooters);
        }

        [Test]
        public void Primary_NothingSelected_Throws()
        {
            var selection = new QueueSelection();

            Assert.IsTrue(selection.IsEmpty);
            Assert.Throws<InvalidOperationException>(() => _ = selection.Primary);
        }

        [Test]
        public void RemoveColumn_DeletedColumnDroppedRightColumnsShiftedOrderKept()
        {
            var selection = new QueueSelection();
            selection.Select((2, 1));
            selection.Add((1, 0));
            selection.Add((0, 3));
            selection.Add((2, 0));

            selection.RemoveColumn(1);

            CollectionAssert.AreEqual(new[] { (1, 1), (0, 3), (1, 0) }, selection.Cells);
            Assert.AreEqual((1, 0), selection.Primary);
        }
    }
}
