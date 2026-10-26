using System;
using System.IO;
using LoopBlast.EditorTools;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class EditorSessionTests
    {
        private const string Level001 = "level_001";

        private string folder;

        [SetUp]
        public void SetUp()
        {
            // Outside Assets, so the Editor never imports these files and the real levels are never rewritten.
            folder = Path.Combine(Path.GetTempPath(), "LoopBlastTests", nameof(EditorSessionTests), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            File.Copy(LevelCatalog.PathOf(LevelCatalog.DefaultFolder, Level001), LevelCatalog.PathOf(folder, Level001));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void Constructor_Always_CleanNewDraftNeverSaved()
        {
            var session = new EditorSession(folder);

            Assert.IsFalse(session.IsDirty);
            Assert.IsNull(session.OpenedFrom);
            Assert.AreEqual(EditorSession.NewLevelId, session.Current.Id);
            Assert.AreEqual(EditorSession.NewLevelWidth, session.Current.Width);
            Assert.AreEqual(EditorSession.NewLevelHeight, session.Current.Height);
        }

        [Test]
        public void Constructor_StarterPalette_NewDraftsStartWithIt()
        {
            var starter = new[] { new DraftColor("pink", 'P', "#F063B0"), new DraftColor("cyan", 'C', "#4FD8F0") };
            var session = new EditorSession(folder, starter);
            session.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, 0));

            session.New();

            Assert.AreEqual(2, session.Current.Palette.Count);
            Assert.AreEqual(("pink", 'P', "#F063B0"), (session.Current.Palette[0].Name, session.Current.Palette[0].Symbol, session.Current.Palette[0].Hex));
            Assert.AreEqual(("cyan", 'C', "#4FD8F0"), (session.Current.Palette[1].Name, session.Current.Palette[1].Symbol, session.Current.Palette[1].Hex));
            Assert.IsFalse(session.IsDirty);
        }

        [Test]
        public void Constructor_StarterUsingTheDefaultNamesAndSymbols_NoClash()
        {
            var starter = new[] { new DraftColor("color2", 'B', "#111111"), new DraftColor("color1", 'A', "#222222"), new DraftColor("x", 'X', "#333333") };

            var session = new EditorSession(folder, starter);

            Assert.AreEqual(3, session.Current.Palette.Count);
            Assert.AreEqual(("color2", 'B'), (session.Current.Palette[0].Name, session.Current.Palette[0].Symbol));
            Assert.AreEqual(("color1", 'A'), (session.Current.Palette[1].Name, session.Current.Palette[1].Symbol));
        }

        [Test]
        public void Restore_DirtyOpenedDraft_SameDirtyStateAndOpenedFromEmptyHistory()
        {
            var before = OpenLevel001();
            before.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, 1));
            var kept = before.ToRecovered(1);
            var session = new EditorSession(folder);

            session.Restore(kept.Current, kept.Snapshot, kept.OpenedFrom);

            Assert.IsTrue(session.IsDirty);
            Assert.AreEqual(Level001, session.OpenedFrom);
            Assert.IsTrue(session.Current.ContentEquals(before.Current));
            Assert.AreEqual(0, session.History.UndoCount);
            Assert.AreEqual(SaveCheck.Proceed, session.CheckSave());
        }

        [Test]
        public void Restore_CleanNeverSavedDraft_CleanAndNoOpenedFrom()
        {
            var before = new EditorSession(folder);
            var kept = before.ToRecovered(0);
            var session = new EditorSession(folder);
            session.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, 0));

            session.Restore(kept.Current, kept.Snapshot, kept.OpenedFrom);

            Assert.IsFalse(session.IsDirty);
            Assert.IsNull(session.OpenedFrom);
        }

        [Test]
        public void Apply_Change_DirtyAndVersionChanges()
        {
            var session = new EditorSession(folder);
            var before = session.Version;

            var result = session.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, 0));

            Assert.IsTrue(result.IsSuccess);
            Assert.IsTrue(session.IsDirty);
            Assert.AreNotEqual(before, session.Version);
        }

        [Test]
        public void Apply_ChangeThatAltersNothing_SameVersionStillClean()
        {
            var session = new EditorSession(folder);
            var before = session.Version;

            session.Apply("Erase", d => BoardTools.Erase(d, 0, 0));

            Assert.AreEqual(before, session.Version);
            Assert.IsFalse(session.IsDirty);
        }

        [Test]
        public void Apply_Rejected_MessageUntilNextSuccessfulEdit()
        {
            var session = new EditorSession(folder);
            var before = session.Current;

            var rejected = session.Apply("Add color", d => PaletteTools.Add(d, "dup", 'A', "#000000"));

            Assert.IsFalse(rejected.IsSuccess);
            Assert.AreSame(before, session.Current);
            Assert.IsTrue(session.IsMessageError);
            Assert.AreEqual(rejected.Error, session.Message);

            session.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, 0));

            Assert.IsNull(session.Message);
        }

        [Test]
        public void Undo_BackToTheSavedState_CleanAgainWithNewVersion()
        {
            var session = new EditorSession(folder);
            session.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, 0));
            var edited = session.Version;

            var undone = session.Undo();

            Assert.IsTrue(undone);
            Assert.IsFalse(session.IsDirty);
            Assert.AreNotEqual(edited, session.Version);
            Assert.IsTrue(session.Redo());
            Assert.IsTrue(session.IsDirty);
        }

        [Test]
        public void Undo_NothingToUndo_FalseAndSameVersion()
        {
            var session = new EditorSession(folder);
            var before = session.Version;

            Assert.IsFalse(session.Undo());
            Assert.AreEqual(before, session.Version);
        }

        [Test]
        public void Open_ExistingLevel_CleanWithItsNameAndEmptyHistory()
        {
            var session = new EditorSession(folder);
            session.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, 0));
            var before = session.Version;

            var opened = session.Open(Level001);

            Assert.IsTrue(opened);
            Assert.IsFalse(session.IsDirty);
            Assert.AreEqual(Level001, session.OpenedFrom);
            Assert.AreEqual(Level001, session.Current.Id);
            Assert.AreEqual(0, session.History.UndoCount);
            Assert.AreNotEqual(before, session.Version);
        }

        [Test]
        public void Open_MissingLevel_FalseKeepsDraftAndSaysWhy()
        {
            var session = new EditorSession(folder);
            var before = session.Current;

            var opened = session.Open("no_such_level");

            Assert.IsFalse(opened);
            Assert.AreSame(before, session.Current);
            Assert.IsTrue(session.IsMessageError);
            StringAssert.Contains("no_such_level", session.Message);
        }

        [Test]
        public void New_AfterOpen_BlankNeverSavedDraft()
        {
            var session = OpenLevel001();

            session.New();

            Assert.IsNull(session.OpenedFrom);
            Assert.AreEqual(EditorSession.NewLevelId, session.Current.Id);
            Assert.IsFalse(session.IsDirty);
        }

        [Test]
        public void CheckSave_SameIdAsOpened_Proceed()
        {
            var session = OpenLevel001();
            session.Apply("Name", d => d.Name = "changed");

            Assert.AreEqual(SaveCheck.Proceed, session.CheckSave());
        }

        [Test]
        public void CheckSave_NewIdWithoutFile_Proceed()
        {
            var session = OpenLevel001();
            session.Apply("Set Id", d => d.Id = "level_copy");

            Assert.AreEqual(SaveCheck.Proceed, session.CheckSave());
        }

        [Test]
        public void CheckSave_IdOfAnotherExistingLevel_ConfirmOverwrite()
        {
            var session = OpenLevel001();
            session.Apply("Set Id", d => d.Id = "level_copy");
            session.Save();
            session.Apply("Set Id", d => d.Id = Level001);

            Assert.AreEqual(SaveCheck.ConfirmOverwrite, session.CheckSave());
        }

        [Test]
        public void CheckSave_NewDraftWithIdOfExistingLevel_ConfirmOverwrite()
        {
            var session = new EditorSession(folder);
            session.Apply("Set Id", d => d.Id = Level001);

            Assert.AreEqual(SaveCheck.ConfirmOverwrite, session.CheckSave());
        }

        [Test]
        public void Save_NewId_WritesNewFileKeepsOldOneAndIsClean()
        {
            var session = OpenLevel001();
            var original = File.ReadAllBytes(LevelCatalog.PathOf(folder, Level001));
            session.Apply("Set Id", d => d.Id = "level_copy");

            var result = session.Save();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Problems));
            Assert.IsTrue(File.Exists(LevelCatalog.PathOf(folder, "level_copy")));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(LevelCatalog.PathOf(folder, Level001)));
            Assert.AreEqual("level_copy", session.OpenedFrom);
            Assert.IsFalse(session.IsDirty);
            Assert.IsFalse(session.IsMessageError);
            Assert.AreEqual(SaveCheck.Proceed, session.CheckSave());
        }

        [Test]
        public void Save_StructuralProblem_BlockedStaysDirtyAndSaysWhy()
        {
            var session = OpenLevel001();
            session.Apply("Set Id", d => d.Id = "Not A Valid Id");

            var result = session.Save();

            Assert.IsFalse(result.Succeeded);
            Assert.IsTrue(session.IsDirty);
            Assert.IsTrue(session.IsMessageError);
            StringAssert.StartsWith("Not saved", session.Message);
            Assert.IsFalse(File.Exists(LevelCatalog.PathOf(folder, "Not A Valid Id")));
        }

        [Test]
        public void Save_ValidatorErrors_SavedWithAWarning()
        {
            var session = new EditorSession(folder);
            session.Apply("Set Id", d => d.Id = "level_warn");
            session.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, 0));

            var result = session.Save();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Problems));
            Assert.Greater(result.ValidationErrors.Count, 0);
            Assert.IsFalse(session.IsDirty);
            Assert.IsTrue(session.IsMessageError);
            StringAssert.Contains("validator error", session.Message);
        }

        [Test]
        public void SavePromptText_Always_NamesTheId()
        {
            var session = OpenLevel001();

            Assert.AreEqual("Save changes to level_001?", session.SavePromptText);
        }

        [Test]
        public void CanAcceptNearest_ImportWithOutliers_OfferedUntilTheNextChange()
        {
            var session = new EditorSession(folder);
            var green = new byte[] { 0, 255, 0, 255 };
            var import = PixelImport.Import(1, 1, green, session.Current.Palette);
            session.Apply("Import PNG", d => BoardTools.SetCells(d, import.ToGrid()));
            session.RememberImport(import);

            Assert.IsTrue(session.CanAcceptNearest);
            Assert.AreSame(import, session.PendingImport);

            session.Apply("Pencil", d => BoardTools.Pencil(d, 0, 0, 1));

            Assert.IsFalse(session.CanAcceptNearest);
            Assert.IsNull(session.PendingImport);
        }

        // New and Open start without the previous draft's PNG import: no outlier report, no Accept nearest.
        [Test]
        public void New_AfterImportWithOutliers_ImportStateCleared()
        {
            var session = SessionWithPendingImport();

            session.New();

            Assert.IsNull(session.PendingImport);
            Assert.IsFalse(session.CanAcceptNearest);
        }

        [Test]
        public void Open_AfterImportWithOutliers_ImportStateCleared()
        {
            var session = SessionWithPendingImport();

            Assert.IsTrue(session.Open(Level001), session.Message);

            Assert.IsNull(session.PendingImport);
            Assert.IsFalse(session.CanAcceptNearest);
        }

        [Test]
        public void CanAcceptNearest_ImportWithoutOutliers_NotOffered()
        {
            var session = new EditorSession(folder);
            var pink = new byte[] { 0xF0, 0x63, 0xB0, 255 };
            var import = PixelImport.Import(1, 1, pink, session.Current.Palette);
            session.Apply("Import PNG", d => BoardTools.SetCells(d, import.ToGrid()));
            session.RememberImport(import);

            Assert.IsFalse(session.CanAcceptNearest);
        }

        private EditorSession SessionWithPendingImport()
        {
            var session = new EditorSession(folder);
            var green = new byte[] { 0, 255, 0, 255 };
            var import = PixelImport.Import(1, 1, green, session.Current.Palette);
            session.Apply("Import PNG", d => BoardTools.SetCells(d, import.ToGrid()));
            session.RememberImport(import);
            Assert.IsTrue(session.CanAcceptNearest, "precondition: an import with outliers is pending");
            return session;
        }

        private EditorSession OpenLevel001()
        {
            var session = new EditorSession(folder);
            Assert.IsTrue(session.Open(Level001), session.Message);
            return session;
        }
    }
}
