using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LoopBlast.Runtime;
using LoopBlast.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// The Play Mode half of Loop Blast > Dev > Measure Performance (Module 54). Every situation is played several times,
    /// each time from a new player, and its frames are read with Unity's own counters (<see cref="FrameRecorders"/>). Game
    /// time advances one simulation tick per frame, so every run draws the same frames however fast the computer is. The
    /// three situations that load the level are played with the SRP Batcher on and off, run by run in turn, so that slow
    /// drift of the computer reaches both alike; the switch is turned before the level is loaded. Only the running
    /// pipeline's switch is turned, which no file holds, and both changed settings go back at the end of every run
    /// (<see cref="TemporaryValue{T}"/>). A run in which the Game view loses focus is thrown away and played again.
    /// </summary>
    internal sealed class MeasureRunner : CaptureRunner
    {
        // The name Portfolio Shots uses for the same size, so the Game view's list does not get a second entry.
        private const string ResolutionName = "Loop Blast Portfolio";
        private const string GameViewMenu = "Window/General/Game";
        private const string DatedPrefix = "performance-";
        private const string DatedFormat = "yyyy-MM-dd_HH-mm-ss";
        private const string TextExtension = ".txt";
        private const string LatestName = "latest" + TextExtension;
        private const string EndedEarly = "the run ended before this situation was finished";

        private readonly MeasureConfig settings;
        private readonly AutoplayRule autoplay = new AutoplayRule();

        // The file's sections in order, by scenario, and what has been measured of them.
        private readonly List<string> sections = new List<string>();
        private readonly Dictionary<string, string[]> sectionsOfScenario = new Dictionary<string, string[]>();
        private readonly Dictionary<string, SituationResult> results = new Dictionary<string, SituationResult>();

        private FrameRecorders recorders;
        private bool hasWait;
        private LevelSize busiest;
        private int ticksPerSecond;
        private bool isBatcherOnInProject;
        private bool hasLostFocus;

        /// <summary>A runner writing into <paramref name="outputFolder"/>.</summary>
        public MeasureRunner(DialogCaptureConfig config, MeasureConfig settings, string outputFolder)
            : base(MeasurePerformance.CommandName, config, outputFolder)
        {
            this.settings = settings ? settings : throw new ArgumentNullException(nameof(settings));
        }

        /// <inheritdoc />
        protected override IReadOnlyList<CaptureShot> AllShots => null;

        private string StillTitle => $"Level {busiest.Number}, standing still";

        private string BusyTitle => $"Level {busiest.Number}, Trays busy";

        private string BuildTitle => $"Level {busiest.Number}, being built";

        // The game and Unity mean the Game view by focus; the Editor itself must be in front as well.
        private static bool HasFocus => EditorApplication.isFocused && Application.isFocused;

        /// <inheritdoc />
        protected override string ResultLine()
        {
            var measured = 0;
            foreach (var result in results.Values)
            {
                measured += result.IsMeasured ? 1 : 0;
            }

            return sections.Count == 0 ? "Nothing was measured." : $"Measured {measured} of {sections.Count} situations.";
        }

        /// <inheritdoc />
        protected override IEnumerator Prepare()
        {
            if (PlayModeWindow.GetViewType() != PlayModeWindow.PlayModeViewTypes.GameView)
            {
                PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            }

            PlayModeWindow.SetCustomRenderingResolution(PortfolioShotList.Width, PortfolioShotList.Height, ResolutionName);
            yield return Until($"the Game view at {PortfolioShotList.Width}x{PortfolioShotList.Height}", () =>
            {
                PlayModeWindow.GetRenderingResolution(out var width, out var height);
                return width == PortfolioShotList.Width && height == PortfolioShotList.Height;
            });

            isBatcherOnInProject = GraphicsSettings.useScriptableRenderPipelineBatching;
            ticksPerSecond = AssetDatabase.LoadAssetAtPath<SimConfig>(SceneSetup.SimConfigPath).ToData().TicksPerSecond;
            busiest = BusiestLevel.Pick(CampaignSizes(), settings.LargestLevelsPercent);
            recorders = new FrameRecorders();
            hasWait = recorders.HasWait;
            if (!recorders.HasPlayerLoop)
            {
                throw new CaptureSkip($"this Unity has no \"{FrameRecorders.PlayerLoopName}\" marker, so no frame time can be read");
            }
        }

        /// <inheritdoc />
        protected override void BuildScenarios()
        {
            const string map = "Map, standing still";
            AddSituation(map, () => MeasureOneWay(map, MapStill, MeasureReport.OfFrames), map);
            AddSituation(StillTitle, () => MeasureBothWays(StillTitle, LevelStill, MeasureReport.OfFrames), Section(StillTitle, true), Section(StillTitle, false));
            AddSituation(BusyTitle, () => MeasureBothWays(BusyTitle, LevelBusy, MeasureReport.OfFrames), Section(BusyTitle, true), Section(BusyTitle, false));
            AddSituation(BuildTitle, () => MeasureBothWays(BuildTitle, LevelBuilt, MeasureReport.OfBuilds), Section(BuildTitle, true), Section(BuildTitle, false));
        }

        /// <inheritdoc />
        protected override void OnScenarioFailed(string name, string reason)
        {
            foreach (var section in sectionsOfScenario[name])
            {
                results[section] = new SituationResult(section, reason);
            }
        }

        /// <inheritdoc />
        protected override void WriteIndex(StringBuilder summary)
        {
            recorders?.Dispose();
            recorders = null;

            var situations = new List<SituationResult>();
            var failures = new List<SkippedCapture>();
            var hasNumbers = false;
            foreach (var section in sections)
            {
                var result = ResultOf(section);
                situations.Add(result);
                hasNumbers |= result.IsMeasured;
                if (result.Failure != null)
                {
                    failures.Add(new SkippedCapture(section, result.Failure));
                }
            }

            Skip(failures);
            if (!hasNumbers)
            {
                summary.Append("\nNo file was written.");
                return;
            }

            try
            {
                WriteFile(situations, summary);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                summary.Append("\nThe file could not be written: ").Append(exception.Message);
            }

            summary.Append('\n').Append(BatcherLine(StillTitle)).Append('\n').Append(BatcherLine(BusyTitle)).Append('\n').Append(BatcherLine(BuildTitle));
            foreach (var note in Notes)
            {
                summary.Append('\n').Append(note);
            }
        }

        // ---- the file --------------------------------------------------------------------------------------------

        private void WriteFile(IReadOnlyList<SituationResult> situations, StringBuilder summary)
        {
            var date = DateTime.Now;
            var text = MeasureReport.Format(date, Header(), situations, EarlierFiles());
            var path = Path.Combine(OutputFolder, DatedPrefix + date.ToString(DatedFormat, System.Globalization.CultureInfo.InvariantCulture) + TextExtension);
            File.WriteAllText(path, text);
            summary.Append("\nFile: ").Append(path);
            if (MeasureReport.IsComplete(situations))
            {
                // The dated file is whole by now, so latest.txt is never replaced by half a file.
                File.Copy(path, Path.Combine(OutputFolder, LatestName), true);
            }
            else
            {
                summary.Append("\n").Append(LatestName).Append(" was left as it was, because not every situation was measured.");
            }
        }

        private List<string> Header()
        {
            PlayModeWindow.GetRenderingResolution(out var width, out var height);
            return new List<string>
            {
                $"Unity: {Application.unityVersion}",
                CaptureIndex.ResolutionLine((int)width, (int)height),
                "about: these numbers come from the Editor. They compare before with after on one computer and do not tell how fast the web build is.",
                "frame time: the player loop" + (hasWait ? " without its wait for vSync" : "; the wait for vSync could NOT be left out"),
                "garbage, draw calls and SetPass calls: counted for the whole Editor. Keep the same windows open for two files.",
                "game time: advances one simulation tick per frame, however long the frame takes",
                $"busiest level: {busiest.Number} ({busiest.Cubes} Cubes, {busiest.Elements} other Board Elements)",
                $"SRP Batcher in the project: {OnOrOff(isBatcherOnInProject)}. Situations that do not name it are measured this way.",
                $"runs: {settings.CountedRuns} counted for each situation; one more before them is not"
            };
        }

        // Every dated file, the newest first: their names sort by date.
        private List<PerformanceFile> EarlierFiles()
        {
            var paths = Directory.GetFiles(OutputFolder, DatedPrefix + "*" + TextExtension);
            Array.Sort(paths, StringComparer.Ordinal);
            Array.Reverse(paths);
            var files = new List<PerformanceFile>(paths.Length);
            foreach (var path in paths)
            {
                files.Add(MeasureReport.Read(File.ReadAllText(path)));
            }

            return files;
        }

        private SituationResult ResultOf(string section) =>
            results.TryGetValue(section, out var result) ? result : new SituationResult(section, EndedEarly);

        private string BatcherLine(string title) =>
            MeasureReport.BatcherLine(title, ResultOf(Section(title, true)), ResultOf(Section(title, false)));

        private static string Section(string title, bool isBatcherOn) => $"{title}, SRP Batcher {OnOrOff(isBatcherOn)}";

        private static string OnOrOff(bool isOn) => isOn ? "on" : "off";

        // ---- runs ------------------------------------------------------------------------------------------------

        private void AddSituation(string name, Func<IEnumerator> body, params string[] itsSections)
        {
            sections.AddRange(itsSections);
            sectionsOfScenario.Add(name, itsSections);
            Add(name, body);
        }

        private IEnumerator MeasureOneWay(string section, Func<List<FrameSample>, IEnumerator> play,
            Func<string, IReadOnlyList<IReadOnlyList<FrameSample>>, SituationResult> report)
        {
            var runs = new List<List<FrameSample>>();
            var discards = new Discards(settings.MaxDiscardedRuns);

            // The first run pays for what is only done once and is not counted.
            yield return PlayRun(isBatcherOnInProject, play, new List<List<FrameSample>>(), discards);
            while (runs.Count < settings.CountedRuns)
            {
                yield return PlayRun(isBatcherOnInProject, play, runs, discards);
            }

            results[section] = report(section, runs);
        }

        private IEnumerator MeasureBothWays(string title, Func<List<FrameSample>, IEnumerator> play,
            Func<string, IReadOnlyList<IReadOnlyList<FrameSample>>, SituationResult> report)
        {
            var on = new List<List<FrameSample>>();
            var off = new List<List<FrameSample>>();
            var uncounted = new List<List<FrameSample>>();
            var discards = new Discards(settings.MaxDiscardedRuns);
            yield return PlayRun(true, play, uncounted, discards);
            yield return PlayRun(false, play, uncounted, discards);
            while (off.Count < settings.CountedRuns)
            {
                yield return PlayRun(true, play, on, discards);
                yield return PlayRun(false, play, off, discards);
            }

            results[Section(title, true)] = report(Section(title, true), on);
            results[Section(title, false)] = report(Section(title, false), off);
        }

        // One run from a new player, played again while the Game view loses focus during it, and added to runs.
        private IEnumerator PlayRun(bool isBatcherOn, Func<List<FrameSample>, IEnumerator> play, List<List<FrameSample>> runs, Discards discards)
        {
            while (true)
            {
                yield return GameViewInFront();
                yield return NewPlayer(busiest.Number, true, true);

                // The room is set aside here, so it is not part of the counted garbage.
                var samples = new List<FrameSample>(Math.Max(settings.StillFrames, settings.BusyFrames));
                hasLostFocus = false;
                using (new TemporaryValue<float>(() => Time.captureDeltaTime, value => Time.captureDeltaTime = value, 1f / ticksPerSecond))
                using (var batcher = new TemporaryValue<bool>(() => GraphicsSettings.useScriptableRenderPipelineBatching,
                           value => GraphicsSettings.useScriptableRenderPipelineBatching = value, isBatcherOn))
                {
                    yield return play(samples);
                    if (!batcher.IsInForce)
                    {
                        throw new CaptureSkip("something else changed the SRP Batcher during a run");
                    }
                }

                if (!hasLostFocus)
                {
                    runs.Add(samples);
                    yield break;
                }

                if (!discards.TryAdd())
                {
                    throw new CaptureSkip($"the Game view lost focus in more than {settings.MaxDiscardedRuns} runs");
                }
            }
        }

        // With another program in front this waits without a limit: only the owner can bring the Editor back.
        private IEnumerator GameViewInFront()
        {
            yield return new Wait("the Editor to be in front", () => EditorApplication.isFocused, double.MaxValue);
            if (!HasFocus)
            {
                EditorApplication.ExecuteMenuItem(GameViewMenu);
                yield return Until("the Game view to have focus", () => HasFocus);
            }
        }

        // ---- what is played --------------------------------------------------------------------------------------

        private IEnumerator MapStill(List<FrameSample> samples) => CountFrames(samples, settings.StillFrames, null);

        private IEnumerator LevelStill(List<FrameSample> samples)
        {
            yield return StartLevel(busiest.Number);
            yield return CountFrames(samples, settings.StillFrames, null);
            RequireRunning(nameof(MeasureConfig.StillFrames));
        }

        private IEnumerator LevelBusy(List<FrameSample> samples)
        {
            yield return StartLevel(busiest.Number);
            var driver = Game().Driver;
            autoplay.Reset();

            // The taps go in as a player's do; the rule makes at most one per tick and allocates nothing.
            yield return CountFrames(samples, settings.BusyFrames, () =>
            {
                if (autoplay.TryChoose(driver.Sim.State, out var input))
                {
                    driver.Enqueue(input);
                }
            });
            RequireRunning(nameof(MeasureConfig.BusyFrames));
        }

        // From the tap on the map's node to the first frame in which the level plays, and one frame more, because a
        // frame's values are read after it has ended.
        private IEnumerator LevelBuilt(List<FrameSample> samples)
        {
            var isPlaying = false;
            var lastFrame = Time.frameCount;
            App.PressNode(busiest.Number);
            yield return Until($"level {busiest.Number} to start", () =>
            {
                if (!IsNewFrame(ref lastFrame))
                {
                    return hasLostFocus;
                }

                samples.Add(recorders.Read());
                if (isPlaying)
                {
                    return true;
                }

                isPlaying = IsLevelPlaying(FindGame());
                return false;
            });
        }

        // Plays the lead-in, then reads one sample per frame. Ends early when focus is lost; the run is then thrown away.
        private IEnumerator CountFrames(List<FrameSample> samples, int count, Action eachFrame)
        {
            var leadIn = settings.LeadInFrames;
            var lastFrame = Time.frameCount;
            var playSeconds = (double)(leadIn + count) / ticksPerSecond;
            yield return new Wait($"{leadIn + count} frames", () =>
            {
                if (!IsNewFrame(ref lastFrame))
                {
                    return hasLostFocus;
                }

                if (leadIn > 0)
                {
                    leadIn--;
                }
                else
                {
                    samples.Add(recorders.Read());
                }

                eachFrame?.Invoke();
                return samples.Count >= count;
            }, Now + playSeconds + Config.TimeoutSeconds);
        }

        // The editor update runs more often than the game's frames, so each frame is taken once.
        private bool IsNewFrame(ref int lastFrame)
        {
            hasLostFocus |= !HasFocus;
            if (hasLostFocus || Time.frameCount == lastFrame)
            {
                return false;
            }

            lastFrame = Time.frameCount;
            return true;
        }

        private void RequireRunning(string setting)
        {
            if (!hasLostFocus && !IsLevelPlaying(Game()))
            {
                throw new CaptureSkip($"the level ended or was paused while its frames were counted; lower {setting} in {MeasureConfig.AssetPath}");
            }
        }

        private static bool IsLevelPlaying(GameBootstrap game) =>
            game != null && game.Level != null && game.Driver != null && game.Driver.IsRunning && !game.Driver.IsPaused && !game.Driver.IsHeld;

        private static List<LevelSize> CampaignSizes()
        {
            var sizes = new List<LevelSize>();
            foreach (var name in RuntimeLevelCatalog.List())
            {
                if (CampaignLevels.TryParse(name, out var number))
                {
                    var level = LevelLoader.Load(name);
                    sizes.Add(new LevelSize(number, level.Board.TotalCubeCount, level.Elements.Count));
                }
            }

            return sizes;
        }

        // How many runs of one situation were thrown away.
        private sealed class Discards
        {
            private readonly int limit;
            private int count;

            public Discards(int limit) => this.limit = limit;

            public bool TryAdd() => ++count <= limit;
        }
    }
}
