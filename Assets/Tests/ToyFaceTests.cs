using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 43 (D78): a toy part's face is its image minus the shadow room on every side and minus the lip; layout
    /// places and sizes the face, so the baked shadow and lip never count. Sizes are toy_kit.py's.
    /// </summary>
    public sealed class ToyFaceTests
    {
        private const float Epsilon = 1e-4f;
        private const float PixelsPerUnit = 60f;

        // toy_node_*: 200 x 188 face, 28 px room, 12 px lip, 256 x 256 image.
        private static readonly ToyFace Node = new ToyFace(256, 256, 28, 12);

        // toy_plate_navy: no shadow, 6 px room, 4 px lip, 124 x 46 face.
        private static readonly ToyFace Plate = new ToyFace(136, 62, 6, 4);

        // toy_button_yellow: 500 x 128 face, 28 px room, 14 px lip.
        private static readonly ToyFace Play = new ToyFace(556, 198, 28, 14);

        // toy_path_gold: no room, no lip.
        private static readonly ToyFace Path = new ToyFace(54, 64, 0, 0);

        [Test]
        public void Rect_ShadowedPart_ExcludesTheRoomAndTheLip()
        {
            Assert.AreEqual(new Rect(28f, 40f, 200f, 188f), Node.Rect);
            Assert.AreEqual(new Rect(28f, 42f, 500f, 128f), Play.Rect);
        }

        [Test]
        public void Rect_UnshadowedPart_ExcludesItsSmallRoomAndLip()
        {
            Assert.AreEqual(new Rect(6f, 10f, 124f, 46f), Plate.Rect);
        }

        // Module 45 (D80): toy_panel_*: 440 x 400 face, 28 px room, 14 px lip, border 86, 100, 86, 86; toy_card_cream:
        // 300 x 200 face, 7 px room, 6 px lip, border 44, 50, 44, 44.
        private static readonly ToyFace Panel = new ToyFace(496, 470, 28, 14);
        private static readonly Vector4 PanelBorder = new Vector4(86f, 100f, 86f, 86f);
        private static readonly ToyFace Card = new ToyFace(314, 220, 7, 6);
        private static readonly Vector4 CardBorder = new Vector4(44f, 50f, 44f, 44f);

        [Test]
        public void Rect_DialogParts_ExcludeTheRoomAndTheLip()
        {
            Assert.AreEqual(new Rect(28f, 42f, 440f, 400f), Panel.Rect);
            Assert.AreEqual(new Rect(7f, 13f, 300f, 200f), Card.Rect);
            Assert.AreEqual(new Rect(28f, 36f, 88f, 84f), new ToyFace(144, 148, 28, 8).Rect, "the close");
            Assert.AreEqual(new Rect(7f, 11f, 56f, 56f), new ToyFace(70, 74, 7, 4).Rect, "the knob");
            Assert.AreEqual(new Rect(6f, 6f, 300f, 34f), new ToyFace(312, 46, 6, 0).Rect, "the track");
        }

        // The panel at its drawn scale: only the middle stretches, the room on every side and the lip below stay.
        [Test]
        public void StretchBoth_DialogSize_FaceIsTheSizeRoomAndLipOutside()
        {
            var face = new Vector2(15f, 21f);
            var placement = Panel.StretchBoth(face, PixelsPerUnit, 1f, PanelBorder);

            Assert.AreEqual(1f, placement.Scale, Epsilon, "drawn 1:1");
            Assert.AreEqual(face.x + 2f * 28f / PixelsPerUnit, placement.Size.x, Epsilon);
            Assert.AreEqual(face.y + (2f * 28f + 14f) / PixelsPerUnit, placement.Size.y, Epsilon);
            Assert.AreEqual(new Vector2(0f, -7f / PixelsPerUnit), placement.Offset, "half the lip down");
        }

        [TestCase(0.5f)]
        [TestCase(2f)]
        public void StretchBoth_OtherScale_FaceStillTheSize(float scale)
        {
            var face = new Vector2(12f, 8f);
            var placement = Card.StretchBoth(face, PixelsPerUnit, scale, CardBorder);

            Assert.AreEqual(scale, placement.Scale, Epsilon);
            Assert.AreEqual(face.x, (placement.Size.x - 2f * 7f / PixelsPerUnit) * placement.Scale, Epsilon);
            Assert.AreEqual(face.y, (placement.Size.y - (2f * 7f + 6f) / PixelsPerUnit) * placement.Scale, Epsilon);
            Assert.AreEqual(-3f / PixelsPerUnit * scale, placement.Offset.y, Epsilon);
        }

        // A face smaller than the fixed corners allow: the scale drops so the slices meet, never overlap.
        [Test]
        public void StretchBoth_FaceBelowTheCorners_ScaleDropsToFit()
        {
            // The card's fixed height: 50 + 44 - 2 * 7 - 6 = 74 px; a face 37 px tall needs half the scale.
            var face = new Vector2(5f, 37f / PixelsPerUnit);
            var placement = Card.StretchBoth(face, PixelsPerUnit, 1f, CardBorder);

            Assert.AreEqual(0.5f, placement.Scale, Epsilon);
            Assert.AreEqual(face.y, (placement.Size.y - 20f / PixelsPerUnit) * placement.Scale, Epsilon, "the face still the size");
            Assert.GreaterOrEqual(placement.Size.y + Epsilon, (CardBorder.y + CardBorder.w) / PixelsPerUnit, "the slices do not overlap");
        }

        [Test]
        public void IsSlicedBothWays_TopOrBottomBorder()
        {
            Assert.IsTrue(ToyFace.IsSlicedBothWays(PanelBorder));
            Assert.IsTrue(ToyFace.IsSlicedBothWays(CardBorder));
            Assert.IsFalse(ToyFace.IsSlicedBothWays(new Vector4(80f, 0f, 80f, 0f)), "the buttons stretch across only");
            Assert.IsFalse(ToyFace.IsSlicedBothWays(Vector4.zero));
        }

        [Test]
        public void Rect_NoRoom_IsTheWholeImage()
        {
            Assert.AreEqual(new Rect(0f, 0f, 54f, 64f), Path.Rect);
            Assert.AreEqual(Vector2.zero, Path.ImageOffset);
        }

        [Test]
        public void Fits_RoomOrLipTooLarge_FalseWithAnError()
        {
            Assert.IsTrue(Node.Fits);
            Assert.IsNull(Node.Error);
            Assert.IsFalse(new ToyFace(56, 256, 28, 12).Fits, "no width left");
            Assert.IsFalse(new ToyFace(256, 68, 28, 12).Fits, "no height left");
            Assert.IsFalse(new ToyFace(256, 256, -1, 0).Fits);
            StringAssert.Contains("no face", new ToyFace(56, 256, 28, 12).Error);
        }

        // The image's centre is half the lip below the face's centre.
        [Test]
        public void ImageOffset_HalfTheLipDown()
        {
            Assert.AreEqual(new Vector2(0f, -6f), Node.ImageOffset);
            var faceCenter = Node.Rect.center;
            Assert.AreEqual(new Vector2(128f, 128f), faceCenter + Node.ImageOffset);
        }

        // Module 43 defaults: a 164 px node face at 60 px per unit; the image keeps its aspect.
        [Test]
        public void Fit_FaceWidthInWorldUnits()
        {
            var placement = Node.Fit(164f / PixelsPerUnit, PixelsPerUnit);

            Assert.AreEqual(0.82f, placement.Scale, Epsilon);
            Assert.AreEqual(164f / PixelsPerUnit, Node.WorldSize(placement.Scale, PixelsPerUnit).x, Epsilon);
            Assert.AreEqual(188f * 0.82f / PixelsPerUnit, Node.WorldSize(placement.Scale, PixelsPerUnit).y, Epsilon);
            Assert.AreEqual(-6f * 0.82f / PixelsPerUnit, placement.Offset.y, Epsilon, "the image sits half the lip down");
            Assert.AreEqual(new Vector2(256f, 256f) / PixelsPerUnit, placement.Size);
        }

        // At the drawn size the scale is 1: the parts draw 1:1 at the capture size.
        [Test]
        public void Fit_DrawnSize_ScaleOne()
        {
            Assert.AreEqual(1f, Node.Fit(200f / PixelsPerUnit, PixelsPerUnit).Scale, Epsilon);
        }

        // A sliced part keeps the drawn height and stretches only across: the face gets the wanted width, the room stays.
        [Test]
        public void Stretch_HeightAsDrawn_OnlyTheWidthGrows()
        {
            var face = new Vector2(700f, 128f) / PixelsPerUnit;

            var placement = Play.Stretch(face, PixelsPerUnit);

            Assert.AreEqual(1f, placement.Scale, Epsilon, "the drawn height");
            Assert.AreEqual(198f / PixelsPerUnit, placement.Size.y, Epsilon, "the whole image tall");
            Assert.AreEqual((700f + 2f * 28f) / PixelsPerUnit, placement.Size.x, Epsilon, "the face plus the room on both sides");
            Assert.AreEqual(-7f / PixelsPerUnit, placement.Offset.y, Epsilon);
        }

        [Test]
        public void Stretch_SmallerHeight_ScalesUniformlyAndKeepsTheFaceWidth()
        {
            var face = new Vector2(3f, 0.5f);

            var placement = Plate.Stretch(face, PixelsPerUnit);

            Assert.AreEqual(0.5f * PixelsPerUnit / 46f, placement.Scale, Epsilon);
            var faceWidth = (placement.Size.x - 2f * 6f / PixelsPerUnit) * placement.Scale;
            Assert.AreEqual(3f, faceWidth, Epsilon);
        }
    }
}
