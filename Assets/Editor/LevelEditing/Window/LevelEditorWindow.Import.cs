using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    // Import and generate foldout: PNG import (D10: outliers are reported, never merged silently),
    // palette from PNG, the text grid exchange format and the queue generator.
    public sealed partial class LevelEditorWindow
    {
        private const float GridTextHeight = 120f;
        private const int MaxListedProblems = 10;
        private const int MaxHiddenPercent = 100;
        private const string PngExtension = "png";

        private void DrawImportPanel(float rowWidth)
        {
            var third = GUILayout.Width(ButtonWidth(rowWidth, 3, GUI.skin.button));
            var half = GUILayout.Width(ButtonWidth(rowWidth, 2, GUI.skin.button));
            var full = GUILayout.Width(ButtonWidth(rowWidth, 1, GUI.skin.button));
            isImportOpen = EditorGUILayout.BeginFoldoutHeaderGroup(isImportOpen, "Import and generate");
            if (isImportOpen)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Import PNG", third))
                    {
                        Queue(ImportPngCommand);
                    }

                    if (GUILayout.Button("Palette from PNG", third))
                    {
                        Queue(PaletteFromPngCommand);
                    }

                    using (new EditorGUI.DisabledScope(!session.CanAcceptNearest))
                    {
                        if (GUILayout.Button("Accept nearest", third))
                        {
                            AcceptNearest();
                        }
                    }
                }

                DrawOutliers();

                EditorGUILayout.LabelField("Text grid ('.' empty, one palette symbol per cell)", EditorStyles.wordWrappedLabel);
                gridText = EditorGUILayout.TextArea(gridText, GUILayout.Height(GridTextHeight));
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Import", half))
                    {
                        ImportTextGrid();
                    }

                    if (GUILayout.Button("Copy export", half))
                    {
                        CopyExport();
                    }
                }

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Generate queue", EditorStyles.boldLabel);
                generateColumns = EditorGUILayout.IntField("Columns", generateColumns);
                generateProfile = (QueueProfile)EditorGUILayout.EnumPopup("Profile", generateProfile);
                generateSeed = EditorGUILayout.IntField("Seed", generateSeed);
                generateHiddenPercent = EditorGUILayout.IntSlider("Hidden %", generateHiddenPercent, 0, MaxHiddenPercent);
                generateLinkCount = EditorGUILayout.IntField("Links", generateLinkCount);
                if (GUILayout.Button("Generate", full))
                {
                    GenerateQueue();
                }
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawOutliers()
        {
            var import = session.PendingImport;
            if (import == null || import.Outliers.Count == 0)
            {
                return;
            }

            var draft = session.Current;
            EditorGUILayout.LabelField($"{import.Outliers.Count} outlier pixel(s) left empty:", WarningLabel);
            foreach (var group in import.Groups)
            {
                var nearest = PaletteName(draft, group.NearestIndex);
                var first = group.Positions[0];
                var text = group.IsAmbiguous
                    ? FormattableString.Invariant(
                        $"{group.Hex} x{group.Positions.Count}, first at ({first.X}, {first.Y}), ambiguous: within tolerance of {nearest} at distance {group.NearestDistance:0.0} and {PaletteName(draft, group.SecondIndex)} at {group.SecondDistance:0.0}")
                    : FormattableString.Invariant(
                        $"{group.Hex} x{group.Positions.Count}, first at ({first.X}, {first.Y}), nearest {nearest} at distance {group.NearestDistance:0.0}");
                EditorGUILayout.LabelField(text, WarningLabel);
            }
        }

        // The palette entry's name, or "?" for no entry.
        private static string PaletteName(LevelDraft draft, int index) =>
            index >= 0 && index < draft.Palette.Count ? draft.Palette[index].Name : "?";

        private void ImportPngCommand()
        {
            if (!TryReadPng(out var png))
            {
                return;
            }

            // One undo step: master colors near the picture's outliers join the palette, then the board is imported.
            PixelImportResult import = null;
            var added = new List<DraftColor>();
            var surpriseBefore = session.Current.SurpriseCount;
            if (session.Apply("Import PNG", d => import = MasterImport.ImportPixels(d, png.Width, png.Height, png.Rgba, masterColors, added)).IsSuccess)
            {
                session.RememberImport(import);
                ReportImport(import, png.Width, png.Height, 0, MasterImport.AddedMessage(added), SurpriseImportNote(surpriseBefore));
            }
        }

        // One undo step: append the PNG's colors that the palette lacks, then import against the extended palette.
        private void PaletteFromPngCommand()
        {
            if (!TryReadPng(out var png))
            {
                return;
            }

            var proposal = PixelImport.PaletteFromPixels(png.Width, png.Height, png.Rgba);
            if (!proposal.Succeeded)
            {
                session.SetMessage(proposal.Error, true);
                return;
            }

            var additions = PaletteSuggestions.NewColorsFrom(session.Current.Palette, proposal.Colors);
            PixelImportResult import = null;
            var surpriseBefore = session.Current.SurpriseCount;
            var result = session.Apply("Palette from PNG", d =>
            {
                foreach (var color in additions)
                {
                    PaletteTools.Add(d, color.Name, color.Symbol, color.Hex);
                }

                import = PixelImport.Import(png.Width, png.Height, png.Rgba, d.Palette);
                BoardTools.SetCells(d, import.ToGrid());
            });

            if (result.IsSuccess)
            {
                session.RememberImport(import);
                ReportImport(import, png.Width, png.Height, additions.Count, null, SurpriseImportNote(surpriseBefore));
            }
        }

        private bool TryReadPng(out PngImage png)
        {
            png = null;
            var path = EditorUtility.OpenFilePanel("Import PNG", string.Empty, PngExtension);
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            png = PngReader.Read(path);
            if (!png.Succeeded)
            {
                session.SetMessage(png.Error, true);
                return false;
            }

            return true;
        }

        private void ReportImport(PixelImportResult import, int width, int height, int addedColors, string addedFromMaster = null, string surpriseNote = null)
        {
            var text = new StringBuilder(FormattableString.Invariant($"Imported {width}x{height}"));
            if (addedColors > 0)
            {
                text.Append(FormattableString.Invariant($", {addedColors} color(s) added to the palette"));
            }

            if (addedFromMaster != null)
            {
                text.Append(". ").Append(addedFromMaster);
            }

            if (surpriseNote != null)
            {
                text.Append(". ").Append(surpriseNote);
            }

            if (import.Outliers.Count > 0)
            {
                text.Append(FormattableString.Invariant($"; {import.Outliers.Count} outlier pixel(s) left empty, listed under the buttons"));
                session.SetMessage(text.Append('.').ToString(), true);
            }
            else
            {
                session.SetMessage(text.Append('.').ToString(), false);
            }
        }

        private void AcceptNearest()
        {
            var accepted = PixelImport.AcceptNearest(session.PendingImport);
            session.Apply("Accept nearest", d => BoardTools.SetCells(d, accepted.ToGrid()));
        }

        private void ImportTextGrid()
        {
            // One undo step: master colors for symbols the palette lacks join it, then the board is imported.
            MasterTextGridResult grid = null;
            var surpriseBefore = session.Current.SurpriseCount;
            if (!session.Apply("Import text grid", d => grid = MasterImport.ImportTextGrid(d, gridText, masterColors)).IsSuccess)
            {
                return;
            }

            var text = new StringBuilder();
            foreach (var note in new[] { MasterImport.AddedMessage(grid.Added), grid.MappedMessage(), SurpriseImportNote(surpriseBefore) })
            {
                if (note != null)
                {
                    text.Append(note).Append(". ");
                }
            }

            if (grid.Unknown.Count == 0)
            {
                if (text.Length > 0)
                {
                    session.SetMessage(text.ToString().TrimEnd(), false);
                }

                return;
            }

            text.Append(FormattableString.Invariant($"{grid.Unknown.Count} unknown symbol(s) left empty:"));
            for (var i = 0; i < grid.Unknown.Count && i < MaxListedProblems; i++)
            {
                var unknown = grid.Unknown[i];
                text.Append(FormattableString.Invariant($" '{unknown.Symbol}' at ({unknown.X}, {unknown.Y})"));
            }

            if (grid.Unknown.Count > MaxListedProblems)
            {
                text.Append(" ...");
            }

            session.SetMessage(text.ToString(), true);
        }

        private void CopyExport()
        {
            gridText = TextGrid.Export(session.Current);
            EditorGUIUtility.systemCopyBuffer = gridText;

            // A focused text area keeps showing its own buffer; drop focus so the new text appears.
            GUIUtility.keyboardControl = 0;
            var hasElements = session.Current.Elements.Count > 0;
            var hasSurprise = session.Current.SurpriseCount > 0;
            var note = hasElements && hasSurprise ? " (elements and Surprise flags not included)"
                : hasElements ? " (elements not included)"
                : hasSurprise ? " (Surprise flags not included)"
                : string.Empty;
            session.SetMessage("Board copied to the clipboard as a text grid." + note, false);
        }

        // Imports keep a Surprise flag where the new picture still has a Cube (Module 15); null when the draft had none.
        private string SurpriseImportNote(int before)
        {
            if (before == 0)
            {
                return null;
            }

            var kept = session.Current.SurpriseCount;
            return kept == before
                ? FormattableString.Invariant($"{kept} Surprise flag(s) kept")
                : FormattableString.Invariant($"{kept} Surprise flag(s) kept, {before - kept} dropped");
        }

        private void GenerateQueue()
        {
            var generated = QueueGenerator.Generate(
                session.Current, generateColumns, generateProfile, generateSeed, generateHiddenPercent, generateLinkCount);
            if (!generated.Succeeded)
            {
                session.SetMessage(generated.Error, true);
                return;
            }

            if (session.Apply("Generate queue", d => QueueTools.SetColumns(d, generated.Columns)).IsSuccess)
            {
                selection.Clear();
                session.SetMessage(
                    string.Format(CultureInfo.InvariantCulture, "Generated {0} Shooters in {1} columns.", CountShooters(generated), generated.Columns.Count),
                    false);
            }
        }

        private static int CountShooters(QueueGeneratorResult generated)
        {
            var count = 0;
            foreach (var column in generated.Columns)
            {
                count += column.Count;
            }

            return count;
        }
    }
}
