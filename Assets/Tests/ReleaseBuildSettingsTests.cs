using System;
using System.IO;
using System.Linq;
using LoopBlast.EditorTools;
using LoopBlast.EditorTools.Release;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.WebGL;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 (D85): the release build profile, defined in code, holds the values the audit settled: Development off,
    /// Brotli with the decompression fallback off (answer 2), explicitly thrown exceptions, the Module 32 page template,
    /// data caching on, no diagnostics, symbols or threads, Disk Size with LTO, "Loop Blast" by "Inan Akmugan" (answer 4);
    /// it builds Menu then Game into a git-ignored folder outside Assets. Nothing here changes the project.
    /// </summary>
    public sealed class ReleaseBuildSettingsTests
    {
        private const string GitIgnoreBuildsLine = "/[Bb]uilds/";

        [Test]
        public void Expected_ReleaseValues_MatchTheAudit()
        {
            var expected = ReleaseBuildSettings.Expected();

            Assert.AreEqual("Inan Akmugan", expected.CompanyName);
            Assert.AreEqual("Loop Blast", expected.ProductName);
            Assert.AreEqual(WebGLCompressionFormat.Brotli, expected.Compression);
            Assert.IsFalse(expected.IsDecompressionFallback, "answer 2: .br files, the host sends Content-Encoding: br");
            Assert.AreEqual(WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly, expected.ExceptionSupport);
            Assert.IsTrue(expected.IsDataCaching);
            Assert.IsFalse(expected.IsDiagnosticsShown);
            Assert.AreEqual(WebGLDebugSymbolMode.Off, expected.DebugSymbolMode);
            Assert.IsFalse(expected.IsThreadsSupport, "the WebGL rule: no threads");
            Assert.IsFalse(expected.IsNameFilesAsHashes);
            Assert.AreEqual(WasmCodeOptimization.DiskSizeLTO, ReleaseBuildSettings.CodeOptimization);
        }

        [Test]
        public void Options_DevelopmentOff()
        {
            Assert.AreEqual(BuildOptions.None, ReleaseBuildSettings.Options & BuildOptions.Development);
            Assert.AreEqual(BuildOptions.None, ReleaseBuildSettings.Options & BuildOptions.AutoRunPlayer, "the command never runs or uploads");
        }

        [Test]
        public void Differences_MatchingSnapshot_Empty()
        {
            CollectionAssert.IsEmpty(ReleaseBuildSettings.Differences(ReleaseBuildSettings.Expected()));
        }

        [Test]
        public void Differences_OneSettingDiffers_NamesIt()
        {
            var e = ReleaseBuildSettings.Expected();
            var fallbackOn = new ReleaseSettingsSnapshot(e.CompanyName, e.ProductName, e.Compression, true, e.ExceptionSupport, e.IsDataCaching,
                e.IsDiagnosticsShown, e.DebugSymbolMode, e.IsThreadsSupport, e.IsNameFilesAsHashes);
            var gzip = new ReleaseSettingsSnapshot(e.CompanyName, e.ProductName, WebGLCompressionFormat.Gzip, e.IsDecompressionFallback,
                e.ExceptionSupport, e.IsDataCaching, e.IsDiagnosticsShown, e.DebugSymbolMode, e.IsThreadsSupport, e.IsNameFilesAsHashes);
            var oldNames = new ReleaseSettingsSnapshot("DefaultCompany", "loop-blast", e.Compression, e.IsDecompressionFallback,
                e.ExceptionSupport, e.IsDataCaching, e.IsDiagnosticsShown, e.DebugSymbolMode, e.IsThreadsSupport, e.IsNameFilesAsHashes);

            CollectionAssert.AreEqual(new[] { "Decompression Fallback True -> False" }, ReleaseBuildSettings.Differences(fallbackOn));
            CollectionAssert.AreEqual(new[] { "Compression Format Gzip -> Brotli" }, ReleaseBuildSettings.Differences(gzip));
            CollectionAssert.AreEqual(new[] { "Company Name DefaultCompany -> Inan Akmugan", "Product Name loop-blast -> Loop Blast" },
                ReleaseBuildSettings.Differences(oldNames));
        }

        [Test]
        public void Differences_EverySettingDiffers_OneLineEach()
        {
            var different = new ReleaseSettingsSnapshot("a", "b", WebGLCompressionFormat.Disabled, true, WebGLExceptionSupport.None, false, true,
                WebGLDebugSymbolMode.External, true, true);

            Assert.AreEqual(10, ReleaseBuildSettings.Differences(different).Count);
        }

        [Test]
        public void Scenes_MenuThenGame_AsTheBuildList()
        {
            CollectionAssert.AreEqual(new[] { "Assets/Scenes/Menu.unity", "Assets/Scenes/Game.unity" }, ReleaseBuildSettings.Scenes());
            var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            CollectionAssert.AreEqual(ReleaseBuildSettings.Scenes(), enabled, "Loop Blast > Setup Menu Scene wrote the same list");
        }

        [Test]
        public void OutputFolder_OutsideAssetsAndIgnoredByGit()
        {
            StringAssert.StartsWith("Builds/", ReleaseBuildSettings.OutputFolder);
            StringAssert.StartsWith("Builds/", ReleaseBuildSettings.ReportPath);
            Assert.IsFalse(ReleaseBuildSettings.ReportPath.StartsWith(ReleaseBuildSettings.OutputFolder + "/", StringComparison.Ordinal),
                "the report sits beside the build folder, so the folder zips as it is");
            var root = Path.GetDirectoryName(Application.dataPath) ?? string.Empty;
            var gitIgnore = File.ReadAllLines(Path.Combine(root, ".gitignore"));
            CollectionAssert.Contains(gitIgnore.Select(line => line.Trim()).ToArray(), GitIgnoreBuildsLine);
        }

        [Test]
        public void Template_IsThePageTemplate()
        {
            Assert.AreEqual("PROJECT:LoopBlast", WebGLTemplateSetup.TemplateSetting);
            Assert.IsTrue(AssetDatabase.IsValidFolder(WebGLTemplateSetup.TemplateFolder));
        }
    }
}
