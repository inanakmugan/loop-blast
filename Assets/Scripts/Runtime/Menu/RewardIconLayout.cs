namespace LoopBlast.Runtime
{
    /// <summary>
    /// The one size rule for an amount under a reward icon (Module 39 follow-up, D73: amounts grow with their icons):
    /// the calendar boxes, the Win Streak chest rewards, the Pixel Pass rows and the "Pass unlocked" dialog all size the
    /// amount as a multiple of the icon side (UiConfig rewardAmountFontPerSide) and place it a gap (a fraction of the
    /// side) under the icon. Also the place of an icon left of a centred text line (the loss warning's heart and Win
    /// Streak lines, the Win Streak screen's streak line). Pure functions of UiConfig values.
    /// </summary>
    public static class RewardIconLayout
    {
        /// <summary>
        /// The win screen reward glow's opaque core as a fraction of its radius (Module 39 follow-up 2). UiConfig
        /// validation keeps the core under the icon: this x rewardGlowSizeFraction is at most 1.
        /// </summary>
        public const float GlowCoreFraction = 0.3f;

        /// <summary>
        /// The reward glow's alpha at <paramref name="outer"/> (0 at the core's edge, 1 at the rim): a bell, (1 - t^2)^2,
        /// that stays bright through the middle and fades to clear with no visible edge, so the glow reads as light
        /// rather than a disc. <see cref="SpriteLibrary.RewardGlow"/> is drawn from it.
        /// </summary>
        public static float GlowFalloff(float outer)
        {
            var t = outer < 0f ? 0f : outer > 1f ? 1f : outer;
            var bell = 1f - t * t;
            return bell * bell;
        }

        /// <summary>The amount's font size under an icon of <paramref name="side"/>.</summary>
        public static float AmountFontSize(float side, float fontPerSide) => side * fontPerSide;

        /// <summary>The amount line's height under an icon of <paramref name="side"/>.</summary>
        public static float AmountHeight(float side, float fontPerSide) => UiLayout.LineHeight(AmountFontSize(side, fontPerSide));

        /// <summary>How far the amount's centre sits below the icon's centre: half the icon, the gap, half the line.</summary>
        public static float AmountDrop(float side, float fontPerSide, float gapFraction) =>
            side / 2f + side * gapFraction + AmountHeight(side, fontPerSide) / 2f;

        /// <summary>The height an icon and its amount take together.</summary>
        public static float StackHeight(float side, float fontPerSide, float gapFraction) =>
            side + side * gapFraction + AmountHeight(side, fontPerSide);

        /// <summary>
        /// The x of an icon of <paramref name="iconSize"/> left of a centred line whose drawn text is
        /// <paramref name="textWidth"/> wide, <paramref name="gap"/> from the text.
        /// </summary>
        public static float LineIconX(float textWidth, float iconSize, float gap) => -textWidth / 2f - gap - iconSize / 2f;
    }
}
