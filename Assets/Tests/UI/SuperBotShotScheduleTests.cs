using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 49 (D84): one shot per removed Cube, in path order, all inside the sweep.</summary>
    public sealed class SuperBotShotScheduleTests
    {
        private const float Tolerance = 0.0001f;

        // The plan's worked example: a 6 x 5 board, three rows, defaults.
        [Test]
        public void Build_WorkedExample_FiresAndLandsAtThePlannedTimes()
        {
            var shots = Build(SuperBotSweepTests.Cells((1, 4), (4, 4), (2, 2), (5, 2), (0, 0)), 6, 5, out var sweep);

            Assert.AreEqual(0.08f, sweep.TurnSeconds, Tolerance);
            Assert.AreEqual(0.38f, sweep.PassSeconds, Tolerance);
            AssertShot(shots[0], 1, 4, 0.445f, 0.565f);
            AssertShot(shots[1], 4, 4, 0.635f, 0.755f);
            AssertShot(shots[2], 5, 2, 0.81f + 0.38f / 12f, 0.93f + 0.38f / 12f);
            AssertShot(shots[3], 2, 2, 0.81f + 0.38f * 7f / 12f, 0.93f + 0.38f * 7f / 12f);
            AssertShot(shots[4], 0, 0, 1.27f + 0.38f / 12f, 1.39f + 0.38f / 12f);
        }

        [Test]
        public void Build_EveryCube_ShotExactlyOnceAndNumberedInOrder()
        {
            var cells = Scatter(20, 21);

            var shots = Build(cells, 20, 21, out _);

            Assert.AreEqual(cells.Count, shots.Count);
            var seen = new HashSet<Coord>();
            for (var i = 0; i < shots.Count; i++)
            {
                Assert.IsTrue(seen.Add(shots[i].Cell), $"{shots[i].Cell} twice");
                Assert.AreEqual(i, shots[i].Number);
            }
        }

        [Test]
        public void Build_Shots_InPathOrder()
        {
            var shots = Build(Scatter(20, 21), 20, 21, out _);

            for (var i = 1; i < shots.Count; i++)
            {
                var a = shots[i - 1];
                var b = shots[i];
                Assert.LessOrEqual(a.FireSeconds, b.FireSeconds);
                if (a.FireSeconds == b.FireSeconds)
                {
                    // Same column of one band: the row nearest the bottom first.
                    Assert.Greater(a.Cell.Y, b.Cell.Y);
                }
            }
        }

        [TestCase(6, 5)]
        [TestCase(20, 21)]
        [TestCase(40, 40)]
        public void Build_AnyBoard_FiresInsideTheSweepAndLandsBeforeTheEnd(int width, int height)
        {
            var shots = Build(Scatter(width, height), width, height, out var sweep);

            foreach (var shot in shots)
            {
                Assert.GreaterOrEqual(shot.FireSeconds, sweep.SweepStart - Tolerance);
                Assert.LessOrEqual(shot.FireSeconds, sweep.SweepEnd + Tolerance);
                Assert.AreEqual(shot.FireSeconds + 0.12f, shot.LandSeconds, Tolerance);
                Assert.LessOrEqual(shot.LandSeconds, sweep.TotalSeconds + Tolerance);
            }
        }

        // A band fires at every Cube of its rows when the bot is over the Cube's column, whatever its row.
        [Test]
        public void Build_Band_FiresEveryRowOfTheBandOverTheColumn()
        {
            var cells = new List<Coord>();
            for (var y = 0; y < 10; y++)
            {
                cells.Add(new Coord(2, y));
            }

            var shots = Build(cells, 4, 10, out var sweep);

            Assert.AreEqual(5, sweep.PassCount);
            Assert.AreEqual(shots[0].FireSeconds, shots[1].FireSeconds, Tolerance, "rows 9 and 8 share a band and a column");
            Assert.AreEqual(9, shots[0].Cell.Y);
            Assert.AreEqual(8, shots[1].Cell.Y);
            Assert.AreEqual(0, shots[0].Pass);
        }

        [Test]
        public void Build_SameCells_SameSchedule()
        {
            var first = Build(Scatter(20, 21), 20, 21, out _);
            var cells = Scatter(20, 21);
            cells.Reverse();
            var second = Build(cells, 20, 21, out _);

            Assert.AreEqual(first.Count, second.Count);
            for (var i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].Cell, second[i].Cell);
                Assert.AreEqual(first[i].FireSeconds, second[i].FireSeconds);
            }
        }

        [Test]
        public void Build_NoCube_NoShot()
        {
            var shots = Build(new List<Coord>(), 6, 5, out var sweep);

            Assert.AreEqual(0, shots.Count);
            Assert.AreEqual(1, sweep.PassCount);
        }

        private static List<SuperBotShot> Build(List<Coord> cells, int width, int height, out SuperBotSweep sweep)
        {
            sweep = new SuperBotSweep();
            sweep.Plan(cells, width, height, SuperBotSweepTests.Frame(), SuperBotSweepTests.Timing(5));
            var shots = new List<SuperBotShot>();
            SuperBotShotSchedule.Build(sweep, cells, shots);
            return shots;
        }

        // A fixed pattern over the board: every Cell whose x + 2y is a multiple of 3.
        private static List<Coord> Scatter(int width, int height)
        {
            var cells = new List<Coord>();
            for (var x = 0; x < width; x++)
            {
                for (var y = 0; y < height; y++)
                {
                    if ((x + 2 * y) % 3 == 0)
                    {
                        cells.Add(new Coord(x, y));
                    }
                }
            }

            return cells;
        }

        private static void AssertShot(SuperBotShot shot, int x, int y, float fire, float land)
        {
            Assert.AreEqual(new Coord(x, y), shot.Cell);
            Assert.AreEqual(fire, shot.FireSeconds, Tolerance, $"fire of {shot.Cell}");
            Assert.AreEqual(land, shot.LandSeconds, Tolerance, $"land of {shot.Cell}");
        }
    }
}
