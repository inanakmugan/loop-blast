using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>The map path geometry (Module 31; Module 40: image segments; Module 43: toy faces): node centres, segments, faces and the tier plate's room.</summary>
    public sealed class MapPathTests
    {
        private const float Tolerance = 0.0001f;

        // UiConfig's defaults (Module 48 follow-up: 190 px nodes 300 px apart).
        private const float Spacing = 5f;
        private const int Pieces = 12;
        private const float Overlap = 0.1f;
        private const float PathWidth = 0.9f;
        private const float NodeSize = 3f;
        private const float FaceHeight = 2.82f;
        private const float CurrentScale = 1.1f;
        private const float LargestScale = CurrentScale * 1.05f;
        private const float LabelDrop = 1.6f;
        private const float PillHeight = 0.85f;
        private const float TabBarHeight = 3.83f;
        // Module 43 follow-up: the Play button's face sits above the selected tab's icon (Module 48: top 1.827), its
        // clearance 0.33 and lip 0.3; the face is 2.77 tall.
        private const float PlayReach = 1.82675f + 0.33f + 0.3f + 2.77f;
        private const float RestGap = 0.6f;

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

                // Module 43: the closer spacing turned a little more at the swing's ends; Module 48's wider one turns less.
                Assert.Less(turn, 10f, $"piece {i}");
                Assert.Less(PathWidth / 2f * Mathf.Tan(turn / 2f * Mathf.Deg2Rad), Overlap / 2f, $"piece {i}: each end reaches over its half of the wedge");
            }
        }

        // Module 48 follow-up: about four gaps between the Play button and the top bar on a 9:16 screen, so four to five
        // nodes show at once.
        [Test]
        public void Spacing_AboutFourGapsAboveThePlayButtonOnTheReferenceScreen()
        {
            var band = MenuLayout.BandAbovePlay(2f * Layout.ReferenceHalfHeight, TabBarHeight, PlayReach);

            Assert.GreaterOrEqual(band / Spacing, 4f);
            Assert.Less(band / Spacing, 5f);
        }

        // Module 48 follow-up: the current node reaches its face's lower edge below its centre, or its tier plate's when
        // it has one and the plate hangs lower.
        [Test]
        public void ReachBelow_FaceOrTierPlate()
        {
            Assert.AreEqual(FaceHeight / 2f * LargestScale, MapPath.ReachBelow(FaceHeight, LabelDrop, PillHeight, LargestScale, false), Tolerance);
            Assert.AreEqual((LabelDrop + PillHeight / 2f) * LargestScale, MapPath.ReachBelow(FaceHeight, LabelDrop, PillHeight, LargestScale, true), Tolerance);
            Assert.AreEqual(2f, MapPath.ReachBelow(4f, 0.1f, 0.1f, 1f, true), Tolerance, "a plate inside the face adds nothing");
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

        // Module 48 follow-up: the pick band of the 9:16 map, from the Play button's top (9.057 above the safe bottom) to the
        // top fade's lower edge (27.6), with level 3 current and resting low: its face's lower edge at its largest pulse one
        // rest gap above the Play button (centre 11.285).
        private const float PlayTop = 9.05675f;
        private static readonly Rect PickBand = Rect.MinMaxRect(-9f, PlayTop, 9f, 27.6f);
        private static readonly float FocusY = MenuLayout.RestFocusY(PlayTop, RestGap, FaceHeight * LargestScale / 2f);
        private static readonly Vector2[] Faces = { Face, Face, Face, Face, Face, Face, Face };
        private static readonly float[] Scales = { 1f, 1f, CurrentScale, 1f, 1f, 1f, 1f };
        private static Vector2 Face => new Vector2(NodeSize, FaceHeight);
        private static readonly Vector2 FocusOnLevel3 = new Vector2(0f, FocusY - 2f * Spacing);

        private static Vector2 NodeAt(int level, Vector2 origin) => origin + MapPath.NodeCenter(level - 1, Spacing);

        // The current node and the three coming levels above it are picked: four nodes in the band at 9:16.
        [Test]
        public void PickLevel_CurrentAndTheComingLevels_Picked()
        {
            var origin = FocusOnLevel3;

            Assert.AreEqual(11.285f, NodeAt(3, origin).y, 1e-3f, "the current node rests low");
            Assert.AreEqual(3, MapPath.PickLevel(NodeAt(3, origin), PickBand, origin, Spacing, Faces, Scales));
            Assert.AreEqual(4, MapPath.PickLevel(NodeAt(4, origin), PickBand, origin, Spacing, Faces, Scales));
            Assert.AreEqual(5, MapPath.PickLevel(NodeAt(5, origin), PickBand, origin, Spacing, Faces, Scales));
            Assert.AreEqual(6, MapPath.PickLevel(NodeAt(6, origin), PickBand, origin, Spacing, Faces, Scales));
            Assert.Greater(NodeAt(3, origin).y - FaceHeight * CurrentScale / 2f, PickBand.yMin, "the current node wholly inside the band");
        }

        // Below the band (the bottom fade around and under the Play button): the passed level shows, not picked.
        [Test]
        public void PickLevel_PassedLevelBelowTheBand_Nothing()
        {
            var origin = FocusOnLevel3;

            Assert.Less(NodeAt(2, origin).y, PickBand.yMin, "level 2 at 6.29 behind the Play button");
            Assert.AreEqual(0, MapPath.PickLevel(NodeAt(2, origin), PickBand, origin, Spacing, Faces, Scales));
            Assert.AreEqual(0, MapPath.PickLevel(NodeAt(1, origin), PickBand, origin, Spacing, Faces, Scales));
        }

        // In the top fade: not picked.
        [Test]
        public void PickLevel_NodeInTheTopFade_Nothing()
        {
            var origin = FocusOnLevel3;

            Assert.Greater(NodeAt(7, origin).y, PickBand.yMax);
            Assert.AreEqual(0, MapPath.PickLevel(NodeAt(7, origin), PickBand, origin, Spacing, Faces, Scales));
        }

        // Module 48: halfway between two nodes 5 apart is off both faces, so nothing is picked.
        [Test]
        public void PickLevel_BetweenTwoNodes_Nothing()
        {
            var origin = FocusOnLevel3;
            var between = (NodeAt(3, origin) + NodeAt(4, origin)) / 2f;

            Assert.IsTrue(PickBand.Contains(between));
            Assert.AreEqual(0, MapPath.PickLevel(between, PickBand, origin, Spacing, Faces, Scales));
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
