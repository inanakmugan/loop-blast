using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 44 (D79 as updated): the booster row on discs, from UiConfig's defaults: four discs centred at their pitch
    /// with their top on the strip top (the Queue's lower limit, D61), the icon box, the navy badge at the lower right
    /// widening per digit, a locked booster's Lock at the upper right and "Lv N" under the disc, the band from the discs'
    /// centre line with its light edge, the disc face as the tap area and the safe margin at every D61 aspect.
    /// </summary>
    public sealed class BoosterButtonLayoutTests
    {
        private const float Tolerance = 0.0001f;

        // Pixels per world unit at the 1080 x 1920 capture size.
        private const float PixelsPerUnit = 60f;

        // Phone insets in pixels on a 1080-wide screen, as ScreenLayoutTests.
        private const float PhoneTopInset = 132f;
        private const float PhoneBottomInset = 102f;

        // The 9:16 strip top the tests stand the row on.
        private const float RowTop = -13.095f;

        // The D61 aspects, without and with an inset: width, height, inset left, bottom, right, top.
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
        };

        private UiConfig config;
        private BoosterRowSizes sizes;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<UiConfig>();
            sizes = config.BoosterRow;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        private static ScreenLayout Compute(float width, float height, float left, float bottom, float right, float top) =>
            ScreenLayout.Compute(new Vector2(width, height), new Rect(left, bottom, width - left - right, height - bottom - top));

        // The approved draft: disc centres at x 180, 420, 660 and 900 px of 1080 (a 240 px pitch), faces 144 px.
        [Test]
        public void DiscX_DefaultPitch_TheDraftsCentres()
        {
            float[] draftPixels = { 180f, 420f, 660f, 900f };
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var pixels = (BoosterButtonLayout.DiscX(i, BoosterKinds.Count, sizes.DiscPitch) + Layout.ReferenceHalfWidth) * PixelsPerUnit;
                Assert.AreEqual(draftPixels[i], pixels, 0.5f, "disc " + i);
            }

            Assert.AreEqual(144f, sizes.DiscFaceSize * PixelsPerUnit, 0.5f);
            var first = BoosterButtonLayout.DiscX(0, BoosterKinds.Count, sizes.DiscPitch);
            var last = BoosterButtonLayout.DiscX(BoosterKinds.Count - 1, BoosterKinds.Count, sizes.DiscPitch);
            Assert.AreEqual(0f, (first + last) / 2f, Tolerance, "centred on x = 0");
        }

        [Test]
        public void DiscCenter_TopOnTheRowTop_FaceRectAroundIt()
        {
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var center = BoosterButtonLayout.DiscCenter(i, BoosterKinds.Count, RowTop, sizes);
                var face = BoosterButtonLayout.DiscFaceRect(i, BoosterKinds.Count, RowTop, sizes);

                Assert.AreEqual(RowTop, center.y + sizes.DiscFaceSize / 2f, Tolerance, "the disc's top on the row top");
                Assert.AreEqual(BoosterButtonLayout.CenterLineY(RowTop, sizes), center.y, Tolerance);
                Assert.AreEqual(center.x, face.center.x, Tolerance);
                Assert.AreEqual(center.y, face.center.y, Tolerance);
                Assert.AreEqual(sizes.DiscFaceSize, face.width, Tolerance);
                Assert.AreEqual(sizes.DiscFaceSize, face.height, Tolerance);
            }
        }

        // The tap area is the disc face, a circle: its centre and edge answer, its square's corner does not.
        [Test]
        public void IsOnDisc_TheFaceCircleOnly()
        {
            var center = BoosterButtonLayout.DiscCenter(1, BoosterKinds.Count, RowTop, sizes);
            var radius = sizes.DiscFaceSize / 2f;

            Assert.IsTrue(BoosterButtonLayout.IsOnDisc(center, center, sizes));
            Assert.IsTrue(BoosterButtonLayout.IsOnDisc(center + new Vector2(radius - 0.01f, 0f), center, sizes));
            Assert.IsFalse(BoosterButtonLayout.IsOnDisc(center + new Vector2(radius, radius) * 0.95f, center, sizes), "the square's corner");
            Assert.IsFalse(BoosterButtonLayout.IsOnDisc(center + new Vector2(0f, -radius - 0.01f), center, sizes), "the band under it");
        }

        // The draft: the icon fits about 112 x 100 px (about 78 percent of the disc), lifted about 6 px.
        [Test]
        public void Icon_TheDraftsBoxLiftedAboveTheCentreInsideTheDisc()
        {
            var center = new Vector2(-6f, -14.295f);

            Assert.AreEqual(112f, sizes.IconBox.x * PixelsPerUnit, 0.5f);
            Assert.AreEqual(100f, sizes.IconBox.y * PixelsPerUnit, 0.5f);
            Assert.AreEqual(center.y + sizes.IconLift, BoosterButtonLayout.IconCenter(center, sizes).y, Tolerance);
            Assert.AreEqual(center.x, BoosterButtonLayout.IconCenter(center, sizes).x, Tolerance);
            Assert.LessOrEqual(sizes.IconBox.y / 2f + sizes.IconLift, sizes.DiscFaceSize / 2f, "inside the disc");
        }

        [Test]
        public void FitInsideScale_TheTighterSide()
        {
            Assert.AreEqual(0.5f, SpriteLibrary.FitInsideScale(new Vector2(4f, 2f), new Vector2(2f, 2f)), Tolerance);
            Assert.AreEqual(0.5f, SpriteLibrary.FitInsideScale(new Vector2(2f, 4f), new Vector2(2f, 2f)), Tolerance);
            Assert.AreEqual(2f, SpriteLibrary.FitInsideScale(new Vector2(1f, 1f), new Vector2(2f, 3f)), Tolerance);
        }

        [TestCase(0, 1)]
        [TestCase(9, 1)]
        [TestCase(10, 2)]
        [TestCase(99, 2)]
        [TestCase(100, 3)]
        public void Digits_DecimalDigits(int count, int expected)
        {
            Assert.AreEqual(expected, BoosterButtonLayout.Digits(count));
        }

        // A two-digit count widens the badge's sliced middle; one digit and the "+" use the narrowest face.
        [Test]
        public void BadgeFaceWidth_WidensPerDigit()
        {
            Assert.AreEqual(sizes.BadgeMinWidth, BoosterButtonLayout.BadgeFaceWidth(1, sizes), Tolerance);
            Assert.AreEqual(sizes.BadgeMinWidth + sizes.BadgeDigitWidth, BoosterButtonLayout.BadgeFaceWidth(2, sizes), Tolerance);
            Assert.Greater(BoosterButtonLayout.BadgeFaceWidth(3, sizes), BoosterButtonLayout.BadgeFaceWidth(2, sizes));
        }

        // The draft: the badge's face centre about 50 px right and 50 px below the disc centre.
        [Test]
        public void BadgeCenter_AtTheDiscsLowerRight()
        {
            var center = new Vector2(-6f, -14.295f);

            var badge = BoosterButtonLayout.BadgeCenter(center, sizes);

            Assert.AreEqual(50f, (badge.x - center.x) * PixelsPerUnit, 0.5f);
            Assert.AreEqual(-50f, (badge.y - center.y) * PixelsPerUnit, 0.5f);
            Assert.IsTrue(BoosterButtonLayout.BadgeClearsNextDisc(sizes, BoosterButtonLayout.BadgeFaceWidth(2, sizes)), "two digits clear the next disc");
            Assert.IsFalse(BoosterButtonLayout.BadgeClearsNextDisc(sizes, sizes.DiscPitch), "too wide reaches it");
        }

        // The draft: a locked booster's Lock (36 px) at about +42, +46 px, "Lv N" (30 px) 80 px under the centre (Q answered).
        [Test]
        public void Lock_AtTheUpperRight_LabelUnderTheDisc()
        {
            var center = new Vector2(-6f, -14.295f);

            var lockCenter = BoosterButtonLayout.LockCenter(center, sizes);
            var label = BoosterButtonLayout.LockLabelCenter(center, sizes);

            Assert.AreEqual(36f, sizes.LockIconSize * PixelsPerUnit, 0.5f);
            Assert.AreEqual(42f, (lockCenter.x - center.x) * PixelsPerUnit, 0.5f);
            Assert.AreEqual(46f, (lockCenter.y - center.y) * PixelsPerUnit, 0.5f);
            Assert.AreEqual(center.x, label.x, Tolerance, "centred under the disc");
            Assert.AreEqual(-80f, (label.y - center.y) * PixelsPerUnit, 0.5f);
            Assert.AreEqual(30f, sizes.LockLabelEm * PixelsPerUnit, 0.5f);
            Assert.AreEqual(label.y - sizes.LockLabelEm / 2f, BoosterButtonLayout.LockLabelBottom(center, sizes), Tolerance);
        }

        // The band from the discs' centre line down to the screen bottom; its light edge 5 px down from the same line.
        [Test]
        public void BandAndEdge_FromTheCentreLine()
        {
            const float screenBottom = -17.5f;
            var line = BoosterButtonLayout.CenterLineY(RowTop, sizes);

            var band = BoosterButtonLayout.BandRect(RowTop, screenBottom, 0f, Layout.BoosterBarWidth, sizes);
            var edge = BoosterButtonLayout.BandEdgeRect(RowTop, 0f, Layout.BoosterBarWidth, sizes);

            Assert.AreEqual(line, band.yMax, Tolerance);
            Assert.AreEqual(screenBottom, band.yMin, Tolerance);
            Assert.AreEqual(Layout.BoosterBarWidth, band.width, Tolerance);
            Assert.AreEqual(line, edge.yMax, Tolerance);
            Assert.AreEqual(5f, edge.height * PixelsPerUnit, 0.5f);
            Assert.AreEqual(band.width, edge.width, Tolerance);
            Assert.AreEqual(0f, BoosterButtonLayout.BandRect(RowTop, 0f, 0f, 1f, sizes).height, Tolerance, "never upside down");
        }

        // D61: on every aspect the discs' top is the strip top (the Queue's lower limit), "Lv N" keeps the safe margin,
        // the badge stays above the safe bottom, the row fits the safe width and the band reaches the visible bottom.
        [TestCaseSource(nameof(Screens))]
        public void Row_AnyScreen_DiscsOnTheStripTopLabelInsideTheSafeMargin(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var rowTop = layout.BoosterStripTopY;
            var center = BoosterButtonLayout.DiscCenter(0, BoosterKinds.Count, rowTop, sizes);

            Assert.AreEqual(layout.BoosterStripTopY, center.y + sizes.DiscFaceSize / 2f, Tolerance, name + ": the Queue's lower limit");
            Assert.GreaterOrEqual(BoosterButtonLayout.MarginUnderLabel(rowTop, layout.SafeRect.yMin, sizes), config.BoosterSafeMargin - Tolerance,
                name + ": \"Lv N\" above the safe bottom");
            var badgeBottom = BoosterButtonLayout.BadgeCenter(center, sizes).y - sizes.BadgeFaceHeight / 2f;
            Assert.Greater(badgeBottom, layout.SafeRect.yMin, name + ": the badge above the safe bottom");
            Assert.LessOrEqual(BoosterButtonLayout.RowWidth(BoosterKinds.Count, sizes), layout.SafeRect.width, name);
            var band = BoosterButtonLayout.BandRect(rowTop, layout.VisibleRect.yMin, 0f, Layout.BoosterBarWidth, sizes);
            Assert.AreEqual(layout.VisibleRect.yMin, band.yMin, Tolerance, name + ": down to the visible bottom");
            Assert.LessOrEqual(band.yMin, layout.SafeRect.yMin + Tolerance, name + ": the bottom inset covered");
        }

        // The Queue's peek row is still drawn above the row top and the row after it is not, as with the bar; the band
        // starts lower, at the discs' centre line, so the peek row shows between the discs' upper halves.
        [TestCaseSource(nameof(Screens))]
        public void Row_AnyScreen_QueueLowerLimitIsTheRowTop(
            string name, float width, float height, float left, float bottom, float right, float top)
        {
            var layout = Compute(width, height, left, bottom, right, top);
            var peekRow = layout.QueueCellCenter(0, layout.NormalFullRows, 5).y;
            var rowTop = BoosterButtonLayout.DiscCenter(0, BoosterKinds.Count, layout.BoosterStripTopY, sizes).y + sizes.DiscFaceSize / 2f;

            Assert.AreEqual(peekRow + Layout.QueueBotSize / 2f - rowTop, layout.PeekVisibleHeight, 0.001f, name);
            Assert.AreEqual(layout.HandVisibleBottomY, rowTop, Tolerance, name);
            Assert.Less(BoosterButtonLayout.CenterLineY(rowTop, sizes), rowTop, name + ": the band starts under the row top");
        }

        // The band draws above every Queue and Hand-mode layer, link connectors included, and under the discs.
        [Test]
        public void Sorting_BandOverTheQueueUnderTheDiscs()
        {
            Assert.Greater(Layout.Sorting.BoosterStrip, Layout.Sorting.Bots);
            Assert.Greater(Layout.Sorting.BoosterStrip, Layout.Sorting.LinkConnectorBolt);
            Assert.Greater(Layout.Sorting.BoosterStrip, Layout.Sorting.TubeCount);
            Assert.Greater(Layout.Sorting.BoosterStrip, Layout.Sorting.HandTubeCount);
            Assert.Greater(Layout.Sorting.BoosterStrip, Layout.Sorting.HandLinkConnectorBolt);
            Assert.Less(Layout.Sorting.BoosterStrip, Layout.Sorting.BoosterBar, "the edge over the band");
            Assert.Less(Layout.Sorting.BoosterBar, Layout.Sorting.BoosterDisc);
            Assert.Less(Layout.Sorting.BoosterDisc, Layout.Sorting.BoosterIcon);
            Assert.Less(Layout.Sorting.BoosterIcon, Layout.Sorting.BoosterBadge);
            Assert.Less(Layout.Sorting.BoosterBadge, Layout.Sorting.BoosterBarText);
        }
    }
}
