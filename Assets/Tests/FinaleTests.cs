using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Finale (MECHANICS section 8, D9) and the win (I3).</summary>
    public sealed class FinaleTests
    {
        private const int LapEndTick = 329;

        // OQ9 / D9: the reference rule, Finale starts when everything left fits on
        // the Trays. Kept selectable; pinned here because D19 changed the default.
        [Test]
        public void Finale_RemainingAtMostTrays_FiresAtThresholdNotBefore()
        {
            // 4 Shooters, 3 Trays: launching one leaves 3 queued + 1 riding = 4;
            // when it vanishes on its last hit, 3 remain and Finale starts.
            var sim = new Sim(TwoColorLevel(trays: 3), ConfigWith(finaleTrigger: FinaleTriggerRule.RemainingAtMostTrays));
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var beforeVanish = StepUntil(sim, s => s.Shooters[0].Ammo == 1, LapEndTick);
            Assert.AreEqual(0, OfType<FinaleEntered>(beforeVanish).Count);
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);

            var events = StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Gone, LapEndTick);
            var hits = OfType<CubeDestroyed>(events);
            var vanishTick = hits[hits.Count - 1].Tick;

            Assert.AreEqual(0, hits[hits.Count - 1].AmmoLeft);
            CollectionAssert.Contains(events, new ShooterVanished(vanishTick, 0));
            CollectionAssert.Contains(events, new FinaleEntered(vanishTick));
            Assert.AreEqual(1, OfType<FinaleEntered>(events).Count);
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
        }

        // D19: the default counts Slots, not Trays. With 6 Trays and 5 Slots the
        // Finale starts at 5 remaining Shooters, not 6.
        [Test]
        public void Finale_RemainingAtMostSlotsSixTraysFiveSlots_StartsAtFiveRemaining()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 A10 A10", "B10 B10 B10" },
                trays: 6,
                slots: 5);
            var sim = new Sim(level, Config);
            Assert.AreEqual(FinaleTriggerRule.RemainingAtMostSlots, Config.FinaleTrigger);

            var launch = StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(0, OfType<FinaleEntered>(launch).Count, "6 remaining, more than 5 Slots");
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);

            var events = StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Gone, 400);

            var vanished = OfType<ShooterVanished>(events);
            var finale = OfType<FinaleEntered>(events);
            Assert.AreEqual(1, finale.Count);
            Assert.AreEqual(vanished[0].Tick, finale[0].Tick, "Finale on the tick the count drops to 5");
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
        }

        // Contrast for D19: the reference rule would start the same level at once.
        [Test]
        public void Finale_RemainingAtMostTraysSixTraysFiveSlots_StartsAtSixRemaining()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 A10 A10", "B10 B10 B10" },
                trays: 6,
                slots: 5);
            var sim = new Sim(level, ConfigWith(finaleTrigger: FinaleTriggerRule.RemainingAtMostTrays));

            var events = StepWith(sim);

            CollectionAssert.Contains(events, new FinaleEntered(0));
        }

        [Test]
        public void Finale_QueueEmptyRule_FiresWhenQueueEmpties()
        {
            var sim = new Sim(TinyLevel(), ConfigWith(finaleTrigger: FinaleTriggerRule.QueueEmpty));

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            CollectionAssert.Contains(events, new FinaleEntered(0));
        }

        [Test]
        public void Finale_QueueEmptyRule_IgnoresRemainingCount()
        {
            var sim = new Sim(TwoColorLevel(trays: 3), ConfigWith(finaleTrigger: FinaleTriggerRule.QueueEmpty));
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepIdle(sim, LapEndTick);

            Assert.AreEqual(0, OfType<FinaleEntered>(events).Count);
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);
        }

        // MECHANICS 8: Conveyor speed doubles (MEASURED).
        [Test]
        public void Finale_DefaultMultiplier_SpeedDoubles()
        {
            var sim = new Sim(ColumnLevel(), Config);

            StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
            Assert.AreEqual(2 * LapGeometry.UnitsPerTick, sim.State.Speed);
        }

        [Test]
        public void Finale_MultiplierOnePointFive_FifteenUnitsPerTick()
        {
            var sim = new Sim(ColumnLevel(), ConfigWith(finaleSpeedMultiplier: 1.5));

            StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(15, sim.State.Speed);
        }

        // MECHANICS 8: Shooters already parked do not auto-launch.
        [Test]
        public void Finale_ParkedShooter_DoesNotAutoLaunch()
        {
            var sim = new Sim(ColumnLevel(), ConfigWith(finaleTrigger: FinaleTriggerRule.QueueEmpty));
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick);
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);

            var events = StepWith(sim, SimInput.LaunchFromQueue(1));
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
            events.AddRange(StepIdle(sim, 1000));

            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            Assert.AreEqual(0, OfType<ShooterLaunched>(events).FindAll(e => e.ShooterId == 0).Count);
        }

        // MECHANICS 8: the exit is closed; a Shooter at lap end keeps lapping and
        // takes the shots its overflow covers on the wrap tick.
        [Test]
        public void Finale_LapEnd_WrapsAndFiresOverflowSegmentsSameTick()
        {
            // Speed 170 units: after tick 0 at 10, the Shooter passes 3300 on tick
            // 20 at 3410 and wraps to 110, inside bottom column 1 (100..200).
            var level = ColumnLevel();
            var sim = new Sim(level, ConfigWith(finaleSpeedMultiplier: 17));
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));
            events.AddRange(StepIdle(sim, 19));
            Assert.AreEqual(3240, sim.State.Shooters[0].Position);

            var wrapTick = StepWith(sim);

            Assert.AreEqual(110, sim.State.Shooters[0].Position);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            CollectionAssert.Contains(wrapTick, new CubeDestroyed(20, 0, new Coord(1, 8), ColorOf(level, 'A'), 7));
            Assert.AreEqual(0, OfType<ShooterParked>(events).Count + OfType<ShooterParked>(wrapTick).Count);
        }

        // Q2 answer: in Finale linked members wrap on their own and keep their spacing.
        [Test]
        public void Finale_LinkedPair_KeepsSpacingAcrossWrap()
        {
            var sim = new Sim(PairLevel(trays: 5, linked: true), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
            StepIdle(sim, GapTicks);
            var lapUnits = sim.State.Lap.LapUnits;
            var leader = sim.State.Shooters[0];
            var follower = sim.State.Shooters[1];
            var gap = leader.Position - follower.Position;
            Assert.AreEqual(Config.TrayGapUnits, gap, "one Tray gap, not a doubled time offset");
            var sawWrap = false;

            for (var i = 0; i < 400 && sim.State.Phase == SimPhase.Finale; i++)
            {
                var before = leader.Position;
                StepWith(sim);
                if (leader.Location != ShooterLocation.OnConveyor || follower.Location != ShooterLocation.OnConveyor)
                {
                    break;
                }

                sawWrap |= leader.Position < before;
                Assert.AreEqual(gap, (leader.Position - follower.Position + lapUnits) % lapUnits, $"tick {sim.State.Tick - 1}");
            }

            Assert.IsTrue(sawWrap, "the leader wrapped at least once");
        }

        // A fully spent group vanishes on the hit that spends its last Ammo,
        // wherever its members are (owner verified; replaces the Q2 gate rule).
        [Test]
        public void Finale_SpentGroup_VanishesOnLastHit()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10", "B10 A10" },
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);

            var events = StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Gone, 400);

            var vanished = OfType<ShooterVanished>(events);
            var hits = OfType<CubeDestroyed>(events);
            Assert.AreEqual(2, vanished.Count);
            Assert.AreEqual(vanished[0].Tick, vanished[1].Tick);
            Assert.AreEqual(hits[hits.Count - 1].Tick, vanished[0].Tick, "on the last hit");
            Assert.AreEqual(ShooterLocation.Gone, sim.State.Shooters[1].Location);
            Assert.AreEqual(5, sim.State.FreeTrays);
            Assert.AreEqual(20, sim.State.BoardView.TotalCubeCount);
        }

        [Test]
        public void Finale_SingleShooterAtZeroAmmo_Vanishes()
        {
            var sim = new Sim(TwoColorLevel(), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);

            var events = StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Gone, 400);

            var hits = OfType<CubeDestroyed>(events);
            Assert.AreEqual(1, OfType<ShooterVanished>(events).Count);
            Assert.AreEqual(hits[hits.Count - 1].Tick, OfType<ShooterVanished>(events)[0].Tick, "on the emptying hit");
            Assert.AreEqual(0, OfType<ShooterParked>(events).Count);
        }

        // A mid-lap vanish lowers the remaining count at once, so it can trigger the
        // Finale on the same tick (the Finale check runs after move and fire).
        [Test]
        public void Finale_MidLapVanish_TriggersFinaleSameTick()
        {
            // 6 Trays, 5 Slots, 6 Shooters: Normal until the first A10 empties.
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 A10 A10", "B10 B10 B10" },
                trays: 6,
                slots: 5);
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);

            var events = StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Gone, LapEndTick);

            var tick = events[events.Count - 1].Tick;
            Assert.Less(tick, LapEndTick, "mid-lap");
            CollectionAssert.Contains(events, new ShooterVanished(tick, 0));
            CollectionAssert.Contains(events, new FinaleEntered(tick));
            Assert.AreEqual(1, OfType<FinaleEntered>(events).Count);
        }

        // Rigid group (rule C): Finale starts while the leader is past lap end and
        // the follower has not arrived. The leader continues lapping from
        // (position - LapUnits); the gap stays exact with no jump.
        [Test]
        public void Finale_EnteredWhileLeaderPastLapEnd_GapExactAcrossSwitch()
        {
            // The leader arrives at tick 329 (position 3300) and the follower is
            // due at 339. Launching the last two queued Shooters at tick 330
            // empties the Queue, so the QueueEmpty rule starts Finale then.
            var sim = new Sim(PairLevel(trays: 4, linked: true), ConfigWith(finaleTrigger: FinaleTriggerRule.QueueEmpty));
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick);
            var lapUnits = sim.State.Lap.LapUnits;
            var leader = sim.State.Shooters[0];
            var follower = sim.State.Shooters[1];
            Assert.AreEqual(lapUnits, leader.Position, "leader past lap end, still moving");

            StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
            Assert.AreEqual(lapUnits + LapGeometry.UnitsPerTick, leader.Position);
            Assert.AreEqual(Config.TrayGapUnits, leader.Position - follower.Position);

            var switchTick = StepWith(sim);
            Assert.AreEqual(LapGeometry.UnitsPerTick + sim.State.Speed, leader.Position, "continued from position - LapUnits, no jump");
            Assert.AreEqual(0, OfType<ShooterParked>(switchTick).Count);

            for (var i = 0; i < 200; i++)
            {
                Assert.AreEqual(Config.TrayGapUnits, (leader.Position - follower.Position + lapUnits) % lapUnits, $"tick {sim.State.Tick - 1}");
                StepWith(sim);
                if (leader.Location != ShooterLocation.OnConveyor || follower.Location != ShooterLocation.OnConveyor)
                {
                    break;
                }
            }

            Assert.AreEqual(sim.State.SlotCount, sim.State.FreeSlots, "nothing parks in Finale");
        }

        // Rigid group: a pair launched in Finale rides with the same lap-unit gap
        // as a pair launched at normal speed.
        [Test]
        public void Finale_LinkedPairLaunchedInFinale_SameGapAsNormalLaunch()
        {
            var normal = new Sim(PairLevel(trays: 2, linked: true), Config);
            StepWith(normal, SimInput.LaunchFromQueue(0));
            StepUntil(normal, s => s.Shooters[1].Location == ShooterLocation.OnConveyor, 100);
            Assert.AreEqual(SimPhase.Normal, normal.State.Phase);
            var normalGap = normal.State.Shooters[0].Position - normal.State.Shooters[1].Position;

            var finale = new Sim(PairLevel(trays: 5, linked: true), Config);
            StepWith(finale, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(SimPhase.Finale, finale.State.Phase);
            StepUntil(finale, s => s.Shooters[1].Location == ShooterLocation.OnConveyor, 100);
            var finaleGap = finale.State.Shooters[0].Position - finale.State.Shooters[1].Position;
            StepIdle(finale, 50);
            var laterGap = finale.State.Shooters[0].Position - finale.State.Shooters[1].Position;

            Assert.AreEqual(Config.TrayGapUnits, normalGap);
            Assert.AreEqual(normalGap, finaleGap);
            Assert.AreEqual(normalGap, laterGap);
        }

        // Rigid group: Finale starts while the follower is still Pending. It enters
        // one gap behind the leader at the new speed, and the gap holds.
        [TestCase(2.0)]
        [TestCase(1.5)]
        public void Finale_StartsWhileFollowerPending_GapExactAfterSpeedChange(double multiplier)
        {
            // Pair at tick 0; the last two queued Shooters at tick 2 empty the Queue,
            // so Finale starts at tick 2 with the leader at 30 and the follower Pending.
            var sim = new Sim(
                PairLevel(trays: 4, linked: true),
                ConfigWith(finaleTrigger: FinaleTriggerRule.QueueEmpty, finaleSpeedMultiplier: multiplier));
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepWith(sim);
            StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));
            var leader = sim.State.Shooters[0];
            var follower = sim.State.Shooters[1];
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
            Assert.AreEqual(ShooterLocation.Pending, follower.Location);

            StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.OnConveyor, 100);
            var lapUnits = sim.State.Lap.LapUnits;
            for (var i = 0; i < 300 && leader.Location == ShooterLocation.OnConveyor && follower.Location == ShooterLocation.OnConveyor; i++)
            {
                Assert.AreEqual(Config.TrayGapUnits, (leader.Position - follower.Position + lapUnits) % lapUnits, $"tick {sim.State.Tick - 1}");
                StepWith(sim);
            }
        }

        // At x1.5 (15 units per tick) the leader overshoots the gap, so the follower
        // enters at a non-zero position, exactly one gap behind.
        [Test]
        public void Finale_FollowerEntryAfterOvershoot_EntersExactlyOneGapBehind()
        {
            // Pinned to a gap of 100 so the leader overshoots it (to 105) as the arithmetic below expects.
            const int gap = 100;
            var sim = new Sim(
                PairLevel(trays: 4, linked: true),
                ConfigWith(finaleTrigger: FinaleTriggerRule.QueueEmpty, finaleSpeedMultiplier: 1.5, trayGapUnits: gap));
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepWith(sim);
            StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));
            Assert.AreEqual(30, sim.State.Shooters[0].Position);

            var events = StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.OnConveyor, 100);

            // Leader at 30, 45, 60, 75, 90, 105: the follower enters at 5 and moves 15.
            Assert.AreEqual(1, OfType<ShooterEntered>(events).Count);
            Assert.AreEqual(5 + sim.State.Speed, sim.State.Shooters[1].Position);
            Assert.AreEqual(gap, sim.State.Shooters[0].Position - sim.State.Shooters[1].Position);
        }

        // I3: the winning hit and Won land in the same tick.
        [Test]
        public void Win_LastCube_WonSameTick()
        {
            var sim = new Sim(TinyLevel(), Config);

            var result = Run(sim, At((0, SimInput.LaunchFromQueue(0))), 400);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var hits = OfType<CubeDestroyed>(result.Events);
            var won = OfType<Won>(result.Events);
            Assert.AreEqual(10, hits.Count);
            Assert.AreEqual(1, won.Count);
            Assert.AreEqual(hits[hits.Count - 1].Tick, won[0].Tick);
            Assert.AreEqual(0, sim.State.BoardView.TotalCubeCount);
        }
    }
}
