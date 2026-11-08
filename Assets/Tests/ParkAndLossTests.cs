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

        // A non-zero park delay set explicitly (the default is 0) and its length in ticks at 60 ticks per second.
        // Tests that only wait ParkDelayTicks before a relaunch pass with any delay up to it.
        private const double ExplicitParkDelaySeconds = 1.2;
        private const int ParkDelayTicks = 72;

        // Owner verified: a Shooter vanishes the moment its Ammo reaches 0, on the
        // Conveyor, and its Tray returns that tick; it never reaches the Gate or a Slot.
        [Test]
        public void Fire_LastAmmo_VanishesMidLapAndReturnsTray()
        {
            var sim = new Sim(TwoColorLevel(trays: 2), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(1, sim.State.FreeTrays);
            StepUntil(sim, s => s.Shooters[0].Ammo == 1, LapEndTick);
            Assert.AreEqual(1, sim.State.FreeTrays, "still riding with 1 Ammo");

            var events = StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Gone, LapEndTick);

            var lastTick = events[events.Count - 1].Tick;
            Assert.Less(lastTick, LapEndTick, "mid-lap");
            CollectionAssert.Contains(events, new ShooterVanished(lastTick, 0));
            var hits = OfType<CubeDestroyed>(events);
            Assert.AreEqual(lastTick, hits[hits.Count - 1].Tick, "vanishes on the emptying hit");
            Assert.AreEqual(0, hits[hits.Count - 1].AmmoLeft);
            Assert.AreEqual(2, sim.State.FreeTrays);
            Assert.AreEqual(sim.State.SlotCount, sim.State.FreeSlots, "no Slot was taken");
            Assert.AreEqual(0, OfType<ShooterParked>(StepIdle(sim, LapEndTick)).Count);
        }

        // A linked group vanishes at once when its last member with Ammo reaches 0,
        // wherever its members are, and all its Trays return that tick.
        [Test]
        public void Fire_LinkedPairBothReachZeroMidLap_VanishesTogether()
        {
            // TwoColorLevel: two A10s linked across the front row clear the 20 A
            // Cubes between them well before lap end.
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10", "A10 B10" },
                trays: 2,
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Gone, LapEndTick + GapTicks);

            var lastTick = events[events.Count - 1].Tick;
            var vanished = OfType<ShooterVanished>(events);
            Assert.AreEqual(2, vanished.Count);
            Assert.AreEqual(lastTick, vanished[0].Tick);
            Assert.AreEqual(lastTick, vanished[1].Tick);
            Assert.Less(lastTick, LapEndTick, "mid-lap");
            Assert.AreEqual(0, sim.State.Shooters[0].Ammo);
            Assert.AreEqual(0, sim.State.Shooters[1].Ammo);
            Assert.AreEqual(2, sim.State.FreeTrays);
            Assert.AreEqual(0, OfType<ShooterParked>(events).Count);
        }

        // Verified: a 0-Ammo member keeps riding with a partner that still has Ammo
        // and parks with it.
        [Test]
        public void Fire_LinkedPairOneMemberAtZero_KeepsRidingAndParksTogether()
        {
            // The fixture of LapEnd_LinkedMemberAtZero_ParksWithItsGroup: the A10
            // leader spends all 10 on the A rows mid-lap; its C10 partner keeps 9.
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
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            var leader = sim.State.Shooters[0];

            StepUntil(sim, s => s.Shooters[0].Ammo == 0, LapEndTick);
            Assert.Less(sim.State.Tick, LapEndTick, "leader emptied mid-lap");
            Assert.AreEqual(ShooterLocation.OnConveyor, leader.Location, "rides on at 0 Ammo");
            Assert.AreEqual(0, sim.State.FreeTrays);

            var events = StepIdle(sim, LapEndTick + GapTicks - sim.State.Tick + 1);

            var parked = OfType<ShooterParked>(events);
            Assert.AreEqual(2, parked.Count);
            Assert.AreEqual(parked[0].Tick, parked[1].Tick);
            Assert.AreEqual(0, parked[0].Ammo);
            Assert.AreEqual(0, OfType<ShooterVanished>(events).Count);
        }

        // Tick order: firing comes before lap-end resolution, so a group that spends
        // its last Ammo on the tick it reaches lap end vanishes and does not park.
        [Test]
        public void Fire_LastHitOnArrivalTick_VanishesNotParks()
        {
            // 10x10, column 0 is A (10), the rest B (90). A 0.1 s lap with no corner
            // or gate length is 6 ticks of 10 units over 40 cells, so the arrival
            // tick crosses the left edge's lower rows. The A10 takes (0, 9) from the
            // bottom, (0, 0) from the top and left rows 1..8, the last of them on
            // the arrival tick. One Slot keeps the level out of Finale.
            var rows = new string[10];
            for (var y = 0; y < rows.Length; y++)
            {
                rows[y] = "ABBBBBBBBB";
            }

            var level = Level(rows, new[] { "A10", "B50 B40" }, trays: 1);
            var sim = new Sim(level, ConfigWith(lapDurationSeconds: 0.1, cornerWeightCells: 0, gateWeightCells: 0));
            var arrivalTick = sim.State.Lap.LapTicks - 1;

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));
            events.AddRange(StepIdle(sim, arrivalTick));

            var hits = OfType<CubeDestroyed>(events);
            Assert.AreEqual(10, hits.Count);
            Assert.AreEqual(arrivalTick, hits[hits.Count - 1].Tick, "last hit on the arrival tick");
            CollectionAssert.Contains(events, new ShooterVanished(arrivalTick, 0));
            Assert.AreEqual(0, OfType<ShooterParked>(events).Count);
            Assert.AreEqual(sim.State.SlotCount, sim.State.FreeSlots);
            Assert.AreEqual(1, sim.State.FreeTrays);
        }

        // MECHANICS 6 and 7: a parked Shooter holds no Tray and takes the leftmost free Slot.
        [Test]
        public void LapEnd_AmmoLeft_ParksInLowestSlotAndReturnsTray()
        {
            var sim = new Sim(ColumnLevel(trays: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepIdle(sim, LapEndTick);

            // One Tray means one Slot (SlotsExceedTrays, D19); LapEnd_SecondShooter
            // covers the next Slot to the right.
            CollectionAssert.Contains(events, new ShooterParked(LapEndTick, 0, 0, 8));
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            Assert.AreSame(sim.State.Shooters[0], sim.State.ParkedAt(0));
            Assert.AreEqual(1, sim.State.FreeTrays);
            Assert.AreEqual(0, sim.State.FreeSlots);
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
        // last member arrives; the arrived leader rides on past lap end without
        // firing, keeping its gap (rigid group).
        [Test]
        public void LapEnd_LinkedPair_ParksTogetherWhenLastMemberArrives()
        {
            var sim = new Sim(PairLevel(trays: 2, linked: true), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var beforeFollower = StepIdle(sim, LapEndTick);
            Assert.AreEqual(0, OfType<ShooterParked>(beforeFollower).Count);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            Assert.AreEqual(sim.State.Lap.LapUnits, sim.State.Shooters[0].Position, "past lap end, not stopped");
            Assert.AreEqual(Config.TrayGapUnits, sim.State.Shooters[0].Position - sim.State.Shooters[1].Position);

            var events = StepIdle(sim, GapTicks);

            var parkTick = LapEndTick + GapTicks;
            CollectionAssert.Contains(events, new ShooterParked(parkTick, 0, 0, 6));
            CollectionAssert.Contains(events, new ShooterParked(parkTick, 1, 1, 6));
            Assert.AreEqual(0, sim.State.FreeSlots, "one Slot per member, both Slots taken");
            Assert.AreEqual(2, sim.State.FreeTrays);
        }

        // Rigid group in Normal: the gap is exact on every tick from the follower's
        // entry until the group parks, including while the leader is past lap end.
        [Test]
        public void LapEnd_LinkedPairNormal_GapExactUntilGroupParks()
        {
            var sim = new Sim(PairLevel(trays: 2, linked: true), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.OnConveyor, 100);
            var leader = sim.State.Shooters[0];
            var follower = sim.State.Shooters[1];
            var sawLeaderPastLapEnd = false;

            while (follower.Location == ShooterLocation.OnConveyor)
            {
                Assert.AreEqual(Config.TrayGapUnits, leader.Position - follower.Position, $"tick {sim.State.Tick - 1}");
                sawLeaderPastLapEnd |= leader.Position >= sim.State.Lap.LapUnits;
                StepWith(sim);
                Assert.Less(sim.State.Tick, 1000);
            }

            Assert.IsTrue(sawLeaderPastLapEnd);
            Assert.AreEqual(ShooterLocation.Parked, leader.Location);
            Assert.AreEqual(ShooterLocation.Parked, follower.Location);
            Assert.AreEqual(leader.ParkedAtTick, follower.ParkedAtTick);
        }

        // Rigid group: a linked triple keeps both gaps exact and parks on the tick
        // its last member arrives, in consecutive Slots.
        [Test]
        public void LapEnd_LinkedTripleNormal_GapsExactAndParksTogether()
        {
            // 6x10, every row "BAAABB": A (30) and B (30). Each A10 keeps Ammo after one lap.
            var rows = new string[10];
            for (var y = 0; y < rows.Length; y++)
            {
                rows[y] = "BAAABB";
            }

            var level = Level(rows, new[] { "A10 B10", "A10 B10", "A10 B10" }, trays: 3, links: new[] { (0, 0), (1, 0), (2, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            var shooters = sim.State.Shooters;
            StepUntil(sim, s => s.Shooters[2].Location == ShooterLocation.OnConveyor, 100);

            var events = new List<SimEvent>();
            while (shooters[2].Location == ShooterLocation.OnConveyor)
            {
                Assert.AreEqual(Config.TrayGapUnits, shooters[0].Position - shooters[1].Position, $"tick {sim.State.Tick - 1}");
                Assert.AreEqual(Config.TrayGapUnits, shooters[1].Position - shooters[2].Position, $"tick {sim.State.Tick - 1}");
                events.AddRange(StepWith(sim));
                Assert.Less(sim.State.Tick, 1000);
            }

            var parkTick = LapEndTick + 2 * GapTicks;
            var parked = OfType<ShooterParked>(events);
            Assert.AreEqual(3, parked.Count);
            for (var k = 0; k < 3; k++)
            {
                Assert.AreEqual(parkTick, parked[k].Tick);
                Assert.AreEqual(k, parked[k].ShooterId);
                Assert.AreEqual(k, parked[k].SlotIndex);
            }
        }

        // A linked group must fit on one lap at the configured gap.
        [Test]
        public void Constructor_LinkedGroupLongerThanLap_Throws()
        {
            var level = PairLevel(trays: 2, linked: true);
            var lapUnits = new LapGeometry(level.Board.Width, level.Board.Height, Config).LapUnits;

            var exception = Assert.Throws<System.ArgumentException>(() => new Sim(level, ConfigWith(trayGapUnits: lapUnits)));

            StringAssert.Contains("link 0", exception.Message);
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

        // MECHANICS 7 / D11: a group needs one free Slot per member. B is hidden in a
        // ring of A, so every B10 comes back with its Ammo: the single takes one of the
        // two Slots, and the linked pair behind it finds only one (a group larger than
        // the Slot count is LinkGroupLargerThanSlots, D63).
        [Test]
        public void LapEnd_LinkedPairOneFreeSlot_LostSlotOverflow()
        {
            var level = Level(
                new[] { "AAAAAAAAAAAA", "ABBBBBBBBBBA", "ABBBBBBBBBBA", "ABBBBBBBBBBA", "AAAAAAAAAAAA" },
                new[] { "B10 A10", "B10 A10", "B10 A10" },
                trays: 3,
                slots: 2,
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(2));
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepUntil(sim, s => s.Phase == SimPhase.Lost, 2000);

            Assert.AreEqual(LossReason.SlotOverflow, sim.State.LossReason);
            Assert.AreEqual(1, OfType<ShooterParked>(events).Count, "only the single parked");
            Assert.AreEqual(0, OfType<ShooterParked>(events)[0].ShooterId);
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
                slots: 2,
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepIdle(sim, LapEndTick + GapTicks);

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

        // Owner verified: a Shooter that lands in a Slot can be relaunched at once. With the default (no park
        // delay) a tap on the tick after parking launches it.
        [Test]
        public void LaunchFromSlot_DefaultNoDelay_TapOnTheTickAfterParkingLaunches()
        {
            var sim = new Sim(ColumnLevel(trays: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            var parked = OfType<ShooterParked>(StepIdle(sim, LapEndTick));
            Assert.AreEqual(1, parked.Count, "precondition: parked");
            Assert.IsTrue(sim.State.CanRelaunch(0));

            var tick = sim.State.Tick;
            var events = StepWith(sim, SimInput.LaunchFromSlot(0));

            Assert.AreEqual(parked[0].Tick + 1, tick);
            Assert.AreEqual(0, OfType<InputRejected>(events).Count);
            Assert.AreEqual(1, OfType<ShooterLaunched>(events).Count);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
        }

        // The park delay stays a setting: with ParkDelaySeconds set explicitly, a Shooter cannot be relaunched
        // before it has passed.
        [Test]
        public void LaunchFromSlot_ExplicitParkDelay_RejectedThenAccepted()
        {
            var sim = new Sim(ColumnLevel(trays: 1), ConfigWith(parkDelaySeconds: ExplicitParkDelaySeconds));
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
