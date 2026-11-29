using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where a calendar day box's rewards go (Module 39 follow-up): inside the box's content area (under the "Day N"
    /// label, a gap in from every edge), in rows of at most UiConfig dailyRewardsPerRow, each reward an icon with its
    /// amount under it (<see cref="RewardIconLayout"/>). The icon side is the largest that fits the width and the height
    /// of the rows, at most UiConfig dailyRewardIconSize; each reward owns an equal share of its row's width, so no icon
    /// or amount overlaps another (day 7 with three rewards: two rows). Pure functions, in box-local units.
    /// </summary>
    public static class DailyBoxLayout
    {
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

        /// <summary>The icon side: the largest that fits the content's width and its rows' height, at most <paramref name="maxSide"/>.</summary>
        public static float IconSide(int count, int perRow, Rect content, float maxSide, float gap, float fontPerSide, float gapFraction)
        {
            var columns = Columns(count, perRow);
            var rows = Rows(count, perRow);
            var byWidth = (content.width - (columns - 1) * gap) / columns;
            var byHeight = (content.height - (rows - 1) * gap) / rows / RewardIconLayout.StackHeight(1f, fontPerSide, gapFraction);
            return Mathf.Max(0f, Mathf.Min(maxSide, Mathf.Min(byWidth, byHeight)));
        }

        /// <summary>The width each reward of a row owns (its amount may use it).</summary>
        public static float Pitch(int count, int perRow, Rect content) => content.width / Columns(count, perRow);

        /// <summary>The centre of reward <paramref name="index"/>'s icon; the rows centred in the content, each row centred across.</summary>
        public static Vector2 IconCenter(int index, int count, int perRow, Rect content, float side, float gap, float fontPerSide, float gapFraction)
        {
            var columns = Columns(count, perRow);
            var rows = Rows(count, perRow);
            var row = index / columns;
            var inRow = Mathf.Min(columns, count - row * columns);
            var column = index % columns;
            var x = content.center.x + (column - (inRow - 1) / 2f) * Pitch(count, perRow, content);
            var rowHeight = RewardIconLayout.StackHeight(side, fontPerSide, gapFraction);
            var blockTop = content.center.y + (rows * rowHeight + (rows - 1) * gap) / 2f;
            var y = blockTop - row * (rowHeight + gap) - side / 2f;
            return new Vector2(x, y);
        }

        /// <summary>The icon's rectangle.</summary>
        public static Rect IconRect(Vector2 iconCenter, float side) => new Rect(iconCenter.x - side / 2f, iconCenter.y - side / 2f, side, side);

        /// <summary>The amount's rectangle: under the icon, as wide as the reward's share of the row less the gap.</summary>
        public static Rect AmountRect(Vector2 iconCenter, float side, float pitch, float gap, float fontPerSide, float gapFraction)
        {
            var height = RewardIconLayout.AmountHeight(side, fontPerSide);
            var centerY = iconCenter.y - RewardIconLayout.AmountDrop(side, fontPerSide, gapFraction);
            var width = pitch - gap;
            return new Rect(iconCenter.x - width / 2f, centerY - height / 2f, width, height);
        }
    }
}
