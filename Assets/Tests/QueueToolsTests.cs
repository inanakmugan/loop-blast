using System;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class QueueToolsTests
    {
        [Test]
        public void SetColumnCount_Shrink_DealsRemovedShootersRoundRobinKeepingFlags()
        {
            var draft = Draft("A").WithQueue("A10", "B10", "A20 ?B20", "C10");
            QueueTools.Link(draft, new[] { (1, 0), (2, 0) });

            QueueTools.SetColumnCount(draft, 2);

            Assert.AreEqual(2, draft.ColumnCount);
            Assert.AreEqual("A10 A20#0 C10", ColumnText(draft, 0));
            Assert.AreEqual("B10#0 ?B20", ColumnText(draft, 1));
            Assert.AreEqual(5, draft.ShooterCount);
        }

        [Test]
        public void SetColumnCount_Grow_AddsEmptyColumns()
        {
            var draft = Draft("A").WithQueue("A10");

            QueueTools.SetColumnCount(draft, 3);

            Assert.AreEqual(3, draft.ColumnCount);
            Assert.AreEqual(0, draft.Column(2).Count);
        }

        [Test]
        public void SetColumnCount_OutsideLimits_Throws()
        {
            var draft = Draft("A").WithQueue("A10");

            Assert.Throws<ArgumentOutOfRangeException>(() => QueueTools.SetColumnCount(draft, QueueLayout.MaxColumnCount + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => QueueTools.SetColumnCount(draft, 0));
        }

        // The column "+" in the Level Editor queue grid runs exactly this step (Module 11).
        [Test]
        public void SetColumnCount_OneMoreAsOneStep_EmptyColumnAtEndUndoRemovesIt()
        {
            var editor = new DraftEditor(Draft("AB").WithQueue("A10", "B10"));
            var before = editor.Current;
            var count = before.ColumnCount;

            var result = editor.Apply("Column count", d => QueueTools.SetColumnCount(d, count + 1));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(3, editor.Current.ColumnCount);
            Assert.AreEqual(0, editor.Current.Column(2).Count);
            Assert.AreEqual("A10", ColumnText(editor.Current, 0));
            Assert.AreEqual("B10", ColumnText(editor.Current, 1));
            Assert.AreEqual(1, editor.History.UndoCount);
            editor.Undo();
            Assert.AreSame(before, editor.Current);
        }

        [Test]
        public void SetColumnCount_OneMore_HitDemandAndValidationUnchanged()
        {
            var draft = Draft("AAAAAAAAAA").WithQueue("A10");
            var levelBefore = draft.TryBuild().Level;

            QueueTools.SetColumnCount(draft, draft.ColumnCount + 1);
            var levelAfter = draft.TryBuild().Level;

            Assert.IsNotNull(levelBefore);
            Assert.IsNotNull(levelAfter);
            CollectionAssert.AreEqual(ErrorTexts(levelBefore), ErrorTexts(levelAfter));
            CollectionAssert.AreEqual(HitDemand.PerColor(levelBefore), HitDemand.PerColor(levelAfter));
        }

        [Test]
        public void CanAddColumn_BelowAndAtTheLimit()
        {
            var draft = Draft("A").WithQueue("A10");
            Assert.IsTrue(QueueTools.CanAddColumn(draft));

            QueueTools.SetColumnCount(draft, QueueLayout.MaxColumnCount);

            Assert.IsFalse(QueueTools.CanAddColumn(draft));
        }

        [Test]
        public void SetColumnCount_OneMoreAtTheLimit_RejectedDraftAndHistoryUnchanged()
        {
            var draft = Draft("A").WithQueue("A10");
            QueueTools.SetColumnCount(draft, QueueLayout.MaxColumnCount);
            var editor = new DraftEditor(draft);

            var result = editor.Apply("Column count", d => QueueTools.SetColumnCount(d, QueueLayout.MaxColumnCount + 1));

            Assert.IsFalse(result.IsSuccess);
            Assert.AreSame(draft, editor.Current);
            Assert.AreEqual(0, editor.History.UndoCount);
        }

        [Test]
        public void InsertRemoveMove_EditColumns()
        {
            var draft = Draft("A").WithQueue("A10 B10", "C10");

            QueueTools.Insert(draft, 0, 1, C, 30, true);
            QueueTools.Remove(draft, 0, 0);
            QueueTools.Move(draft, 0, 1, 1, 0);

            Assert.AreEqual("?C30", ColumnText(draft, 0));
            Assert.AreEqual("B10 C10", ColumnText(draft, 1));
        }

        [Test]
        public void SetColorAmmoHidden_ChangeOneShooter()
        {
            var draft = Draft("A").WithQueue("A10");

            QueueTools.SetColor(draft, 0, 0, B);
            QueueTools.SetAmmo(draft, 0, 0, 25);
            QueueTools.SetHidden(draft, 0, 0, true);

            Assert.AreEqual("?B25", ColumnText(draft, 0));
        }

        // Module 12, D35: locking clears Hidden and takes the Shooter out of its
        // link (a pair dissolves); the returned note names both.
        [Test]
        public void SetLocked_HiddenLinkedShooter_ClearsHiddenAndLinkWithNote()
        {
            var draft = Draft("A").WithQueue("?A10", "B10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0) });

            var note = QueueTools.SetLocked(draft, 0, 0, true);

            Assert.AreEqual("!A10", ColumnText(draft, 0));
            Assert.AreEqual("B10", ColumnText(draft, 1), "the pair dissolved");
            StringAssert.Contains("Hidden and link cleared", note);
        }

        [Test]
        public void SetLocked_GroupOfThree_OnlyThatMemberLeaves()
        {
            var draft = Draft("A").WithQueue("A10", "B10", "C10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0), (2, 0) });

            var note = QueueTools.SetLocked(draft, 1, 0, true);

            Assert.AreEqual("A10#0", ColumnText(draft, 0));
            Assert.AreEqual("!B10", ColumnText(draft, 1));
            Assert.AreEqual("C10#0", ColumnText(draft, 2));
            StringAssert.Contains("link cleared", note);
        }

        [Test]
        public void SetLocked_PlainShooter_NoNoteAndUnlockAgain()
        {
            var draft = Draft("A").WithQueue("A10");

            Assert.IsNull(QueueTools.SetLocked(draft, 0, 0, true));
            Assert.AreEqual("!A10", ColumnText(draft, 0));
            Assert.IsNull(QueueTools.SetLocked(draft, 0, 0, false));
            Assert.AreEqual("A10", ColumnText(draft, 0));
        }

        // Module 12 plan answer: the symmetric direction clears Locked.
        [Test]
        public void SetHidden_LockedShooter_ClearsLockedWithNote()
        {
            var draft = Draft("A").WithQueue("!A10");

            var note = QueueTools.SetHidden(draft, 0, 0, true);

            Assert.AreEqual("?A10", ColumnText(draft, 0));
            StringAssert.Contains("Locked cleared", note);
        }

        [Test]
        public void Link_LockedMember_ClearsLockedWithNote()
        {
            var draft = Draft("A").WithQueue("!A10", "B10");

            var note = QueueTools.Link(draft, new[] { (0, 0), (1, 0) });

            Assert.AreEqual("A10#0", ColumnText(draft, 0));
            Assert.AreEqual("B10#0", ColumnText(draft, 1));
            StringAssert.Contains("Locked cleared on 1 Shooter", note);
        }

        [Test]
        public void SetLocked_OneUndoStep_UndoRestoresHiddenAndLink()
        {
            var draft = Draft("A").WithQueue("?A10", "B10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0) });
            var editor = new DraftEditor(draft);
            var before = editor.Current;

            editor.Apply("Set Locked", d => QueueTools.SetLocked(d, 0, 0, true));
            editor.Undo();

            Assert.IsTrue(editor.Current.ContentEquals(before));
            Assert.AreEqual("?A10#0", ColumnText(editor.Current, 0));
        }

        [Test]
        public void SetAmmo_Zero_Throws()
        {
            var draft = Draft("A").WithQueue("A10");

            Assert.Throws<ArgumentOutOfRangeException>(() => QueueTools.SetAmmo(draft, 0, 0, 0));
        }

        [Test]
        public void Link_Groups_RenumberedByFirstMemberInColumnRowOrder()
        {
            var draft = Draft("A").WithQueue("A10 A10", "B10 B10", "C10 C10");

            QueueTools.Link(draft, new[] { (1, 1), (2, 1) });
            QueueTools.Link(draft, new[] { (0, 1), (1, 0) });

            Assert.AreEqual("A10 A10#0", ColumnText(draft, 0));
            Assert.AreEqual("B10#0 B10#1", ColumnText(draft, 1));
            Assert.AreEqual("C10 C10#1", ColumnText(draft, 2));
        }

        [Test]
        public void Link_FewerThanTwoCells_Throws()
        {
            var draft = Draft("A").WithQueue("A10", "B10");

            Assert.Throws<ArgumentException>(() => QueueTools.Link(draft, new[] { (0, 0), (0, 0) }));
        }

        [Test]
        public void Unlink_OneMember_RemovesWholeGroupAndRenumbers()
        {
            var draft = Draft("A").WithQueue("A10 A10", "B10 B10", "C10 C10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0), (2, 0) });
            QueueTools.Link(draft, new[] { (0, 1), (1, 1) });

            QueueTools.Unlink(draft, 2, 0);

            Assert.AreEqual("A10 A10#0", ColumnText(draft, 0));
            Assert.AreEqual("B10 B10#0", ColumnText(draft, 1));
            Assert.AreEqual("C10 C10", ColumnText(draft, 2));
        }

        [Test]
        public void Remove_LinkedPairMember_UnlinksTheOther()
        {
            var draft = Draft("A").WithQueue("A10", "B10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0) });

            QueueTools.Remove(draft, 0, 0);

            Assert.AreEqual("B10", ColumnText(draft, 1));
        }

        [Test]
        public void Clear_RemovesEveryShooterKeepsColumns()
        {
            var draft = Draft("A").WithQueue("A10", "B10 C10");

            QueueTools.Clear(draft);

            Assert.AreEqual(2, draft.ColumnCount);
            Assert.AreEqual(0, draft.ShooterCount);
        }

        [Test]
        public void DeleteColumn_Middle_ShootersRemovedRightColumnsShiftLeft()
        {
            var draft = Draft("A").WithQueue("A10", "B20 ?C30", "C10 A40");

            QueueTools.DeleteColumn(draft, 1);

            Assert.AreEqual(2, draft.ColumnCount);
            Assert.AreEqual("A10", ColumnText(draft, 0));
            Assert.AreEqual("C10 A40", ColumnText(draft, 1));
            Assert.AreEqual(3, draft.ShooterCount);
        }

        [Test]
        public void DeleteColumn_OneUndoStep_UndoRestoresExactly()
        {
            var draft = Draft("A").WithQueue("A10", "B20 ?C30", "C10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0) });
            var editor = new DraftEditor(draft);

            var result = editor.Apply("Delete column", d => QueueTools.DeleteColumn(d, 1));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1, editor.History.UndoCount);
            Assert.AreEqual("Delete column", editor.History.UndoLabel);
            editor.Undo();
            Assert.AreSame(draft, editor.Current);
            Assert.AreEqual("B20#0 ?C30", ColumnText(editor.Current, 1));
        }

        [Test]
        public void DeleteColumn_LinkLeftWithOneMember_Dissolves()
        {
            var draft = Draft("A").WithQueue("A10", "B10", "C10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0) });

            QueueTools.DeleteColumn(draft, 1);

            Assert.AreEqual("A10", ColumnText(draft, 0));
            Assert.AreEqual("C10", ColumnText(draft, 1));
        }

        [Test]
        public void DeleteColumn_LinkKeepsTwoMembers_StaysLinkedAndRenumbered()
        {
            var draft = Draft("A").WithQueue("A10", "B10 B20", "C10 C20");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0) });
            QueueTools.Link(draft, new[] { (1, 1), (2, 0), (2, 1) });
            Assert.AreEqual("B10#0 B20#1", ColumnText(draft, 1));

            QueueTools.DeleteColumn(draft, 1);

            // Group 0 is left with A10 alone and dissolves; group 1 keeps C10 and C20 and becomes group 0.
            Assert.AreEqual("A10", ColumnText(draft, 0));
            Assert.AreEqual("C10#0 C20#0", ColumnText(draft, 1));
        }

        [Test]
        public void DeleteColumn_LastColumn_RejectedDraftAndHistoryUnchanged()
        {
            var draft = Draft("A").WithQueue("A10");
            var editor = new DraftEditor(draft);

            Assert.IsFalse(QueueTools.CanDeleteColumn(draft));
            var result = editor.Apply("Delete column", d => QueueTools.DeleteColumn(d, 0));

            Assert.IsFalse(result.IsSuccess);
            Assert.AreSame(draft, editor.Current);
            Assert.AreEqual(0, editor.History.UndoCount);
        }

        [Test]
        public void DeleteColumn_OutsideTheQueue_Throws()
        {
            var draft = Draft("A").WithQueue("A10", "B10");

            Assert.IsTrue(QueueTools.CanDeleteColumn(draft));
            Assert.Throws<ArgumentOutOfRangeException>(() => QueueTools.DeleteColumn(draft, 2));
        }

        // ValidationError has reference equality; compare what the live panel shows.
        private static string[] ErrorTexts(LevelData level)
        {
            var errors = LevelValidator.Validate(level);
            var texts = new string[errors.Count];
            for (var i = 0; i < texts.Length; i++)
            {
                texts[i] = errors[i].ToString();
            }

            return texts;
        }
    }
}
