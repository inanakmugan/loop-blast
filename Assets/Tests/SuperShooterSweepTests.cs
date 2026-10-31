using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The Super Shooter flyover timing (Module 09; Cubes only since Module 16, D40; flyover since Module 22).</summary>
    public sealed class SuperShooterSweepTests
    {
        private const float Tolerance = 1e-5f;

        // Approach 0.3 s, across 1.6 s, exit 0.25 s, 0.015 s per row.
        private static SuperShooterSweep Begun(int width)
        {
            var sweep = new SuperShooterSweep();
            sweep.Begin(width, 0.3f, 1.6f, 0.25f, 0.015f);
            return sweep;
        }

        [Test]
        public void Delay_ColumnCentres_FollowTheBotAcrossTheBoard()
        {
            Assert.AreEqual(0.3f + 0.1f, SuperShooterSweep.Delay(0, 0, 8, 0.3f, 1.6f, 0.015f), Tolerance);
            Assert.AreEqual(0.3f + 1.5f, SuperShooterSweep.Delay(7, 0, 8, 0.3f, 1.6f, 0.015f), Tolerance);
        }

        [Test]
        public void Delay_DownAColumn_EachRowALittleLater()
        {
            var top = SuperShooterSweep.Delay(2, 0, 8, 0.3f, 1.6f, 0.015f);

            Assert.AreEqual(top + 0.045f, SuperShooterSweep.Delay(2, 3, 8, 0.3f, 1.6f, 0.015f), Tolerance);
        }

        [Test]
        public void Advance_ReportsCubesWhenDue()
        {
            var sweep = Begun(8);
            sweep.Add(new Coord(0, 0));
            sweep.Add(new Coord(7, 0));
            var due = new List<Coord>();

            sweep.Advance(0.5f, due);
            CollectionAssert.AreEqual(new[] { new Coord(0, 0) }, due);

            due.Clear();
            sweep.Advance(1.0f, due);
            CollectionAssert.IsEmpty(due);

            sweep.Advance(0.4f, due);
            CollectionAssert.AreEqual(new[] { new Coord(7, 0) }, due);
            Assert.IsTrue(sweep.IsActive, "the gold Bot is still leaving");

            sweep.Advance(0.3f, due);
            Assert.IsFalse(sweep.IsActive);
        }

        [Test]
        public void Clear_StopsWithoutReporting()
        {
            var sweep = Begun(4);
            sweep.Add(new Coord(3, 0));

            sweep.Clear();
            var due = new List<Coord>();
            sweep.Advance(5f, due);

            Assert.IsFalse(sweep.IsActive);
            CollectionAssert.IsEmpty(due);
            Assert.AreEqual(0f, sweep.Remaining);
        }

        [Test]
        public void Begin_RunsForTheWholeFlyoverEvenWithoutCubes()
        {
            var sweep = Begun(4);
            var due = new List<Coord>();

            sweep.Advance(2f, due);
            Assert.IsTrue(sweep.IsActive, "the gold Bot stays for the whole flyover");
            Assert.AreEqual(0.15f, sweep.Remaining, Tolerance);
            sweep.Advance(0.2f, due);
            Assert.IsFalse(sweep.IsActive);
        }

        [Test]
        public void Add_DeepRowAfterTheExit_KeepsTheFlyoverActiveUntilItPops()
        {
            var sweep = Begun(1);
            sweep.Add(new Coord(0, 100));
            var due = new List<Coord>();

            sweep.Advance(2.2f, due);

            Assert.IsTrue(sweep.IsActive);
            CollectionAssert.IsEmpty(due);
        }
    }
}
