using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Exact stall detection, D15 and MECHANICS 7.1.</summary>
    public sealed class StallDetectorTests
    {
        private const int LapEndTick = 329;

        // Keeps the simulation's own lap check from ending the level, so the
        // detector can be called on a hand-built position.
        private static readonly SimConfigData NoAutoCheck = ConfigWith(stallCheckLaps: 100);

        // RingLevel: launch B10 (parks in the only Slot), then B20 (the only Tray).
        private static Sim RingScenario()
        {
            var sim = new Sim(RingLevel(trays: 1, slots: 1), NoAutoCheck);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick);
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[1].Location);
            return sim;
        }

        // MECHANICS 7.1, the owner's scenario: every Tray rides an unexposed Color,
        // the Slots are full, and the Shooter that could open the Board waits in the Queue.
        [Test]
        public void IsStalled_RingTrayAndSlotFull_True()
        {
            var sim = RingScenario();

            Assert.IsTrue(StallDetector.IsStalled(sim.State));
        }

        // Module 18: RingLevel's Queue with its two B Shooters in a Tube. B10 parks in the only Slot, B20 comes
        // out of the Tube and takes the only Tray; the A10s behind the Tube cannot be reached.
        [Test]
        public void IsStalled_RingWithBShootersInTubeTrayAndSlotFull_True()
        {
            var sim = new Sim(Level(RingRows, new[] { "B10+B20 A10 A10 A10" }, 1), NoAutoCheck);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick);
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[1].Location);

            Assert.IsTrue(StallDetector.IsStalled(sim.State));
        }

        // Module 18: the A10s are inside the Tube behind B10. Once B10 parks, the next one out is an A10 at
        // the front, so the search must see the Shooters inside the Tube, not only the shown one.
        [Test]
        public void IsStalled_RingWithAShootersInsideTubeFresh_False()
        {
            var sim = new Sim(Level(RingRows, new[] { "B10+A10+A10+A10 B20" }, 1), NoAutoCheck);

            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        // Module 18: the same Queue, but the A10s are in the cell behind a Tube of B Shooters: with one Tray and
        // one Slot both B Shooters must ride before an A10 can, which never happens.
        [Test]
        public void IsStalled_RingWithAShootersBehindTubeOfTwoBAfterFirstParked_True()
        {
            var sim = new Sim(Level(RingRows, new[] { "B10+B20 A10+A10+A10" }, 1), NoAutoCheck);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.IsTrue(StallDetector.IsStalled(sim.State));
        }

        private static readonly string[] RingRows = { "AAAAAAAAAAAA", "ABBBBBBBBBBA", "ABBBBBBBBBBA", "ABBBBBBBBBBA", "AAAAAAAAAAAA" };

        // Module 10: RingLevel with its A ring made of four Hard Pixels (30 hits), so the only exposed
        // Color comes from elements. The detector reads the exposed set and needs no change.
        private static LevelData HardPixelRing(int trays)
        {
            var cubes = Level(
                new[] { "............", ".BBBBBBBBBB.", ".BBBBBBBBBB.", ".BBBBBBBBBB.", "............" },
                new[] { "B10 B20 A10 A10 A10" },
                trays);
            var a = ColorOf(cubes, 'A');
            return WithElements(
                cubes,
                HardPixel(0, a, 0, 0, 12, 1, 10),
                HardPixel(1, a, 0, 4, 12, 1, 10),
                HardPixel(2, a, 0, 1, 1, 3, 5),
                HardPixel(3, a, 11, 1, 1, 3, 5));
        }

        [Test]
        public void IsStalled_HardPixelRingTrayAndSlotFull_True()
        {
            var level = HardPixelRing(trays: 1);
            var sim = new Sim(level, NoAutoCheck);
            CollectionAssert.AreEqual(new[] { ColorOf(level, 'A') }, ExposureMap.Compute(sim.State.BoardView).ExposedColors);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick);
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.IsTrue(StallDetector.IsStalled(sim.State));
        }

        [Test]
        public void IsStalled_HardPixelRingTwoTraysFresh_False()
        {
            var sim = new Sim(HardPixelRing(trays: 2), NoAutoCheck);

            Assert.IsFalse(StallDetector.IsStalled(sim.State), "both B Shooters can park, then an A10 can launch at the exposed Hard Pixels");
        }

        [Test]
        public void IsStalled_RingWithOneFreeSlot_False()
        {
            // B20 can park, which frees the Tray for the A10 behind it. One Tray
            // and two Slots is no longer a valid level (SlotsExceedTrays, D19), so
            // the position is built by hand: B10 parked, B20 riding, A10 in front.
            var level = RingLevel(trays: 1);
            var b = ColorOf(level, 'B');
            var snapshot = new StallDetector.Snapshot(
                1,
                2,
                level.Queue,
                new[] { 2 },
                new[] { Group(false, (b, 10)), Group(true, (b, 20)) },
                new[] { ColorOf(level, 'A') });

            Assert.IsFalse(StallDetector.IsStalled(snapshot));
        }

        // M1 (the review's QueueEmpty scenario): the same position in the Finale. The exit is closed, so the
        // blind B20 can never park and free the only Tray; the useful A10 can never ride. Stalled.
        [Test]
        public void IsStalled_RingWithOneFreeSlotInFinale_TrueBecauseNothingParks()
        {
            var level = RingLevel(trays: 1);
            var b = ColorOf(level, 'B');
            var snapshot = new StallDetector.Snapshot(
                1,
                2,
                level.Queue,
                new[] { 2 },
                new[] { Group(false, (b, 10)), Group(true, (b, 20)) },
                new[] { ColorOf(level, 'A') },
                new int[0],
                level.Board.Width,
                isFinale: true);

            Assert.IsTrue(StallDetector.IsStalled(snapshot));
        }

        // M1: the snapshot takes the Finale from the simulation's phase.
        [Test]
        public void SnapshotFrom_SimInFinale_IsFinale()
        {
            var sim = new Sim(RingLevel(trays: 5, slots: 5), Config);
            StepIdle(sim, 1);
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);

            Assert.IsTrue(StallDetector.Snapshot.From(sim.State).IsFinale);
        }

        // D63: a search that reaches MaxStallSearchStates without a verdict says "not stalled". Worst case:
        // six columns of blind Shooters, ten Trays and ten Slots; the one Shooter that could hit (A) sits 25
        // deep, beyond the 20 launches the Trays and Slots can hold, so the search has no early verdict and
        // would visit far more states than the bound.
        [Test]
        public void Search_WorstCaseSnapshot_StopsAtTheBoundNotStalled()
        {
            const int usefulRow = 25;
            var cells = new List<QueueCell>();
            for (var column = 0; column < QueueLayout.MaxColumnCount; column++)
            {
                var rows = column == 0 ? usefulRow + 1 : 20;
                for (var row = 0; row < rows; row++)
                {
                    var color = column == 0 && row == usefulRow ? new ColorId(0) : new ColorId(1);
                    cells.Add(new QueueCell(column, row, new ShooterDef(color, 10, false), null));
                }
            }

            var layout = new QueueLayout(QueueLayout.MaxColumnCount, cells);
            var snapshot = new StallDetector.Snapshot(
                LevelValidator.MaxTrayCount, LevelValidator.MaxSlotCount, layout, new int[QueueLayout.MaxColumnCount],
                new StallDetector.SnapshotGroup[0], new[] { new ColorId(0) });

            var result = StallDetector.Search(snapshot);

            Assert.IsFalse(result.IsStalled);
            Assert.IsTrue(result.IsBoundReached);
            Assert.AreEqual(StallDetector.MaxStallSearchStates, result.VisitedStates);
        }

        // D63: a small dead position is still found stalled, well under the bound.
        [Test]
        public void Search_RingScenario_StalledUnderTheBound()
        {
            var result = StallDetector.Search(RingScenario().State);

            Assert.IsTrue(result.IsStalled);
            Assert.IsFalse(result.IsBoundReached);
            Assert.Less(result.VisitedStates, StallDetector.MaxStallSearchStates);
        }

        // Module 29: the search follows exactly LevelValidator.MaxLockCount Locks (one bit each) and refuses more.
        [TestCase(64, false)]
        [TestCase(65, true)]
        public void Search_LockedCells_SupportsUpToMaxLockCount(int locks, bool isThrown)
        {
            var cells = new List<QueueCell>();
            for (var i = 0; i < locks; i++)
            {
                cells.Add(new QueueCell(i % 6, i / 6, new ShooterDef(new ColorId(0), 10, false, true), null));
            }

            var snapshot = new StallDetector.Snapshot(5, 5, new QueueLayout(6, cells), new int[6], new StallDetector.SnapshotGroup[0], new[] { new ColorId(0) });

            if (isThrown)
            {
                Assert.Throws<System.ArgumentException>(() => StallDetector.Search(snapshot));
            }
            else
            {
                Assert.IsTrue(StallDetector.Search(snapshot).IsStalled, "every front is Locked and no Key waits");
            }
        }

        // Module 29: the advance encoding has no 31-row limit; a useful Shooter behind 40 zero-Ammo entries is found.
        [Test]
        public void IsStalled_UsefulShooterBehindFortyZeroEntries_False()
        {
            var cells = new List<QueueCell>();
            var zero = new List<(int Column, int Row)>();
            for (var row = 0; row < 40; row++)
            {
                cells.Add(new QueueCell(0, row, new ShooterDef(new ColorId(1), 10, false), null));
                zero.Add((0, row));
            }

            cells.Add(new QueueCell(0, 40, new ShooterDef(new ColorId(0), 10, false), null));
            var snapshot = new StallDetector.Snapshot(
                1, 1, new QueueLayout(1, cells), new int[1], new StallDetector.SnapshotGroup[0], new[] { new ColorId(0) }, new int[0], 10, zero);

            Assert.IsFalse(StallDetector.IsStalled(snapshot));
        }

        [Test]
        public void IsStalled_ExposedColorWithAmmoOnConveyor_False()
        {
            var sim = new Sim(TwoColorLevel(trays: 1), NoAutoCheck);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        [Test]
        public void IsStalled_FreshRingWithTwoSlots_False()
        {
            // Both B Shooters can be parked, then an A10 can launch. Built by hand
            // because one Tray and two Slots fails SlotsExceedTrays (D19).
            var level = RingLevel(trays: 1);
            var snapshot = new StallDetector.Snapshot(
                1,
                2,
                level.Queue,
                new[] { 0 },
                new StallDetector.SnapshotGroup[0],
                new[] { ColorOf(level, 'A') });

            Assert.IsFalse(StallDetector.IsStalled(snapshot));
        }

        // D20: a vertical pair launches, so a state whose only progress is the
        // exposed back member of a vertical pair is not a stall.
        [Test]
        public void IsStalled_OnlyProgressIsVerticalPair_False()
        {
            // The front B10 is blind behind the A ring; the A10 directly behind it
            // is linked to it and exposed.
            var level = Level(
                new[]
                {
                    "AAAAAAAAAAAA",
                    "ABBBBBBBBBBA",
                    "ABBBBBBBBBBA",
                    "ABBBBBBBBBBA",
                    "AAAAAAAAAAAA"
                },
                new[] { "B10 A10 A10 A10 B20" },
                trays: 2,
                links: new[] { (0, 0), (0, 1) });
            var sim = new Sim(level, NoAutoCheck);

            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        // D20: diagonal links block their columns. Two crossed diagonal pairs
        // each wait for a cell the other one holds, and nothing else can advance.
        // The validator rejects such a layout (LinkDeadlock, D63), so the search
        // is checked on a snapshot of it.
        [Test]
        public void IsStalled_BlockedOnlyByDiagonalLinks_True()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10", "A10 B10" },
                links: new[] { new[] { (0, 0), (1, 1) }, new[] { (1, 0), (0, 1) } });
            var snapshot = new StallDetector.Snapshot(
                5, 5, level.Queue, new int[2], new StallDetector.SnapshotGroup[0], new[] { ColorOf(level, 'A'), ColorOf(level, 'B') });

            Assert.IsTrue(StallDetector.IsStalled(snapshot));
            CollectionAssert.Contains(Codes(LevelValidator.Validate(level)), LevelValidator.LinkDeadlock);
        }

        private static List<string> Codes(IReadOnlyList<ValidationError> errors)
        {
            var codes = new List<string>();
            foreach (var error in errors)
            {
                codes.Add(error.Code);
            }

            return codes;
        }

        // The search looks ahead: with one Tray and one Slot the ring cannot be
        // opened by any sequence of taps, even before the first launch.
        [Test]
        public void IsStalled_FreshRingWithOneSlot_True()
        {
            var sim = new Sim(RingLevel(trays: 1, slots: 1), Config);

            Assert.IsTrue(StallDetector.IsStalled(sim.State));
        }

        // D15: a detected stall ends the level as a loss.
        [Test]
        public void Step_RingAfterLapWithoutHits_LostStall()
        {
            // With one Tray and one Slot, once B10 is parked neither B20 nor B10 can
            // ever make room for the A10s, so the first lap check finds the stall.
            var sim = new Sim(RingLevel(trays: 1, slots: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepIdle(sim, LapEndTick);

            CollectionAssert.Contains(events, new Lost(LapEndTick, LossReason.Stall));
            Assert.AreEqual(SimPhase.Lost, sim.State.Phase);
            Assert.AreEqual(LossReason.Stall, sim.State.LossReason);
        }

        [Test]
        public void IsStalled_WonOrLost_False()
        {
            var sim = new Sim(RingLevel(trays: 1, slots: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick);
            Assert.AreEqual(SimPhase.Lost, sim.State.Phase);

            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        // Exposed Color but no Ammo: a 0-Ammo member cannot hit anything.
        [Test]
        public void IsStalled_ExposedColorOnlyAtZeroAmmo_True()
        {
            // A linked pair (A at 0 Ammo, B at 5) holds both Trays, B10 holds the
            // only Slot, B20 is next in the Queue.
            var level = RingLevel(trays: 2, slots: 1);
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var snapshot = new StallDetector.Snapshot(
                2,
                1,
                level.Queue,
                new[] { 1 },
                new[]
                {
                    Group(true, (a, 0), (b, 5)),
                    Group(false, (b, 10))
                },
                new[] { a });

            Assert.IsTrue(StallDetector.IsStalled(snapshot));
        }

        // Vanish move: a spent group never holds a Tray (it vanishes on its last
        // hit), so a hand-built spent group on the Conveyor is dropped.
        [Test]
        public void IsStalled_SpentGroupHoldsOnlyTray_False()
        {
            var level = RingLevel(trays: 1, slots: 1);
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var snapshot = new StallDetector.Snapshot(
                1,
                1,
                level.Queue,
                new[] { 2 },
                new[]
                {
                    Group(true, (a, 0)),
                    Group(false, (b, 10))
                },
                new[] { a });

            Assert.IsFalse(StallDetector.IsStalled(snapshot), "the A10 at the Queue front is reachable once the spent group vanishes");
        }

        // Shortcut guard: no Shooter anywhere can hit an exposed Color.
        [Test]
        public void IsStalled_NoShooterOfExposedColor_True()
        {
            var level = RingLevel(trays: 1, slots: 1);
            var b = ColorOf(level, 'B');
            var snapshot = new StallDetector.Snapshot(
                1,
                1,
                level.Queue,
                new[] { 5 },
                new[] { Group(false, (b, 10)) },
                new[] { new ColorId(0) });

            Assert.IsTrue(StallDetector.IsStalled(snapshot));
        }

        [Test]
        public void IsStalled_LinkedGroupNeedsTwoTrays_RespectsGroupSize()
        {
            // Two Trays, one held by an unexposed B on the Conveyor and no Slot
            // free: the linked A pair at the Queue front needs both Trays.
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB" },
                new[] { "A10 B10", "A10" },
                links: new[] { (0, 0), (1, 0) });
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var stuck = new StallDetector.Snapshot(
                2,
                1,
                level.Queue,
                new[] { 0, 0 },
                new[] { Group(true, (b, 5)), Group(false, (b, 5)) },
                new[] { a });
            var parkable = new StallDetector.Snapshot(
                2,
                2,
                level.Queue,
                new[] { 0, 0 },
                new[] { Group(true, (b, 5)), Group(false, (b, 5)) },
                new[] { a });

            Assert.IsTrue(StallDetector.IsStalled(stuck));
            Assert.IsFalse(StallDetector.IsStalled(parkable));
        }

        [Test]
        public void IsStalled_Call_LeavesStateUnchanged()
        {
            var sim = RingScenario();
            var state = sim.State;
            var before = Describe(state);

            StallDetector.IsStalled(state);

            Assert.AreEqual(before, Describe(state));
        }

        // D36: a Locked front with nothing else on the Conveyor or in the Slots is a
        // stall, and the simulation ends it with the existing "Locked" loss.
        [Test]
        public void IsStalled_OnlyLockedFrontNoKeyComing_TrueAndLevelLost()
        {
            // The only Key sits in a pocket of A at (4, 1); only an A Shooter could free it.
            var level = WithElements(
                Level(new[] { "AAAAAAAAAA", "AAAA.AAAAA", "AAAAAAAAAA", "A........." }, new[] { "!A10 A10 A10" }),
                Key(0, 4, 1));
            var sim = new Sim(level, Config);

            Assert.IsTrue(StallDetector.IsStalled(sim.State));
            StepUntil(sim, s => s.Phase == SimPhase.Lost, 2 * LapEndTick);
            Assert.AreEqual(LossReason.Stall, sim.State.LossReason);
        }

        // D36: a Key in flight counts as having opened its Lock.
        [Test]
        public void IsStalled_KeyFlyingToOnlyFrontLock_False()
        {
            var level = WithElements(Level(new[] { "..........", "AAAAAAAAAA" }, new[] { "!A10" }), Key(0, 0, 0));
            var sim = new Sim(level, NoAutoCheck);
            StepWith(sim);

            Assert.AreEqual(KeyPhase.Flying, sim.State.Keys[0].Phase);
            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        // D36: a waiting Key opens the Lock that a blind launch brings to the front,
        // so the position is alive; without the Key it is a stall.
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void IsStalled_WaitingKeyOpensLockAfterBlindLaunch_AliveOnlyWithKey(bool hasWaitingKey, bool expected)
        {
            var a = new ColorId(0);
            var c = new ColorId(1);
            var queue = new QueueLayout(1, new[]
            {
                new QueueCell(0, 0, new ShooterDef(c, 10, false), null),
                new QueueCell(0, 1, new ShooterDef(a, 10, false, true), null)
            });
            var snapshot = new StallDetector.Snapshot(
                5,
                5,
                queue,
                new[] { 0 },
                new StallDetector.SnapshotGroup[0],
                new[] { a },
                hasWaitingKey ? new[] { 0 } : new int[0],
                10);

            Assert.AreEqual(expected, StallDetector.IsStalled(snapshot));
        }

        // Which Lock a waiting Key opens depends on launch order: launching column 1
        // first would send the Key to the blind Lock there, launching column 0 first
        // sends it to the exposed one. One good order exists, so it is not a stall.
        [Test]
        public void IsStalled_KeyPairingDependsOnLaunchOrder_FindsTheGoodOrder()
        {
            var a = new ColorId(0);
            var c = new ColorId(1);
            var queue = new QueueLayout(2, new[]
            {
                new QueueCell(0, 0, new ShooterDef(c, 10, false), null),
                new QueueCell(0, 1, new ShooterDef(a, 10, false, true), null),
                new QueueCell(1, 0, new ShooterDef(c, 10, false), null),
                new QueueCell(1, 1, new ShooterDef(c, 10, false, true), null)
            });
            var snapshot = new StallDetector.Snapshot(
                1,
                1,
                queue,
                new[] { 0, 0 },
                new StallDetector.SnapshotGroup[0],
                new[] { a },
                new[] { 9 },
                10);

            Assert.IsFalse(StallDetector.IsStalled(snapshot));
        }

        // D40: an entry at 0 at the front vanishes without a move, so it never
        // blocks its column. One Tray and no Slot: launching the blind B would
        // hold the Tray for good, so only the skip reaches the exposed A behind it.
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void IsStalled_ZeroEntryAtFront_SkippedWithoutMove(bool isZero, bool expected)
        {
            var a = new ColorId(0);
            var b = new ColorId(1);
            var queue = new QueueLayout(1, new[]
            {
                new QueueCell(0, 0, new ShooterDef(b, 10, false), null),
                new QueueCell(0, 1, new ShooterDef(a, 10, false), null)
            });
            var zero = isZero ? new[] { (0, 0) } : new (int, int)[0];
            var snapshot = new StallDetector.Snapshot(
                1, 0, queue, new[] { 0 }, new StallDetector.SnapshotGroup[0], new[] { a }, new int[0], 1, zero);

            Assert.AreEqual(expected, StallDetector.IsStalled(snapshot));
        }

        // D40: a Locked entry at 0 waits for its Key like any Lock; once a waiting
        // Key opens it at the front it vanishes and the column moves on.
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void IsStalled_LockedZeroEntryAtFront_SkippedOnlyWhenOpened(bool hasWaitingKey, bool expected)
        {
            var a = new ColorId(0);
            var b = new ColorId(1);
            var queue = new QueueLayout(1, new[]
            {
                new QueueCell(0, 0, new ShooterDef(b, 10, false, true), null),
                new QueueCell(0, 1, new ShooterDef(a, 10, false), null)
            });
            var keys = hasWaitingKey ? new[] { 0 } : new int[0];
            var snapshot = new StallDetector.Snapshot(
                1, 1, queue, new[] { 0 }, new StallDetector.SnapshotGroup[0], new[] { a }, keys, 1, new[] { (0, 0) });

            Assert.AreEqual(expected, StallDetector.IsStalled(snapshot));
        }

        // D40: a linked 0 member never opens its column on its own, and its
        // mixed group launches whole on a Tray per member. With no Slot the pair
        // holds its two Trays for good, so the exposed A behind the 0 member
        // needs a third Tray: one or two Trays stall, three do not. Skipping the
        // 0 member alone, or not counting it for a Tray, would answer "not
        // stalled" with two.
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        public void IsStalled_LinkedZeroMember_GroupLaunchNeedsTrayForEveryMember(int trays, bool expected)
        {
            var a = new ColorId(0);
            var b = new ColorId(1);
            var queue = new QueueLayout(2, new[]
            {
                new QueueCell(0, 0, new ShooterDef(b, 10, false), 0),
                new QueueCell(0, 1, new ShooterDef(a, 10, false), null),
                new QueueCell(1, 0, new ShooterDef(b, 10, false), 0)
            });
            var snapshot = new StallDetector.Snapshot(
                trays, 0, queue, new[] { 0, 0 }, new StallDetector.SnapshotGroup[0], new[] { a }, new int[0], 1, new[] { (0, 0) });

            Assert.AreEqual(expected, StallDetector.IsStalled(snapshot));
        }

        // D40: a riding group with a member at 0 still holds a Tray for that
        // member. The blind pair rides with no Slot to park in, so the exposed A
        // in the Queue needs a third Tray.
        [TestCase(2, true)]
        [TestCase(3, false)]
        public void IsStalled_RidingGroupWithZeroMember_HoldsEveryTray(int trays, bool expected)
        {
            var a = new ColorId(0);
            var b = new ColorId(1);
            var d = new ColorId(2);
            var queue = new QueueLayout(1, new[] { new QueueCell(0, 0, new ShooterDef(a, 10, false), null) });
            var riding = Group(true, (b, 0), (d, 10));
            var snapshot = new StallDetector.Snapshot(trays, 0, queue, new[] { 0 }, new[] { riding }, new[] { a });

            Assert.AreEqual(expected, StallDetector.IsStalled(snapshot));
        }

        // D40: the simulation's snapshot of a riding pair with a member at 0
        // keeps both members, so the detector counts both Trays.
        [Test]
        public void Snapshot_RidingPairWithZeroMember_KeepsBothMembers()
        {
            var level = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10", "B10" }, links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, NoAutoCheck);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            var snapshot = StallDetector.Snapshot.From(sim.State);

            Assert.AreEqual(1, snapshot.Groups.Count);
            Assert.AreEqual(2, snapshot.Groups[0].Members.Count);
            Assert.AreEqual(10, snapshot.Groups[0].Members[0].Ammo);
            Assert.AreEqual(0, snapshot.Groups[0].Members[1].Ammo);
            Assert.IsTrue(snapshot.Groups[0].IsOnConveyor);
            SuperShooterTests.AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: an all-0 diagonal group is skipped only once it is launchable.
        // The blind B in column 1 must launch first; with a Slot it parks and
        // frees the only Tray, so once the group vanishes the exposed A behind
        // it launches (not stalled). Without a Slot the B keeps the Tray
        // (stalled). If the group vanished at once, the A would launch first in
        // both cases.
        [TestCase(1, false)]
        [TestCase(0, true)]
        public void IsStalled_AllZeroDiagonalGroup_SkippedOnlyWhenLaunchable(int slots, bool expected)
        {
            var a = new ColorId(0);
            var b = new ColorId(1);
            var c = new ColorId(2);
            var queue = new QueueLayout(2, new[]
            {
                new QueueCell(0, 0, new ShooterDef(c, 10, false), 0),
                new QueueCell(0, 1, new ShooterDef(a, 10, false), null),
                new QueueCell(1, 0, new ShooterDef(b, 10, false), null),
                new QueueCell(1, 1, new ShooterDef(c, 10, false), 0)
            });
            var snapshot = new StallDetector.Snapshot(
                1, slots, queue, new[] { 0, 0 }, new StallDetector.SnapshotGroup[0], new[] { a }, new int[0], 1, new[] { (0, 0), (1, 1) });

            Assert.AreEqual(expected, StallDetector.IsStalled(snapshot));
        }

        // D40: the simulation and the detector agree on dev_links after the
        // owner's Super Shooter on amber: the linked amber at 0 blocks nothing
        // for good, so the level is not stalled.
        [Test]
        public void IsStalled_DevLinksAfterSuperShooterOnAmber_False()
        {
            var level = DevLinks();
            var sim = new Sim(level, NoAutoCheck);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));
            Assert.AreEqual(0, sim.State.Queue.Front(0).Ammo);

            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        // D40: a Super Shooter that leaves an entry at 0 behind a front still
        // lets the detector snapshot the Queue (a QueueCell cannot hold 0).
        [Test]
        public void IsStalled_AfterSuperShooterLeftZeroEntry_SnapshotsAndFindsProgress()
        {
            var level = TwoColorLevel();
            var sim = new Sim(level, NoAutoCheck);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));
            Assert.AreEqual(0, sim.State.Queue.EntryAt(1, 1).Ammo);

            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        // Module 25: hand-built Queues for the Plank cases; A is under the Plank, B is blind everywhere.
        private static readonly ColorId PlankA = new ColorId(0);
        private static readonly ColorId BlindB = new ColorId(1);

        private static QueueLayout Queue(params QueueCell[] cells) => new QueueLayout(3, cells);

        private static QueueCell HammerAt(int column, int row) => new QueueCell(column, row, ShooterDef.Hammer(), null);

        private static QueueCell ShooterAt(int column, int row, ColorId color, bool isLocked = false) =>
            new QueueCell(column, row, new ShooterDef(color, 10, false, isLocked), null);

        private static StallDetector.Snapshot PlankSnapshot(
            QueueLayout queue, StallDetector.SnapshotGroup[] groups, IReadOnlyList<int> plankKeyX = null) =>
            new StallDetector.Snapshot(
                5, 5, queue, new int[queue.ColumnCount], groups, new ColorId[0], new int[0], 10, null, new[] { PlankA }, plankKeyX);

        // D56: the only progress is an A Shooter launched after the Plank breaks, which needs the Hammer behind the
        // blind B10 to reach the front and leave by itself.
        [Test]
        public void IsStalled_AliveOnlyBecauseHammerWillReachFront_False()
        {
            var queue = Queue(ShooterAt(0, 0, BlindB), HammerAt(0, 1), ShooterAt(1, 0, PlankA));

            Assert.IsFalse(StallDetector.IsStalled(PlankSnapshot(queue, new StallDetector.SnapshotGroup[0])));
        }

        // D56: a Hammer already in flight counts as landed; the riding A Shooter will see its Cubes.
        [Test]
        public void IsStalled_LastHammerInFlightAShooterRiding_False()
        {
            var queue = Queue(ShooterAt(0, 0, BlindB));

            Assert.IsFalse(StallDetector.IsStalled(PlankSnapshot(queue, new[] { Group(true, (PlankA, 10)) })));
        }

        // D56: a riding A Shooter becomes progress in a later search state, once a launch let the Hammer go.
        [Test]
        public void IsStalled_RidingShooterProgressAfterHammerLeaves_False()
        {
            var queue = Queue(ShooterAt(0, 0, BlindB), HammerAt(0, 1));

            Assert.IsFalse(StallDetector.IsStalled(PlankSnapshot(queue, new[] { Group(true, (PlankA, 10)) })));
        }

        // D56: the Hammer sits behind a Lock no Key can open, so the Plank never breaks and A is never exposed.
        [Test]
        public void IsStalled_HammerBehindUnopenableLockPlankUnbroken_True()
        {
            var queue = Queue(ShooterAt(0, 0, BlindB, isLocked: true), HammerAt(0, 1), ShooterAt(1, 0, PlankA));

            Assert.IsTrue(StallDetector.IsStalled(PlankSnapshot(queue, new StallDetector.SnapshotGroup[0])));
        }

        // Module 25: a Key the Plank's break alone releases opens the Lock over the only A Shooter.
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void IsStalled_LockedAShooterKeyFreedByPlank_AliveOnlyWithPlankKey(bool hasPlankKey, bool isStalled)
        {
            var queue = Queue(ShooterAt(0, 0, PlankA, isLocked: true), HammerAt(1, 0));
            var snapshot = PlankSnapshot(queue, new StallDetector.SnapshotGroup[0], hasPlankKey ? new[] { 4 } : null);

            Assert.AreEqual(isStalled, StallDetector.IsStalled(snapshot));
        }

        // Module 25: dev_planks at the start, and with its front Hammer gone, is alive.
        [Test]
        public void IsStalled_DevPlanksStart_False()
        {
            var sim = new Sim(DevPlanks(), NoAutoCheck);

            Assert.IsFalse(StallDetector.IsStalled(sim.State));
            StepIdle(sim, 1);
            Assert.AreEqual(3, sim.State.Queue.HammerCount);
            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        private static StallDetector.SnapshotGroup Group(bool isOnConveyor, params (ColorId Color, int Ammo)[] members) =>
            new StallDetector.SnapshotGroup(members, isOnConveyor);

        private static string Describe(SimState state)
        {
            var parts = new List<string>
            {
                $"tick {state.Tick} phase {state.Phase} trays {state.FreeTrays} slots {state.FreeSlots} cubes {state.BoardView.TotalCubeCount}"
            };
            for (var c = 0; c < state.Queue.ColumnCount; c++)
            {
                parts.Add($"column {c} rows {state.Queue.RowCount(c)}");
            }

            foreach (var s in state.Shooters)
            {
                parts.Add($"shooter {s.Id} {s.Location} pos {s.Position} slot {s.SlotIndex} ammo {s.Ammo}");
            }

            return string.Join("; ", parts);
        }
    }
}
