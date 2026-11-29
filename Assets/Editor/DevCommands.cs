using System;
using System.IO;
using System.Text;
using LoopBlast.Core;
using LoopBlast.ImageToLevel;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.Serialization;
using LoopBlast.Solver;
using LoopBlast.UI;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Batch checks over every level in the catalog: validity, and the solver's
    /// pressure report. Each level is reported on its own, so one broken file
    /// never hides the state of the others.
    /// </summary>
    public static class DevCommands
    {
        private const string ValidateCommandName = "Validate All Levels";
        private const string ReportCommandName = "Solver Report All Levels";
        private const string DifficultyCommandName = "Difficulty Report All Levels";

        [MenuItem("Loop Blast/Dev/Validate All Levels")]
        private static void ValidateAllLevels()
        {
            var names = LevelCatalog.List(LevelCatalog.DefaultFolder);
            var invalid = 0;
            foreach (var name in names)
            {
                if (TryLoad(name, out _, out var problem))
                {
                    Debug.Log($"{name}: OK");
                }
                else
                {
                    invalid++;
                    Debug.LogError($"{name}: {problem}");
                }
            }

            var summary = $"{ValidateCommandName}: {names.Count} levels, {invalid} invalid";
            if (invalid == 0)
            {
                Debug.Log(summary);
            }
            else
            {
                Debug.LogError(summary);
            }
        }

        [MenuItem("Loop Blast/Dev/Solver Report All Levels")]
        private static void SolverReportAllLevels()
        {
            var simConfig = AssetDatabase.LoadAssetAtPath<SimConfig>(SceneSetup.SimConfigPath);
            if (simConfig == null)
            {
                Debug.LogError($"{ReportCommandName}: SimConfig not found at {SceneSetup.SimConfigPath}.");
                return;
            }

            var config = simConfig.ToData();
            var names = LevelCatalog.List(LevelCatalog.DefaultFolder);
            try
            {
                for (var i = 0; i < names.Count; i++)
                {
                    var name = names[i];
                    EditorUtility.DisplayProgressBar(ReportCommandName, name, (float)i / names.Count);
                    if (!TryLoad(name, out var level, out _))
                    {
                        Debug.Log($"{name}: skipped, invalid (see {ValidateCommandName}).");
                        continue;
                    }

                    try
                    {
                        var report = LevelSolver.Pressure(level, config);
                        Debug.Log($"{name}:\n{report.ToText()}");
                    }
                    catch (Exception exception)
                    {
                        // A solver failure on one level must not stop the report for the rest.
                        Debug.LogError($"{name}: solver failed: {exception}");
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>
        /// Module 38: the D60 difficulty measure of every campaign level (level_001
        /// to the tier table's count) with the confirmation seed count of the
        /// Image to Level settings (50), judged by <see cref="CampaignDifficulty"/>:
        /// tier, mistake-loss rate, band or intro cap, IN or OUT, then a summary
        /// line. Read-only: it saves nothing, so it is safe to run any number of
        /// times. Takes minutes; the progress bar names the level being measured.
        /// </summary>
        [MenuItem("Loop Blast/Dev/Difficulty Report All Levels")]
        private static void DifficultyReportAllLevels()
        {
            var simConfig = AssetDatabase.LoadAssetAtPath<SimConfig>(SceneSetup.SimConfigPath);
            if (simConfig == null)
            {
                Debug.LogError($"{DifficultyCommandName}: SimConfig not found at {SceneSetup.SimConfigPath}.");
                return;
            }

            var config = simConfig.ToData();
            var tiers = LevelTierTable.Default;
            var bands = ImageToLevelSettings.Default;
            var settings = new DifficultySettings(slipRuns: bands.ConfirmSeeds);
            var text = new StringBuilder();
            var outside = 0;
            var failed = 0;
            try
            {
                for (var n = 1; n <= tiers.LevelCount; n++)
                {
                    var name = CampaignLevels.IdOf(n);
                    EditorUtility.DisplayProgressBar(DifficultyCommandName, name, (float)(n - 1) / tiers.LevelCount);
                    if (!TryLoad(name, out var level, out var problem))
                    {
                        failed++;
                        text.Append($"{name}: skipped, {problem}\n");
                        continue;
                    }

                    try
                    {
                        var report = DifficultyMeasure.Measure(level, config, settings);
                        var verdict = CampaignDifficulty.Judge(n, report.MistakeLossPercent, tiers, UnlockSchedule.Default, bands);
                        if (!verdict.IsIn)
                        {
                            outside++;
                        }

                        text.Append(verdict.ToText())
                            .Append($" lookahead {report.Clean.Outcome} greedy {report.Greedy.Outcome}\n");
                    }
                    catch (Exception exception)
                    {
                        // A solver failure on one level must not stop the report for the rest.
                        failed++;
                        text.Append($"{name}: solver failed: {exception.Message}\n");
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            var summary = $"{DifficultyCommandName}: {tiers.LevelCount} levels, {settings.SlipRuns} seeds, {outside} OUT, {failed} failed";
            text.Append(summary);
            if (outside == 0 && failed == 0)
            {
                Debug.Log(text.ToString());
            }
            else
            {
                Debug.LogWarning(text.ToString());
            }
        }

        private const string ShowPerfToolsMenu = "Loop Blast/Dev/Show Perf Tools";

        /// <summary>
        /// Toggles the Module 24 FPS readout and "Auto" button in the Editor
        /// (hidden by default, so they stay out of screenshots). Stored in
        /// EditorPrefs and read when a level starts; development player builds
        /// always show them. Writes only the one flag, so it is safe to run any
        /// number of times.
        /// </summary>
        [MenuItem(ShowPerfToolsMenu)]
        private static void ToggleShowPerfTools()
        {
            var isShown = !EditorPrefs.GetBool(PerfTools.EditorShowKey, false);
            EditorPrefs.SetBool(PerfTools.EditorShowKey, isShown);
            Menu.SetChecked(ShowPerfToolsMenu, isShown);
            Debug.Log($"Dev: perf tools {(isShown ? "shown" : "hidden")} in the Editor from the next level start.");
        }

        // Keeps the check mark in step with the stored flag every time the menu opens.
        [MenuItem(ShowPerfToolsMenu, true)]
        private static bool ToggleShowPerfToolsValidate()
        {
            Menu.SetChecked(ShowPerfToolsMenu, EditorPrefs.GetBool(PerfTools.EditorShowKey, false));
            return true;
        }

        /// <summary>
        /// LevelLoader's parsing path without its throw on validation: parse with
        /// LevelJson and LevelMapper, then run LevelValidator. Returns false with
        /// a description when the file cannot be read or parsed, or is invalid.
        /// </summary>
        private static bool TryLoad(string name, out LevelData level, out string problem)
        {
            try
            {
                var json = File.ReadAllText(LevelCatalog.PathOf(LevelCatalog.DefaultFolder, name));
                level = LevelMapper.ToModel(LevelJson.Read(json));
            }
            catch (Exception exception)
            {
                level = null;
                problem = $"could not be parsed: {exception.Message}";
                return false;
            }

            var errors = LevelValidator.Validate(level);
            if (errors.Count == 0)
            {
                problem = null;
                return true;
            }

            var text = new StringBuilder($"{errors.Count} validation error(s)");
            for (var i = 0; i < errors.Count; i++)
            {
                text.Append("\n- ").Append(errors[i]);
            }

            problem = text.ToString();
            return false;
        }
    }
}
