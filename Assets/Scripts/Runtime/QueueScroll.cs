using System;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Scroll range of the grown Queue in Hand mode (D29): the offset moves the
    /// rows up, from 0 (front row at the top) to the offset that brings the
    /// deepest row to the bottom of the visible span.
    /// </summary>
    public static class QueueScroll
    {
        private const float Tolerance = 0.001f;

        /// <summary>
        /// Largest offset for a deepest column of <paramref name="rowCount"/>
        /// rows at <paramref name="rowPitch"/>, when row centres from the front
        /// down to <paramref name="visibleSpan"/> below it are shown. 0 when every
        /// row fits.
        /// </summary>
        public static float MaxOffset(int rowCount, float rowPitch, float visibleSpan) =>
            Math.Max(0f, (rowCount - 1) * rowPitch - visibleSpan);

        /// <summary><paramref name="offset"/> clamped to 0..<paramref name="maxOffset"/>.</summary>
        public static float Clamp(float offset, float maxOffset) => Math.Min(Math.Max(offset, 0f), Math.Max(maxOffset, 0f));

        /// <summary>
        /// True when a row centre at <paramref name="y"/> lies inside the visible
        /// span from <paramref name="topY"/> down to <paramref name="bottomY"/>,
        /// with a small tolerance so a row exactly on an edge counts.
        /// </summary>
        public static bool IsVisible(float y, float topY, float bottomY) => y <= topY + Tolerance && y >= bottomY - Tolerance;
    }
}
