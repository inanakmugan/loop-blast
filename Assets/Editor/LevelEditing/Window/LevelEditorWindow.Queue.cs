using System;
using System.Collections.Generic;
using LoopBlast.Core;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    // Right panel: the queue grid (front row at the top), the selected Shooter's fields and the queue actions.
    // The grid is drawn into one rect laid out by QueueGridLayout, so clicks, drags and the drop indicator use the
    // same geometry as the drawing. Click "+" to add, double-click to edit, drag to move, right-click for more.
    public sealed partial class LevelEditorWindow
    {
        private const float QueueCellSize = 38f;
        private const float QueueCellSpacing = 4f;
        private const float QueueHeaderHeight = 18f;
        private const float HiddenMarkSize = 14f;
        private const float LinkLineWidth = 3f;
        private const float QueueColumnsMinHeight = 120f;

        // Room kept below the grid for the title, the selected Shooter's fields and the three button rows.
        private const float QueueControlsReserve = 180f;

        // Extra height for the grid's scroll area beyond its content, so a queue that fits shows no scrollbar.
        private const float QueueColumnsSlack = 6f;

        // Mouse travel before a press on a Shooter becomes a drag, so a plain click never moves anything.
        private const float QueueDragThreshold = 4f;
        private const float QueueDropIndicatorThickness = 3f;
        private const float DraggedShooterAlpha = 0.35f;
        private const float DisabledAddColumnAlpha = 0.4f;
        private const int DoubleClick = 2;
        private const string HiddenMark = "?";
        private const string LockedMark = "L";
        private const string PlaceholderMark = "+";

        // Placeholder mark on a Tube cell (Module 18); the number inside is drawn below the Ammo.
        private const string TubeMark = "T";

        // Placeholder look of a Hammer cell (Module 25): wooden brown with the mark centred, no Ammo.
        private const string HammerMark = "H";
        private static readonly Color HammerCellColor = new Color(0.55f, 0.35f, 0.17f);
        private const float TubeMemberButtonWidth = 24f;
        private const float TubeMemberAmmoWidth = 48f;

        [SerializeField] private int lastShooterAmmo = NewShooterAmmo;

        private (int Column, int Row)? queuePress;
        private Vector2 queuePressPoint;
        private bool isQueueDragging;
        private (int Column, int InsertRow)? queueDrop;

        // True after a click in the queue grid, until a click anywhere else in the window; the Delete key acts only then.
        private bool queueHasFocus;

        // The grid gets its own scroll area: as tall as its content, but no taller than the column allows after the
        // fields and buttons, which follow directly below. When the window is too short even for that, the whole
        // panel scrolls instead of clipping.
        private void DrawQueuePanel(float width, float height)
        {
            var draft = session.Current;
            var inner = InnerWidth(width);
            var lengths = ColumnLengths(draft);
            var contentHeight = new QueueGridLayout(Vector2.zero, lengths, QueueCellSize, QueueCellSpacing, QueueHeaderHeight).Height + QueueColumnsSlack;
            var maxColumnsHeight = Math.Max(QueueColumnsMinHeight, height - QueueControlsReserve);
            var columnsHeight = Math.Min(contentHeight, maxColumnsHeight);
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(width), GUILayout.Height(height)))
            using (var panelScroll = VerticalScroll(queuePanelScroll, GUILayout.ExpandHeight(true)))
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(inner)))
            {
                queuePanelScroll = panelScroll.scrollPosition;
                EditorGUILayout.LabelField("Queue (front row at the top)", EditorStyles.boldLabel);
                // Sideways scrolling only when the column is narrower than the grid (a window too narrow to give the
                // queue its full width); the grid's height is kept and the scrollbar's height added below it. Inside the
                // scroll view mouse positions are in grid coordinates, so QueueGridLayout hit testing needs no offset.
                var probe = new QueueGridLayout(Vector2.zero, lengths, QueueCellSize, QueueCellSpacing, QueueHeaderHeight);
                var visibleWidth = inner - (contentHeight > maxColumnsHeight ? VerticalBarWidth : 0f) - GUI.skin.scrollView.padding.horizontal;
                if (probe.WidthWithAddColumn > visibleWidth)
                {
                    columnsHeight += HorizontalBarHeight;
                }

                using (var scroll = new EditorGUILayout.ScrollViewScope(
                           queueScroll, false, false, GUI.skin.horizontalScrollbar, GUI.skin.verticalScrollbar, GUI.skin.scrollView, GUILayout.Height(columnsHeight)))
                {
                    queueScroll = scroll.scrollPosition;
                    var rect = GUILayoutUtility.GetRect(probe.WidthWithAddColumn, probe.Height, GUILayout.Width(probe.WidthWithAddColumn), GUILayout.Height(probe.Height));
                    var layout = new QueueGridLayout(rect.position, lengths, QueueCellSize, QueueCellSpacing, QueueHeaderHeight);
                    HandleQueueInput(layout, draft);
                    if (Event.current.type == EventType.Repaint)
                    {
                        DrawQueueGrid(layout, draft);
                    }
                }

                EditorGUILayout.LabelField("Click + to add, double-click to edit, drag to move, right-click for more. Ctrl-click adds to the selection.",
                    EditorStyles.wordWrappedMiniLabel);
                DrawSelectedShooterFields(draft);
                DrawQueueActions(draft, inner);
            }
        }

        // The queue column's width for a window this wide: the width it needs, taken from the centre column down to
        // CentreMinWidth, but never below QueuePanelMinWidth (the grid then scrolls sideways).
        private static float QueuePanelWidth(float windowWidth)
        {
            var room = windowWidth - PalettePanelWidth - CentreMinWidth;
            return Math.Max(QueuePanelMinWidth, Math.Min(QueuePanelNeededWidth(), room));
        }

        // Room for the maximum column count and the "+" cell side by side, plus what the panel puts around the grid:
        // its padding, its own vertical scrollbar, the grid's vertical scrollbar and the scroll view padding. Read from
        // QueueLayout, the cell constants and the GUI skin, so none of it is a typed width.
        private static float QueuePanelNeededWidth()
        {
            var grid = QueueGridLayout.WidthWithAddColumnFor(QueueLayout.MaxColumnCount, QueueCellSize, QueueCellSpacing);
            return grid + 2f * VerticalBarWidth + 2f * PanelPadding + GUI.skin.scrollView.padding.horizontal;
        }

        private static float VerticalBarWidth => GUI.skin.verticalScrollbar.fixedWidth + GUI.skin.verticalScrollbar.margin.horizontal;

        private static float HorizontalBarHeight => GUI.skin.horizontalScrollbar.fixedHeight + GUI.skin.horizontalScrollbar.margin.vertical;

        private static int[] ColumnLengths(LevelDraft draft)
        {
            var lengths = new int[draft.ColumnCount];
            for (var c = 0; c < lengths.Length; c++)
            {
                lengths[c] = draft.Column(c).Count;
            }

            return lengths;
        }

        private void HandleQueueInput(QueueGridLayout layout, LevelDraft draft)
        {
            var controlId = GUIUtility.GetControlID(FocusType.Passive);
            var e = Event.current;
            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (e.button == LeftButton && layout.AddColumnRect.Contains(e.mousePosition))
                    {
                        // The column "+" adds through the same step as the "Columns +" button; the selection is left as it
                        // is. At the column limit it is disabled and the click does nothing.
                        queueHasFocus = true;
                        GUIUtility.keyboardControl = 0;
                        if (QueueTools.CanAddColumn(draft))
                        {
                            AddQueueColumn(draft);
                        }

                        e.Use();
                        Repaint();
                        return;
                    }

                    if (e.button == RightButton && layout.TryHeaderAt(e.mousePosition, out var headerColumn))
                    {
                        queueHasFocus = true;
                        GUIUtility.keyboardControl = 0;
                        ShowColumnMenu(draft, headerColumn);
                        e.Use();
                        Repaint();
                        return;
                    }

                    if (!layout.TryCellAt(e.mousePosition, out var c, out var r))
                    {
                        return;
                    }

                    queueHasFocus = true;
                    GUIUtility.keyboardControl = 0;
                    var isPlaceholder = r == layout.Length(c);
                    if (e.button == LeftButton && isPlaceholder)
                    {
                        OpenAddPopup(c, layout.CellRect(c, r));
                    }
                    else if (e.button == LeftButton && e.clickCount == DoubleClick)
                    {
                        selection.Select((c, r));
                        OpenEditPopup(draft, c, r, layout.CellRect(c, r));
                    }
                    else if (e.button == LeftButton)
                    {
                        if (e.control || e.command)
                        {
                            selection.Add((c, r));
                        }
                        else
                        {
                            selection.Select((c, r));
                        }

                        queuePress = (c, r);
                        queuePressPoint = e.mousePosition;
                        isQueueDragging = false;
                        queueDrop = null;
                        GUIUtility.hotControl = controlId;
                    }
                    else if (e.button == RightButton && !isPlaceholder)
                    {
                        if (!selection.Contains((c, r)))
                        {
                            selection.Select((c, r));
                        }

                        ShowShooterMenu(draft, c, r);
                    }

                    e.Use();
                    Repaint();
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != controlId || !queuePress.HasValue)
                    {
                        return;
                    }

                    if (!isQueueDragging && Vector2.Distance(e.mousePosition, queuePressPoint) >= QueueDragThreshold)
                    {
                        isQueueDragging = true;
                    }

                    if (isQueueDragging)
                    {
                        // Outside the grid there is no target, so releasing there cancels the drag.
                        queueDrop = layout.TryDropAt(e.mousePosition, out var dropColumn, out var insertRow) ? (dropColumn, insertRow) : ((int, int)?)null;
                    }

                    e.Use();
                    Repaint();
                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl != controlId)
                    {
                        return;
                    }

                    GUIUtility.hotControl = 0;
                    if (isQueueDragging && queuePress.HasValue && queueDrop.HasValue)
                    {
                        DropShooter(queuePress.Value, queueDrop.Value);
                    }

                    EndQueueDrag();
                    e.Use();
                    Repaint();
                    break;

                case EventType.KeyDown:
                    if (GUIUtility.hotControl == controlId && e.keyCode == KeyCode.Escape)
                    {
                        GUIUtility.hotControl = 0;
                        EndQueueDrag();
                        e.Use();
                        Repaint();
                    }

                    break;
            }
        }

        private void EndQueueDrag()
        {
            queuePress = null;
            isQueueDragging = false;
            queueDrop = null;
        }

        // One QueueTools.Move; Move keeps the Shooter's flags and link, so it stays in its group.
        private void DropShooter((int Column, int Row) from, (int Column, int InsertRow) drop)
        {
            if (!QueueGridLayout.MoveTarget(from.Column, from.Row, drop.Column, drop.InsertRow, out var toRow))
            {
                return;
            }

            QueueEdit("Move Shooter", d => QueueTools.Move(d, from.Column, from.Row, drop.Column, toRow), (drop.Column, toRow));
        }

        private void OpenAddPopup(int column, Rect cellRect)
        {
            var draft = session.Current;
            var model = new ShooterPopupModel(draft.Palette.Count, currentColor, lastShooterAmmo);
            PopupWindow.Show(cellRect, new ShooterPopup($"Add to column {column}", PaletteColors(draft), PaletteTooltips(draft), model, (color, ammo) =>
            {
                lastShooterAmmo = ammo;
                if (session.Apply("Add Shooter", d => QueueTools.Insert(d, column, d.Column(column).Count, color, ammo)).IsSuccess)
                {
                    selection.Select((column, session.Current.Column(column).Count - 1));
                }

                Repaint();
            }));
        }

        private void OpenEditPopup(LevelDraft draft, int column, int row, Rect cellRect)
        {
            var shooter = draft.Column(column)[row];
            if (shooter.IsHammer)
            {
                // D56: nothing to edit; the side panel's Hammer toggle turns it back into a Shooter.
                session.SetMessage("A Hammer has no Color or Ammo; clear Hammer in the panel or the right-click menu to make it a Shooter.", false);
                return;
            }

            // A Tube cannot be Locked (D45): its popup edits the shown Shooter without the toggle.
            var model = new ShooterPopupModel(draft.Palette.Count, shooter.ColorIndex, shooter.Ammo, shooter.IsTube ? (bool?)null : shooter.IsLocked);
            PopupWindow.Show(cellRect, new ShooterPopup($"Edit column {column}, row {row}", PaletteColors(draft), PaletteTooltips(draft), model, (color, ammo) =>
            {
                lastShooterAmmo = ammo;
                var hasLockToggle = model.HasLockToggle;
                var isLocked = model.IsLocked;
                ApplyWithNote("Edit Shooter", d =>
                {
                    QueueTools.SetColor(d, column, row, color);
                    QueueTools.SetAmmo(d, column, row, ammo);
                    return hasLockToggle && isLocked != d.Column(column)[row].IsLocked ? QueueTools.SetLocked(d, column, row, isLocked) : null;
                });
                Repaint();
            }));
        }

        // One undo step whose tool returns a note (what a Locked, Hidden or Link
        // change cleared); the note replaces the cleared message line on success.
        private void ApplyWithNote(string label, Func<LevelDraft, string> change)
        {
            string note = null;
            if (session.Apply(label, d => note = change(d)).IsSuccess && note != null)
            {
                session.SetMessage(note, false);
            }
        }

        private void ShowShooterMenu(LevelDraft draft, int column, int row)
        {
            var shooter = draft.Column(column)[row];
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Delete"), false, () => DeleteShooters(selection.Shooters(session.Current)));
            // D45: a Tube is never hidden, Locked or linked. D56: neither is a Hammer, and a Tube cannot be one.
            if (shooter.IsTube || shooter.IsHammer)
            {
                menu.AddDisabledItem(new GUIContent("Hidden"));
                menu.AddDisabledItem(new GUIContent("Locked"));
                menu.AddDisabledItem(new GUIContent("Make Tube"));
            }
            else
            {
                menu.AddItem(new GUIContent("Hidden"), shooter.Hidden, () =>
                    ApplyWithNote("Set Hidden", d => QueueTools.SetHidden(d, column, row, !shooter.Hidden)));
                menu.AddItem(new GUIContent("Locked"), shooter.IsLocked, () =>
                    ApplyWithNote("Set Locked", d => QueueTools.SetLocked(d, column, row, !shooter.IsLocked)));
                menu.AddItem(new GUIContent("Make Tube"), false, () =>
                {
                    ApplyWithNote("Make Tube", d => QueueTools.MakeTube(d, column, row));
                    selection.Select((column, row));
                });
            }

            if (shooter.IsTube)
            {
                menu.AddDisabledItem(new GUIContent("Hammer"));
            }
            else
            {
                menu.AddItem(new GUIContent("Hammer"), shooter.IsHammer, () =>
                    ApplyWithNote("Set Hammer", d => QueueTools.SetHammer(d, column, row, !shooter.IsHammer)));
            }

            if (shooter.LinkId.HasValue)
            {
                menu.AddItem(new GUIContent("Unlink"), false, () => session.Apply("Unlink", d => QueueTools.Unlink(d, column, row)));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Unlink"));
            }

            menu.ShowAsContext();
        }

        // A column header's right-click menu, in the same GenericMenu style as the Shooter menu. Disabled on the last column.
        private void ShowColumnMenu(LevelDraft draft, int column)
        {
            var menu = new GenericMenu();
            var item = new GUIContent("Delete column");
            if (QueueTools.CanDeleteColumn(draft))
            {
                menu.AddItem(item, false, () => DeleteColumn(column));
            }
            else
            {
                menu.AddDisabledItem(item);
            }

            menu.ShowAsContext();
        }

        // One step; the queue selection drops the deleted column's cells and the columns to its right keep theirs.
        private void DeleteColumn(int column)
        {
            if (session.Apply("Delete column", d => QueueTools.DeleteColumn(d, column)).IsSuccess)
            {
                selection.RemoveColumn(column);
            }

            Repaint();
        }

        // Removes the given Shooters as one step, back to front within each column so earlier rows keep their index.
        private void DeleteShooters(IReadOnlyList<(int Column, int Row)> cells)
        {
            if (cells.Count == 0)
            {
                return;
            }

            var ordered = new List<(int Column, int Row)>(cells);
            ordered.Sort((a, b) => a.Column != b.Column ? a.Column.CompareTo(b.Column) : b.Row.CompareTo(a.Row));
            if (session.Apply(ordered.Count == 1 ? "Delete Shooter" : "Delete Shooters", d =>
                {
                    foreach (var cell in ordered)
                    {
                        QueueTools.Remove(d, cell.Column, cell.Row);
                    }
                }).IsSuccess)
            {
                selection.Clear();
            }

            Repaint();
        }

        private static string[] PaletteTooltips(LevelDraft draft)
        {
            var tooltips = new string[draft.Palette.Count];
            for (var i = 0; i < tooltips.Length; i++)
            {
                tooltips[i] = $"{draft.Palette[i].Name} {draft.Palette[i].Hex}";
            }

            return tooltips;
        }

        private void DrawQueueGrid(QueueGridLayout layout, LevelDraft draft)
        {
            var colors = PaletteColors(draft);
            for (var c = 0; c < layout.ColumnCount; c++)
            {
                GUI.Label(layout.HeaderRect(c), $"C{c}", CenteredLabel);
                var column = draft.Column(c);
                for (var r = 0; r <= column.Count; r++)
                {
                    var rect = layout.CellRect(c, r);
                    if (r < column.Count)
                    {
                        var isDragged = isQueueDragging && queuePress.HasValue && queuePress.Value == (c, r);
                        DrawShooterCell(rect, column[r], colors, isDragged ? DraggedShooterAlpha : 1f);
                    }
                    else
                    {
                        EditorGUI.DrawRect(rect, EmptyCellColor);
                        GUI.Label(rect, PlaceholderMark, CenteredLabel);
                    }

                    if (r < column.Count && selection.Contains((c, r)))
                    {
                        DrawOutline(rect, SelectionColor);
                    }
                }
            }

            DrawAddColumnCell(draft, layout);
            DrawLinkLines(draft, layout);
            if (isQueueDragging && queuePress.HasValue && queueDrop.HasValue &&
                QueueGridLayout.MoveTarget(queuePress.Value.Column, queuePress.Value.Row, queueDrop.Value.Column, queueDrop.Value.InsertRow, out _))
            {
                EditorGUI.DrawRect(layout.IndicatorRect(queueDrop.Value.Column, queueDrop.Value.InsertRow, QueueDropIndicatorThickness), SelectionColor);
            }
        }

        // Styled like a column's "+" placeholder; dimmed at the column limit, with a tooltip either way.
        private void DrawAddColumnCell(LevelDraft draft, QueueGridLayout layout)
        {
            var rect = layout.AddColumnRect;
            var canAdd = QueueTools.CanAddColumn(draft);
            var fill = EmptyCellColor;
            var previous = GUI.color;
            if (!canAdd)
            {
                fill.a = DisabledAddColumnAlpha;
                GUI.color = new Color(previous.r, previous.g, previous.b, DisabledAddColumnAlpha);
            }

            EditorGUI.DrawRect(rect, fill);
            var tooltip = canAdd
                ? $"Add a queue column ({draft.ColumnCount + 1} of at most {QueueLayout.MaxColumnCount})"
                : $"The queue already has the maximum of {QueueLayout.MaxColumnCount} columns (QueueLayout.MaxColumnCount)";
            GUI.Label(rect, new GUIContent(PlaceholderMark, tooltip), CenteredLabel);
            GUI.color = previous;
        }

        // The one way a column is added: the "Columns +" button and the column "+" cell both run this Apply.
        private void AddQueueColumn(LevelDraft draft)
        {
            var count = draft.ColumnCount;
            session.Apply("Column count", d => QueueTools.SetColumnCount(d, count + 1));
        }

        private void DrawShooterCell(Rect rect, DraftShooter shooter, Color[] colors, float alpha)
        {
            // D56: a Hammer is a brown cell with its mark and no Ammo; flags a loaded file set are still marked.
            if (shooter.IsHammer && !shooter.IsTube)
            {
                var hammerFill = HammerCellColor;
                hammerFill.a = alpha;
                EditorGUI.DrawRect(rect, hammerFill);
                var before = GUI.contentColor;
                var hammerText = TextColorOn(hammerFill);
                hammerText.a = alpha;
                GUI.contentColor = hammerText;
                GUI.Label(rect, new GUIContent(HammerMark, "Hammer: leaves by itself at the front and lowers the Plank's count when it lands (D56)"), CenteredLabel);
                if (shooter.Hidden)
                {
                    GUI.Label(new Rect(rect.xMax - HiddenMarkSize, rect.y, HiddenMarkSize, HiddenMarkSize), HiddenMark, CenteredLabel);
                }

                if (shooter.IsLocked)
                {
                    GUI.Label(new Rect(rect.x, rect.y, HiddenMarkSize, HiddenMarkSize), LockedMark, CenteredLabel);
                }

                GUI.contentColor = before;
                return;
            }

            var color = shooter.ColorIndex >= 0 && shooter.ColorIndex < colors.Length ? colors[shooter.ColorIndex] : EmptyCellColor;
            color.a = alpha;
            EditorGUI.DrawRect(rect, color);
            var previous = GUI.contentColor;
            var text = TextColorOn(color);
            text.a = alpha;
            GUI.contentColor = text;
            GUI.Label(rect, shooter.Ammo.ToString(), CenteredLabel);
            if (shooter.Hidden)
            {
                GUI.Label(new Rect(rect.xMax - HiddenMarkSize, rect.y, HiddenMarkSize, HiddenMarkSize), HiddenMark, CenteredLabel);
            }

            if (shooter.IsLocked)
            {
                GUI.Label(new Rect(rect.x, rect.y, HiddenMarkSize, HiddenMarkSize), LockedMark, CenteredLabel);
            }

            // A Tube shows its first Shooter with the number still inside below it (D41).
            if (shooter.IsTube)
            {
                GUI.Label(new Rect(rect.x, rect.y, HiddenMarkSize, HiddenMarkSize), TubeMark, CenteredLabel);
                GUI.Label(new Rect(rect.x, rect.yMax - HiddenMarkSize, rect.width, HiddenMarkSize), (shooter.TubeMembers.Count - 1).ToString(), CenteredLabel);
            }

            GUI.contentColor = previous;
        }

        // One polyline per link group through its members in (column, row) order.
        private static void DrawLinkLines(LevelDraft draft, QueueGridLayout layout)
        {
            var groups = new SortedDictionary<int, List<Vector3>>();
            for (var c = 0; c < draft.ColumnCount; c++)
            {
                var column = draft.Column(c);
                for (var r = 0; r < column.Count; r++)
                {
                    if (!column[r].LinkId.HasValue)
                    {
                        continue;
                    }

                    if (!groups.TryGetValue(column[r].LinkId.Value, out var points))
                    {
                        points = new List<Vector3>();
                        groups.Add(column[r].LinkId.Value, points);
                    }

                    points.Add(layout.CellRect(c, r).center);
                }
            }

            var previous = Handles.color;
            Handles.color = LinkLineColor;
            foreach (var points in groups.Values)
            {
                if (points.Count > 1)
                {
                    Handles.DrawAAPolyLine(LinkLineWidth, points.ToArray());
                }
            }

            Handles.color = previous;
        }

        private void DrawSelectedShooterFields(LevelDraft draft)
        {
            if (selection.IsEmpty || !QueueSelection.IsShooter(draft, selection.Primary))
            {
                return;
            }

            var (column, row) = selection.Primary;
            var shooter = draft.Column(column)[row];
            EditorGUILayout.LabelField($"Column {column}, row {row}" + (shooter.LinkId.HasValue ? $", link {shooter.LinkId.Value}" : string.Empty));
            var names = PaletteNames(draft);
            // D56: a Hammer has no Color or Ammo and is never Hidden, Locked, linked or a Tube.
            using (new EditorGUI.DisabledScope(shooter.IsHammer))
            {
                if (names.Length > 0 && !shooter.IsHammer)
                {
                    var color = EditorGUILayout.Popup("Color", shooter.ColorIndex, names);
                    if (color != shooter.ColorIndex)
                    {
                        session.Apply("Set Shooter color", d => QueueTools.SetColor(d, column, row, color));
                    }
                }

                var ammo = EditorGUILayout.DelayedIntField("Ammo", shooter.Ammo);
                if (ammo != shooter.Ammo && !shooter.IsHammer)
                {
                    session.Apply("Set Ammo", d => QueueTools.SetAmmo(d, column, row, ammo));
                }
            }

            using (new EditorGUI.DisabledScope(shooter.IsTube))
            {
                var isHammer = EditorGUILayout.Toggle("Hammer", shooter.IsHammer);
                if (isHammer != shooter.IsHammer)
                {
                    ApplyWithNote("Set Hammer", d => QueueTools.SetHammer(d, column, row, isHammer));
                }
            }

            using (new EditorGUI.DisabledScope(shooter.IsTube || shooter.IsHammer))
            {
                var hidden = EditorGUILayout.Toggle("Hidden", shooter.Hidden);
                if (hidden != shooter.Hidden)
                {
                    ApplyWithNote("Set Hidden", d => QueueTools.SetHidden(d, column, row, hidden));
                }

                var isLocked = EditorGUILayout.Toggle("Locked", shooter.IsLocked);
                if (isLocked != shooter.IsLocked)
                {
                    ApplyWithNote("Set Locked", d => QueueTools.SetLocked(d, column, row, isLocked));
                }
            }

            if (shooter.IsTube)
            {
                DrawTubePanel(shooter, column, row, names);
            }
        }

        // The selected Tube's members in the order they come out, the shown one
        // first: Color and Ammo per member, Up, Down and Remove per row, and Add
        // (a copy of the last). Each change is one undo step; removing down to
        // one member turns the cell back into an ordinary Shooter (D45).
        private void DrawTubePanel(DraftShooter shooter, int column, int row, string[] names)
        {
            var members = shooter.TubeMembers;
            EditorGUILayout.LabelField($"Tube: {members.Count} Shooters, first one shown", EditorStyles.boldLabel);
            for (var i = 0; i < members.Count; i++)
            {
                var index = i;
                var member = members[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(index.ToString(), GUILayout.Width(TubeMemberButtonWidth));
                    if (names.Length > 0)
                    {
                        var color = EditorGUILayout.Popup(member.ColorIndex, names);
                        if (color != member.ColorIndex)
                        {
                            session.Apply("Set Tube Shooter color", d => QueueTools.SetTubeMemberColor(d, column, row, index, color));
                        }
                    }

                    var ammo = EditorGUILayout.DelayedIntField(member.Ammo, GUILayout.Width(TubeMemberAmmoWidth));
                    if (ammo != member.Ammo)
                    {
                        session.Apply("Set Tube Shooter Ammo", d => QueueTools.SetTubeMemberAmmo(d, column, row, index, ammo));
                    }

                    using (new EditorGUI.DisabledScope(index == 0))
                    {
                        if (GUILayout.Button("Up", GUILayout.Width(2f * TubeMemberButtonWidth)))
                        {
                            session.Apply("Move Tube Shooter up", d => QueueTools.MoveTubeMember(d, column, row, index, -1));
                        }
                    }

                    using (new EditorGUI.DisabledScope(index == members.Count - 1))
                    {
                        if (GUILayout.Button("Down", GUILayout.Width(2f * TubeMemberButtonWidth)))
                        {
                            session.Apply("Move Tube Shooter down", d => QueueTools.MoveTubeMember(d, column, row, index, 1));
                        }
                    }

                    if (GUILayout.Button("X", GUILayout.Width(TubeMemberButtonWidth)))
                    {
                        session.Apply("Remove Tube Shooter", d => QueueTools.RemoveTubeMember(d, column, row, index));
                    }
                }
            }

            if (GUILayout.Button("Add (copy of the last)"))
            {
                session.Apply("Add Tube Shooter", d => QueueTools.AddTubeMember(d, column, row));
            }
        }

        private void DrawQueueActions(LevelDraft draft, float rowWidth)
        {
            var hasCell = !selection.IsEmpty;
            var primary = hasCell ? selection.Primary : (Column: 0, Row: 0);
            var isShooter = hasCell && QueueSelection.IsShooter(draft, primary);
            var (c, r) = primary;
            var half = GUILayout.Width(ButtonWidth(rowWidth, 2, GUI.skin.button));
            var full = GUILayout.Width(ButtonWidth(rowWidth, 1, GUI.skin.button));

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Link selected", half))
                {
                    var members = selection.Shooters(draft);
                    if (members.Count < QueueGenerator.LinkPairSize)
                    {
                        session.SetMessage("Select at least two Shooters (Ctrl-click) to link them.", true);
                    }
                    else
                    {
                        ApplyWithNote("Link", d => QueueTools.Link(d, members));
                    }
                }

                using (new EditorGUI.DisabledScope(!isShooter))
                {
                    if (GUILayout.Button("Unlink", half))
                    {
                        session.Apply("Unlink", d => QueueTools.Unlink(d, c, r));
                    }
                }
            }

            var count = draft.ColumnCount;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button($"Columns - ({count})", half))
                {
                    session.Apply("Column count", d => QueueTools.SetColumnCount(d, count - 1));
                }

                if (GUILayout.Button($"Columns + ({count})", half))
                {
                    AddQueueColumn(draft);
                }
            }

            if (GUILayout.Button("Clear queue", full))
            {
                if (session.Apply("Clear queue", QueueTools.Clear).IsSuccess)
                {
                    selection.Clear();
                }
            }
        }

        // A queue edit that keeps the selection on the Shooter it touched.
        private void QueueEdit(string label, Action<LevelDraft> change, (int Column, int Row) selectAfter)
        {
            if (session.Apply(label, change).IsSuccess)
            {
                selection.Select(selectAfter);
                selection.Clamp(session.Current);
            }
        }
    }
}
