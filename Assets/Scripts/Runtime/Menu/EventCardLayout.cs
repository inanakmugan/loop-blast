using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the win screen's parts go and when they come in (Module 37). Rows are measured from the screen's top
    /// edge, so the 15-unit screen of Module 33 keeps its places and the taller screen with event cards stacks: the
    /// subtitle, the coin card row, the event cards (the Win Streak, then the Pixel Pass), the merged tier reward row
    /// and the buttons on the bottom edge; the screen is as tall as the rows it shows. The sequence: the coin count-up,
    /// then every event card at once (D71: never a gap where a card will come), their bars filling one after the other
    /// after a delay, then the tier reward cards one after another. Module 39: the tier rewards are cards like the coin
    /// card (at most UiConfig tierRewardCardScale of its size), and inside an event card the check has its own column
    /// at the right edge and the icons their own place left of their text, so nothing overlaps a count or a label.
    /// Pure functions of UiLayout, UiConfig values and time.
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

        /// <summary>An event card's margin inside its left and right edges.</summary>
        public const float CardSideMargin = 0.7f;

        /// <summary>Width of an event card's goal text ("5 wins", "Tier 3") at the bar's right end.</summary>
        public const float GoalWidth = 2.6f;

        /// <summary>
        /// Each text box's share of an event card's width (title, value, added, note); two boxes on one line stay
        /// clear of each other inside the side margins.
        /// </summary>
        public const float TextWidthFraction = 0.44f;

        /// <summary>The top line's centre (title and value) as a fraction of the card height from its centre.</summary>
        public const float TopLineYFraction = 0.28f;

        /// <summary>The bar's centre as a fraction of the card height from its centre.</summary>
        public const float BarYFraction = -0.04f;

        /// <summary>The note line's centre (note and added) as a fraction of the card height from its centre.</summary>
        public const float NoteYFraction = -0.32f;

        /// <summary>Font size of an event card's top line and goal.</summary>
        public const float CardFontSize = 4.4f;

        /// <summary>Font size of an event card's note line.</summary>
        public const float NoteFontSize = 3.8f;

        /// <summary>
        /// The win screen's height for the rows it shows (D71: no empty space under the cards): the Module 33 height
        /// without event cards or tier rewards; otherwise what <paramref name="cardCount"/> cards and
        /// <paramref name="tierCount"/> tier reward cards need (<see cref="NeededHeight"/>), never below the Module 33
        /// height and never above <paramref name="maxHeight"/> (UiConfig winScreenEventsHeight).
        /// </summary>
        public static float ScreenHeight(int cardCount, int tierCount, float cardHeight, float tierScale, float maxHeight)
        {
            var baseHeight = UiLayout.WinScreenSize.y;
            if (cardCount <= 0 && tierCount <= 0)
            {
                return baseHeight;
            }

            return Mathf.Min(Mathf.Max(baseHeight, maxHeight), Mathf.Max(baseHeight, NeededHeight(cardCount, tierCount, cardHeight, tierScale)));
        }

        /// <summary>The win screen's size: its width stays, its height is <see cref="ScreenHeight"/>.</summary>
        public static Vector2 ScreenSize(int cardCount, int tierCount, float cardHeight, float tierScale, float maxHeight) =>
            new Vector2(UiLayout.WinScreenSize.x, ScreenHeight(cardCount, tierCount, cardHeight, tierScale, maxHeight));

        /// <summary>The subtitle's centre y for a screen of <paramref name="height"/>.</summary>
        public static float SubtitleY(float height) => height / 2f - SubtitleDrop;

        /// <summary>The coin card row's centre y.</summary>
        public static float CoinCardsY(float height) => height / 2f - CoinCardsDrop;

        /// <summary>The centre y of event card <paramref name="index"/> of height <paramref name="cardHeight"/>, under the coin cards.</summary>
        public static float EventCardY(float height, int index, float cardHeight) =>
            CoinCardsY(height) - UiLayout.RewardCardSize.y / 2f - RowGap - cardHeight / 2f - index * (cardHeight + RowGap);

        /// <summary>
        /// The height of a row of <paramref name="tierCount"/> tier reward cards at most <paramref name="tierScale"/>
        /// of the coin card (<see cref="RewardCardLayout.RowScale(int, float)"/>); 0 without tier rewards.
        /// </summary>
        public static float TierRowHeight(int tierCount, float tierScale) =>
            tierCount <= 0 ? 0f : UiLayout.RewardCardSize.y * RewardCardLayout.RowScale(tierCount, tierScale);

        /// <summary>The tier reward cards' centre y, under <paramref name="cardCount"/> event cards (right under the coin cards with none).</summary>
        public static float TierRowY(float height, int cardCount, float cardHeight, int tierCount, float tierScale) =>
            EventCardY(height, cardCount - 1, cardHeight) - cardHeight / 2f - RowGap - TierRowHeight(tierCount, tierScale) / 2f;

        /// <summary>The buttons' centre y.</summary>
        public static float ButtonsY(float height) => -height / 2f + ButtonsLift;

        /// <summary>
        /// The height a screen needs, from top to bottom edge, for <paramref name="cardCount"/> event cards and, under
        /// them, <paramref name="tierCount"/> tier reward cards at most <paramref name="tierScale"/> of the coin card.
        /// </summary>
        public static float NeededHeight(int cardCount, int tierCount, float cardHeight, float tierScale) =>
            CoinCardsDrop + UiLayout.RewardCardSize.y / 2f + Mathf.Max(0, cardCount) * (RowGap + cardHeight)
            + (tierCount > 0 ? RowGap + TierRowHeight(tierCount, tierScale) : 0f) + RowGap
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

        // Inside one event card (Module 39), in card-local units around its centre. Text rectangles use the line height
        // UiLayout.LineHeight gives their font.

        /// <summary>The left end of an event card's content (the bar starts here).</summary>
        public static float ContentLeft(Vector2 cardSize) => -cardSize.x / 2f + CardSideMargin;

        /// <summary>The right end of an event card's content (the check column ends here).</summary>
        public static float ContentRight(Vector2 cardSize) => cardSize.x / 2f - CardSideMargin;

        /// <summary>The top line's y.</summary>
        public static float TopLineY(Vector2 cardSize) => cardSize.y * TopLineYFraction;

        /// <summary>The bar's y.</summary>
        public static float BarY(Vector2 cardSize) => cardSize.y * BarYFraction;

        /// <summary>The note line's y.</summary>
        public static float NoteY(Vector2 cardSize) => cardSize.y * NoteYFraction;

        /// <summary>Width of a text box.</summary>
        public static float TextWidth(Vector2 cardSize) => cardSize.x * TextWidthFraction;

        /// <summary>The check: its own column at the content's right end, on the bar's line.</summary>
        public static Rect CheckRect(Vector2 cardSize, float checkSize) =>
            Centered(new Vector2(ContentRight(cardSize) - checkSize / 2f, BarY(cardSize)), new Vector2(checkSize, checkSize));

        /// <summary>The goal text, left of the check column with a gap.</summary>
        public static Rect GoalRect(Vector2 cardSize, float checkSize, float gap)
        {
            var right = ContentRight(cardSize) - checkSize - gap;
            return Centered(new Vector2(right - GoalWidth / 2f, BarY(cardSize)), new Vector2(GoalWidth, UiLayout.LineHeight(CardFontSize)));
        }

        /// <summary>The bar's width: from the content's left end to the goal text.</summary>
        public static float BarWidth(Vector2 cardSize, float checkSize, float gap) => GoalRect(cardSize, checkSize, gap).xMin - ContentLeft(cardSize);

        /// <summary>The event icon (flame or star) at the top line's left end.</summary>
        public static Rect TitleIconRect(Vector2 cardSize, float iconSize) =>
            Centered(new Vector2(ContentLeft(cardSize) + iconSize / 2f, TopLineY(cardSize)), new Vector2(iconSize, iconSize));

        /// <summary>The title, right of the icon; its box narrowed by the icon so it keeps clear of the value.</summary>
        public static Rect TitleRect(Vector2 cardSize, float iconSize, float gap) =>
            LeftBox(ContentLeft(cardSize) + iconSize + gap, TopLineY(cardSize), TextWidth(cardSize) - iconSize - gap, CardFontSize);

        /// <summary>The value ("before -> after"), right aligned at the content's right end.</summary>
        public static Rect ValueRect(Vector2 cardSize) =>
            LeftBox(ContentRight(cardSize) - TextWidth(cardSize), TopLineY(cardSize), TextWidth(cardSize), CardFontSize);

        /// <summary>The added line ("+2 stars"), right aligned at the content's right end on the note line.</summary>
        public static Rect AddedRect(Vector2 cardSize) =>
            LeftBox(ContentRight(cardSize) - TextWidth(cardSize), NoteY(cardSize), TextWidth(cardSize), NoteFontSize);

        /// <summary>The note's icon (the chest of "Chest earned!") at the note line's left end.</summary>
        public static Rect NoteIconRect(Vector2 cardSize, float noteIconSize) =>
            Centered(new Vector2(ContentLeft(cardSize) + noteIconSize / 2f, NoteY(cardSize)), new Vector2(noteIconSize, noteIconSize));

        /// <summary>The note, right of its icon's place (kept also when no icon shows, so the line never moves).</summary>
        public static Rect NoteRect(Vector2 cardSize, float noteIconSize, float gap) =>
            LeftBox(ContentLeft(cardSize) + noteIconSize + gap, NoteY(cardSize), TextWidth(cardSize) - noteIconSize - gap, NoteFontSize);

        private static Rect Centered(Vector2 center, Vector2 size) => new Rect(center - size / 2f, size);

        private static Rect LeftBox(float left, float centerY, float width, float fontSize)
        {
            var height = UiLayout.LineHeight(fontSize);
            return new Rect(left, centerY - height / 2f, width, height);
        }
    }
}
