using System.Collections.Generic;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Lap end, Slots and the slot-overflow loss (MECHANICS 6, 7, D8, D11).</summary>
    public sealed class ParkAndLossTests
    {
        // A Shooter entering at tick 0 reaches the gate on tick LapTicks - 1.
        private const int LapEndTick = 329;
        private const int ParkDelayTicks = 72;

        // MECHANICS 7: a Shooter at 0 Ammo pops at the Gate and needs no Slot.
        [Test]
        public void LapEnd_ZeroAmmo_VanishesAndReturnsTray()
        {
            var sim = new Sim(TwoColorLevel(trays: 2), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(1, sim.State.FreeTrays);

            var events = StepIdle(sim, LapEndTick);

            CollectionAssert.Contains(events, new ShooterVanished(LapEndTick, 0));
            Assert.AreEqual(ShooterLocation.Gone, sim.State.Shooters[0].Location);
            Assert.AreEqual(2, sim.State.FreeTrays);
            Assert.AreEqual(5, sim.State.FreeSlots);
        }

        // MECHANICS 6 and 7: a parked Shooter holds no Tray and takes the leftmost free Slot.
        [Test]
        public void LapEnd_AmmoLeft_ParksInLowestSlotAndReturnsTray()
        {
            var sim = new Sim(ColumnLevel(trays: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepIdle(sim, LapEndTick);

            CollectionAssert.Contains(events, new ShooterParked(LapEndTick, 0, 0, 8));
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            Assert.AreSame(sim.State.Shooters[0], sim.State.ParkedAt(0));
            Assert.IsNull(sim.State.ParkedAt(1));
            Assert.AreEqual(1, sim.State.FreeTrays);
            Assert.AreEqual(4, sim.State.FreeSlots);
        }

        [Test]
        public void LapEnd_SecondShooter_ParksInNextSlot()
        {
            var sim = new Sim(PairLevel(trays: 2), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));

            var events = StepIdle(sim, LapEndTick);

            CollectionAssert.Contains(events, new ShooterParked(LapEndTick, 0, 0, 6));
            CollectionAssert.Contains(events, new ShooterParked(LapEndTick, 1, 1, 6));
        }

        // MECHANICS 7: Slots full is a warning, not a loss.
        [Test]
        public void SlotsFullWarning_TogglesOnFullAndOffAfterRelaunch()
        {
            var sim = new Sim(ColumnLevel(trays: 1, slots: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var parked = StepIdle(sim, LapEndTick);

            CollectionAssert.Contains(parked, new SlotsFullWarning(LapEndTick, true));
            Assert.IsTrue(sim.State.SlotsFullWarningActive);
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);

            StepIdle(sim, ParkDelayTicks - 1);
            var relaunched = StepWith(sim, SimInput.LaunchFromSlot(0));

            CollectionAssert.Contains(relaunched, new SlotsFullWarning(LapEndTick + ParkDelayTicks, false));
            Assert.IsFalse(sim.State.SlotsFullWarningActive);
        }

        // D11: a linked group parks as a group, one Slot per member, after its
        // last member arrives; the leader waits at the gate without firing.
        [Test]
        public void LapEnd_LinkedPair_ParksTogetherWhenLastMemberArrives()
        {
            var sim = new Sim(PairLevel(trays: 2, linked: true), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var beforeFollower = StepIdle(sim, LapEndTick);
            Assert.AreEqual(0, OfType<ShooterParked>(beforeFollower).Count);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            Assert.AreEqual(sim.State.Lap.LapUnits - 1, sim.State.Shooters[0].Position);

            var events = StepIdle(sim, Config.TraySpacingTicks);

            var parkTick = LapEndTick + Config.TraySpacingTicks;
            CollectionAssert.Contains(events, new ShooterParked(parkTick, 0, 0, 6));
            CollectionAssert.Contains(events, new ShooterParked(parkTick, 1, 1, 6));
            Assert.AreEqual(3, sim.State.FreeSlots);
            Assert.AreEqual(2, sim.State.FreeTrays);
        }

        // D8: the only loss in the reference: lap end with Ammo and no free Slot.
        [Test]
        public void LapEnd_NoFreeSlot_LostSlotOverflow()
        {
            var sim = new Sim(PairLevel(trays: 2, slots: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));

            var events = StepIdle(sim, LapEndTick);

            CollectionAssert.Contains(events, new ShooterParked(LapEndTick, 0, 0, 6));
            Assert.AreEqual(new Lost(LapEndTick, LossReason.SlotOverflow), events[events.Count - 1]);
            Assert.AreEqual(SimPhase.Lost, sim.State.Phase);
            Assert.AreEqual(LossReason.SlotOverflow, sim.State.LossReason);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[1].Location);
        }

        // MECHANICS 7 / D11: a group needs one free Slot per member.
        [Test]
        public void LapEnd_LinkedPairOneFreeSlot_LostSlotOverflow()
        {
            var sim = new Sim(PairLevel(trays: 2, slots: 1, linked: true), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepIdle(sim, LapEndTick + Config.TraySpacingTicks);

            CollectionAssert.Contains(events, new Lost(LapEndTick + Config.TraySpacingTicks, LossReason.SlotOverflow));
            Assert.AreEqual(0, OfType<ShooterParked>(events).Count);
        }

        // D11 and the Level 19 loss: a 0-Ammo member stays parked with a partner that has Ammo.
        [Test]
        public void LapEnd_LinkedMemberAtZero_ParksWithItsGroup()
        {
            // 10x12: two rows of A on top, then a C column boxed in by B. The A10
            // leader spends all 10 on the A rows in its first lap; its C10
            // partner reaches only (4, 11) from the bottom and keeps 9.
            var rows = new string[12];
            rows[0] = "AAAAAAAAAA";
            rows[1] = "AAAAAAAAAA";
            for (var y = 2; y < rows.Length; y++)
            {
                rows[y] = "BBBBCBBBBB";
            }

            var level = Level(
                rows,
                new[] { "A10 A10", "C10", "B30 B30 B30" },
                trays: 2,
                slots: 5,
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepIdle(sim, LapEndTick + Config.TraySpacingTicks);

            var parked = OfType<ShooterParked>(events);
            Assert.AreEqual(2, parked.Count);
            Assert.AreEqual(0, sim.State.Shooters[0].Ammo, "A10 spent on the board's A rows");
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            Assert.AreEqual(9, sim.State.Shooters[1].Ammo);
        }

        // MECHANICS 7: when a Slot empties, Shooters to its right shift left.
        [Test]
        public void LaunchFromSlot_LowerSlotRelaunched_HigherSlotShifts()
        {
            var sim = new Sim(PairLevel(trays: 2), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));
            StepIdle(sim, LapEndTick + ParkDelayTicks);

            var tick = sim.State.Tick;
            var events = StepWith(sim, SimInput.LaunchFromSlot(0));

            CollectionAssert.Contains(events, new ShooterLaunched(tick, 0, 0, sim.State.Shooters[0].Color, 6, 0));
            CollectionAssert.Contains(events, new SlotsShifted(tick, 1, 0, 1));
            Assert.AreSame(sim.State.Shooters[1], sim.State.ParkedAt(0));
            Assert.AreEqual(0, sim.State.Shooters[1].SlotIndex);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            Assert.AreEqual(0, sim.State.Shooters[0].GroupId, "relaunch keeps the group");
        }

        // MECHANICS 6: park to relaunchable is ParkDelaySeconds.
        [Test]
        public void LaunchFromSlot_BeforeParkDelay_RejectedThenAccepted()
        {
            var sim = new Sim(ColumnLevel(trays: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick);

            // Parked at tick 329; the next Step processes tick 400, one tick early.
            StepIdle(sim, ParkDelayTicks - 2);
            Assert.IsFalse(sim.State.CanRelaunch(0));

            var early = StepWith(sim, SimInput.LaunchFromSlot(0));
            Assert.AreEqual(InputRejectReason.SlotNotReady, OfType<InputRejected>(early)[0].Reason);
            Assert.IsTrue(sim.State.CanRelaunch(0));

            var onTime = StepWith(sim, SimInput.LaunchFromSlot(0));
            Assert.AreEqual(0, OfType<InputRejected>(onTime).Count);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
        }

        [Test]
        public void LaunchFromSlot_EmptySlot_RejectedSlotEmpty()
        {
            var sim = new Sim(TinyLevel(), Config);

            var events = StepWith(sim, SimInput.LaunchFromSlot(0), SimInput.LaunchFromSlot(9));

            var rejected = OfType<InputRejected>(events);
            Assert.AreEqual(2, rejected.Count);
            Assert.AreEqual(InputRejectReason.SlotEmpty, rejected[0].Reason);
            Assert.AreEqual(InputRejectReason.SlotEmpty, rejected[1].Reason);
        }

        [Test]
        public void LaunchFromSlot_NoFreeTray_RejectedNotEnoughTrays()
        {
            var sim = new Sim(ColumnLevel(trays: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick + ParkDelayTicks);
            StepWith(sim, SimInput.LaunchFromQueue(1));

            var events = StepWith(sim, SimInput.LaunchFromSlot(0));

            Assert.AreEqual(InputRejectReason.NotEnoughTrays, OfType<InputRejected>(events)[0].Reason);
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
        }

        // Spec: after Won or Lost, Step rejects input, moves nothing, still advances the tick.
        [Test]
        public void Step_AfterLost_RejectsInputMovesNothingAdvancesTick()
        {
            var sim = new Sim(PairLevel(trays: 2, slots: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));
            StepIdle(sim, LapEndTick);
            Assert.AreEqual(SimPhase.Lost, sim.State.Phase);
            var tick = sim.State.Tick;
            var position = sim.State.Shooters[1].Position;

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            CollectionAssert.AreEqual(
                new List<SimEvent> { new InputRejected(tick, SimInput.LaunchFromQueue(0), InputRejectReason.PhaseNotAccepting) },
                events);
            Assert.AreEqual(tick + 1, sim.State.Tick);
            Assert.AreEqual(position, sim.State.Shooters[1].Position);
        }
    }
}
