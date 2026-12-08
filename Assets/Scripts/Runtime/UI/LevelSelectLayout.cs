using System;

namespace LoopBlast.UI
{
    /// <summary>
    /// Level Select's grid geometry (Module 50), pure: columns centred across the list area, rows from the list area's
    /// top moved up by the scroll, and the Leaderboard's rule that a row is drawn only while all of it lies inside the
    /// list area, so no mask is needed. A row reaches <c>above</c> over its node centres (the node's face and its glow
    /// are inside it) and <c>below</c> under them (the tier plate). Lengths are world units in the dialog.
    /// </summary>
    public static class LevelSelectLayout
    {
        // Float rounding allowed where a row's edge meets the list's edge: far below a visible size.
        private const float FitTolerance = 0.0001f;

        /// <summary>The x of column <paramref name="column"/> of <paramref name="columns"/>, <paramref name="pitch"/> apart, centred on 0.</summary>
        public static float ColumnX(int column, int columns, float pitch) => (column - (columns - 1) / 2f) * pitch;

        /// <summary>
        /// The node centre y of row <paramref name="row"/>: the first row's top (<paramref name="above"/> over its centres) on
        /// <paramref name="listTop"/>, rows <paramref name="pitch"/> apart, moved up by <paramref name="scroll"/>.
        /// </summary>
        public static float RowCenterY(int row, float listTop, float pitch, float above, float scroll) => listTop - above - row * pitch + scroll;

        /// <summary>Whether a row centred at <paramref name="centerY"/> lies wholly between <paramref name="listBottom"/> and <paramref name="listTop"/>.</summary>
        public static bool IsRowShown(float centerY, float listBottom, float listTop, float above, float below) =>
            centerY + above <= listTop + FitTolerance && centerY - below >= listBottom - FitTolerance;

        /// <summary>
        /// The farthest scroll: the last row's bottom on the list's bottom (0 when every row fits). The rows reach
        /// <paramref name="above"/> over the first centre and <paramref name="below"/> under the last.
        /// </summary>
        public static float MaxScroll(int rows, float pitch, float above, float below, float listHeight)
        {
            var content = Math.Max(0, rows - 1) * pitch + above + below;
            return Math.Max(0f, content - listHeight);
        }

        /// <summary>
        /// The whole-row scroll that shows <paramref name="row"/>: rows above it scrolled off so it sits as near the middle
        /// as whole rows allow, clamped to 0..<see cref="MaxScroll"/>.
        /// </summary>
        public static float ScrollFor(int row, int rows, float pitch, float above, float below, float listHeight)
        {
            if (!(pitch > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(pitch), pitch, "The row pitch must be above 0.");
            }

            var shown = WholeRowsShown(pitch, above, below, listHeight);
            var first = Math.Max(0, row - (shown - 1) / 2);
            var max = MaxScroll(rows, pitch, above, below, listHeight);
            var scroll = first * pitch;
            return scroll > max ? max : scroll;
        }

        /// <summary>Whole rows the list area shows at once (at least 1).</summary>
        public static int WholeRowsShown(float pitch, float above, float below, float listHeight)
        {
            var extra = listHeight - above - below;
            return extra < 0f ? 1 : 1 + (int)Math.Floor(extra / pitch + FitTolerance);
        }

        /// <summary>Whether <paramref name="columns"/> nodes <paramref name="nodeWidth"/> wide, <paramref name="pitch"/> apart, fit <paramref name="listWidth"/>.</summary>
        public static bool FitsWidth(int columns, float pitch, float nodeWidth, float listWidth) =>
            Math.Max(0, columns - 1) * pitch + nodeWidth <= listWidth + FitTolerance;
    }
}
