using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class DraftHistoryTests
    {
        [Test]
        public void TryUndo_Empty_ReturnsFalse()
        {
            var history = new DraftHistory();

            Assert.IsFalse(history.TryUndo(Draft("A"), out var previous));
            Assert.IsNull(previous);
            Assert.IsNull(history.UndoLabel);
        }

        [Test]
        public void TryUndoThenTryRedo_OneStep_SwapsSnapshots()
        {
            var history = new DraftHistory();
            var before = Draft("A");
            var after = Draft("B");
            history.Record("Pencil", before);

            Assert.IsTrue(history.TryUndo(after, out var undone));
            Assert.AreEqual("Pencil", history.RedoLabel);
            Assert.IsTrue(history.TryRedo(undone, out var redone));

            Assert.AreSame(before, undone);
            Assert.AreSame(after, redone);
            Assert.AreEqual("Pencil", history.UndoLabel);
            Assert.AreEqual(0, history.RedoCount);
        }

        [Test]
        public void Record_AfterUndo_ClearsRedo()
        {
            var history = new DraftHistory();
            history.Record("one", Draft("A"));
            history.TryUndo(Draft("B"), out _);

            history.Record("two", Draft("C"));

            Assert.AreEqual(0, history.RedoCount);
            Assert.AreEqual("two", history.UndoLabel);
        }

        [Test]
        public void Record_BeyondMaxEntries_DropsOldest()
        {
            var history = new DraftHistory();
            for (var i = 0; i <= DraftHistory.MaxEntries; i++)
            {
                history.Record("step" + i, Draft("A"));
            }

            Assert.AreEqual(DraftHistory.MaxEntries, history.UndoCount);
            var current = Draft("A");
            while (history.TryUndo(current, out var previous))
            {
                current = previous;
            }

            Assert.AreEqual("step1", history.RedoLabel);
        }
    }
}
