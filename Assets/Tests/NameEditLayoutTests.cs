using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 47 third follow-up: the "Your name" dialog's layout at the UiConfig defaults: one even stack gap between the
    /// title plate, the name card (its lip reserved), the button row (its drop reserved) and the bottom padding; the card
    /// across the content; Cancel left and Save right, one gap apart, centred, inside the face; the caret inside the card;
    /// the typed name at least the card text minimum. Unity only (UiConfig); not in the CI list.
    /// </summary>
    public sealed class NameEditLayoutTests
    {
        private const float Epsilon = 0.0005f;

        private UiConfig config;
        private NameEditSizes sizes;
        private NameEditLayout layout;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<UiConfig>();
            sizes = config.NameEditSizes;
            layout = NameEditLayout.From(sizes);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Defaults_FitTheFace()
        {
            Assert.IsTrue(layout.FitsWidth);
            Assert.AreEqual(sizes.Width, layout.Size.x);
            Assert.Less(layout.Height, 2f * Layout.ReferenceHalfHeight);
        }

        [Test]
        public void Stack_EvenGaps()
        {
            var top = layout.Height / 2f;
            var bottom = -layout.Height / 2f;
            var plateBottom = top - sizes.TitlePlateDrop - sizes.TitlePlateHeight / 2f;
            Assert.AreEqual(sizes.Gap, plateBottom - layout.FieldRect.yMax, Epsilon, "plate to card");

            var cardBottom = layout.FieldRect.yMin - sizes.CardLip;
            var buttonTop = layout.ButtonsY + sizes.ButtonSize.y / 2f;
            Assert.AreEqual(sizes.Gap, cardBottom - buttonTop, Epsilon, "card to buttons");

            var buttonBottom = layout.ButtonsY - sizes.ButtonSize.y / 2f - UiLayout.ButtonShadowDrop;
            Assert.AreEqual(sizes.Gap + sizes.Padding.y, buttonBottom - bottom, Epsilon, "one gap and the padding under the buttons");
        }

        [Test]
        public void Card_AcrossTheContent()
        {
            Assert.AreEqual(sizes.ContentWidth, layout.FieldRect.width, Epsilon);
            Assert.AreEqual(0f, layout.FieldRect.center.x, Epsilon);
            Assert.AreEqual(sizes.FieldHeight, layout.FieldRect.height, Epsilon);
        }

        [Test]
        public void Buttons_CancelLeftSaveRight_OneGapApart_InsideTheFace()
        {
            Assert.Less(layout.CancelX, layout.SaveX);
            Assert.AreEqual(-layout.CancelX, layout.SaveX, Epsilon, "centred");
            Assert.AreEqual(sizes.ButtonGap, layout.SaveX - sizes.ButtonSize.x / 2f - (layout.CancelX + sizes.ButtonSize.x / 2f), Epsilon);
            Assert.LessOrEqual(layout.SaveX + sizes.ButtonSize.x / 2f, sizes.ContentWidth / 2f + Epsilon);
        }

        // The caret follows the centred name and never leaves the card's padding, however long the name.
        [Test]
        public void Caret_AfterTheName_InsideTheCard()
        {
            var gap = config.NameCaretGap;
            var width = config.NameCaretWidth;
            var padding = config.NameFieldPadding;
            Assert.AreEqual(2f + gap + width / 2f, layout.CaretX(4f, gap, width, padding), Epsilon);
            Assert.LessOrEqual(layout.CaretX(100f, gap, width, padding) + width / 2f, layout.FieldRect.xMax - padding + Epsilon);
            var maxText = layout.TextMaxWidth(gap, width, padding);
            Assert.LessOrEqual(layout.CaretX(maxText, gap, width, padding) + width / 2f, layout.FieldRect.xMax - padding + Epsilon);
        }

        [Test]
        public void Text_AtLeastTheCardMinimum_LineFitsTheCard()
        {
            Assert.GreaterOrEqual(config.NameFieldFontSize, config.MinCardTextFontSize);
            Assert.LessOrEqual(UiLayout.LineHeight(config.NameFieldFontSize), sizes.FieldHeight);
            Assert.LessOrEqual(UiLayout.LineHeight(config.NameFieldFontSize) * config.NameCaretHeightFraction, sizes.FieldHeight);
        }
    }
}
