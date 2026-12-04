using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The sizes the booster row is laid out with (Module 44, D79 as updated), all in world units, from UiConfig
    /// (<see cref="UiConfig.BoosterRow"/>). A value type so the layout stays pure and testable.
    /// </summary>
    public readonly struct BoosterRowSizes
    {
        /// <summary>Creates the sizes.</summary>
        public BoosterRowSizes(
            float discPitch,
            float discFaceSize,
            Vector2 iconBox,
            float iconLift,
            float badgeFaceHeight,
            float badgeMinWidth,
            float badgeDigitWidth,
            Vector2 badgeCenterOffset,
            float lockIconSize,
            Vector2 lockOffset,
            float lockLabelDrop,
            float lockLabelEm,
            float bandEdgeHeight)
        {
            DiscPitch = discPitch;
            DiscFaceSize = discFaceSize;
            IconBox = iconBox;
            IconLift = iconLift;
            BadgeFaceHeight = badgeFaceHeight;
            BadgeMinWidth = badgeMinWidth;
            BadgeDigitWidth = badgeDigitWidth;
            BadgeCenterOffset = badgeCenterOffset;
            LockIconSize = lockIconSize;
            LockOffset = lockOffset;
            LockLabelDrop = lockLabelDrop;
            LockLabelEm = lockLabelEm;
            BandEdgeHeight = bandEdgeHeight;
        }

        /// <summary>Distance between disc centres; the discs are centred on x = 0 as a group.</summary>
        public float DiscPitch { get; }

        /// <summary>Diameter of a disc's face (without its baked shadow): the booster's tap area.</summary>
        public float DiscFaceSize { get; }

        /// <summary>The box the booster icon is fitted into, keeping its aspect.</summary>
        public Vector2 IconBox { get; }

        /// <summary>How far the icon sits above the disc centre.</summary>
        public float IconLift { get; }

        /// <summary>The count badge's face height.</summary>
        public float BadgeFaceHeight { get; }

        /// <summary>The badge's face width for one digit (and for the "+").</summary>
        public float BadgeMinWidth { get; }

        /// <summary>What every digit after the first adds to the badge's face width.</summary>
        public float BadgeDigitWidth { get; }

        /// <summary>The badge's face centre from the disc centre (lower right).</summary>
        public Vector2 BadgeCenterOffset { get; }

        /// <summary>Side of the Lock on a locked booster.</summary>
        public float LockIconSize { get; }

        /// <summary>The Lock's centre from the disc centre (upper right).</summary>
        public Vector2 LockOffset { get; }

        /// <summary>How far under the disc centre "Lv N" is centred.</summary>
        public float LockLabelDrop { get; }

        /// <summary>Height of "Lv N"'s em box (its font size as world units).</summary>
        public float LockLabelEm { get; }

        /// <summary>Height of the band's light top edge.</summary>
        public float BandEdgeHeight { get; }
    }

    /// <summary>
    /// The booster row (Module 44, D79 as updated), pure: each booster's icon on a flat indigo disc, the discs centred
    /// across the screen with their top on the strip top of <see cref="ScreenLayout"/> (the Queue's lower limit, D61);
    /// a dark band from the discs' centre line down to the screen bottom with a light top edge, so the Queue's peek row
    /// shows between the discs' upper halves; the count badge at the disc's lower right, widening per digit; a locked
    /// booster's small Lock at the upper right and "Lv N" under the disc. Taps use the disc face (a circle) only.
    /// (Module 42 placed round kit buttons here; the first Module 44 build, tiles on sockets.)
    /// </summary>
    public static class BoosterButtonLayout
    {
        /// <summary>World units of a world-space TMP text's em per unit of font size (font size 5 is the 30 px minimum).</summary>
        public const float EmPerFontSize = 0.1f;

        /// <summary>Horizontal centre of disc <paramref name="index"/> of <paramref name="count"/>, centred on x = 0.</summary>
        public static float DiscX(int index, int count, float pitch) => (index - (count - 1) / 2f) * pitch;

        /// <summary>Centre of disc <paramref name="index"/>: its face's top on <paramref name="rowTop"/>.</summary>
        public static Vector2 DiscCenter(int index, int count, float rowTop, in BoosterRowSizes sizes) =>
            new Vector2(DiscX(index, count, sizes.DiscPitch), CenterLineY(rowTop, sizes));

        /// <summary>Height of the discs' centre line, where the band starts.</summary>
        public static float CenterLineY(float rowTop, in BoosterRowSizes sizes) => rowTop - sizes.DiscFaceSize / 2f;

        /// <summary>The square around disc <paramref name="index"/>'s face (a tutorial step's Booster target).</summary>
        public static Rect DiscFaceRect(int index, int count, float rowTop, in BoosterRowSizes sizes)
        {
            var size = new Vector2(sizes.DiscFaceSize, sizes.DiscFaceSize);
            return new Rect(DiscCenter(index, count, rowTop, sizes) - size / 2f, size);
        }

        /// <summary>Whether <paramref name="point"/> is on the disc face centred at <paramref name="center"/>: the tap area.</summary>
        public static bool IsOnDisc(Vector2 point, Vector2 center, in BoosterRowSizes sizes)
        {
            var radius = sizes.DiscFaceSize / 2f;
            return (point - center).sqrMagnitude <= radius * radius;
        }

        /// <summary>Centre of the booster icon on the disc centred at <paramref name="center"/>.</summary>
        public static Vector2 IconCenter(Vector2 center, in BoosterRowSizes sizes) => center + new Vector2(0f, sizes.IconLift);

        /// <summary>Decimal digits of <paramref name="count"/> (1 for 0..9; a minus sign is not expected).</summary>
        public static int Digits(int count)
        {
            var digits = 1;
            for (var value = count < 0 ? -(long)count : count; value >= 10; value /= 10)
            {
                digits++;
            }

            return digits;
        }

        /// <summary>The badge's face width for a count of <paramref name="digits"/> digits; only the sliced middle widens.</summary>
        public static float BadgeFaceWidth(int digits, in BoosterRowSizes sizes) =>
            sizes.BadgeMinWidth + Mathf.Max(0, digits - 1) * sizes.BadgeDigitWidth;

        /// <summary>The badge's face centre on the disc centred at <paramref name="center"/>: at its lower right.</summary>
        public static Vector2 BadgeCenter(Vector2 center, in BoosterRowSizes sizes) => center + sizes.BadgeCenterOffset;

        /// <summary>Whether a badge <paramref name="badgeWidth"/> wide stays clear of the next disc's face.</summary>
        public static bool BadgeClearsNextDisc(in BoosterRowSizes sizes, float badgeWidth) =>
            sizes.BadgeCenterOffset.x + badgeWidth / 2f < sizes.DiscPitch - sizes.DiscFaceSize / 2f;

        /// <summary>Centre of a locked booster's Lock: the disc's upper right.</summary>
        public static Vector2 LockCenter(Vector2 center, in BoosterRowSizes sizes) => center + sizes.LockOffset;

        /// <summary>Centre of a locked booster's "Lv N": under the disc centre.</summary>
        public static Vector2 LockLabelCenter(Vector2 center, in BoosterRowSizes sizes) => center - new Vector2(0f, sizes.LockLabelDrop);

        /// <summary>The bottom of "Lv N"'s em box on the disc centred at <paramref name="center"/>.</summary>
        public static float LockLabelBottom(Vector2 center, in BoosterRowSizes sizes) => LockLabelCenter(center, sizes).y - sizes.LockLabelEm / 2f;

        /// <summary>The room between "Lv N" and the bottom safe edge: the row's safe margin, the row standing on <paramref name="rowTop"/>.</summary>
        public static float MarginUnderLabel(float rowTop, float safeBottom, in BoosterRowSizes sizes) =>
            LockLabelBottom(new Vector2(0f, CenterLineY(rowTop, sizes)), sizes) - safeBottom;

        /// <summary>
        /// The dark band: <paramref name="width"/> wide around <paramref name="centerX"/>, from the discs' centre line down to
        /// <paramref name="screenBottom"/> (the visible bottom, safe inset included).
        /// </summary>
        public static Rect BandRect(float rowTop, float screenBottom, float centerX, float width, in BoosterRowSizes sizes)
        {
            var top = CenterLineY(rowTop, sizes);
            var bottom = Mathf.Min(screenBottom, top);
            return new Rect(centerX - width / 2f, bottom, width, top - bottom);
        }

        /// <summary>The band's light top edge: <see cref="BoosterRowSizes.BandEdgeHeight"/> down from the centre line.</summary>
        public static Rect BandEdgeRect(float rowTop, float centerX, float width, in BoosterRowSizes sizes)
        {
            var top = CenterLineY(rowTop, sizes);
            var height = Mathf.Max(0f, sizes.BandEdgeHeight);
            return new Rect(centerX - width / 2f, top - height, width, height);
        }

        /// <summary>The width the <paramref name="count"/> disc faces span together.</summary>
        public static float RowWidth(int count, in BoosterRowSizes sizes) => Mathf.Max(0, count - 1) * sizes.DiscPitch + sizes.DiscFaceSize;
    }
}
