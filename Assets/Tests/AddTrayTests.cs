using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Add Tray booster (MECHANICS 9, D19).</summary>
    public sealed class AddTrayTests
    {
        // MECHANICS 9: "Add an extra tray to the conveyor!" for the current level.
        [Test]
        public void UseAddTray_Accepted_TrayTotalPlusOne()
        {
            var sim = new Sim(TinyLevel(), Config);

            var events = StepWith(sim, SimInput.UseAddTray());

            Assert.AreEqual(new TraysAdded(0, 6), events[0]);
            Assert.AreEqual(6, sim.State.TrayCount);
            Assert.AreEqual(6, sim.State.FreeTrays);
            Assert.AreEqual(5, sim.State.SlotCount);
        }

        // MECHANICS 6: Add Tray can be used several times in one level.
        [Test]
        public void UseAddTray_RepeatedToCap_ThenRejectedTrayCapReached()
        {
            var sim = new Sim(TinyLevel(), Config);
            var uses = BoosterRules.MaxTrayCount - sim.State.TrayCount;
            for (var i = 0; i < uses; i++)
            {
                CollectionAssert.IsEmpty(OfType<InputRejected>(StepWith(sim, SimInput.UseAddTray())));
            }

            var events = StepWith(sim, SimInput.UseAddTray());

            CollectionAssert.AreEqual(
                new[] { new InputRejected(uses, SimInput.UseAddTray(), InputRejectReason.TrayCapReached) },
                events);
            Assert.AreEqual(BoosterRules.MaxTrayCount, sim.State.TrayCount);
        }

        [Test]
        public void UseAddTray_LevelAtCap_RejectedNothingChanged()
        {
            var sim = new Sim(TinyLevel(trays: BoosterRules.MaxTrayCount), Config);

            var events = StepWith(sim, SimInput.UseAddTray());

            Assert.AreEqual(InputRejectReason.TrayCapReached, OfType<InputRejected>(events)[0].Reason);
            CollectionAssert.IsEmpty(OfType<TraysAdded>(events));
            Assert.AreEqual(BoosterRules.MaxTrayCount, sim.State.TrayCount);
        }

        // D19: the Finale trigger counts Slots, so Add Tray does not pull it earlier;
        // under the reference rule (Trays) it would.
        [Test]
        public void UseAddTray_SixShootersLeft_FinaleRuleStillCountsSlots()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA" },
                new[] { "A10 A10 A10", "A10 A10 A10" });
            var slotsRule = new Sim(level, Config);
            var traysRule = new Sim(level, ConfigWith(finaleTrigger: FinaleTriggerRule.RemainingAtMostTrays));

            var slotsEvents = StepWith(slotsRule, SimInput.UseAddTray());
            var traysEvents = StepWith(traysRule, SimInput.UseAddTray());

            CollectionAssert.IsEmpty(OfType<FinaleEntered>(slotsEvents));
            Assert.AreEqual(SimPhase.Normal, slotsRule.State.Phase);
            Assert.AreEqual(1, OfType<FinaleEntered>(traysEvents).Count);
        }
    }
}
