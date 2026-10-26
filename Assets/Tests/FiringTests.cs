using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The shooting rule, MECHANICS section 4 and I2.</summary>
    public sealed class FiringTests
    {
        // ColumnLevel is 3 wide, so the bottom edge is [0, 300) at 100 units per cell.
        private const int BottomEdgeTicks = 30;

        [Test]
        public void Step_LaunchTick_ShooterFiresSegmentZero()
        {
            var level = TinyLevel();
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            CollectionAssert.Contains(events, new CubeDestroyed(0, 0, new Coord(0, 1), ColorOf(level, 'A'), 9));
        }

        // MECHANICS 4: one hit per column passed, even when the column holds
        // several Cubes of the Shooter's Color.
        [Test]
        public void Step_PassingMatchingColumn_DestroysExactlyOneCube()
        {
            var level = ColumnLevel(trays: 1);
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepIdle(sim, BottomEdgeTicks - 1));

            var hits = OfType<CubeDestroyed>(events);
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(new Coord(1, 9), hits[0].Cell);
            Assert.AreEqual(a, sim.State.BoardView[1, 8], "the next Cube in the column is untouched");
            Assert.AreEqual(9, sim.State.Shooters[0].Ammo);
        }

        // I2: a Shooter never fires at a Cube of another Color and never wastes Ammo.
        [Test]
        public void Step_NonMatchingFirstCube_UntouchedAndAmmoUnchanged()
        {
            var level = ColumnLevel(trays: 1);
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            StepIdle(sim, BottomEdgeTicks - 1);

            Assert.AreEqual(b, sim.State.BoardView[0, 9]);
            Assert.AreEqual(b, sim.State.BoardView[2, 9]);
            Assert.AreEqual(20, sim.State.BoardView.CubeCount(b));
        }

        // I2: blocked by another Color, the ray does not reach the matching Cube behind it.
        [Test]
        public void Step_MatchingCubeBehindOtherColor_NotHit()
        {
            var level = RingLevel(trays: 1, slots: 1);
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, ConfigWith(stallCheckLaps: 100));
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepIdle(sim, 329));

            CollectionAssert.IsEmpty(OfType<CubeDestroyed>(events));
            Assert.AreEqual(30, sim.State.BoardView.CubeCount(b));
            Assert.AreEqual(10, sim.State.Shooters[0].Ammo);
        }

        [Test]
        public void Step_SegmentsNarrowerThanSpeed_EverySegmentGetsAnOpportunity()
        {
            // Lap of 30 ticks = 300 units; a 5x2 board gives 14-unit cells, so a
            // Finale step of 20 units enters two bottom columns in one tick.
            var level = TinyLevel();
            var sim = new Sim(level, ConfigWith(lapDurationSeconds: 0.5));
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);
            Assert.AreEqual(20, sim.State.Speed);

            var events = StepWith(sim);

            var hits = OfType<CubeDestroyed>(events);
            Assert.AreEqual(2, hits.Count);
            Assert.AreEqual(new Coord(1, 1), hits[0].Cell);
            Assert.AreEqual(new Coord(2, 1), hits[1].Cell);
        }

        // Corners and the gate have no ray: every hit happens while the Shooter is
        // inside a firing segment (segments here are wider than one step).
        [Test]
        public void Step_WholeLap_NeverHitsInCornerOrGate()
        {
            var level = ColumnLevel(trays: 1);
            var sim = new Sim(level, ConfigWith(cornerWeightCells: 5, gateWeightCells: 5));
            var shooterPositions = 0;
            var hitCount = 0;
            var input = new[] { SimInput.LaunchFromQueue(0) };

            for (var tick = 0; tick < 330; tick++)
            {
                var events = sim.Step(tick == 0 ? input : null);
                var shooter = sim.State.Shooters[0];
                if (shooter.Location != ShooterLocation.OnConveyor)
                {
                    break;
                }

                shooterPositions++;
                foreach (var hit in OfType<CubeDestroyed>(events))
                {
                    hitCount++;
                    var segment = sim.State.Lap.Segments[sim.State.Lap.SegmentAt(shooter.Position)];
                    Assert.IsTrue(segment.IsFiring, $"hit at {hit.Cell} while in {segment}");
                }
            }

            Assert.AreEqual(2, hitCount);
            Assert.Greater(shooterPositions, 0);
        }

        [Test]
        public void Step_ShooterAtZeroAmmo_StopsFiring()
        {
            var level = TwoColorLevel(trays: 2);
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Gone, 400);

            Assert.AreEqual(0, sim.State.Shooters[0].Ammo);
            Assert.AreEqual(10, sim.State.BoardView.CubeCount(a), "exactly its Ammo was spent");
            Assert.AreEqual(a, sim.State.BoardView[0, 0], "the Shooter vanished on its last hit, before reaching column 0 again");
        }
    }
}
