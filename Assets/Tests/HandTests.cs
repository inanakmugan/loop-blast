using System;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Hand booster (MECHANICS 9, D29).</summary>
    public sealed class HandTests
    {
        private static readonly string[] FourColorRows = { "AAAAAAAAAA", "BBBBBBBBBB", "CCCCCCCCCC", "DDDDDDDDDD" };

        // D29: any Shooter in the Queue can be picked; the entries behind close up.
        [Test]
        public void UseHand_MiddleEntry_LaunchesItColumnClosesUp()
        {
            var level = Level(FourColorRows, new[] { "A10 B10 C10 D10" });
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseHand(0, 1));

            Assert.AreEqual(new HandUsed(0, 0, 1), events[0]);
            Assert.AreEqual(new ShooterLaunched(0, 0, 0, b, 10, null), events[1]);
            Assert.AreEqual(new QueueChanged(0, 0, 1), events[2], "R4: the entries from row 1 on moved up");
            Assert.AreEqual(ColorOf(level, 'A'), sim.State.Queue.Front(0).Shooter.Color);
            Assert.AreEqual(ColorOf(level, 'C'), sim.State.Queue.EntryAt(0, 1).Shooter.Color);
            Assert.AreEqual(3, sim.State.Queue.RowCount(0));
            Assert.AreEqual(4, sim.State.FreeTrays);
        }

        // D29: "at any depth".
        [Test]
        public void UseHand_DeepestEntry_Launches()
        {
            var level = Level(FourColorRows, new[] { "A10 B10 C10 D10" });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseHand(0, 3));

            Assert.AreEqual(ColorOf(level, 'D'), OfType<ShooterLaunched>(events)[0].Color);
            Assert.AreEqual(3, sim.State.Queue.RowCount(0));
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
        }

        // D29, MECHANICS 9 (Level 149): picking a member of a diagonal link launches
        // the whole group, although the normal launch rule (D20) blocks it.
        [Test]
        public void UseHand_DiagonalLinkBackMember_WholeGroupLaunches()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10", "B10 A10" },
                links: new[] { (0, 0), (1, 1) });
            var sim = new Sim(level, Config);
            Assert.IsFalse(sim.State.Queue.IsFrontGroupLaunchable(0));

            var events = StepWith(sim, SimInput.UseHand(1, 1));

            Assert.AreEqual(2, OfType<ShooterLaunched>(events).Count);
            Assert.AreEqual(1, sim.State.Groups.Count);
            Assert.AreEqual(0, sim.State.Groups[0].LinkId);
            Assert.AreEqual(3, sim.State.FreeTrays);
            Assert.AreEqual(ColorOf(level, 'B'), sim.State.Queue.Front(0).Shooter.Color);
            Assert.AreEqual(ColorOf(level, 'B'), sim.State.Queue.Front(1).Shooter.Color);
            Assert.AreEqual(0, sim.State.Shooters[1].AheadId, "the front-most member boards first");
        }

        // R4 (Module 30): two non-adjacent rows of one column leave in one tick: a Hand pick at row 2, then a launch
        // of the front. (One change cannot take out two non-adjacent rows: a link with a gap in its column is
        // LinkDeadlock.) Each change has its own QueueChanged, in input order, naming the row it closed up from.
        [Test]
        public void UseHandThenLaunchFront_SameTick_TwoQueueChangedWithTheirOwnRows()
        {
            var level = Level(FourColorRows, new[] { "A10 B10 C10 D10" });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseHand(0, 2), SimInput.LaunchFromQueue(0));

            CollectionAssert.AreEqual(new[] { new QueueChanged(0, 0, 2), new QueueChanged(0, 0, 0) }, OfType<QueueChanged>(events));
            Assert.AreEqual(1, sim.State.Queue.Front(0).Id, "B from row 1 is the front");
            Assert.AreEqual(3, sim.State.Queue.EntryAt(0, 1).Id, "D from row 3 is now in row 1");
        }

        // R4: a Hand pick of the last entry of a column moves nothing; FirstMovedRow is the new entry count.
        [Test]
        public void UseHand_LastEntryOfColumn_FirstMovedRowIsTheEntryCount()
        {
            var level = Level(FourColorRows, new[] { "A10 B10 C10 D10" });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseHand(0, 3));

            CollectionAssert.AreEqual(new[] { new QueueChanged(0, 0, 3) }, OfType<QueueChanged>(events));
        }

        // D29: not enough free Trays for the whole group refuses the pick and spends nothing. Two Trays
        // (a group larger than the Trays is LinkGroupLargerThanTrays, D63); a launch first takes one.
        [Test]
        public void UseHand_GroupLargerThanFreeTrays_RejectedNothingChanged()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10", "B10 A10" },
                trays: 2,
                links: new[] { (0, 0), (1, 1) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(1));

            var events = StepWith(sim, SimInput.UseHand(1, 0));

            CollectionAssert.AreEqual(new[] { new InputRejected(1, SimInput.UseHand(1, 0), InputRejectReason.NotEnoughTrays) }, OfType<InputRejected>(events));
            Assert.IsEmpty(OfType<HandUsed>(events));
            Assert.AreEqual(3, sim.State.Queue.Remaining);
            Assert.AreEqual(1, sim.State.Shooters.Count);
            Assert.AreEqual(1, sim.State.FreeTrays);
        }

        // D29: hidden "?" Shooters reveal on pick, before they launch.
        [Test]
        public void UseHand_HiddenEntry_RevealedThenLaunched()
        {
            var level = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10 ?B10" });
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseHand(0, 1));

            Assert.AreEqual(new HandUsed(0, 0, 1), events[0]);
            Assert.AreEqual(new ShooterRevealed(0, 0, 1, b, 10), events[1]);
            Assert.AreEqual(new ShooterLaunched(0, 0, 0, b, 10, null), events[2]);
        }

        [TestCase(0, 2)]
        [TestCase(1, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        public void UseHand_NoEntryThere_RejectedNoQueueEntry(int column, int row)
        {
            var sim = new Sim(Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10 B10" }), Config);

            var events = StepWith(sim, SimInput.UseHand(column, row));

            Assert.AreEqual(InputRejectReason.NoQueueEntry, OfType<InputRejected>(events)[0].Reason);
            Assert.AreEqual(2, sim.State.Queue.Remaining);
        }

        [Test]
        public void EntryLocked_ReasonExists()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(InputRejectReason), InputRejectReason.EntryLocked));
        }

        // D29, D36: a locked Shooter cannot be picked and the booster is not spent.
        [Test]
        public void UseHand_LockedEntry_RejectedEntryLocked()
        {
            // The Key sits in a pocket of A at (4, 1), so nothing opens the Lock.
            var level = WithElements(
                Level(new[] { "AAAAAAAAAA", "AAAA.AAAAA", "AAAAAAAAAA", "A.........", "BBBBBBBBBB" }, new[] { "A10 !A10 B10", "A10" }),
                Key(0, 4, 1));
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseHand(0, 1));

            CollectionAssert.AreEqual(new[] { new InputRejected(0, SimInput.UseHand(0, 1), InputRejectReason.EntryLocked) }, OfType<InputRejected>(events));
            Assert.AreEqual(0, OfType<HandUsed>(events).Count, "nothing spent");
            Assert.AreEqual(4, sim.State.Queue.Remaining);
            Assert.AreEqual(0, sim.State.Shooters.Count);
            Assert.IsTrue(sim.State.Queue.EntryAt(0, 1).IsLocked);
        }
    }
}
