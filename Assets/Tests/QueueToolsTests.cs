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

        // D45: Make Tube turns the cell into a Tube with that Shooter as its only member; the draft keeps it,
        // and the validator line shows TubeTooShort until a second is added.
        [Test]
        public void MakeTube_OrdinaryShooter_OneMemberTubeValidatorShowsTubeTooShort()
        {
            var draft = Draft("AA").WithQueue("A10 A10");

            var note = QueueTools.MakeTube(draft, 0, 0);

            Assert.IsNull(note);
            Assert.AreEqual("A10+ A10", ColumnText(draft, 0));
            var build = draft.TryBuild();
            Assert.IsTrue(build.Succeeded, string.Join("; ", build.Problems));
            CollectionAssert.Contains(Codes(build.Level), LevelValidator.TubeTooShort);
        }

        // D45: a Tube is never hidden, Locked or linked; Make Tube clears them with a note, like Locked does.
        [Test]
        public void MakeTube_HiddenLinkedShooter_ClearsBothWithNoteLinkPartnerUnlinked()
        {
            var draft = Draft("AB").WithQueue("?A10", "B10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0) });

            var note = QueueTools.MakeTube(draft, 0, 0);

            Assert.AreEqual("Make Tube: Hidden and link cleared (a Tube cannot be hidden, locked or linked).", note);
            Assert.AreEqual("A10+", ColumnText(draft, 0));
            Assert.AreEqual("B10", ColumnText(draft, 1), "a pair left with one member dissolves");
        }

        [Test]
        public void MakeTube_LockedShooter_ClearsLockedWithNote()
        {
            var draft = Draft("A").WithQueue("!A10");

            var note = QueueTools.MakeTube(draft, 0, 0);

            StringAssert.StartsWith("Make Tube: Locked cleared", note);
            Assert.IsFalse(draft.Column(0)[0].IsLocked);
        }

        // D56: a cell becomes a Hammer (no Color or Ammo) and back (palette Color 0 with Ammo 10).
        [Test]
        public void SetHammer_SetThenCleared_HammerThenDefaultShooter()
        {
            var draft = Draft("AB").WithQueue("B20 A10");

            var setNote = QueueTools.SetHammer(draft, 0, 0, true);
            var hammer = draft.Column(0)[0];
            var clearNote = QueueTools.SetHammer(draft, 0, 0, false);

            Assert.IsNull(setNote);
            Assert.IsTrue(hammer.IsHammer);
            Assert.AreEqual(DraftShooter.HammerColorIndex, hammer.ColorIndex);
            Assert.AreEqual(0, hammer.Ammo);
            Assert.IsNull(clearNote);
            Assert.AreEqual("A10 A10", ColumnText(draft, 0));
            Assert.AreEqual(QueueTools.UnhammeredColor, draft.Column(0)[0].ColorIndex);
            Assert.AreEqual(QueueTools.UnhammeredAmmo, draft.Column(0)[0].Ammo);
        }

        // D56: a Hammer is never hidden, Locked or linked; making one clears them with a note, the partner unlinks.
        [Test]
        public void SetHammer_HiddenLinkedShooter_ClearsBothWithNote()
        {
            var draft = Draft("AB").WithQueue("?A10", "B10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0) });

            var note = QueueTools.SetHammer(draft, 0, 0, true);

            Assert.AreEqual("Hammer: Hidden and link cleared (a Hammer cannot be hidden, locked or linked).", note);
            Assert.AreEqual("H", ColumnText(draft, 0));
            Assert.AreEqual("B10", ColumnText(draft, 1));
        }

        // D56: on a Hammer, Color, Ammo, Hidden, Locked, Link and Make Tube are refused; a Tube cannot become a Hammer.
        [Test]
        public void HammerCell_FlagsAndValueEditsRefused()
        {
            var draft = Draft("AB").WithQueue("H A10", "A10+B10");

            Assert.Throws<InvalidOperationException>(() => QueueTools.SetColor(draft, 0, 0, B));
            Assert.Throws<InvalidOperationException>(() => QueueTools.SetAmmo(draft, 0, 0, 20));
            Assert.Throws<InvalidOperationException>(() => QueueTools.SetHidden(draft, 0, 0, true));
            Assert.Throws<InvalidOperationException>(() => QueueTools.SetLocked(draft, 0, 0, true));
            Assert.Throws<InvalidOperationException>(() => QueueTools.Link(draft, new[] { (0, 0), (0, 1) }));
            Assert.Throws<InvalidOperationException>(() => QueueTools.MakeTube(draft, 0, 0));
            Assert.Throws<InvalidOperationException>(() => QueueTools.SetHammer(draft, 1, 0, true));
            Assert.AreEqual("H A10", ColumnText(draft, 0));
        }

        // D56: a draft with a Plank and matching Hammers builds and validates; the Hammers are Hammer cells and add
        // no Ammo; the draft round trips through the Core model.
        [Test]
        public void TryBuild_PlankAndHammers_ValidHammerCellsRoundTrip()
        {
            var draft = Draft("AAAAAAAAAA", "BBBBBBBBBB").WithQueue("H A10", "B10 H");
            ElementTools.CreatePlank(draft, 0, 0, 9, 0, 2);
            PaletteTools.Remove(draft, C);

            var build = draft.TryBuild();

            Assert.IsTrue(build.Succeeded, string.Join("; ", build.Problems));
            CollectionAssert.IsEmpty(Codes(build.Level));
            Assert.IsTrue(build.Level.Queue.Get(0, 0).Value.IsHammer);
            Assert.IsTrue(build.Level.Queue.Get(1, 1).Value.IsHammer);
            Assert.AreEqual(2, draft.HammerCount);
            Assert.AreEqual(2, draft.ShooterCount);
            Assert.IsTrue(LevelDraft.FromLevel(build.Level).ContentEquals(draft));
        }

        [Test]
        public void MakeTube_AlreadyATube_Throws()
        {
            var draft = Draft("AB").WithQueue("A10+B10");

            Assert.Throws<InvalidOperationException>(() => QueueTools.MakeTube(draft, 0, 0));
        }

        [Test]
        public void AddTubeMember_CopiesLastMember()
        {
            var draft = Draft("AB").WithQueue("A10+B20");

            QueueTools.AddTubeMember(draft, 0, 0);

            Assert.AreEqual("A10+B20+B20", ColumnText(draft, 0));
        }

        // D45: a Tube left with one member turns back into an ordinary cell.
        [Test]
        public void RemoveTubeMember_DownToOne_OrdinaryCellWithTheRemainingShooter()
        {
            var draft = Draft("AB").WithQueue("A10+B20+A30 B10");

            QueueTools.RemoveTubeMember(draft, 0, 0, 1);
            Assert.AreEqual("A10+A30 B10", ColumnText(draft, 0));

            QueueTools.RemoveTubeMember(draft, 0, 0, 0);

            Assert.AreEqual("A30 B10", ColumnText(draft, 0));
            Assert.IsFalse(draft.Column(0)[0].IsTube);
        }

        [Test]
        public void RemoveTubeMember_OnlyMemberOfFreshTube_OrdinaryCell()
        {
            var draft = Draft("A").WithQueue("A10");
            QueueTools.MakeTube(draft, 0, 0);

            QueueTools.RemoveTubeMember(draft, 0, 0, 0);

            Assert.AreEqual("A10", ColumnText(draft, 0));
        }

        [Test]
        public void MoveTubeMember_UpAndDown_ReordersShownMemberChanges()
        {
            var draft = Draft("ABC").WithQueue("A10+B20+C30");

            QueueTools.MoveTubeMember(draft, 0, 0, 1, -1);
            Assert.AreEqual("B20+A10+C30", ColumnText(draft, 0));
            Assert.AreEqual((B, 20), (draft.Column(0)[0].ColorIndex, draft.Column(0)[0].Ammo), "the first member is the shown one");

            QueueTools.MoveTubeMember(draft, 0, 0, 1, 1);

            Assert.AreEqual("B20+C30+A10", ColumnText(draft, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => QueueTools.MoveTubeMember(draft, 0, 0, 2, 1));
        }

        [Test]
        public void SetTubeMemberColorAndAmmo_ChangeThatMemberOnly()
        {
            var draft = Draft("ABC").WithQueue("A10+B20");

            QueueTools.SetTubeMemberColor(draft, 0, 0, 1, C);
            QueueTools.SetTubeMemberAmmo(draft, 0, 0, 1, 40);

            Assert.AreEqual("A10+C40", ColumnText(draft, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => QueueTools.SetTubeMemberAmmo(draft, 0, 0, 1, 0));
        }

        // The cell popup and the selected-Shooter fields edit the shown member of a Tube.
        [Test]
        public void SetColorAndAmmo_Tube_EditShownMember()
        {
            var draft = Draft("ABC").WithQueue("A10+B20");

            QueueTools.SetColor(draft, 0, 0, C);
            QueueTools.SetAmmo(draft, 0, 0, 30);

            Assert.AreEqual("C30+B20", ColumnText(draft, 0));
        }

        // Module 18 plan answer: Hidden, Locked and Link are refused on a Tube with a message.
        [Test]
        public void SetHiddenSetLockedLink_Tube_RefusedNothingChanged()
        {
            var editor = new DraftEditor(Draft("AB").WithQueue("A10+B10", "A10"));

            var hidden = editor.Apply("Set Hidden", d => QueueTools.SetHidden(d, 0, 0, true));
            var locked = editor.Apply("Set Locked", d => QueueTools.SetLocked(d, 0, 0, true));
            var link = editor.Apply("Link", d => QueueTools.Link(d, new[] { (0, 0), (1, 0) }));

            Assert.IsFalse(hidden.IsSuccess);
            Assert.IsFalse(locked.IsSuccess);
            Assert.IsFalse(link.IsSuccess);
            StringAssert.Contains("is a Tube", link.Error);
            Assert.AreEqual("A10+B10", ColumnText(editor.Current, 0));
            Assert.AreEqual("A10", ColumnText(editor.Current, 1));
            Assert.AreEqual(0, editor.History.UndoCount);
        }

        // D45: each Tube change is one undo step.
        [Test]
        public void TubeEdits_EachOneUndoStep_UndoRestoresInOrder()
        {
            var editor = new DraftEditor(Draft("AB").WithQueue("A10"));

            editor.Apply("Make Tube", d => QueueTools.MakeTube(d, 0, 0));
            editor.Apply("Add Tube Shooter", d => QueueTools.AddTubeMember(d, 0, 0));
            editor.Apply("Set Tube Shooter color", d => QueueTools.SetTubeMemberColor(d, 0, 0, 1, B));

            Assert.AreEqual(3, editor.History.UndoCount);
            Assert.AreEqual("A10+B10", ColumnText(editor.Current, 0));
            editor.Undo();
            Assert.AreEqual("A10+A10", ColumnText(editor.Current, 0));
            editor.Undo();
            Assert.AreEqual("A10+", ColumnText(editor.Current, 0));
            editor.Undo();
            Assert.AreEqual("A10", ColumnText(editor.Current, 0));
        }

        // Moving or dealing a Tube cell keeps its members (the cell moves whole).
        [Test]
        public void Move_TubeCell_KeepsMembers()
        {
            var draft = Draft("AB").WithQueue("A10+B10", "B20");

            QueueTools.Move(draft, 0, 0, 1, 1);

            Assert.AreEqual("B20 A10+B10", ColumnText(draft, 1));
        }

        private static string[] Codes(LevelData level)
        {
            var errors = LevelValidator.Validate(level);
            var codes = new string[errors.Count];
            for (var i = 0; i < codes.Length; i++)
            {
                codes[i] = errors[i].Code;
            }

            return codes;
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
