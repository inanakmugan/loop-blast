using System;
using System.IO;
using System.Linq;
using LoopBlast.EditorTools.Release;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.WebGL;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Regression: Loop Blast > Build > WebGL Test left its compression in ProjectSettings.asset (gzip, while the release
    /// was Brotli), because the values were restored in memory only, after the build had saved the project. These tests run
    /// the apply and restore without a build, saving in between as the build does, and check the project's values in memory
    /// and on disk. They restore the project themselves if the class under test does not. Unity only; not in the CI list.
    /// </summary>
    public sealed class BuildOnlySettingsTests
    {
        private const string SettingsFile = "ProjectSettings/ProjectSettings.asset";
        private const string CompressionKey = "webGLCompressionFormat:";

        private WasmCodeOptimization projectOptimization;
        private WebGLCompressionFormat projectCompression;
        private bool isRunInBackground;

        [SetUp]
        public void SetUp()
        {
            projectOptimization = UserBuildSettings.codeOptimization;
            projectCompression = PlayerSettings.WebGL.compressionFormat;
            isRunInBackground = PlayerSettings.runInBackground;
        }

        [TearDown]
        public void TearDown()
        {
            UserBuildSettings.codeOptimization = projectOptimization;
            PlayerSettings.WebGL.compressionFormat = projectCompression;
            AssetDatabase.SaveAssets();
        }

        [Test]
        public void Dispose_AfterTheBuildSavedTheProject_RestoresMemoryAndDisk()
        {
            var borrowed = OtherCompression();
            using (new BuildOnlySettings(OtherOptimization(), borrowed))
            {
                Assert.AreEqual(OtherOptimization(), UserBuildSettings.codeOptimization, "the build's value is set");
                Assert.AreEqual(borrowed, PlayerSettings.WebGL.compressionFormat, "the build's value is set");
                AssetDatabase.SaveAssets();
                Assert.AreEqual((int)borrowed, CompressionOnDisk(), "the build saves the project with the borrowed value");
            }

            AssertRestored();
        }

        [Test]
        public void Dispose_BuildThrows_RestoresMemoryAndDisk()
        {
            Assert.Throws<InvalidOperationException>(() =>
            {
                using (new BuildOnlySettings(OtherOptimization(), OtherCompression()))
                {
                    AssetDatabase.SaveAssets();
                    throw new InvalidOperationException("the build failed");
                }
            });

            AssertRestored();
        }

        [Test]
        public void Dispose_Twice_SecondChangesNothing()
        {
            var settings = new BuildOnlySettings(OtherOptimization(), OtherCompression());
            settings.Dispose();
            PlayerSettings.WebGL.compressionFormat = OtherCompression();

            settings.Dispose();

            Assert.AreEqual(OtherCompression(), PlayerSettings.WebGL.compressionFormat, "a later change of the project is kept");
        }

        private void AssertRestored()
        {
            Assert.AreEqual(projectOptimization, UserBuildSettings.codeOptimization);
            Assert.AreEqual(projectCompression, PlayerSettings.WebGL.compressionFormat);
            Assert.AreEqual((int)projectCompression, CompressionOnDisk(), "the restored value is saved");
            Assert.AreEqual(isRunInBackground, PlayerSettings.runInBackground, "not a build-only value");
        }

        // The test build's value, or the release one when the project happens to hold the test build's already.
        private WasmCodeOptimization OtherOptimization() =>
            projectOptimization != ReleaseBuildSettings.TestCodeOptimization
                ? ReleaseBuildSettings.TestCodeOptimization
                : ReleaseBuildSettings.CodeOptimization;

        // Always a value the project does not hold: both builds are gzip (D94), so the release value would not differ.
        private WebGLCompressionFormat OtherCompression() =>
            projectCompression != ReleaseBuildSettings.TestCompression ? ReleaseBuildSettings.TestCompression : WebGLCompressionFormat.Brotli;

        private static int CompressionOnDisk()
        {
            var root = Path.GetDirectoryName(Application.dataPath) ?? string.Empty;
            var line = File.ReadAllLines(Path.Combine(root, SettingsFile)).Select(text => text.Trim())
                .Single(text => text.StartsWith(CompressionKey, StringComparison.Ordinal));
            return int.Parse(line.Substring(CompressionKey.Length).Trim());
        }
    }
}
