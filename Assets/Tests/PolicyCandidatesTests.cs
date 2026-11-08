using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The candidate list every policy taps from (Module 03), including L3 of Module 29.</summary>
    public sealed class PolicyCandidatesTests
    {
        private const int LapEndTick = 329;

        // ParkAndLossTests' fixture: two A rows on top, a C column boxed in by B. The linked A10 leader
        // spends all 10 on the A rows; its C10 partner hits only (4, 11) and keeps 9. Both park, A stays
        // exposed (10 left on top) and C shows one Cell, (4, 10), from the bottom.
        private static Sim ParkedPairWithSpentMember()
        {
            var rows = new string[12];
            rows[0] = "AAAAAAAAAA";
            rows[1] = "AAAAAAAAAA";
            for (var y = 2; y < rows.Length; y++)
            {
                rows[y] = "BBBBCBBBBB";
            }

            var level = Level(rows, new[] { "A10 A10", "C10", "B30 B30 B30" }, trays: 2, slots: 2, links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, LapEndTick + GapTicks);
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            Assert.AreEqual(0, sim.State.Shooters[0].Ammo);
            Assert.AreEqual(9, sim.State.Shooters[1].Ammo);
            return sim;
        }

        // L3: a parked group is scored only by members with Ammo above 0, as the Queue branch is.
        [Test]
        public void Collect_ParkedPairWithSpentMember_ScoredByTheMemberWithAmmo()
        {
            var sim = ParkedPairWithSpentMember();
            var candidates = new PolicyCandidates();

            candidates.Collect(sim.State, true);

            var a = sim.State.Shooters[0].Color;
            var c = sim.State.Shooters[1].Color;
            Assert.AreEqual(1, candidates.ExposedCubes(c));
            Assert.Greater(candidates.ExposedCubes(a), 1, "the spent member's Color is exposed more");
            Assert.AreEqual(SimInput.LaunchFromSlot(0), candidates.List[0].Input);
            Assert.AreEqual(1, candidates.List[0].Score, "scored by C, not by the spent A member");
        }

        // Parked groups first (one entry per group, at its lowest Slot), then launchable Queue fronts by column.
        [Test]
        public void Collect_ParkedPairAndQueue_ParkedOnceThenColumnsInOrder()
        {
            var sim = ParkedPairWithSpentMember();
            var candidates = new PolicyCandidates();

            candidates.Collect(sim.State, false);

            Assert.AreEqual(3, candidates.List.Count);
            Assert.AreEqual(SimInput.LaunchFromSlot(0), candidates.List[0].Input);
            Assert.IsTrue(candidates.List[0].IsParked);
            Assert.AreEqual(2, candidates.List[0].MemberCount);
            Assert.AreEqual(SimInput.LaunchFromQueue(0), candidates.List[1].Input);
            Assert.AreEqual(SimInput.LaunchFromQueue(2), candidates.List[2].Input);
            Assert.AreEqual(0, candidates.List[1].Score, "unscored without isScored");
            Assert.AreEqual(1, candidates.LeftmostQueue());
        }

        // A front group that needs more Trays than are free is no candidate.
        [Test]
        public void Collect_PairWithOneFreeTray_NotListed()
        {
            var rows = new string[12];
            rows[0] = "AAAAAAAAAA";
            rows[1] = "AAAAAAAAAA";
            for (var y = 2; y < rows.Length; y++)
            {
                rows[y] = "BBBBCBBBBB";
            }

            var sim = new Sim(Level(rows, new[] { "A10 A10", "C10", "B30 B30 B30" }, trays: 2, slots: 2, links: new[] { (0, 0), (1, 0) }), Config);
            StepWith(sim, SimInput.LaunchFromQueue(2));
            Assert.AreEqual(1, sim.State.FreeTrays);
            var candidates = new PolicyCandidates();

            candidates.Collect(sim.State, true);

            // Only column 2's next B30 fits; the pair at the fronts of columns 0 and 1 needs two Trays.
            Assert.AreEqual(1, candidates.List.Count);
            Assert.AreEqual(SimInput.LaunchFromQueue(2), candidates.List[0].Input);
        }

        // BestExposed keeps list order on a tie: parked first, then lower column.
        [Test]
        public void BestExposed_TwoColorLevel_TieGoesToTheLowerColumn()
        {
            var sim = new Sim(TwoColorLevel(), Config);
            var candidates = new PolicyCandidates();

            candidates.Collect(sim.State, true);

            Assert.AreEqual(2, candidates.List.Count);
            Assert.AreEqual(candidates.List[0].Score, candidates.List[1].Score);
            Assert.AreEqual(0, candidates.BestExposed());
        }
    }
}
