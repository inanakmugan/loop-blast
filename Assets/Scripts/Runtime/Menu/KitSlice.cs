using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// How a sliced kit sprite fills a rectangle (Module 40): a uniform transform scale and the sliced renderer's size
    /// in that scale. The scale draws the side that must not stretch at its natural size, so a pill's ends stay round
    /// at any height and only the plain middle between the slice borders stretches. Pure functions of value types.
    /// </summary>
    public readonly struct KitSlice
    {
        private KitSlice(float scale, Vector2 size)
        {
            Scale = scale;
            Size = size / scale;
        }

        /// <summary>The renderer transform's uniform scale.</summary>
        public float Scale { get; }

        /// <summary>The sliced renderer's size, before <see cref="Scale"/>.</summary>
        public Vector2 Size { get; }

        /// <summary>A part that stretches across (pills, wide buttons): <paramref name="natural"/> scaled to the wanted height.</summary>
        public static KitSlice ByHeight(Vector2 natural, Vector2 size) => new KitSlice(size.y / natural.y, size);

        /// <summary>A part that stretches along its height (the path, the selected tab): <paramref name="natural"/> scaled to the wanted width.</summary>
        public static KitSlice ByWidth(Vector2 natural, Vector2 size) => new KitSlice(size.x / natural.x, size);

        /// <summary>A part drawn at a given <paramref name="scale"/> whatever its size (the tab bar, whose corners must not grow).</summary>
        public static KitSlice AtScale(float scale, Vector2 size) => new KitSlice(scale, size);

        /// <summary>Width of a pill around text <paramref name="textWidth"/> wide: the padding on both sides, at least <paramref name="minWidth"/>.</summary>
        public static float PillWidth(float textWidth, float padding, float minWidth) => Mathf.Max(minWidth, textWidth + 2f * padding);

        /// <summary>The uniform scale that makes a picture of <paramref name="natural"/> size cover <paramref name="area"/>, cropping what overhangs.</summary>
        public static float CoverScale(Vector2 natural, Vector2 area) => Mathf.Max(area.x / natural.x, area.y / natural.y);
    }
}
