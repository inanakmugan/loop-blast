using System;
using System.IO;
using System.Linq;
using LoopBlast.EditorTools.ImageToLevel;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.ImageToLevel;
using LoopBlast.Simulation;
using NUnit.Framework;
using UnityEngine;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    /// <summary>
    /// The Image to Level panel (through its model; the window itself is not
    /// opened, because closing it deletes the owner's draft recovery file) and
    /// the batch command's core run on test images written into a temp folder,
    /// and write nothing outside their targets.
    /// </summary>
    public sealed class ImageToLevelEditorTests
    {
        private string root;
        private string project;
        private string source;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "LoopBlastTests", nameof(ImageToLevelEditorTests), Guid.NewGuid().ToString("N"));
            project = Path.Combine(root, "project");
            source = Path.Combine(root, "showcase");
            Directory.CreateDirectory(Path.Combine(project, "Assets", "Resources", "Levels"));
            Directory.CreateDirectory(source);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }

        private static ImageToLevelInputs Inputs() => new ImageToLevelInputs(FastLoopSettings(), Master, SimConfigData.Default);

        private string[] AllFiles() => Directory.GetFiles(root, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).ToArray();

        [Test]
        public void PanelModel_ConvertTestImage_ResultBoardAndDraftNoFilesWritten()
        {
            var path = Path.Combine(source, "badge.png");
            File.WriteAllBytes(path, ImageFiles.EncodePng(Badge()));
            var before = AllFiles();
            var panel = new ImageToLevelPanelModel(Inputs(), Options());
            try
            {
                Assert.IsTrue(panel.LoadImage(path, out var loadError), loadError);
                Assert.IsNotNull(panel.SourceTexture);

                var result = panel.Convert(null, out var error);

                Assert.IsNull(error);
                Assert.IsNotNull(result.Level, ShowcaseReport.VerdictLine(result));
                Assert.IsNotNull(panel.BoardTexture);
                Assert.AreEqual("img_badge", panel.ResultDraft().Id);
                CollectionAssert.AreEqual(before, AllFiles());
            }
            finally
            {
                panel.Release();
            }

            Assert.IsNull(panel.SourceTexture);
        }

        [Test]
        public void PanelModel_ConvertWithoutImage_Error()
        {
            var panel = new ImageToLevelPanelModel(Inputs(), Options());
            Assert.IsNull(panel.Convert(null, out var error));
            Assert.IsNotNull(error);
        }

        [Test]
        public void PanelModel_CancelAtOnce_KeepsTheResultCancelled()
        {
            var path = Path.Combine(source, "badge.png");
            File.WriteAllBytes(path, ImageFiles.EncodePng(Badge()));
            var panel = new ImageToLevelPanelModel(Inputs(), Options());
            try
            {
                panel.LoadImage(path, out _);
                var result = panel.Convert((label, progress) => true, out _);
                Assert.IsTrue(result.Cancelled);
                Assert.AreEqual(0, result.Tries.Count);
            }
            finally
            {
                panel.Release();
            }
        }

        [Test]
        public void Batch_TestFolder_WritesOnlyIntoTheRunFolder()
        {
            File.WriteAllBytes(Path.Combine(source, "badge.png"), ImageFiles.EncodePng(Badge()));
            File.WriteAllBytes(Path.Combine(source, "noise.png"), ImageFiles.EncodePng(new SyntheticImage(24, 24).Noise(5).Build()));
            File.WriteAllText(Path.Combine(source, "broken.jpg"), "not an image");
            File.WriteAllText(Path.Combine(source, "notes.txt"), "ignored");
            var runFolder = OutputPaths.RunFolder(project, source);
            var before = AllFiles();

            var result = ImageFolderBatch.Run(source, runFolder, project, Options(), Inputs(), null);

            Assert.IsNull(result.Error);
            CollectionAssert.AreEqual(new[] { "badge.png", "broken.jpg", "noise.png" }, result.Entries.Select(e => e.FileName).ToArray());
            var added = AllFiles().Except(before).ToArray();
            Assert.IsTrue(added.All(f => Path.GetFullPath(f).StartsWith(runFolder, StringComparison.OrdinalIgnoreCase)), string.Join("\n", added));
            CollectionAssert.IsEmpty(Directory.GetFiles(Path.Combine(project, "Assets"), "*", SearchOption.AllDirectories));
            Assert.IsTrue(File.Exists(Path.Combine(runFolder, OutputPaths.ReportFile)));
            Assert.IsTrue(File.Exists(Path.Combine(runFolder, OutputPaths.LevelsFolder, "img_badge.json")));
            Assert.IsTrue(File.Exists(Path.Combine(runFolder, OutputPaths.ImagesFolder, "img_badge" + OutputPaths.BoardSuffix)));
            Assert.IsTrue(File.Exists(Path.Combine(runFolder, OutputPaths.ImagesFolder, "img_noise" + OutputPaths.SourceSuffix)));
        }

        [Test]
        public void Batch_RunTwice_SecondRunWritesNothing()
        {
            File.WriteAllBytes(Path.Combine(source, "badge.png"), ImageFiles.EncodePng(Badge()));
            var runFolder = OutputPaths.RunFolder(project, source);
            ImageFolderBatch.Run(source, runFolder, project, Options(), Inputs(), null);

            var second = ImageFolderBatch.Run(source, runFolder, project, Options(), Inputs(), null);

            CollectionAssert.IsEmpty(second.Written);
        }

        [Test]
        public void Batch_RunFolderUnderAssets_RefusedAndNothingWritten()
        {
            File.WriteAllBytes(Path.Combine(source, "badge.png"), ImageFiles.EncodePng(Badge()));
            var before = AllFiles();

            var result = ImageFolderBatch.Run(source, Path.Combine(project, "Assets", "Resources", "Levels"), project, Options(), Inputs(), null);

            StringAssert.Contains("Refusing to write under Assets", result.Error);
            CollectionAssert.AreEqual(before, AllFiles());
        }

        [Test]
        public void Config_NewInstance_HoldsTheDefaults()
        {
            var config = ScriptableObject.CreateInstance<ImageToLevelConfig>();
            try
            {
                CollectionAssert.IsEmpty(ImageToLevelSettings.Differences(config.Values, new ImageToLevelSettingsValues()));
                Assert.IsTrue(config.ToSettings().IsValid);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void EditorSession_OpenUnsaved_DirtyDraftNoFileWritten()
        {
            var levels = Path.Combine(root, "levels");
            Directory.CreateDirectory(levels);
            var session = new EditorSession(levels);
            var draft = new DraftQueueBuilder().Build(
                LevelAssembly.BuildBoard(Grid("0000000000"), new[] { Master[0] }),
                new QueueRequest("img_one", "One", LoopBlast.ImageToLevel.QueueProfile.Mixed, 1, 1, 5, 5)).Level;

            session.OpenUnsaved(LevelDraft.FromLevel(draft));

            Assert.IsTrue(session.IsDirty);
            Assert.IsNull(session.OpenedFrom);
            Assert.AreEqual("img_one", session.Current.Id);
            Assert.AreEqual(0, session.History.UndoCount);
            CollectionAssert.IsEmpty(Directory.GetFiles(levels));
        }
    }
}
