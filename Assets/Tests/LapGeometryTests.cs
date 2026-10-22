using System;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class LapGeometryTests
    {
        [Test]
        public void ComputeLapTicks_Defaults_Is330()
        {
            Assert.AreEqual(330, LapGeometry.ComputeLapTicks(Config));
        }

        [Test]
        public void Constructor_Defaults_LapUnitsIsLapTicksTimesUnitsPerTick()
        {
            var lap = new LapGeometry(16, 15, Config);

            Assert.AreEqual(330, lap.LapTicks);
            Assert.AreEqual(330 * LapGeometry.UnitsPerTick, lap.LapUnits);
        }

        [Test]
        public void Segments_Level1Size_CoverLapExactlyOnce()
        {
            var lap = new LapGeometry(16, 15, Config);

            Assert.AreEqual(2 * 16 + 2 * 15 + 5, lap.Segments.Count);
            Assert.AreEqual(0, lap.Segments[0].Start);
            for (var i = 0; i + 1 < lap.Segments.Count; i++)
            {
                Assert.AreEqual(lap.Segments[i].End, lap.Segments[i + 1].Start, $"gap or overlap after segment {i}");
                Assert.LessOrEqual(lap.Segments[i].Start, lap.Segments[i].End);
            }

            Assert.AreEqual(lap.LapUnits, lap.Segments[lap.Segments.Count - 1].End);
        }

        [Test]
        public void Segments_EdgeOrder_FollowsClockwiseLap()
        {
            const int w = 5;
            const int h = 3;
            var lap = new LapGeometry(w, h, Config);
            var s = lap.Segments;

            for (var x = 0; x < w; x++)
            {
                Assert.AreEqual(Edge.Bottom, s[x].Edge);
                Assert.AreEqual(x, s[x].Index, "bottom columns left to right");
            }

            for (var i = 0; i < h; i++)
            {
                Assert.AreEqual(Edge.Right, s[w + 1 + i].Edge);
                Assert.AreEqual(h - 1 - i, s[w + 1 + i].Index, "right rows bottom to top");
            }

            for (var i = 0; i < w; i++)
            {
                Assert.AreEqual(Edge.Top, s[w + h + 2 + i].Edge);
                Assert.AreEqual(w - 1 - i, s[w + h + 2 + i].Index, "top columns right to left");
            }

            for (var y = 0; y < h; y++)
            {
                Assert.AreEqual(Edge.Left, s[2 * w + h + 3 + y].Edge);
                Assert.AreEqual(y, s[2 * w + h + 3 + y].Index, "left rows top to bottom");
            }
        }

        [Test]
        public void Segments_CornersAndGate_HaveNullEdgeAndDoNotFire()
        {
            const int w = 5;
            const int h = 3;
            var lap = new LapGeometry(w, h, Config);
            var nonFiring = new[] { w, w + h + 1, 2 * w + h + 2, 2 * w + 2 * h + 3, 2 * w + 2 * h + 4 };

            foreach (var i in nonFiring)
            {
                Assert.IsNull(lap.Segments[i].Edge, $"segment {i}");
                Assert.IsFalse(lap.Segments[i].IsFiring, $"segment {i}");
                Assert.AreEqual(-1, lap.Segments[i].Index, $"segment {i}");
            }

            var firing = 0;
            foreach (var segment in lap.Segments)
            {
                firing += segment.IsFiring ? 1 : 0;
            }

            Assert.AreEqual(2 * w + 2 * h, firing);
        }

        [Test]
        public void Segments_IntegerBoundaries_MatchFloorOfWeightedShare()
        {
            // 5x2: total weight 21 cells, so cell boundaries are floor(3300 * k / 21)
            // and the first corner is 1.5 cells long.
            var lap = new LapGeometry(5, 2, Config);

            Assert.AreEqual(157, lap.Segments[1].Start);
            Assert.AreEqual(785, lap.Segments[4].End);
            Assert.AreEqual(785, lap.Segments[5].Start);
            Assert.AreEqual(1021, lap.Segments[5].End);
        }

        [Test]
        public void SegmentAt_EveryPosition_AgreesWithTable()
        {
            var lap = new LapGeometry(16, 15, Config);

            for (var p = 0; p < lap.LapUnits; p++)
            {
                var segment = lap.Segments[lap.SegmentAt(p)];
                Assert.IsTrue(segment.Start <= p && p < segment.End, $"position {p} not in {segment}");
            }
        }

        [Test]
        public void SegmentAt_ZeroCornerWeight_NeverReturnsEmptySegment()
        {
            var lap = new LapGeometry(4, 4, ConfigWith(cornerWeightCells: 0, gateWeightCells: 0));

            Assert.AreEqual(lap.Segments[4].Start, lap.Segments[4].End, "corner has zero length");
            for (var p = 0; p < lap.LapUnits; p++)
            {
                Assert.IsTrue(lap.Segments[lap.SegmentAt(p)].IsFiring, $"position {p}");
            }
        }

        [Test]
        public void SegmentAt_OutsideLap_Throws()
        {
            var lap = new LapGeometry(5, 2, Config);

            Assert.Throws<ArgumentOutOfRangeException>(() => lap.SegmentAt(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => lap.SegmentAt(lap.LapUnits));
        }
    }
}
