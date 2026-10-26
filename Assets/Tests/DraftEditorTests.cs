using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class DraftEditorTests
    {
        [Test]
        public void Apply_Change_RecordsStepAndReplacesCurrent()
        {
            var editor = new DraftEditor(Draft("AA"));
            var before = editor.Current;

            var result = editor.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, B));

            Assert.IsTrue(result.IsSuccess);
            CollectionAssert.AreEqual(new[] { "BA" }, Rows(editor.Current));
            CollectionAssert.AreEqual(new[] { "AA" }, Rows(before));
            Assert.AreEqual("Pencil", editor.History.UndoLabel);
        }

        [Test]
        public void UndoRedo_AfterTwoSteps_WalksBackAndForth()
        {
            var editor = new DraftEditor(Draft("AA"));
            editor.Apply("first", d => BoardTools.Pencil(d, 0, 0, B));
            editor.Apply("second", d => BoardTools.Pencil(d, 1, 0, C));

            Assert.IsTrue(editor.Undo());
            CollectionAssert.AreEqual(new[] { "BA" }, Rows(editor.Current));
            Assert.IsTrue(editor.Undo());
            CollectionAssert.AreEqual(new[] { "AA" }, Rows(editor.Current));
            Assert.IsFalse(editor.Undo());
            Assert.IsTrue(editor.Redo());
            Assert.IsTrue(editor.Redo());
            CollectionAssert.AreEqual(new[] { "BC" }, Rows(editor.Current));
            Assert.IsFalse(editor.Redo());
        }

        [Test]
        public void Apply_ThrowingChange_LeavesDraftAndHistoryUnchanged()
        {
            var editor = new DraftEditor(Draft("AA"));
            editor.Apply("first", d => BoardTools.Pencil(d, 0, 0, B));
            var current = editor.Current;

            var result = editor.Apply("bad", d =>
            {
                BoardTools.Pencil(d, 1, 0, B);
                PaletteTools.SetSymbol(d, 0, 'B');
            });

            Assert.IsFalse(result.IsSuccess);
            StringAssert.Contains("'B'", result.Error);
            Assert.AreSame(current, editor.Current);
            CollectionAssert.AreEqual(new[] { "BA" }, Rows(editor.Current));
            Assert.AreEqual(1, editor.History.UndoCount);
            Assert.AreEqual("first", editor.History.UndoLabel);
        }

        [Test]
        public void Apply_UnexpectedException_PropagatesAndLeavesDraftUnchanged()
        {
            var editor = new DraftEditor(Draft("AA"));
            var current = editor.Current;

            Assert.Throws<NullReferenceException>(() => editor.Apply("bug", d =>
            {
                BoardTools.Pencil(d, 0, 0, B);
                throw new NullReferenceException();
            }));

            Assert.AreSame(current, editor.Current);
            Assert.AreEqual(0, editor.History.UndoCount);
        }

        [Test]
        public void Apply_NoOpChange_RecordsNoStep()
        {
            var editor = new DraftEditor(Draft("AA"));

            var result = editor.Apply("outside", d => BoardTools.Pencil(d, 9, 9, B));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(0, editor.History.UndoCount);
        }

        [Test]
        public void Apply_MoreStepsThanCap_KeepsMaxEntries()
        {
            var editor = new DraftEditor(Draft("A"));
            for (var i = 0; i < DraftHistory.MaxEntries + 5; i++)
            {
                var color = i % 2 == 0 ? B : A;
                editor.Apply("step", d => BoardTools.Pencil(d, 0, 0, color));
            }

            Assert.AreEqual(DraftHistory.MaxEntries, editor.History.UndoCount);
        }

        [Test]
        public void Reset_NewDraft_ClearsHistory()
        {
            var editor = new DraftEditor(Draft("A"));
            editor.Apply("step", d => BoardTools.Pencil(d, 0, 0, B));

            editor.Reset(Draft("C"));

            Assert.AreEqual(0, editor.History.UndoCount);
            CollectionAssert.AreEqual(new[] { "C" }, Rows(editor.Current));
        }
    }
}
