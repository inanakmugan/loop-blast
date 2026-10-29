using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The placeholder Super Shooter sweep timing (Module 09; Cubes only since Module 16, D40).</summary>
    public sealed class SuperShooterSweepTests
    {
        [Test]
        public void Delay_LeftToRightOverSweep()
        {
            Assert.AreEqual(0f, SuperShooterSweep.Delay(0, 11, 2f));
            Assert.AreEqual(1f, SuperShooterSweep.Delay(5, 11, 2f), 1e-5f);
            Assert.AreEqual(2f, SuperShooterSweep.Delay(10, 11, 2f), 1e-5f);
            Assert.AreEqual(0f, SuperShooterSweep.Delay(0, 1, 2f));
        }

        [Test]
        public void Advance_ReportsCubesWhenDue()
        {
            var sweep = new SuperShooterSweep();
            sweep.Begin(11, 2f);
            sweep.Add(new Coord(0, 3));
            sweep.Add(new Coord(10, 0));
            var due = new List<Coord>();

            sweep.Advance(0.1f, due);
            CollectionAssert.AreEqual(new[] { new Coord(0, 3) }, due);
            Assert.IsTrue(sweep.IsActive);

            due.Clear();
            sweep.Advance(1.0f, due);
            CollectionAssert.IsEmpty(due);

            sweep.Advance(1.0f, due);
            CollectionAssert.AreEqual(new[] { new Coord(10, 0) }, due);
            Assert.IsFalse(sweep.IsActive);
        }

        [Test]
        public void Clear_StopsWithoutReporting()
        {
            var sweep = new SuperShooterSweep();
            sweep.Begin(4, 2f);
            sweep.Add(new Coord(3, 0));

            sweep.Clear();
            var due = new List<Coord>();
            sweep.Advance(5f, due);

            Assert.IsFalse(sweep.IsActive);
            CollectionAssert.IsEmpty(due);
        }

        [Test]
        public void Begin_RunsForSweepDurationEvenWithoutCubes()
        {
            var sweep = new SuperShooterSweep();
            sweep.Begin(4, 2f);
            var due = new List<Coord>();

            sweep.Advance(1f, due);
            Assert.IsTrue(sweep.IsActive, "the Super Shooter Bot stays for the whole sweep");
            sweep.Advance(1f, due);
            Assert.IsFalse(sweep.IsActive);
        }
    }
}
