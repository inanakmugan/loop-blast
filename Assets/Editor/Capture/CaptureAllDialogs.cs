using System;
using System.IO;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using UnityEditor;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// Loop Blast > Dev > Capture All Dialogs (Module 41 review tooling): plays the game, opens every dialog in a fixed
    /// state and saves the Game view of each to Claude outputs/screens/latest, with index.txt next to them; the run
    /// before moves to previous. Editor only; nothing of it reaches a player build or runs during normal play.
    /// <see cref="CaptureRun"/> sets the owner's save aside, starts Play Mode and restores the save afterwards. The
    /// summary dialog says what was saved and skipped.
    /// </summary>
    public static class CaptureAllDialogs
    {
        /// <summary>The command's menu path.</summary>
        public const string MenuPath = "Loop Blast/Dev/Capture All Dialogs";

        /// <summary>The output folder under the project root.</summary>
        public const string ScreensFolder = "Claude outputs/screens";

        /// <summary>The job's id across the domain reload.</summary>
        internal const string JobId = "dialogs";

        private const string CommandName = "Capture All Dialogs";

        private static string ScreensRoot => Path.GetFullPath(Path.Combine(CaptureRun.ProjectRoot, ScreensFolder));

        /// <summary>The command as a job of the shared run.</summary>
        internal static CaptureJob CreateJob()
        {
            var latest = CaptureFolders.LatestOf(ScreensRoot);
            return new CaptureJob(JobId, CommandName, latest, CanBuildList,
                (out string error) => CaptureFolders.TryRotate(ScreensRoot, out error),
                config => new DialogCaptureRunner(config, latest));
        }

        [MenuItem(MenuPath)]
        private static void Run() => CaptureRun.Start(CreateJob());

        // The tutorial data the capture list comes from must load before the save is touched.
        private static bool CanBuildList(out string error)
        {
            var uiConfig = AssetDatabase.LoadAssetAtPath<UiConfig>(SceneSetup.UiConfigPath);
            if (uiConfig == null)
            {
                error = $"{SceneSetup.UiConfigPath} is missing; run Loop Blast > Setup Menu Scene.";
                return false;
            }

            try
            {
                var script = TutorialScriptLoader.Load(UnlockSchedule.Default, uiConfig);
                _ = new DialogCaptureList(script, UnlockSchedule.Default, LevelTierTable.Default);
            }
            catch (InvalidOperationException exception)
            {
                error = "The capture list could not be built: " + exception.Message;
                return false;
            }

            error = null;
            return true;
        }
    }
}
