using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using LoopBlast.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// The Play Mode half of Loop Blast > Capture > Portfolio Shots (Module 51). A play shot loads the level with time
    /// stopped, replays <see cref="PortfolioScript"/> at one tick per rendered frame and stops time again on the frame that
    /// reaches its moment, so every run shows the same picture. The moment is watched while the frame renders, not from
    /// the editor update, which may miss a frame. Each image goes to a staging folder and is copied to the output only
    /// when it is a complete PNG of the right size.
    /// </summary>
    internal sealed class PortfolioShotsRunner : CaptureRunner
    {
        private const string ResolutionName = "Loop Blast Portfolio";
        private const string ConfigHint = "in " + DialogCaptureConfig.AssetPath;

        private readonly string stagingFolder;
        private readonly PortfolioShotList list;

        /// <summary>A runner writing into <paramref name="outputFolder"/> by way of <paramref name="stagingFolder"/>.</summary>
        public PortfolioShotsRunner(DialogCaptureConfig config, string outputFolder, string stagingFolder)
            : base(PortfolioShots.CommandName, config, outputFolder)
        {
            this.stagingFolder = stagingFolder ?? throw new ArgumentNullException(nameof(stagingFolder));
            list = new PortfolioShotList(config.PortfolioLevel);
        }

        /// <inheritdoc />
        protected override IReadOnlyList<CaptureShot> AllShots => list.Shots;

        /// <inheritdoc />
        protected override void WriteIndex(StringBuilder summary)
        {
            foreach (var note in Notes)
            {
                summary.Append('\n').Append(note);
            }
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

            // The Pixel Pass medallion shows the season's time left; from the start of a season it reads the same on any day.
            App.DevNextSeason();
            yield return Frames(Config.SettleFrames);
        }

        /// <inheritdoc />
        protected override void BuildScenarios()
        {
            Add("map", MapShot, PortfolioShotList.Map);
            Add("level", LevelShot, PortfolioShotList.Level);
            Add("finale", FinaleShot, PortfolioShotList.Finale);
            Add("super bot", SuperBotShot, PortfolioShotList.SuperBot);
            Add("profile", ProfileShot, PortfolioShotList.Profile);
            Add("level select", LevelSelectShot, PortfolioShotList.LevelSelect);
        }

        // ---- Menu scene ----------------------------------------------------------------------------------------

        private IEnumerator MapShot()
        {
            yield return ShowcaseMap();
            yield return Capture(PortfolioShotList.Map);
        }

        private IEnumerator ProfileShot()
        {
            yield return ShowcaseMap();
            App.PressTopBarAvatar();
            yield return MenuDialog(ScreenId.Profile);
            yield return Capture(PortfolioShotList.Profile);
        }

        private IEnumerator LevelSelectShot()
        {
            yield return ShowcaseMap();
            App.PressSettings();
            yield return MenuDialog(ScreenId.Settings);
            App.PressLevelSelect();
            yield return MenuDialog(ScreenId.LevelSelect);
            yield return Capture(PortfolioShotList.LevelSelect);
        }

        // A new player on the showcase level; the map without its Dev button, the current node's pulse held.
        private IEnumerator ShowcaseMap()
        {
            yield return NewPlayer(Config.PortfolioLevel, true, true);
            App.DevPrepareMapShot(Config.MapScrollLevel);
            yield return Frames(Config.SettleFrames);
        }

        // ---- Game scene ----------------------------------------------------------------------------------------

        private IEnumerator LevelShot() => PlayShot(PortfolioShotList.Level, "levelShotTick", _ => Config.LevelShotTick, false);

        private IEnumerator FinaleShot() =>
            PlayShot(PortfolioShotList.Finale, "finaleShotTicks", script => script.FinaleTick + Config.FinaleShotTicks, false);

        private IEnumerator SuperBotShot() => PlayShot(PortfolioShotList.SuperBot, "superBotUseTick", _ => Config.SuperBotUseTick, true);

        private IEnumerator PlayShot(string name, string field, Func<PortfolioScript, int> tickOf, bool isSuperBot)
        {
            yield return NewPlayer(Config.PortfolioLevel, true, true);
            var savedTimeScale = Time.timeScale;
            var savedCaptureDeltaTime = Time.captureDeltaTime;
            try
            {
                // Stopped before the level loads, so the level's first tick and every animation start on the script's frame.
                Time.timeScale = 0f;
                yield return StartLevel(Config.PortfolioLevel);
                var game = Game();
                if (game.Driver.Sim.State.Tick != 0)
                {
                    throw new CaptureSkip($"the level had already run {game.Driver.Sim.State.Tick} ticks with time stopped");
                }

                if (!PortfolioScript.TryRecord(
                        game.Level, game.Config, Config.PortfolioPolicySeed, Config.PortfolioPolicyPercent, out var script, out var error))
                {
                    throw new CaptureSkip(error);
                }

                var tick = tickOf(script);
                if (tick >= script.WonTick)
                {
                    throw new CaptureSkip($"tick {tick} is past the win at tick {script.WonTick}; lower {field} {ConfigHint}");
                }

                game.Driver.SetScript(script.Inputs);
                Time.captureDeltaTime = 1f / game.Config.TicksPerSecond;
                yield return RunUntil($"tick {tick}", () => game.Driver.Sim.State.Tick >= tick, (double)tick / game.Config.TicksPerSecond);
                if (isSuperBot)
                {
                    UseSuperShooter(game);
                    yield return RunUntil("the Super bot's moment",
                        () => game.View.IsFlightPlaying && game.View.FlightElapsed >= Config.SuperBotShotSeconds, Config.SuperBotShotSeconds);
                }

                // Time is stopped; the image is kept only if nothing moved while it was taken.
                var stoppedTick = game.Driver.Sim.State.Tick;
                var stoppedFlight = game.View.FlightElapsed;
                yield return Capture(name, () =>
                    game.Driver.Sim.State.Tick == stoppedTick && Mathf.Approximately(game.View.FlightElapsed, stoppedFlight) &&
                    game.View.IsFlightPlaying == isSuperBot && Mathf.Approximately(Time.timeScale, 0f));
            }
            finally
            {
                Time.timeScale = savedTimeScale;
                Time.captureDeltaTime = savedCaptureDeltaTime;
            }
        }

        // Lets time run until a rendered frame reaches the moment, and stops it on that frame. At worst the replay runs in
        // real time: its play time on top of the usual timeout.
        private IEnumerator RunUntil(string what, Func<bool> isDue, double playSeconds)
        {
            var isStopped = false;

            void OnRendering(ScriptableRenderContext context, List<Camera> cameras)
            {
                if (!isStopped && isDue())
                {
                    Time.timeScale = 0f;
                    isStopped = true;
                }
            }

            RenderPipelineManager.beginContextRendering += OnRendering;
            try
            {
                Time.timeScale = 1f;
                yield return new Wait(what, () => isStopped, Now + playSeconds + Config.TimeoutSeconds);
            }
            finally
            {
                RenderPipelineManager.beginContextRendering -= OnRendering;
            }
        }

        // Super Shooter as the booster button and the colour pick send it, between two ticks.
        private void UseSuperShooter(GameBootstrap game)
        {
            game.View.TryPressBooster(BoosterKind.SuperShooter, out _);
            if (game.View.Mode != BoosterMode.ColorPick)
            {
                throw new CaptureSkip("the Super Shooter could not be opened (is it unlocked at portfolioLevel?)");
            }

            var board = game.Driver.Sim.State.BoardView;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var color = board[x, y];
                    if (color.HasValue && color.Value.Value == Config.SuperBotColor && !board.IsHidden(x, y) && game.View.TryPickCell(x, y, out var use))
                    {
                        game.Driver.Enqueue(use);
                        return;
                    }
                }
            }

            throw new CaptureSkip($"no Cube of color {Config.SuperBotColor} is left at tick {Config.SuperBotUseTick}; " +
                                  $"change superBotColor or lower superBotUseTick {ConfigHint}");
        }

        // ---- the image -----------------------------------------------------------------------------------------

        private IEnumerator Capture(string name, Func<bool> isStill = null)
        {
            var shot = list.Get(name);
            yield return Frames(Config.SettleFrames);
            var staged = Path.Combine(stagingFolder, shot.FileName);
            File.Delete(staged);
            ScreenCapture.CaptureScreenshot(staged);
            var width = 0;
            var height = 0;
            yield return Until(shot.FileName + " to be written", () => PngFile.TryReadSize(staged, out width, out height));
            if (width != PortfolioShotList.Width || height != PortfolioShotList.Height)
            {
                throw new CaptureSkip($"the image is {width}x{height}, not {PortfolioShotList.Width}x{PortfolioShotList.Height}");
            }

            if (isStill != null && !isStill())
            {
                throw new CaptureSkip("the game moved while the image was taken, so it would differ from run to run");
            }

            File.Copy(staged, Path.Combine(OutputFolder, shot.FileName), true);
            MarkSaved(shot);
        }
    }
}
