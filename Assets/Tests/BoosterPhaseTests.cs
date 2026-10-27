using System.Collections.Generic;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Booster inputs against the level phase (Module 09): rejected when over, allowed in Finale.</summary>
    public sealed class BoosterPhaseTests
    {
        private static IEnumerable<SimInput> Boosters()
        {
            yield return SimInput.UseAddTray();
            yield return SimInput.UseHand(0, 0);
            yield return SimInput.UseShuffle();
            yield return SimInput.UseSuperShooter(new LoopBlast.Core.ColorId(0));
        }

        [TestCaseSource(nameof(Boosters))]
        public void Booster_Won_RejectedPhaseNotAccepting(SimInput booster)
        {
            var sim = new Sim(TwoColorLevel(), Config);
            Run(sim, GreedyFront, 60 * 120);
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var trays = sim.State.TrayCount;
            var tick = sim.State.Tick;

            var events = StepWith(sim, booster);

            CollectionAssert.AreEqual(new[] { new InputRejected(tick, booster, InputRejectReason.PhaseNotAccepting) }, events);
            Assert.AreEqual(trays, sim.State.TrayCount);
            Assert.AreEqual(0, sim.State.ShufflesUsed);
        }

        [TestCaseSource(nameof(Boosters))]
        public void Booster_Lost_RejectedPhaseNotAccepting(SimInput booster)
        {
            var sim = new Sim(RingLevel(trays: 1, slots: 1), Config);
            StepUntil(sim, s => s.Phase == SimPhase.Lost, 1000);
            var remaining = sim.State.Queue.Remaining;
            var tick = sim.State.Tick;

            var events = StepWith(sim, booster);

            CollectionAssert.AreEqual(new[] { new InputRejected(tick, booster, InputRejectReason.PhaseNotAccepting) }, events);
            Assert.AreEqual(remaining, sim.State.Queue.Remaining);
            Assert.AreEqual(1, sim.State.TrayCount);
        }

        [Test]
        public void UseAddTray_Finale_Accepted()
        {
            var sim = new Sim(TinyLevel(), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);

            var events = StepWith(sim, SimInput.UseAddTray());

            Assert.AreEqual(new TraysAdded(1, 6), events[0]);
        }
    }
}
