using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>The map path geometry (Module 31; Module 40: image segments): node centres, segments and the tier pill's room.</summary>
    public sealed class MapPathTests
    {
        private const float Tolerance = 0.0001f;

        // UiConfig's defaults.
        private const float Spacing = 5.2f;
        private const int Pieces = 12;
        private const float Overlap = 0.1f;
        private const float PathWidth = 1.25f;
        private const float NodeSize = 3.2f;
        private const float LargestScale = 1.2f * 1.05f;
        private const float LabelDrop = 1.75f;
        private const float PillHeight = 0.75f;
        private const float PlayDrop = 1.45f;
        private const float PlayHeight = 1.2f;
        private const float PlayGap = 0.04f;

        [Test]
        public void NodeCenter_SwingsAroundTheCentreLine()
        {
            Assert.AreEqual(Vector2.zero, MapPath.NodeCenter(0, Spacing));
            Assert.AreEqual(UiLayout.PathSwing, MapPath.NodeCenter(1, Spacing).x, Tolerance);
            Assert.AreEqual(Spacing, MapPath.NodeCenter(1, Spacing).y, Tolerance);
            Assert.AreEqual(0f, MapPath.NodeCenter(2, Spacing).x, Tolerance);
        }

        // The upright sprite, turned and placed, runs exactly from one node's centre to the next.
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Segment_EndsOnBothNodeCentres(int index)
        {
            var from = MapPath.NodeCenter(index, Spacing);
            var to = MapPath.NodeCenter(index + 1, Spacing);

            var segment = MapPath.Segment(from, to);

            var radians = segment.Degrees * Mathf.Deg2Rad;
            var up = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians));
            Assert.AreEqual(0f, Vector2.Distance(from, segment.Center - up * segment.Length / 2f), 0.001f, "the lower end");
            Assert.AreEqual(0f, Vector2.Distance(to, segment.Center + up * segment.Length / 2f), 0.001f, "the upper end");
        }

        // Module 40: the curve runs through every node centre, whichever gap it is reached from.
        [Test]
        public void Point_WholePositions_AreTheNodeCentres()
        {
            for (var i = 0; i < 9; i++)
            {
                Assert.AreEqual(MapPath.NodeCenter(i, Spacing), MapPath.Point(i, Spacing));
            }
        }

        // No corner: neighbouring pieces turn by a few degrees only, also across a node, and the overlap closes the
        // wedge that opens on the outer side of the turn.
        [Test]
        public void Pieces_SmoothAndClosed()
        {
            const int Gaps = 8;
            for (var i = 1; i < Gaps * Pieces; i++)
            {
                var before = MapPath.Piece((i - 1) / Pieces, (i - 1) % Pieces, Pieces, Spacing, Overlap);
                var after = MapPath.Piece(i / Pieces, i % Pieces, Pieces, Spacing, Overlap);
                var turn = Mathf.Abs(Mathf.DeltaAngle(before.Degrees, after.Degrees));

                Assert.Less(turn, 8f, $"piece {i}");
                Assert.Less(PathWidth / 2f * Mathf.Tan(turn / 2f * Mathf.Deg2Rad), Overlap / 2f, $"piece {i}: each end reaches over its half of the wedge");
            }
        }

        // Four to five whole nodes on a 9:16 screen around the centred current one (Module 40).
        [Test]
        public void Spacing_FiveWholeNodesOnTheReferenceScreen()
        {
            var layout = MenuLayout.From(ScreenLayout.Compute(new Vector2(1080f, 1920f), new Rect(0f, 0f, 1080f, 1920f)), 3.2f);

            Assert.LessOrEqual(2f * Spacing + NodeSize / 2f, layout.Viewport.height / 2f);
            Assert.Greater(3f * Spacing - NodeSize / 2f, layout.Viewport.height / 2f);
        }

        [Test]
        public void Segment_StraightUp_NotTurned()
        {
            var segment = MapPath.Segment(Vector2.zero, new Vector2(0f, 4f));

            Assert.AreEqual(0f, segment.Degrees, 0.001f);
            Assert.AreEqual(4f, segment.Length, Tolerance);
            Assert.AreEqual(new Vector2(0f, 2f), segment.Center);
        }

        // Neighbouring nodes at their largest pulse leave the path visible between them.
        [Test]
        public void Nodes_LargestNextToNormal_PathShowsBetween()
        {
            Assert.Greater(Spacing - NodeSize * LargestScale / 2f - NodeSize / 2f, 1f);
        }

        [Test]
        public void LabelClearsNodeBelow_Defaults_True()
        {
            Assert.IsTrue(MapPath.LabelClearsNodeBelow(Spacing, NodeSize, LabelDrop, PillHeight, LargestScale));
        }

        // Module 40 follow-up: the current node's tier label sits right below the PLAY pill and still clears the node below.
        [Test]
        public void CurrentLabelDrop_BelowThePlayPill_ClearsNodeBelow()
        {
            var drop = MapPath.CurrentLabelDrop(PlayDrop, PlayHeight, PlayGap, PillHeight);

            Assert.AreEqual(PlayDrop + PlayHeight / 2f + PlayGap, drop - PillHeight / 2f, Tolerance, "its top edge under the pill's bottom");
            Assert.IsTrue(MapPath.LabelClearsNodeBelow(Spacing, NodeSize, drop, PillHeight, LargestScale));
        }

        // Module 40 follow-up: the current node's touch area is its square and the PLAY pill, at the node's scale.
        [Test]
        public void IsOnNode_SquareAndPill()
        {
            var pill = new Vector2(3f, PlayHeight);
            var onPill = new Vector2(1.4f, -(PlayDrop + PlayHeight / 2f) * LargestScale + 0.05f);

            Assert.IsTrue(MapPath.IsOnNode(Vector2.zero, NodeSize, Vector2.zero, PlayDrop, 1f));
            Assert.IsTrue(MapPath.IsOnNode(new Vector2(1.9f, 1.9f), NodeSize, Vector2.zero, PlayDrop, LargestScale));
            Assert.IsFalse(MapPath.IsOnNode(new Vector2(1.9f, 1.9f), NodeSize, Vector2.zero, PlayDrop, 1f));
            Assert.IsTrue(MapPath.IsOnNode(onPill, NodeSize, pill, PlayDrop, LargestScale));
            Assert.IsFalse(MapPath.IsOnNode(onPill, NodeSize, Vector2.zero, PlayDrop, LargestScale), "no pill on the other nodes");
            Assert.IsFalse(MapPath.IsOnNode(onPill + new Vector2(1f, 0f), NodeSize, pill, PlayDrop, LargestScale), "beside the pill");
        }

        [Test]
        public void LabelClearsNodeBelow_TooCloseNodes_False()
        {
            Assert.IsFalse(MapPath.LabelClearsNodeBelow(4f, NodeSize, LabelDrop, PillHeight, LargestScale));
        }
    }
}
