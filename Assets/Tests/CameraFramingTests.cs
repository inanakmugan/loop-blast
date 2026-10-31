using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class CameraFramingTests
    {
        private const float Tolerance = 0.0001f;

        // Lowest point of the booster bar: the badge's bottom or the button's bottom, whichever is lower.
        private static float BoosterLowestY =>
            Mathf.Min(
                Layout.BoosterBarY + Layout.BoosterBadgeOffset.y - Layout.BoosterBadgeSize / 2f,
                Layout.BoosterBarY - Layout.BoosterButtonSize / 2f);

        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2340f)]
        public void CameraFraming_FullSafeArea_IsThePlainContainFramingAtTheOrigin(float width, float height)
        {
            var framing = Layout.CameraFraming(new Vector2(width, height), new Rect(0f, 0f, width, height));

            Assert.That(framing.OrthographicSize, Is.EqualTo(Layout.OrthographicSize(width / height)).Within(Tolerance));
            Assert.That(framing.CameraPosition.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(framing.CameraPosition.y, Is.EqualTo(0f).Within(Tolerance));
        }

        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2340f)]
        public void BoosterBar_At9By16And9By19_5_KeepsTheBottomMarginAndStaysUnderTheStripTop(float width, float height)
        {
            var framing = Layout.CameraFraming(new Vector2(width, height), new Rect(0f, 0f, width, height));
            var visibleBottom = framing.CameraPosition.y - framing.OrthographicSize;

            Assert.That(BoosterLowestY - visibleBottom, Is.GreaterThanOrEqualTo(Layout.BoosterBarBottomMargin - Tolerance));
            Assert.That(Layout.BoosterBarY + Layout.BoosterButtonSize / 2f, Is.LessThanOrEqualTo(Layout.BoosterBarTopY));
        }

        [Test]
        public void BoosterBar_At9By16_IsCentredInTheStripWithEqualMarginsOfAtLeastTheBottomMargin()
        {
            var aboveButtons = Layout.BoosterBarTopY - (Layout.BoosterBarY + Layout.BoosterButtonSize / 2f);
            var belowBadges = BoosterLowestY - -Layout.ReferenceHalfHeight;

            Assert.That(aboveButtons, Is.EqualTo(belowBadges).Within(0.001f));
            Assert.That(aboveButtons, Is.GreaterThanOrEqualTo(Layout.BoosterBarBottomMargin - Tolerance));
        }

        [Test]
        public void VerticalLayout_QueueRowOneClearsTheStrip_AndTheSlotsSitBetweenTheConveyorAndTheQueue()
        {
            const float rowOneGap = 0.2f;
            var rowOne = Layout.QueueCellCenter(0, 1, 5).y;
            var frontRow = Layout.QueueCellCenter(0, 0, 5).y;
            var slotTop = Layout.SlotRowY + Layout.SlotSize / 2f;
            var slotBottom = Layout.SlotRowY - Layout.SlotSize / 2f;

            Assert.That(rowOne - Layout.QueueBotSize / 2f, Is.GreaterThanOrEqualTo(Layout.BoosterBarTopY + rowOneGap - Tolerance), "row 1 above the strip");
            Assert.That(rowOne + Layout.QueueBotSize / 2f, Is.LessThanOrEqualTo(frontRow - Layout.QueueBotSize / 2f), "rows do not overlap");
            Assert.That(frontRow + Layout.QueueBotSize / 2f, Is.LessThanOrEqualTo(slotBottom), "front row below the Slots");
            Assert.That(slotTop, Is.LessThanOrEqualTo(Layout.ConveyorCenter.y - Layout.ConveyorOuterSize / 2f), "Slots below the Conveyor");
        }

        [Test]
        public void QueuePeekRow_ShowsThePeekFractionAboveTheStrip_AndIsDrawnWhileTheRowBehindIsNot()
        {
            var peek = Layout.QueueCellCenter(0, Layout.QueuePeekRow, 5).y;
            var behind = Layout.QueueCellCenter(0, Layout.QueuePeekRow + 1, 5).y;

            Assert.That(peek + Layout.QueueBotSize / 2f - Layout.BoosterBarTopY, Is.EqualTo(Layout.QueuePeekFraction * Layout.QueueBotSize).Within(0.001f));
            Assert.That(peek, Is.GreaterThanOrEqualTo(Layout.NormalQueueBottomY), "peek row drawn");
            Assert.That(behind, Is.LessThan(Layout.NormalQueueBottomY), "row behind it not drawn");
        }

        [Test]
        public void Hud_LevelsButtonAndLabelRow_SitBetweenTheConveyorTopAndTheReferenceTop()
        {
            var conveyorTop = Layout.ConveyorCenter.y + Layout.ConveyorOuterSize / 2f;
            var buttonTop = Layout.LevelsButtonPosition.y + Layout.LevelsButtonSize.y / 2f;
            var buttonBottom = Layout.LevelsButtonPosition.y - Layout.LevelsButtonSize.y / 2f;

            Assert.That(buttonBottom, Is.GreaterThan(conveyorTop), "clear of the Conveyor");
            Assert.That(buttonTop, Is.LessThanOrEqualTo(Layout.ReferenceHalfHeight), "inside the reference area");
            Assert.That(Layout.LevelLabelPosition.y, Is.EqualTo(Layout.LevelsButtonPosition.y), "label on the button's row");
        }

        [Test]
        public void CameraFraming_BottomInsetLikeAHomeIndicator_KeepsTheReferenceAreaAndTheBarMarginInsideTheSafeArea()
        {
            var screen = new Vector2(1080f, 1920f);
            var safe = new Rect(0f, 90f, 1080f, 1760f);

            var framing = Layout.CameraFraming(screen, safe);
            var unitsPerPixel = 2f * framing.OrthographicSize / screen.y;
            var safeBottom = framing.CameraPosition.y - framing.OrthographicSize + safe.yMin * unitsPerPixel;
            var safeTop = framing.CameraPosition.y - framing.OrthographicSize + safe.yMax * unitsPerPixel;

            Assert.That(safeBottom, Is.LessThanOrEqualTo(-Layout.ReferenceHalfHeight + Tolerance));
            Assert.That(safeTop, Is.GreaterThanOrEqualTo(Layout.ReferenceHalfHeight - Tolerance));
            Assert.That(BoosterLowestY - safeBottom, Is.GreaterThanOrEqualTo(Layout.BoosterBarBottomMargin - Tolerance));
        }
    }
}
