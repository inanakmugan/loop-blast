using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 44 (D79): the level screen's top on the toy kit from UiConfig's defaults: the pause face and the title
    /// plate at the approved draft's place, moved with the title row on tall screens, and the plate widening through
    /// its slice for a long label.
    /// </summary>
    public sealed class LevelTopLayoutTests
    {
        private const float Tolerance = 0.0001f;

        // Pixels per world unit at the 1080 x 1920 capture size.
        private const float PixelsPerUnit = 60f;

        // The toy pause button's face as toy_kit.py draws it.
        private static readonly Vector2 PauseDrawnFace = new Vector2(112f, 104f);

        private UiConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void FaceAtWidth_HeightFollowsTheDrawing()
        {
            var face = LevelTopLayout.FaceAtWidth(config.PauseFaceWidth, PauseDrawnFace);

            Assert.AreEqual(112f, face.x * PixelsPerUnit, 0.5f);
            Assert.AreEqual(104f, face.y * PixelsPerUnit, 0.5f);
            Assert.AreEqual(Vector2.zero.y, LevelTopLayout.FaceAtWidth(1f, Vector2.zero).y, Tolerance, "no drawn face, no height");
        }

        // The approved draft: the pause face at x 52..164 px and both faces centred 102 px under the top of 1920.
        [Test]
        public void PauseFace_9By16_TheDraftsPlace()
        {
            var face = LevelTopLayout.FaceRect(config.PauseFaceCenter, Vector2.zero, LevelTopLayout.FaceAtWidth(config.PauseFaceWidth, PauseDrawnFace));

            Assert.AreEqual(52f, (face.xMin + Layout.ReferenceHalfWidth) * PixelsPerUnit, 1f);
            Assert.AreEqual(164f, (face.xMax + Layout.ReferenceHalfWidth) * PixelsPerUnit, 1f);
            Assert.AreEqual(102f, (Layout.ReferenceHalfHeight - face.center.y) * PixelsPerUnit, 1f);
            Assert.AreEqual(config.PauseFaceCenter.y, config.TitlePlateCenter.y, Tolerance, "pause and plate on one line");
            Assert.AreEqual(0f, config.TitlePlateCenter.x, Tolerance, "the plate centred");
        }

        // Tall screens move the title row up by the top gap; the faces and their tap areas move with it.
        [Test]
        public void FaceRect_TallScreen_MovesWithTheTitleRow()
        {
            var layout = ScreenLayout.Compute(new Vector2(1080f, 2400f), new Rect(0f, 0f, 1080f, 2400f));
            var size = LevelTopLayout.FaceAtWidth(config.PauseFaceWidth, PauseDrawnFace);

            var reference = LevelTopLayout.FaceRect(config.PauseFaceCenter, Vector2.zero, size);
            var tall = LevelTopLayout.FaceRect(config.PauseFaceCenter, layout.TitleRowOffset, size);

            Assert.Greater(layout.TopGap, 0f);
            Assert.AreEqual(reference.center.y + layout.TopGap, tall.center.y, Tolerance);
            Assert.AreEqual(reference.center.x, tall.center.x, Tolerance);
            Assert.IsTrue(tall.Contains(tall.center), "the face is the tap area");
            Assert.IsFalse(tall.Contains(tall.center + new Vector2(size.x, 0f)), "nothing beside it");
            Assert.LessOrEqual(tall.yMax, layout.SafeRect.yMax, "under the top safe edge");
        }

        // A short label keeps the drawn 360 px face; a long one widens it to the text plus the padding on both sides.
        [Test]
        public void PlateFaceWidth_MinimumOrTextPlusPadding()
        {
            var min = config.TitlePlateMinWidth;
            var padding = config.TitlePlatePadding;

            Assert.AreEqual(360f, min * PixelsPerUnit, 0.5f);
            Assert.AreEqual(88f, config.TitlePlateFaceHeight * PixelsPerUnit, 0.5f);
            Assert.AreEqual(min, LevelTopLayout.PlateFaceWidth(3f, min, padding), Tolerance, "\"Level 11\" fits");
            Assert.AreEqual(min, LevelTopLayout.PlateFaceWidth(-1f, min, padding), Tolerance);
            Assert.AreEqual(8f + 2f * padding, LevelTopLayout.PlateFaceWidth(8f, min, padding), Tolerance, "a long label widens it");
        }

        // The plate is the same face on every tier: only its image changes (D79).
        [Test]
        public void PlateFace_SamePlaceAndHeightEveryTier()
        {
            var face = LevelTopLayout.FaceRect(config.TitlePlateCenter, Vector2.zero, new Vector2(config.TitlePlateMinWidth, config.TitlePlateFaceHeight));
            var conveyorTop = Layout.ConveyorCenter.y + Layout.ConveyorOuterSize / 2f;

            Assert.AreEqual(0f, face.center.x, Tolerance);
            Assert.Greater(face.yMin, conveyorTop, "above the Conveyor");
            Assert.LessOrEqual(face.yMax, Layout.ReferenceHalfHeight);
        }

        [Test]
        public void Sorting_PlateUnderItsTextUnderTheTutorialDim()
        {
            Assert.Less(Layout.Sorting.TitlePlate, Layout.Sorting.TitleText);
            Assert.Less(Layout.Sorting.TitleText, Layout.Sorting.TutorialDim);
            Assert.Less(Layout.Sorting.TitleText, Layout.Sorting.HandPanel);
        }
    }
}
