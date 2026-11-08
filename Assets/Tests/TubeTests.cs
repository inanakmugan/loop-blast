using System.Collections.Generic;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Shooter Tube in play (MECHANICS 5.4, D41, D45).</summary>
    public sealed class TubeTests
    {
        private static readonly string[] TwoColorRows = { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" };

        // MECHANICS 5.4, D41 (VERIFIED, Level 171): the shown Shooter leaves, the next one comes
        // out in the same cell and the column does not advance.
        [Test]
        public void LaunchFromQueue_FrontTube_NextShownInSameCellColumnStays()
        {
            var level = Level(TwoColorRows, new[] { "A10+B10+A10", "B10" });
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(new ShooterLaunched(0, 0, 0, a, 10, null), events[0]);
            Assert.AreEqual(new TubeAdvanced(0, 0, b, 10, 1), events[1]);
            CollectionAssert.IsEmpty(OfType<QueueChanged>(events), "the column did not move");
            var front = sim.State.Queue.Front(0);
            Assert.AreEqual(0, front.Id, "the Tube keeps its entry");
            Assert.AreEqual((b, 10, 0), (front.Shooter.Color, front.Ammo, front.Row));
            Assert.AreEqual(1, front.InsideCount);
            Assert.AreEqual(1, sim.State.Queue.RowCount(0));
        }

        // MECHANICS 5.4, D41: the last Shooter out is an ordinary entry; the column advances only after it leaves.
        [Test]
        public void LaunchFromQueue_LastTubeShooter_TubeGoneThenColumnAdvancesEntryBehindWaited()
        {
            var level = Level(TwoColorRows, new[] { "A10+B10 A10", "B10" });
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var first = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(new TubeAdvanced(0, 0, b, 10, 0), OfType<TubeAdvanced>(first)[0]);
            Assert.IsFalse(sim.State.Queue.Front(0).IsTube, "RemainingInside 0: the Tube is gone");
            Assert.AreEqual(1, sim.State.Queue.EntryAt(0, 1).Id, "the entry behind still waits in row 1");

            var second = StepWith(sim, SimInput.LaunchFromQueue(0));

            CollectionAssert.IsEmpty(OfType<TubeAdvanced>(second));
            CollectionAssert.AreEqual(new[] { new QueueChanged(1, 0, 0) }, OfType<QueueChanged>(second));
            Assert.AreEqual(1, sim.State.Queue.Front(0).Id);
            Assert.AreEqual(1, sim.State.Queue.RowCount(0));
        }

        // D41: only the shown Shooter launches, alone, on one Tray.
        [Test]
        public void LaunchFromQueue_Tube_OneTrayPerShownShooter()
        {
            var level = Level(TwoColorRows, new[] { "A10+A10+B10", "B10" });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(0));

            Assert.AreEqual(2, OfType<ShooterLaunched>(events).Count);
            Assert.AreEqual(3, sim.State.FreeTrays);
            Assert.AreEqual(ColorOf(level, 'B'), sim.State.Queue.Front(0).Shooter.Color);
        }

        // D41, D29: Hand picks only the shown Shooter, at any depth; the Tube keeps its cell.
        [Test]
        public void UseHand_ShownShooterOfDeepTube_LaunchesItNextShownSameRow()
        {
            var level = Level(TwoColorRows, new[] { "B10 A10+A10+B10" });
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseHand(0, 1));

            Assert.AreEqual(new HandUsed(0, 0, 1), events[0]);
            Assert.AreEqual(a, OfType<ShooterLaunched>(events)[0].Color);
            Assert.AreEqual(new TubeAdvanced(0, 1, a, 10, 1), OfType<TubeAdvanced>(events)[0]);
            CollectionAssert.IsEmpty(OfType<QueueChanged>(events));
            Assert.AreEqual(2, sim.State.Queue.RowCount(0));
            Assert.AreEqual(1, sim.State.Queue.EntryAt(0, 1).Id);
        }

        // D41: Shuffle leaves a Tube in its cell and its contents in order (ASSUMED in D41).
        [Test]
        public void UseShuffle_TubeInQueue_TubeAndContentsStay()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10+A10+B10", "B10", "A10" });
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseShuffle());

            var shuffled = OfType<Shuffled>(events)[0];
            Assert.AreEqual(3, shuffled.Moves.Count, "every ordinary entry takes part, the Tube does not");
            foreach (var move in shuffled.Moves)
            {
                Assert.AreNotEqual(1, move.EntryId);
            }

            var tube = sim.State.Queue.EntryAt(0, 1);
            Assert.AreEqual(1, tube.Id);
            Assert.AreEqual(b, tube.Shooter.Color);
            Assert.AreEqual((a, b), (tube.InsideShooter(0).Color, tube.InsideShooter(1).Color));
        }

        // D45, D19: every Tube Shooter counts for the Finale. Six Shooters, five Slots: no Finale at the start,
        // although the Queue holds a single cell.
        [Test]
        public void Step_TubeOfSixAtStart_AllCountNoFinale()
        {
            var level = Level(new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA" }, new[] { "A10+A10+A10+A10+A10+A10" });
            var sim = new Sim(level, Config);

            var events = StepIdle(sim, 1);

            Assert.AreEqual(6, sim.State.Queue.RemainingToRide);
            Assert.AreEqual(6, sim.State.Queue.Remaining);
            CollectionAssert.IsEmpty(OfType<FinaleEntered>(events));
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);
        }

        // D45 (ASSUMED): the deduction reaches the Tube in its normal place (row 0 before row 1) and takes from
        // the Shooters inside it in order; a Shooter inside is named by TubeIndex.
        [Test]
        public void UseSuperShooter_TubeInFrontRow_InsideShooterTakenBeforeRowBehind()
        {
            var level = Level(TwoColorRows, new[] { "B10+A10", "B10 A10" });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            CollectionAssert.AreEqual(
                new[] { new ShooterAmmoChanged(0, -1, 0, 0, 1), new ShooterAmmoChanged(0, -1, 2, 0) },
                OfType<ShooterAmmoChanged>(events));
            Assert.AreEqual(0, sim.State.Queue.Front(0).InsideAmmo(0));
            Assert.AreEqual(1, sim.State.Queue.Front(0).InsideCount, "a Shooter inside at 0 is not shown, so it stays counted");
        }

        // D45 (ASSUMED): a Shooter inside at 0 is skipped when its turn comes, without being shown; a Tube with
        // only 0 Shooters left leaves with QueueChanged and no TubeAdvanced (Module 18 plan answer).
        [Test]
        public void LaunchFromQueue_OnlyZeroShootersLeftInside_TubeLeavesWithoutTubeAdvanced()
        {
            var level = Level(TwoColorRows, new[] { "B10+A10", "B10 A10" });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(1, OfType<ShooterLaunched>(events).Count);
            CollectionAssert.IsEmpty(OfType<TubeAdvanced>(events));
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events), "the skipped Shooter is never reported");
            CollectionAssert.AreEqual(new[] { new QueueChanged(1, 0, 0) }, OfType<QueueChanged>(events));
            Assert.AreEqual(0, sim.State.Queue.RowCount(0));
            Assert.AreEqual(1, sim.State.Queue.RemainingToRide, "only the B10 in column 1 is left to ride from the Queue");
        }

        // D45 (ASSUMED): a 0 Shooter is skipped, the next one with Ammo comes out; RemainingInside no longer counts it.
        [Test]
        public void LaunchFromQueue_ZeroShooterInsideBeforeOneWithAmmo_SkippedNextShown()
        {
            var level = Level(TwoColorRows, new[] { "B10+A10+B10", "A10" });
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            var sweep = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));
            Assert.AreEqual(new ShooterAmmoChanged(0, -1, 0, 0, 1), OfType<ShooterAmmoChanged>(sweep)[0]);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            CollectionAssert.AreEqual(new[] { new TubeAdvanced(1, 0, b, 10, 0) }, OfType<TubeAdvanced>(events));
            Assert.AreEqual((b, 10), (sim.State.Queue.Front(0).Shooter.Color, sim.State.Queue.Front(0).Ammo));
        }

        // D45 (ASSUMED): a shown Shooter at 0 in the front row follows the unlinked settle rule and the next
        // one comes out. L2 (Module 29): the entry stays in the Queue, so its id gets only TubeAdvanced, never
        // ShooterRemoved, and a view keyed by entry id keeps the Tube.
        [Test]
        public void UseSuperShooter_ShownShooterInFrontRowToZero_OnlyTubeAdvancedForTheEntry()
        {
            var level = Level(TwoColorRows, new[] { "A10+B10+A10", "B10" });
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            CollectionAssert.AreEqual(
                new[] { new ShooterAmmoChanged(0, -1, 0, 0), new ShooterAmmoChanged(0, -1, 0, 0, 2) },
                OfType<ShooterAmmoChanged>(events),
                "the shown one first, then the one inside");
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events).FindAll(e => e.EntryId == 0));
            CollectionAssert.AreEqual(
                new[] { new TubeAdvanced(0, 0, b, 10, 1, ColorOf(level, 'A')) },
                OfType<TubeAdvanced>(events),
                "R4: the payload names the Colour of the Shooter that vanished, for the view's flash");
            Assert.AreEqual(1, sim.State.Queue.Front(0).InsideCount, "the A at 0 is still inside until its turn");
        }

        // R4 (Module 30): a shown Shooter that leaves by a launch leaves no vanish data in TubeAdvanced.
        [Test]
        public void LaunchFromQueue_FrontTube_TubeAdvancedHasNoVanishedColor()
        {
            var level = Level(TwoColorRows, new[] { "A10+B10+A10", "B10" });
            var sim = new Sim(level, Config);

            var advanced = OfType<TubeAdvanced>(StepWith(sim, SimInput.LaunchFromQueue(0)))[0];

            Assert.IsNull(advanced.VanishedColor);
        }

        // R4: a Tube behind the front whose shown Shooter Super Shooter left at 0 vanishes when a launch brings it to
        // the front, in the same change; TubeAdvanced names the vanished Colour and the column closed up from row 0.
        [Test]
        public void LaunchFromQueue_TubeAtZeroReachesFront_TubeAdvancedNamesVanishedColor()
        {
            var level = Level(TwoColorRows, new[] { "B10 A10+B10", "A10" });
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(a));

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            CollectionAssert.AreEqual(new[] { new TubeAdvanced(1, 1, b, 10, 0, a) }, OfType<TubeAdvanced>(events));
            CollectionAssert.AreEqual(new[] { new QueueChanged(1, 0, 0) }, OfType<QueueChanged>(events));
        }

        // D41: a Tube's Shooters launch one by one until the Tube is empty; a whole run wins with every Shooter used.
        [Test]
        public void Run_GreedyFrontOnTubeLevel_WinsAndEveryTubeEmpties()
        {
            var sim = new Sim(DevTube(), Config);

            var result = Run(sim, GreedyFront, 20000);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.AreEqual(15, OfType<ShooterLaunched>(result.Events).Count - CountRelaunches(result.Events));
            Assert.AreEqual(10, OfType<TubeAdvanced>(result.Events).Count, "Tubes of 5, 4 and 4: 4 + 3 + 3 Shooters come out after the first");
        }

        // I4: the same inputs give the same events, Tubes included.
        [Test]
        public void Replay_RecordedTubeRun_IdenticalEvents()
        {
            var first = Run(new Sim(DevTube(), Config), GreedyFront, 20000);

            var second = Run(new Sim(DevTube(), Config), Replay(first.Inputs), first.Ticks);

            CollectionAssert.AreEqual(first.Events, second.Events);
        }

        private static int CountRelaunches(IEnumerable<SimEvent> events)
        {
            var count = 0;
            foreach (var launched in OfType<ShooterLaunched>(events))
            {
                count += launched.FromSlot.HasValue ? 1 : 0;
            }

            return count;
        }
    }
}
