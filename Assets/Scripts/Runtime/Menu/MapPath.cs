using System.Collections.Generic;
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
        /// Whether a tap <paramref name="offset"/> from a node's face centre is on its face (Module 43: the toy node's
        /// face, not its shadow room or lip), at the node's <paramref name="scale"/>.
        /// </summary>
        public static bool IsOnNode(Vector2 offset, Vector2 faceSize, float scale) =>
            Mathf.Abs(offset.x) <= faceSize.x * scale / 2f && Mathf.Abs(offset.y) <= faceSize.y * scale / 2f;

        /// <summary>
        /// Whether the tier plate under a node stays clear of the face of the node below it, the upper node at scale
        /// <paramref name="scale"/> (the plate scales with it) and the lower one at scale 1.
        /// </summary>
        public static bool LabelClearsNodeBelow(float spacing, float faceHeight, float labelDrop, float plateHeight, float scale) =>
            (labelDrop + plateHeight / 2f) * scale + faceHeight / 2f <= spacing;

        /// <summary>
        /// How far a node at <paramref name="scale"/> reaches below its centre (Module 48 follow-up): its face's lower edge,
        /// or, when it has a tier plate (<paramref name="hasTierPlate"/>), the lower of the face's and the plate's.
        /// </summary>
        public static float ReachBelow(float faceHeight, float labelDrop, float plateHeight, float scale, bool hasTierPlate) =>
            (hasTierPlate ? Mathf.Max(faceHeight / 2f, labelDrop + plateHeight / 2f) : faceHeight / 2f) * scale;

        /// <summary>
        /// The level a tap at <paramref name="world"/> picks, or 0 (Module 43 second follow-up): only inside
        /// <paramref name="band"/> (<see cref="MenuLayout.PickBand"/>), and only on a node's face at its scale. The path's
        /// content has its level 1 at <paramref name="contentOrigin"/>; <paramref name="faces"/> and
        /// <paramref name="scales"/> hold every node's face at scale 1 and its scale now.
        /// </summary>
        public static int PickLevel(Vector2 world, Rect band, Vector2 contentOrigin, float spacing, IReadOnlyList<Vector2> faces,
            IReadOnlyList<float> scales)
        {
            if (!band.Contains(world) || faces.Count == 0)
            {
                return 0;
            }

            var local = world - contentOrigin;
            var index = Mathf.RoundToInt(local.y / spacing);
            if (index < 0 || index >= faces.Count)
            {
                return 0;
            }

            return IsOnNode(local - NodeCenter(index, spacing), faces[index], scales[index]) ? index + 1 : 0;
        }

        /// <summary>The gap a path piece belongs to: 0 joins level 1 to level 2.</summary>
        public static int GapOf(int piece, int piecesPerGap) => piece / piecesPerGap;
    }
}
