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

        private (int X, int Y)? hoverCell;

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
                    if (e.button == LeftButton && tool == BoardTool.Fill)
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
                    if (GUIUtility.hotControl != controlId || !stroke.IsActive)
                    {
                        return;
                    }

                    stroke.Add(layout.CellCoordinates(e.mousePosition));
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
                    if (stroke.IsActive)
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

        private void ApplyStroke()
        {
            var color = currentColor;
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

            if (stroke.IsActive)
            {
                var previewColor = stroke.IsErase || currentColor >= colors.Length ? EmptyCellColor : colors[currentColor];
                previewColor.a = PreviewAlpha;
                var cells = stroke.Tool == BoardTool.Rectangle ? stroke.RectangleCells(isRectangleFilled) : stroke.Cells;
                foreach (var cell in cells)
                {
                    EditorGUI.DrawRect(layout.RectOf(cell.X, cell.Y), previewColor);
                }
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
