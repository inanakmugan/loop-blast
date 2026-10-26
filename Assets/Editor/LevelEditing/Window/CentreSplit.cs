using System;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Splits the centre column between the board canvas (top) and the bottom
    /// area, separated by a splitter, with a minimum height for each part. The
    /// split is kept as the top part's share of the height left after the
    /// splitter, so it scales with the window and survives a reload as one
    /// number. Pure math, so drawing and dragging agree and can be tested.
    /// </summary>
    public static class CentreSplit
    {
        /// <summary>
        /// The top and bottom heights for a column of <paramref name="total"/>
        /// pixels with a <paramref name="splitter"/>-pixel splitter, the top part
        /// at <paramref name="topFraction"/> of the rest, clamped so each part
        /// keeps its minimum. When the column is too short for both minimums the
        /// top part gets its minimum (or everything) and the bottom the rest.
        /// </summary>
        public static (float Top, float Bottom) Heights(float total, float topFraction, float splitter, float minTop, float minBottom)
        {
            var usable = Math.Max(0f, total - splitter);
            var fraction = float.IsNaN(topFraction) ? 0f : topFraction;
            var top = ClampTop(usable * fraction, usable, minTop, minBottom);
            return (top, usable - top);
        }

        /// <summary>
        /// The fraction that gives the top part <paramref name="topHeight"/>
        /// pixels, after the same clamping as <see cref="Heights"/>; what a
        /// splitter drag stores. Zero when the column has no usable height.
        /// </summary>
        public static float FractionFor(float topHeight, float total, float splitter, float minTop, float minBottom)
        {
            var usable = Math.Max(0f, total - splitter);
            if (usable <= 0f)
            {
                return 0f;
            }

            return ClampTop(topHeight, usable, minTop, minBottom) / usable;
        }

        private static float ClampTop(float top, float usable, float minTop, float minBottom)
        {
            var maxTop = usable - minBottom;
            if (maxTop < minTop)
            {
                return Math.Min(minTop, usable);
            }

            return Math.Max(minTop, Math.Min(maxTop, top));
        }
    }
}
