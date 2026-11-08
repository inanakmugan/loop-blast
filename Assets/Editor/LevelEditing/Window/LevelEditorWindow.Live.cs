using System;
using System.Diagnostics;
using System.Globalization;
using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Solver;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    // Message line and live panel: build problems, validator errors, the demand readout and the solver.
    // The solver tables are built from PressureReport and PlayResult values, never by parsing the report text.
    public sealed partial class LevelEditorWindow
    {
        // Demand readout columns.
        private const float DemandNameWidth = 140f;
        private const float DemandValueWidth = 90f;

        // Color metrics table columns.
        private const float ColorNameColumnWidth = 110f;
        private const float CubesColumnWidth = 50f;
        private const float AmmoColumnWidth = 50f;
        private const float ShootersColumnWidth = 64f;
        private const float ExposedColumnWidth = 60f;
        private const float DepthColumnWidth = 50f;
        private const float MaxDepthColumnWidth = 70f;
        private const float FrontAmmoColumnWidth = 76f;
        private const float TrappedColumnWidth = 60f;
        private const float TrappedDepthColumnWidth = 90f;

        // Runs table columns.
        private const float PolicyColumnWidth = 120f;
        private const float OutcomeColumnWidth = 76f;
        private const float TicksColumnWidth = 60f;
        private const float FinaleColumnWidth = 60f;
        private const float ParksColumnWidth = 50f;
        private const float MaxSlotsColumnWidth = 70f;
        private const float MinTraysColumnWidth = 70f;
        private const float StallChecksColumnWidth = 84f;
        private const float LossColumnWidth = 90f;

        private const int OutcomeColumn = 1;
        private const string NoValue = "-";
        private const string CheckMark = "✓";

        private readonly float[] demandWidths = { DemandNameWidth, DemandValueWidth, DemandValueWidth };
        private readonly string[] demandHeaders = { "Color", "Hit Demand", "Queue ammo" };

        private readonly float[] colorWidths =
        {
            ColorNameColumnWidth, CubesColumnWidth, AmmoColumnWidth, ShootersColumnWidth, ExposedColumnWidth,
            DepthColumnWidth, MaxDepthColumnWidth, FrontAmmoColumnWidth, TrappedColumnWidth, TrappedDepthColumnWidth
        };

        private readonly string[] colorHeaders =
        {
            "Color", "Cubes", "Ammo", "Shooters", "Exposed", "Depth", "Max depth", "Front ammo", "Trapped", "Trapped depth"
        };

        private readonly float[] runWidths =
        {
            PolicyColumnWidth, OutcomeColumnWidth, TicksColumnWidth, FinaleColumnWidth, ParksColumnWidth,
            MaxSlotsColumnWidth, MinTraysColumnWidth, StallChecksColumnWidth, LossColumnWidth
        };

        private readonly string[] runHeaders =
        {
            "Policy", "Outcome", "Ticks", "Finale", "Parks", "Max slots", "Min trays", "Stall checks", "Loss"
        };

        private GUIStyle greenBoldStyle;
        private GUIStyle amberBoldStyle;
        private GUIStyle redBoldStyle;
        private GUIStyle greyMiniStyle;
        private string countRuleError;
        private GUIStyle amberMiniStyle;

        private void DrawMessageLine()
        {
            if (string.IsNullOrEmpty(session.Message))
            {
                return;
            }

            EditorGUILayout.LabelField(session.Message, session.IsMessageError ? ErrorLabel : EditorStyles.wordWrappedLabel);
        }

        private void DrawLivePanel(float rowWidth)
        {
            isLiveOpen = EditorGUILayout.BeginFoldoutHeaderGroup(isLiveOpen, "Live panel");
            if (isLiveOpen)
            {
                DrawProblems();
                DrawCountWarnings();
                DrawDemand(rowWidth);
                EditorGUILayout.LabelField(live.KeysAndLocksLine, live.KeyCount == live.LockCount ? EditorStyles.label : AmberBold);
                if (live.HasHammersLine)
                {
                    // D56: the validator reports a difference as HammerCountMismatch.
                    EditorGUILayout.LabelField(live.HammersLine, live.AreHammersMatched ? EditorStyles.label : AmberBold);
                }

                EditorGUILayout.Space();
                DrawSolver(rowWidth);
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawProblems()
        {
            if (live.BuildProblems.Count > 0)
            {
                EditorGUILayout.LabelField($"Build problems: {live.BuildProblems.Count}", RedBold);
                foreach (var problem in live.BuildProblems)
                {
                    EditorGUILayout.LabelField(problem, ErrorLabel);
                }

                return;
            }

            if (live.ValidatorLines.Count == 0)
            {
                EditorGUILayout.LabelField($"{CheckMark} Validator: no errors", GreenBold);
                return;
            }

            EditorGUILayout.LabelField($"Validator: {live.ValidatorLines.Count} error(s)", RedBold);
            foreach (var line in live.ValidatorLines)
            {
                EditorGUILayout.LabelField(line, ErrorLabel);
            }
        }

        // Module 28 follow-ups: counts the floor sizes, Doors that cover busy Cells or hide their count. Warnings, never errors.
        private void DrawCountWarnings()
        {
            if (!live.ChecksCounts)
            {
                EditorGUILayout.LabelField($"Readability check unavailable: {countRuleError}", GreyMini);
                return;
            }

            if (live.CountWarnings.Count == 0)
            {
                return;
            }

            EditorGUILayout.LabelField($"Readability: {live.CountWarnings.Count} warning(s)", AmberBold);
            foreach (var line in live.CountWarnings)
            {
                EditorGUILayout.LabelField(line, WarningLabel);
            }
        }

        // The count fit the game sizes counts with, from the same EffectsConfig and number font (Module 28 follow-up);
        // null, with the reason in error, when either asset is missing.
        private static CountFitRule? LoadCountRule(out string error)
        {
            var config = AssetDatabase.LoadAssetAtPath<EffectsConfig>(SceneSetup.EffectsConfigPath);
            if (config == null)
            {
                error = $"no EffectsConfig at {SceneSetup.EffectsConfigPath}.";
                return null;
            }

            const string spritesPath = LoopBlast.EditorTools.Art.BuildGameplaySprites.AssetPath;
            var sprites = AssetDatabase.LoadAssetAtPath<GameplaySprites>(spritesPath);
            if (sprites == null || sprites.NumberFont == null)
            {
                error = $"no number font in {spritesPath}.";
                return null;
            }

            error = null;
            return CountStyle.RuleFor(sprites.NumberFont, config);
        }

        private void DrawDemand(float rowWidth)
        {
            TableRow(rowWidth, demandWidths, demandHeaders, EditorStyles.boldLabel);
            foreach (var row in live.Demand)
            {
                var matches = row.HitDemand.HasValue && row.HitDemand.Value == row.QueueAmmo;
                var demand = row.HitDemand.HasValue ? Number(row.HitDemand.Value) : NoValue;
                TableRow(rowWidth, demandWidths, new[] { row.Name, demand, Number(row.QueueAmmo) }, matches ? EditorStyles.label : AmberBold);
            }
        }

        private void DrawSolver(float rowWidth)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Solver", EditorStyles.boldLabel, GUILayout.ExpandWidth(false));
                autoSolver = GUILayout.Toggle(autoSolver, "Auto", GUILayout.ExpandWidth(false));
                using (new EditorGUI.DisabledScope(!live.IsSolvable))
                {
                    if (GUILayout.Button("Run solver", GUILayout.ExpandWidth(false)))
                    {
                        RunSolver();
                    }
                }

                GUILayout.FlexibleSpace();
            }

            if (!live.IsSolvable)
            {
                EditorGUILayout.LabelField("Runs once the draft builds and has no validator errors.", EditorStyles.wordWrappedMiniLabel);
            }

            var result = live.LastResult;
            if (result == null)
            {
                return;
            }

            if (result.Report != null)
            {
                EditorGUILayout.LabelField(
                    string.Format(CultureInfo.InvariantCulture, "{0}/{1} runs won", result.WonRuns, result.RunCount),
                    VerdictStyle(result.Verdict));
            }

            DrawSolverStatus(result);
            if (result.Error != null)
            {
                EditorGUILayout.LabelField("Solver failed: " + result.Error, ErrorLabel);
            }

            if (result.Report == null)
            {
                return;
            }

            var report = result.Report;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(HeaderLine(report), BoldWrappedLabel);
            EditorGUILayout.Space();
            DrawColorTable(report, rowWidth);
            EditorGUILayout.Space();
            DrawRunTable(report, rowWidth);
            DrawMismatchLines(report);
        }

        private void DrawSolverStatus(SolverResult result)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(
                    FormattableString.Invariant($"Computed for version {result.Version} in {result.ElapsedMilliseconds:0} ms"),
                    GreyMini,
                    GUILayout.ExpandWidth(false));
                if (live.IsOutdated)
                {
                    GUILayout.Label("(outdated)", AmberMini, GUILayout.ExpandWidth(false));
                }

                if (result.IsSlow)
                {
                    GUILayout.Label(FormattableString.Invariant($"slow: over {LivePanelModel.SlowRunMilliseconds:0} ms"), AmberMini, GUILayout.ExpandWidth(false));
                }

                GUILayout.FlexibleSpace();
            }
        }

        private static string HeaderLine(PressureReport report)
        {
            var s = report.Static;
            return FormattableString.Invariant(
                $"Level {report.Level.Id} \"{report.Level.Name}\"   size {s.Width}x{s.Height}   cubes {s.TotalCubes}   colors {s.ColorCount}   queue {s.QueueColumns}   hidden {s.HiddenCount}   links {s.LinkCount}   trays {s.TrayCount}   slots {s.SlotCount}");
        }

        private void DrawColorTable(PressureReport report, float rowWidth)
        {
            TableRow(rowWidth, colorWidths, colorHeaders, EditorStyles.boldLabel);
            foreach (var c in report.Static.Colors)
            {
                TableRow(rowWidth, colorWidths, new[]
                {
                    c.Name, Number(c.CubeCount), Number(c.AmmoTotal), Number(c.ShooterCount), Number(c.ExposedAtStart),
                    Number(c.LayerDepth), Number(c.MaxLayerDepth), Number(c.FrontAmmo), Number(c.TrappedRemainder), Number(c.TrappedDepth)
                }, EditorStyles.label);
            }
        }

        private void DrawRunTable(PressureReport report, float rowWidth)
        {
            TableRow(rowWidth, runWidths, runHeaders, EditorStyles.boldLabel);
            foreach (var r in report.Runs)
            {
                TableRow(rowWidth, runWidths, new[]
                {
                    r.PolicyName,
                    r.IsBaseline ? r.OutcomeText : OutcomeText(r.Outcome),
                    Number(r.Ticks),
                    r.FinaleTick.HasValue ? Number(r.FinaleTick.Value) : NoValue,
                    Number(r.Parks),
                    Number(r.MaxSlotsUsed),
                    Number(r.MinFreeTrays),
                    Number(r.StallChecks),
                    r.LossReason.HasValue ? r.LossReason.Value.ToString() : NoValue
                }, EditorStyles.label, OutcomeColumn, OutcomeStyle(r.Outcome));
            }
        }

        // D21: a won run whose hits differ from the computed Hit Demand, from the run's own values.
        private void DrawMismatchLines(PressureReport report)
        {
            foreach (var r in report.Runs)
            {
                if (!r.HitDemandMatches)
                {
                    EditorGUILayout.LabelField(
                        FormattableString.Invariant($"{PressureReport.HitDemandMismatchPrefix} run {r.PolicyName} hits {r.Hits} demand {HitDemand.Total(report.Level)}"),
                        RedBold);
                }
            }
        }

        // One table row: fixed column widths from the left, all scaled down by the same factor only when the
        // row is narrower than their total, so cells never run past the panel.
        private static void TableRow(float rowWidth, float[] widths, string[] cells, GUIStyle style, int highlight = -1, GUIStyle highlightStyle = null)
        {
            var margin = Math.Max(style.margin.left, style.margin.right);
            var total = 0f;
            foreach (var width in widths)
            {
                total += width;
            }

            var scale = Math.Min(1f, Math.Max(0f, rowWidth - (widths.Length + 1) * margin) / total);
            using (new EditorGUILayout.HorizontalScope())
            {
                for (var i = 0; i < widths.Length; i++)
                {
                    var cellStyle = i == highlight && highlightStyle != null ? highlightStyle : style;
                    GUILayout.Label(cells[i], cellStyle, GUILayout.Width((float)Math.Floor(widths[i] * scale)));
                }

                GUILayout.FlexibleSpace();
            }
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string OutcomeText(PlayOutcome outcome)
        {
            switch (outcome)
            {
                case PlayOutcome.Won:
                    return "Won";
                case PlayOutcome.Lost:
                    return "Lost";
                default:
                    return "Timed out";
            }
        }

        private GUIStyle OutcomeStyle(PlayOutcome outcome)
        {
            switch (outcome)
            {
                case PlayOutcome.Won:
                    return GreenBold;
                case PlayOutcome.Lost:
                    return RedBold;
                default:
                    return AmberBold;
            }
        }

        private GUIStyle VerdictStyle(SolverVerdict verdict)
        {
            switch (verdict)
            {
                case SolverVerdict.AllWon:
                    return GreenBold;
                case SolverVerdict.SomeLost:
                    return AmberBold;
                default:
                    return RedBold;
            }
        }

        // Styles need EditorStyles, which exist only inside OnGUI, so they are built on first use.
        private GUIStyle GreenBold => greenBoldStyle ?? (greenBoldStyle = Colored(EditorStyles.boldLabel, GreenTextColor));

        private GUIStyle AmberBold => amberBoldStyle ?? (amberBoldStyle = Colored(EditorStyles.boldLabel, AmberTextColor));

        private GUIStyle RedBold => redBoldStyle ?? (redBoldStyle = Colored(EditorStyles.boldLabel, RedTextColor, isWrapped: true));

        private GUIStyle GreyMini => greyMiniStyle ?? (greyMiniStyle = Colored(EditorStyles.miniLabel, GreyTextColor));

        private GUIStyle AmberMini => amberMiniStyle ?? (amberMiniStyle = Colored(EditorStyles.miniLabel, AmberTextColor));

        private static GUIStyle Colored(GUIStyle baseStyle, Color color, bool isWrapped = false)
        {
            var style = new GUIStyle(baseStyle) { wordWrap = isWrapped };
            style.normal.textColor = color;
            return style;
        }

        // Synchronous on the main thread, no threads; a slow level is flagged in the panel instead.
        private void RunSolver()
        {
            live.Observe(session.Version, session.Current, EditorApplication.timeSinceStartup);
            if (!live.IsSolvable)
            {
                return;
            }

            var version = live.Version;
            var simConfig = AssetDatabase.LoadAssetAtPath<SimConfig>(SceneSetup.SimConfigPath);
            if (simConfig == null)
            {
                live.RecordFailure(version, $"SimConfig not found at {SceneSetup.SimConfigPath}.", 0);
                return;
            }

            var watch = Stopwatch.StartNew();
            try
            {
                var report = LevelSolver.Pressure(live.Level, simConfig.ToData());
                live.RecordRun(version, report, watch.Elapsed.TotalMilliseconds);
            }
            catch (Exception exception)
            {
                // A solver failure is shown in the panel; it must not break the window.
                live.RecordFailure(version, exception.Message, watch.Elapsed.TotalMilliseconds);
            }
        }
    }
}
