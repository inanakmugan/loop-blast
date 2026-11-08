using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>PatientPolicy (Module 03): a blind launch waits for Slot headroom.</summary>
    public sealed class PatientPolicyTests
    {
        // RingLevel with five Trays and two Slots: B is hidden in a ring of A, so the front B10 and B20
        // are blind. The B10 is launched first and parks with its Ammo, leaving one free Slot.
        private static Sim RingWithOneSlotTaken()
        {
            var sim = new Sim(RingLevel(trays: 5, slots: 2), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.ParkedAt(0) != null, 2000);
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);
            return sim;
        }

        // Patient(2,1) waits while free Slots are below 2.
        [Test]
        public void Decide_BlindFrontWithOneFreeSlot_Waits()
        {
            var sim = RingWithOneSlotTaken();
            Assert.AreEqual(1, sim.State.FreeSlots);

            CollectionAssert.IsEmpty(new PatientPolicy().Decide(sim.State));
        }

        // Once the Slot is free again (the parked B10 relaunched), the blind B20 is launched.
        [Test]
        public void Decide_BlindFrontAfterSlotReturns_Launches()
        {
            var sim = RingWithOneSlotTaken();
            StepWith(sim, SimInput.LaunchFromSlot(0));
            Assert.AreEqual(2, sim.State.FreeSlots);

            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromQueue(0) }, new PatientPolicy().Decide(sim.State));
        }

        // The threshold is the policy's own: Patient(1,1) launches with the one free Slot.
        [Test]
        public void Decide_LowerSlotThreshold_LaunchesWithOneFreeSlot()
        {
            var sim = RingWithOneSlotTaken();

            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromQueue(0) }, new PatientPolicy(minFreeSlots: 1).Decide(sim.State));
        }

        [Test]
        public void Name_ShowsBothThresholds()
        {
            Assert.AreEqual("Patient(3,2)", new PatientPolicy(3, 2).Name);
        }
    }
}
