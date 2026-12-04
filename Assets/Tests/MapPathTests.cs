using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>The map path geometry (Module 31; Module 40: image segments; Module 43: toy faces): node centres, segments, faces and the tier plate's room.</summary>
    public sealed class MapPathTests
    {
        private const float Tolerance = 0.0001f;

        // UiConfig's defaults (Module 43).
        private const float Spacing = 3.65f;
        private const int Pieces = 12;
        private const float Overlap = 0.1f;
        private const float PathWidth = 0.9f;
        private const float NodeSize = 2.73f;
        private const float FaceHeight = 2.57f;
        private const float LargestScale = 1.22f * 1.05f;
        private const float LabelDrop = 1.45f;
        private const float PillHeight = 0.77f;
        private const float TabBarHeight = 2.1f;
        // Module 43 follow-up: the Play button's face sits above the selected tab's icon (top 1.45), its clearance 0.33 and lip 0.23.
        private const float PlayReach = 1.45f + 0.33f + 0.23f + 2.13f;
        private const float ScrollPadding = 0.3f;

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

                // Module 43: the closer spacing turns a little more at the swing's ends.
                Assert.Less(turn, 10f, $"piece {i}");
                Assert.Less(PathWidth / 2f * Mathf.Tan(turn / 2f * Mathf.Deg2Rad), Overlap / 2f, $"piece {i}: each end reaches over its half of the wedge");
            }
        }

        // Module 43: about six gaps between the Play button and the top bar on a 9:16 screen, as in the approved draft.
        [Test]
        public void Spacing_SixGapsAboveThePlayButtonOnTheReferenceScreen()
        {
            var band = MenuLayout.FocusBandHeight(2f * Layout.ReferenceHalfHeight, TabBarHeight, PlayReach, ScrollPadding);

            Assert.GreaterOrEqual(band / Spacing, 6f);
            Assert.Less(band / Spacing, 7f);
        }

        [Test]
        public void Segment_StraightUp_NotTurned()
        {
            var segment = MapPath.Segment(Vector2.zero, new Vector2(0f, 4f));

            Assert.AreEqual(0f, segment.Degrees, 0.001f);
            Assert.AreEqual(4f, segment.Length, Tolerance);
            Assert.AreEqual(new Vector2(0f, 2f), segment.Center);
        }

        // Neighbouring node faces at their largest pulse leave the path visible between them.
        [Test]
        public void Nodes_LargestNextToNormal_PathShowsBetween()
        {
            Assert.Greater(Spacing - FaceHeight * LargestScale / 2f - FaceHeight / 2f, 0.5f);
        }

        // Module 43: the tier plate over the current node's lower edge, at its largest pulse, clears the face below.
        [Test]
        public void LabelClearsNodeBelow_Defaults_True()
        {
            Assert.IsTrue(MapPath.LabelClearsNodeBelow(Spacing, FaceHeight, LabelDrop, PillHeight, LargestScale));
        }

        // Module 43: a node's touch area is its face, at the node's scale; nothing of the shadow room or lip.
        [Test]
        public void IsOnNode_FaceAtItsScale()
        {
            var face = new Vector2(NodeSize, FaceHeight);
            var corner = new Vector2(NodeSize / 2f + 0.1f, FaceHeight / 2f + 0.1f);

            Assert.IsTrue(MapPath.IsOnNode(Vector2.zero, face, 1f));
            Assert.IsTrue(MapPath.IsOnNode(face / 2f, face, 1f), "the face's corner");
            Assert.IsFalse(MapPath.IsOnNode(corner, face, 1f), "just outside the face");
            Assert.IsTrue(MapPath.IsOnNode(corner, face, LargestScale), "inside the enlarged face");
            Assert.IsFalse(MapPath.IsOnNode(new Vector2(0f, -FaceHeight / 2f - 0.1f), face, 1f), "the lip under the face");
        }

        [Test]
        public void LabelClearsNodeBelow_TooCloseNodes_False()
        {
            Assert.IsFalse(MapPath.LabelClearsNodeBelow(3.5f, FaceHeight, LabelDrop, PillHeight, LargestScale));
        }

        // Module 43 second follow-up: picking a node. A band from y 5 to 20, five nodes with their faces at scale 1.
        private static readonly Rect PickBand = Rect.MinMaxRect(-9f, 5f, 9f, 20f);
        private static readonly Vector2[] Faces = { Face, Face, Face, Face, Face };
        private static readonly float[] Scales = { 1f, 1f, 1f, 1f, 1f };
        private static Vector2 Face => new Vector2(NodeSize, FaceHeight);

        private static Vector2 NodeAt(int level, Vector2 origin) => origin + MapPath.NodeCenter(level - 1, Spacing);

        [Test]
        public void PickLevel_NodeInsideTheBand_Picked()
        {
            var origin = new Vector2(0f, 8f);

            Assert.AreEqual(1, MapPath.PickLevel(NodeAt(1, origin), PickBand, origin, Spacing, Faces, Scales));
            Assert.AreEqual(4, MapPath.PickLevel(NodeAt(4, origin), PickBand, origin, Spacing, Faces, Scales));
        }

        // Below the band (the bottom fade around and under the Play button): seen, not picked, even on the node's face.
        [Test]
        public void PickLevel_NodeBelowTheBand_Nothing()
        {
            var origin = new Vector2(0f, 0f);

            Assert.AreEqual(0, MapPath.PickLevel(NodeAt(1, origin), PickBand, origin, Spacing, Faces, Scales));
            Assert.AreEqual(0, MapPath.PickLevel(NodeAt(2, origin), PickBand, origin, Spacing, Faces, Scales), "level 2 at 3.65 is still below");
            Assert.AreEqual(3, MapPath.PickLevel(NodeAt(3, origin), PickBand, origin, Spacing, Faces, Scales), "level 3 at 7.3 is in the band");
        }

        // In the top fade: not picked.
        [Test]
        public void PickLevel_NodeInTheTopFade_Nothing()
        {
            var origin = new Vector2(0f, 8f);

            Assert.Greater(NodeAt(5, origin).y, PickBand.yMax);
            Assert.AreEqual(0, MapPath.PickLevel(NodeAt(5, origin), PickBand, origin, Spacing, Faces, Scales));
        }

        // A node half in the band is picked only on its part inside the band.
        [Test]
        public void PickLevel_NodeAcrossTheEdge_OnlyItsPartInsideTheBand()
        {
            var origin = new Vector2(0f, PickBand.yMin);
            var center = NodeAt(1, origin);

            Assert.AreEqual(1, MapPath.PickLevel(center + new Vector2(0f, 0.5f), PickBand, origin, Spacing, Faces, Scales));
            Assert.AreEqual(0, MapPath.PickLevel(center - new Vector2(0f, 0.5f), PickBand, origin, Spacing, Faces, Scales));
        }

        [Test]
        public void PickLevel_InsideTheBandOffAnyFace_Nothing()
        {
            var origin = new Vector2(0f, 12f);

            Assert.AreEqual(0, MapPath.PickLevel(NodeAt(1, origin) + new Vector2(NodeSize, 0f), PickBand, origin, Spacing, Faces, Scales));
            Assert.AreEqual(0, MapPath.PickLevel(origin + new Vector2(0f, -Spacing), PickBand, origin, Spacing, Faces, Scales), "no level 0");
        }

        // Module 43: the pieces of a gap are gold when the node above it is reached, so the colour changes at the current node.
        [Test]
        public void PathPieces_SplitAtTheCurrentNode()
        {
            var states = new[] { LoopBlast.UI.MapNodeState.Won, LoopBlast.UI.MapNodeState.Won, LoopBlast.UI.MapNodeState.Current,
                LoopBlast.UI.MapNodeState.Locked, LoopBlast.UI.MapNodeState.Locked };
            for (var piece = 0; piece < (states.Length - 1) * Pieces; piece++)
            {
                var gap = MapPath.GapOf(piece, Pieces);
                var isGold = MapNodeStyle.IsPathWalked(states[gap + 1]);

                Assert.AreEqual(gap < 2, isGold, $"piece {piece} in gap {gap}");
            }
        }
    }
}
