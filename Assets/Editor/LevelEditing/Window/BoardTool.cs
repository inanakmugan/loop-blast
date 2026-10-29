namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>The painting tool the left mouse button uses on the board canvas.</summary>
    public enum BoardTool
    {
        /// <summary>Paints the current color in every cell the drag enters.</summary>
        Pencil,

        /// <summary>Empties every cell the drag enters.</summary>
        Eraser,

        /// <summary>Flood-fills the clicked region with the current color.</summary>
        Fill,

        /// <summary>Paints a rectangle from the press to the release cell.</summary>
        Rectangle,

        /// <summary>Creates Board Elements: click or drag on free cells. On an element a click selects it and a drag moves it, as with any tool.</summary>
        Element,

        /// <summary>Selects Cells and elements (click or rectangle drag) and moves the selection by dragging it.</summary>
        Select,

        /// <summary>
        /// Toggles the Surprise flag on Cubes (Module 15): the first Cube a click
        /// or drag enters decides set or clear; empty Cells are skipped.
        /// </summary>
        Surprise
    }

    /// <summary>
    /// Mirror lines applied to Pencil and Eraser strokes. Unlike
    /// <see cref="SymmetryAxis"/> it has an Off value, because the window always
    /// has a symmetry setting.
    /// </summary>
    public enum Symmetry
    {
        /// <summary>No mirroring.</summary>
        Off,

        /// <summary>Mirror left-right across the vertical centre line.</summary>
        Vertical,

        /// <summary>Mirror top-bottom across the horizontal centre line.</summary>
        Horizontal,

        /// <summary>Both lines: up to four cells per cell entered.</summary>
        Both
    }
}
