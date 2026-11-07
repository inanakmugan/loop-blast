using System;
using LoopBlast.Core;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    // Left panel: palette swatches and editing, tool buttons and the whole-board actions.
    public sealed partial class LevelEditorWindow
    {
        private const float SwatchSize = 18f;
        private const float ColorFieldWidth = 52f;
        private const float MasterSwatchSize = 18f;
        private const float MasterSwatchGap = 3f;
        private const float AnchorButtonSize = 26f;
        private const float AnchorButtonGap = 2f;
        private const float BrightTextLuminance = 0.55f;
        private const int AnchorGridSide = 3;

        private const int ToolGridColumns = 2;

        // Up, Down and Remove under each Pipe stage (D47).
        private const int PipeStageButtons = 3;
        private const float OutlineWidth = 2f;

        // Instance fields, not statics: arrays are mutable and the project allows no mutable statics.
        private readonly string[] toolNames = { "Pencil (B)", "Eraser (E)", "Fill (G)", "Rect (R)", "Element (U)", "Select (V)", "Surprise (S)" };
        private readonly GUIContent[] symmetryContents =
        {
            new GUIContent("Off", "No mirroring"),
            new GUIContent("V", "Vertical axis: mirror left-right"),
            new GUIContent("H", "Horizontal axis: mirror top-bottom"),
            new GUIContent("Both", "Both axes: four cells per cell painted")
        };

        // In ResizeAnchor order: three rows of three, top-left first.
        private readonly string[] anchorMarks = { "TL", "T", "TR", "L", "C", "R", "BL", "B", "BR" };

        private readonly ColorPickBuffer colorPick = new ColorPickBuffer();
        private GUIStyle errorLabelStyle;
        private GUIStyle warningLabelStyle;
        private GUIStyle centeredLabelStyle;
        private GUIStyle boldWrappedLabelStyle;
        private GUIStyle anchorButtonStyle;

        private void DrawPalettePanel(float width, float height)
        {
            var draft = session.Current;
            var inner = InnerWidth(width);
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(width), GUILayout.Height(height)))
            using (var scroll = VerticalScroll(paletteScroll, GUILayout.ExpandHeight(true)))
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(inner)))
            {
                paletteScroll = scroll.scrollPosition;
                DrawMasterPalette(draft, inner);
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Palette", EditorStyles.boldLabel);
                var colors = PaletteColors(draft);
                for (var i = 0; i < draft.Palette.Count; i++)
                {
                    DrawSwatchRow(draft, colors, i, inner);
                }

                var half = GUILayout.Width(ButtonWidth(inner, 2, GUI.skin.button));
                var hasSelection = currentColor >= 0 && currentColor < draft.Palette.Count;
                var index = currentColor;
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Add", half))
                    {
                        var added = PaletteSuggestions.NewColor(draft.Palette);
                        if (session.Apply("Add color", d => PaletteTools.Add(d, added.Name, added.Symbol, added.Hex)).IsSuccess)
                        {
                            currentColor = draft.Palette.Count;
                        }
                    }

                    using (new EditorGUI.DisabledScope(!hasSelection))
                    {
                        if (GUILayout.Button("Remove", half))
                        {
                            session.Apply("Remove color", d => PaletteTools.Remove(d, index));
                        }
                    }
                }

                using (new EditorGUILayout.HorizontalScope())
                using (new EditorGUI.DisabledScope(!hasSelection))
                {
                    if (GUILayout.Button("Move up", half) && index > 0 &&
                        session.Apply("Move color", d => PaletteTools.Move(d, index, index - 1)).IsSuccess)
                    {
                        currentColor = index - 1;
                    }

                    if (GUILayout.Button("Move down", half) && index < draft.Palette.Count - 1 &&
                        session.Apply("Move color", d => PaletteTools.Move(d, index, index + 1)).IsSuccess)
                    {
                        currentColor = index + 1;
                    }
                }

                if (GUILayout.Button(new GUIContent("Remove unused", "Remove every color no cube, element and Shooter uses"),
                        GUILayout.Width(ButtonWidth(inner, 1, GUI.skin.button))))
                {
                    // Indices shift when colors go; keep the same color selected if it survived.
                    var selectedHex = hasSelection ? draft.Palette[index].Hex : null;
                    if (session.Apply("Remove unused colors", d => PaletteActions.RemoveUnused(d)).IsSuccess && selectedHex != null)
                    {
                        currentColor = Math.Max(0, PaletteActions.IndexOfHex(session.Current.Palette, selectedHex));
                    }
                }

                DrawColorFields(draft);

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Tools", EditorStyles.boldLabel);
                var gridWidth = inner - 2f * Math.Max(GUI.skin.button.margin.left, GUI.skin.button.margin.right);
                var selectedTool = GUILayout.SelectionGrid((int)tool, toolNames, ToolGridColumns, GUILayout.Width(gridWidth));
                if (selectedTool != (int)tool)
                {
                    SelectTool((BoardTool)selectedTool);
                }

                isRectangleFilled = EditorGUILayout.Toggle("Rect filled", isRectangleFilled);
                EditorGUILayout.LabelField("Symmetry (Pencil, Eraser)");
                symmetry = (Symmetry)GUILayout.Toolbar((int)symmetry, symmetryContents, GUILayout.Width(gridWidth));
                if (tool == BoardTool.Element)
                {
                    elementType = (ElementType)EditorGUILayout.EnumPopup("Element type", elementType);
                    if (elementType == ElementType.Door)
                    {
                        // A new Door starts at DoorHitCountPerCell x length and is edited afterwards (D37).
                        EditorGUILayout.LabelField(
                            $"Drag a straight line from the housing end; a click makes a 1x1 Door. New hit count = {ElementTools.DoorHitCountPerCell} x length.",
                            EditorStyles.wordWrappedMiniLabel);
                    }
                    else if (elementType == ElementType.Pipe)
                    {
                        // A new Pipe starts at DefaultPipeCapacity and is edited afterwards (D38); its size is the drag's (D62).
                        EditorGUILayout.LabelField(
                            $"Drag a square from the pressed cell: its side is the drag's longer side, {ElementRules.PipeMinSize} to {ElementRules.PipeMaxSize} cells; a click places a {ElementRules.PipeMinSize}x{ElementRules.PipeMinSize} Pipe with the pressed cell as its top-left corner. New capacity = {ElementTools.DefaultPipeCapacity}.",
                            EditorStyles.wordWrappedMiniLabel);
                    }
                    else if (elementType == ElementType.Wall)
                    {
                        // A Wall has no Color and no hit count (D39).
                        EditorGUILayout.LabelField(
                            "Drag a rectangle of any size; a click makes a 1x1 Wall. Cubes under it are cleared. Walls are never hit or removed.",
                            EditorStyles.wordWrappedMiniLabel);
                    }
                    else if (elementType == ElementType.Snake)
                    {
                        // A Snake's hits are its length, nest included (D44).
                        EditorGUILayout.LabelField(
                            "Drag from the nest to the head through the cells the path should take; drag back to undo the last cell. The path cannot cross itself or an element; Cubes under it are cleared. A click alone makes nothing.",
                            EditorStyles.wordWrappedMiniLabel);
                    }
                    else if (elementType == ElementType.Ice)
                    {
                        // Ice has no Color; its count drops by 1 for every Cube destroyed anywhere (D42, D46).
                        newIceCount = EditorGUILayout.IntField("New count", newIceCount);
                        EditorGUILayout.LabelField(
                            "Drag a rectangle over Cubes and empty cells; a click makes a 1x1 Ice. The Cubes under it stay. Ice cannot cover or cross an element.",
                            EditorStyles.wordWrappedMiniLabel);
                    }
                    else if (elementType == ElementType.Plank)
                    {
                        // A Plank has no Color; each Hammer that lands lowers its count by 1 (D56).
                        newPlankCount = EditorGUILayout.IntField("New count", newPlankCount);
                        EditorGUILayout.LabelField(
                            "Drag a rectangle over Cubes and empty cells; a click makes a 1x1 Plank. The Cubes under it stay. A Plank cannot cover or cross an element or Ice, and a level has at most one. Put as many Hammers in the Queue as its count.",
                            EditorStyles.wordWrappedMiniLabel);
                    }
                    else if (ElementRules.HasStoredHitCount(elementType))
                    {
                        newElementHitCount = EditorGUILayout.IntField("New hit count", newElementHitCount);
                        EditorGUILayout.LabelField("Click or drag on free cells to create; click an element to select it, drag it to move it.", EditorStyles.wordWrappedMiniLabel);
                    }
                    else
                    {
                        EditorGUILayout.LabelField("Click a free or Cube cell to place a 1x1 Key (a Cube there is cleared).", EditorStyles.wordWrappedMiniLabel);
                    }
                }
                else if (tool == BoardTool.Surprise)
                {
                    EditorGUILayout.LabelField(
                        "Click or drag over Cubes to mark them Surprise (\"?\" in game until a line to an edge clears). The first Cube decides mark or unmark; empty cells are skipped.",
                        EditorStyles.wordWrappedMiniLabel);
                }

                DrawSelectedElementFields(draft, inner);

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Board", EditorStyles.boldLabel);
                DrawResize(draft, inner);

                var third = GUILayout.Width(ButtonWidth(inner, 3, GUI.skin.button));
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Mirror H", third))
                    {
                        session.Apply("Mirror H", BoardTools.MirrorHorizontal);
                    }

                    if (GUILayout.Button("Mirror V", third))
                    {
                        session.Apply("Mirror V", BoardTools.MirrorVertical);
                    }

                    // Every cell empty and every element gone, same size; palette and queue untouched. One undo step.
                    if (GUILayout.Button("Clear board", third))
                    {
                        session.Apply("Clear board", BoardTools.Clear);
                    }
                }

                DrawReplaceColor(draft, inner);
            }
        }

        // Master palette swatches wrap to the column width; one already in the level palette is outlined. A click
        // selects the level's color with that hex, or adds the master color first (one undo step).
        private void DrawMasterPalette(LevelDraft draft, float rowWidth)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Master palette", EditorStyles.boldLabel, GUILayout.ExpandWidth(false));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("Reload", MasterPalette.DefaultPath), EditorStyles.miniButton, GUILayout.ExpandWidth(false)))
                {
                    var master = MasterPalette.Load(MasterPalette.DefaultPath);
                    masterColors = master.Colors;
                    masterError = master.Error;
                    if (masterError != null)
                    {
                        session.SetMessage(masterError, true);
                    }
                }
            }

            if (masterColors.Count == 0)
            {
                EditorGUILayout.LabelField(masterError != null ? "Master palette unavailable; see the message line." : "Master palette is empty.", EditorStyles.wordWrappedMiniLabel);
                return;
            }

            var step = MasterSwatchSize + MasterSwatchGap;
            var perRow = Math.Max(1, (int)((rowWidth + MasterSwatchGap) / step));
            var rows = (masterColors.Count + perRow - 1) / perRow;
            var grid = GUILayoutUtility.GetRect(rowWidth, rows * step - MasterSwatchGap, GUILayout.Width(rowWidth), GUILayout.Height(rows * step - MasterSwatchGap));
            for (var i = 0; i < masterColors.Count; i++)
            {
                var color = masterColors[i];
                var rect = new Rect(grid.x + i % perRow * step, grid.y + i / perRow * step, MasterSwatchSize, MasterSwatchSize);
                if (Event.current.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(rect, ColorOfHex(color.Hex));
                    if (PaletteActions.IndexOfHex(draft.Palette, color.Hex) >= 0)
                    {
                        DrawOutline(rect, SelectionColor);
                    }
                }

                if (GUI.Button(rect, new GUIContent(string.Empty, $"{color.Name} {color.Hex}"), GUIStyle.none))
                {
                    var selected = -1;
                    if (session.Apply("Add color " + color.Name, d => selected = PaletteActions.AddOrFind(d, color)).IsSuccess)
                    {
                        currentColor = selected;
                    }
                }
            }
        }

        private void DrawSwatchRow(LevelDraft draft, Color[] colors, int index, float rowWidth)
        {
            var entry = draft.Palette[index];
            using (new EditorGUILayout.HorizontalScope())
            {
                var swatch = GUILayoutUtility.GetRect(SwatchSize, SwatchSize, GUILayout.Width(SwatchSize), GUILayout.Height(SwatchSize));
                if (Event.current.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(swatch, colors[index]);
                    if (index == currentColor)
                    {
                        DrawOutline(swatch, SelectionColor);
                    }
                }

                var labelWidth = ButtonWidth(rowWidth - SwatchSize, 1, EditorStyles.miniButton);
                var isSelected = GUILayout.Toggle(index == currentColor, $"{entry.Symbol}  {entry.Name}", EditorStyles.miniButton, GUILayout.Width(labelWidth));
                if (isSelected && index != currentColor)
                {
                    currentColor = index;
                }
            }
        }

        private void DrawColorFields(LevelDraft draft)
        {
            if (currentColor < 0 || currentColor >= draft.Palette.Count)
            {
                return;
            }

            var index = currentColor;
            var entry = draft.Palette[index];
            var colorName = EditorGUILayout.DelayedTextField("Name", entry.Name);
            if (colorName != entry.Name)
            {
                session.Apply("Rename color", d => PaletteTools.Rename(d, index, colorName));
            }

            var symbol = EditorGUILayout.DelayedTextField("Symbol", entry.Symbol.ToString());
            if (symbol != entry.Symbol.ToString())
            {
                if (symbol.Length == 1)
                {
                    session.Apply("Set symbol", d => PaletteTools.SetSymbol(d, index, symbol[0]));
                }
                else
                {
                    session.SetMessage($"A symbol is exactly one character, got '{symbol}'.", true);
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                var hex = EditorGUILayout.DelayedTextField("Hex", entry.Hex);
                if (hex != entry.Hex)
                {
                    CommitColorPick();
                    session.Apply("Set hex", d => PaletteTools.SetHex(d, index, hex));
                }

                // The picker shows a pending pick while it is being dragged; the draft changes only on commit.
                var shown = colorPick.IsPendingFor(index, session.Version) ? colorPick.Hex : entry.Hex;
                EditorGUI.BeginChangeCheck();
                var picked = EditorGUILayout.ColorField(GUIContent.none, ColorOfHex(shown), true, false, false, GUILayout.Width(ColorFieldWidth));
                if (EditorGUI.EndChangeCheck())
                {
                    var color = (Color32)picked;
                    if (colorPick.HasPending && !colorPick.IsPendingFor(index, session.Version))
                    {
                        CommitColorPick();
                    }

                    colorPick.Change(index, PaletteTools.FormatHex(color.r, color.g, color.b), session.Version, EditorApplication.timeSinceStartup);
                }
            }
        }

        // Writes a pending picker color as one "Set hex" step. A pick started on another draft version (an undo
        // or a load happened in between) is dropped rather than written to the wrong entry.
        private void CommitColorPick()
        {
            if (!colorPick.HasPending)
            {
                return;
            }

            var (index, hex, version) = colorPick.Take();
            if (version != session.Version || index < 0 || index >= session.Current.Palette.Count || session.Current.Palette[index].Hex == hex)
            {
                return;
            }

            session.Apply("Set hex", d => PaletteTools.SetHex(d, index, hex));
        }

        private static Color ColorOfHex(string hex) =>
            PaletteTools.TryParseHex(hex, out var r, out var g, out var b) ? (Color)new Color32(r, g, b, byte.MaxValue) : EmptyCellColor;

        private void DrawResize(LevelDraft draft, float rowWidth)
        {
            resizeWidth = EditorGUILayout.IntField("Width", resizeWidth);
            resizeHeight = EditorGUILayout.IntField("Height", resizeHeight);
            // One rect for the whole grid in the field area, the nine squares placed inside it by row and column,
            // so they line up exactly; a zero-padding style keeps two-letter labels from clipping.
            var gridSide = AnchorGridSide * AnchorButtonSize + (AnchorGridSide - 1) * AnchorButtonGap;
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel("Anchor");
                var grid = GUILayoutUtility.GetRect(gridSide, gridSide, GUILayout.Width(gridSide), GUILayout.Height(gridSide));
                for (var row = 0; row < AnchorGridSide; row++)
                {
                    for (var column = 0; column < AnchorGridSide; column++)
                    {
                        var anchor = (ResizeAnchor)(row * AnchorGridSide + column);
                        var cell = new Rect(
                            grid.x + column * (AnchorButtonSize + AnchorButtonGap),
                            grid.y + row * (AnchorButtonSize + AnchorButtonGap),
                            AnchorButtonSize,
                            AnchorButtonSize);
                        if (GUI.Toggle(cell, anchor == resizeAnchor, anchorMarks[(int)anchor], AnchorButtonStyle))
                        {
                            resizeAnchor = anchor;
                        }
                    }
                }

                GUILayout.FlexibleSpace();
            }

            var width = resizeWidth;
            var height = resizeHeight;
            var chosenAnchor = resizeAnchor;
            using (new EditorGUI.DisabledScope(width == draft.Width && height == draft.Height))
            {
                if (GUILayout.Button("Resize", GUILayout.Width(ButtonWidth(rowWidth, 1, GUI.skin.button))))
                {
                    session.Apply("Resize", d => BoardTools.Resize(d, width, height, chosenAnchor));
                }
            }
        }

        private void DrawReplaceColor(LevelDraft draft, float rowWidth)
        {
            var names = PaletteNames(draft);
            if (names.Length == 0)
            {
                return;
            }

            replaceFrom = Math.Max(0, Math.Min(replaceFrom, names.Length - 1));
            replaceTo = Math.Max(0, Math.Min(replaceTo, names.Length - 1));
            replaceFrom = EditorGUILayout.Popup("Replace", replaceFrom, names);
            replaceTo = EditorGUILayout.Popup("With", replaceTo, names);
            var from = replaceFrom;
            var to = replaceTo;
            using (new EditorGUI.DisabledScope(from == to))
            {
                if (GUILayout.Button("Replace color", GUILayout.Width(ButtonWidth(rowWidth, 1, GUI.skin.button))))
                {
                    session.Apply("Replace color", d => BoardTools.ReplaceColor(d, from, to));
                }
            }
        }

        // The fields of the selected element, whatever tool is active, when the selection holds exactly one element.
        // Each field change is one undo step; Delete removes the whole selection, like the Delete key.
        private void DrawSelectedElementFields(LevelDraft draft, float rowWidth)
        {
            if (!boardSelection.MatchesDraft(draft))
            {
                return;
            }

            var selected = boardSelection.ElementIndices(draft);
            if (selected.Count != 1)
            {
                return;
            }

            var index = selected[0];
            var element = draft.Elements[index];
            var selectedLabel = element.IsSnake
                ? $"Selected: Snake, length {element.Path.Count}, head ({element.Path[0].X}, {element.Path[0].Y})"
                : $"Selected: {element.Type} {element.Width}x{element.Height} at ({element.X}, {element.Y})";
            EditorGUILayout.LabelField(selectedLabel, EditorStyles.boldLabel);
            // A Key has neither a Color nor a hit count (D35); a Snake has a Color and no hit count (D44);
            // a Pipe has its stage list instead of both (D47).
            if (element.IsPipe)
            {
                DrawPipeStages(draft, index, element, rowWidth);
            }
            else if (element.HasColor)
            {
                var color = EditorGUILayout.Popup("Color", element.ColorIndex, PaletteNames(draft));
                if (color != element.ColorIndex)
                {
                    session.Apply("Element color", d => ElementTools.SetColor(d, index, color));
                }
            }

            if (element.HasHitCount && !element.IsPipe)
            {
                // An Ice Block's or the Plank's hit count is its count (D42, D56).
                var hitCountLabel = ElementRules.SharesCellsWithCubes(element.Type) ? "Count" : "Hit count";
                var hitCount = EditorGUILayout.DelayedIntField(hitCountLabel, element.HitCount);
                if (hitCount != element.HitCount)
                {
                    session.Apply("Element hit count", d => ElementTools.SetHitCount(d, index, hitCount));
                }
            }

            if (element.Type == ElementType.Door)
            {
                // A 1x1 Door looks the same with either housing end.
                using (new EditorGUI.DisabledScope(element.Width == 1 && element.Height == 1))
                {
                    if (GUILayout.Button("Flip housing", GUILayout.Width(ButtonWidth(rowWidth, 1, GUI.skin.button))))
                    {
                        session.Apply("Flip housing", d => ElementTools.FlipHousing(d, index));
                    }
                }
            }

            if (element.IsSnake)
            {
                EditorGUILayout.LabelField($"Hit demand {element.Path.Count} (its length, nest included).", EditorStyles.miniLabel);
                if (GUILayout.Button(new GUIContent("Reverse", "Swap head and nest"), GUILayout.Width(ButtonWidth(rowWidth, 1, GUI.skin.button))))
                {
                    session.Apply("Reverse Snake", d => ElementTools.Reverse(d, index));
                }
            }

            if (GUILayout.Button("Delete", GUILayout.Width(ButtonWidth(rowWidth, 1, GUI.skin.button))))
            {
                DeleteBoardSelection();
            }
        }

        // D47: per stage its Colour, its capacity and a row of Up, Down and Remove, then Add and the total.
        // Every change is one undo step.
        private void DrawPipeStages(LevelDraft draft, int index, DraftElement pipe, float rowWidth)
        {
            var names = PaletteNames(draft);
            var stages = pipe.Stages;
            var buttonWidth = ButtonWidth(rowWidth, PipeStageButtons, GUI.skin.button);

            // D62: a square of 3 to 8 Cells, keeping its top-left corner; a size that does not fit is refused.
            var size = EditorGUILayout.DelayedIntField($"Size ({ElementRules.PipeMinSize}-{ElementRules.PipeMaxSize})", pipe.Width);
            if (size != pipe.Width)
            {
                session.Apply("Pipe size", d => ElementTools.SetPipeSize(d, index, size));
            }

            for (var s = 0; s < stages.Count; s++)
            {
                var stage = s;
                var color = EditorGUILayout.Popup($"Stage {s + 1} color", stages[s].ColorIndex, names);
                if (color != stages[s].ColorIndex)
                {
                    session.Apply("Pipe stage color", d => ElementTools.SetPipeStageColor(d, index, stage, color));
                }

                var capacity = EditorGUILayout.DelayedIntField($"Stage {s + 1} capacity", stages[s].Capacity);
                if (capacity != stages[s].Capacity)
                {
                    session.Apply("Pipe stage capacity", d => ElementTools.SetPipeStageCapacity(d, index, stage, capacity));
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(s == 0))
                    {
                        if (GUILayout.Button(new GUIContent("Up", "Move this stage earlier"), GUILayout.Width(buttonWidth)))
                        {
                            session.Apply("Move Pipe stage", d => ElementTools.MovePipeStage(d, index, stage, -1));
                        }
                    }

                    using (new EditorGUI.DisabledScope(s == stages.Count - 1))
                    {
                        if (GUILayout.Button(new GUIContent("Down", "Move this stage later"), GUILayout.Width(buttonWidth)))
                        {
                            session.Apply("Move Pipe stage", d => ElementTools.MovePipeStage(d, index, stage, 1));
                        }
                    }

                    // A Pipe keeps at least one stage.
                    using (new EditorGUI.DisabledScope(stages.Count == 1))
                    {
                        if (GUILayout.Button(new GUIContent("Remove", "Remove this stage"), GUILayout.Width(buttonWidth)))
                        {
                            session.Apply("Remove Pipe stage", d => ElementTools.RemovePipeStage(d, index, stage));
                        }
                    }
                }
            }

            if (GUILayout.Button(new GUIContent("Add stage", "Append a copy of the last stage"), GUILayout.Width(ButtonWidth(rowWidth, 1, GUI.skin.button))))
            {
                session.Apply("Add Pipe stage", d => ElementTools.AddPipeStage(d, index));
            }

            EditorGUILayout.LabelField($"Total {pipe.HitCount} (each stage is hit demand of its own color).", EditorStyles.miniLabel);
        }

        private static Color[] PaletteColors(LevelDraft draft)
        {
            var colors = new Color[draft.Palette.Count];
            for (var i = 0; i < colors.Length; i++)
            {
                colors[i] = PaletteTools.TryParseHex(draft.Palette[i].Hex, out var r, out var g, out var b)
                    ? (Color)new Color32(r, g, b, byte.MaxValue)
                    : EmptyCellColor;
            }

            return colors;
        }

        private static string[] PaletteNames(LevelDraft draft)
        {
            var names = new string[draft.Palette.Count];
            for (var i = 0; i < names.Length; i++)
            {
                names[i] = $"{draft.Palette[i].Symbol}  {draft.Palette[i].Name}";
            }

            return names;
        }

        private static Color TextColorOn(Color background) =>
            background.grayscale > BrightTextLuminance ? Color.black : Color.white;

        private static void DrawOutline(Rect rect, Color color)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, OutlineWidth), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - OutlineWidth, rect.width, OutlineWidth), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, OutlineWidth, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - OutlineWidth, rect.y, OutlineWidth, rect.height), color);
        }

        // Styles need EditorStyles, which exist only inside OnGUI, so they are built on first use.
        private GUIStyle ErrorLabel => errorLabelStyle ?? (errorLabelStyle = ColoredWrappedLabel(RedTextColor));

        private GUIStyle WarningLabel => warningLabelStyle ?? (warningLabelStyle = ColoredWrappedLabel(AmberTextColor));

        private GUIStyle AnchorButtonStyle => anchorButtonStyle ?? (anchorButtonStyle = new GUIStyle(EditorStyles.miniButton)
        {
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
            fixedWidth = 0f,
            fixedHeight = 0f
        });

        private GUIStyle BoldWrappedLabel => boldWrappedLabelStyle ?? (boldWrappedLabelStyle = new GUIStyle(EditorStyles.boldLabel) { wordWrap = true });

        private GUIStyle CenteredLabel => centeredLabelStyle ?? (centeredLabelStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter });

        private static GUIStyle ColoredWrappedLabel(Color color)
        {
            var style = new GUIStyle(EditorStyles.wordWrappedLabel);
            style.normal.textColor = color;
            return style;
        }
    }
}
