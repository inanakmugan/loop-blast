using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Hammer in the Queue: MECHANICS 3.1 (Plank and Hammer), D56 (Module 25).</summary>
    public sealed class HammerTests
    {
        private static readonly string[] SheetRows = { "AAAAAAAAAA", "BBBBBBBBBB" };

        // A Plank over the top row of A Cubes with one Hammer per Hammer token in the queue columns.
        private static LevelData WithPlank(string[] rows, string[] columns, int count, int trays = 5)
        {
            var cubes = Level(rows, columns, trays);
            return WithElements(cubes, Plank(0, 0, 0, rows[0].Length, 1, count));
        }

        // D56: a Hammer at the front at the start leaves on tick 0, needs no Tray, and the column moves up.
        [Test]
        public void Step_FrontHammerAtStart_LeavesOnTickZeroWithoutTray()
        {
            var sim = new Sim(WithPlank(SheetRows, new[] { "# A10", "B10" }, 1), Config);

            var events = StepWith(sim, null);

            var launched = OfType<HammerLaunched>(events);
            Assert.AreEqual(new HammerLaunched(0, 0, 0, sim.HammerFlightTicks), launched[0]);
            Assert.Less(events.IndexOf(launched[0]), events.IndexOf(OfType<QueueChanged>(events)[0]), "HammerLaunched comes before its QueueChanged");
            Assert.AreEqual(new QueueChanged(0, 0, 0), OfType<QueueChanged>(events)[0]);
            Assert.AreEqual(5, sim.State.FreeTrays);
            Assert.AreEqual(1, sim.State.Queue.RowCount(0));
            Assert.IsFalse(sim.State.Queue.Front(0).IsHammer);
            Assert.AreEqual(0, sim.State.Queue.HammerCount);
            Assert.AreEqual(1, sim.State.HammerFlights.Count);
        }

        // D56: a launch that brings a Hammer to the front lets it leave in the same tick, after the launch.
        [Test]
        public void Step_LaunchBringsHammerToFront_LeavesSameTick()
        {
            var sim = new Sim(WithPlank(SheetRows, new[] { "A10", "B10 #" }, 1), Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(1));

            var launched = OfType<HammerLaunched>(events);
            Assert.AreEqual(1, launched.Count);
            Assert.AreEqual(new HammerLaunched(0, 2, 1, sim.HammerFlightTicks), launched[0]);
            Assert.Greater(events.IndexOf(launched[0]), events.IndexOf(OfType<ShooterLaunched>(events)[0]));
            Assert.AreEqual(0, sim.State.Queue.RowCount(1));
        }

        // D56: a Hammer that comes to the front behind another one leaves on the next tick; between the two ticks a
        // tap on it is refused with FrontIsHammer.
        [Test]
        public void Step_TwoHammersInARow_LeaveOnConsecutiveTicksTapRefused()
        {
            var sim = new Sim(WithPlank(SheetRows, new[] { "# # A10", "B10" }, 2), Config);

            var first = StepWith(sim, null);
            Assert.IsTrue(sim.State.Queue.Front(0).IsHammer);
            var second = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(new HammerLaunched(0, 0, 0, sim.HammerFlightTicks), OfType<HammerLaunched>(first)[0]);
            Assert.AreEqual(1, OfType<HammerLaunched>(first).Count);
            Assert.AreEqual(new HammerLaunched(1, 1, 0, 1 + sim.HammerFlightTicks), OfType<HammerLaunched>(second)[0]);
            Assert.AreEqual(InputRejectReason.FrontIsHammer, OfType<InputRejected>(second)[0].Reason);
            Assert.AreEqual(5, sim.State.FreeTrays);
        }

        // D56: a Hammer front is never offered for a launch, so policies and the view need no Hammer logic.
        [Test]
        public void IsFrontGroupLaunchable_HammerFront_False()
        {
            var sim = new Sim(WithPlank(SheetRows, new[] { "# A10", "B10" }, 1), Config);

            Assert.IsTrue(sim.State.Queue.Front(0).IsHammer);
            Assert.IsFalse(sim.State.Queue.IsFrontGroupLaunchable(0));
            Assert.IsTrue(sim.State.Queue.IsFrontGroupLaunchable(1));
        }

        // D56, D29: Hand picks a Hammer anywhere, also with no free Tray; it leaves at once and the column closes up.
        [Test]
        public void Step_HandPicksBackHammerNoFreeTray_LeavesAtOnce()
        {
            var sim = new Sim(WithPlank(SheetRows, new[] { "B10 A10 #" }, 1, trays: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(0, sim.State.FreeTrays);

            var events = StepWith(sim, SimInput.UseHand(0, 1));

            CollectionAssert.IsEmpty(OfType<InputRejected>(events));
            Assert.AreEqual(new HandUsed(1, 0, 1), OfType<HandUsed>(events)[0]);
            Assert.AreEqual(new HammerLaunched(1, 2, 0, 1 + sim.HammerFlightTicks), OfType<HammerLaunched>(events)[0]);
            Assert.AreEqual(1, sim.State.Queue.RowCount(0));
            Assert.AreEqual(1, sim.State.Queue.Front(0).Id);
        }

        // D56: Hand on a Hammer in the front row is accepted too.
        [Test]
        public void Step_HandPicksFrontRowHammer_Accepted()
        {
            var sim = new Sim(WithPlank(SheetRows, new[] { "# # A10", "B10" }, 2), Config);
            StepWith(sim, null);

            var events = StepWith(sim, SimInput.UseHand(0, 0));

            Assert.AreEqual(1, OfType<HandUsed>(events).Count);
            Assert.AreEqual(1, OfType<HammerLaunched>(events).Count);
            CollectionAssert.IsEmpty(OfType<InputRejected>(events));
        }

        // D56, D17: Shuffle leaves a Hammer in its cell and moves only the Shooters around it.
        [Test]
        public void Step_Shuffle_HammerKeepsItsCell()
        {
            var rows = new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" };
            var sim = new Sim(WithPlank(rows, new[] { "A10 B10 #", "B10 A10" }, 1), Config);
            Assert.AreEqual(4, sim.State.Queue.MovableCount);

            var events = StepWith(sim, SimInput.UseShuffle());

            var shuffled = OfType<Shuffled>(events)[0];
            foreach (var move in shuffled.Moves)
            {
                Assert.AreNotEqual(2, move.EntryId);
            }

            Assert.IsTrue(sim.State.Queue.EntryAt(0, 2).IsHammer);
            Assert.AreEqual(2, sim.State.Queue.EntryAt(0, 2).Id);
        }

        // D56: Hammers are not Shooters for the Finale: five Shooters and a Hammer start in the Finale (D19).
        [Test]
        public void Step_FiveShootersAndHammer_FinaleAtStartHammerNotCounted()
        {
            var rows = new[] { "AAAAAAAAAA", "BBBBBBBBBB", "AAAAAAAAAA", "BBBBBBBBBB", "AAAAAAAAAA" };
            var sim = new Sim(WithPlank(rows, new[] { "A10 B10 #", "A10 B10", "A10" }, 1), Config);
            Assert.AreEqual(5, sim.State.Queue.Remaining);
            Assert.AreEqual(1, sim.State.Queue.HammerCount);

            var events = StepWith(sim, null);

            Assert.AreEqual(1, OfType<FinaleEntered>(events).Count);
        }

        // D56: six Shooters and a Hammer are above the Slot count, so no Finale.
        [Test]
        public void Step_SixShootersAndHammer_NoFinale()
        {
            var rows = new[] { "AAAAAAAAAA", "BBBBBBBBBB", "AAAAAAAAAA", "BBBBBBBBBB", "AAAAAAAAAA", "BBBBBBBBBB" };
            var sim = new Sim(WithPlank(rows, new[] { "A10 B10 #", "A10 B10", "A10 B10" }, 1), Config);

            var events = StepWith(sim, null);

            CollectionAssert.IsEmpty(OfType<FinaleEntered>(events));
        }

        // D56, D40: Super Shooter's Ammo deduction passes over a Hammer in the front row (inputs come before the
        // Hammer leaves on tick 0) and takes from the Shooters around it; the Hammer then leaves as usual.
        [Test]
        public void Step_SuperShooterOnTickZero_HammerSkippedThenLeaves()
        {
            var rows = new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" };
            var level = WithPlank(rows, new[] { "# B10 A10", "B10 A10" }, 1);
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            Assert.AreEqual(2, OfType<ShooterAmmoChanged>(events).Count);
            foreach (var change in OfType<ShooterAmmoChanged>(events))
            {
                Assert.AreNotEqual(0, change.EntryId);
            }

            foreach (var removed in OfType<ShooterRemoved>(events))
            {
                Assert.AreNotEqual(0, removed.EntryId);
            }

            Assert.AreEqual(1, OfType<HammerLaunched>(events).Count);
            Assert.AreEqual(0, OfType<HammerLaunched>(events)[0].EntryId);
        }
    }
}
