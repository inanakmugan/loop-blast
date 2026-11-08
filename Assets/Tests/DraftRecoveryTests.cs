using System;
using System.IO;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class DraftRecoveryTests
    {
        private string folder;
        private string path;

        [SetUp]
        public void SetUp()
        {
            // Outside the project, so the real recovery file in Library is never touched.
            folder = Path.Combine(Path.GetTempPath(), "LoopBlastTests", nameof(DraftRecoveryTests), Guid.NewGuid().ToString("N"));
            path = Path.Combine(folder, "LoopBlast", "LevelEditorDraft.json");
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
        public void Read_NoFile_NoneAndNoWarning()
        {
            var outcome = DraftRecovery.Read(path, out var session, out var warning);

            Assert.AreEqual(RecoveryOutcome.None, outcome);
            Assert.IsNull(session);
            Assert.IsNull(warning);
        }

        [Test]
        public void WriteThenRead_DirtyHalfFinishedDraft_RestoredWithSnapshotOpenedFromAndColor()
        {
            var current = DraftSnapshotTests.HalfFinished();
            var saved = Draft("AB").WithQueue("A10");

            DraftRecovery.Write(path, new RecoveredSession(current, saved, "level_001", 2));
            var outcome = DraftRecovery.Read(path, out var session, out var warning);

            Assert.AreEqual(RecoveryOutcome.Restored, outcome, warning);
            Assert.IsTrue(session.Current.ContentEquals(current));
            Assert.IsTrue(session.Snapshot.ContentEquals(saved));
            Assert.AreEqual("level_001", session.OpenedFrom);
            Assert.AreEqual(2, session.SelectedColor);
        }

        [Test]
        public void WriteThenRead_NeverSavedDraft_OpenedFromStaysNull()
        {
            var draft = Draft("AB");

            DraftRecovery.Write(path, new RecoveredSession(draft, draft, null, 0));
            DraftRecovery.Read(path, out var session, out _);

            Assert.IsNull(session.OpenedFrom);
        }

        [TestCase("this is not json")]
        [TestCase("{ \"current\": { \"width\": 2, \"height\": 2, \"cells\": [0], \"palette\": [], \"columns\": [] } }")]
        [TestCase("")]
        public void Read_BrokenFile_UnreadableWithOneWarning(string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);

            var outcome = DraftRecovery.Read(path, out var session, out var warning);

            Assert.AreEqual(RecoveryOutcome.Unreadable, outcome);
            Assert.IsNull(session);
            StringAssert.Contains(path, warning);
        }

        // L6 (Module 30): a file that parses but makes rebuilding the draft throw something other than an IO, Argument
        // or Format exception (a 65536 x 65536 board wraps width x height to 0 cells, then the grid exceeds the array
        // limit) is Unreadable too, and Read itself deletes it, so the window always finishes OnEnable.
        [Test]
        public void Read_CorruptFileThrowingAnyException_UnreadableAndFileDeleted()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            const string board = "{ \"width\": 65536, \"height\": 65536, \"cells\": [], \"palette\": [], \"columns\": [] }";
            File.WriteAllText(path, "{ \"current\": " + board + ", \"snapshot\": " + board + " }");

            var outcome = DraftRecovery.Read(path, out var session, out var warning);

            Assert.AreEqual(RecoveryOutcome.Unreadable, outcome);
            Assert.IsNull(session);
            StringAssert.Contains(path, warning);
            Assert.IsFalse(File.Exists(path), "the bad draft file is deleted");
        }

        // After a domain reload the reload file is there: the session comes back exactly and the file is used up.
        [Test]
        public void Start_ReloadFilePresent_RestoresDirtySessionAndDeletesTheFile()
        {
            var current = DraftSnapshotTests.HalfFinished();
            DraftRecovery.Write(path, new RecoveredSession(current, Draft("AB"), "level_001", 2));
            var session = new EditorSession(folder);

            var outcome = DraftRecovery.Start(session, path, out var selectedColor, out var warning);

            Assert.AreEqual(RecoveryOutcome.Restored, outcome, warning);
            Assert.IsTrue(session.Current.ContentEquals(current));
            Assert.IsTrue(session.IsDirty);
            Assert.AreEqual("level_001", session.OpenedFrom);
            Assert.AreEqual(2, selectedColor);
            Assert.IsFalse(File.Exists(path));
        }

        // A fresh open (menu, Play Level > Edit, Unity startup) has no reload file: the New draft stays.
        [Test]
        public void Start_FreshOpenWithoutFile_KeepsTheNewDraft()
        {
            var session = new EditorSession(folder);

            var outcome = DraftRecovery.Start(session, path, out _, out var warning);

            Assert.AreEqual(RecoveryOutcome.None, outcome);
            Assert.IsNull(warning);
            Assert.AreEqual(EditorSession.NewLevelId, session.Current.Id);
            Assert.IsFalse(session.IsDirty);
            Assert.IsNull(session.OpenedFrom);
        }

        // Closing the window after a discard (or a save) deletes the file, so the next open starts fresh.
        [Test]
        public void Start_AfterTheWindowClosedAndDeletedTheFile_KeepsTheNewDraft()
        {
            DraftRecovery.Write(path, new RecoveredSession(DraftSnapshotTests.HalfFinished(), Draft("AB"), "level_001", 2));
            DraftRecovery.Delete(path);
            var session = new EditorSession(folder);

            var outcome = DraftRecovery.Start(session, path, out _, out _);

            Assert.AreEqual(RecoveryOutcome.None, outcome);
            Assert.AreEqual(EditorSession.NewLevelId, session.Current.Id);
            Assert.IsFalse(session.IsDirty);
        }

        [Test]
        public void Start_UnreadableFile_NewDraftWarningAndFileDeleted()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "this is not json");
            var session = new EditorSession(folder);

            var outcome = DraftRecovery.Start(session, path, out _, out var warning);

            Assert.AreEqual(RecoveryOutcome.Unreadable, outcome);
            Assert.IsNotNull(warning);
            Assert.AreEqual(EditorSession.NewLevelId, session.Current.Id);
            Assert.IsFalse(File.Exists(path));
        }

        [Test]
        public void Delete_ExistingAndMissingFile_GoneWithoutThrowing()
        {
            DraftRecovery.Write(path, new RecoveredSession(Draft("A"), Draft("A"), null, 0));

            DraftRecovery.Delete(path);
            DraftRecovery.Delete(path);

            Assert.IsFalse(File.Exists(path));
        }
    }
}
