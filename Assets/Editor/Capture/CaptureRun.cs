using System;
using System.IO;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>One step a capture command adds before the run; false with the reason stops the run.</summary>
    internal delegate bool CaptureStep(out string error);

    /// <summary>What a capture command adds to the shared run (<see cref="CaptureRun"/>): its name, its output and its runner.</summary>
    internal sealed class CaptureJob
    {
        /// <summary>A job; <paramref name="check"/> runs before anything is touched, <paramref name="prepareOutput"/> just before the save.</summary>
        public CaptureJob(string id, string commandName, string outputFolder, CaptureStep check, CaptureStep prepareOutput,
            Func<DialogCaptureConfig, CaptureRunner> createRunner)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            CommandName = commandName ?? throw new ArgumentNullException(nameof(commandName));
            OutputFolder = outputFolder ?? throw new ArgumentNullException(nameof(outputFolder));
            Check = check ?? throw new ArgumentNullException(nameof(check));
            PrepareOutput = prepareOutput ?? throw new ArgumentNullException(nameof(prepareOutput));
            CreateRunner = createRunner ?? throw new ArgumentNullException(nameof(createRunner));
        }

        /// <summary>Names the job across the domain reload of entering Play Mode.</summary>
        public string Id { get; }

        /// <summary>The command's name in dialogs and logs.</summary>
        public string CommandName { get; }

        /// <summary>The full path of the folder the images end up in.</summary>
        public string OutputFolder { get; }

        /// <summary>Checks the job's own data.</summary>
        public CaptureStep Check { get; }

        /// <summary>Readies the output folders.</summary>
        public CaptureStep PrepareOutput { get; }

        /// <summary>Creates the Play Mode half.</summary>
        public Func<DialogCaptureConfig, CaptureRunner> CreateRunner { get; }
    }

    /// <summary>
    /// The Edit Mode half of every capture command (Module 41, shared since Module 51). Starts only from Edit Mode, with
    /// Play set to start from the Menu scene (PlayStartScene). The owner's save is protected: its keys are backed up to
    /// Library/LoopBlast (written, read back, compared) and only then cleared, so the run starts as a new player; they are
    /// restored on the way back to Edit Mode, also after a failure or a Stop, and on the next Editor load if the Editor
    /// went down mid-run. All commands share the one backup file, so two runs can never overlap.
    /// </summary>
    [InitializeOnLoad]
    internal static class CaptureRun
    {
        /// <summary>The save backup under the project root (Library is never committed).</summary>
        public const string BackupFile = "Library/LoopBlast/CaptureSaveBackup.txt";

        private const string RecoveryTitle = "Capture";
        private const string PendingKey = "LoopBlast.Capture.Pending";
        private const string JobKey = "LoopBlast.Capture.Job";
        private const string SummaryKey = "LoopBlast.Capture.Summary";
        private const string ProgressKey = "LoopBlast.Capture.Progress";

        static CaptureRun()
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

        /// <summary>The project folder.</summary>
        public static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        /// <summary>Whether the save is set aside in a readable backup.</summary>
        public static bool HasVerifiedBackup => CaptureSaveGuard.HasVerifiedBackup(BackupPath);

        private static string BackupPath => Path.Combine(ProjectRoot, BackupFile);

        /// <summary>The runner's summary, shown when the Editor is back in Edit Mode.</summary>
        public static void LeaveSummary(string summary) => SessionState.SetString(SummaryKey, summary ?? string.Empty);

        /// <summary>Images saved so far, for the summary of a run that was stopped.</summary>
        public static void LeaveProgress(int savedCount) => SessionState.SetInt(ProgressKey, savedCount);

        /// <summary>Checks everything, sets the save aside and enters Play Mode; says why in a dialog when it cannot.</summary>
        public static void Start(CaptureJob job)
        {
            var name = job.CommandName;
            var refusal = CaptureStartCheck.CommandRefusal(
                name, EditorApplication.isPlayingOrWillChangePlaymode, EditorApplication.isCompiling, SessionState.GetBool(PendingKey, false));
            if (refusal != null)
            {
                Tell(name, refusal);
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
                Tell(name, $"{DialogCaptureConfig.AssetPath} is missing. Run {DialogCaptureConfigDefaults.MenuPath.Replace("/", " > ")} once, then run this again.");
                return;
            }

            var configErrors = config.Validate();
            if (configErrors.Count > 0)
            {
                Tell(name, $"{DialogCaptureConfig.AssetPath} is invalid: {string.Join(" ", configErrors)}");
                return;
            }

            if (!job.Check(out var checkError))
            {
                Tell(name, checkError);
                return;
            }

            PlayStartScene.Refresh();
            var start = EditorSceneManager.playModeStartScene;
            if (start == null || AssetDatabase.GetAssetPath(start) != BuildSceneList.MenuScenePath)
            {
                Tell(name, "Play does not start from the Menu scene right now (a Play Level or level list choice is set, Menu.unity is " +
                           $"missing, or the Test Runner's scene is open). Clear that, then run {name} again.");
                return;
            }

            if (!job.PrepareOutput(out var folderError))
            {
                Tell(name, folderError + "\n\nNothing was captured and the save was not touched.");
                return;
            }

            // The save is cleared only once its backup was written, read back and matched.
            var storage = new PlayerPrefsTextStorage();
            if (!CaptureSaveGuard.TryBackUp(storage, SaveKeys.All(), BackupPath, out var backupError))
            {
                Tell(name, backupError + "\n\nThe run did not start and the save was not touched.");
                return;
            }

            if (!CaptureSaveGuard.TryClear(storage, SaveKeys.All(), out var clearError))
            {
                var isRestored = CaptureSaveGuard.TryRestore(storage, BackupPath, out var restoreError);
                Tell(name, clearError + "\n\nThe run did not start. " + RestoredText(isRestored, restoreError));
                return;
            }

            SessionState.SetBool(PendingKey, true);
            SessionState.SetString(JobKey, job.Id);
            SessionState.EraseString(SummaryKey);
            SessionState.EraseInt(ProgressKey);
            EditorApplication.EnterPlaymode();
            EditorApplication.delayCall += CheckPlayModeStarted;
        }

        // The job of the run in progress: entering Play Mode reloads the scripts, so only its id survives.
        private static CaptureJob PendingJob()
        {
            switch (SessionState.GetString(JobKey, string.Empty))
            {
                case PortfolioShots.JobId:
                    return PortfolioShots.CreateJob();
                case MeasurePerformance.JobId:
                    return MeasurePerformance.CreateJob();
                default:
                    return CaptureAllDialogs.CreateJob();
            }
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

                    if (!PendingJob().CreateRunner(config).TryBegin(out var refusal))
                    {
                        LeaveSummary(refusal);
                        EditorApplication.ExitPlaymode();
                    }

                    break;
                case PlayModeStateChange.EnteredEditMode:
                    FinishRun(null);
                    break;
            }
        }

        // Back in Edit Mode: the save is restored first, then the summary is shown.
        private static void FinishRun(string problem)
        {
            var job = PendingJob();
            SessionState.EraseBool(PendingKey);
            SessionState.EraseString(JobKey);
            var isRestored = CaptureSaveGuard.TryRestore(new PlayerPrefsTextStorage(), BackupPath, out var restoreError);
            var summary = problem ?? SessionState.GetString(SummaryKey, string.Empty);
            if (string.IsNullOrEmpty(summary))
            {
                summary = $"The run ended before it finished; {SessionState.GetInt(ProgressKey, 0)} images were saved to {job.OutputFolder}.";
            }

            SessionState.EraseString(SummaryKey);
            SessionState.EraseInt(ProgressKey);
            Report(job.CommandName, summary + "\n\n" + RestoredText(isRestored, restoreError), isRestored);
        }

        private static void RecoverAfterCrash()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(BackupPath))
            {
                return;
            }

            var isRestored = CaptureSaveGuard.TryRestore(new PlayerPrefsTextStorage(), BackupPath, out var error);
            var message = "An earlier capture run did not finish (the Editor closed during it). " + RestoredText(isRestored, error) +
                          (isRestored ? "\n\nRun the capture command again for new images." : string.Empty);
            Report(RecoveryTitle, message, isRestored);
        }

        private static void Report(string title, string message, bool isRestored)
        {
            if (isRestored)
            {
                Debug.Log($"{title}: {message}");
            }
            else
            {
                Debug.LogError($"{title}: {message}");
            }

            Tell(title, message);
        }

        private static string RestoredText(bool isRestored, string error) =>
            isRestored
                ? "Your saved data was restored exactly as it was."
                : $"Your saved data could NOT be restored: {error} The backup is kept at {BackupPath}; nothing will overwrite it, " +
                  "and the next Editor load or run of a capture command tries again.";

        private static void Tell(string title, string message) => EditorUtility.DisplayDialog(title, message, "OK");

        private static void Unsubscribe()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.delayCall -= RecoverAfterCrash;
            EditorApplication.delayCall -= CheckPlayModeStarted;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
        }
    }
}
