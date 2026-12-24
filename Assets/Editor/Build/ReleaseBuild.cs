using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.WebGL;
using UnityEngine;

namespace LoopBlast.EditorTools.Release
{
    /// <summary>
    /// What Loop Blast > Build > WebGL Release and WebGL Test (Module 50 device fixes) each set for themselves: the
    /// command's name, the code optimization and compression set for the build only, the output folder, the report path and
    /// whether the report carries the test warning. The compression is gzip in both (D94), each from its own constant.
    /// Everything else is the release build.
    /// </summary>
    public readonly struct WebGLBuildKind
    {
        /// <summary>Creates a kind.</summary>
        public WebGLBuildKind(string commandName, WasmCodeOptimization codeOptimization, WebGLCompressionFormat compression, string outputFolder,
            string reportPath, bool isTestBuild)
        {
            CommandName = commandName;
            CodeOptimization = codeOptimization;
            Compression = compression;
            OutputFolder = outputFolder;
            ReportPath = reportPath;
            IsTestBuild = isTestBuild;
        }

        /// <summary>The release build (Module 50, D85).</summary>
        public static WebGLBuildKind Release => new WebGLBuildKind("WebGL Release", ReleaseBuildSettings.CodeOptimization,
            ReleaseBuildSettings.Compression, ReleaseBuildSettings.OutputFolder, ReleaseBuildSettings.ReportPath, false);

        /// <summary>The device test build: no LTO, its own folder and report; gzip whatever the release build uses.</summary>
        public static WebGLBuildKind Test => new WebGLBuildKind("WebGL Test", ReleaseBuildSettings.TestCodeOptimization,
            ReleaseBuildSettings.TestCompression, ReleaseBuildSettings.TestOutputFolder, ReleaseBuildSettings.TestReportPath, true);

        /// <summary>The dialog and log name.</summary>
        public string CommandName { get; }

        /// <summary>The wasm code optimization, set for the build and restored after.</summary>
        public WasmCodeOptimization CodeOptimization { get; }

        /// <summary>The compression, set for the build and restored after (the project keeps the release value).</summary>
        public WebGLCompressionFormat Compression { get; }

        /// <summary>The build folder, relative to the project root.</summary>
        public string OutputFolder { get; }

        /// <summary>The report file, relative to the project root.</summary>
        public string ReportPath { get; }

        /// <summary>Whether the report starts with the test build warning.</summary>
        public bool IsTestBuild { get; }
    }

    /// <summary>
    /// Loop Blast > Build > WebGL Release (Module 50, D85): applies the release settings of
    /// <see cref="ReleaseBuildSettings"/> and the page template (comparing first, saving only what differs), builds the
    /// release WebGL player with Development off into Builds/WebGL-Release (outside Assets, ignored by git), then writes
    /// Builds/WebGL-Release-report.txt. It never uploads. It refuses when the active build target is not Web, so it never
    /// starts a platform switch by surprise. Loop Blast > Build > WebGL Test (<see cref="TestBuild"/>) runs the same steps
    /// with the <see cref="WebGLBuildKind.Test"/> differences.
    /// </summary>
    public static class ReleaseBuild
    {
        /// <summary>The menu path.</summary>
        public const string MenuPath = "Loop Blast/Build/WebGL Release";

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        [MenuItem(MenuPath)]
        private static void Run() => Build(WebGLBuildKind.Release);

        /// <summary>Checks, applies the release settings and template, builds <paramref name="kind"/> and writes its report.</summary>
        internal static void Build(WebGLBuildKind kind)
        {
            var commandName = kind.CommandName;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Fail(commandName, "Exit Play mode first. Nothing was changed.");
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                Fail(commandName, $"The active build target is {EditorUserBuildSettings.activeBuildTarget}, not Web. Switch with File > Build Profiles > Web > "
                     + "Switch Platform, then run this command again. Nothing was changed.");
                return;
            }

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Fail(commandName, "Web Build Support is not installed for this Editor (Unity Hub > Installs > Add modules). Nothing was changed.");
                return;
            }

            var sceneError = CheckScenes();
            if (sceneError != null)
            {
                Fail(commandName, sceneError);
                return;
            }

            var changes = new List<string>();
            if (!WebGLTemplateSetup.Apply(changes, out var templateError))
            {
                Fail(commandName, templateError);
                return;
            }

            changes.AddRange(ReleaseBuildSettings.ApplyToProject());
            foreach (var change in changes)
            {
                Debug.Log($"{commandName}: {change}");
            }

            var output = Path.Combine(ProjectRoot, kind.OutputFolder);
            if (Directory.Exists(output))
            {
                // Only this folder: an old build of other settings would leave files the new one does not overwrite.
                Directory.Delete(output, true);
            }

