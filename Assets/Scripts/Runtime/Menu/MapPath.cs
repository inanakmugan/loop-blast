using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Geometry of the map path (Module 31): where each node sits and where the
    /// connector dots between two nodes go. Pure functions of value types, so the
    /// placement is tested without a scene. Dots sit only in the gap between the
    /// two pads, never under one, so none can show through a pad's rounded
    /// corner.
    /// </summary>
    public static class MapPath
    {
        /// <summary>Smallest distance between neighbouring dot centres, in dot sizes (half a dot of air).</summary>
        public const float DotPitchInSizes = 1.5f;

        /// <summary>Centre of the node at <paramref name="index"/> (0 is level 1, at the bottom), the path swinging left and right.</summary>
        public static Vector2 NodeCenter(int index, float spacing)
        {
            var phase = 2f * Mathf.PI * index / UiLayout.PathSwingPeriod;
            return new Vector2(UiLayout.PathSwing * Mathf.Sin(phase), index * spacing);
        }

        /// <summary>
        /// Writes up to <paramref name="output"/>.Length dot centres on the line from <paramref name="from"/> to
        /// <paramref name="to"/>, evenly spaced inside the gap where a dot of <paramref name="dotSize"/> is clear of both
        /// pads (square, half side <paramref name="fromHalf"/> and <paramref name="toHalf"/>). Returns how many were
        /// written: all of them, or 0 when the gap is too short to hold them apart.
        /// </summary>
        public static int ConnectorDots(Vector2 from, Vector2 to, float fromHalf, float toHalf, float dotSize, Vector2[] output)
        {
            var delta = to - from;
            var reach = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
            var count = output.Length;
            if (reach <= 0f || count == 0)
            {
                return 0;
            }

            // Along the line, a point leaves a square of half h around an end at t = h / reach (the dominant axis). The
            // outer dots keep half a dot of air to each pad: their centre is one dot size from the square.
            var start = (fromHalf + dotSize) / reach;
            var end = 1f - (toHalf + dotSize) / reach;
            var length = (end - start) * delta.magnitude;

            // Neighbouring dots at least half a dot apart (centres DotPitchInSizes dot sizes apart).
            if (length < 0f || (count > 1 && length < (count - 1) * DotPitchInSizes * dotSize))
            {
                return 0;
            }

            for (var i = 0; i < count; i++)
            {
                var t = count == 1 ? (start + end) / 2f : start + (end - start) * i / (count - 1f);
                output[i] = from + delta * t;
            }

            return count;
        }
    }
}
