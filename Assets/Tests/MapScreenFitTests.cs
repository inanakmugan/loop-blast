using System.Linq;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 48 (D83, spec section 4): at UiConfig's defaults nothing on the map screen leaves the screen or overlaps on
    /// any D61 aspect, with and without the notch and home bar insets; each part that does not fit is named.
    /// </summary>
    public sealed class MapScreenFitTests
    {
        private const float Tolerance = 1e-3f;

        private UiConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        private MenuLayout Layout(float width, float height, float homeBar, float notch) =>
            MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), new Rect(0f, homeBar, width, height - homeBar - notch)),
                config.TabBarHeight, config.TabStripHeight, config.TabSelectedReach);

        // The D61 aspects: width, height, home bar, notch (px).
        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1080f, 2400f, 0f, 0f)]
        [TestCase(1080f, 2520f, 0f, 0f)]
        [TestCase(1170f, 2532f, 0f, 0f)]
        [TestCase(1170f, 2532f, 141f, 102f)]
        [TestCase(1080f, 2400f, 96f, 80f)]
        [TestCase(1920f, 1080f, 0f, 0f)]
        public void Defaults_FitOnEveryD61Aspect(float width, float height, float homeBar, float notch)
        {
            var problems = MapScreenFit.Problems(Layout(width, height, homeBar, notch), config.MapFitSizes);

            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        // The selected plate's lowest drawn point stays 24 px above the bottom safe edge on every aspect: 0.49 units
        // (29 px at 60 px per unit), the same above a home bar since the bar stands on the safe edge.
        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1170f, 2532f, 141f, 102f)]
        [TestCase(1920f, 1080f, 0f, 0f)]
        public void SelectedPlate_AboveTheBottomSafeEdgeByTheMargin(float width, float height, float homeBar, float notch)
        {
            var layout = Layout(width, height, homeBar, notch);
            var face = TabBarLayout.SelectedFace(layout.TabBar, layout.TabButton(1, 3).x, new Vector2(config.TabSelectedWidth, config.TabSelectedHeight),
                config.TabRaise);

            var bottom = TabBarLayout.SelectedShapeBottom(face, config.TabSelectedLowerReach) - layout.Safe.yMin;

            Assert.AreEqual(0.4895f, bottom, Tolerance);
            Assert.GreaterOrEqual(bottom, config.TabBottomMargin);
        }

        // The path's swing (Module 48 follow-up nodes): a node or tier plate reaches 4.60 from the column's centre at its
        // largest, 0.57 (34 px) inside the side discs' inner edge at 5.17, on every aspect.
        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1170f, 2532f, 141f, 102f)]
        [TestCase(1920f, 1080f, 0f, 0f)]
        public void PathSwing_ClearOfTheSideButtons(float width, float height, float homeBar, float notch)
        {
            var sizes = config.MapFitSizes;

            var reach = MapScreenFit.PathReach(sizes);
            var limit = MapScreenFit.PathLimit(Layout(width, height, homeBar, notch), sizes);

            Assert.AreEqual(2.6f + 3.46f * 1.1f * 1.05f / 2f, reach, Tolerance, "the tier plate is wider than the node");
            Assert.AreEqual(9f - 0.5f - 3.33f, limit, Tolerance, "the discs' inner edge");
            Assert.AreEqual(0.572f, limit - reach, Tolerance, "34 px clear");
        }

        // Module 48 follow-up: the current node rests low on every aspect, its lowest point (the face, or the tier plate
        // on Hard and Very Hard levels) one rest gap above the Play button's top, and its face inside the pick band.
        [TestCase(1080f, 1920f, 0f, 0f, false)]
        [TestCase(1080f, 1920f, 0f, 0f, true)]
        [TestCase(1080f, 2520f, 0f, 0f, false)]
        [TestCase(1170f, 2532f, 141f, 102f, true)]
        [TestCase(1920f, 1080f, 0f, 0f, true)]
        public void RestingNode_OneGapAbovePlay_InsideThePickBand(float width, float height, float homeBar, float notch, bool hasTierPlate)
        {
            var layout = Layout(width, height, homeBar, notch);
            var sizes = config.MapFitSizes;
            var play = layout.PlayButton(config.PlayButtonSize, config.PlayButtonFaceLift);
            var band = layout.PickBand(true, play.yMax, config.EdgeFadeBottomHeight, config.EdgeFadeTopHeight);

            var center = MapScreenFit.RestingCenterY(layout, sizes, hasTierPlate);

            Assert.AreEqual(play.yMax + config.CurrentNodeRestGap, center - config.CurrentNodeReachBelow(hasTierPlate), Tolerance);
            Assert.Greater(center - config.NodeFaceHeight * config.CurrentNodeLargestScale / 2f, band.yMin, "the face above the band's bottom");
            Assert.Less(center + config.NodeFaceHeight * config.CurrentNodeLargestScale / 2f, band.yMax, "and under its top");
            Assert.AreEqual(11.285f + (hasTierPlate ? 0.71f : 0f), center - layout.Safe.yMin, 1e-2f, "above the bottom safe edge");
        }

        // Each part that leaves the screen or overlaps is named.
        [Test]
        public void Problems_EachPartNamed()
        {
            var layout = Layout(1080f, 1920f, 0f, 0f);
            var d = config.MapFitSizes;
            var broken = new MapFitSizes(d.TopBar, d.SideSize, 13f, d.SideLabelDrop, d.SideLabelHeight, d.SideLabelMinWidth, new Vector2(20f, d.PlaySize.y),
                d.PlayFaceLift, d.PlayLip, d.PlayFaceLift, d.PlayIconClearance, new Vector2(7f, 4.5f), d.TabRaise, d.TabSelectedLowerReach,
                d.TabBottomMargin, d.TabCount, 4f, d.NodeWidth, d.NodeLabelMaxWidth, d.NodeLargestScale, new Vector2(16f, 24f), d.PageTitleReach,
                d.PageLip, d.NodeFaceHeight, d.NodeLabelDrop, d.NodeLabelHeight, 20f, d.TopFadeHeight);

            var problems = string.Join("\n", MapScreenFit.Problems(layout, broken));

            StringAssert.Contains("lowest label reaches the Play button", problems);
            StringAssert.Contains("Play button (20 wide) leaves the column", problems);
            StringAssert.Contains("Play button reaches the selected tab's icon", problems);
            StringAssert.Contains("raised plate leaves the screen", problems);
            StringAssert.Contains("raised plate reaches", problems);
            StringAssert.Contains("past the side buttons", problems);
            StringAssert.Contains("does not fit its page area", problems);
            StringAssert.Contains("resting current node with its tier plate reaches", problems);
        }

        // A resting node that would reach into the Play button (a negative gap) is named.
        [Test]
        public void Problems_RestingNodeIntoThePlayButton_Named()
        {
            var layout = Layout(1080f, 1920f, 0f, 0f);
            var d = config.MapFitSizes;
            var broken = new MapFitSizes(d.TopBar, d.SideSize, d.SideGap, d.SideLabelDrop, d.SideLabelHeight, d.SideLabelMinWidth, d.PlaySize,
                d.PlayFaceLift, d.PlayLip, d.SelectedIconTop, d.PlayIconClearance, d.TabSelectedSize, d.TabRaise, d.TabSelectedLowerReach,
                d.TabBottomMargin, d.TabCount, d.PathSwing, d.NodeWidth, d.NodeLabelMaxWidth, d.NodeLargestScale, d.PageSize, d.PageTitleReach,
                d.PageLip, d.NodeFaceHeight, d.NodeLabelDrop, d.NodeLabelHeight, -1f, d.TopFadeHeight);

            StringAssert.Contains("reaches the Play button", string.Join("\n", MapScreenFit.Problems(layout, broken)));
        }

        // A top bar whose parts overlap is named.
        [Test]
        public void Problems_TopBarOverlap_Named()
        {
            var layout = Layout(1080f, 1920f, 0f, 0f);
            var d = config.MapFitSizes;
            var t = d.TopBar;
            var wideAvatar = new TopBarSizes(t.Margin, t.Gap, t.PillHeight, t.IconSize, t.IconOverlap, t.PlusSize, t.SettingsSize, t.TextGap, t.PlusInset, 12f);
            var broken = new MapFitSizes(wideAvatar, d.SideSize, d.SideGap, d.SideLabelDrop, d.SideLabelHeight, d.SideLabelMinWidth, d.PlaySize,
                d.PlayFaceLift, d.PlayLip, d.SelectedIconTop, d.PlayIconClearance, d.TabSelectedSize, d.TabRaise, d.TabSelectedLowerReach,
                d.TabBottomMargin, d.TabCount, d.PathSwing, d.NodeWidth, d.NodeLabelMaxWidth, d.NodeLargestScale, d.PageSize, d.PageTitleReach,
                d.PageLip, d.NodeFaceHeight, d.NodeLabelDrop, d.NodeLabelHeight, d.RestGap, d.TopFadeHeight);

            Assert.IsTrue(MapScreenFit.Problems(layout, broken).Any(p => p.Contains("top bar")));
        }
    }
}
