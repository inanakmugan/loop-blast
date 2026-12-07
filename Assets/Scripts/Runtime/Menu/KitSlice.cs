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

        /// <summary>Width of a pill around text <paramref name="textWidth"/> wide: the padding on both sides, at least <paramref name="minWidth"/>.</summary>
        public static float PillWidth(float textWidth, float padding, float minWidth) => Mathf.Max(minWidth, textWidth + 2f * padding);

        /// <summary>
        /// A pill no wider than <paramref name="maxWidth"/> (Module 48): <see cref="PillWidth"/>, capped.
        /// </summary>
        public static float PillWidth(float textWidth, float padding, float minWidth, float maxWidth) =>
            Mathf.Min(maxWidth, PillWidth(textWidth, padding, minWidth));

        /// <summary>
        /// The font size at which text <paramref name="textWidth"/> wide at <paramref name="fontSize"/> fits inside a pill of
        /// <paramref name="maxWidth"/> with its padding (Module 48): <paramref name="fontSize"/> when it already fits,
        /// smaller in proportion otherwise, never below <paramref name="minFontSize"/>.
        /// </summary>
        public static float FitFontSize(float fontSize, float textWidth, float padding, float maxWidth, float minFontSize)
        {
            var room = maxWidth - 2f * padding;
            if (!(textWidth > room) || !(textWidth > 0f))
            {
                return fontSize;
            }

            return Mathf.Max(minFontSize, fontSize * room / textWidth);
        }

        /// <summary>The uniform scale that makes a picture of <paramref name="natural"/> size cover <paramref name="area"/>, cropping what overhangs.</summary>
        public static float CoverScale(Vector2 natural, Vector2 area) => Mathf.Max(area.x / natural.x, area.y / natural.y);
    }
}
