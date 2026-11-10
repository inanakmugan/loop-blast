using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The Module 27 screen layout at every tested aspect, with and without a safe-area inset. Also holds the cases
    /// moved from CameraFramingTests (the camera framing they checked is now part of ScreenLayout) and the
    /// shipped-layout case moved from QueueScrollTests. Since the Module 27 follow-ups, what grows on a tall screen
    /// is a proportion of the safe height: the strip, a share of the extra height above the board block and a share
    /// between the Conveyor and the Slots; the Queue leftover is split between the Slot and Queue gaps.
    /// </summary>
    public sealed class ScreenLayoutTests
    {
        private const float Tolerance = 0.0001f;

        // Expected values are given to five decimals.
        private const float ValueTolerance = 0.001f;

        // Phone insets in pixels on a 1080-wide screen: a notch or status bar at the top, a home indicator below.
        private const float PhoneTopInset = 132f;
        private const float PhoneBottomInset = 102f;

        // Every tested aspect, without and with an inset: width, height, inset left, bottom, right, top.
        private static readonly object[] Screens =
        {
            new object[] { "9:16", 1080f, 1920f, 0f, 0f, 0f, 0f },
            new object[] { "9:16 inset", 1080f, 1920f, 0f, 60f, 0f, 90f },
            new object[] { "19.5:9", 1080f, 2340f, 0f, 0f, 0f, 0f },
            new object[] { "19.5:9 inset", 1080f, 2340f, 0f, PhoneBottomInset, 0f, PhoneTopInset },
            new object[] { "20:9", 1080f, 2400f, 0f, 0f, 0f, 0f },
            new object[] { "20:9 inset", 1080f, 2400f, 0f, PhoneBottomInset, 0f, PhoneTopInset },
            new object[] { "21:9", 1080f, 2520f, 0f, 0f, 0f, 0f },
            new object[] { "21:9 inset", 1080f, 2520f, 0f, PhoneBottomInset, 0f, PhoneTopInset },
            new object[] { "3:4", 1536f, 2048f, 0f, 0f, 0f, 0f },
            new object[] { "3:4 inset", 1536f, 2048f, 0f, 40f, 0f, 0f },
            new object[] { "16:9 landscape", 1920f, 1080f, 0f, 0f, 0f, 0f },
            new object[] { "16:9 landscape inset", 1920f, 1080f, 132f, 63f, 132f, 0f },
        };

        // The tall phone aspects, without and with an inset.
        private static readonly object[] TallScreens =
        {
            new object[] { "19.5:9", 1080f, 2340f, 0f, 0f, 0f, 0f },
            new object[] { "19.5:9 inset", 1080f, 2340f, 0f, PhoneBottomInset, 0f, PhoneTopInset },
            new object[] { "20:9", 1080f, 2400f, 0f, 0f, 0f, 0f },
            new object[] { "20:9 inset", 1080f, 2400f, 0f, PhoneBottomInset, 0f, PhoneTopInset },
            new object[] { "21:9", 1080f, 2520f, 0f, 0f, 0f, 0f },
            new object[] { "21:9 inset", 1080f, 2520f, 0f, PhoneBottomInset, 0f, PhoneTopInset },
        };

        // The aspects Module 27 requires five full Hand rows on.
        private static readonly object[] HandFiveRowScreens =
        {
            new object[] { "19.5:9", 1080f, 2340f, 0f, 0f, 0f, 0f },
            new object[] { "19.5:9 inset", 1080f, 2340f, 0f, PhoneBottomInset, 0f, PhoneTopInset },
            new object[] { "20:9", 1080f, 2400f, 0f, 0f, 0f, 0f },
            new object[] { "20:9 inset", 1080f, 2400f, 0f, PhoneBottomInset, 0f, PhoneTopInset },
        };

        // Wider than 9:16: the height fits and the sides get bands.
        private static readonly object[] WideScreens =
        {
            new object[] { "3:4", 1536f, 2048f, 0f, 0f, 0f, 0f },
            new object[] { "3:4 inset", 1536f, 2048f, 0f, 40f, 0f, 0f },
            new object[] { "16:9 landscape", 1920f, 1080f, 0f, 0f, 0f, 0f },
            new object[] { "16:9 landscape inset", 1920f, 1080f, 132f, 63f, 132f, 0f },
        };

        private static ScreenLayout Compute(float width, float height, float left, float bottom, float right, float top) =>
            ScreenLayout.Compute(new Vector2(width, height), new Rect(left, bottom, width - left - right, height - bottom - top));

        // Lowest point of the booster bar at its 9:16 place: the badge's bottom or the button's bottom, whichever is lower.
        private static float BoosterLowestOffset =>
            Mathf.Min(Layout.BoosterBadgeOffset.y - Layout.BoosterBadgeSize / 2f, -Layout.BoosterButtonSize / 2f);

        private static float ConveyorTop => Layout.ConveyorCenter.y + Layout.ConveyorOuterSize / 2f;

        // ---- 9:16 equals today's layout ----

        [Test]
        public void Compute_9By16_IsTodaysFramingAndPositions()
        {
            var layout = Compute(1080f, 1920f, 0f, 0f, 0f, 0f);

            Assert.That(layout.OrthographicSize, Is.EqualTo(Layout.ReferenceHalfHeight).Within(Tolerance));
            Assert.That(layout.CameraPosition.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(layout.CameraPosition.y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(layout.ExtraHeight, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(layout.TopGap, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(layout.TopRowY, Is.EqualTo(Layout.LevelLabelPosition.y).Within(Tolerance));
            Assert.That(layout.BoosterStripTopY, Is.EqualTo(Layout.BoosterBarTopY).Within(Tolerance));
            Assert.That(layout.BoosterStripHeight, Is.EqualTo(Layout.BoosterBarTopY + Layout.ReferenceHalfHeight).Within(Tolerance));
            Assert.That(layout.BoosterBarY, Is.EqualTo(Layout.BoosterBarY).Within(Tolerance));
            Assert.That(layout.PickBannerY, Is.EqualTo(Layout.BoosterBarY).Within(Tolerance));
            Assert.That(layout.NormalFullRows, Is.EqualTo(Layout.QueuePeekRow));
            Assert.That(layout.PeekVisibleFraction, Is.EqualTo(Layout.QueuePeekFraction).Within(Tolerance));
            Assert.That(layout.HandPanelTopY, Is.EqualTo(Layout.HandPanelMaxTopY).Within(Tolerance));
            Assert.That(layout.SlotGap, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(layout.QueueGap, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(layout.SlotRowY, Is.EqualTo(Layout.SlotRowY).Within(Tolerance));
            Assert.That(layout.QueueFrontRowY, Is.EqualTo(Layout.QueueFrontRowY).Within(Tolerance));
            Assert.That(layout.ExitStubLength, Is.EqualTo(Layout.ExitStubLength).Within(Tolerance));
            Vector2 slot = layout.SlotCenter(2, 5);
            Vector2 expectedSlot = Layout.SlotCenter(2, 5);
            Assert.That(slot.x, Is.EqualTo(expectedSlot.x).Within(Tolerance));
            Assert.That(slot.y, Is.EqualTo(expectedSlot.y).Within(Tolerance));
            Vector2 cell = layout.QueueCellCenter(1, 2, 4);
            Vector2 expectedCell = Layout.QueueCellCenter(1, 2, 4);
            Assert.That(cell.x, Is.EqualTo(expectedCell.x).Within(Tolerance));
            Assert.That(cell.y, Is.EqualTo(expectedCell.y).Within(Tolerance));
            Vector2 button = layout.BoosterButtonCenter(1, 4);
            Vector2 expectedButton = Layout.BoosterButtonCenter(1, 4);
            Assert.That(button.x, Is.EqualTo(expectedButton.x).Within(Tolerance));
            Assert.That(button.y, Is.EqualTo(expectedButton.y).Within(Tolerance));
        }

        [Test]
        public void StripSafeHeightFraction_IsThe9By16StripOverTheReferenceHeight()
        {
            Assert.That(Layout.StripSafeHeightFraction * 2f * Layout.ReferenceHalfHeight, Is.EqualTo(Layout.BoosterBarTopY + Layout.ReferenceHalfHeight).Within(Tolerance));
            Assert.That(Layout.StripSafeHeightFraction, Is.EqualTo(0.0908f).Within(ValueTolerance));
        }

        [Test]
        public void Reference_IsThe9By16Layout()
        {
            var reference = ScreenLayout.Reference;
            var computed = Compute(1080f, 1920f, 0f, 0f, 0f, 0f);

            Assert.That(reference.OrthographicSize, Is.EqualTo(computed.OrthographicSize).Within(Tolerance));
            Assert.That(reference.BoosterStripTopY, Is.EqualTo(computed.BoosterStripTopY).Within(Tolerance));
            Assert.That(reference.HandPanelTopY, Is.EqualTo(computed.HandPanelTopY).Within(Tolerance));
            Assert.That(reference.HandFullRows, Is.EqualTo(computed.HandFullRows));
            Assert.That(reference.TopGap, Is.EqualTo(computed.TopGap).Within(Tolerance));
        }

        [TestCase(0f, 0f, 0f, 0f)]
        [TestCase(1080f, 0f, 1080f, 1920f)]
        [TestCase(1080f, 1920f, 0f, 0f)]
        public void Compute_EmptyScreenOrSafeArea_IsTheReference(float width, float height, float safeWidth, float safeHeight)
        {
            var layout = ScreenLayout.Compute(new Vector2(width, height), new Rect(0f, 0f, safeWidth, safeHeight));

            Assert.That(layout.OrthographicSize, Is.EqualTo(Layout.ReferenceHalfHeight).Within(Tolerance));
            Assert.That(layout.TopGap, Is.EqualTo(0f).Within(Tolerance));
        }

        // Moved from CameraFramingTests: the peek row shows QueuePeekFraction above the strip, is drawn, the row behind is not.
        [Test]
        public void Compute_9By16_PeekRowShowsThePeekFractionAndTheRowBehindIsNotDrawn()
        {
            var layout = Compute(1080f, 1920f, 0f, 0f, 0f, 0f);
            var peek = Layout.QueueCellCenter(0, Layout.QueuePeekRow, 5).y;
            var behind = Layout.QueueCellCenter(0, Layout.QueuePeekRow + 1, 5).y;

            Assert.That(peek + Layout.QueueBotSize / 2f - layout.BoosterStripTopY, Is.EqualTo(Layout.QueuePeekFraction * Layout.QueueBotSize).Within(0.001f));
            Assert.That(peek, Is.GreaterThanOrEqualTo(layout.NormalQueueBottomY), "peek row drawn");
            Assert.That(behind, Is.LessThan(layout.NormalQueueBottomY), "row behind it not drawn");
        }

        // Moved from CameraFramingTests: on 9:16 the buttons are centred in the strip with margins of exactly the bottom margin.
        [Test]
        public void Compute_9By16_BoosterButtonsCentredInTheStripWithTheBottomMargin()
        {
            var layout = Compute(1080f, 1920f, 0f, 0f, 0f, 0f);
            var aboveButtons = layout.BoosterStripTopY - (layout.BoosterBarY + Layout.BoosterButtonSize / 2f);
            var belowBadges = layout.BoosterBarY + BoosterLowestOffset - layout.SafeRect.yMin;

            Assert.That(aboveButtons, Is.EqualTo(belowBadges).Within(0.001f));
            Assert.That(belowBadges, Is.EqualTo(Layout.BoosterBarBottomMargin).Within(0.001f));
        }

        // Moved from CameraFramingTests: row 1 clears the strip, rows do not overlap, the Slots sit between the Conveyor and the Queue.
        [Test]
        public void Compute_9By16_QueueRowOneClearsTheStripAndTheSlotsSitBetweenTheConveyorAndTheQueue()
        {
            const float rowOneGap = 0.2f;
            var layout = Compute(1080f, 1920f, 0f, 0f, 0f, 0f);
            var rowOne = Layout.QueueCellCenter(0, 1, 5).y;
            var frontRow = Layout.QueueCellCenter(0, 0, 5).y;
            var slotTop = Layout.SlotRowY + Layout.SlotSize / 2f;
            var slotBottom = Layout.SlotRowY - Layout.SlotSize / 2f;

            Assert.That(rowOne - Layout.QueueBotSize / 2f, Is.GreaterThanOrEqualTo(layout.BoosterStripTopY + rowOneGap - Tolerance), "row 1 above the strip");
            Assert.That(rowOne + Layout.QueueBotSize / 2f, Is.LessThanOrEqualTo(frontRow - Layout.QueueBotSize / 2f), "rows do not overlap");
            Assert.That(frontRow + Layout.QueueBotSize / 2f, Is.LessThanOrEqualTo(slotBottom), "front row below the Slots");
            Assert.That(slotTop, Is.LessThanOrEqualTo(Layout.ConveyorCenter.y - Layout.ConveyorOuterSize / 2f), "Slots below the Conveyor");
        }

        // Moved from CameraFramingTests: the title row sits between the Conveyor top and the reference top.
        [Test]
        public void Compute_TitleRow_SitsBetweenTheConveyorTopAndTheTopSafeEdge()
        {
            var layout = Compute(1080f, 1920f, 0f, 0f, 0f, 0f);
            var buttonTop = Layout.DevButtonPosition.y + Layout.DevButtonSize.y / 2f;
            var buttonBottom = Layout.DevButtonPosition.y - Layout.DevButtonSize.y / 2f;

            Assert.That(buttonBottom, Is.GreaterThan(ConveyorTop), "clear of the Conveyor");
            Assert.That(buttonTop, Is.LessThanOrEqualTo(layout.SafeRect.yMax), "inside the safe area");
            Assert.That(Layout.LevelLabelPosition.y, Is.EqualTo(layout.TopRowY), "label on the title row");
            Assert.That(Layout.DevButtonPosition.y, Is.EqualTo(layout.TopRowY), "Dev on the title row");
            Assert.That(Layout.PauseButtonPosition.y, Is.EqualTo(layout.TopRowY), "pause on the title row (Module 32)");
        }

        // Moved from QueueScrollTests (was three rows before Module 27): on 9:16 five Hand rows fit without scrolling, six scroll.
        [Test]
        public void MaxOffset_ReferenceHandLayout_FiveRowsFitSixScroll()
        {
            var layout = ScreenLayout.Reference;
            var span = layout.HandFrontRowY - layout.HandBottomRowY;

            Assert.AreEqual(0f, QueueScroll.MaxOffset(Layout.HandFullRows, Layout.QueueRowPitch, span), Tolerance);
            Assert.Greater(QueueScroll.MaxOffset(Layout.HandFullRows + 1, Layout.QueueRowPitch, span), 0f);
        }

        // ---- every aspect ----

        // Moved from CameraFramingTests (bottom inset like a home indicator), now at every aspect: the safe area holds the reference area.
        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_SafeAreaHoldsTheReferenceAreaWithItsTopRaisedByTheTopGap(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);

            Assert.That(layout.SafeRect.yMax, Is.EqualTo(Layout.ReferenceHalfHeight + layout.TopGap).Within(Tolerance), name);
            Assert.That(layout.SafeRect.height, Is.EqualTo(2f * Layout.ReferenceHalfHeight + layout.ExtraHeight).Within(Tolerance), name);
            Assert.That(layout.SafeRect.xMin, Is.LessThanOrEqualTo(-Layout.ReferenceHalfWidth + Tolerance), name);
            Assert.That(layout.SafeRect.xMax, Is.GreaterThanOrEqualTo(Layout.ReferenceHalfWidth - Tolerance), name);
            Assert.That(layout.SafeRect.center.x, Is.EqualTo(0f).Within(Tolerance), name);
        }

        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_CameraFramingCoversTheVisibleRect(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);

            Assert.That(layout.VisibleRect.height, Is.EqualTo(2f * layout.OrthographicSize).Within(Tolerance), name);
            Assert.That(layout.VisibleRect.width / layout.VisibleRect.height, Is.EqualTo(width / height).Within(Tolerance), name);
            Assert.That(layout.VisibleRect.center.x, Is.EqualTo(layout.CameraPosition.x).Within(Tolerance), name);
            Assert.That(layout.VisibleRect.center.y, Is.EqualTo(layout.CameraPosition.y).Within(Tolerance), name);
            Assert.That(layout.SafeRect.yMin, Is.GreaterThanOrEqualTo(layout.VisibleRect.yMin - Tolerance), name);
            Assert.That(layout.SafeRect.yMax, Is.LessThanOrEqualTo(layout.VisibleRect.yMax + Tolerance), name);
        }

        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_BoardBlockKeepsItsSizeAndPlaceInsideTheSafeArea(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var reference = ScreenLayout.Reference.BoardBlock;
            var block = layout.BoardBlock;

            Assert.That(block.x, Is.EqualTo(reference.x).Within(Tolerance), name);
            Assert.That(block.y, Is.EqualTo(reference.y).Within(Tolerance), name);
            Assert.That(block.width, Is.EqualTo(reference.width).Within(Tolerance), name);
            Assert.That(block.height, Is.EqualTo(reference.height).Within(Tolerance), name);
            Assert.That(block.width, Is.EqualTo(Layout.ConveyorOuterSize).Within(Tolerance), name);
            Assert.That(block.xMin, Is.GreaterThanOrEqualTo(layout.SafeRect.xMin - Tolerance), name);
            Assert.That(block.xMax, Is.LessThanOrEqualTo(layout.SafeRect.xMax + Tolerance), name);
            Assert.That(block.yMax, Is.LessThan(layout.TopRowY), name);
            Assert.That(block.yMin, Is.GreaterThan(layout.BoosterStripTopY), name);
        }

        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_StripIsTheSameShareOfTheSafeHeight(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);

            Assert.That(layout.BoosterStripTopY - layout.SafeRect.yMin, Is.EqualTo(layout.BoosterStripHeight).Within(0.001f), name);
            Assert.That(layout.BoosterStripHeight / layout.SafeRect.height, Is.EqualTo(Layout.StripSafeHeightFraction).Within(Tolerance), name);
        }

        // The Module 27 follow-up: the button group is centred in the strip, so both margins are equal and at least the 9:16 one.
        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_BoosterButtonsCentredInTheStripWithEqualMargins(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var aboveButtons = layout.BoosterStripTopY - (layout.BoosterBarY + Layout.BoosterButtonSize / 2f);
            var belowBadges = layout.BoosterBarY + BoosterLowestOffset - layout.SafeRect.yMin;

            Assert.That(aboveButtons, Is.EqualTo(belowBadges).Within(0.001f), name);
            Assert.That(belowBadges, Is.GreaterThanOrEqualTo(Layout.BoosterBarBottomMargin - 0.001f), name);
            var outer = layout.BoosterButtonCenter(0, BoosterKinds.Count).x - Layout.BoosterButtonSize / 2f;
            Assert.That(outer, Is.GreaterThanOrEqualTo(layout.SafeRect.xMin), name);
        }

        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_StripAndBackgroundReachTheScreenBottomEvenPulledBack(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);

            // The colour pick pulls the camera back around its centre.
            var pulledBottom = layout.CameraPosition.y - layout.OrthographicSize * Layout.ColorPickZoom;
            var stripBottom = layout.BoosterStripTopY - Layout.BoosterBarDepth;
            var backgroundHalf = Layout.BackgroundGradientHeight * layout.VisibleRect.height / (4f * Layout.ReferenceHalfHeight);
            var pulledHalfWidth = layout.VisibleRect.width / 2f * Layout.ColorPickZoom;

            Assert.That(stripBottom, Is.LessThan(pulledBottom), name);
            Assert.That(layout.VisibleRect.center.y - backgroundHalf, Is.LessThan(pulledBottom), name);
            Assert.That(layout.VisibleRect.center.y + backgroundHalf, Is.GreaterThan(layout.CameraPosition.y + layout.OrthographicSize * Layout.ColorPickZoom), name);
            Assert.That(Layout.BackgroundGradientWidth / 2f, Is.GreaterThan(Mathf.Abs(layout.CameraPosition.x) + pulledHalfWidth), name);
            Assert.That(Layout.BoosterBarWidth / 2f, Is.GreaterThan(Mathf.Abs(layout.CameraPosition.x) + pulledHalfWidth), name);
        }

        [TestCaseSource(nameof(Screens))]
        // Third follow-up: the peek row absorbs the rounding, from QueuePeekFraction of a Bot up to the whole Bot.
        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_PeekRowShowsBetweenThePeekFractionAndTheWholeBotAndTheNextRowNothing(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var peekRow = layout.QueueCellCenter(0, layout.NormalFullRows, 5).y;
            var lastFull = layout.QueueCellCenter(0, layout.NormalFullRows - 1, 5).y;
            var nextRow = layout.QueueCellCenter(0, layout.NormalFullRows + 1, 5).y;
            var visible = peekRow + Layout.QueueBotSize / 2f - layout.BoosterStripTopY;

            Assert.That(visible, Is.EqualTo(layout.PeekVisibleHeight).Within(0.001f), name);
            Assert.That(layout.PeekVisibleFraction, Is.EqualTo(layout.PeekVisibleHeight / Layout.QueueBotSize).Within(Tolerance), name);
            Assert.That(layout.PeekVisibleFraction, Is.InRange(Layout.QueuePeekFraction - Tolerance, 1f + Tolerance), name);
            Assert.That(lastFull - Layout.QueueBotSize / 2f, Is.GreaterThan(layout.BoosterStripTopY), name);
            Assert.That(nextRow + Layout.QueueBotSize / 2f, Is.LessThan(layout.BoosterStripTopY), name + ": the next row stays under the strip");
            Assert.That(peekRow, Is.GreaterThanOrEqualTo(layout.NormalQueueBottomY), name + ": the peek row is drawn");
            Assert.That(nextRow, Is.LessThan(layout.NormalQueueBottomY), name + ": the next row is not drawn");
            Assert.That(layout.NormalShownRows, Is.EqualTo(layout.NormalFullRows + 1), name);
        }

        // Second follow-up: the top gap takes no Queue leftover.
        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_TopGapIsExactlyTheShareOfTheExtraHeight(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);

            Assert.That(layout.TopGap, Is.EqualTo(Layout.TopGapShareOfExtra * layout.ExtraHeight).Within(Tolerance), name);
        }

        // Third follow-up: each gap is its share of the extra height plus the same extra, what the peek row cannot take.
        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_SlotAndQueueGapsAreTheirSharesPlusEqualExtras(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var slotExtra = layout.SlotGap - Layout.SlotGapShareOfExtra * layout.ExtraHeight;
            var queueExtra = layout.QueueGap - Layout.QueueGapShareOfExtra * layout.ExtraHeight;

            Assert.That(slotExtra, Is.GreaterThanOrEqualTo(-Tolerance), name + ": Slot gap at least its share");
            Assert.That(queueExtra, Is.GreaterThanOrEqualTo(-Tolerance), name + ": Queue gap at least its share");
            Assert.That(slotExtra, Is.EqualTo(queueExtra).Within(Tolerance), name + ": equal extras");
            Assert.That(2f * slotExtra, Is.LessThan(Layout.QueueRowPitch), name + ": the extras are less than a row");
        }

        // When the peek row takes the whole leftover, the gaps are exactly their shares (21:9 with and without insets).
        [TestCase(1080f, 2520f, 0f, 0f)]
        [TestCase(1080f, 2520f, PhoneBottomInset, PhoneTopInset)]
        public void Compute_LeftoverWithinThePeek_GapsAreExactlyTheirShares(float width, float height, float bottom, float top)
        {
            var layout = Compute(width, height, 0f, bottom, 0f, top);

            Assert.That(layout.PeekVisibleFraction, Is.LessThan(1f - Tolerance), "precondition: the peek row took the whole leftover");
            Assert.That(layout.SlotGap, Is.EqualTo(Layout.SlotGapShareOfExtra * layout.ExtraHeight).Within(Tolerance));
            Assert.That(layout.QueueGap, Is.EqualTo(Layout.QueueGapShareOfExtra * layout.ExtraHeight).Within(Tolerance));
        }

        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_SlotRowSitsBetweenTheConveyorAndTheQueueFrontRow(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var reference = ScreenLayout.Reference;
            var slotRow = layout.SlotRowRect;
            var frontRowTop = layout.QueueFrontRowY + Layout.QueueBotSize / 2f;
            var referenceClearance = reference.SlotRowRect.yMin - (reference.QueueFrontRowY + Layout.QueueBotSize / 2f);

            Assert.That(slotRow.yMax, Is.LessThanOrEqualTo(layout.BoardBlock.yMin + Tolerance), name + ": below the Conveyor");
            Assert.That(slotRow.yMin - frontRowTop, Is.GreaterThanOrEqualTo(referenceClearance - Tolerance), name + ": above the front row");
            Assert.That(slotRow.yMax, Is.EqualTo(layout.SlotRowTopY).Within(Tolerance), name);
            Assert.That(slotRow.height, Is.EqualTo(Layout.SlotSize).Within(Tolerance), name);
            Assert.That(slotRow.width, Is.EqualTo(Layout.ConveyorOuterSize).Within(Tolerance), name);
        }

        // The Slot, Queue and exit stub helpers follow the gaps exactly.
        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_SlotQueueAndStubHelpersFollowTheGaps(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);

            for (var i = 0; i < 5; i++)
            {
                Vector2 slot = layout.SlotCenter(i, 5);
                Vector2 reference = Layout.SlotCenter(i, 5);
                Assert.That(slot.x, Is.EqualTo(reference.x).Within(Tolerance), name + ": Slot " + i);
                Assert.That(slot.y, Is.EqualTo(reference.y - layout.SlotGap).Within(Tolerance), name + ": Slot " + i);
            }

            Vector2 cell = layout.QueueCellCenter(2, 3, 5);
            Vector2 referenceCell = Layout.QueueCellCenter(2, 3, 5);
            Assert.That(cell.x, Is.EqualTo(referenceCell.x).Within(Tolerance), name + ": Queue cell");
            Assert.That(cell.y, Is.EqualTo(referenceCell.y - layout.SlotGap - layout.QueueGap).Within(Tolerance), name + ": Queue cell");
            Assert.That(Layout.ConveyorCenterline.yMin - layout.ExitStubLength, Is.EqualTo(layout.SlotRowTopY).Within(Tolerance), name + ": stub reaches the Slots");
            Assert.That(layout.HandPanelMinTopY, Is.EqualTo(layout.SlotRowTopY).Within(Tolerance), name + ": Hand lower limit");
        }

        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_TitleRowTouchesTheTopSafeEdge(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var reference = ScreenLayout.Reference;

            Assert.That(layout.SafeRect.yMax - layout.TopRowY, Is.EqualTo(reference.SafeRect.yMax - reference.TopRowY).Within(Tolerance), name);
            Assert.That(layout.TitleRowOffset.x, Is.EqualTo(0f).Within(Tolerance), name);
            Assert.That(layout.TitleRowOffset.y, Is.EqualTo(layout.TopGap).Within(Tolerance), name);
        }

        // The open Dev panel is a development drop-down drawn above the board; the button and the readout stay clear.
        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_DevButtonAndFpsReadoutClearTheConveyorTop(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var offset = layout.TitleRowOffset.y;
            var devBottom = Layout.DevButtonPosition.y - Layout.DevButtonSize.y / 2f + offset;
            var devTop = Layout.DevButtonPosition.y + Layout.DevButtonSize.y / 2f + offset;
            var readoutBottom = Layout.PerfReadoutY - Layout.PerfReadoutBoxSize.y / 2f + offset;
            var readoutTop = Layout.PerfReadoutY + Layout.PerfReadoutBoxSize.y / 2f + offset;

            Assert.That(devBottom, Is.GreaterThan(ConveyorTop), name + ": Dev button");
            Assert.That(devTop, Is.LessThanOrEqualTo(layout.SafeRect.yMax + Tolerance), name + ": Dev button in the safe area");
            Assert.That(readoutBottom, Is.GreaterThan(ConveyorTop), name + ": readout");
            Assert.That(readoutTop, Is.LessThanOrEqualTo(devBottom + Tolerance), name + ": readout under Dev");
        }

        [TestCaseSource(nameof(Screens))]
        public void Compute_AnyScreen_HandRowsPeekAboveTheStripUnderTheBanner(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);

            Assert.That(layout.HandPeekRowY + Layout.QueueBotSize / 2f - layout.BoosterStripTopY, Is.EqualTo(Layout.QueuePeekFraction * Layout.QueueBotSize).Within(0.001f), name);
            Assert.That(layout.HandBottomRowY - Layout.QueueBotSize / 2f, Is.GreaterThan(layout.HandVisibleBottomY), name);
            Assert.That(layout.HandFrontRowY, Is.LessThanOrEqualTo(layout.HandPanelTopY - Layout.HandFrontRowBelowPanelTop + Tolerance), name);
            Assert.That(layout.HandBannerY, Is.EqualTo(layout.HandPanelTopY - Layout.HandBannerBelowPanelTop).Within(Tolerance), name);
            Assert.That(layout.HandPanelBottomY, Is.EqualTo(layout.BoosterStripTopY).Within(Tolerance), name);
            Assert.That(layout.HandPanelTopY, Is.InRange(layout.HandPanelMinTopY - Tolerance, Layout.HandPanelMaxTopY + Tolerance), name);
            Assert.That(layout.HandPanelTopY, Is.GreaterThanOrEqualTo(layout.SlotRowTopY - Tolerance), name + ": covers the Slots");
            Assert.That(layout.HandFullRows, Is.GreaterThanOrEqualTo(Layout.HandFullRows), name);
            Assert.That(layout.HandCellCenter(0, 0, 5, 0f).y, Is.EqualTo(layout.HandFrontRowY).Within(Tolerance), name);
        }

        // ---- tall screens ----

        [TestCaseSource(nameof(TallScreens))]
        public void Compute_TallScreen_WidthFitsAndTheExtraHeightOpens(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);

            Assert.That(layout.ExtraHeight, Is.GreaterThan(0f), name);
            Assert.That(layout.TopGap, Is.GreaterThan(0f), name);
            Assert.That(layout.VisibleRect.width, Is.EqualTo(2f * Layout.ReferenceHalfWidth * width / (width - left - right)).Within(Tolerance), name + ": width fits 18");
        }

        [TestCaseSource(nameof(TallScreens))]
        public void Compute_TallScreen_QueueAndHandNeverLessThanOn9By16(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var reference = ScreenLayout.Reference;

            Assert.That(layout.NormalFullRows, Is.GreaterThanOrEqualTo(reference.NormalFullRows), name);
            Assert.That(layout.HandPanelTopY, Is.LessThanOrEqualTo(reference.HandPanelTopY + Tolerance), name + ": Hand covers no more of the Board");
        }

        [TestCaseSource(nameof(HandFiveRowScreens))]
        public void Compute_19_5By9And20By9_HandShowsAtLeastFiveFullRows(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);

            Assert.That(layout.HandFullRows, Is.GreaterThanOrEqualTo(5), name);
        }

        [TestCase(0f, 0f)]
        [TestCase(PhoneBottomInset, PhoneTopInset)]
        public void Compute_TallerScreens_RowCountsNeverFall(float bottom, float top)
        {
            var lastNormal = 0;
            var lastHand = 0;
            for (var height = 1920f; height <= 2520f; height += 10f)
            {
                var layout = Compute(1080f, height, 0f, bottom, 0f, top);

                Assert.That(layout.NormalShownRows, Is.GreaterThanOrEqualTo(lastNormal), "normal (whole rows plus the peek row) at " + height);
                Assert.That(layout.HandFullRows, Is.GreaterThanOrEqualTo(lastHand), "Hand at " + height);
                lastNormal = layout.NormalShownRows;
                lastHand = layout.HandFullRows;
            }

            Assert.That(lastNormal, Is.GreaterThan(ScreenLayout.Reference.NormalShownRows));
        }

        // Expected values per tested aspect, as reported for the third Module 27 follow-up: whole Queue rows, the
        // visible peek (fraction of a Bot), Hand rows (plus a 0.4 partial row), strip height, top gap, Slot gap,
        // Queue gap and Hand panel top.
        [TestCase(1080f, 1920f, 0f, 0f, 2, 0.40000f, 5, 2.90500f, 0f, 0f, 0f, 1.73000f)]
        [TestCase(1080f, 1920f, 60f, 90f, 2, 0.40000f, 5, 2.90500f, 0f, 0f, 0f, 1.73000f)]
        [TestCase(1080f, 2340f, 0f, 0f, 3, 1.00000f, 5, 3.54047f, 0.70000f, 0.69727f, 1.18727f, -3.93453f)]
        [TestCase(1080f, 2340f, PhoneBottomInset, PhoneTopInset, 2, 1.00000f, 5, 3.18642f, 0.31000f, 0.47079f, 0.68779f, -0.77858f)]
        [TestCase(1080f, 2400f, 0f, 0f, 3, 1.00000f, 5, 3.63125f, 0.80000f, 1.06687f, 1.62687f, -4.74375f)]
        [TestCase(1080f, 2400f, PhoneBottomInset, PhoneTopInset, 2, 1.00000f, 5, 3.27720f, 0.41000f, 0.84040f, 1.12740f, -1.58780f)]
        [TestCase(1080f, 2520f, 0f, 0f, 4, 0.81431f, 5, 3.81281f, 1.00000f, 0.80000f, 1.50000f, -5.43500f)]
        [TestCase(1080f, 2520f, PhoneBottomInset, PhoneTopInset, 3, 0.89033f, 5, 3.45877f, 0.61000f, 0.48800f, 0.91500f, -3.20623f)]
        [TestCase(1536f, 2048f, 0f, 0f, 2, 0.40000f, 5, 2.90500f, 0f, 0f, 0f, 1.73000f)]
        [TestCase(1536f, 2048f, 40f, 0f, 2, 0.40000f, 5, 2.90500f, 0f, 0f, 0f, 1.73000f)]
        [TestCase(1920f, 1080f, 0f, 0f, 2, 0.40000f, 5, 2.90500f, 0f, 0f, 0f, 1.73000f)]
        public void Compute_TestedAspects_ExpectedValues(
            float width, float height, float bottom, float top, int normalRows, float peekFraction, int handRows,
            float stripHeight, float topGap, float slotGap, float queueGap, float handPanelTop)
        {
            var layout = Compute(width, height, 0f, bottom, 0f, top);

            Assert.That(layout.NormalFullRows, Is.EqualTo(normalRows), "normal");
            Assert.That(layout.PeekVisibleFraction, Is.EqualTo(peekFraction).Within(ValueTolerance), "visible peek");
            Assert.That(layout.HandFullRows, Is.EqualTo(handRows), "Hand");
            Assert.That(layout.BoosterStripHeight, Is.EqualTo(stripHeight).Within(ValueTolerance), "strip height");
            Assert.That(layout.TopGap, Is.EqualTo(topGap).Within(ValueTolerance), "top gap");
            Assert.That(layout.SlotGap, Is.EqualTo(slotGap).Within(ValueTolerance), "Slot gap");
            Assert.That(layout.QueueGap, Is.EqualTo(queueGap).Within(ValueTolerance), "Queue gap");
            Assert.That(layout.HandPanelTopY, Is.EqualTo(handPanelTop).Within(ValueTolerance), "Hand panel top");
        }

        // The landscape window with side insets, whose left and right insets the case above cannot take.
        [Test]
        public void Compute_LandscapeInset_ExpectedValues()
        {
            var layout = Compute(1920f, 1080f, 132f, 63f, 132f, 0f);

            Assert.That(layout.NormalFullRows, Is.EqualTo(2));
            Assert.That(layout.PeekVisibleFraction, Is.EqualTo(0.4f).Within(ValueTolerance));
            Assert.That(layout.HandFullRows, Is.EqualTo(5));
            Assert.That(layout.BoosterStripHeight, Is.EqualTo(2.905f).Within(ValueTolerance));
            Assert.That(layout.TopGap, Is.EqualTo(0f).Within(ValueTolerance));
            Assert.That(layout.SlotGap, Is.EqualTo(0f).Within(ValueTolerance));
            Assert.That(layout.QueueGap, Is.EqualTo(0f).Within(ValueTolerance));
            Assert.That(layout.HandPanelTopY, Is.EqualTo(1.73f).Within(ValueTolerance));
        }

        // ---- wide screens ----

        [TestCaseSource(nameof(WideScreens))]
        public void Compute_WideScreen_HeightFitsWithSideBandsAndNothingMoves(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var reference = ScreenLayout.Reference;

            Assert.That(layout.SafeRect.height, Is.EqualTo(2f * Layout.ReferenceHalfHeight).Within(Tolerance), name);
            Assert.That(layout.SafeRect.width, Is.GreaterThan(2f * Layout.ReferenceHalfWidth), name + ": side bands");
            Assert.That(layout.ExtraHeight, Is.EqualTo(0f).Within(Tolerance), name);
            Assert.That(layout.TopGap, Is.EqualTo(0f).Within(Tolerance), name);
            Assert.That(layout.SlotGap, Is.EqualTo(0f).Within(Tolerance), name);
            Assert.That(layout.QueueGap, Is.EqualTo(0f).Within(Tolerance), name);
            Assert.That(layout.BoosterStripTopY, Is.EqualTo(reference.BoosterStripTopY).Within(Tolerance), name);
            Assert.That(layout.BoosterBarY, Is.EqualTo(reference.BoosterBarY).Within(Tolerance), name);
            Assert.That(layout.HandPanelTopY, Is.EqualTo(reference.HandPanelTopY).Within(Tolerance), name);
            Assert.That(layout.NormalFullRows, Is.EqualTo(reference.NormalFullRows), name);
        }
    }
}
