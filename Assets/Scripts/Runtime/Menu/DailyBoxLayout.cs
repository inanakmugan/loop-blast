using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where a calendar day box's rewards go (Module 39 follow-up), inside the box's content area (under the "Day N"
    /// label, a gap in from every edge), in rows of at most UiConfig dailyRewardsPerRow, each reward an icon with its
    /// amount under it. The icon side is the largest that fits the width and the height of the rows, at most UiConfig
    /// dailyRewardIconSize; each reward owns an equal share of its row's width, so no icon or amount overlaps another
    /// (day 7 with three rewards: two rows). Module 46 (D81): the amounts are cream text at one fixed size (UiConfig
    /// cardTextFontSize, 38 px) instead of growing with the icon, so the icon takes what the amount line leaves; the
    /// calendar's rows (boxes, Claim, the note) are placed here too, so UiConfig validation can check they do not
    /// overlap. Pure functions, in box-local or dialog-local units.
    /// </summary>
    public static class DailyBoxLayout
    {
        /// <summary>Centre of the block of day boxes, as a fraction of the dialog height from its centre.</summary>
        public const float BoxesYFraction = 0.085f;

        /// <summary>Centre of the Claim button, as a fraction of the dialog height from its centre.</summary>
        public const float ClaimYFraction = -0.3f;

        /// <summary>Centre of the "Days collected" note, as a fraction of the dialog height from its centre.</summary>
        public const float TotalYFraction = -0.41f;

        /// <summary>The "Day N" label's centre, as a fraction of the box height from its centre.</summary>
        public const float DayLabelYFraction = 0.36f;

        /// <summary>The check over a claimed box, as a fraction of the box width.</summary>
        public const float CheckFraction = 0.5f;

        /// <summary>The area rewards may use: under the day label at <paramref name="dayLabelY"/>, <paramref name="margin"/> in from the box edges.</summary>
        public static Rect ContentRect(Vector2 boxSize, float dayLabelY, float dayFontSize, float margin)
        {
            var top = dayLabelY - UiLayout.LineHeight(dayFontSize) / 2f - margin;
            var bottom = -boxSize.y / 2f + margin;
            var left = -boxSize.x / 2f + margin;
            return Rect.MinMaxRect(left, bottom, -left, top);
        }

        /// <summary>Rewards per row for <paramref name="count"/> rewards.</summary>
        public static int Columns(int count, int perRow) => Mathf.Max(1, Mathf.Min(count, perRow));

        /// <summary>Rows for <paramref name="count"/> rewards.</summary>
        public static int Rows(int count, int perRow)
        {
            var columns = Columns(count, perRow);
            return Mathf.Max(1, (count + columns - 1) / columns);
        }

        /// <summary>The height of the amount line at <paramref name="amountFontSize"/>.</summary>
        public static float AmountHeight(float amountFontSize) => UiLayout.LineHeight(amountFontSize);

        /// <summary>How far the amount's centre sits below the icon's centre: half the icon, the gap, half the line.</summary>
        public static float AmountDrop(float side, float amountFontSize, float gapFraction) =>
            side / 2f + side * gapFraction + AmountHeight(amountFontSize) / 2f;

        /// <summary>The height an icon of <paramref name="side"/> and its amount take together.</summary>
        public static float StackHeight(float side, float amountFontSize, float gapFraction) =>
            side * (1f + gapFraction) + AmountHeight(amountFontSize);

        /// <summary>The icon side: the largest that fits the content's width and its rows' height, at most <paramref name="maxSide"/>.</summary>
        public static float IconSide(int count, int perRow, Rect content, float maxSide, float gap, float amountFontSize, float gapFraction)
        {
            var columns = Columns(count, perRow);
            var rows = Rows(count, perRow);
            var byWidth = (content.width - (columns - 1) * gap) / columns;
            var rowHeight = (content.height - (rows - 1) * gap) / rows;
            var byHeight = (rowHeight - AmountHeight(amountFontSize)) / (1f + gapFraction);
            return Mathf.Max(0f, Mathf.Min(maxSide, Mathf.Min(byWidth, byHeight)));
        }

        /// <summary>The width each reward of a row owns (its amount may use it).</summary>
        public static float Pitch(int count, int perRow, Rect content) => content.width / Columns(count, perRow);

        /// <summary>The centre of reward <paramref name="index"/>'s icon; the rows centred in the content, each row centred across.</summary>
        public static Vector2 IconCenter(int index, int count, int perRow, Rect content, float side, float gap, float amountFontSize, float gapFraction)
        {
            var columns = Columns(count, perRow);
            var rows = Rows(count, perRow);
            var row = index / columns;
            var inRow = Mathf.Min(columns, count - row * columns);
            var column = index % columns;
            var x = content.center.x + (column - (inRow - 1) / 2f) * Pitch(count, perRow, content);
            var rowHeight = StackHeight(side, amountFontSize, gapFraction);
            var blockTop = content.center.y + (rows * rowHeight + (rows - 1) * gap) / 2f;
            var y = blockTop - row * (rowHeight + gap) - side / 2f;
            return new Vector2(x, y);
        }

        /// <summary>The icon's rectangle.</summary>
        public static Rect IconRect(Vector2 iconCenter, float side) => new Rect(iconCenter.x - side / 2f, iconCenter.y - side / 2f, side, side);

        /// <summary>The amount's rectangle: under the icon, as wide as the reward's share of the row less the gap.</summary>
        public static Rect AmountRect(Vector2 iconCenter, float side, float pitch, float gap, float amountFontSize, float gapFraction)
        {
            var height = AmountHeight(amountFontSize);
            var centerY = iconCenter.y - AmountDrop(side, amountFontSize, gapFraction);
            var width = pitch - gap;
            return new Rect(iconCenter.x - width / 2f, centerY - height / 2f, width, height);
        }

        /// <summary>
        /// Whether the block of <paramref name="rows"/> rows of day boxes (<paramref name="boxSize"/>, rows
        /// <paramref name="spacingY"/> apart, the card's <paramref name="lip"/> under each) stays at least
        /// <paramref name="gap"/> under the title plate's reach (<paramref name="plateBottom"/> from the dialog's centre)
        /// and above the Claim button (<paramref name="buttonHeight"/> tall, its shadow under it) on a dialog
        /// <paramref name="dialogHeight"/> tall, today's box at its pulse's largest (<paramref name="pulseScale"/>).
        /// </summary>
        public static bool BlockFits(float dialogHeight, int rows, Vector2 boxSize, float spacingY, float lip, float pulseScale, float plateBottom,
            float buttonHeight, float gap)
        {
            var blockY = dialogHeight * BoxesYFraction;
            var half = (rows - 1) / 2f * spacingY;
            var boxTop = blockY + half + boxSize.y / 2f * pulseScale;
            var boxBottom = blockY - half - (boxSize.y / 2f + lip) * pulseScale;
            var claimTop = dialogHeight * ClaimYFraction + buttonHeight / 2f;
            return boxTop <= plateBottom - gap && boxBottom >= claimTop + gap;
        }
    }
}
