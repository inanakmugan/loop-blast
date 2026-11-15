using System;
using System.Collections.Generic;
using System.Diagnostics;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.ImageToLevel;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using UnityEditor;

namespace LoopBlast.EditorTools.ImageToLevel
{
    /// <summary>
    /// What every conversion needs from the project: the settings (from the
    /// config asset, defaults when it is missing), the master palette and the
    /// game's SimConfig. Immutable.
    /// </summary>
    public sealed class ImageToLevelInputs
    {
        /// <summary>The validated settings.</summary>
        public ImageToLevelSettings Settings { get; }

        /// <summary>The master palette as named colours.</summary>
        public IReadOnlyList<NamedColor> Master { get; }

        /// <summary>The simulation config the measure runs with.</summary>
        public SimConfigData Config { get; }

        /// <summary>A note for the owner (for example "config asset missing, defaults used"); null when there is none.</summary>
        public string Note { get; }

        /// <summary>Creates the inputs.</summary>
        public ImageToLevelInputs(ImageToLevelSettings settings, IReadOnlyList<NamedColor> master, SimConfigData config, string note = null)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Master = master ?? throw new ArgumentNullException(nameof(master));
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Note = note;
        }

        /// <summary>Loads everything; on failure says why (invalid config, unreadable master palette, no SimConfig).</summary>
        public static ImageToLevelInputs Load(out string error)
        {
            string note = null;
            var asset = AssetDatabase.LoadAssetAtPath<ImageToLevelConfig>(ImageToLevelConfig.AssetPath);
            ImageToLevelSettings settings;
            if (asset == null)
            {
                settings = ImageToLevelSettings.Default;
                note = $"{ImageToLevelConfig.AssetPath} not found; defaults used (Loop Blast > Config > Apply Image To Level Defaults creates it).";
            }
            else
            {
                settings = asset.ToSettings();
            }

            if (!settings.IsValid)
            {
                error = $"{ImageToLevelConfig.AssetPath} is invalid: " + string.Join(" ", settings.Errors);
                return null;
            }

            var master = MasterPalette.Load(MasterPalette.DefaultPath);
            if (!master.Succeeded)
            {
                error = master.Error;
                return null;
            }

            var named = new List<NamedColor>();
            foreach (var color in master.Colors)
            {
                named.Add(new NamedColor(color.Name, color.Symbol, color.Hex));
            }

            var simConfig = AssetDatabase.LoadAssetAtPath<SimConfig>(SceneSetup.SimConfigPath);
            if (simConfig == null)
            {
                error = $"SimConfig not found at {SceneSetup.SimConfigPath}.";
                return null;
            }

            error = null;
            return new ImageToLevelInputs(settings, named.AsReadOnly(), simConfig.ToData(), note);
        }
    }

    /// <summary>
    /// Runs a <see cref="PlayabilityLoop"/> in the Editor, one step at a time
    /// behind a cancelable progress bar (no threads). Cancel stops after the
    /// running step and keeps the best result so far.
    /// </summary>
    public static class ImageToLevelRunner
    {
        /// <summary>
        /// Runs <paramref name="loop"/> to the end. <paramref name="isCancelled"/> is
        /// asked before every step with the step's label and progress 0..1; true
        /// cancels. Returns the result and the wall time in milliseconds (Editor only,
        /// never part of a report).
        /// </summary>
        public static ConversionResult Run(PlayabilityLoop loop, Func<string, float, bool> isCancelled, out long elapsedMilliseconds)
        {
            if (loop == null)
            {
                throw new ArgumentNullException(nameof(loop));
            }

            var watch = Stopwatch.StartNew();
            while (!loop.IsFinished)
            {
                var progress = Math.Min(1f, (float)loop.StepsDone / loop.StepEstimate);
                if (isCancelled != null && isCancelled(loop.NextLabel, progress))
                {
                    loop.Cancel();
                    break;
                }

                loop.Step();
            }

            watch.Stop();
            elapsedMilliseconds = watch.ElapsedMilliseconds;
            return loop.Result();
        }

        /// <summary>A cancel check that shows Unity's cancelable progress bar titled <paramref name="title"/>; call ClearProgressBar after.</summary>
        public static Func<string, float, bool> ProgressBar(string title) =>
            (label, progress) => EditorUtility.DisplayCancelableProgressBar(title, label, progress);
    }
}
