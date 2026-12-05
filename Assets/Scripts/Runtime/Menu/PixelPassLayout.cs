using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Pixel Pass screen's list (Module 46 follow-up), pure. The tier rows scroll, so the screen keeps one height
    /// for the season; that height is sized to its content as the other dialogs are, by the stack gap rule: the column
    /// labels, one stack gap, as many whole rows as fit within UiConfig eventScreenSize, then the panel's padding. A row
    /// is drawn only while its whole card is inside the list, so no cover is needed. Distances are from the screen's top
    /// edge unless named otherwise.
    /// </summary>
    public static class PixelPassLayout
    {
        /// <summary>The Unlock button's size; its shadow hangs under it (UiLayout.ButtonShadowDrop).</summary>
        public static readonly Vector2 UnlockSize = new Vector2(7.5f, 1.9f);

        /// <summary>A tier card's face height as a fraction of the row pitch (UiConfig passRowHeight).</summary>
        public const float RowPanelFraction = 0.88f;

        /// <summary>A reward icon's side as a fraction of the row pitch.</summary>
        public const float IconFraction = 0.42f;

        /// <summary>
        /// The "Ends in" and stars line's centre below the top edge (second follow-up): the title plate's reach (its face
        /// and lip), then one stack gap, as on Win Streak.
        /// </summary>
        public static float InfoDrop(float plateReach, float gap, float lineHeight) => plateReach + gap + lineHeight / 2f;

        /// <summary>The Unlock button's centre: one stack gap under the info line.</summary>
        public static float UnlockDrop(float infoDrop, float lineHeight, float gap) => infoDrop + lineHeight / 2f + gap + UnlockSize.y / 2f;

        /// <summary>The "Free" and "Pass" labels' centre: one stack gap under the Unlock button and its shadow.</summary>
        public static float LabelsDrop(float unlockDrop, float shadowDrop, float gap, float lineHeight) =>
            unlockDrop + UnlockSize.y / 2f + shadowDrop + gap + lineHeight / 2f;

        /// <summary>The list's top below the top edge: the labels' line, then one stack gap.</summary>
        public static float ListTopDrop(float labelsDrop, float labelLineHeight, float gap) => labelsDrop + labelLineHeight / 2f + gap;

        /// <summary>A tier card's face height at row pitch <paramref name="pitch"/>.</summary>
        public static float CardFace(float pitch) => pitch * RowPanelFraction;

        /// <summary>The height <paramref name="rows"/> cards take: the pitch between them, the last card's face and lip.</summary>
        public static float ContentHeight(int rows, float pitch, float lip) => rows < 1 ? 0f : (rows - 1) * pitch + CardFace(pitch) + lip;

        /// <summary>How many whole cards fit in <paramref name="room"/> (a room of exactly whole cards counts them all).</summary>
        public static int RowsThatFit(float room, float pitch, float lip)
        {
            var first = CardFace(pitch) + lip;
            return room + FitTolerance < first || !(pitch > 0f) ? 0 : Mathf.FloorToInt((room - first) / pitch + FitTolerance) + 1;
        }

        /// <summary>Float rounding allowed where a card's edge meets the list's edge: far below a visible size.</summary>
        public const float FitTolerance = 0.0001f;

        /// <summary>
        /// The screen's height (Module 46 follow-up): the list's top drop, as many whole rows as fit within
        /// <paramref name="maxHeight"/>, then <paramref name="padding"/>, so no empty panel is left under the last row.
        /// </summary>
        public static float ScreenHeight(float maxHeight, float listTopDrop, float pitch, float lip, float padding)
        {
            var rows = RowsThatFit(maxHeight - listTopDrop - padding, pitch, lip);
            return listTopDrop + ContentHeight(rows, pitch, lip) + padding;
        }

        /// <summary>The height the scroll measures rows against: the list and the gap a last card has no use for.</summary>
        public static float ScrollViewHeight(float listHeight, float pitch, float lip) => listHeight + pitch - CardFace(pitch) - lip;

        /// <summary>Centre of row <paramref name="index"/>'s card face: the first card's top on <paramref name="listTop"/>, moved up by <paramref name="scroll"/>.</summary>
        public static float RowCenterY(int index, float listTop, float pitch, float scroll) => listTop - index * pitch - CardFace(pitch) / 2f + scroll;

        /// <summary>
        /// Whether a row centred at <paramref name="centerY"/> lies wholly between <paramref name="listBottom"/> and
        /// <paramref name="listTop"/> (its face and lip; the soft shadow may reach past). Second follow-up: a card whose edge
        /// lands on the list's edge counts as inside within a float epsilon; without it the last whole row came out one
        /// float step under the list's bottom and was not drawn.
        /// </summary>
        public static bool IsRowShown(float centerY, float listTop, float listBottom, float pitch, float lip) =>
            centerY + CardFace(pitch) / 2f <= listTop + FitTolerance && centerY - CardFace(pitch) / 2f - lip >= listBottom - FitTolerance;

        /// <summary>
        /// Whether a tier row of <paramref name="rowHeight"/> holds an icon and its amount at
        /// <paramref name="amountFontSize"/> on its card (Module 46: the amounts are cream text at the card text size).
        /// </summary>
        public static bool RowFits(float rowHeight, float amountFontSize, float gapFraction) =>
            DailyBoxLayout.StackHeight(rowHeight * IconFraction, amountFontSize, gapFraction) <= CardFace(rowHeight);
    }
}
