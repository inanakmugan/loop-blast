using LoopBlast.Core;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The directions debris flies from a hit Cell: evenly spread around the
    /// circle and turned by an angle taken from the Cell, so neighbouring pops
    /// do not look stamped. No random source: the same Cell always throws the
    /// same pattern, which keeps the view reproducible. Pure, so it can be tested.
    /// </summary>
    public static class DebrisPattern
    {
        // Large odd multipliers that spread neighbouring Cells over the circle.
        private const int HashX = 73856093;
        private const int HashY = 19349663;
        private const int AngleSteps = 360;

        /// <summary>
        /// Unit direction of debris <paramref name="index"/> of <paramref name="count"/>
        /// thrown from <paramref name="cell"/>; consecutive pieces are 360 / count degrees apart.
        /// </summary>
        public static Vector2 Direction(Coord cell, int index, int count)
        {
            var spread = count > 0 ? 2f * Mathf.PI / count : 0f;
            var radians = BaseAngle(cell) + spread * index;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        /// <summary>The turn of <paramref name="cell"/>'s pattern, in radians, 0 up to 2 pi.</summary>
        public static float BaseAngle(Coord cell)
        {
            var hash = unchecked(cell.X * HashX ^ cell.Y * HashY);
            var step = ((hash % AngleSteps) + AngleSteps) % AngleSteps;
            return step * 2f * Mathf.PI / AngleSteps;
        }
    }
}
