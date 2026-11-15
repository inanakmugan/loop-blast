using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    // Centre column: the board canvas on top, a draggable splitter, and below it the bottom area
    // (message line, import and generate, live panel), like Unity's Console under the Scene view.
    public sealed partial class LevelEditorWindow
    {
        private float splitterDragStartY;
        private float splitterDragStartHeight;

        private void DrawCentreColumn(float width, float height)
        {
            var (canvasHeight, bottomHeight) = CentreSplit.Heights(height, canvasSplit, SplitterHeight, CanvasMinHeight, BottomAreaMinHeight);
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(width), GUILayout.Height(height)))
            {
                DrawCanvasPanel(width, canvasHeight);
                DrawSplitter(width, height, canvasHeight);
                DrawBottomArea(width, bottomHeight);
            }
        }

        // Dragging moves the canvas/bottom boundary by the mouse's vertical travel since the press; the result
        // is stored as a fraction, clamped so both parts keep their minimum height.
        private void DrawSplitter(float width, float columnHeight, float canvasHeight)
        {
            var rect = GUILayoutUtility.GetRect(width, SplitterHeight, GUILayout.Width(width), GUILayout.Height(SplitterHeight));
            var controlId = GUIUtility.GetControlID(FocusType.Passive);
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeVertical);
            if (GUIUtility.hotControl == controlId)
            {
                // Keep the resize cursor while dragging, even where the mouse has left the splitter.
                EditorGUIUtility.AddCursorRect(new Rect(0f, 0f, position.width, position.height), MouseCursor.ResizeVertical, controlId);
            }

            var e = Event.current;
            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (e.button == LeftButton && rect.Contains(e.mousePosition))
                    {
                        GUIUtility.hotControl = controlId;
                        splitterDragStartY = e.mousePosition.y;
                        splitterDragStartHeight = canvasHeight;
                        e.Use();
                    }

                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == controlId)
                    {
                        var dragged = splitterDragStartHeight + e.mousePosition.y - splitterDragStartY;
                        canvasSplit = CentreSplit.FractionFor(dragged, columnHeight, SplitterHeight, CanvasMinHeight, BottomAreaMinHeight);
                        e.Use();
                        Repaint();
                    }

                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl == controlId)
                    {
                        GUIUtility.hotControl = 0;
                        e.Use();
                    }

                    break;

                case EventType.Repaint:
                    // The whole strip is the drag handle; only a separator line through its middle is drawn.
                    EditorGUI.DrawRect(new Rect(rect.x, rect.center.y - SeparatorWidth / 2f, rect.width, SeparatorWidth), SeparatorColor);
                    break;
            }
        }

        private void DrawBottomArea(float width, float height)
        {
            var inner = InnerWidth(width);
            using (var scroll = VerticalScroll(bottomScroll, GUILayout.Width(width), GUILayout.Height(height)))
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(inner)))
            {
                bottomScroll = scroll.scrollPosition;
                DrawMessageLine();
                DrawImportPanel(inner);
                DrawImageToLevelPanel(inner);
                DrawLivePanel(inner);
            }
        }
    }
}
