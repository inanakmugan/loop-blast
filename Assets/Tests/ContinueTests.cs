using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.ContinueTestHelpers;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The continue flow in the simulation (D25, MECHANICS 7: continue offer, OQ4).</summary>
    public sealed class ContinueTests
    {
        private const int MaxTicks = 60 * 600;

        // --- Accepting the input ---

        [Test]
        public void Continue_WhileNormal_RejectedNotLost()
        {
            var sim = new Sim(SixInOneColumn(), Config);

            var events = StepWith(sim, SimInput.Continue());

            CollectionAssert.AreEqual(new SimEvent[] { new InputRejected(0, SimInput.Continue(), InputRejectReason.NotLost) }, events);
            Assert.AreEqual(0, sim.State.ContinuesUsed);
        }

        [Test]
        public void Continue_AfterWin_RejectedPhaseNotAccepting()
        {
            var sim = new Sim(TinyLevel(), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Phase == SimPhase.Won, LapBound);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.Continue());

            CollectionAssert.AreEqual(new SimEvent[] { new InputRejected(tick, SimInput.Continue(), InputRejectReason.PhaseNotAccepting) }, events);
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
        }

        [Test]
        public void Step_LostWithoutContinue_StaysLost()
        {
            var sim = LoseByOverflow();

            StepIdle(sim, 10);
            var events = StepWith(sim, SimInput.LaunchFromSlot(0));

            Assert.AreEqual(SimPhase.Lost, sim.State.Phase);
            Assert.AreEqual(InputRejectReason.PhaseNotAccepting, OfType<InputRejected>(events)[0].Reason);
        }

        // D25: inputs listed before the Continue are rejected; those after it run in the input step.
        [Test]
        public void Continue_WithInputsAround_BeforeRejectedAfterApplied()
        {
            var sim = LoseByOverflow();
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.LaunchFromSlot(0), SimInput.Continue(), SimInput.LaunchFromTemporarySlot(0));

            Assert.AreEqual(new InputRejected(tick, SimInput.LaunchFromSlot(0), InputRejectReason.PhaseNotAccepting), events[0]);
            Assert.AreEqual(new ContinueApplied(tick, LossReason.SlotOverflow, 1), events[1]);
            var launched = OfType<ShooterLaunched>(events);
            Assert.AreEqual(1, launched.Count);
            Assert.AreEqual(3, launched[0].ShooterId);
            Assert.AreEqual(0, launched[0].FromTemporarySlot);
            Assert.IsNull(launched[0].FromSlot);
        }

        [Test]
        public void Continue_TwoInOneTick_SecondRejectedNotLost()
        {
            var sim = LoseByOverflow();
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.Continue(), SimInput.Continue());

            CollectionAssert.Contains(events, new InputRejected(tick, SimInput.Continue(), InputRejectReason.NotLost));
            Assert.AreEqual(1, sim.State.ContinuesUsed);
        }

        // --- After "Out of space" (MECHANICS 7, OQ4) ---

        // Reference (Level 69): the excess parked Shooters move up into a
        // temporary row, leaving 4 of the 5 normal Slots filled and 1 free.
        [Test]
        public void Continue_AfterSlotOverflow_MovesRightmostToTemporaryRowAndParksLoser()
        {
            var sim = LoseByOverflow();
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.Continue());

            var expected = new SimEvent[]
            {
                new ContinueApplied(tick, LossReason.SlotOverflow, 1),
                new TemporaryRowOpened(tick),
                new ShooterMovedToTemporaryRow(tick, 3, 3, 0),
                new ShooterMovedToTemporaryRow(tick, 4, 4, 1),
                new ShooterParked(tick, 5, 3, 8)
            };
            CollectionAssert.AreEqual(expected, events.GetRange(0, expected.Length));
            var state = sim.State;
            Assert.AreEqual(SimPhase.Normal, state.Phase);
            Assert.IsNull(state.LossReason);
            Assert.AreEqual(1, state.FreeSlots, "4 of 5 normal Slots filled");
            Assert.AreEqual(5, state.FreeTrays);
            Assert.IsTrue(state.IsTemporaryRowOpen);
            Assert.AreEqual(2, state.TemporaryRowLength);
            Assert.AreEqual(3, state.InTemporaryRowAt(0).Id);
            Assert.AreEqual(4, state.InTemporaryRowAt(1).Id);
            Assert.AreEqual(ShooterLocation.InTemporaryRow, state.Shooters[3].Location);
            Assert.AreEqual(1, state.Shooters[4].TemporaryIndex);
            Assert.AreEqual(-1, state.Shooters[4].SlotIndex);
            Assert.AreEqual(5, state.ParkedAt(3).Id, "the loser in the leftmost free Slot");
            Assert.IsNull(state.ParkedAt(4));
        }

        [Test]
        public void LaunchFromTemporarySlot_Relaunched_ParksInNormalSlotNeverInTemporaryRow()
        {
            var sim = LoseByOverflow();
            StepWith(sim, SimInput.Continue());

            StepWith(sim, SimInput.LaunchFromTemporarySlot(0));
            var events = StepUntil(sim, s => s.Shooters[3].Location == ShooterLocation.Parked, LapBound);

            Assert.AreEqual(4, sim.State.Shooters[3].SlotIndex, "the free normal Slot");
            Assert.AreEqual(6, sim.State.Shooters[3].Ammo);
            Assert.AreEqual(0, OfType<ShooterMovedToTemporaryRow>(events).Count);
            Assert.IsNull(sim.State.InTemporaryRowAt(0), "the cell stays empty");
            Assert.AreEqual(4, sim.State.InTemporaryRowAt(1).Id);
            Assert.AreEqual(2, sim.State.TemporaryRowLength);
        }

        [Test]
        public void LaunchFromTemporarySlot_LastShooterLeaves_RowCloses()
        {
            var sim = LoseByOverflow();
            StepWith(sim, SimInput.Continue());
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.LaunchFromTemporarySlot(1), SimInput.LaunchFromTemporarySlot(0));

            CollectionAssert.Contains(events, new ShooterLaunched(tick, 4, 4, sim.State.Shooters[4].Color, 8, null, 1));
            Assert.AreEqual(1, OfType<TemporaryRowClosed>(events).Count);
            Assert.IsInstanceOf<TemporaryRowClosed>(events[events.FindIndex(e => e is ShooterLaunched l && l.ShooterId == 3) + 1]);
            Assert.IsFalse(sim.State.IsTemporaryRowOpen);
            Assert.AreEqual(0, sim.State.TemporaryRowLength);
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void LaunchFromTemporarySlot_OutOfRange_RejectedTemporarySlotEmpty(int index)
        {
            var sim = LoseByOverflow();
            StepWith(sim, SimInput.Continue());

            var events = StepWith(sim, SimInput.LaunchFromTemporarySlot(index));

            Assert.AreEqual(InputRejectReason.TemporarySlotEmpty, OfType<InputRejected>(events)[0].Reason);
        }

        [Test]
        public void LaunchFromTemporarySlot_EmptiedCell_RejectedTemporarySlotEmpty()
        {
            var sim = LoseByOverflow();
            StepWith(sim, SimInput.Continue());
            StepWith(sim, SimInput.LaunchFromTemporarySlot(0));

            var events = StepWith(sim, SimInput.LaunchFromTemporarySlot(0));

            Assert.AreEqual(InputRejectReason.TemporarySlotEmpty, OfType<InputRejected>(events)[0].Reason);
        }

        [Test]
        public void LaunchFromTemporarySlot_BeforeAnyContinue_RejectedTemporarySlotEmpty()
        {
            var sim = new Sim(SixInOneColumn(), Config);

            var events = StepWith(sim, SimInput.LaunchFromTemporarySlot(0));

            Assert.AreEqual(InputRejectReason.TemporarySlotEmpty, OfType<InputRejected>(events)[0].Reason);
        }

        // Reference (Level 69): a linked group may be split between the two rows.
        [Test]
        public void Continue_LinkedPairAtSlotBoundary_SplitsPairAcrossRows()
        {
            var sim = LoseWithPairInSlotsTwoAndThree();
            Assert.AreEqual(0, sim.State.ParkedAt(2).Id);
            Assert.AreEqual(1, sim.State.ParkedAt(3).Id);
            Assert.AreEqual(4, sim.State.ParkedAt(4).Id);

            StepWith(sim, SimInput.Continue());

            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            Assert.AreEqual(2, sim.State.Shooters[0].SlotIndex);
            Assert.AreEqual(ShooterLocation.InTemporaryRow, sim.State.Shooters[1].Location);
            Assert.AreEqual(0, sim.State.Shooters[1].TemporaryIndex);
            Assert.AreEqual(4, sim.State.InTemporaryRowAt(1).Id);
            Assert.AreEqual(5, sim.State.ParkedAt(3).Id);
        }

        // Verified: tapping any member of a parked group relaunches the whole
        // group, even when it is split between the temporary row and the Slots.
        [TestCase(true)]
        [TestCase(false)]
        public void Launch_MemberOfSplitPair_LaunchesWholeGroupFromBothRows(bool isTapOnTemporaryRow)
        {
            var sim = LoseWithPairInSlotsTwoAndThree();
            StepWith(sim, SimInput.Continue());
            var tick = sim.State.Tick;

            var events = StepWith(sim, isTapOnTemporaryRow ? SimInput.LaunchFromTemporarySlot(0) : SimInput.LaunchFromSlot(2));

            var launched = OfType<ShooterLaunched>(events);
            Assert.AreEqual(2, launched.Count);
            Assert.AreEqual(new ShooterLaunched(tick, 0, 0, sim.State.Shooters[0].Color, 8, 2, null), launched[0]);
            Assert.AreEqual(new ShooterLaunched(tick, 1, 0, sim.State.Shooters[1].Color, 8, null, 0), launched[1]);
            Assert.AreEqual(3, sim.State.FreeTrays);
            Assert.AreEqual(2, sim.State.FreeSlots, "Slots 0, 1 and the loser's, compacted");
            Assert.AreEqual(5, sim.State.ParkedAt(2).Id);
            Assert.AreEqual(4, sim.State.InTemporaryRowAt(1).Id, "the other temporary cell is untouched");
        }

        [Test]
        public void Launch_SplitPairRelaunched_ParksWholeInNormalSlots()
        {
            var sim = LoseWithPairInSlotsTwoAndThree();
            StepWith(sim, SimInput.Continue());
            StepWith(sim, SimInput.LaunchFromTemporarySlot(0));

            StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.Parked, LapBound);

            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            Assert.AreEqual(3, sim.State.Shooters[0].SlotIndex);
            Assert.AreEqual(4, sim.State.Shooters[1].SlotIndex);
            Assert.IsNull(sim.State.InTemporaryRowAt(0), "the pair's cell stays empty");
            Assert.AreEqual(4, sim.State.InTemporaryRowAt(1).Id);
        }

        [Test]
        public void Continue_SecondOverflowAfterContinue_LosesAgainAndContinuesAgain()
        {
            var sim = LoseByOverflow();
            StepWith(sim, SimInput.Continue());
            StepWith(sim, SimInput.LaunchFromTemporarySlot(0));
            StepUntil(sim, s => s.FreeSlots == 0, LapBound);
            StepWith(sim, SimInput.LaunchFromTemporarySlot(1));
            Assert.IsFalse(sim.State.IsTemporaryRowOpen, "both left, the row closed");

            var lossEvents = StepUntil(sim, s => s.Phase == SimPhase.Lost, LapBound);
            CollectionAssert.Contains(lossEvents, new Lost(sim.State.Tick - 1, LossReason.SlotOverflow));
            var tick = sim.State.Tick;
            var events = StepWith(sim, SimInput.Continue());

            Assert.AreEqual(new ContinueApplied(tick, LossReason.SlotOverflow, 2), events[0]);
            Assert.AreEqual(new TemporaryRowOpened(tick), events[1], "a closed row opens again");
            Assert.AreEqual(2, OfType<ShooterMovedToTemporaryRow>(events).Count);
            Assert.AreEqual(2, sim.State.ContinuesUsed);
            Assert.AreEqual(1, sim.State.FreeSlots);
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[4].Location, "the second loser parked");
        }

        // Module 33: like the wall column, 70 rows and seven A10 in one column, so a Shooter is still in the Queue
        // after the first continue.
        private static LevelData SevenInOneColumn()
        {
            const int height = 70;
            var rows = new string[height];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = ".A.";
            }

            var level = Level(rows, new[] { "A10 A10 A10 A10 A10 A10 A10" });
            return WithElements(level, Wall(0, 0, 0, 1, height), Wall(1, 2, 0, 1, height));
        }

        // D67, Module 33: a second "Out of space" while the temporary row is still open can be continued again; the
        // new moves are appended after the open row's cells (no second TemporaryRowOpened) and the price steps on.
        // Plays SevenInOneColumn into a second "Out of space" with the temporary row still open: five A10 park, the
        // sixth overflows and is continued (two move up, one Slot free), then the seventh from the Queue and the first
        // row Shooter ride for that one Slot. Returns on the tick after the second loss; every event goes to log.
        private static Sim LoseTwiceWithRowOpen(List<SimEvent> log)
        {
            var sim = new Sim(SevenInOneColumn(), Config);
            log.AddRange(sim.InitialEvents);
            var five = new SimInput[5];
            for (var i = 0; i < five.Length; i++)
            {
                five[i] = SimInput.LaunchFromQueue(0);
            }

            log.AddRange(StepWith(sim, five));
            log.AddRange(StepUntil(sim, s => s.FreeSlots == 0, LapBound));
            log.AddRange(StepWith(sim, SimInput.LaunchFromQueue(0)));
            log.AddRange(StepUntil(sim, s => s.Phase == SimPhase.Lost, LapBound));
            log.AddRange(StepWith(sim, SimInput.Continue()));
            Assert.AreEqual(2, sim.State.TemporaryRowLength);
            Assert.AreEqual(1, sim.State.FreeSlots);

            log.AddRange(StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromTemporarySlot(0)));
            log.AddRange(StepUntil(sim, s => s.Phase == SimPhase.Lost, LapBound));
            Assert.AreEqual(LossReason.SlotOverflow, sim.State.LossReason);
            Assert.IsTrue(sim.State.IsTemporaryRowOpen, "the second Shooter of the row still waits there");
            return sim;
        }

        [Test]
        public void Continue_SecondOverflowWithRowOpen_AppendsAfterExistingCells()
        {
            var sim = LoseTwiceWithRowOpen(new List<SimEvent>());
            var waiting = sim.State.InTemporaryRowAt(1).Id;
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.Continue());

            Assert.AreEqual(new ContinueApplied(tick, LossReason.SlotOverflow, 2), events[0]);
            Assert.AreEqual(0, OfType<TemporaryRowOpened>(events).Count, "the row was open");
            var moved = OfType<ShooterMovedToTemporaryRow>(events);
            Assert.AreEqual(2, moved.Count);
            Assert.AreEqual(2, moved[0].ToIndex);
            Assert.AreEqual(3, moved[1].ToIndex);
            Assert.AreEqual(4, sim.State.TemporaryRowLength);
            Assert.IsNull(sim.State.InTemporaryRowAt(0), "the cell emptied before stays a gap");
            Assert.AreEqual(waiting, sim.State.InTemporaryRowAt(1).Id);
            Assert.AreEqual(1, sim.State.FreeSlots);
            Assert.AreEqual(2, sim.State.ContinuesUsed);
        }

        [Test]
        public void Continue_SecondOverflowWithRowOpen_ThenPlayOn_Wins()
        {
            var sim = LoseTwiceWithRowOpen(new List<SimEvent>());
            StepWith(sim, SimInput.Continue());

            RunThroughLosses(sim, ContinueAndPlay(10), MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
        }

        // --- CanContinueStall (Module 33): the Locked continue is offered only when a front-row Lock can open ---

        [Test]
        public void CanContinueStall_StallWithFrontLock_True()
        {
            Assert.IsTrue(LoseByStall(LockedFront()).State.CanContinueStall);
        }

        [Test]
        public void CanContinueStall_StallWithoutLock_False()
        {
            var sim = new Sim(RingLevel(), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Phase == SimPhase.Lost || s.FreeSlots == 0, LapBound);
            if (sim.State.Phase != SimPhase.Lost)
            {
                StepWith(sim, SimInput.LaunchFromQueue(0));
                StepUntil(sim, s => s.Phase == SimPhase.Lost, LapBound * 3);
            }

            Assert.AreEqual(LossReason.Stall, sim.State.LossReason);
            Assert.IsFalse(sim.State.CanContinueStall, "a plain soft-lock: a continue would open nothing");
        }

        [Test]
        public void CanContinueStall_OutOfSpaceOrPlaying_False()
        {
            Assert.IsFalse(LoseByOverflow().State.CanContinueStall);
            Assert.IsFalse(new Sim(LockedFront(), Config).State.CanContinueStall, "not lost yet");
        }

        [Test]
        public void CanContinueStall_AfterTheContinueOpenedTheLock_False()
        {
            var sim = LoseByStall(LockedFront());
            StepWith(sim, SimInput.Continue());

            Assert.IsFalse(sim.State.CanContinueStall);
        }

        // I4 with both continue kinds: a stall continue and its replay give identical event lists.
        [Test]
        public void Run_ReplayWithStallContinue_IdenticalEvents()
        {
            var recorded = RunThroughLosses(new Sim(LockedFront(), Config), ContinueAndPlay(1), MaxTicks);
            Assert.AreEqual(1, OfType<ContinueApplied>(recorded.Events).Count);
            Assert.AreEqual(LossReason.Stall, OfType<ContinueApplied>(recorded.Events)[0].Reason);
            Assert.IsInstanceOf<Won>(recorded.Events[recorded.Events.Count - 1]);

            var first = RunThroughLosses(new Sim(LockedFront(), Config), Replay(recorded.Inputs), recorded.Ticks);
            var second = RunThroughLosses(new Sim(LockedFront(), Config), Replay(recorded.Inputs), recorded.Ticks);

            CollectionAssert.AreEqual(recorded.Events, first.Events);
            CollectionAssert.AreEqual(first.Events, second.Events);
        }

        [Test]
        public void Run_SecondOverflowWithRowOpenTwice_IdenticalEvents()
        {
            var first = new List<SimEvent>();
            var second = new List<SimEvent>();
            var a = LoseTwiceWithRowOpen(first);
            var b = LoseTwiceWithRowOpen(second);
            first.AddRange(StepWith(a, SimInput.Continue()));
            second.AddRange(StepWith(b, SimInput.Continue()));
            first.AddRange(RunThroughLosses(a, ContinueAndPlay(10), MaxTicks).Events);
            second.AddRange(RunThroughLosses(b, ContinueAndPlay(10), MaxTicks).Events);

            Assert.That(OfType<ContinueApplied>(first).Count, Is.GreaterThanOrEqualTo(2));
            Assert.IsInstanceOf<Won>(first[first.Count - 1]);
            CollectionAssert.AreEqual(first, second);
        }

        // D19: the Finale counts every remaining Shooter, so the temporary row counts.
        [Test]
        public void Continue_TemporaryRowShooters_CountForFinaleTrigger()
        {
            var sim = LoseByOverflow();

            var events = StepWith(sim, SimInput.Continue());

            // 4 parked + 2 in the temporary row = 6 > 5 Slots; without the row it would be 4.
            Assert.AreEqual(0, OfType<FinaleEntered>(events).Count);
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);
            Assert.AreEqual(0, sim.State.Queue.RemainingToRide);
        }

        [Test]
        public void Continue_ThenPlayOn_FinaleAndWin()
        {
            var sim = LoseByOverflow();

            var result = RunThroughLosses(sim, ContinueAndPlay(10), MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var finale = OfType<FinaleEntered>(result.Events);
            Assert.AreEqual(1, finale.Count);
            Assert.Greater(finale[0].Tick, OfType<ContinueApplied>(result.Events)[0].Tick);
            Assert.AreEqual(1, OfType<Won>(result.Events).Count);
            foreach (var shooter in sim.State.Shooters)
            {
                Assert.AreEqual(ShooterLocation.Gone, shooter.Location);
            }
        }

        // D40 with D25: Super Shooter takes Ammo from the temporary row too, after the normal Slots.
        [Test]
        public void SuperShooter_AfterContinue_RemovesTemporaryRowShootersAndClosesRow()
        {
            var sim = LoseByOverflow();
            StepWith(sim, SimInput.Continue());
            var a = ColorOf(SixInOneColumn(), 'A');

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            Assert.AreEqual(1, OfType<TemporaryRowClosed>(events).Count);
            Assert.AreEqual(6, OfType<ShooterRemoved>(events).Count);
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.IsFalse(sim.State.IsTemporaryRowOpen);
        }

        // --- After "Locked" (D25 ASSUMED, D15, D23, D36) ---

        // 7x3 ring of A (20) around a Key; column 0: a Locked A10 in front of an
        // A10. Nothing can launch and the Key is walled in: a stall.
        private static LevelData LockedFront() => WithElements(
            Level(new[] { "AAAAAAA", "AAA.AAA", "AAAAAAA" }, new[] { "!A10 A10" }),
            Key(0, 3, 1));

        private static Sim LoseByStall(LevelData level)
        {
            var sim = new Sim(level, Config);
            StepUntil(sim, s => s.Phase == SimPhase.Lost, LapBound * 3);
            Assert.AreEqual(LossReason.Stall, sim.State.LossReason);
            return sim;
        }

        [Test]
        public void Continue_AfterStall_OpensFrontRowLockAndPlayResumes()
        {
            var sim = LoseByStall(LockedFront());
            var tick = sim.State.Tick;
            var checks = sim.State.StallChecks;
            var entry = sim.State.Queue.Front(0);

            var events = StepWith(sim, SimInput.Continue());

            Assert.AreEqual(new ContinueApplied(tick, LossReason.Stall, 1), events[0]);
            Assert.AreEqual(new LockOpened(tick, -1, entry.Id, entry.Shooter.Color, 10), events[1]);
            Assert.IsFalse(sim.State.Queue.Front(0).IsLocked);

            // Two Shooters <= 5 Slots: the level was in Finale from tick 0 and returns to it.
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
            Assert.AreEqual(checks + 1, sim.State.StallChecks, "the stall check ran again in the continue tick");
            Assert.IsFalse(sim.State.IsTemporaryRowOpen, "no temporary row after Locked");
        }

        [Test]
        public void Continue_AfterStall_ThenPlayOn_WinsAndDiscardsKey()
        {
            var sim = LoseByStall(LockedFront());
            StepWith(sim, SimInput.Continue());

            var result = RunThroughLosses(sim, ContinueAndPlay(1), MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.AreEqual(1, OfType<KeyDiscarded>(result.Events).Count, "its Lock was opened by the continue");
        }

        // RingLevel with one Tray and one Slot: B10 parks blind, B20 cannot park
        // and holds the Tray. No Lock to open, so the check run by the continue
        // finds the same stall and the level is lost again in the same tick.
        [Test]
        public void Continue_AfterStallWithNoLockToOpen_LostAgainSameTick()
        {
            var sim = new Sim(RingLevel(), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Phase == SimPhase.Lost || s.FreeSlots == 0, LapBound);
            if (sim.State.Phase != SimPhase.Lost)
            {
                StepWith(sim, SimInput.LaunchFromQueue(0));
                StepUntil(sim, s => s.Phase == SimPhase.Lost, LapBound * 3);
            }

            Assert.AreEqual(LossReason.Stall, sim.State.LossReason);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.Continue());

            Assert.AreEqual(new ContinueApplied(tick, LossReason.Stall, 1), events[0]);
            Assert.AreEqual(new Lost(tick, LossReason.Stall), events[events.Count - 1]);
            Assert.AreEqual(0, OfType<LockOpened>(events).Count);
            Assert.AreEqual(SimPhase.Lost, sim.State.Phase);
        }

        // --- The stall check with the temporary row ---

        [Test]
        public void IsStalled_AfterOverflowContinue_FalseAndSnapshotCountsTemporaryRow()
        {
            var sim = LoseByOverflow();
            StepWith(sim, SimInput.Continue());

            var snapshot = StallDetector.Snapshot.From(sim.State);

            var temporary = 0;
            foreach (var group in snapshot.Groups)
            {
                temporary += group.TemporaryMemberCount;
            }

            Assert.AreEqual(2, temporary);
            Assert.AreEqual(6, snapshot.Groups.Count);
            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        // One Tray, two Slots (hand-built: the validator needs Slots <= Trays).
        // A blind B10 rides and holds the Tray; a parked blind A-B pair waits with
        // `temporary` members in the temporary row; an exposed A10 waits in the
        // Queue. The B10 can park only if a normal Slot is free, which frees the
        // Tray for the A10.
        [TestCase(0, true)]
        [TestCase(1, false)]
        [TestCase(2, false)]
        public void IsStalled_SplitPairInTemporaryRow_UsesNormalSlotsOnlyForOtherMembers(int temporary, bool expected)
        {
            var level = RingLevel(trays: 1);
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var snapshot = new StallDetector.Snapshot(
                1,
                2,
                level.Queue,
                new[] { 2 },
                new[]
                {
                    new StallDetector.SnapshotGroup(new[] { (b, 10), (b, 10) }, false, temporary),
                    new StallDetector.SnapshotGroup(new[] { (b, 10) }, true)
                },
                new[] { a });

            Assert.AreEqual(expected, StallDetector.IsStalled(snapshot));
        }

        // Nothing parks in the temporary row again: a group that leaves it needs
        // normal Slots. One Tray, one Slot held by a blind B10; a blind B10 waits
        // in the temporary row; the Queue front is a blind B10 with an exposed
        // A10 behind it. Taking the temporary Shooter out frees nothing, so the
        // Queue's B10 can never leave: stalled.
        [Test]
        public void IsStalled_RelaunchedFromTemporaryRow_NeedsNormalSlot()
        {
            var level = RingLevel(trays: 1);
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var snapshot = new StallDetector.Snapshot(
                1,
                1,
                level.Queue,
                new[] { 0 },
                new[]
                {
                    new StallDetector.SnapshotGroup(new[] { (b, 10) }, false),
                    new StallDetector.SnapshotGroup(new[] { (b, 10) }, false, 1)
                },
                new[] { a });

            Assert.IsTrue(StallDetector.IsStalled(snapshot));
        }

        [Test]
        public void SnapshotGroup_RidingWithTemporaryMembers_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                new StallDetector.SnapshotGroup(new[] { (new ColorId(0), 10) }, true, 1));
        }

        // --- Determinism (I4) ---

        [Test]
        public void Run_ReplayWithContinues_IdenticalEvents()
        {
            var recorded = RunThroughLosses(new Sim(SixInOneColumn(), Config), OverflowThenPlay(), MaxTicks);
            Assert.Greater(OfType<ContinueApplied>(recorded.Events).Count, 0, "the log holds a continue");
            Assert.IsInstanceOf<Won>(recorded.Events[recorded.Events.Count - 1]);

            var first = RunThroughLosses(new Sim(SixInOneColumn(), Config), Replay(recorded.Inputs), recorded.Ticks);
            var second = RunThroughLosses(new Sim(SixInOneColumn(), Config), Replay(recorded.Inputs), recorded.Ticks);

            CollectionAssert.AreEqual(recorded.Events, first.Events);
            CollectionAssert.AreEqual(first.Events, second.Events);
        }

        // The LoseByOverflow script (five launches on tick 0, a sixth once every
        // Slot is taken), then ContinueAndPlay.
        private static Policy OverflowThenPlay()
        {
            var play = ContinueAndPlay(10);
            var isSixthLaunched = false;
            return state =>
            {
                if (state.Tick == 0)
                {
                    var five = new SimInput[5];
                    for (var i = 0; i < five.Length; i++)
                    {
                        five[i] = SimInput.LaunchFromQueue(0);
                    }

                    return five;
                }

                if (!isSixthLaunched)
                {
                    if (state.FreeSlots != 0)
                    {
                        return new SimInput[0];
                    }

                    isSixthLaunched = true;
                    return new[] { SimInput.LaunchFromQueue(0) };
                }

                // Wait for the overflow; GreedyFront would relaunch in time.
                if (state.ContinuesUsed == 0 && state.Phase != SimPhase.Lost)
                {
                    return new SimInput[0];
                }

                return play(state);
            };
        }
    }
}
