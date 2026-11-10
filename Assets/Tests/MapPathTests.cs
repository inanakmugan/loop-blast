using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>The map path geometry (Module 31 follow-up): node centres and connector dots clear of every pad.</summary>
    public sealed class MapPathTests
    {
        private const float Spacing = 4.4f;
        private const float NormalHalf = UiLayout.NodeSize / 2f;

        // The current node at its largest pulse with the UiConfig defaults (1.25 x 1.08).
        private const float LargeHalf = UiLayout.NodeSize * 1.25f * 1.08f / 2f;

        private static Vector2[] Dots(Vector2 from, Vector2 to, float fromHalf, float toHalf, out int count)
        {
            var output = new Vector2[UiLayout.ConnectorDots];
            count = MapPath.ConnectorDots(from, to, fromHalf, toHalf, UiLayout.ConnectorDotSize, output);
            return output;
        }

        // Outside the pad's square including the dot's own radius: a dot can never show through a rounded corner.
        private static void AssertClear(Vector2 dot, Vector2 center, float half, string what)
        {
            var offset = dot - center;
            Assert.Greater(Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)), half + UiLayout.ConnectorDotSize / 2f, what);
        }

        [Test]
        public void NodeCenter_SwingsAroundTheCentreLine()
        {
            Assert.AreEqual(Vector2.zero, MapPath.NodeCenter(0, Spacing));
            Assert.AreEqual(UiLayout.PathSwing, MapPath.NodeCenter(1, Spacing).x, 0.0001f);
            Assert.AreEqual(Spacing, MapPath.NodeCenter(1, Spacing).y, 0.0001f);
            Assert.AreEqual(0f, MapPath.NodeCenter(2, Spacing).x, 0.0001f);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ConnectorDots_NormalNodes_AllPlacedClearOfBothPads(int index)
        {
            var from = MapPath.NodeCenter(index, Spacing);
            var to = MapPath.NodeCenter(index + 1, Spacing);

            var dots = Dots(from, to, NormalHalf, NormalHalf, out var count);

            Assert.AreEqual(UiLayout.ConnectorDots, count);
            foreach (var dot in dots)
            {
                AssertClear(dot, from, NormalHalf, "clear of the lower pad");
                AssertClear(dot, to, NormalHalf, "clear of the upper pad");
            }
        }

        [Test]
        public void ConnectorDots_NextToTheCurrentNode_AllPlacedClearOfItsLargestPulse()
        {
            var from = MapPath.NodeCenter(0, Spacing);
            var to = MapPath.NodeCenter(1, Spacing);

            var dots = Dots(from, to, LargeHalf, NormalHalf, out var count);

            Assert.AreEqual(UiLayout.ConnectorDots, count, "the 4.4 spacing leaves room for every dot");
            foreach (var dot in dots)
            {
                AssertClear(dot, from, LargeHalf, "clear of the current node");
                AssertClear(dot, to, NormalHalf, "clear of the next node");
            }
        }

        [Test]
        public void ConnectorDots_AfterAWin_PreviousNormalNewCurrentLargest_ThreeDotsClearOfBoth()
        {
            // Level 1 won, the marker has moved to level 2: node 1 is back to normal size, node 2 pulses at its largest.
            var previous = MapPath.NodeCenter(0, Spacing);
            var current = MapPath.NodeCenter(1, Spacing);

            var dots = Dots(previous, current, NormalHalf, LargeHalf, out var count);

            Assert.AreEqual(UiLayout.ConnectorDots, count);
            foreach (var dot in dots)
            {
                AssertClear(dot, previous, NormalHalf, "clear of the node just won");
                AssertClear(dot, current, LargeHalf, "clear of the new current node");
            }
        }

        [Test]
        public void ConnectorDots_InOrderAndApart()
        {
            var from = MapPath.NodeCenter(1, Spacing);
            var to = MapPath.NodeCenter(2, Spacing);

            var dots = Dots(from, to, NormalHalf, LargeHalf, out _);

            for (var i = 1; i < dots.Length; i++)
            {
                Assert.Greater(dots[i].y, dots[i - 1].y, "from the lower node up");
                Assert.GreaterOrEqual(Vector2.Distance(dots[i], dots[i - 1]), MapPath.DotPitchInSizes * UiLayout.ConnectorDotSize - 0.0001f);
            }
        }

        [Test]
        public void ConnectorDots_GapTooShort_NoneRatherThanUnderAPad()
        {
            // The old 3.2 spacing next to the current node: no dot fits, so none is drawn.
            Dots(MapPath.NodeCenter(0, 3.2f), MapPath.NodeCenter(1, 3.2f), LargeHalf, NormalHalf, out var count);

            Assert.AreEqual(0, count);
        }
    }
}
