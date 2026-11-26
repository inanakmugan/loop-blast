using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the win screen's parts go and when they come in (Module 37). Rows are measured from the screen's top
    /// edge, so the 15-unit screen of Module 33 keeps its places and the taller screen with event cards stacks: the
    /// subtitle, the coin card row, the event cards (the Win Streak, then the Pixel Pass), the merged tier reward row
    /// and the buttons on the bottom edge; the screen is as tall as the rows it shows. The sequence: the coin count-up,
    /// then every event card at once (D71: never a gap where a card will come), their bars filling one after the other
    /// after a delay, then the tier reward cards one after another. Pure functions of UiLayout, UiConfig values and time.
    /// </summary>
    public static class EventCardLayout
    {
        /// <summary>The subtitle's distance below the top edge.</summary>
        public const float SubtitleDrop = 3.1f;

        /// <summary>The coin card row's centre below the top edge.</summary>
        public const float CoinCardsDrop = 7.1f;

        /// <summary>The buttons' centre above the bottom edge.</summary>
        public const float ButtonsLift = 2.9f;

        /// <summary>The gap between two rows of cards.</summary>
        public const float RowGap = 0.4f;

        /// <summary>The side of a tier reward icon.</summary>
        public const float TierIconSize = 1.6f;

        /// <summary>The height a tier reward takes: its icon and the amount under it.</summary>
        public const float TierRowHeight = 2.6f;

        /// <summary>The spacing of tier reward icons along their row.</summary>
        public const float TierIconSpacing = 2.1f;

        /// <summary>
        /// The win screen's height for the rows it shows (D71: no empty space under the cards): the Module 33 height
        /// without event cards or tier rewards; otherwise what <paramref name="cardCount"/> cards and, with
        /// <paramref name="hasTierRow"/>, the tier reward row need (<see cref="NeededHeight(int, bool, float)"/>),
        /// never below the Module 33 height and never above <paramref name="maxHeight"/> (UiConfig winScreenEventsHeight).
        /// </summary>
        public static float ScreenHeight(int cardCount, bool hasTierRow, float cardHeight, float maxHeight)
        {
            var baseHeight = UiLayout.WinScreenSize.y;
            if (cardCount <= 0 && !hasTierRow)
            {
                return baseHeight;
            }

            return Mathf.Min(Mathf.Max(baseHeight, maxHeight), Mathf.Max(baseHeight, NeededHeight(cardCount, hasTierRow, cardHeight)));
        }

        /// <summary>The win screen's size: its width stays, its height is <see cref="ScreenHeight"/>.</summary>
        public static Vector2 ScreenSize(int cardCount, bool hasTierRow, float cardHeight, float maxHeight) =>
            new Vector2(UiLayout.WinScreenSize.x, ScreenHeight(cardCount, hasTierRow, cardHeight, maxHeight));

        /// <summary>The subtitle's centre y for a screen of <paramref name="height"/>.</summary>
        public static float SubtitleY(float height) => height / 2f - SubtitleDrop;

        /// <summary>The coin card row's centre y.</summary>
        public static float CoinCardsY(float height) => height / 2f - CoinCardsDrop;

        /// <summary>The centre y of event card <paramref name="index"/> of height <paramref name="cardHeight"/>, under the coin cards.</summary>
        public static float EventCardY(float height, int index, float cardHeight) =>
            CoinCardsY(height) - UiLayout.RewardCardSize.y / 2f - RowGap - cardHeight / 2f - index * (cardHeight + RowGap);

        /// <summary>The tier reward icons' centre y, under <paramref name="cardCount"/> event cards (right under the coin cards with none).</summary>
        public static float TierRowY(float height, int cardCount, float cardHeight) =>
            EventCardY(height, cardCount - 1, cardHeight) - cardHeight / 2f - RowGap - TierIconSize / 2f;

        /// <summary>The buttons' centre y.</summary>
        public static float ButtonsY(float height) => -height / 2f + ButtonsLift;

        /// <summary>The height a screen needs for <paramref name="cardCount"/> event cards and a tier reward row, from top to bottom edge.</summary>
        public static float NeededHeight(int cardCount, float cardHeight) => NeededHeight(cardCount, true, cardHeight);

        /// <summary>
        /// The height a screen needs, from top to bottom edge, for <paramref name="cardCount"/> event cards and, with
        /// <paramref name="hasTierRow"/>, the tier reward row under them.
        /// </summary>
        public static float NeededHeight(int cardCount, bool hasTierRow, float cardHeight) =>
            CoinCardsDrop + UiLayout.RewardCardSize.y / 2f + Mathf.Max(0, cardCount) * (RowGap + cardHeight)
            + (hasTierRow ? RowGap + TierRowHeight : 0f) + RowGap
            + ButtonsLift + UiLayout.DialogButtonSize.y / 2f + UiLayout.ButtonShadowDrop;

        /// <summary>Whether the event cards show at <paramref name="elapsed"/>: all of them together, once the coin count-up has run.</summary>
        public static bool AreCardsShown(float elapsed, float countUpSeconds) => elapsed >= countUpSeconds;

        /// <summary>Seconds after opening when event card <paramref name="index"/> starts filling.</summary>
        public static float CardStart(int index, float countUpSeconds, float fillSeconds, float delaySeconds) =>
            countUpSeconds + delaySeconds + index * (fillSeconds + delaySeconds);

        /// <summary>How far event card <paramref name="index"/>'s fill has run at <paramref name="elapsed"/>, 0 to 1.</summary>
        public static float CardProgress(float elapsed, int index, float countUpSeconds, float fillSeconds, float delaySeconds) =>
            Mathf.Clamp01((elapsed - CardStart(index, countUpSeconds, fillSeconds, delaySeconds)) / fillSeconds);

        /// <summary>
        /// How many tier reward cards show at <paramref name="elapsed"/>: the first comes in once the last of
        /// <paramref name="cardCount"/> event cards has filled and a delay passed, then one every <paramref name="revealSeconds"/>.
        /// </summary>
        public static int RewardsShown(float elapsed, int rewardCount, int cardCount, float countUpSeconds, float fillSeconds, float delaySeconds,
            float revealSeconds)
        {
            var start = CardStart(cardCount, countUpSeconds, fillSeconds, delaySeconds);
            if (elapsed < start)
            {
                return 0;
            }

            if (revealSeconds <= 0f)
            {
                return rewardCount;
            }

            return Mathf.Min(rewardCount, 1 + Mathf.FloorToInt((elapsed - start) / revealSeconds));
        }
    }
}
