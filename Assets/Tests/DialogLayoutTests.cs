using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 41 (D75), Module 45 (D80): the parts of a toy dialog. The title plate on the panel's top edge and clear of the
    /// close button on every dialog size, the close straddling the corner and inside the screen, the first and last rows
    /// clear of the plate and the panel's padding, an icon beside a button's label, a fill inside its track, the settings
    /// rows, the loss warning's card. Sizes are UiConfig's defaults.
    /// </summary>
    public sealed class DialogLayoutTests
    {
        private const float Epsilon = 1e-4f;
        private const float CloseWidth = 1.467f;
        private const float SideGap = 0.3f;
        private const float MaxPlate = 11f;
        private const float MinPlate = 6f;
        private const float PlateHeight = 1.467f;
        private const float PlateDrop = 0f;
        private const float PlatePadding = 0.5f;
        private const float PlateLip = 0.167f;
        private const float CardLip = 0.1f;
        private const float BarInset = 0.12f;
        private const float IconSize = 1.1f;
        private const float IconGap = 0.3f;
        private const float Padding = 0.55f;
        private const float RowIcon = 1f;
        private static readonly Vector2 CloseOffset = new Vector2(-0.3f, -0.25f);
        private static readonly Vector2 Inset = new Vector2(0.6f, 0.6f);
        private static readonly Vector2 Button = new Vector2(5.6f, 2.133f);

        private static Vector2[] Sizes => new[]
        {
            UiLayout.PausePanelSize, UiLayout.CreditsSize, UiLayout.PurchaseSize, UiLayout.CoinCardSize, UiLayout.NoticeSize, UiLayout.WinScreenSize,
            UiLayout.ContinueOfferSize, UiLayout.LossWarningSize, UiLayout.DefeatedSize, UiLayout.HeartRefillSize, UiLayout.ResultPanelSize,
            new Vector2(13f, 15f), new Vector2(16f, 20f), new Vector2(17f, 26f), new Vector2(16f, 13f)
        };

        private static float PlateMax(Vector2 size) => DialogLayout.TitlePlateMaxWidth(size, CloseWidth, CloseOffset, SideGap, MaxPlate);

        // The plate's face as wide as it gets on a dialog of size.
        private static Rect Plate(Vector2 size)
        {
            var center = DialogLayout.TitlePlateCenter(size, PlateDrop);
            var width = PlateMax(size);
            return new Rect(center.x - width / 2f, center.y - PlateHeight / 2f, width, PlateHeight);
        }

        private static Rect Close(Vector2 size)
        {
            var center = DialogLayout.CloseFaceCenter(size, CloseOffset);
            return new Rect(center.x - CloseWidth / 2f, center.y - CloseWidth / 2f, CloseWidth, CloseWidth);
        }

        // D80: the plate's face is centred on the panel's top edge, straddling it, never wider than the dialog.
        [Test]
        public void TitlePlate_EverySize_CentredOnTheTopEdge()
        {
            foreach (var size in Sizes)
            {
                var plate = Plate(size);
                Assert.AreEqual(0f, plate.center.x, Epsilon, size.ToString());
                Assert.AreEqual(size.y / 2f - PlateDrop, plate.center.y, Epsilon, size + ": on the edge");
                Assert.Greater(plate.yMax, size.y / 2f, size + ": above the edge");
                Assert.Less(plate.yMin, size.y / 2f, size + ": and below it");
                Assert.LessOrEqual(plate.xMax, size.x / 2f, size + ": no wider than the dialog");
                Assert.LessOrEqual(plate.width, MaxPlate, size.ToString());
            }
        }

        [Test]
        public void TitlePlate_EverySize_ClearOfTheCloseByTheGapAndAtLeastTheDrawnPlate()
        {
            foreach (var size in Sizes)
            {
                Assert.GreaterOrEqual(Close(size).xMin - Plate(size).xMax, SideGap - Epsilon, size.ToString());
                Assert.GreaterOrEqual(PlateMax(size), MinPlate, size + ": room for the drawn plate");
            }
        }

        [TestCase(2f, 6f)]
        [TestCase(5f, 6f)]
        [TestCase(7f, 8f)]
        [TestCase(20f, 11f)]
        public void TitlePlateWidth_TextAndPadding_BetweenTheDrawnPlateAndTheMax(float text, float expected)
        {
            Assert.AreEqual(expected, DialogLayout.TitlePlateWidth(text, PlatePadding, MinPlate, MaxPlate), Epsilon);
        }

        // D80: the close's face straddles the top right corner and stays inside the 18-unit screen on the widest dialog.
        [Test]
        public void CloseFace_EverySize_StraddlesTheCornerInsideTheScreen()
        {
            foreach (var size in Sizes)
            {
                var close = Close(size);
                Assert.Greater(close.xMax, size.x / 2f, size + ": past the right edge");
                Assert.Less(close.xMin, size.x / 2f, size + ": and inside it");
                Assert.Greater(close.yMax, size.y / 2f, size + ": above the top edge");
                Assert.Less(close.yMin, size.y / 2f, size + ": and below it");
                Assert.LessOrEqual(DialogLayout.CloseRight(size.x, CloseWidth, CloseOffset), Layout.ReferenceHalfWidth, size + ": on screen");
                Assert.AreEqual(close.xMax, DialogLayout.CloseRight(size.x, CloseWidth, CloseOffset), Epsilon);
            }
        }

        [Test]
        public void FaceRect_PaddingOnEverySide()
        {
            var face = DialogLayout.FaceRect(new Vector2(14f, 10f), Inset);

            Assert.AreEqual(14f - 2f * Inset.x, face.width, Epsilon);
            Assert.AreEqual(10f - 2f * Inset.y, face.height, Epsilon);
            Assert.AreEqual(Vector2.zero, face.center);
        }

        // Rows as the views place them: (dialog, the top of its first row, the bottom of its last).
        [Test]
        public void FirstAndLastRows_ClearOfTheTitlePlateAndThePadding()
        {
            // Module 45 follow-up: the notes at 34 px, the panel lines at 40 px, the headlines at 56 px; "Defeated" 0.3 higher.
            var note = UiLayout.LineHeight(NoteFont) / 2f;
            var button = Button.y / 2f;
            AssertRows("heart refill", UiLayout.HeartRefillSize, 3.9f, -4.6f - note);
            AssertRows("purchase", UiLayout.PurchaseSize, 5.55f, -6.35f - note);
            AssertRows("continue", UiLayout.ContinueOfferSize, 5.9f, -6.9f - note);
            AssertRows("defeated", UiLayout.DefeatedSize, FixedDialogRows.Defeated.SubtitleY + UiLayout.LineHeight(HeadlineFont) / 2f,
                -4.2f - button - UiLayout.ButtonShadowDrop);
            AssertRows("notice", UiLayout.NoticeSize, FixedDialogRows.Notice.LineY + UiLayout.LineHeight(PanelLineFont) / 2f,
                -2.2f - button - UiLayout.ButtonShadowDrop);
            AssertRows("result overlay", UiLayout.ResultPanelSize, 0f, -UiLayout.ResultPanelSize.y / 2f + UiLayout.DialogButtonInset - button - UiLayout.ButtonShadowDrop);
            AssertRows("daily", new Vector2(16f, 20f), 20f * 0.085f + 2.5f + 2.3f, -8.2f - UiLayout.LineHeight(UiLayout.DialogNoteFontSize) / 2f);
            AssertRows("rewards", new Vector2(16f, 13f), 13f * 0.19f + UiLayout.LineHeight(PanelLineFont) / 2f,
                -13f * 0.315f - button - UiLayout.ButtonShadowDrop);
            var win = UiLayout.WinScreenSize;
            AssertRows("win", win, EventCardLayout.SubtitleY(win.y) + UiLayout.LineHeight(HeadlineFont) / 2f,
                EventCardLayout.ButtonsY(win.y) - button - UiLayout.ButtonShadowDrop);
        }

        private const float HeadlineFont = 9.33f;
        private const float PanelLineFont = 6.67f;
        private const float NoteFont = 5.67f;

        private static void AssertRows(string name, Vector2 size, float top, float bottom)
        {
            Assert.Less(top, Plate(size).yMin - PlateLip, name + ": the first row under the title plate's lip");
            Assert.Greater(bottom, DialogLayout.FaceRect(size, Inset).yMin, name + ": the last row above the panel's padding");
        }

        [Test]
        public void FittedFontSize_FitsKept_WiderShrinksToFit()
        {
            Assert.AreEqual(9f, DialogLayout.FittedFontSize(9f, 5f, 6f), Epsilon);
            Assert.AreEqual(9f, DialogLayout.FittedFontSize(9f, 0f, 6f), Epsilon, "no text");
            Assert.AreEqual(4.5f, DialogLayout.FittedFontSize(9f, 12f, 6f), Epsilon);
        }

        [TestCase(1f)]
        [TestCase(3.4f)]
        public void Pair_IconAndLabel_CentredTogetherWithTheGap(float textWidth)
        {
            var iconX = DialogLayout.PairIconX(textWidth, IconSize, IconGap);
            var labelX = DialogLayout.PairLabelX(textWidth, IconSize, IconGap);

            Assert.AreEqual(IconGap, labelX - textWidth / 2f - (iconX + IconSize / 2f), Epsilon, "the gap between them");
            Assert.AreEqual(0f, iconX - IconSize / 2f + labelX + textWidth / 2f, Epsilon, "centred together");
        }

        [Test]
        public void LabelWidth_PaddingAndIconTakeTheirRoom()
        {
            var plain = DialogLayout.LabelWidth(UiLayout.DialogButtonSize.x, Padding, 0f, IconGap);
            var withIcon = DialogLayout.LabelWidth(UiLayout.DialogButtonSize.x, Padding, IconSize, IconGap);

            Assert.AreEqual(UiLayout.DialogButtonSize.x - 2f * Padding, plain, Epsilon);
            Assert.AreEqual(plain - IconSize - IconGap, withIcon, Epsilon);

            // A fitted pair stays inside the button.
            var left = DialogLayout.PairIconX(withIcon, IconSize, IconGap) - IconSize / 2f;
            Assert.GreaterOrEqual(left, -UiLayout.DialogButtonSize.x / 2f + Padding - Epsilon);
        }

        // Two buttons side by side, as on the result dialogs, never touch and stay inside the face.
        [Test]
        public void ButtonRow_TwoButtons_ApartAndInsideTheFace()
        {
            Assert.Greater(UiLayout.DialogButtonSpacing, UiLayout.DialogButtonSize.x);
            var reach = UiLayout.DialogButtonSpacing / 2f + UiLayout.DialogButtonSize.x / 2f;
            Assert.Less(reach, DialogLayout.FaceRect(UiLayout.HeartRefillSize, Inset).xMax, "the narrowest dialog with a button row");
        }

        [TestCase(0f)]
        [TestCase(0.05f)]
        public void BarFill_LessThanOneRoundEnd_Empty(float fraction)
        {
            Assert.AreEqual(0f, DialogLayout.BarFill(new Vector2(7f, 0.8f), fraction, BarInset).width);
        }

        [TestCase(0.3f)]
        [TestCase(0.75f)]
        [TestCase(1f)]
        public void BarFill_InsideTheTracksRim_LeftAligned(float fraction)
        {
            var track = new Vector2(7f, 0.8f);
            var rim = track.y * BarInset;

            var fill = DialogLayout.BarFill(track, fraction, BarInset);

            Assert.AreEqual(-track.x / 2f + rim, fill.xMin, Epsilon);
            Assert.AreEqual(track.y - 2f * rim, fill.height, Epsilon);
            Assert.AreEqual(0f, fill.center.y, Epsilon);
            Assert.LessOrEqual(fill.xMax, track.x / 2f - rim + Epsilon, "inside the rim");
            Assert.AreEqual(Mathf.Min(track.x * fraction, track.x - rim), fill.xMax + track.x / 2f, Epsilon, "reaches the value");
        }

        [Test]
        public void BarFill_FractionOutOfRange_Clamped()
        {
            var track = new Vector2(7f, 0.8f);

            Assert.AreEqual(DialogLayout.BarFill(track, 1f, BarInset), DialogLayout.BarFill(track, 3f, BarInset));
            Assert.AreEqual(0f, DialogLayout.BarFill(track, -1f, BarInset).width);
        }

        // A settings row: the navy icon (Module 45, no disc), the label and the slider with its knob, left to right on the card.
        [Test]
        public void SettingsRow_IconLabelAndSlider_InOrderOnTheCard()
        {
            var card = UiLayout.RowsCardSize.x / 2f;
            var sliderLeft = UiLayout.RowControlX - UiLayout.SliderWidth / 2f - UiLayout.SliderKnobSize / 2f;

            Assert.Greater(UiLayout.RowIconX - RowIcon / 2f, -card, "the icon on the card");
            Assert.LessOrEqual(UiLayout.RowIconX + RowIcon / 2f, UiLayout.RowLabelLeft, "the label right of the icon");
            Assert.LessOrEqual(UiLayout.RowLabelLeft + UiLayout.RowLabelWidth, sliderLeft, "the slider right of the label");
            Assert.Less(UiLayout.RowControlX + UiLayout.SliderWidth / 2f + UiLayout.SliderKnobSize / 2f, card, "the knob on the card");
            Assert.Less(card, DialogLayout.FaceRect(UiLayout.PausePanelSize, Inset).xMax, "the card inside the panel's padding");
        }

        // Module 45: the slider's knob face sits on the track's ends at 0 and 1 and at its middle at 0.5.
        [TestCase(0f, -0.5f)]
        [TestCase(0.5f, 0f)]
        [TestCase(1f, 0.5f)]
        [TestCase(2f, 0.5f)]
        public void SliderKnobX_ValueAlongTheTrack(float value, float fractionOfWidth)
        {
            Assert.AreEqual(fractionOfWidth * UiLayout.SliderWidth, UiSlider.KnobXOf(value), Epsilon);
        }

        private static readonly Vector2 SwitchSize = new Vector2(2.6f, 0.9f);

        // Module 41 review fixes: one even gap between the title plate, every part and the panel's face (Module 46: the
        // Ribbon names became TitlePlate).
        [Test]
        public void Stack_EvenGapsBetweenTitlePlatePartsAndFrame()
        {
            const float Gap = 0.6f;
            const float Drop = 0.4f;
            const float Plate = 2.4f;
            const float Bottom = 0.78f;
            var heights = new[] { 1.3f, 5.6f, 2.32f };
            var centers = new float[3];

            var height = DialogLayout.Stack(heights, 3, Gap, Drop, Plate, Bottom, centers);

            Assert.AreEqual(Drop + Plate / 2f + 4f * Gap + 1.3f + 5.6f + 2.32f + Bottom, height, Epsilon);
            Assert.AreEqual(height / 2f - Drop - Plate / 2f - Gap, centers[0] + heights[0] / 2f, Epsilon, "a gap under the title plate");
            Assert.AreEqual(Gap, centers[0] - heights[0] / 2f - (centers[1] + heights[1] / 2f), Epsilon, "a gap between parts");
            Assert.AreEqual(Gap, centers[1] - heights[1] / 2f - (centers[2] + heights[2] / 2f), Epsilon);
            Assert.AreEqual(-height / 2f + Bottom + Gap, centers[2] - heights[2] / 2f, Epsilon, "a gap over the frame's face");
        }

        // Module 45 follow-up: an intro card's stack at the larger text (a 56 px title, the picture card with its lip, a
        // wrapped 40 px line, "1 free", the button): every visible gap, between drawn edges, is the one gap.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Stack_IntroWithLargerTextAndLips_OneEvenVisibleGap(int lineCount)
        {
            const float Gap = 0.6f;
            const float CardFace = 5.6f;
            var title = UiLayout.LineHeight(HeadlineFont);
            var line = lineCount * UiLayout.LineHeight(PanelLineFont);
            var free = UiLayout.LineHeight(PanelLineFont);
            var heights = new[] { title, DialogLayout.CardPart(CardFace, CardLip), line, free, DialogLayout.ButtonPart(Button.y) };
            var centers = new float[heights.Length];

            var height = DialogLayout.Stack(heights, heights.Length, Gap, PlateDrop + PlateLip, PlateHeight, Inset.y, centers);

            var cardFaceCenter = DialogLayout.CardInStack(centers[1], CardLip);
            var button = DialogLayout.ButtonInStack(centers[4]);
            var plateDrawnBottom = height / 2f - PlateDrop - PlateHeight / 2f - PlateLip;
            Assert.AreEqual(Gap, plateDrawnBottom - (centers[0] + title / 2f), Epsilon, "the plate's lip to the title");
            Assert.AreEqual(Gap, centers[0] - title / 2f - (cardFaceCenter + CardFace / 2f), Epsilon, "the title to the card's face");
            Assert.AreEqual(Gap, cardFaceCenter - CardFace / 2f - CardLip - (centers[2] + line / 2f), Epsilon, "the card's lip to the line");
            Assert.AreEqual(Gap, centers[2] - line / 2f - (centers[3] + free / 2f), Epsilon, "the line to \"1 free\"");
            Assert.AreEqual(Gap, centers[3] - free / 2f - (button + Button.y / 2f), Epsilon, "\"1 free\" to the button");
            Assert.AreEqual(Gap, button - Button.y / 2f - UiLayout.ButtonShadowDrop - (-height / 2f + Inset.y), Epsilon, "the button's lip to the padding");
        }

        [Test]
        public void CardPartAndCardInStack_FaceAtThePartsTopLipBelow()
        {
            var part = DialogLayout.CardPart(4f, CardLip);
            var face = DialogLayout.CardInStack(0f, CardLip);

            Assert.AreEqual(4f + CardLip, part, Epsilon);
            Assert.AreEqual(part / 2f, face + 2f, Epsilon, "the face's top on the part's top");
            Assert.AreEqual(-part / 2f, face - 2f - CardLip, Epsilon, "the lip's bottom on the part's bottom");
        }

        [Test]
        public void Stack_FewerParts_Shorter()
        {
            var heights = new[] { 2f, 2f, 2f };
            var centers = new float[3];

            Assert.Less(DialogLayout.Stack(heights, 2, 0.6f, 0.4f, 2.4f, 0.78f, centers),
                DialogLayout.Stack(heights, 3, 0.6f, 0.4f, 2.4f, 0.78f, centers));
        }

        [Test]
        public void ButtonInStack_FaceAboveItsShadow()
        {
            var part = DialogLayout.ButtonPart(2.2f);

            Assert.AreEqual(2.2f + UiLayout.ButtonShadowDrop, part, Epsilon);
            Assert.AreEqual(part / 2f, DialogLayout.ButtonInStack(0f) + 2.2f / 2f, Epsilon, "the face's top on the part's top");
        }

        // Module 41 review fixes: the art fits the art card's inside (10 x 5 here): wide art fills its width, tall or square
        // art its height, the aspect ratio stays.
        [TestCase(4f, 1f, 9f / 4f, true)]
        [TestCase(8f, 0.5f, 9f / 8f, true)]
        [TestCase(1f, 3f, 4.5f / 3f, false)]
        [TestCase(2f, 2f, 4.5f / 2f, false)]
        public void ArtFit_FillsTheLimitingSide(float width, float height, float expected, bool isWidthLimited)
        {
            var box = new Vector2(10f, 5f);
            DialogLayout.ArtFit(new Rect(1f, -0.5f, width, height), box, 0.9f, out var scale, out var offset);

            Assert.AreEqual(expected, scale, Epsilon);
            if (isWidthLimited)
            {
                Assert.AreEqual(9f, width * scale, Epsilon, "fills 0.9 of the width");
                Assert.LessOrEqual(height * scale, 4.5f + Epsilon);
            }
            else
            {
                Assert.AreEqual(4.5f, height * scale, Epsilon, "fills 0.9 of the height");
                Assert.LessOrEqual(width * scale, 9f + Epsilon);
            }

            var center = new Vector2(1f + width / 2f, -0.5f + height / 2f);
            Assert.Less((center * scale + offset).magnitude, Epsilon, "centred in the box");
        }

        // Module 41 review fixes: the Credits page row's three slots never overlap and fit the page's face.
        [Test]
        public void PageRow_LabelClearOfBothButtons_RowInsideTheFace()
        {
            const float Label = 2.6f;
            const float Gap = 0.4f;
            var button = Button;
            var x = DialogLayout.PageRowButtonX(button.x, Label, Gap);

            var label = new Rect(-Label / 2f, -0.5f, Label, 1f);
            var back = new Rect(-x - button.x / 2f, -button.y / 2f, button.x, button.y);
            var next = new Rect(x - button.x / 2f, -button.y / 2f, button.x, button.y);
            Assert.IsFalse(label.Overlaps(back), "Back left of the label");
            Assert.IsFalse(label.Overlaps(next), "Next right of the label");
            Assert.AreEqual(Gap, next.xMin - label.xMax, Epsilon);
            Assert.AreEqual(Gap, label.xMin - back.xMax, Epsilon);
            Assert.AreEqual(DialogLayout.PageRowWidth(button.x, Label, Gap), next.xMax - back.xMin, Epsilon);
            Assert.LessOrEqual(next.xMax, DialogLayout.FaceRect(UiLayout.CreditsSize, Inset).xMax, "inside the frame");
        }

        [Test]
        public void ArtFit_Empty_ScaleOne()
        {
            DialogLayout.ArtFit(new Rect(0f, 0f, 0f, 0f), new Vector2(10f, 5f), 0.9f, out var scale, out _);

            Assert.AreEqual(1f, scale);
        }

        // Module 41 follow-up: the Sound switch starts where the sliders start, so the three controls share one column.
        [Test]
        public void SwitchCenterX_LeftEndOnTheSlidersLeftEnd()
        {
            var x = DialogLayout.SwitchCenterX(UiLayout.RowControlX, UiLayout.SliderWidth, SwitchSize.x);

            Assert.AreEqual(UiLayout.RowControlX - UiLayout.SliderWidth / 2f, x - SwitchSize.x / 2f, Epsilon);
            Assert.Less(x + SwitchSize.x / 2f, UiLayout.RowControlX + UiLayout.SliderWidth / 2f);
        }

        // The sizes of UiConfig's defaults for a confirm card (Module 45: the title plate's reach and the panel's padding).
        // Module 45 follow-up: the stack starts under the plate's lip, the card's lip is reserved under it, captions 38 px.
        private static ConfirmSizes Confirm => new ConfirmSizes(0.6f, PlateDrop + PlateLip, PlateHeight, Inset.y, Button.y, 0.3f, 0.4f, 2.2f, 0.15f, 6.33f,
            CardLip);

        // Module 41 follow-up: one even gap between the ribbon, the card, the buttons and the frame, for any number of rows.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(UiLayout.MaxLossLines)]
        public void Confirm_EvenGapsAroundTheCardAndTheButtons(int rows)
        {
            var sizes = Confirm;
            var height = DialogLayout.ConfirmHeight(rows, sizes);
            var card = DialogLayout.ConfirmCard(rows, height, 12f, sizes);
            var buttons = DialogLayout.ConfirmButtonsY(rows, height, sizes);
            // Module 45 follow-up: every gap is measured between drawn edges, the plate's and the card's lips included.
            var plateDrawnBottom = height / 2f - PlateDrop - PlateHeight / 2f - PlateLip;
            var buttonsTop = buttons + sizes.ButtonHeight / 2f;
            var buttonsBottom = buttons - sizes.ButtonHeight / 2f - UiLayout.ButtonShadowDrop;
            var face = -height / 2f + sizes.FrameBottom;

            Assert.AreEqual(sizes.Gap, plateDrawnBottom - card.yMax, Epsilon, "the plate's lip to the card");
            Assert.AreEqual(sizes.Gap, card.yMin - CardLip - buttonsTop, Epsilon, "the card's lip to the buttons");
            Assert.AreEqual(sizes.Gap, buttonsBottom - face, Epsilon, "buttons to frame");
            Assert.AreEqual(0f, card.center.x, Epsilon);
        }

        [Test]
        public void ConfirmHeight_GrowsByOneRowAndGapPerRow()
        {
            var sizes = Confirm;
            var one = DialogLayout.ConfirmHeight(1, sizes);

            Assert.AreEqual(DialogLayout.LossRowHeight(sizes) + sizes.RowGap, DialogLayout.ConfirmHeight(2, sizes) - one, Epsilon);
            Assert.AreEqual(one, DialogLayout.ConfirmHeight(0, sizes), Epsilon, "an empty card keeps one row's room");
            Assert.Less(one, UiLayout.LossWarningSize.y, "shorter than the fixed card it replaces");
        }

        // Each row's icon and caption lie inside the card, rows apart, in order.
        [TestCase(1)]
        [TestCase(3)]
        public void ConfirmRows_InsideTheCard_InOrder(int rows)
        {
            var sizes = Confirm;
            var height = DialogLayout.ConfirmHeight(rows, sizes);
            var card = DialogLayout.ConfirmCard(rows, height, 12f, sizes);
            var captionHalf = UiLayout.LineHeight(sizes.CaptionFontSize) / 2f;
            var previousBottom = card.yMax;
            for (var i = 0; i < rows; i++)
            {
                var top = DialogLayout.ConfirmRowTop(i, rows, height, sizes);
                var icon = DialogLayout.LossIconY(top, sizes);
                var caption = DialogLayout.LossCaptionY(top, sizes);
                Assert.LessOrEqual(top, previousBottom + Epsilon, $"row {i} under the one before");
                Assert.LessOrEqual(icon + sizes.IconSize / 2f, top + Epsilon, $"row {i}'s icon");
                Assert.Less(caption + captionHalf, icon - sizes.IconSize / 2f, $"row {i}'s caption under its icon");
                previousBottom = caption - captionHalf;
            }

            Assert.GreaterOrEqual(previousBottom, card.yMin + sizes.CardPadding - Epsilon, "the last caption inside the card");
        }

        // Module 41 follow-up: an event card's rewards end at the right edge, in order, shrunk together only when they must.
        [Test]
        public void RightAlignedRow_FitsUnscaled_EndsAtTheRight()
        {
            var widths = new[] { 2f, 1.5f, 0f };
            var lefts = new float[3];

            DialogLayout.RightAlignedRow(widths, 2, 0.3f, 6f, 10f, lefts, out var scale);

            Assert.AreEqual(1f, scale);
            Assert.AreEqual(6f, lefts[1] + widths[1], Epsilon, "the last ends at the right");
            Assert.AreEqual(0.3f, lefts[1] - (lefts[0] + widths[0]), Epsilon, "the gap");
        }

        [Test]
        public void RightAlignedRow_TooWide_ShrunkToTheRoom()
        {
            var widths = new[] { 3f, 3f, 3f };
            var lefts = new float[3];

            DialogLayout.RightAlignedRow(widths, 3, 0.5f, 6f, 5f, lefts, out var scale);

            Assert.AreEqual(5f / 10f, scale, Epsilon);
            Assert.AreEqual(1f, lefts[0], Epsilon, "the row starts at the room's left end");
            Assert.AreEqual(6f, lefts[2] + widths[2] * scale, Epsilon);
        }
    }
}
