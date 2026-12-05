using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the parts of a kit dialog go (Module 41, D75), in dialog-local units around its centre: the face inside the
    /// padding, the title plate on the top edge (Module 45; Module 46 renamed the last Ribbon* names), the close button at
    /// the top right, an icon beside a button's label, the fill inside a bar's track, the card under the loss warning's
    /// lines. Pure functions of UiLayout's and UiConfig's values.
    /// </summary>
    public static class DialogLayout
    {
        /// <summary>The frame's light face: the dialog without its frame, <paramref name="inset"/> thick at the sides (x) and at the top and bottom (y).</summary>
        public static Rect FaceRect(Vector2 size, Vector2 inset) =>
            Rect.MinMaxRect(-size.x / 2f + inset.x, -size.y / 2f + inset.y, size.x / 2f - inset.x, size.y / 2f - inset.y);

        /// <summary>Centre of the close button: at the top right corner, as before the kit (Module 31).</summary>
        public static Vector2 CloseCenter(Vector2 size) =>
            new Vector2(size.x / 2f - UiLayout.PlusButtonSize / 2f, size.y / 2f - UiLayout.PlusButtonSize / 2f);

        /// <summary>The close button's rectangle.</summary>
        public static Rect CloseRect(Vector2 size, float closeSize) => Centered(CloseCenter(size), new Vector2(closeSize, closeSize));

        /// <summary>
        /// Centre of the toy close button's face (Module 45): the panel face's top right corner moved by
        /// <paramref name="offset"/>, so the button straddles the corner as in the draft.
        /// </summary>
        public static Vector2 CloseFaceCenter(Vector2 size, Vector2 offset) => new Vector2(size.x / 2f + offset.x, size.y / 2f + offset.y);

        /// <summary>The right end of the close face on a dialog <paramref name="width"/> wide, from the dialog's centre.</summary>
        public static float CloseRight(float width, float closeWidth, Vector2 offset) => width / 2f + offset.x + closeWidth / 2f;

        /// <summary>Centre of the title plate's face (Module 45): on the panel face's top edge, <paramref name="drop"/> below it.</summary>
        public static Vector2 TitlePlateCenter(Vector2 size, float drop) => new Vector2(0f, size.y / 2f - drop);

        /// <summary>
        /// The widest a title plate's face may be on a dialog of <paramref name="size"/> (Module 45): at most
        /// <paramref name="maxWidth"/>, and <paramref name="gap"/> clear of the close face on both sides (kept on every
        /// dialog, shown close or not, so titles share one width rule, as the ribbon did).
        /// </summary>
        public static float TitlePlateMaxWidth(Vector2 size, float closeWidth, Vector2 closeOffset, float gap, float maxWidth) =>
            Mathf.Max(0f, Mathf.Min(maxWidth, 2f * (CloseFaceCenter(size, closeOffset).x - closeWidth / 2f - gap)));

        /// <summary>
        /// The title plate's face width for a title <paramref name="textWidth"/> wide: the text and
        /// <paramref name="padding"/> on both sides, at least <paramref name="minWidth"/> (the drawn plate), at most
        /// <paramref name="maxWidth"/> (a longer title then shrinks its font).
        /// </summary>
        public static float TitlePlateWidth(float textWidth, float padding, float minWidth, float maxWidth) =>
            Mathf.Min(maxWidth, Mathf.Max(minWidth, textWidth + 2f * padding));

        /// <summary>The font size at which a text <paramref name="width"/> wide at <paramref name="fontSize"/> fits <paramref name="available"/>; never larger than it was.</summary>
        public static float FittedFontSize(float fontSize, float width, float available) =>
            width <= available || width <= 0f ? fontSize : fontSize * Mathf.Max(0f, available) / width;

        /// <summary>The x of an icon left of a label, the two centred together on a button.</summary>
        public static float PairIconX(float textWidth, float iconSize, float gap) => -(textWidth + gap) / 2f;

        /// <summary>The x of the label of such a pair.</summary>
        public static float PairLabelX(float textWidth, float iconSize, float gap) => (iconSize + gap) / 2f;

        /// <summary>The label's room on a button <paramref name="buttonWidth"/> wide, less its padding and an icon with its gap (0 without one).</summary>
        public static float LabelWidth(float buttonWidth, float padding, float iconSize, float gap) =>
            Mathf.Max(0f, buttonWidth - 2f * padding - (iconSize > 0f ? iconSize + gap : 0f));

        /// <summary>
        /// The fill of a bar centred on its track: <paramref name="fraction"/> of the track, inside its rim
        /// (<paramref name="insetFraction"/> of the height on every side). Width 0 when the bar is not filled to one round
        /// end yet, so it keeps its shape.
        /// </summary>
        public static Rect BarFill(Vector2 track, float fraction, float insetFraction)
        {
            var inset = track.y * insetFraction;
            var height = track.y - 2f * inset;
            var reach = track.x * Mathf.Clamp01(fraction);
            var width = Mathf.Min(reach, track.x - inset) - inset;
            return new Rect(-track.x / 2f + inset, -height / 2f, width < height ? 0f : width, height);
        }

        /// <summary>
        /// The x, from the track's centre, that <paramref name="fraction"/> (0..1) reaches on the fill's inner range: from the
        /// fill's left end at 0 to the track face's right edge (inside its rim) at 1 (Module 46 second follow-up: the Win
        /// Streak ticks and labels, so a full bar meets the last label exactly).
        /// </summary>
        public static float BarInnerX(Vector2 track, float fraction, float insetFraction)
        {
            var inset = track.y * insetFraction;
            return -track.x / 2f + inset + (track.x - 2f * inset) * Mathf.Clamp01(fraction);
        }

        /// <summary>
        /// The fraction to give <see cref="BarFill"/> so its fill ends at <see cref="BarInnerX"/> of <paramref name="fraction"/>
        /// (<see cref="BarFill"/> itself measures across the whole track and stops at the rim).
        /// </summary>
        public static float InnerFraction(Vector2 track, float fraction, float insetFraction) =>
            track.x > 0f ? (BarInnerX(track, fraction, insetFraction) + track.x / 2f) / track.x : 0f;

        /// <summary>
        /// Centre of a switch <paramref name="switchWidth"/> wide that starts where a slider of
        /// <paramref name="sliderWidth"/> centred on <paramref name="sliderCenterX"/> starts (Module 41 follow-up: the Sound
        /// switch in the slider column).
        /// </summary>
        public static float SwitchCenterX(float sliderCenterX, float sliderWidth, float switchWidth) =>
            sliderCenterX - sliderWidth / 2f + switchWidth / 2f;

        /// <summary>
        /// Height of a loss row (Module 41 follow-up): the icon with the loss beside it, and the caption under them.
        /// </summary>
        public static float LossRowHeight(in ConfirmSizes sizes) =>
            sizes.IconSize + sizes.CaptionGap + UiLayout.LineHeight(sizes.CaptionFontSize);

        /// <summary>Height of the card that holds <paramref name="rows"/> loss rows (at least one).</summary>
        public static float ConfirmCardHeight(int rows, in ConfirmSizes sizes)
        {
            var count = Mathf.Max(1, rows);
            return 2f * sizes.CardPadding + count * LossRowHeight(sizes) + (count - 1) * sizes.RowGap;
        }

        /// <summary>
        /// Height of a confirm card sized to its content (Module 41 follow-up), with one even gap between the title plate,
        /// the card of <paramref name="rows"/> rows, the buttons and the panel's face: the plate's reach below the top edge,
        /// three gaps, the card, the buttons with their shadow, and the panel's bottom padding.
        /// </summary>
        /// <remarks>Module 45 follow-up: the card's lip under its face is reserved, so the gap under the card is the gap.</remarks>
        public static float ConfirmHeight(int rows, in ConfirmSizes sizes) =>
            sizes.TitlePlateDrop + sizes.TitlePlateHeight / 2f + 3f * sizes.Gap + ConfirmCardHeight(rows, sizes) + sizes.CardLip + sizes.ButtonHeight
            + UiLayout.ButtonShadowDrop + sizes.FrameBottom;

        /// <summary>The card's rectangle on a confirm card <paramref name="height"/> tall, <paramref name="width"/> wide.</summary>
        public static Rect ConfirmCard(int rows, float height, float width, in ConfirmSizes sizes)
        {
            var top = height / 2f - sizes.TitlePlateDrop - sizes.TitlePlateHeight / 2f - sizes.Gap;
            var cardHeight = ConfirmCardHeight(rows, sizes);
            return new Rect(-width / 2f, top - cardHeight, width, cardHeight);
        }

        /// <summary>The top of row <paramref name="index"/> on that card.</summary>
        public static float ConfirmRowTop(int index, int rows, float height, in ConfirmSizes sizes) =>
            ConfirmCard(rows, height, 0f, sizes).yMax - sizes.CardPadding - index * (LossRowHeight(sizes) + sizes.RowGap);

        /// <summary>The button row's centre: a gap under the card's lip.</summary>
        public static float ConfirmButtonsY(int rows, float height, in ConfirmSizes sizes) =>
            ConfirmCard(rows, height, 0f, sizes).yMin - sizes.CardLip - sizes.Gap - sizes.ButtonHeight / 2f;

        /// <summary>The icon's centre in a row whose top is <paramref name="rowTop"/>; the loss sits beside it on this line.</summary>
        public static float LossIconY(float rowTop, in ConfirmSizes sizes) => rowTop - sizes.IconSize / 2f;

        /// <summary>The caption's centre in that row.</summary>
        public static float LossCaptionY(float rowTop, in ConfirmSizes sizes) =>
            rowTop - sizes.IconSize - sizes.CaptionGap - UiLayout.LineHeight(sizes.CaptionFontSize) / 2f;

        /// <summary>
        /// Items of <paramref name="widths"/> in a row ending at <paramref name="right"/>, <paramref name="gap"/> apart,
        /// shrunk together (<paramref name="scale"/>) when wider than <paramref name="available"/> (Module 41 follow-up: an
        /// event card's rewards on its note line). Writes each item's left end into <paramref name="lefts"/>; the first
        /// <paramref name="count"/> are used.
        /// </summary>
        public static void RightAlignedRow(float[] widths, int count, float gap, float right, float available, float[] lefts, out float scale)
        {
            var total = 0f;
            for (var i = 0; i < count; i++)
            {
                total += widths[i] + (i > 0 ? gap : 0f);
            }

            scale = total <= available || total <= 0f ? 1f : Mathf.Max(0f, available) / total;
            var x = right - total * scale;
            for (var i = 0; i < count; i++)
            {
                lefts[i] = x;
                x += (widths[i] + gap) * scale;
            }
        }

        /// <summary>
        /// A dialog sized to its content (Module 41 review fixes): <paramref name="count"/> parts of
        /// <paramref name="heights"/> top to bottom under the title plate, with one even <paramref name="gap"/> between the
        /// plate, every part and the panel's face, as the confirm card does. <paramref name="titlePlateDrop"/> is the plate
        /// face's centre below the top edge plus its lip, <paramref name="titlePlateHeight"/> its face height. Writes each
        /// part's centre (from the dialog's centre) into <paramref name="centers"/> and returns the dialog's height. A button
        /// part's height includes its shadow (<see cref="UiLayout.ButtonShadowDrop"/>).
        /// </summary>
        public static float Stack(float[] heights, int count, float gap, float titlePlateDrop, float titlePlateHeight, float frameBottom, float[] centers)
        {
            var total = titlePlateDrop + titlePlateHeight / 2f + (count + 1) * gap + frameBottom;
            for (var i = 0; i < count; i++)
            {
                total += heights[i];
            }

            var y = total / 2f - titlePlateDrop - titlePlateHeight / 2f - gap;
            for (var i = 0; i < count; i++)
            {
                centers[i] = y - heights[i] / 2f;
                y -= heights[i] + gap;
            }

            return total;
        }

        /// <summary>
        /// Height of a cream card as a stack part (Module 45 follow-up): its face and the lip under it, as a button part
        /// holds its face and the drop under it, so the visible gap under the card is the stack's gap.
        /// </summary>
        public static float CardPart(float faceHeight, float lip) => faceHeight + lip;

        /// <summary>The face centre of a card placed as a stack part whose centre is <paramref name="partCenter"/> (its lip hangs below).</summary>
        public static float CardInStack(float partCenter, float lip) => partCenter + lip / 2f;

        /// <summary>The face centre of a kit button placed as a stack part whose centre is <paramref name="partCenter"/> (the shadow hangs below).</summary>
        public static float ButtonInStack(float partCenter) => partCenter + UiLayout.ButtonShadowDrop / 2f;

        /// <summary>Height of a kit button as a stack part: its face and the shadow under it.</summary>
        public static float ButtonPart(float buttonHeight) => buttonHeight + UiLayout.ButtonShadowDrop;

        /// <summary>
        /// Fits art whose drawn parts cover <paramref name="content"/> into a box of <paramref name="box"/> (Module 41
        /// review fixes: the inside of the intro card's art card): one scale for both axes, so the aspect ratio stays,
        /// the largest that keeps the art within <paramref name="fill"/> of the box on both axes. Wide art fills the
        /// width, tall or square art the height. <paramref name="offset"/> moves the content's centre to the box's centre
        /// (already scaled). Empty content keeps scale 1.
        /// </summary>
        public static void ArtFit(Rect content, Vector2 box, float fill, out float scale, out Vector2 offset)
        {
            var byWidth = content.width > 0f ? box.x * fill / content.width : float.PositiveInfinity;
            var byHeight = content.height > 0f ? box.y * fill / content.height : float.PositiveInfinity;
            scale = Mathf.Min(byWidth, byHeight);
            if (float.IsPositiveInfinity(scale))
            {
                scale = 1f;
            }

            offset = -content.center * scale;
        }

        /// <summary>
        /// The centre x of Next in a page row (Module 41 review fixes: the Credits pages): three fixed slots, Back left,
        /// the page label of <paramref name="labelWidth"/> centred, Next right, <paramref name="gap"/> from the label on
        /// each side. Back is at minus this. The slots stay when Back or Next is hidden.
        /// </summary>
        public static float PageRowButtonX(float buttonWidth, float labelWidth, float gap) => labelWidth / 2f + gap + buttonWidth / 2f;

        /// <summary>The page row's whole width: both buttons, both gaps and the label.</summary>
        public static float PageRowWidth(float buttonWidth, float labelWidth, float gap) => 2f * buttonWidth + 2f * gap + labelWidth;

        private static Rect Centered(Vector2 center, Vector2 size) => new Rect(center - size / 2f, size);
    }

    /// <summary>The sizes a confirm card is laid out with (UiConfig, Module 41 follow-up).</summary>
    public readonly struct ConfirmSizes
    {
        /// <summary>Creates the sizes.</summary>
        public ConfirmSizes(float gap, float titlePlateDrop, float titlePlateHeight, float frameBottom, float buttonHeight, float cardPadding,
            float rowGap, float iconSize, float captionGap, float captionFontSize, float cardLip = 0f)
        {
            CardLip = cardLip;
            Gap = gap;
            TitlePlateDrop = titlePlateDrop;
            TitlePlateHeight = titlePlateHeight;
            FrameBottom = frameBottom;
            ButtonHeight = buttonHeight;
            CardPadding = cardPadding;
            RowGap = rowGap;
            IconSize = iconSize;
            CaptionGap = captionGap;
            CaptionFontSize = captionFontSize;
        }

        /// <summary>The one gap between the title plate, the card, the buttons and the panel's face.</summary>
        public float Gap { get; }

        /// <summary>The card's lip under its face (Module 45 follow-up), reserved above the gap to the buttons.</summary>
        public float CardLip { get; }

        /// <summary>The title plate face's centre below the top edge, plus its lip (Module 46: renamed from RibbonDrop).</summary>
        public float TitlePlateDrop { get; }

        /// <summary>The title plate's face height (Module 46: renamed from RibbonHeight).</summary>
        public float TitlePlateHeight { get; }

        /// <summary>The panel's padding at the bottom.</summary>
        public float FrameBottom { get; }

        /// <summary>The buttons' height (their shadow comes on top).</summary>
        public float ButtonHeight { get; }

        /// <summary>The card's margin around its rows.</summary>
        public float CardPadding { get; }

        /// <summary>The gap between two rows.</summary>
        public float RowGap { get; }

        /// <summary>The row's icon.</summary>
        public float IconSize { get; }

        /// <summary>The gap between the icon and the caption under it.</summary>
        public float CaptionGap { get; }

        /// <summary>The caption's font size.</summary>
        public float CaptionFontSize { get; }
    }
}
