using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>One path segment between two nodes (Module 40): where its upright sprite goes, how long and how turned.</summary>
    public readonly struct MapPathSegment
    {
        /// <summary>Creates a segment.</summary>
        public MapPathSegment(Vector2 center, float length, float degrees)
        {
            Center = center;
            Length = length;
            Degrees = degrees;
        }

        /// <summary>Its middle.</summary>
        public Vector2 Center { get; }

        /// <summary>Its length, node centre to node centre.</summary>
        public float Length { get; }

        /// <summary>Turn of the upright sprite, counter-clockwise.</summary>
        public float Degrees { get; }
    }

    /// <summary>
    /// Geometry of the map path (Module 31; Module 40: image pieces): where each node sits, on a sine wave, and how
    /// the short pieces that follow the same wave between two nodes lie. The wave runs through every node's centre
    /// without a corner, and the first and last piece of a gap are always hidden under the nodes. Pure functions of value types, so the placement is tested without a scene.
    /// </summary>
    public static class MapPath
    {
        // The sprite stands upright: an upward direction turns it by 0 degrees.
        private const float UprightDegrees = 90f;

        /// <summary>Centre of the node at <paramref name="index"/> (0 is level 1, at the bottom), the path swinging left and right.</summary>
        public static Vector2 NodeCenter(int index, float spacing) => Point(index, spacing);

        /// <summary>The path's curve at <paramref name="position"/>, counted in nodes: whole numbers are node centres.</summary>
        public static Vector2 Point(float position, float spacing)
        {
            var phase = 2f * Mathf.PI * position / UiLayout.PathSwingPeriod;
            return new Vector2(UiLayout.PathSwing * Mathf.Sin(phase), position * spacing);
        }

        /// <summary>
        /// Piece <paramref name="piece"/> of the <paramref name="pieces"/> that join node <paramref name="index"/> to the
        /// next along the curve, longer than its part of the curve by <paramref name="overlap"/> so that the wedge
        /// between two turned pieces closes.
        /// </summary>
        public static MapPathSegment Piece(int index, int piece, int pieces, float spacing, float overlap)
        {
            var part = Segment(Point(index + (float)piece / pieces, spacing), Point(index + (piece + 1f) / pieces, spacing));
            return new MapPathSegment(part.Center, part.Length + overlap, part.Degrees);
        }

        /// <summary>The segment from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static MapPathSegment Segment(Vector2 from, Vector2 to)
        {
            var delta = to - from;
            return new MapPathSegment((from + to) / 2f, delta.magnitude, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - UprightDegrees);
        }

        /// <summary>
        /// Distance from the current node's centre down to its tier label: right below the PLAY pill
        /// (<paramref name="playDrop"/> below the centre, <paramref name="playHeight"/> tall) with <paramref name="gap"/> between them.
        /// </summary>
        public static float CurrentLabelDrop(float playDrop, float playHeight, float gap, float labelHeight) =>
            playDrop + playHeight / 2f + gap + labelHeight / 2f;

        /// <summary>
        /// Whether a tap <paramref name="offset"/> from a node's centre is on its square or, with a
        /// <paramref name="pillSize"/> above zero, on the pill <paramref name="pillDrop"/> below its centre; everything
        /// at the node's <paramref name="scale"/>.
        /// </summary>
        public static bool IsOnNode(Vector2 offset, float nodeSize, Vector2 pillSize, float pillDrop, float scale)
        {
            var half = nodeSize * scale / 2f;
            if (Mathf.Abs(offset.x) <= half && Mathf.Abs(offset.y) <= half)
            {
                return true;
            }

            return pillSize.x > 0f && Mathf.Abs(offset.x) <= pillSize.x * scale / 2f
                                   && Mathf.Abs(offset.y + pillDrop * scale) <= pillSize.y * scale / 2f;
        }

        /// <summary>
        /// Whether the tier pill under a node stays clear of the node below it, the upper node at scale
        /// <paramref name="scale"/> (the pill scales with it) and the lower one at scale 1.
        /// </summary>
        public static bool LabelClearsNodeBelow(float spacing, float nodeSize, float labelDrop, float pillHeight, float scale) =>
            (labelDrop + pillHeight / 2f) * scale + nodeSize / 2f <= spacing;
    }
}
