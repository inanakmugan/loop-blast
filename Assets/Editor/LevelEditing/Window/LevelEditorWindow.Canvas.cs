using System;
using System.Collections.Generic;
using LoopBlast.Core;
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
        private const float DoorHousingDarken = 0.45f;
        private const float ElementBorderWidth = 2f;
        private const float ElementLabelMinCellPixels = 10f;

        // Height of a Pipe chain's strip of later stage colours, in board cells (D47).
        private const float PipeStageStripFraction = 0.2f;

        // Selection outlines: dashes of this length with this gap, so a selection reads apart from element borders.
        private const float DashLength = 4f;
        private const float DashGap = 3f;

        // Elements a move or paste would remove are outlined in red while dragging.
        private static readonly Color RemovalOutlineColor = new Color(0.95f, 0.2f, 0.2f);

        // A Key (no Color) is drawn as a gold square marked "K" (placeholder, Module 12).
        private static readonly Color KeyFillColor = new Color(0.95f, 0.75f, 0.15f);
        private const string KeyLabel = "K";

        // A Wall (no Color, no number) is a dark grey block (placeholder, Module 15).
        private static readonly Color WallFillColor = new Color(0.23f, 0.23f, 0.25f);

        // Ice (D42) is a translucent light blue sheet over the Cubes, a thin border, the count in dark text (Module 19).
        private static readonly Color IceFillColor = new Color(0.75f, 0.9f, 0.96f, 0.45f);
        private static readonly Color IceBorderColor = new Color(0.45f, 0.7f, 0.85f);
        private static readonly Color IceLabelColor = new Color(0.08f, 0.2f, 0.3f);
        private const float IceBorderWidth = 1f;

        // The Plank (D56) is a translucent brown sheet over the Cubes with the same thin border and its count
        // in dark brown (Module 25); the game draws it opaque.
        private static readonly Color PlankFillColor = new Color(0.55f, 0.35f, 0.17f, 0.45f);
        private static readonly Color PlankBorderColor = new Color(0.4f, 0.24f, 0.1f);
        private static readonly Color PlankLabelColor = new Color(0.22f, 0.12f, 0.04f);

        // A Surprise Cube keeps its Color with this mark on top; a Surprise stroke previews in this color.
        private const string SurpriseLabel = "?";
        private static readonly Color SurprisePreviewColor = new Color(0.85f, 0.85f, 0.9f);

        // A Snake (D44): a band of this share of a cell, a darker nest square, a head mark of this share of a cell.
        private const float SnakeBandFraction = 0.7f;
        private const float SnakeNestDarken = 0.45f;
        private const float SnakeHeadMarkFraction = 0.4f;
        private static readonly Color SnakeHeadMarkColor = new Color(0.1f, 0.1f, 0.12f);

        // The path of a Snake being drawn with the Element tool; fed alongside the stroke.
        private readonly SnakePathBuilder snakePath = new SnakePathBuilder();

        private (int X, int Y)? hoverCell;

        // True while the board selection is dragged (any tool); the drag runs from moveStart to moveCurrent. A drag
        // counts once the cursor reaches another Cell; a release on the press Cell is a click and selects what is there.
        private bool isMovingSelection;

        // True while the stroke in progress is a right-button erase, which also removes the elements it touches.
        private bool isRightStroke;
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
                    boardSelection.Clamp(draft);
                    var pressedElement = draft.ElementAt(x, y);
                    switch (CanvasPress.Decide(tool, e.button, pressedElement >= 0, boardSelection.Contains(x, y)))
                    {
                        // With any tool: press and drag moves, press and release only selects (FinishSelectionMove).
                        case CanvasPressAction.SelectElementAndMove:
                            boardSelection.SelectElement(draft, pressedElement);
                            BeginSelectionMove(controlId, x, y);
                            break;

                        case CanvasPressAction.MoveSelection:
                            BeginSelectionMove(controlId, x, y);
                            break;

                        case CanvasPressAction.RectangleSelect:
                            isRightStroke = false;
                            stroke.Begin(BoardTool.Select, Symmetry.Off, draft.Width, draft.Height, (x, y));
                            GUIUtility.hotControl = controlId;
                            break;

                        case CanvasPressAction.Fill:
                            boardSelection.Clear();
                            var color = currentColor;
                            session.Apply("Fill", d => BoardTools.Fill(d, x, y, color));
                            break;

                        case CanvasPressAction.CreateElement:
                        case CanvasPressAction.Stroke:
                            // A right-button erase keeps the selection; a left-button paint or create clears it.
                            if (e.button == LeftButton)
                            {
                                boardSelection.Clear();
                            }

                            isRightStroke = e.button == RightButton;
                            var strokeTool = isRightStroke ? BoardTool.Eraser : tool;
                            stroke.Begin(strokeTool, symmetry, draft.Width, draft.Height, (x, y));
                            if (IsSnakeStroke)
                            {
                                // The press Cell is the nest (D44).
                                snakePath.Begin(draft, (x, y));
                            }
                            GUIUtility.hotControl = controlId;
                            break;

                        default:
                            return;
                    }

                    e.Use();
                    Repaint();
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != controlId || (!stroke.IsActive && !isMovingSelection))
                    {
                        return;
                    }

                    if (isMovingSelection)
                    {
                        moveCurrent = layout.CellCoordinates(e.mousePosition);
                    }
                    else
                    {
                        stroke.Add(layout.CellCoordinates(e.mousePosition));
                        if (IsSnakeStroke)
                        {
                            snakePath.Add(layout.CellCoordinates(e.mousePosition));
                        }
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
                    if (isMovingSelection)
                    {
                        FinishSelectionMove();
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

        // True while the stroke in progress draws a Snake's path rather than a rectangle.
        private bool IsSnakeStroke => stroke.IsActive && stroke.Tool == BoardTool.Element && !isRightStroke && elementType == ElementType.Snake;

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

        private void BeginSelectionMove(int controlId, int x, int y)
        {
            isMovingSelection = true;
            moveStart = (x, y);
            moveCurrent = (x, y);
            GUIUtility.hotControl = controlId;
        }

        // A drag moves the selection as one step; a release on the press cell is a click that selects what is there.
        private void FinishSelectionMove()
        {
            isMovingSelection = false;
            var dx = moveCurrent.X - moveStart.X;
            var dy = moveCurrent.Y - moveStart.Y;
            if (dx != 0 || dy != 0)
            {
                // Escape or an undo during the drag may have emptied the selection; then there is nothing to move.
                if (HasBoardSelection())
                {
                    MoveBoardSelection(dx, dy, "Move selection");
                }

                return;
            }

            var draft = session.Current;
            var (x, y) = moveStart;
            if (!draft.IsInside(x, y))
            {
                return;
            }

            var element = draft.ElementAt(x, y);
            if (element >= 0)
            {
                boardSelection.SelectElement(draft, element);
            }
            else
            {
                boardSelection.SelectCell(draft, x, y);
            }
        }

        // Move and nudge: one undo step; on success the selection follows its content and the message line counts
        // the elements the target removed.
        private void MoveBoardSelection(int dx, int dy, string label)
        {
            var moving = boardSelection;
            var removed = 0;
            if (session.Apply(label, d => removed = SelectionTools.Move(d, moving, dx, dy)).IsSuccess)
            {
                boardSelection.Offset(dx, dy);
                ReportRemoved(removed);
            }

            Repaint();
        }

        private void ReportRemoved(int removed)
        {
            if (removed > 0)
            {
                session.SetMessage(removed == 1 ? "1 element removed" : $"{removed} elements removed", false);
            }
        }

        // True when there is a selection that matches the current draft. Shortcuts can run before the next OnGUI
        // has clamped the selection after an undo, so it is clamped here too.
        private bool HasBoardSelection()
        {
            boardSelection.Clamp(session.Current);
            return !boardSelection.IsEmpty;
        }

        private void DeleteBoardSelection(string label = "Delete selection")
        {
            if (!HasBoardSelection())
            {
                return;
            }

            var deleted = boardSelection;
            if (session.Apply(label, d => SelectionTools.Delete(d, deleted)).IsSuccess)
            {
                boardSelection.Clear();
            }

            Repaint();
        }

        private void CopyBoardSelection()
        {
            if (!HasBoardSelection())
            {
                return;
            }

            clipboard = SelectionTools.Copy(session.Current, boardSelection);
            session.SetMessage($"Copied {clipboard.Width}x{clipboard.Height}.", false);
            Repaint();
        }

        // Copy, then Delete as its own single undo step.
        private void CutBoardSelection()
        {
            if (!HasBoardSelection())
            {
                return;
            }

            clipboard = SelectionTools.Copy(session.Current, boardSelection);
            DeleteBoardSelection("Cut");
        }

        // At the cursor cell; with the cursor off the board at the selection's top-left; with no selection either,
        // where the clipboard was copied from. The pasted content becomes the selection.
        private void PasteClipboard()
        {
            if (clipboard == null)
            {
                return;
            }

            var target = (X: clipboard.OriginX, Y: clipboard.OriginY);
            if (hoverCell.HasValue)
            {
                target = hoverCell.Value;
            }
            else if (HasBoardSelection())
            {
                var bounds = boardSelection.Bounds.Value;
                target = (bounds.X, bounds.Y);
            }

            var pasted = clipboard;
            var removed = 0;
            if (session.Apply("Paste", d => removed = SelectionTools.Paste(d, pasted, target.X, target.Y)).IsSuccess)
            {
                boardSelection.SelectPasted(session.Current, pasted, target.X, target.Y);
                ReportRemoved(removed);
            }

            Repaint();
        }

        private void NudgeBoardSelection(int dx, int dy)
        {
            if (HasBoardSelection())
            {
                MoveBoardSelection(dx, dy, "Nudge");
            }
        }

        private void ClearBoardSelection()
        {
            boardSelection.Clear();
            Repaint();
        }

        private void ApplyStroke()
        {
            var color = currentColor;
            if (stroke.Tool == BoardTool.Select)
            {
                boardSelection.SelectRectangle(session.Current, stroke.Start.X, stroke.Start.Y, stroke.Current.X, stroke.Current.Y);
                Repaint();
                return;
            }

            if (stroke.Tool == BoardTool.Element && elementType == ElementType.Snake)
            {
                // Drawn from the nest (press Cell) to the head (release Cell); a click alone makes nothing (D44).
                var path = snakePath.PathHeadFirst();
                var createdSnake = -1;
                if (path.Count >= 2 &&
                    session.Apply("Create Snake", d => createdSnake = ElementTools.CreateSnake(d, color, path)).IsSuccess)
                {
                    boardSelection.SelectElement(session.Current, createdSnake);
                }

                return;
            }

            if (stroke.Tool == BoardTool.Element)
            {
                var start = stroke.Start;
                var end = stroke.Current;
                var type = elementType;
                var hitCount = newElementHitCount;
                var created = -1;
                // A Key is 1x1: a click or a drag makes one Key at the press Cell (D35).
                var isKey = type == ElementType.Key;
                // A Door is a line along the drag's longer axis with its housing at the press Cell (D37).
                var isDoor = type == ElementType.Door;
                // A Pipe is a square from the press Cell, its side the drag's longer side, 3 to 8 (D62).
                var isPipe = type == ElementType.Pipe;
                // A Wall is any rectangle without a Color, a click is 1x1 (D39).
                var isWall = type == ElementType.Wall;
                // Ice is any rectangle without a Color over the Cubes, which stay, a click is 1x1 (D46).
                var isIce = type == ElementType.Ice;
                var iceCount = newIceCount;
                // A Plank is the same over the Cubes, at most one per level (D56).
                var isPlank = type == ElementType.Plank;
                var plankCount = newPlankCount;
                var label = isKey ? "Create Key" : isDoor ? "Create Door" : isPipe ? "Create Pipe" : isWall ? "Create Wall"
                    : isIce ? "Create Ice" : isPlank ? "Create Plank" : "Create element";
                if (session.Apply(label, d => created = isKey
                        ? ElementTools.CreateKey(d, start.X, start.Y)
                        : isDoor
                            ? ElementTools.CreateDoor(d, color, start.X, start.Y, end.X, end.Y)
                            : isPipe
                                ? ElementTools.CreatePipe(d, color, start.X, start.Y, end.X, end.Y)
                                : isWall
                                    ? ElementTools.CreateWall(d, start.X, start.Y, end.X, end.Y)
                                    : isIce
                                        ? ElementTools.CreateIce(d, start.X, start.Y, end.X, end.Y, iceCount)
                                        : isPlank
                                            ? ElementTools.CreatePlank(d, start.X, start.Y, end.X, end.Y, plankCount)
                                            : ElementTools.Create(d, type, color, start.X, start.Y, end.X, end.Y, hitCount)).IsSuccess)
                {
                    boardSelection.SelectElement(session.Current, created);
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
            if (isRightStroke)
            {
                // Cubes and the touched elements go in one step; a removed element leaves the selection, the rest stays.
                var removed = 0;
                if (session.Apply("Erase", d => removed = BoardTools.EraseWithElements(d, cells)).IsSuccess)
                {
                    boardSelection.DropMissingElements(session.Current);
                    ReportRemoved(removed);
                }
            }
            else if (stroke.Tool == BoardTool.Surprise)
            {
                session.Apply("Surprise", d => BoardTools.ToggleSurprise(d, cells));
            }
            else if (stroke.IsErase)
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
            if (element.IsSnake)
            {
                var snakeColor = element.ColorIndex >= 0 && element.ColorIndex < colors.Length ? colors[element.ColorIndex] : EmptyCellColor;
                DrawSnakePath(layout, element.Path, snakeColor);
                if (isSelected)
                {
                    DrawCellOutlines(layout, element.Path, 0, 0, SelectionColor);
                }

                return;
            }

            var rect = ElementRect(layout, element.X, element.Y, element.Width, element.Height);
            if (element.Type == ElementType.Ice)
            {
                DrawOverlay(layout, rect, element, isSelected, IceFillColor, IceBorderColor, IceLabelColor);
                return;
            }

            if (element.Type == ElementType.Plank)
            {
                DrawOverlay(layout, rect, element, isSelected, PlankFillColor, PlankBorderColor, PlankLabelColor);
                return;
            }

            var fill = element.Type == ElementType.Wall ? WallFillColor
                : !element.HasColor ? KeyFillColor
                : element.ColorIndex >= 0 && element.ColorIndex < colors.Length ? colors[element.ColorIndex] : EmptyCellColor;
            EditorGUI.DrawRect(rect, fill);
            var border = new Color(fill.r * ElementBorderDarken, fill.g * ElementBorderDarken, fill.b * ElementBorderDarken);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, ElementBorderWidth), border);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - ElementBorderWidth, rect.width, ElementBorderWidth), border);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, ElementBorderWidth, rect.height), border);
            EditorGUI.DrawRect(new Rect(rect.xMax - ElementBorderWidth, rect.y, ElementBorderWidth, rect.height), border);
            if (element.IsPipe && element.Stages.Count > 1)
            {
                DrawPipeStageStrip(layout, rect, element, colors);
            }

            // A Door's count sits on a darker housing square on its housing-end Cell (D37).
            var labelRect = rect;
            var labelBackground = fill;
            if (element.Type == ElementType.Door)
            {
                var isAtStart = element.HousingAtStart;
                var housingX = isAtStart ? element.X : element.X + element.Width - 1;
                var housingY = isAtStart ? element.Y : element.Y + element.Height - 1;
                labelRect = layout.RectOf(housingX, housingY);
                labelBackground = new Color(fill.r * DoorHousingDarken, fill.g * DoorHousingDarken, fill.b * DoorHousingDarken);
                EditorGUI.DrawRect(labelRect, labelBackground);
            }

            // A Wall carries no number.
            if (layout.CellSize >= ElementLabelMinCellPixels && element.Type != ElementType.Wall)
            {
                EnsureElementLabelStyle();
                elementLabelStyle.normal.textColor = TextColorOn(labelBackground);
                var label = element.HasColor ? element.HitCount.ToString(System.Globalization.CultureInfo.InvariantCulture) : KeyLabel;
                GUI.Label(labelRect, label, elementLabelStyle);
            }

            if (isSelected)
            {
                DrawOutline(rect, SelectionColor);
            }
        }

        // A Pipe chain (D47): the stages after the first as equal segments of a thin strip along the bottom
        // edge, in order from the left, inside the border.
        private static void DrawPipeStageStrip(BoardCanvasLayout layout, Rect rect, DraftElement pipe, Color[] colors)
        {
            var later = pipe.Stages.Count - 1;
            var height = Math.Max(1f, layout.CellSize * PipeStageStripFraction);
            var inner = new Rect(
                rect.x + ElementBorderWidth, rect.yMax - ElementBorderWidth - height, rect.width - 2f * ElementBorderWidth, height);
            var segment = inner.width / later;
            for (var s = 1; s <= later; s++)
            {
                var index = pipe.Stages[s].ColorIndex;
                var color = index >= 0 && index < colors.Length ? colors[index] : EmptyCellColor;
                EditorGUI.DrawRect(new Rect(inner.x + (s - 1) * segment, inner.y, segment, inner.height), color);
            }
        }

        // Ice (D42) as a translucent light blue sheet and the Plank (D56) as a translucent brown one over the
        // Cubes, so the picture stays visible, with a thin border and the count centred.
        private void DrawOverlay(BoardCanvasLayout layout, Rect rect, DraftElement element, bool isSelected, Color fill, Color border, Color label)
        {
            EditorGUI.DrawRect(rect, fill);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, IceBorderWidth), border);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - IceBorderWidth, rect.width, IceBorderWidth), border);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, IceBorderWidth, rect.height), border);
            EditorGUI.DrawRect(new Rect(rect.xMax - IceBorderWidth, rect.y, IceBorderWidth, rect.height), border);
            if (layout.CellSize >= ElementLabelMinCellPixels)
            {
                EnsureElementLabelStyle();
                elementLabelStyle.normal.textColor = label;
                GUI.Label(rect, element.HitCount.ToString(System.Globalization.CultureInfo.InvariantCulture), elementLabelStyle);
            }

            if (isSelected)
            {
                DrawOutline(rect, SelectionColor);
            }
        }

        // A Snake (D44) as a connected band: an inset square per Cell and a bar between consecutive Cells, a darker
        // square on the nest (last Cell) and a small mark on the head (first Cell). No number.
        private static void DrawSnakePath(BoardCanvasLayout layout, IReadOnlyList<(int X, int Y)> path, Color color)
        {
            if (path.Count == 0)
            {
                return;
            }

            var inset = layout.CellSize * (1f - SnakeBandFraction) * 0.5f;
            for (var i = 0; i < path.Count; i++)
            {
                var cell = layout.RectOf(path[i].X, path[i].Y);
                EditorGUI.DrawRect(Shrink(cell, inset), color);
                if (i + 1 < path.Count)
                {
                    var next = layout.RectOf(path[i + 1].X, path[i + 1].Y);
                    EditorGUI.DrawRect(Shrink(Rect.MinMaxRect(
                        Math.Min(cell.center.x, next.center.x) - cell.width * 0.5f, Math.Min(cell.center.y, next.center.y) - cell.height * 0.5f,
                        Math.Max(cell.center.x, next.center.x) + cell.width * 0.5f, Math.Max(cell.center.y, next.center.y) + cell.height * 0.5f), inset), color);
                }
            }

            var nest = layout.RectOf(path[path.Count - 1].X, path[path.Count - 1].Y);
            EditorGUI.DrawRect(Shrink(nest, inset), new Color(color.r * SnakeNestDarken, color.g * SnakeNestDarken, color.b * SnakeNestDarken, color.a));
            var head = layout.RectOf(path[0].X, path[0].Y);
            EditorGUI.DrawRect(Shrink(head, layout.CellSize * (1f - SnakeHeadMarkFraction) * 0.5f), SnakeHeadMarkColor);
        }

        // One outline per Cell, shifted by (dx, dy): how a Snake is outlined when selected, moved or about to be removed.
        private static void DrawCellOutlines(BoardCanvasLayout layout, IReadOnlyList<(int X, int Y)> cells, int dx, int dy, Color color)
        {
            foreach (var cell in cells)
            {
                DrawOutline(layout.RectOf(cell.X + dx, cell.Y + dy), color);
            }
        }

        // An element's outline: its rectangle, or one per Cell for a Snake, whose rectangle is not its shape.
        private static void DrawElementOutline(BoardCanvasLayout layout, DraftElement element, int dx, int dy, Color color)
        {
            if (element.IsSnake)
            {
                DrawCellOutlines(layout, element.Path, dx, dy, color);
            }
            else
            {
                DrawOutline(ElementRect(layout, element.X + dx, element.Y + dy, element.Width, element.Height), color);
            }
        }

        private static Rect Shrink(Rect rect, float by) => new Rect(rect.x + by, rect.y + by, rect.width - 2f * by, rect.height - 2f * by);

        private void EnsureElementLabelStyle()
        {
            if (elementLabelStyle == null)
            {
                elementLabelStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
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
                    if (draft.IsSurprise(x, y) && layout.CellSize >= ElementLabelMinCellPixels)
                    {
                        // The designer keeps seeing the picture; the "?" marks the Surprise Cube (Module 15).
                        EnsureElementLabelStyle();
                        elementLabelStyle.normal.textColor = TextColorOn(color);
                        GUI.Label(layout.RectOf(x, y), SurpriseLabel, elementLabelStyle);
                    }
                }
            }

            var selectionMatches = boardSelection.MatchesDraft(draft);
            for (var i = 0; i < draft.Elements.Count; i++)
            {
                DrawElement(layout, draft.Elements[i], colors, selectionMatches && boardSelection.IsElementSelected(draft, i));
            }

            if (stroke.IsActive && stroke.Tool != BoardTool.Select)
            {
                var previewColor = stroke.Tool == BoardTool.Surprise ? SurprisePreviewColor
                    : stroke.Tool == BoardTool.Element && elementType == ElementType.Wall ? WallFillColor
                    : stroke.Tool == BoardTool.Element && elementType == ElementType.Ice ? IceBorderColor
                    : stroke.Tool == BoardTool.Element && elementType == ElementType.Plank ? PlankBorderColor
                    : stroke.IsErase || currentColor >= colors.Length ? EmptyCellColor : colors[currentColor];
                previewColor.a = PreviewAlpha;
                if (stroke.Tool == BoardTool.Element && !isRightStroke && elementType == ElementType.Snake)
                {
                    // The path the release will create, nest at the press Cell.
                    DrawSnakePath(layout, snakePath.PathHeadFirst(), previewColor);
                }
                else if (stroke.Tool == BoardTool.Element && elementType == ElementType.Door)
                {
                    // The 1-thick line the release will create.
                    var line = ElementTools.DoorLine(stroke.Start.X, stroke.Start.Y, stroke.Current.X, stroke.Current.Y);
                    for (var y = Math.Max(0, line.Y); y < Math.Min(draft.Height, line.Y + line.Height); y++)
                    {
                        for (var x = Math.Max(0, line.X); x < Math.Min(draft.Width, line.X + line.Width); x++)
                        {
                            EditorGUI.DrawRect(layout.RectOf(x, y), previewColor);
                        }
                    }
                }
                else if (stroke.Tool == BoardTool.Element && elementType == ElementType.Pipe)
                {
                    // The square the release will create from the press Cell, clipped to the board.
                    var pipe = ElementTools.PipeRect(stroke.Start.X, stroke.Start.Y, stroke.Current.X, stroke.Current.Y);
                    for (var y = Math.Max(0, pipe.Y); y < Math.Min(draft.Height, pipe.Y + pipe.Height); y++)
                    {
                        for (var x = Math.Max(0, pipe.X); x < Math.Min(draft.Width, pipe.X + pipe.Width); x++)
                        {
                            EditorGUI.DrawRect(layout.RectOf(x, y), previewColor);
                        }
                    }
                }
                else
                {
                    var cells = stroke.IsRectangleShaped ? stroke.RectangleCells(isRectangleFilled || stroke.Tool == BoardTool.Element) : stroke.Cells;
                    foreach (var cell in cells)
                    {
                        EditorGUI.DrawRect(layout.RectOf(cell.X, cell.Y), previewColor);
                    }
                }
            }

            // Grid and border first, so the selection outlines and the move preview stay on top of the grid lines.
            DrawBoardFrame(layout, draft);
            if (stroke.IsActive && isRightStroke)
            {
                // The same set EraseWithElements removes on release.
                foreach (var index in BoardTools.ElementsOnCells(draft, stroke.Cells))
                {
                    DrawElementOutline(layout, draft.Elements[index], 0, 0, RemovalOutlineColor);
                }
            }

            if (stroke.IsActive && stroke.Tool == BoardTool.Select)
            {
                var start = stroke.Start;
                var end = stroke.Current;
                var left = Math.Max(0, Math.Min(start.X, end.X));
                var top = Math.Max(0, Math.Min(start.Y, end.Y));
                var right = Math.Min(draft.Width - 1, Math.Max(start.X, end.X));
                var bottom = Math.Min(draft.Height - 1, Math.Max(start.Y, end.Y));
                if (left <= right && top <= bottom)
                {
                    DrawDashedOutline(ElementRect(layout, left, top, right - left + 1, bottom - top + 1), SelectionColor);
                }
            }

            if (!selectionMatches || boardSelection.IsEmpty)
            {
                return;
            }

            if (isMovingSelection)
            {
                DrawMovePreview(layout, draft, colors, moveCurrent.X - moveStart.X, moveCurrent.Y - moveStart.Y);
            }
            else if (boardSelection.Cells.HasValue)
            {
                var cellsRect = boardSelection.Cells.Value;
                DrawDashedOutline(ElementRect(layout, cellsRect.X, cellsRect.Y, cellsRect.Width, cellsRect.Height), SelectionColor);
            }
        }

        // The selection drawn at its drop position: its Cubes translucent, its elements and Cells outlined, and the
        // elements the drop would remove outlined in red. The board itself is unchanged until release.
        private void DrawMovePreview(BoardCanvasLayout layout, LevelDraft draft, Color[] colors, int dx, int dy)
        {
            foreach (var index in SelectionTools.TouchedElements(draft, boardSelection, dx, dy))
            {
                DrawElementOutline(layout, draft.Elements[index], 0, 0, RemovalOutlineColor);
            }

            if (boardSelection.Cells.HasValue)
            {
                var cellsRect = boardSelection.Cells.Value;
                for (var y = cellsRect.Y; y < cellsRect.Y + cellsRect.Height; y++)
                {
                    for (var x = cellsRect.X; x < cellsRect.X + cellsRect.Width; x++)
                    {
                        if (!draft.IsInside(x + dx, y + dy))
                        {
                            continue;
                        }

                        var value = draft[x, y];
                        var color = value >= 0 && value < colors.Length ? colors[value] : EmptyCellColor;
                        color.a = PreviewAlpha;
                        EditorGUI.DrawRect(layout.RectOf(x + dx, y + dy), color);
                    }
                }

                DrawDashedOutline(ElementRect(layout, cellsRect.X + dx, cellsRect.Y + dy, cellsRect.Width, cellsRect.Height), SelectionColor);
            }

            foreach (var index in boardSelection.ElementIndices(draft))
            {
                DrawElementOutline(layout, draft.Elements[index], dx, dy, SelectionColor);
            }
        }

        // A dashed outline of OutlineWidth along the inside of rect.
        private static void DrawDashedOutline(Rect rect, Color color)
        {
            for (var x = rect.x; x < rect.xMax; x += DashLength + DashGap)
            {
                var length = Math.Min(DashLength, rect.xMax - x);
                EditorGUI.DrawRect(new Rect(x, rect.y, length, OutlineWidth), color);
                EditorGUI.DrawRect(new Rect(x, rect.yMax - OutlineWidth, length, OutlineWidth), color);
            }

            for (var y = rect.y; y < rect.yMax; y += DashLength + DashGap)
            {
                var length = Math.Min(DashLength, rect.yMax - y);
                EditorGUI.DrawRect(new Rect(rect.x, y, OutlineWidth, length), color);
                EditorGUI.DrawRect(new Rect(rect.xMax - OutlineWidth, y, OutlineWidth, length), color);
            }
        }

        // The board border and the grid lines, drawn over the cells and paint previews, under the selection.
        private static void DrawBoardFrame(BoardCanvasLayout layout, LevelDraft draft)
        {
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
