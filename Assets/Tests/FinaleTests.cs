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

        // OQ9 / D9: Finale starts when everything left fits on the Trays.
        [Test]
        public void Finale_RemainingAtMostTrays_FiresAtThresholdNotBefore()
        {
            // 4 Shooters, 3 Trays: launching one leaves 3 queued + 1 riding = 4;
            // when it vanishes, 3 remain and Finale starts.
            var sim = new Sim(TwoColorLevel(trays: 3), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var beforeVanish = StepIdle(sim, LapEndTick - 1);
            Assert.AreEqual(0, OfType<FinaleEntered>(beforeVanish).Count);
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);

            var atVanish = StepWith(sim);

            CollectionAssert.Contains(atVanish, new ShooterVanished(LapEndTick, 0));
            CollectionAssert.Contains(atVanish, new FinaleEntered(LapEndTick));
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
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
            StepIdle(sim, Config.TraySpacingTicks);
            var lapUnits = sim.State.Lap.LapUnits;
            var leader = sim.State.Shooters[0];
            var follower = sim.State.Shooters[1];
            var gap = leader.Position - follower.Position;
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

        // Q2 answer: a fully spent group vanishes when any member passes the
        // gate, wherever the other members are.
        [Test]
        public void Finale_SpentGroup_VanishesWhenAMemberPassesGate()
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
            Assert.AreEqual(2, vanished.Count);
            Assert.AreEqual(vanished[0].Tick, vanished[1].Tick);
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

            Assert.AreEqual(1, OfType<ShooterVanished>(events).Count);
            Assert.AreEqual(0, OfType<ShooterParked>(events).Count);
        }

        // Spec: a group waiting at the gate when Finale begins re-enters at 0.
        [Test]
        public void Finale_EnteredWhileGroupWaitsAtGate_LeaderReentersAtZero()
        {
            // The linked leader waits at the gate from tick 329 for its partner
            // (due at 339). Launching the last two queued Shooters at tick 330
            // empties the Queue, so the QueueEmpty rule starts Finale then.
            var sim = new Sim(PairLevel(trays: 4, linked: true), ConfigWith(finaleTrigger: FinaleTriggerRule.QueueEmpty));
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick);
            var leader = sim.State.Shooters[0];
            Assert.AreEqual(sim.State.Lap.LapUnits - 1, leader.Position, "leader waiting at the gate");

            StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
            StepWith(sim);

            Assert.AreEqual(ShooterLocation.OnConveyor, leader.Location);
            Assert.AreEqual(sim.State.Speed, leader.Position, "re-entered at 0 and moved one Finale step");
            Assert.AreEqual(sim.State.SlotCount, sim.State.FreeSlots);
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