            BuildReport report;
            ReleaseBuildFacts facts;

            // Development builds keep their own (faster to build) code optimization; the project keeps the release
            // compression, in memory and on disk, however the build ends.
            using (new BuildOnlySettings(kind.CodeOptimization, kind.Compression))
            {
                var scenes = ReleaseBuildSettings.Scenes();
                var scenePaths = new string[scenes.Count];
                for (var i = 0; i < scenes.Count; i++)
                {
                    scenePaths[i] = scenes[i];
                }

                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenePaths,
                    locationPathName = output,
                    target = BuildTarget.WebGL,
                    targetGroup = BuildTargetGroup.WebGL,
                    options = ReleaseBuildSettings.Options
                });

                // Read while the build's own values are still set, so the report states what was built.
                facts = Facts(report, output, kind.CodeOptimization);
            }

            var text = ReleaseBuildReport.Format(facts, kind.IsTestBuild);
            var reportPath = Path.Combine(ProjectRoot, kind.ReportPath);
            File.WriteAllText(reportPath, text);
            var isSucceeded = report.summary.result == BuildResult.Succeeded;
            if (isSucceeded)
            {
                Debug.Log($"{commandName}: built into {kind.OutputFolder}; report at {kind.ReportPath}.\n{text}");
            }
            else
            {
                Debug.LogError($"{commandName}: the build ended with {report.summary.result}; report at {kind.ReportPath}.\n{text}");
            }

            EditorUtility.DisplayDialog(commandName,
                isSucceeded
                    ? $"Built into {kind.OutputFolder}.\nReport: {kind.ReportPath}"
                    : $"The build ended with {report.summary.result}; see the Console.",
                "OK");
        }

        // The build scene list must be exactly the release scenes, enabled and in order (Loop Blast > Setup Menu Scene writes it).
        private static string CheckScenes()
        {
            var expected = ReleaseBuildSettings.Scenes();
            var enabled = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    enabled.Add(scene.path);
                }
            }

            var isSame = enabled.Count == expected.Count;
            for (var i = 0; isSame && i < expected.Count; i++)
            {
                isSame = string.Equals(enabled[i], expected[i], StringComparison.Ordinal);
            }

            return isSame
                ? null
                : $"The build scene list is [{string.Join(", ", enabled)}], expected [{string.Join(", ", expected)}]; run Loop Blast > Setup Menu Scene. "
                  + "Nothing was changed.";
        }

        private static ReleaseBuildFacts Facts(BuildReport report, string output, WasmCodeOptimization codeOptimization)
        {
            var resources = new PackedTotal(0, 0);
            var textMeshPro = new PackedTotal(0, 0);
            var devLevels = new PackedTotal(0, 0);

            // One asset can be packed as several objects (a texture and its sprites); the report states them together.
            var assets = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var packed in report.packedAssets)
            {
                foreach (var asset in packed.contents)
                {
                    var path = asset.sourceAssetPath;
                    var bytes = (long)asset.packedSize;
                    if (!string.IsNullOrEmpty(path))
                    {
                        assets.TryGetValue(path, out var known);
                        assets[path] = known + bytes;
                    }

                    if (!ReleaseBuildReport.IsResource(path))
                    {
                        continue;
                    }

                    resources = resources.Plus(bytes);
                    if (ReleaseBuildReport.IsTextMeshProResource(path))
                    {
                        textMeshPro = textMeshPro.Plus(bytes);
                    }

                    if (ReleaseBuildReport.IsDevLevel(path))
                    {
                        devLevels = devLevels.Plus(bytes);
                    }
                }
            }

            var summary = report.summary;
            var files = Directory.Exists(output) ? ReleaseBuildReport.ReadFolder(output) : new BuildFileSize[0];
            var settings = ReleaseBuildSettings.Summary(ReleaseSettingsSnapshot.ReadProject(), codeOptimization, PlayerSettings.WebGL.template);

            // A build that failed leaves the class list of an earlier one behind.
            var missingClasses = summary.result == BuildResult.Succeeded ? CodeMadeClasses.MissingFromBuild() : null;
            return new ReleaseBuildFacts(summary.buildEndedAt.ToLocalTime(), Application.unityVersion, PlayerSettings.bundleVersion,
                summary.result.ToString(), summary.totalErrors, summary.totalWarnings, summary.totalTime, settings, files, resources, textMeshPro,
                devLevels, assets, missingClasses);
        }

        private static void Fail(string commandName, string message)
        {
            Debug.LogError($"{commandName}: {message}");
            EditorUtility.DisplayDialog(commandName, message, "OK");
        }
    }
}
