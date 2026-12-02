using System;
using System.IO;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// Loop Blast > Dev > Capture All Dialogs (Module 41 review tooling): plays the game, opens every dialog in a fixed
    /// state and saves the Game view of each to Claude outputs/screens/latest, with index.txt next to them; the run
    /// before moves to previous. Editor only; nothing of it reaches a player build or runs during normal play.
    /// Starts only from Edit Mode, with Play set to start from the Menu scene (PlayStartScene). The owner's save is
    /// protected: its keys are backed up to Library/LoopBlast (written, read back, compared) and only then cleared, so
    /// the run starts as a new player; they are restored on the way back to Edit Mode, also after a failure or a Stop,
    /// and on the next Editor load if the Editor went down mid-run. The summary dialog says what was saved and skipped.
    /// </summary>
    [InitializeOnLoad]
    public static class CaptureAllDialogs
    {
        /// <summary>The command's menu path.</summary>
        public const string MenuPath = "Loop Blast/Dev/Capture All Dialogs";

        /// <summary>The output folder under the project root.</summary>
        public const string ScreensFolder = "Claude outputs/screens";

        /// <summary>The save backup under the project root (Library is never committed).</summary>
        public const string BackupFile = "Library/LoopBlast/CaptureSaveBackup.txt";

        private const string CommandName = "Capture All Dialogs";
        private const string PendingKey = "LoopBlast.Capture.Pending";
        private const string SummaryKey = "LoopBlast.Capture.Summary";
        private const string ProgressKey = "LoopBlast.Capture.Progress";

        static CaptureAllDialogs()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Unsubscribe;

            // A backup with no run in this Editor session: the Editor went down mid-run. SessionState is empty after
            // a restart, so a run in progress never takes this path.
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !SessionState.GetBool(PendingKey, false) && File.Exists(BackupPath))
            {
                EditorApplication.delayCall += RecoverAfterCrash;
            }
        }

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        private static string BackupPath => Path.Combine(ProjectRoot, BackupFile);

        private static string ScreensRoot => Path.GetFullPath(Path.Combine(ProjectRoot, ScreensFolder));

        /// <summary>The runner's summary, shown when the Editor is back in Edit Mode.</summary>
        internal static void LeaveSummary(string summary) => SessionState.SetString(SummaryKey, summary ?? string.Empty);

        /// <summary>Images saved so far, for the summary of a run that was stopped.</summary>
        internal static void LeaveProgress(int savedCount) => SessionState.SetInt(ProgressKey, savedCount);

        [MenuItem(MenuPath)]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Tell("Stop Play Mode first, then run Capture All Dialogs again. The run starts Play Mode itself, on a set-aside save.");
                return;
            }

            if (EditorApplication.isCompiling)
            {
                Tell("Unity is compiling scripts; run Capture All Dialogs again when it has finished.");
                return;
            }

            if (SessionState.GetBool(PendingKey, false))
            {
                Tell("A capture run is already in progress.");
                return;
            }

            if (File.Exists(BackupPath))
            {
                RecoverAfterCrash();
                return;
            }

            var config = AssetDatabase.LoadAssetAtPath<DialogCaptureConfig>(DialogCaptureConfig.AssetPath);
            if (config == null)
            {
                Tell($"{DialogCaptureConfig.AssetPath} is missing. Run {DialogCaptureConfigDefaults.MenuPath.Replace("/", " > ")} once, then run this again.");
                return;
            }

            var configErrors = config.Validate();
            if (configErrors.Count > 0)
            {
                Tell($"{DialogCaptureConfig.AssetPath} is invalid: {string.Join(" ", configErrors)}");
                return;
            }

            if (!CanBuildList(out var listError))
            {
                Tell(listError);
                return;
            }

            PlayStartScene.Refresh();
            var start = EditorSceneManager.playModeStartScene;
            if (start == null || AssetDatabase.GetAssetPath(start) != BuildSceneList.MenuScenePath)
            {
                Tell("Play does not start from the Menu scene right now (a Play Level or level list choice is set, Menu.unity is " +
                     "missing, or the Test Runner's scene is open). Clear that, then run Capture All Dialogs again.");
                return;
            }

            if (!CaptureFolders.TryRotate(ScreensRoot, out var folderError))
            {
                Tell(folderError + "\n\nNothing was captured and the save was not touched.");
                return;
            }

            // The save is cleared only once its backup was written, read back and matched.
            var storage = new PlayerPrefsTextStorage();
            if (!CaptureSaveGuard.TryBackUp(storage, SaveKeys.All(), BackupPath, out var backupError))
            {
                Tell(backupError + "\n\nThe run did not start and the save was not touched.");
                return;
            }

            if (!CaptureSaveGuard.TryClear(storage, SaveKeys.All(), out var clearError))
            {
                var isRestored = CaptureSaveGuard.TryRestore(storage, BackupPath, out var restoreError);
                Tell(clearError + "\n\nThe run did not start. " + RestoredText(isRestored, restoreError));
                return;
            }

            SessionState.SetBool(PendingKey, true);
            SessionState.EraseString(SummaryKey);
            SessionState.EraseInt(ProgressKey);
            EditorApplication.EnterPlaymode();
            EditorApplication.delayCall += CheckPlayModeStarted;
        }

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

        // Play Mode refused to start (compile errors, for example): the save goes back at once.
        private static void CheckPlayModeStarted()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && SessionState.GetBool(PendingKey, false))
            {
                FinishRun("Play Mode did not start (are there compile errors?). Nothing was captured.");
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(PendingKey, false))
            {
                return;
            }

            switch (change)
            {
                case PlayModeStateChange.EnteredPlayMode:
                    var config = AssetDatabase.LoadAssetAtPath<DialogCaptureConfig>(DialogCaptureConfig.AssetPath);
                    if (config == null)
                    {
                        LeaveSummary($"{DialogCaptureConfig.AssetPath} disappeared before the run started.");
                        EditorApplication.ExitPlaymode();
                        return;
                    }

                    new DialogCaptureRunner(config, CaptureFolders.LatestOf(ScreensRoot)).Begin();
                    break;
                case PlayModeStateChange.EnteredEditMode:
                    FinishRun(null);
                    break;
            }
        }

        // Back in Edit Mode: the save is restored first, then the summary is shown.
        private static void FinishRun(string problem)
        {
            SessionState.EraseBool(PendingKey);
            var isRestored = CaptureSaveGuard.TryRestore(new PlayerPrefsTextStorage(), BackupPath, out var restoreError);
            var summary = problem ?? SessionState.GetString(SummaryKey, string.Empty);
            if (string.IsNullOrEmpty(summary))
            {
                summary = $"The run ended before it finished; {SessionState.GetInt(ProgressKey, 0)} images were saved to " +
                          CaptureFolders.LatestOf(ScreensRoot) + ".";
            }

            SessionState.EraseString(SummaryKey);
            SessionState.EraseInt(ProgressKey);
            var message = summary + "\n\n" + RestoredText(isRestored, restoreError);
            if (isRestored)
            {
                Debug.Log($"{CommandName}: {message}");
            }
            else
            {
                Debug.LogError($"{CommandName}: {message}");
            }

            EditorUtility.DisplayDialog(CommandName, message, "OK");
        }

        private static void RecoverAfterCrash()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(BackupPath))
            {
                return;
            }

            var isRestored = CaptureSaveGuard.TryRestore(new PlayerPrefsTextStorage(), BackupPath, out var error);
            var message = "An earlier capture run did not finish (the Editor closed during it). " + RestoredText(isRestored, error) +
                          (isRestored ? "\n\nRun Capture All Dialogs again for new images." : string.Empty);
            if (isRestored)
            {
                Debug.Log($"{CommandName}: {message}");
            }
            else
            {
                Debug.LogError($"{CommandName}: {message}");
            }

            EditorUtility.DisplayDialog(CommandName, message, "OK");
        }

        private static string RestoredText(bool isRestored, string error) =>
            isRestored
                ? "Your saved data was restored exactly as it was."
                : $"Your saved data could NOT be restored: {error} The backup is kept at {BackupPath}; nothing will overwrite it, " +
                  "and the next Editor load or run of this command tries again.";

        private static void Tell(string message) => EditorUtility.DisplayDialog(CommandName, message, "OK");

        private static void Unsubscribe()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.delayCall -= RecoverAfterCrash;
            EditorApplication.delayCall -= CheckPlayModeStarted;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
        }
    }
}
