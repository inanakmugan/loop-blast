using System;
using System.IO;
using LoopBlast.Core;
using LoopBlast.EditorTools;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class LevelFilesTests
    {
        private string folder;

        [SetUp]
        public void SetUp()
        {
            // Outside Assets, so the Editor never imports these files and the real levels are never rewritten.
            folder = Path.Combine(Path.GetTempPath(), "LoopBlastTests", nameof(LevelFilesTests), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [TestCase("level_001")]
        [TestCase("dev_links")]
        [TestCase("dev_hard")]
        [TestCase("dev_keys")]
        [TestCase("dev_doors")]
        [TestCase("dev_pipes")]
        [TestCase("dev_snake")]
        [TestCase("dev_tube")]
        [TestCase("dev_ice")]
        [TestCase("dev_pipe_chain")]
        [TestCase("dev_perf")]
        [TestCase("dev_planks")]
        [TestCase("dev_pipe_sizes")]
        [TestCase("dev_big40_elements")]
        public void LoadThenSave_NoEdits_ByteIdentical(string name)
        {
            var path = CopyShipped(name);
            var original = File.ReadAllBytes(path);

            var load = LevelFiles.Load(folder, name);
            var save = LevelFiles.Save(folder, load.Draft);

            Assert.IsTrue(load.Succeeded, load.Error);
            Assert.IsTrue(save.Succeeded, string.Join("\n", save.Problems));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(path));
        }

        [TestCase("level_001")]
        [TestCase("dev_links")]
        [TestCase("dev_hard")]
        [TestCase("dev_keys")]
        [TestCase("dev_doors")]
        [TestCase("dev_pipes")]
        [TestCase("dev_snake")]
        [TestCase("dev_tube")]
        [TestCase("dev_ice")]
        [TestCase("dev_pipe_chain")]
        [TestCase("dev_perf")]
        [TestCase("dev_planks")]
        [TestCase("dev_pipe_sizes")]
        [TestCase("dev_big40_elements")]
        public void Save_NewFile_LfWithFinalNewlineSameContent(string name)
        {
            var shipped = File.ReadAllText(LevelCatalog.PathOf(LevelCatalog.DefaultFolder, name));
            var draft = LevelFiles.Load(LevelCatalog.DefaultFolder, name).Draft;

            var save = LevelFiles.Save(folder, draft);

            Assert.IsTrue(save.Succeeded, string.Join("\n", save.Problems));
            var written = File.ReadAllText(save.Path);
            Assert.AreEqual(shipped.Replace("\r\n", "\n").TrimEnd('\n') + "\n", written);
        }

        [Test]
        public void Save_EditedCrLfFileWithoutFinalNewline_KeepsBoth()
        {
            var path = Path.Combine(folder, "level_001.json");
            var text = File.ReadAllText(LevelCatalog.PathOf(LevelCatalog.DefaultFolder, "level_001"));
            File.WriteAllText(path, text.Replace("\r\n", "\n").TrimEnd('\n').Replace("\n", "\r\n"));
            var draft = LevelFiles.Load(folder, "level_001").Draft;
            draft.Name = "Renamed";

            LevelFiles.Save(folder, draft);

            var written = File.ReadAllText(path);
            StringAssert.Contains("\"Renamed\"", written);
            StringAssert.Contains("\r\n", written);
            Assert.AreEqual(-1, written.Replace("\r\n", string.Empty).IndexOf('\n'));
            Assert.IsFalse(written.EndsWith("\n", StringComparison.Ordinal));
        }

        [Test]
        public void Save_StructuralProblem_BlockedAndNothingWritten()
        {
            var draft = Draft("AB").WithQueue("A10");
            draft.Id = "Bad Id";

            var save = LevelFiles.Save(folder, draft);

            Assert.IsFalse(save.Succeeded);
            Assert.IsNull(save.Path);
            Assert.AreEqual(1, save.Problems.Count);
            Assert.AreEqual(0, Directory.GetFiles(folder).Length);
        }

        [Test]
        public void Save_ValidatorErrors_SavedAndReturned()
        {
            var draft = Draft("AB").WithQueue("A10");
            draft.Id = "draft_test";

            var save = LevelFiles.Save(folder, draft);

            Assert.IsTrue(save.Succeeded, string.Join("\n", save.Problems));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "draft_test.json")));
            Assert.IsTrue(ContainsCode(save, LevelValidator.AmmoMismatch));
        }

        [Test]
        public void Load_MalformedFile_ReturnsErrorWithoutThrowing()
        {
            File.WriteAllText(Path.Combine(folder, "broken.json"), "{ not json");

            var load = LevelFiles.Load(folder, "broken");

            Assert.IsFalse(load.Succeeded);
            Assert.IsNull(load.Draft);
            StringAssert.Contains("broken.json", load.Error);
        }

        [Test]
        public void Load_MissingFile_ReturnsError()
        {
            var load = LevelFiles.Load(folder, "missing");

            Assert.IsFalse(load.Succeeded);
        }

        private string CopyShipped(string name)
        {
            var target = Path.Combine(folder, name + ".json");
            File.Copy(LevelCatalog.PathOf(LevelCatalog.DefaultFolder, name), target);
            return target;
        }

        private static bool ContainsCode(SaveResult save, string code)
        {
            foreach (var error in save.ValidationErrors)
            {
                if (error.Code == code)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
