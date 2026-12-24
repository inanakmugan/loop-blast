using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LoopBlast.Runtime;
using LoopBlast.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// The Play Mode half every capture command shares (Module 41, shared since Module 51). Created by
    /// <see cref="CaptureRun"/> when Play Mode has started from the Menu scene on a cleared save; advances one step per
    /// <see cref="EditorApplication.update"/>. Each scenario starts a new player through the Dev tools, reaches its states
    /// through the game's own taps and test hooks and saves the Game view. A state that does not appear within the
    /// config's timeout skips the rest of its scenario with the reason; the next scenario starts clean. At the end it
    /// leaves the summary for the Editor side and exits Play Mode. Nothing of this exists in a player build or during
    /// normal play: the object lives only from that update subscription.
    /// </summary>
    internal abstract class CaptureRunner
    {
        private const string Startup = "startup";

        private readonly string commandName;
        private readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        private readonly List<CaptureShot> saved = new List<CaptureShot>();
        private readonly List<SkippedCapture> skipped = new List<SkippedCapture>();
        private readonly List<Scenario> scenarios = new List<Scenario>();
        private readonly List<string> notes = new List<string>();

        private Wait wait;
        private Scenario current;
        private int nextScenario;
        private bool isStarted;
        private bool isDone;

        /// <summary>A runner writing into <paramref name="outputFolder"/>.</summary>
        protected CaptureRunner(string commandName, DialogCaptureConfig config, string outputFolder)
        {
            this.commandName = commandName ?? throw new ArgumentNullException(nameof(commandName));
            Config = config ? config : throw new ArgumentNullException(nameof(config));
            OutputFolder = outputFolder ?? throw new ArgumentNullException(nameof(outputFolder));
        }

        /// <summary>The capture settings.</summary>
        protected DialogCaptureConfig Config { get; }

        /// <summary>Where the images end up.</summary>
        protected string OutputFolder { get; }

        /// <summary>The running game's app root, from <see cref="BuildScenarios"/> on.</summary>
        protected AppRoot App { get; private set; }

        /// <summary>The game's UI durations, from <see cref="BuildScenarios"/> on.</summary>
        protected UiConfig Ui { get; private set; }

        /// <summary>The images saved so far.</summary>
        protected IReadOnlyList<CaptureShot> Saved => saved;

        /// <summary>The images skipped so far, with reasons.</summary>
        protected IReadOnlyList<SkippedCapture> Skipped => skipped;

        /// <summary>Lines about the run itself.</summary>
        protected IReadOnlyList<string> Notes => notes;

        /// <summary>Every image of the run; null before the game has started.</summary>
        protected abstract IReadOnlyList<CaptureShot> AllShots { get; }

        /// <summary>Editor time in seconds.</summary>
        protected static double Now => EditorApplication.timeSinceStartup;

        /// <summary>
        /// Starts stepping on every editor update until the list is done or Play Mode ends. False with the reason, doing
        /// nothing, outside Play Mode or without a verified save backup.
        /// </summary>
        public bool TryBegin(out string refusal)
        {
            refusal = CaptureStartCheck.RunnerRefusal(EditorApplication.isPlaying, CaptureRun.HasVerifiedBackup);
            if (refusal != null)
            {
                return false;
            }

            current = new Scenario(Startup, Array.Empty<string>(), FindApp);
            stack.Push(current.Body());
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            return true;
        }

        /// <summary>The game runs and shows the map: adds the run's scenarios (<see cref="Add"/>).</summary>
        protected abstract void BuildScenarios();

        /// <summary>Steps of the runner's own between the game's start and <see cref="BuildScenarios"/>; none by default.</summary>
        protected virtual IEnumerator Prepare()
        {
            yield break;
        }

        /// <summary>Writes what goes next to the images and adds any problem to <paramref name="summary"/>; nothing by default.</summary>
        protected virtual void WriteIndex(StringBuilder summary)
        {
        }

        /// <summary>The first line of the summary: how many images were saved, unless the runner measures instead (Module 54).</summary>
        protected virtual string ResultLine() => $"Saved {saved.Count} images to {OutputFolder}.";

        /// <summary>The scenario <paramref name="name"/> failed and its steps were left; for a runner that keeps results of its own. Nothing by default.</summary>
        protected virtual void OnScenarioFailed(string name, string reason)
        {
        }

        /// <summary>Adds a scenario and the names of its images.</summary>
        protected void Add(string name, Func<IEnumerator> body, params string[] shots) => scenarios.Add(new Scenario(name, shots, body));

        /// <summary>Counts an image as skipped from the start.</summary>
        protected void Skip(IReadOnlyList<SkippedCapture> entries) => skipped.AddRange(entries);

        /// <summary>Counts an image as saved.</summary>
        protected void MarkSaved(CaptureShot shot)
        {
            saved.Add(shot);
            CaptureRun.LeaveProgress(saved.Count);
        }

        private void End()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        // The owner pressed Stop (or something else ended Play Mode): what was saved is kept and listed.
        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode && !isDone)
            {
                Finish("The run was stopped before it finished.");
            }
        }

        private void Tick()
        {
            if (isDone)
            {
                End();
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                Finish("Play Mode ended before the run finished.");
                return;
            }

            if (EditorApplication.isPaused)
            {
                return;
            }

            try
            {
                while (true)
                {
                    if (wait != null)
                    {
                        if (!wait.IsDone())
                        {
                            if (wait.IsTimedOut())
                            {
                                FailScenario($"timed out after {Config.TimeoutSeconds} s waiting for {wait.What}");
                            }

                            return;
                        }

                        wait = null;
                    }

                    if (stack.Count == 0)
                    {
                        if (!StartNextScenario())
                        {
                            Finish(null);
                            return;
                        }

                        continue;
                    }

                    var top = stack.Peek();
                    if (!top.MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }

                    switch (top.Current)
                    {
                        case Wait next:
                            wait = next;
                            break;
                        case IEnumerator routine:
                            stack.Push(routine);
                            break;
                    }
                }
            }
            catch (CaptureSkip skip)
            {
                FailScenario(skip.Message);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                FailScenario($"{exception.GetType().Name}: {exception.Message}");
            }
        }

        private bool StartNextScenario()
        {
            if (!isStarted || nextScenario >= scenarios.Count)
            {
                return false;
            }

            current = scenarios[nextScenario++];
            stack.Push(current.Body());
            return true;
        }

        // Leaves every running step, innermost first, so their finally blocks run (time scale, capture frame time).
        private void Unwind()
        {
            wait = null;
            while (stack.Count > 0)
            {
                (stack.Pop() as IDisposable)?.Dispose();
            }
        }

        // The rest of the scenario's images are skipped with the reason; the next scenario starts from a new player.
        private void FailScenario(string reason)
        {
            Unwind();
            if (current == null)
            {
                return;
            }

            if (current.Name == Startup)
            {
                Finish("The game did not start: " + reason);
                return;
            }

            foreach (var name in current.Shots)
            {
                if (!IsAccounted(name))
                {
                    skipped.Add(new SkippedCapture(name, reason));
                }
            }

            OnScenarioFailed(current.Name, reason);
            Debug.LogWarning($"{commandName}: {current.Name}: {reason}.");
        }

        private bool IsAccounted(string name)
        {
            foreach (var shot in saved)
            {
                if (shot.Name == name)
                {
                    return true;
                }
            }

            foreach (var entry in skipped)
            {
                if (entry.Name == name)
                {
                    return true;
                }
            }

            return false;
        }

        // Writes the index, leaves the summary for the Editor side and leaves Play Mode. Runs once.
        private void Finish(string problem)
        {
            if (isDone)
            {
                return;
            }

            isDone = true;
            End();
            Unwind();
            if (AllShots != null)
            {
                foreach (var shot in AllShots)
                {
                    if (!IsAccounted(shot.Name))
                    {
                        skipped.Add(new SkippedCapture(shot.Name, problem ?? "the run ended before this capture"));
                    }
                }
            }

            var summary = new StringBuilder();
            if (problem != null)
            {
                summary.Append(problem).Append("\n\n");
            }

            summary.Append(ResultLine());
            WriteIndex(summary);
            summary.Append("\n\n");
            foreach (var line in CaptureIndex.SkippedLines(skipped))
            {
                summary.Append(line).Append('\n');
            }

            CaptureRun.LeaveSummary(summary.ToString().TrimEnd());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private IEnumerator FindApp()
        {
            yield return Until("the Menu scene's AppRoot", () =>
            {
                App = Object.FindAnyObjectByType<AppRoot>();
                return App != null && App.Session != null && App.UiConfig != null && App.TopScreen == ScreenId.Map;
            });

            Ui = App.UiConfig;

            // Module 42: no capture shows the fps readout; the option is checked once, turned off and noted if it was on.
            if (App.IsDevFpsOn)
            {
                App.DevSetFps(false);
                notes.Add(CaptureIndex.FpsTurnedOffNote);
            }

            yield return Prepare();
            BuildScenarios();
            isStarted = true;
        }

        // ---- shared steps ----------------------------------------------------------------------------------------

        /// <summary>Out of any level, every menu dialog closed, then a new player at <paramref name="level"/> (tutorials of earlier levels seen).</summary>
        protected IEnumerator NewPlayer(int level, bool isArrivalDismissed, bool isTutorialSeen)
        {
            if (level <= 0)
            {
                throw new CaptureSkip("no level in the schedule and tier table fits this state");
            }

            if (App.IsInLevel)
            {
                yield return Until("the running level to finish loading", () => FindGame() != null || !App.IsInLevel);
                if (App.IsInLevel)
                {
                    App.LeaveLevel();
                }

                yield return Until("the Game scene to unload", () => !App.IsInLevel);
            }

            yield return BackToMap();
            App.DevClearSavedData();
            if (level > 1)
            {
                App.DevSetCurrentLevel(level);
            }

            if (isTutorialSeen)
            {
                App.DevSetTutorialsSeen(true);
            }

            if (isArrivalDismissed)
            {
                App.DismissMapArrivals();
            }

            yield return Motion(Ui.DialogOutSeconds);
        }

        /// <summary>Closes every menu dialog until the map is on top.</summary>
        protected IEnumerator BackToMap()
        {
            var presses = Enum.GetValues(typeof(ScreenId)).Length;
            while (App.TopScreen != ScreenId.Map && presses-- > 0)
            {
                App.PressBack();
                yield return Frames(1);
            }

            yield return Until("the map", () => App.TopScreen == ScreenId.Map && !App.IsTabSliding);
            yield return Motion(Ui.DialogOutSeconds);
        }

        /// <summary>Waits for a menu dialog and its motion.</summary>
        protected IEnumerator MenuDialog(ScreenId screen)
        {
            yield return Until(screen.ToString(), () => App.TopScreen == screen);
            yield return Motion(Ui.DialogInSeconds);
        }

        /// <summary>Taps <paramref name="level"/>'s node and waits for its level to run.</summary>
        protected IEnumerator StartLevel(int level)
        {
            App.PressNode(level);
            yield return Until($"level {level} to start", () =>
            {
                var game = FindGame();
                return game != null && game.Driver != null && game.Level != null;
            });
            yield return Frames(Config.SettleFrames);
        }

        /// <summary>The Game scene's bootstrap, or null.</summary>
        protected static GameBootstrap FindGame() => Object.FindAnyObjectByType<GameBootstrap>();

        /// <summary>The Game scene's bootstrap; skips the scenario when there is none.</summary>
        protected static GameBootstrap Game()
        {
            var game = FindGame();
            if (game == null)
            {
                throw new CaptureSkip("the Game scene is not loaded");
            }

            return game;
        }

        /// <summary>A dialog's motion: its duration, then the settle frames.</summary>
        protected IEnumerator Motion(float seconds)
        {
            yield return Seconds(seconds);
            yield return Frames(Config.SettleFrames);
        }

        /// <summary>Waits for a state, for at most the config's timeout.</summary>
        protected Wait Until(string what, Func<bool> isDone) => new Wait(what, isDone, Now + Config.TimeoutSeconds);

        /// <summary>Waits real time.</summary>
        protected static Wait Seconds(double seconds)
        {
            var end = Now + Math.Max(0.0, seconds);
            return new Wait("time", () => Now >= end, double.MaxValue);
        }

        /// <summary>Waits rendered frames.</summary>
        protected static Wait Frames(int count)
        {
            var end = Time.frameCount + Math.Max(0, count);
            return new Wait("frames", () => Time.frameCount >= end, double.MaxValue);
        }

        private sealed class Scenario
        {
            private readonly Func<IEnumerator> body;

            public Scenario(string name, IReadOnlyList<string> shots, Func<IEnumerator> body)
            {
                Name = name;
                Shots = shots;
                this.body = body;
            }

            public string Name { get; }

            public IReadOnlyList<string> Shots { get; }

            public IEnumerator Body() => body();
        }

        /// <summary>A condition the run waits for, with the time it gives up at.</summary>
        protected sealed class Wait
        {
            private readonly Func<bool> isDone;
            private readonly double deadline;

            /// <summary>A wait; <paramref name="what"/> names it in the skip reason.</summary>
            public Wait(string what, Func<bool> isDone, double deadline)
            {
                What = what;
                this.isDone = isDone;
                this.deadline = deadline;
            }

            /// <summary>What is waited for.</summary>
            public string What { get; }

            /// <summary>Whether it happened.</summary>
            public bool IsDone() => isDone();

            /// <summary>Whether it took too long.</summary>
            public bool IsTimedOut() => Now > deadline;
        }

        /// <summary>A state that cannot be reached on this data; its scenario is skipped with the message.</summary>
        protected sealed class CaptureSkip : Exception
        {
            /// <summary>A skip with its reason.</summary>
            public CaptureSkip(string message) : base(message)
            {
            }
        }
    }
}
