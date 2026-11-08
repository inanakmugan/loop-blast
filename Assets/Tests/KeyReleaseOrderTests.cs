using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>
    /// D35: Keys released on the same tick go left to right, then top first,
    /// then by element id. One comparer, <see cref="KeyReleaseOrder"/>, serves
    /// the simulation and the stall check (Module 29), so the two agree.
    /// </summary>
    public sealed class KeyReleaseOrderTests
    {
        [Test]
        public void Compare_DifferentColumns_LeftFirst()
        {
            Assert.Less(KeyReleaseOrder.Instance.Compare(new KeyInstance(5, new Coord(1, 4)), new KeyInstance(0, new Coord(2, 0))), 0);
        }

        [Test]
        public void Compare_SameColumn_TopFirst()
        {
            Assert.Less(KeyReleaseOrder.Instance.Compare(new KeyInstance(5, new Coord(3, 1)), new KeyInstance(0, new Coord(3, 2))), 0);
        }

        [Test]
        public void Compare_SameCell_LowerIdFirst()
        {
            Assert.Less(KeyReleaseOrder.Instance.Compare(new KeyInstance(1, new Coord(3, 1)), new KeyInstance(4, new Coord(3, 1))), 0);
            Assert.AreEqual(0, KeyReleaseOrder.Instance.Compare(new KeyInstance(1, new Coord(3, 1)), new KeyInstance(1, new Coord(3, 1))));
        }

        // 7 wide: a Plank over row 0 ("A.A.A.A", count 1), Keys at (5, 1), (1, 1) and (3, 1) in that id order,
        // each boxed in by Cubes, so only the Plank's break frees their lines. The Hammer at the front of
        // column 0 leaves on tick 0; on its landing tick the three Keys are released together.
        [Test]
        public void ReleaseOrder_KeysFreedByPlankBreak_SimAndStallCheckAgree()
        {
            var cubes = Level(
                new[] { "A.A.A.A", "A.A.A.A", "AAAAAAA", "AAAAAAA", "AAAAAAA", "A......" },
                new[] { HammerToken + " !A10", "!A10", "!A10" });
            var level = WithElements(cubes, Plank(0, 0, 0, 7, 1, 1), Key(1, 5, 1), Key(2, 1, 1), Key(3, 3, 1));
            Assert.IsEmpty(LevelValidator.Validate(level));
            var sim = new Sim(level, Config);
            StepIdle(sim, 1);
            var plankKeyX = StallDetector.Snapshot.From(sim.State).PlankKeyX;

            var events = StepUntil(sim, s => s.BoardView.IsElementRemoved(0), 200);

            var released = new List<int>();
            foreach (var e in OfType<KeyReleased>(events))
            {
                released.Add(e.Cell.X);
            }

            CollectionAssert.AreEqual(new[] { 1, 3, 5 }, released, "the simulation releases left to right");
            CollectionAssert.AreEqual(released, plankKeyX, "the stall check expects the same order");
        }
    }
}
