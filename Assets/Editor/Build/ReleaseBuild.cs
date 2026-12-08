using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.WebGL;
using UnityEngine;

namespace LoopBlast.EditorTools.Release
{
    /// <summary>
    /// Loop Blast > Build > WebGL Release (Module 50, D85): applies the release settings of
    /// <see cref="ReleaseBuildSettings"/> and the page template (comparing first, saving only what differs), builds the
    /// release WebGL player with Development off into Builds/WebGL-Release (outside Assets, ignored by git), then writes
    /// Builds/WebGL-Release-report.txt. It never uploads. It refuses when the active build target is not Web, so it never
    /// starts a platform switch by surprise.
    /// </summary>
    public static class ReleaseBuild
    {
        /// <summary>The menu path.</summary>
        public const string MenuPath = "Loop Blast/Build/WebGL Release";

        private const string CommandName = "WebGL Release";

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        [MenuItem(MenuPath)]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Fail("Exit Play mode first. Nothing was changed.");
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                Fail($"The active build target is {EditorUserBuildSettings.activeBuildTarget}, not Web. Switch with File > Build Profiles > Web > "
                     + "Switch Platform, then run this command again. Nothing was changed.");
                return;
            }

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Fail("Web Build Support is not installed for this Editor (Unity Hub > Installs > Add modules). Nothing was changed.");
                return;
            }

            var sceneError = CheckScenes();
            if (sceneError != null)
            {
                Fail(sceneError);
                return;
            }

            var changes = new List<string>();
            if (!WebGLTemplateSetup.Apply(changes, out var templateError))
            {
                Fail(templateError);
                return;
            }

            changes.AddRange(ReleaseBuildSettings.ApplyToProject());
            foreach (var change in changes)
            {
                Debug.Log($"{CommandName}: {change}");
            }

            var output = Path.Combine(ProjectRoot, ReleaseBuildSettings.OutputFolder);
            if (Directory.Exists(output))
            {
                // Only this folder: an old build of other settings would leave files the new one does not overwrite.
                Directory.Delete(output, true);
            }

            var previousOptimization = UserBuildSettings.codeOptimization;
            BuildReport report;
            try
            {
                UserBuildSettings.codeOptimization = ReleaseBuildSettings.CodeOptimization;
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
            }
            finally
            {
                // Development builds keep their own (faster to build) code optimization.
                UserBuildSettings.codeOptimization = previousOptimization;
            }

            var text = ReleaseBuildReport.Format(Facts(report, output));
            var reportPath = Path.Combine(ProjectRoot, ReleaseBuildSettings.ReportPath);
            File.WriteAllText(reportPath, text);
            var isSucceeded = report.summary.result == BuildResult.Succeeded;
            if (isSucceeded)
            {
                Debug.Log($"{CommandName}: built into {ReleaseBuildSettings.OutputFolder}; report at {ReleaseBuildSettings.ReportPath}.\n{text}");
            }
            else
            {
                Debug.LogError($"{CommandName}: the build ended with {report.summary.result}; report at {ReleaseBuildSettings.ReportPath}.\n{text}");
            }

            EditorUtility.DisplayDialog(CommandName,
                isSucceeded
                    ? $"Built into {ReleaseBuildSettings.OutputFolder}.\nReport: {ReleaseBuildSettings.ReportPath}"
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

        private static ReleaseBuildFacts Facts(BuildReport report, string output)
        {
            var resources = new PackedTotal(0, 0);
            var textMeshPro = new PackedTotal(0, 0);
            var devLevels = new PackedTotal(0, 0);
            foreach (var packed in report.packedAssets)
            {
                foreach (var asset in packed.contents)
                {
                    var path = asset.sourceAssetPath;
                    if (!ReleaseBuildReport.IsResource(path))
                    {
                        continue;
                    }

                    var bytes = (long)asset.packedSize;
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
            var settings = ReleaseBuildSettings.Summary(ReleaseSettingsSnapshot.ReadProject(),
                PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL), ReleaseBuildSettings.CodeOptimization, PlayerSettings.WebGL.template);
            return new ReleaseBuildFacts(summary.buildEndedAt.ToLocalTime(), Application.unityVersion, PlayerSettings.bundleVersion,
                summary.result.ToString(), summary.totalErrors, summary.totalWarnings, summary.totalTime, settings, files, resources, textMeshPro,
                devLevels);
        }

        private static void Fail(string message)
        {
            Debug.LogError($"{CommandName}: {message}");
            EditorUtility.DisplayDialog(CommandName, message, "OK");
        }
    }
}
