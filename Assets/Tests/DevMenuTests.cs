using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>The development menu's offers and placement (Module 27); its pure rules, no GameObjects.</summary>
    public sealed class DevMenuTests
    {
        private const float Tolerance = 0.0001f;

        // The level label's text box on the title row; the label is centred and short ("Level 50").
        private static Rect LevelLabelBox => RectAround(Layout.LevelLabelPosition, new Vector2(Layout.TextBoxWidth / 2f, Layout.TextBoxHeight / 3f));

        private static Rect DevButtonRect => RectAround(Layout.DevButtonPosition, Layout.DevButtonSize);

        private static Rect ReadoutRect =>
            new Rect(
                Layout.PerfReadoutLeftX,
                Layout.PerfReadoutY - Layout.PerfReadoutBoxSize.y / 2f,
                Layout.PerfReadoutBoxSize.x,
                Layout.PerfReadoutBoxSize.y);

        private static float ConveyorTop => Layout.ConveyorCenter.y + Layout.ConveyorOuterSize / 2f;

        private static Rect RectAround(Vector2 center, Vector2 size) => new Rect(center - size / 2f, size);

        // Module 44: the toy pause button's face (112 x 104 px as drawn) and the title plate's narrowest face, from UiConfig.
        private static readonly Vector2 PauseDrawnFace = new Vector2(112f, 104f);

        private UiConfig config;

        private Rect PauseFace => RectAround(config.PauseFaceCenter, LevelTopLayout.FaceAtWidth(config.PauseFaceWidth, PauseDrawnFace));

        private Rect PlateFace => RectAround(config.TitlePlateCenter, new Vector2(config.TitlePlateMinWidth, config.TitlePlateFaceHeight));

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [TestCase(false, false, false)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, true, true)]
        public void IsButtonShown_OnlyWhenThePanelOffersSomething(bool hasLevels, bool hasAuto, bool expected)
        {
            Assert.AreEqual(expected, DevMenuView.IsButtonShown(hasLevels, hasAuto));
        }

        [TestCase(false, false, 0)]
        [TestCase(true, false, 1)]
        [TestCase(false, true, 1)]
        [TestCase(true, true, 2)]
        public void ItemCount_CountsLevelsAndAuto(bool hasLevels, bool hasAuto, int expected)
        {
            Assert.AreEqual(expected, DevMenuView.ItemCount(hasLevels, hasAuto));
        }

        // Module 31: the Map item, while the Menu scene hosts the level list.
        [TestCase(false, false, true, true, 1)]
        [TestCase(true, false, true, true, 2)]
        [TestCase(true, true, true, true, 3)]
        [TestCase(false, false, false, false, 0)]
        public void ItemCount_WithMap_CountsIt(bool hasLevels, bool hasAuto, bool hasMap, bool isShown, int expected)
        {
            Assert.AreEqual(isShown, DevMenuView.IsButtonShown(hasLevels, hasAuto, hasMap));
            Assert.AreEqual(expected, DevMenuView.ItemCount(hasLevels, hasAuto, hasMap));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void PanelRect_HoldsEveryItemUnderTheDevButton(int itemCount)
        {
            var panel = DevMenuView.PanelRect(itemCount);

            Assert.That(panel.yMax, Is.LessThanOrEqualTo(DevButtonRect.yMin), "under the Dev button");
            Assert.That(panel.xMax, Is.EqualTo(DevButtonRect.xMax).Within(Tolerance), "right-aligned with the Dev button (Module 32)");
            for (var i = 0; i < itemCount; i++)
            {
                var item = RectAround(DevMenuView.ItemCenter(i), Layout.DevItemSize);
                Assert.That(panel.Contains(item.min) && panel.Contains(item.max), "item " + i + " inside the panel");
            }

            Assert.That(panel.xMin, Is.GreaterThanOrEqualTo(-Layout.ReferenceHalfWidth), "inside the reference width");
            Assert.That(panel.xMax, Is.LessThanOrEqualTo(Layout.ReferenceHalfWidth), "inside the reference width");
        }

        [Test]
        public void ItemCenter_ItemsDoNotOverlap()
        {
            var first = RectAround(DevMenuView.ItemCenter(0), Layout.DevItemSize);
            var second = RectAround(DevMenuView.ItemCenter(1), Layout.DevItemSize);

            Assert.IsFalse(first.Overlaps(second));
        }

        [Test]
        public void DevButton_IsOnTheTitleRowClearOfTheLevelLabelPauseAndPlate()
        {
            Assert.That(Layout.DevButtonPosition.y, Is.EqualTo(Layout.LevelLabelPosition.y));
            Assert.IsFalse(DevButtonRect.Overlaps(LevelLabelBox), "clear of Level N");
            Assert.IsFalse(DevButtonRect.Overlaps(PauseFace), "clear of pause");
            Assert.IsFalse(DevButtonRect.Overlaps(PlateFace), "clear of the title plate (Module 44)");
            Assert.That(DevButtonRect.xMax, Is.LessThanOrEqualTo(Layout.ReferenceHalfWidth));
            Assert.That(DevButtonRect.yMax, Is.LessThanOrEqualTo(Layout.ReferenceHalfHeight), "under the top safe edge");
        }

        // Module 44 (D79): the toy pause button at the approved draft's place, clear of the plate, inside the reference area.
        [Test]
        public void PauseButton_ClearOfThePlateAboveTheConveyor()
        {
            Assert.IsFalse(PauseFace.Overlaps(PlateFace), "clear of the title plate");
            Assert.That(PauseFace.xMin, Is.GreaterThanOrEqualTo(-Layout.ReferenceHalfWidth));
            Assert.That(PauseFace.yMax, Is.LessThanOrEqualTo(Layout.ReferenceHalfHeight));
            Assert.That(PauseFace.yMin, Is.GreaterThan(ConveyorTop), "the face above the Conveyor");
            Assert.That(PlateFace.yMin, Is.GreaterThan(ConveyorTop), "the plate's face above the Conveyor");
        }

        // Module 44: the toy pause button reaches lower than the round one did, so the readout moved above it.
        [Test]
        public void FpsReadout_SitsAboveThePauseButtonAndPlateClearOfDevAndUnderTheTop()
        {
            Assert.IsFalse(ReadoutRect.Overlaps(PauseFace), "clear of the pause button");
            Assert.IsFalse(ReadoutRect.Overlaps(PlateFace), "clear of the title plate");
            Assert.That(ReadoutRect.yMax, Is.LessThanOrEqualTo(Layout.ReferenceHalfHeight), "under the top edge");
            Assert.That(ReadoutRect.xMin, Is.GreaterThanOrEqualTo(-Layout.ReferenceHalfWidth), "inside the reference width");
            Assert.IsFalse(ReadoutRect.Overlaps(DevButtonRect), "clear of Dev");
        }

        [Test]
        public void Sorting_PanelDrawsOverTheReadoutAndEverythingOverTheOverlay()
        {
            Assert.Greater(Layout.Sorting.DevPanel, Layout.Sorting.PerfReadout);
            Assert.Greater(Layout.Sorting.DevItem, Layout.Sorting.DevPanel);
            Assert.Greater(Layout.Sorting.DevItemText, Layout.Sorting.DevItem);
            Assert.Greater(Layout.Sorting.DevButton, Layout.Sorting.OverlayText);
        }

        // Module 27: the strip covers the Hand-mode peek row, so it draws above every Hand Queue layer.
        [Test]
        public void Sorting_BoosterStripDrawsAboveTheHandQueueAndUnderTheBanners()
        {
            Assert.Greater(Layout.Sorting.BoosterStrip, Layout.Sorting.HandTubeCount);
            Assert.Greater(Layout.Sorting.BoosterStrip, Layout.Sorting.HandBotText);
            Assert.Greater(Layout.Sorting.BoosterStrip, Layout.Sorting.HandPanel);
            Assert.Greater(Layout.Sorting.TrayFlight, Layout.Sorting.BoosterBarText);
            Assert.Greater(Layout.Sorting.Banner, Layout.Sorting.TrayFlight);
            Assert.Greater(Layout.Sorting.Overlay, Layout.Sorting.BannerText);
        }
    }
}
