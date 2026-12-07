using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 49 (D84): the Super bot's zigzag path, its fixed sweep time and its pose.</summary>
    public sealed class SuperBotSweepTests
    {
        private const float Tolerance = 0.0001f;
        private const float LaunchSeconds = 0.35f;
        private const float SweepSeconds = 1.3f;
        private const float ExitSeconds = 0.35f;
        private const float TiltDegrees = 10f;
        private const float ExitY = 30f;
        private static readonly SuperBotPoint Launcher = new SuperBotPoint(3f, -10f);

        [Test]
        public void Plan_RowsWithTheColor_FlownBottomFirst()
        {
            var sweep = Plan(Cells((1, 0), (4, 4), (2, 2)), 6, 5);

            Assert.AreEqual(3, sweep.PassCount);
            Assert.AreEqual(4f, sweep.PassRow(0), Tolerance);
            Assert.AreEqual(2f, sweep.PassRow(1), Tolerance);
            Assert.AreEqual(0f, sweep.PassRow(2), Tolerance);
        }

        [Test]
        public void Plan_Passes_ZigzagStartingLeftToRight()
        {
            var sweep = Plan(Cells((1, 0), (4, 4), (2, 2)), 6, 5);

            Assert.IsTrue(SuperBotSweep.IsRightward(0));
            Assert.IsFalse(SuperBotSweep.IsRightward(1));
            Assert.IsTrue(SuperBotSweep.IsRightward(2));
            Assert.AreEqual(0f, sweep.PassPoint(0, 0f).X, Tolerance, "pass 0 starts at the left edge");
            Assert.AreEqual(6f, sweep.PassPoint(0, 1f).X, Tolerance, "and ends at the right edge");
            Assert.AreEqual(6f, sweep.PassPoint(1, 0f).X, Tolerance, "pass 1 starts where pass 0 ended");
            Assert.AreEqual(0f, sweep.PassPoint(1, 1f).X, Tolerance);
        }

        [Test]
        public void Plan_EmptyRows_AreSkipped()
        {
            var sweep = Plan(Cells((0, 1), (3, 5)), 4, 7);

            Assert.AreEqual(2, sweep.PassCount);
            Assert.AreEqual(0, sweep.PassOfRow(5));
            Assert.AreEqual(1, sweep.PassOfRow(1));
            Assert.AreEqual(-1, sweep.PassOfRow(3));
        }

        [Test]
        public void Plan_OneRow_IsOnePassWithoutTurn()
        {
            var sweep = Plan(Cells((0, 2), (5, 2)), 6, 5);

            Assert.AreEqual(1, sweep.PassCount);
            Assert.AreEqual(0f, sweep.TurnSeconds, Tolerance);
            Assert.AreEqual(SweepSeconds, sweep.PassSeconds, Tolerance);
        }

        [TestCase(5, 2f)]
        [TestCase(6, 2.5f)]
        public void Plan_NoCube_OnePassOverTheMiddleRow(int height, float middle)
        {
            var sweep = Plan(new List<Coord>(), 6, height);

            Assert.AreEqual(1, sweep.PassCount);
            Assert.AreEqual(middle, sweep.PassRow(0), Tolerance);
            Assert.IsTrue(SuperBotSweep.IsRightward(0));
        }

        // Twelve rows, five passes: bands of 3, 3, 2, 2, 2 rows from the bottom, each flown at its middle.
        [Test]
        public void Plan_MoreRowsThanMaxPasses_BandsOfNearEqualSizeInOrder()
        {
            var cells = new List<Coord>();
            for (var y = 0; y < 12; y++)
            {
                cells.Add(new Coord(y % 3, y));
            }

            var sweep = Plan(cells, 3, 12);

            Assert.AreEqual(5, sweep.PassCount);
            int[] expected = { 4, 4, 3, 3, 2, 2, 1, 1, 1, 0, 0, 0 };
            for (var y = 0; y < 12; y++)
            {
                Assert.AreEqual(expected[y], sweep.PassOfRow(y), $"row {y}");
            }

            Assert.AreEqual(10f, sweep.PassRow(0), Tolerance);
            Assert.AreEqual(7f, sweep.PassRow(1), Tolerance);
            Assert.AreEqual(4.5f, sweep.PassRow(2), Tolerance);
            Assert.AreEqual(0.5f, sweep.PassRow(4), Tolerance);
        }

        [Test]
        public void Plan_FiveRows_OnePassPerRowAsTheSpecSays()
        {
            var sweep = Plan(Cells((0, 0), (0, 1), (0, 2), (0, 3), (0, 4)), 2, 5);

            Assert.AreEqual(5, sweep.PassCount);
            for (var y = 0; y < 5; y++)
            {
                Assert.AreEqual(4 - y, sweep.PassOfRow(y));
            }
        }

        // D84: the sweep time is fixed; a large board does not lengthen the flight.
        [TestCase(1, 6, 5)]
        [TestCase(3, 6, 5)]
        [TestCase(5, 20, 21)]
        [TestCase(28, 40, 40)]
        public void Plan_AnyBoard_SweepLastsSweepSeconds(int rowCount, int width, int height)
        {
            var cells = new List<Coord>();
            for (var y = 0; y < rowCount; y++)
            {
                cells.Add(new Coord(0, height - 1 - y));
            }

            var sweep = Plan(cells, width, height);

            var turns = sweep.PassCount - 1;
            Assert.AreEqual(SweepSeconds, sweep.PassCount * sweep.PassSeconds + turns * sweep.TurnSeconds, Tolerance);
            Assert.AreEqual(LaunchSeconds + SweepSeconds + ExitSeconds, sweep.TotalSeconds, Tolerance);
        }

        [Test]
        public void Plan_ManyTurns_TurnsTakeAtMostTheirShare()
        {
            var cells = new List<Coord>();
            for (var y = 0; y < 28; y++)
            {
                cells.Add(new Coord(0, y));
            }

            var sweep = new SuperBotSweep();
            sweep.Plan(cells, 40, 40, Frame(), Timing(40));

            Assert.AreEqual(28, sweep.PassCount);
            Assert.AreEqual(SweepSeconds * 0.4f / 27, sweep.TurnSeconds, Tolerance);
            Assert.Less(sweep.TurnSeconds, 0.08f);
        }

        [Test]
        public void Pose_EverySegmentBoundary_IsContinuous()
        {
            var sweep = Plan(Cells((1, 0), (4, 4), (2, 2)), 6, 5);
            var boundaries = new List<float> { sweep.SweepStart, sweep.SweepEnd };
            for (var pass = 0; pass < sweep.PassCount; pass++)
            {
                boundaries.Add(sweep.PassStart(pass));
                boundaries.Add(sweep.PassStart(pass) + sweep.PassSeconds);
            }

            const float step = 0.00005f;
            foreach (var time in boundaries)
            {
                var before = sweep.Pose(time - step);
                var after = sweep.Pose(time + step);
                Assert.AreEqual(before.Position.X, after.Position.X, 0.01f, $"x at {time}");
                Assert.AreEqual(before.Position.Y, after.Position.Y, 0.01f, $"y at {time}");
                Assert.AreEqual(before.TiltDegrees, after.TiltDegrees, 0.05f, $"tilt at {time}");
            }
        }

        [Test]
        public void Pose_FlightEnds_StartAtTheLauncherEndAboveTheExitHeight()
        {
            var sweep = Plan(Cells((1, 0), (4, 4)), 6, 5);

            var start = sweep.Pose(0f);
            var end = sweep.Pose(sweep.TotalSeconds);

            Assert.AreEqual(Launcher.X, start.Position.X, Tolerance);
            Assert.AreEqual(Launcher.Y, start.Position.Y, Tolerance);
            Assert.AreEqual(ExitY, end.Position.Y, Tolerance);
            Assert.AreEqual(0f, end.TiltDegrees, Tolerance, "upright as it leaves");
        }

        [Test]
        public void Pose_OnAPass_FliesAboveTheRowAndLeansIntoTheMotion()
        {
            var sweep = Plan(Cells((1, 0), (4, 4)), 6, 5);

            var rightward = sweep.Pose(sweep.PassStart(0) + sweep.PassSeconds / 2);
            var leftward = sweep.Pose(sweep.PassStart(1) + sweep.PassSeconds / 2);

            Assert.AreEqual(-TiltDegrees, rightward.TiltDegrees, Tolerance, "moving right leans clockwise");
            Assert.AreEqual(TiltDegrees, leftward.TiltDegrees, Tolerance);
            Assert.AreEqual(3f, rightward.Position.X, Tolerance, "half way across a 6-wide board");

            // Row 4's centre is 4.5 Cells below the top (0), plus 0.6 Cells of height.
            Assert.AreEqual(-4.5f + 0.6f, rightward.Position.Y, Tolerance);
        }

        [Test]
        public void Pose_Launch_StretchesMidRiseAndIsInShapeAtBothEnds()
        {
            var sweep = Plan(Cells((1, 0)), 6, 5);

            var start = sweep.Pose(0f);
            var middle = sweep.Pose(LaunchSeconds / 2);
            var end = sweep.Pose(LaunchSeconds);

            Assert.AreEqual(1f, start.ScaleX, Tolerance);
            Assert.AreEqual(1f, start.ScaleY, Tolerance);
            Assert.AreEqual(0.85f, middle.ScaleX, Tolerance);
            Assert.AreEqual(1.15f, middle.ScaleY, Tolerance);
            Assert.AreEqual(1f, end.ScaleX, Tolerance);
            Assert.AreEqual(1f, end.ScaleY, Tolerance);
        }

        [Test]
        public void Plan_CellOutsideTheBoard_Throws()
        {
            var sweep = new SuperBotSweep();

            Assert.Throws<ArgumentException>(() => sweep.Plan(Cells((6, 0)), 6, 5, Frame(), Timing(5)));
        }

        [Test]
        public void PitchAt_ShotNumbers_StepThroughTheSequenceAndWrap()
        {
            var steps = new[] { 1f, 1.03f, 1.06f };

            Assert.AreEqual(1f, SuperBotSweep.PitchAt(steps, 0), Tolerance);
            Assert.AreEqual(1.06f, SuperBotSweep.PitchAt(steps, 2), Tolerance);
            Assert.AreEqual(1f, SuperBotSweep.PitchAt(steps, 3), Tolerance);
            Assert.AreEqual(1.03f, SuperBotSweep.PitchAt(steps, 7), Tolerance);
        }

        [Test]
        public void PitchAt_NoSteps_Throws()
        {
            Assert.Throws<ArgumentException>(() => SuperBotSweep.PitchAt(new float[0], 0));
        }

        /// <summary>The Module 49 defaults with <paramref name="maxPasses"/> passes.</summary>
        internal static SuperBotTiming Timing(int maxPasses) =>
            new SuperBotTiming(LaunchSeconds, SweepSeconds, ExitSeconds, 0.08f, 0.4f, maxPasses, 0.12f, 0.6f, 0.8f, 2f, TiltDegrees, 0.15f);

        /// <summary>A board whose top-left corner is the origin, one world unit per Cell.</summary>
        internal static SuperBotFrame Frame() => new SuperBotFrame(0f, 0f, 1f, Launcher, ExitY);

        internal static List<Coord> Cells(params (int X, int Y)[] cells)
        {
            var list = new List<Coord>();
            foreach (var (x, y) in cells)
            {
                list.Add(new Coord(x, y));
            }

            return list;
        }

        private static SuperBotSweep Plan(List<Coord> cells, int width, int height)
        {
            var sweep = new SuperBotSweep();
            sweep.Plan(cells, width, height, Frame(), Timing(5));
            return sweep;
        }
    }
}
