namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>What a mouse press on a board Cell starts.</summary>
    public enum CanvasPressAction
    {
        /// <summary>Nothing (a button the canvas ignores).</summary>
        None,

        /// <summary>Any tool on an element outside the selection: selects it, and a drag moves it.</summary>
        SelectElementAndMove,

        /// <summary>Any tool inside the selection: a drag moves it; a release on the press Cell selects what is there.</summary>
        MoveSelection,

        /// <summary>Select tool on a Cube or empty Cell outside the selection: a drag spans a rectangle selection.</summary>
        RectangleSelect,

        /// <summary>Fill on click.</summary>
        Fill,

        /// <summary>A painting stroke (Pencil, Eraser, Rectangle, or any right-button erase).</summary>
        Stroke,

        /// <summary>Element tool on free Cells: a drag spans the new element.</summary>
        CreateElement
    }

    /// <summary>
    /// Decides what a press on the board canvas does, so the split between tools
    /// is tested without GUI. With any tool, a left press inside the selection or
    /// on an element starts a move (a release on the press Cell only selects);
    /// tools differ only on free Cells outside the selection.
    /// </summary>
    public static class CanvasPress
    {
        /// <summary>Left mouse button, as in <c>Event.button</c>.</summary>
        public const int LeftButton = 0;

        /// <summary>Right mouse button, as in <c>Event.button</c>.</summary>
        public const int RightButton = 1;

        /// <summary>
        /// The action for a press with <paramref name="button"/> while
        /// <paramref name="tool"/> is active, on an element Cell or not, inside the
        /// current selection or not. A right press always erases, as before.
        /// </summary>
        public static CanvasPressAction Decide(BoardTool tool, int button, bool isOnElement, bool isInSelection)
        {
            if (button == RightButton)
            {
                return CanvasPressAction.Stroke;
            }

            if (button != LeftButton)
            {
                return CanvasPressAction.None;
            }

            if (isInSelection)
            {
                return CanvasPressAction.MoveSelection;
            }

            if (isOnElement)
            {
                return CanvasPressAction.SelectElementAndMove;
            }

            switch (tool)
            {
                case BoardTool.Select:
                    return CanvasPressAction.RectangleSelect;
                case BoardTool.Fill:
                    return CanvasPressAction.Fill;
                case BoardTool.Element:
                    return CanvasPressAction.CreateElement;
                default:
                    return CanvasPressAction.Stroke;
            }
        }
    }
}
