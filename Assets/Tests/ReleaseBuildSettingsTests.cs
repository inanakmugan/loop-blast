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
    /// gzip (D94) with the decompression fallback off (answer 2), explicitly thrown exceptions, the Module 32 page template,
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
            Assert.AreEqual(WebGLCompressionFormat.Gzip, expected.Compression, "D94: itch.io does not send Brotli files on as they are");
            Assert.IsFalse(expected.IsDecompressionFallback, "answer 2: .gz files, the host sends Content-Encoding: gzip");
            Assert.AreEqual(WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly, expected.ExceptionSupport);
            Assert.IsTrue(expected.IsDataCaching);
            Assert.IsFalse(expected.IsDiagnosticsShown);
            Assert.AreEqual(WebGLDebugSymbolMode.Off, expected.DebugSymbolMode);
            Assert.IsFalse(expected.IsThreadsSupport, "the WebGL rule: no threads");
            Assert.IsFalse(expected.IsNameFilesAsHashes);
            Assert.IsTrue(expected.IsRunInBackground, "Module 50 device fixes: a blur (the itch.io fullscreen button) never stops drawing");
            Assert.AreEqual(WasmCodeOptimization.DiskSizeLTO, ReleaseBuildSettings.CodeOptimization);
            Assert.AreEqual(ManagedStrippingLevel.Medium, expected.Stripping, "Module 54 (D93); both build commands apply it");
        }

        // Module 50 device fixes: the test build differs from the release build only in code optimization, folder, report
        // and the report's warning line. Both are gzip (D94), the test build by its own constant.
        [Test]
        public void TestKind_NoLtoGzipOwnFolderAndReport()
        {
            var test = WebGLBuildKind.Test;
            var release = WebGLBuildKind.Release;

            Assert.AreEqual(WasmCodeOptimization.BuildTimes, test.CodeOptimization);
            Assert.AreEqual(WebGLCompressionFormat.Gzip, test.Compression);
            Assert.AreEqual("Builds/WebGL-Test", test.OutputFolder);
            Assert.AreEqual("Builds/WebGL-Test-report.txt", test.ReportPath);
            Assert.IsTrue(test.IsTestBuild);
            Assert.AreEqual(ReleaseBuildSettings.CodeOptimization, release.CodeOptimization);
            Assert.AreEqual(ReleaseBuildSettings.Compression, release.Compression);
            Assert.AreEqual(ReleaseBuildSettings.OutputFolder, release.OutputFolder);
            Assert.AreEqual(ReleaseBuildSettings.ReportPath, release.ReportPath);
            Assert.IsFalse(release.IsTestBuild);
            Assert.IsFalse(test.ReportPath.StartsWith(test.OutputFolder + "/", StringComparison.Ordinal), "the report sits beside the folder");
        }

        [Test]
        public void Differences_RunInBackgroundOff_NamesIt()
        {
            var e = ReleaseBuildSettings.Expected();
            var off = new ReleaseSettingsSnapshot(e.CompanyName, e.ProductName, e.Compression, e.IsDecompressionFallback, e.ExceptionSupport,
                e.IsDataCaching, e.IsDiagnosticsShown, e.DebugSymbolMode, e.IsThreadsSupport, e.IsNameFilesAsHashes, false, e.Stripping);

            CollectionAssert.AreEqual(new[] { "Run In Background False -> True" }, ReleaseBuildSettings.Differences(off));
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
                e.IsDiagnosticsShown, e.DebugSymbolMode, e.IsThreadsSupport, e.IsNameFilesAsHashes, e.IsRunInBackground, e.Stripping);
            var brotli = new ReleaseSettingsSnapshot(e.CompanyName, e.ProductName, WebGLCompressionFormat.Brotli, e.IsDecompressionFallback,
                e.ExceptionSupport, e.IsDataCaching, e.IsDiagnosticsShown, e.DebugSymbolMode, e.IsThreadsSupport, e.IsNameFilesAsHashes,
                e.IsRunInBackground, e.Stripping);
            var oldNames = new ReleaseSettingsSnapshot("DefaultCompany", "loop-blast", e.Compression, e.IsDecompressionFallback,
                e.ExceptionSupport, e.IsDataCaching, e.IsDiagnosticsShown, e.DebugSymbolMode, e.IsThreadsSupport, e.IsNameFilesAsHashes,
                e.IsRunInBackground, e.Stripping);

            CollectionAssert.AreEqual(new[] { "Decompression Fallback True -> False" }, ReleaseBuildSettings.Differences(fallbackOn));
            CollectionAssert.AreEqual(new[] { "Compression Format Brotli -> Gzip" }, ReleaseBuildSettings.Differences(brotli));
            CollectionAssert.AreEqual(new[] { "Company Name DefaultCompany -> Inan Akmugan", "Product Name loop-blast -> Loop Blast" },
                ReleaseBuildSettings.Differences(oldNames));
        }

        [Test]
        public void Differences_EverySettingDiffers_OneLineEach()
        {
            var different = new ReleaseSettingsSnapshot("a", "b", WebGLCompressionFormat.Disabled, true, WebGLExceptionSupport.None, false, true,
                WebGLDebugSymbolMode.External, true, true, false, ManagedStrippingLevel.Minimal);

            Assert.AreEqual(12, ReleaseBuildSettings.Differences(different).Count);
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
