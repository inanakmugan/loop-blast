using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    // Board canvas: drawing, the stroke preview and mouse input. One mouse stroke is one undo step:
    // cells are collected while dragging and applied once on release (Fill applies on click).
    public sealed partial class LevelEditorWindow
    {
        private const float GridLineWidth = 1f;
        private const float MinGridCellPixels = 4f;
        private const float PreviewAlpha = 0.6f;
        private const float CoordinateLabelHeight = 18f;
        private const int LeftButton = 0;
        private const int RightButton = 1;

        // Element drawing: border darkened to this share of the element color; the hit count only on cells this big.
        private const float ElementBorderDarken = 0.6f;
        private const float ElementBorderWidth = 2f;
        private const float ElementLabelMinCellPixels = 10f;

        private (int X, int Y)? hoverCell;

        // Element being dragged with the Element tool, or -1; the drag runs from moveStart to moveCurrent.
        private int movingElement = -1;
        private (int X, int Y) moveStart;
        private (int X, int Y) moveCurrent;
        private GUIStyle elementLabelStyle;

        private void DrawCanvasPanel(float width, float height)
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(width), GUILayout.Height(height)))
            {
                var panel = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Width(width), GUILayout.ExpandHeight(true));
                var draft = session.Current;
                var layout = new BoardCanvasLayout(panel, draft.Width, draft.Height);
                HandleCanvasInput(layout, draft);
                if (Event.current.type == EventType.Repaint)
                {
                    DrawBoard(panel, layout, draft);
                }

                var coordinate = hoverCell.HasValue ? $"x {hoverCell.Value.X}, y {hoverCell.Value.Y}" : "-";
                EditorGUILayout.LabelField($"Board {draft.Width}x{draft.Height}    Cursor: {coordinate}", GUILayout.Height(CoordinateLabelHeight), GUILayout.MaxWidth(width));
            }
        }

        private void HandleCanvasInput(BoardCanvasLayout layout, LevelDraft draft)
        {
            var controlId = GUIUtility.GetControlID(FocusType.Passive);
            var e = Event.current;
            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if ((e.button != LeftButton && e.button != RightButton) || !layout.TryCellAt(e.mousePosition, out var x, out var y))
                    {
                        return;
                    }

                    // Clicking the board commits a pending text field and lets the letter shortcuts work.
                    GUIUtility.keyboardControl = 0;
                    var pressedElement = draft.ElementAt(x, y);
                    if (e.button == LeftButton && tool == BoardTool.Element && pressedElement >= 0)
                    {
                        // Press on an element selects it; dragging moves it, applied on release.
                        selectedElement = pressedElement;
                        movingElement = pressedElement;
                        moveStart = (x, y);
                        moveCurrent = (x, y);
                        GUIUtility.hotControl = controlId;
                    }
                    else if (e.button == LeftButton && tool == BoardTool.Fill)
                    {
                        var color = currentColor;
                        session.Apply("Fill", d => BoardTools.Fill(d, x, y, color));
                    }
                    else
                    {
                        var strokeTool = e.button == RightButton ? BoardTool.Eraser : tool;
                        stroke.Begin(strokeTool, symmetry, draft.Width, draft.Height, (x, y));
                        GUIUtility.hotControl = controlId;
                    }

                    e.Use();
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != controlId || (!stroke.IsActive && movingElement < 0))
                    {
                        return;
                    }

                    if (movingElement >= 0)
                    {
                        moveCurrent = layout.CellCoordinates(e.mousePosition);
                    }
                    else
                    {
                        stroke.Add(layout.CellCoordinates(e.mousePosition));
                    }

                    UpdateHover(layout, e.mousePosition);
                    e.Use();
                    Repaint();
                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl != controlId)
                    {
                        return;
                    }

                    GUIUtility.hotControl = 0;
                    if (movingElement >= 0)
                    {
                        ApplyElementMove();
                    }
                    else if (stroke.IsActive)
                    {
                        stroke.End();
                        ApplyStroke();
                    }

                    e.Use();
                    break;

                case EventType.MouseMove:
                    UpdateHover(layout, e.mousePosition);
                    break;

                case EventType.MouseLeaveWindow:
                    if (hoverCell.HasValue)
                    {
                        hoverCell = null;
                        Repaint();
                    }

                    break;
            }
        }

        private void UpdateHover(BoardCanvasLayout layout, Vector2 point)
        {
            (int X, int Y)? cell = null;
            if (layout.TryCellAt(point, out var x, out var y))
            {
                cell = (x, y);
            }

            if (cell != hoverCell)
            {
                hoverCell = cell;
                Repaint();
            }
        }

        private void ApplyElementMove()
        {
            var index = movingElement;
            var dx = moveCurrent.X - moveStart.X;
            var dy = moveCurrent.Y - moveStart.Y;
            movingElement = -1;
            if (dx != 0 || dy != 0)
            {
                session.Apply("Move element", d => ElementTools.Move(d, index, dx, dy));
            }
        }

        private void ApplyStroke()
        {
            var color = currentColor;
            if (stroke.Tool == BoardTool.Element)
            {
                var start = stroke.Start;
                var end = stroke.Current;
                var type = elementType;
                var hitCount = newElementHitCount;
                var created = -1;
                if (session.Apply("Create element", d => created = ElementTools.Create(d, type, color, start.X, start.Y, end.X, end.Y, hitCount)).IsSuccess)
                {
                    selectedElement = created;
                }

                return;
            }

            if (stroke.Tool == BoardTool.Rectangle)
            {
                var start = stroke.Start;
                var end = stroke.Current;
                var filled = isRectangleFilled;
                session.Apply("Rectangle", d => BoardTools.Rectangle(d, start.X, start.Y, end.X, end.Y, color, filled));
                return;
            }

            var cells = new List<(int X, int Y)>(stroke.Cells);
            if (stroke.IsErase)
            {
                session.Apply("Erase", d =>
                {
                    foreach (var cell in cells)
                    {
                        BoardTools.Erase(d, cell.X, cell.Y);
                    }
                });
            }
            else
            {
                session.Apply("Pencil", d =>
                {
                    foreach (var cell in cells)
                    {
                        BoardTools.Pencil(d, cell.X, cell.Y, color);
                    }
                });
            }
        }

        // One rect in the element's color with a darker border and the hit count centred; selected ones get the outline.
        private void DrawElement(BoardCanvasLayout layout, DraftElement element, Color[] colors, bool isSelected)
        {
            var rect = ElementRect(layout, element.X, element.Y, element.Width, element.Height);
            var fill = element.ColorIndex >= 0 && element.ColorIndex < colors.Length ? colors[element.ColorIndex] : EmptyCellColor;
            EditorGUI.DrawRect(rect, fill);
            var border = new Color(fill.r * ElementBorderDarken, fill.g * ElementBorderDarken, fill.b * ElementBorderDarken);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, ElementBorderWidth), border);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - ElementBorderWidth, rect.width, ElementBorderWidth), border);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, ElementBorderWidth, rect.height), border);
            EditorGUI.DrawRect(new Rect(rect.xMax - ElementBorderWidth, rect.y, ElementBorderWidth, rect.height), border);
            if (layout.CellSize >= ElementLabelMinCellPixels)
            {
                if (elementLabelStyle == null)
                {
                    elementLabelStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
                }

                elementLabelStyle.normal.textColor = TextColorOn(fill);
                GUI.Label(rect, element.HitCount.ToString(System.Globalization.CultureInfo.InvariantCulture), elementLabelStyle);
            }

            if (isSelected)
            {
                DrawOutline(rect, SelectionColor);
            }
        }

        // The canvas rect covering the cell rectangle (x, y, width, height).
        private static Rect ElementRect(BoardCanvasLayout layout, int x, int y, int width, int height)
        {
            var first = layout.RectOf(x, y);
            var last = layout.RectOf(x + width - 1, y + height - 1);
            return Rect.MinMaxRect(first.xMin, first.yMin, last.xMax, last.yMax);
        }

        private void DrawBoard(Rect panel, BoardCanvasLayout layout, LevelDraft draft)
        {
            EditorGUI.DrawRect(panel, CanvasBackgroundColor);
            if (layout.CellSize <= 0f)
            {
                return;
            }

            var colors = PaletteColors(draft);
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    var value = draft[x, y];
                    var color = value >= 0 && value < colors.Length ? colors[value] : EmptyCellColor;
                    EditorGUI.DrawRect(layout.RectOf(x, y), color);
                }
            }

            for (var i = 0; i < draft.Elements.Count; i++)
            {
                DrawElement(layout, draft.Elements[i], colors, i == selectedElement && tool == BoardTool.Element);
            }

            if (stroke.IsActive)
            {
                var previewColor = stroke.IsErase || currentColor >= colors.Length ? EmptyCellColor : colors[currentColor];
                previewColor.a = PreviewAlpha;
                var cells = stroke.IsRectangleShaped ? stroke.RectangleCells(isRectangleFilled || stroke.Tool == BoardTool.Element) : stroke.Cells;
                foreach (var cell in cells)
                {
                    EditorGUI.DrawRect(layout.RectOf(cell.X, cell.Y), previewColor);
                }
            }

            if (movingElement >= 0 && movingElement < draft.Elements.Count)
            {
                var element = draft.Elements[movingElement];
                var target = ElementRect(layout, element.X + moveCurrent.X - moveStart.X, element.Y + moveCurrent.Y - moveStart.Y, element.Width, element.Height);
                DrawOutline(target, SelectionColor);
            }

            var board = layout.BoardRect;

            // Just outside the board rect, so it never covers a cell.
            var border = new Rect(board.x - BoardBorderWidth, board.y - BoardBorderWidth, board.width + 2f * BoardBorderWidth, board.height + 2f * BoardBorderWidth);
            EditorGUI.DrawRect(new Rect(border.x, border.y, border.width, BoardBorderWidth), BoardBorderColor);
            EditorGUI.DrawRect(new Rect(border.x, border.yMax - BoardBorderWidth, border.width, BoardBorderWidth), BoardBorderColor);
            EditorGUI.DrawRect(new Rect(border.x, border.y, BoardBorderWidth, border.height), BoardBorderColor);
            EditorGUI.DrawRect(new Rect(border.xMax - BoardBorderWidth, border.y, BoardBorderWidth, border.height), BoardBorderColor);

            if (layout.CellSize < MinGridCellPixels)
            {
                return;
            }

            for (var x = 0; x <= draft.Width; x++)
            {
                EditorGUI.DrawRect(new Rect(board.x + x * layout.CellSize, board.y, GridLineWidth, board.height), GridLineColor);
            }

            for (var y = 0; y <= draft.Height; y++)
            {
                EditorGUI.DrawRect(new Rect(board.x, board.y + y * layout.CellSize, board.width, GridLineWidth), GridLineColor);
            }
        }
    }
}
