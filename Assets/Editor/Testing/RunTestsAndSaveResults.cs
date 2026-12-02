using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace LoopBlast.EditorTools.Testing
{
    /// <summary>
    /// Loop Blast > Dev > Run Tests And Save Results (Module 41 review tooling): runs every Edit Mode test, then every
    /// Play Mode test, through the Test Framework's TestRunnerApi and writes the results to Claude outputs/tests.txt
    /// (the one before becomes tests_previous.txt), then shows the counts in a dialog. The owner's Test Runner window
    /// settings are not touched. The run's progress lives in SessionState and the result callbacks are registered again
    /// on every domain load, so a reload during the Play Mode run loses nothing. A Play Mode run that is stopped or
    /// errors still writes tests.txt with what had run and says it did not finish. Editor only.
    /// </summary>
    [InitializeOnLoad]
    public static class RunTestsAndSaveResults
    {
        /// <summary>The command's menu path.</summary>
        public const string MenuPath = "Loop Blast/Dev/Run Tests And Save Results";

        /// <summary>The folder of tests.txt under the project root.</summary>
        public const string OutputsFolder = "Claude outputs";

        /// <summary>The Edit Mode section's name.</summary>
        public const string EditModeName = "Edit Mode";

        /// <summary>The Play Mode section's name.</summary>
        public const string PlayModeName = "Play Mode";

        private const string CommandName = "Run Tests And Save Results";
        private const string StageKey = "LoopBlast.TestRun.Stage";
        private const string TimeKey = "LoopBlast.TestRun.Time";
        private const string EditKey = "LoopBlast.TestRun.Edit";
        private const string PlayKey = "LoopBlast.TestRun.Play";
        private const string DialogKey = "LoopBlast.TestRun.Dialog";
        private const string EditStage = "edit";
        private const string PlayStage = "play";
        private const string DialogStage = "dialog";

        static RunTestsAndSaveResults()
        {
            // The Test Framework keeps its callbacks only for one domain; this object holds no state of its own.
            new ResultCallbacks().Register();
        }

        private static string Stage => SessionState.GetString(StageKey, string.Empty);

        private static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? string.Empty, OutputsFolder);

        [MenuItem(MenuPath)]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Tell("Stop Play Mode first, then run Run Tests And Save Results again.");
                return;
            }

            if (EditorApplication.isCompiling)
            {
                Tell("Unity is compiling scripts; run this again when it has finished.");
                return;
            }

            if (Stage == EditStage || Stage == PlayStage)
            {
                Tell("A test run started by this command is still in progress.");
                return;
            }

            if (!TestResultsFile.TryRotate(Folder, out var error))
            {
                Tell(error);
                return;
            }

            SessionState.SetString(TimeKey, DateTime.Now.ToString("o"));
            SessionState.EraseString(EditKey);
            SessionState.EraseString(PlayKey);
            if (EditorUtility.scriptCompilationFailed)
            {
                const string reason = "the scripts have compile errors";
                Finish(ModeResult.NotRun(EditModeName, reason), ModeResult.NotRun(PlayModeName, reason));
                return;
            }

            SessionState.SetString(StageKey, EditStage);
            if (!TryExecute(TestMode.EditMode, out var executeError))
            {
                Finish(ModeResult.NotRun(EditModeName, executeError), ModeResult.NotRun(PlayModeName, "the Edit Mode run could not start"));
            }
        }

        private static bool TryExecute(TestMode mode, out string error)
        {
            try
            {
                var api = ScriptableObject.CreateInstance<TestRunnerApi>();
                api.Execute(new ExecutionSettings(new Filter { testMode = mode }));
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        // The Edit Mode run is done: its section is kept, then the Play Mode run starts on the next editor tick.
        private static void StartPlayMode()
        {
            if (Stage != PlayStage)
            {
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Finish(Load(EditKey, EditModeName), ModeResult.NotRun(PlayModeName, "the Editor was already in Play Mode"));
                return;
            }

            if (!TryExecute(TestMode.PlayMode, out var error))
            {
                Finish(Load(EditKey, EditModeName), ModeResult.NotRun(PlayModeName, error));
            }
        }

        // Writes tests.txt and shows the counts (at once in Edit Mode, else when the Editor is back in Edit Mode).
        private static void Finish(ModeResult edit, ModeResult play)
        {
            SessionState.EraseString(EditKey);
            SessionState.EraseString(PlayKey);
            var time = DateTime.TryParse(SessionState.GetString(TimeKey, string.Empty), null, System.Globalization.DateTimeStyles.RoundtripKind,
                out var started)
                ? started
                : DateTime.Now;
            var path = Path.Combine(Folder, TestResultsFile.LatestName);
            var message = TestResultsText.SummaryLine(edit) + "\n" + TestResultsText.SummaryLine(play) + "\n\n" +
                          (TestResultsFile.TryWrite(Folder, TestResultsText.Lines(time, new[] { edit, play }), out var error)
                              ? "Saved to " + path
                              : "The results could not be saved: " + error);
            Debug.Log($"{CommandName}: {message.Replace('\n', ' ')}");
            SessionState.SetString(DialogKey, message);
            SessionState.SetString(StageKey, DialogStage);
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += ShowDialog;
            }
        }

        private static void ShowDialog()
        {
            EditorApplication.delayCall -= ShowDialog;
            if (Stage != DialogStage || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            var message = SessionState.GetString(DialogKey, string.Empty);
            SessionState.EraseString(StageKey);
            SessionState.EraseString(DialogKey);
            SessionState.EraseString(TimeKey);
            Tell(message);
        }

        /// <summary>A mode's result from the Test Framework's result tree: the root's counts and every failed or inconclusive test.</summary>
        internal static ModeResult FromTree(string mode, ITestResultAdaptor root)
        {
            var result = new ModeResult
            {
                mode = mode, hasRun = true, isFinished = true, passed = root.PassCount, failed = root.FailCount, skipped = root.SkipCount,
                inconclusive = root.InconclusiveCount, durationSeconds = root.Duration
            };
            var pending = new Stack<ITestResultAdaptor>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node.HasChildren)
                {
                    foreach (var child in node.Children)
                    {
                        pending.Push(child);
                    }

                    continue;
                }

                AddIfFailed(result, node);
            }

            result.failures.Sort((a, b) => string.CompareOrdinal(a.fullName, b.fullName));
            return result;
        }

        private static void AddIfFailed(ModeResult result, ITestResultAdaptor node)
        {
            if (node.TestStatus == TestStatus.Failed || node.TestStatus == TestStatus.Inconclusive)
            {
                result.failures.Add(new TestFailure
                {
                    fullName = node.FullName, status = node.TestStatus.ToString(), message = node.Message, stackTrace = node.StackTrace
                });
            }
        }

        private static ModeResult Load(string key, string mode)
        {
            var json = SessionState.GetString(key, string.Empty);
            var loaded = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<ModeResult>(json);
            return loaded ?? ModeResult.NotRun(mode, "its results were lost");
        }

        private static void Save(string key, ModeResult result) => SessionState.SetString(key, JsonUtility.ToJson(result));

        private static void Tell(string message) => EditorUtility.DisplayDialog(CommandName, message, "OK");

        // The Test Framework's callbacks for this command's runs; runs started elsewhere are ignored (no stage set).
        private sealed class ResultCallbacks : IErrorCallbacks
        {
            public void Register()
            {
                TestRunnerApi.RegisterTestCallback(this);
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                AssemblyReloadEvents.beforeAssemblyReload += Unregister;
            }

            public void RunStarted(ITestAdaptor testsToRun)
            {
                if (Stage == PlayStage)
                {
                    Save(PlayKey, new ModeResult { mode = PlayModeName, hasRun = true, isFinished = false });
                }
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            // Play Mode only: each finished test is kept at once, so a stopped run still reports what had run.
            public void TestFinished(ITestResultAdaptor result)
            {
                if (Stage != PlayStage || result.HasChildren)
                {
                    return;
                }

                var partial = Load(PlayKey, PlayModeName);
                partial.hasRun = true;
                switch (result.TestStatus)
                {
                    case TestStatus.Passed:
                        partial.passed++;
                        break;
                    case TestStatus.Failed:
                        partial.failed++;
                        break;
                    case TestStatus.Skipped:
                        partial.skipped++;
                        break;
                    default:
                        partial.inconclusive++;
                        break;
                }

                partial.durationSeconds += result.Duration;
                AddIfFailed(partial, result);
                Save(PlayKey, partial);
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                switch (Stage)
                {
                    case EditStage:
                        Save(EditKey, FromTree(EditModeName, result));
                        SessionState.SetString(StageKey, PlayStage);
                        EditorApplication.delayCall += StartPlayMode;
                        break;
                    case PlayStage:
                        Finish(Load(EditKey, EditModeName), FromTree(PlayModeName, result));
                        break;
                }
            }

            public void OnError(string message)
            {
                switch (Stage)
                {
                    case EditStage:
                        var edit = new ModeResult { mode = EditModeName, hasRun = true, isFinished = false, unfinishedReason = message };
                        Finish(edit, ModeResult.NotRun(PlayModeName, "the Edit Mode run did not finish"));
                        break;
                    case PlayStage:
                        Finish(Load(EditKey, EditModeName), Unfinished(message));
                        break;
                }
            }

            // Back in Edit Mode: a Play Mode run that never reported its end was stopped; a finished one shows its dialog.
            private static void OnPlayModeStateChanged(PlayModeStateChange change)
            {
                if (change != PlayModeStateChange.EnteredEditMode)
                {
                    return;
                }

                // In this Test Framework (1.6) a Play Mode run reports its end inside Play Mode, before this event.
                if (Stage == PlayStage)
                {
                    Finish(Load(EditKey, EditModeName), Unfinished("Play Mode ended before the run reported its end."));
                }

                if (Stage == DialogStage)
                {
                    EditorApplication.delayCall += ShowDialog;
                }
            }

            private static ModeResult Unfinished(string reason)
            {
                var partial = Load(PlayKey, PlayModeName);
                if (!partial.hasRun)
                {
                    return ModeResult.NotRun(PlayModeName, reason);
                }

                partial.isFinished = false;
                partial.unfinishedReason = reason;
                return partial;
            }

            private void Unregister()
            {
                TestRunnerApi.UnregisterTestCallback(this);
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                AssemblyReloadEvents.beforeAssemblyReload -= Unregister;
            }
        }
    }
}
