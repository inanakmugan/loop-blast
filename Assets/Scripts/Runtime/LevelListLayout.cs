using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Row geometry of the development level list, kept apart from the view so
    /// hit testing and the scroll clamp are tested without a scene. A scroll of
    /// s moves every row up by s world units; 0 shows the first row at the top.
    /// </summary>
    public static class LevelListLayout
    {
        // Float slack for rows that end exactly on the band's edge.
        private const float Tolerance = 0.001f;

        /// <summary>Distance between row centres.</summary>
        public const float RowPitch = Layout.PickerRowHeight + Layout.PickerRowGap;

        /// <summary>Height of the band the rows are shown in.</summary>
        public const float ViewportHeight = Layout.PickerListTopY - Layout.PickerListBottomY;

        /// <summary>Vertical centre of row <paramref name="index"/> at <paramref name="scroll"/>.</summary>
        public static float RowCenterY(int index, float scroll) =>
            Layout.PickerListTopY - Layout.PickerRowHeight / 2f - index * RowPitch + scroll;

        /// <summary>
        /// True when row <paramref name="index"/> lies wholly inside the band at
        /// <paramref name="scroll"/>; a row partly outside is hidden so it never
        /// draws over the title.
        /// </summary>
        public static bool IsRowVisible(int index, float scroll)
        {
            var center = RowCenterY(index, scroll);
            var half = Layout.PickerRowHeight / 2f;
            return center + half <= Layout.PickerListTopY + Tolerance && center - half >= Layout.PickerListBottomY - Tolerance;
        }

        /// <summary>
        /// The visible row of <paramref name="rowCount"/> that contains
        /// <paramref name="worldPoint"/> at <paramref name="scroll"/>, or -1 for
        /// the gaps between rows, the sides and anything outside the band.
        /// </summary>
        public static int RowAt(Vector2 worldPoint, float scroll, int rowCount)
        {
            if (Mathf.Abs(worldPoint.x) > Layout.PickerRowWidth / 2f
                || worldPoint.y > Layout.PickerListTopY
                || worldPoint.y < Layout.PickerListBottomY)
            {
                return -1;
            }

            var fromTop = Layout.PickerListTopY + scroll - worldPoint.y;
            if (fromTop < 0f)
            {
                return -1;
            }

            var index = (int)(fromTop / RowPitch);
            if (index >= rowCount || fromTop - index * RowPitch > Layout.PickerRowHeight || !IsRowVisible(index, scroll))
            {
                return -1;
            }

            return index;
        }

        /// <summary>
        /// <paramref name="scroll"/> limited to the range that keeps the list in
        /// view: 0 at the top, and no further than showing the last row at the
        /// bottom; always 0 when every row fits.
        /// </summary>
        public static float ClampScroll(float scroll, int rowCount)
        {
            var contentHeight = rowCount * RowPitch - Layout.PickerRowGap;
            var max = Mathf.Max(0f, contentHeight - ViewportHeight);
            return Mathf.Clamp(scroll, 0f, max);
        }
    }
}
