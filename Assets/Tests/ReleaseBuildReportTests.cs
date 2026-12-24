using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using LoopBlast.EditorTools.Release;
using NUnit.Framework;
using UnityEditor;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50: the release build report states the build and data sizes on disk and uncompressed, the Unity version,
    /// the version Settings shows and the Resources it packs, dev levels included; the folder reader decompresses .br and
    /// .gz files in memory.
    /// </summary>
    public sealed class ReleaseBuildReportTests
    {
        private const string FolderPrefix = "TempReleaseReport";
        private const int SampleBytes = 4096;
        private const long Megabyte = 1024 * 1024;

        private string folder;

        [SetUp]
        public void SetUp()
        {
            TempAssetFolder.DeleteLeftovers(FolderPrefix);
            folder = TempAssetFolder.NewPath(FolderPrefix);
            AssetDatabase.CreateFolder(TempAssetFolder.Parent, Path.GetFileName(folder));
        }

        [TearDown]
        public void TearDown() => TempAssetFolder.Delete(folder);

        [Test]
        public void Format_SucceededBuild_SizesVersionsAndDevLevels()
        {
            var files = new[]
            {
                new BuildFileSize("Build/WebGL-Release.data.br", 2 * Megabyte, true, 6 * Megabyte),
                new BuildFileSize("Build/WebGL-Release.wasm.br", 3 * Megabyte, true, 12 * Megabyte),
                new BuildFileSize("index.html", Megabyte, false, 0)
            };
            var facts = new ReleaseBuildFacts(new DateTime(2026, 12, 8, 14, 3, 0), "6000.3.25f1", "1.0", "Succeeded", 0, 2,
                TimeSpan.FromSeconds(312), "Development off", files, new PackedTotal(80, 3 * Megabyte), new PackedTotal(9, 2 * Megabyte),
                new PackedTotal(19, Megabyte / 4));

            var text = ReleaseBuildReport.Format(facts);

            StringAssert.Contains("Built 2026-12-08 14:03, Unity 6000.3.25f1, version 1.0", text);
            StringAssert.Contains("Result Succeeded, 0 errors, 2 warnings, 5 min 12 s", text);
            StringAssert.Contains("Settings: Development off", text);
            StringAssert.Contains("Build/WebGL-Release.wasm.br 3.00 MB / 12.00 MB", text);
            StringAssert.Contains("index.html 1.00 MB" + Environment.NewLine, text);
            StringAssert.Contains("Download total (on disk): 6.00 MB; uncompressed total: 19.00 MB", text);
            StringAssert.Contains("Data size (uncompressed): 6.00 MB", text);
            StringAssert.Contains("dev levels 19 assets, 0.25 MB (shipped, unreachable in a release build)", text);
        }

        // Module 50 device fixes: only the test build's report starts with the warning line.
        [Test]
        public void Format_TestBuild_FirstLineIsTheWarning()
        {
            var facts = new ReleaseBuildFacts(new DateTime(2026, 12, 8), "6000.3.25f1", "1.0", "Succeeded", 0, 0, TimeSpan.Zero, "s",
                new BuildFileSize[0], new PackedTotal(0, 0), new PackedTotal(0, 0), new PackedTotal(0, 0));

            var test = ReleaseBuildReport.Format(facts, true).Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            var release = ReleaseBuildReport.Format(facts).Split(new[] { Environment.NewLine }, StringSplitOptions.None);

            Assert.AreEqual(ReleaseBuildReport.TestBuildWarning, test[0]);
            StringAssert.Contains("Never upload", test[0]);
            StringAssert.Contains("test build", test[1]);
            Assert.AreEqual("Loop Blast WebGL release build", release[0]);
            CollectionAssert.DoesNotContain(release, ReleaseBuildReport.TestBuildWarning);
        }

        [Test]
        public void Format_FailedBuildWithoutFiles_SaysSoAndUnknownData()
        {
            var facts = new ReleaseBuildFacts(new DateTime(2026, 12, 8), "6000.3.25f1", "1.0", "Failed", 3, 0, TimeSpan.Zero, "Development off",
                new BuildFileSize[0], new PackedTotal(0, 0), new PackedTotal(0, 0), new PackedTotal(0, 0));

            var text = ReleaseBuildReport.Format(facts);

            StringAssert.Contains("Result Failed, 3 errors", text);
            StringAssert.Contains("Data size (uncompressed): unknown", text);
        }

        [Test]
        public void Format_UndecompressableFile_UncompressedTotalUnknown()
        {
            var files = new[] { new BuildFileSize("Build/x.wasm.br", Megabyte, true, BuildFileSize.Unknown) };
            var facts = new ReleaseBuildFacts(new DateTime(2026, 12, 8), "v", "1.0", "Succeeded", 0, 0, TimeSpan.Zero, "s", files,
                new PackedTotal(0, 0), new PackedTotal(0, 0), new PackedTotal(0, 0));

            StringAssert.Contains("uncompressed total: unknown", ReleaseBuildReport.Format(facts));
        }

        // Module 54: the assets that take the most room, largest first, no more than thirty.
        [Test]
        public void Format_LargestAssets_ListsThirtyBySize()
        {
            var assets = Enumerable.Range(1, ReleaseBuildReport.LargestAssetCount + 1).ToDictionary(i => $"Assets/a{i:00}.png", i => i * Megabyte);

            var lines = Lines(FactsWith(assets, null));

            var first = Array.IndexOf(lines, "Largest assets in the data (uncompressed), 30 of 31:");
            Assert.GreaterOrEqual(first, 0);
            Assert.AreEqual("  Assets/a31.png 31.00 MB", lines[first + 1]);
            Assert.AreEqual("  Assets/a02.png 2.00 MB", lines[first + ReleaseBuildReport.LargestAssetCount]);
            Assert.IsFalse(lines.Any(line => line.Contains("a01.png")), "the smallest is left out");
        }

        [Test]
        public void Format_MissingClass_Warns()
        {
            var lines = Lines(FactsWith(null, new[] { new CodeMadeClass("SortingGroup", "Core", "BotView.DrawAsOneUnit") }));

            var warning = lines.Single(line => line.StartsWith("WARNING", StringComparison.Ordinal));
            StringAssert.Contains("SortingGroup", warning);
            StringAssert.Contains("BotView.DrawAsOneUnit", warning);
        }

        // "Not checked" is never reported as "fine".
        [Test]
        public void Format_NoClassList_SaysNotChecked()
        {
            StringAssert.Contains("Engine classes the code makes: not checked", ReleaseBuildReport.Format(FactsWith(null, null)));
            StringAssert.Contains("Engine classes the code makes: all in the build",
                ReleaseBuildReport.Format(FactsWith(null, new CodeMadeClass[0])));
        }

        private static ReleaseBuildFacts FactsWith(IReadOnlyDictionary<string, long> assets, IReadOnlyList<CodeMadeClass> missing) =>
            new ReleaseBuildFacts(new DateTime(2026, 12, 24), "v", "1.0", "Succeeded", 0, 0, TimeSpan.Zero, "s", new BuildFileSize[0],
                new PackedTotal(0, 0), new PackedTotal(0, 0), new PackedTotal(0, 0), assets, missing);

        private static string[] Lines(ReleaseBuildFacts facts) =>
            ReleaseBuildReport.Format(facts).Split(new[] { Environment.NewLine }, StringSplitOptions.None);

        [Test]
        public void ReadFolder_BrotliGzipAndPlainFiles_DecompressedSizes()
        {
            // Written with System.IO and never imported; deleting the folder asset removes them with it.
            var full = Path.GetFullPath(folder);
            Directory.CreateDirectory(Path.Combine(full, "Build"));
            var content = new byte[SampleBytes];
            File.WriteAllBytes(Path.Combine(full, "Build", "a.data.br"), Compress(content, true));
            File.WriteAllBytes(Path.Combine(full, "Build", "a.framework.js.gz"), Compress(content, false));
            File.WriteAllBytes(Path.Combine(full, "index.html"), content);
            File.WriteAllBytes(Path.Combine(full, "Build", "broken.wasm.br"), new byte[] { 1, 2, 3 });

            var sizes = ReleaseBuildReport.ReadFolder(full);

            Assert.AreEqual(4, sizes.Count);
            Assert.AreEqual("Build/a.data.br", sizes[0].Path);
            Assert.IsTrue(sizes[0].IsCompressed);
            Assert.AreEqual(SampleBytes, sizes[0].UncompressedBytes);
            Assert.Less(sizes[0].OnDiskBytes, SampleBytes);
            Assert.AreEqual("Build/a.framework.js.gz", sizes[1].Path);
            Assert.AreEqual(SampleBytes, sizes[1].UncompressedBytes);
            Assert.AreEqual("Build/broken.wasm.br", sizes[2].Path);
            Assert.AreEqual(BuildFileSize.Unknown, sizes[2].UncompressedBytes, "a file that does not decompress is unknown, not a failure");
            Assert.AreEqual("index.html", sizes[3].Path);
            Assert.IsFalse(sizes[3].IsCompressed);
            Assert.AreEqual(SampleBytes, sizes[3].UncompressedBytes);
        }

        [TestCase("Assets/Resources/Levels/dev_big40.json", true, true, false)]
        [TestCase("Assets/Resources/Levels/level_001.json", true, false, false)]
        [TestCase("Assets/TextMesh Pro/Resources/TMP Settings.asset", true, false, true)]
        [TestCase("Assets/Art/UI/UiKit.asset", false, false, false)]
        public void Classify_PackedAssetPath(string path, bool isResource, bool isDevLevel, bool isTextMeshPro)
        {
            Assert.AreEqual(isResource, ReleaseBuildReport.IsResource(path));
            Assert.AreEqual(isDevLevel, ReleaseBuildReport.IsDevLevel(path));
            Assert.AreEqual(isTextMeshPro, ReleaseBuildReport.IsTextMeshProResource(path));
        }

        private static byte[] Compress(byte[] content, bool isBrotli)
        {
            using (var output = new MemoryStream())
            {
                using (var stream = isBrotli
                           ? (Stream)new BrotliStream(output, CompressionLevel.Optimal, true)
                           : new GZipStream(output, CompressionLevel.Optimal, true))
                {
                    stream.Write(content, 0, content.Length);
                }

                return output.ToArray();
            }
        }
    }
}
