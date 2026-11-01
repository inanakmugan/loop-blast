using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    // Module 24: the development autoplay's choice. Parked Shooters first, then the next launchable front-row
    // column in round robin, only when a Tray is free, at most one input per tick, never a booster.
    public sealed class AutoplayRuleTests
    {
        private const int MaxTicks = 2000;

        private static readonly string[] TwoColorRows = { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" };

        private static SimInput Choose(AutoplayRule rule, Sim sim)
        {
            Assert.IsTrue(rule.TryChoose(sim.State, out var input), $"a choice at tick {sim.State.Tick}");
            return input;
        }

        [Test]
        public void TryChoose_NoTrayFree_ReturnsFalse()
        {
            var sim = new Sim(TwoColorLevel(trays: 1), Config);
            var rule = new AutoplayRule();
            StepWith(sim, Choose(rule, sim));
            Assert.AreEqual(0, sim.State.FreeTrays);
            Assert.IsTrue(sim.State.Queue.IsFrontGroupLaunchable(1), "column 1 could launch but has no Tray");

            Assert.IsFalse(rule.TryChoose(sim.State, out _));
        }

        [Test]
        public void TryChoose_ParkedShooter_RelaunchesBeforeQueue()
        {
            // ColumnLevel: the A10 hits twice per lap and parks with 8; column 1 (B20) stays launchable. One Slot
            // keeps the two Shooters above the Finale trigger (D19), so the A10 parks instead of lapping on.
            var sim = new Sim(ColumnLevel(trays: 1, slots: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.FreeSlots < s.SlotCount, MaxTicks);
            Assert.IsTrue(sim.State.CanRelaunch(0));
            Assert.IsTrue(sim.State.Queue.IsFrontGroupLaunchable(1));

            var input = Choose(new AutoplayRule(), sim);

            Assert.AreEqual(SimInput.LaunchFromSlot(0), input);
        }

        [Test]
        public void TryChoose_SeveralColumns_RoundRobinFromLastLaunched()
        {
            var sim = new Sim(TwoColorLevel(), Config);
            var rule = new AutoplayRule();

            var first = Choose(rule, sim);
            StepWith(sim, first);
            var second = Choose(rule, sim);
            StepWith(sim, second);
            var third = Choose(rule, sim);

            Assert.AreEqual(SimInput.LaunchFromQueue(0), first);
            Assert.AreEqual(SimInput.LaunchFromQueue(1), second);
            Assert.AreEqual(SimInput.LaunchFromQueue(0), third, "wraps around to column 0, whose front is now B10");
        }

        [Test]
        public void Reset_AfterLaunches_StartsAtColumnZeroAgain()
        {
            var sim = new Sim(TwoColorLevel(), Config);
            var rule = new AutoplayRule();
            StepWith(sim, Choose(rule, sim));
            rule.Reset();
            var restarted = new Sim(TwoColorLevel(), Config);

            Assert.AreEqual(SimInput.LaunchFromQueue(0), Choose(rule, restarted));
        }

        [Test]
        public void TryChoose_LockedFront_SkipsColumn()
        {
            // The Key sits inside the A block, so the Lock on column 0 stays closed at the start (D35).
            var level = WithElements(
                Level(new[] { "AAAAAAA", "A.AAAAA", "AAAAAAA" }, new[] { "!A10", "A10" }),
                Key(0, 1, 1));
            var sim = new Sim(level, Config);
            Assert.IsTrue(sim.State.Queue.Front(0).IsLocked);

            var input = Choose(new AutoplayRule(), sim);

            Assert.AreEqual(SimInput.LaunchFromQueue(1), input);
        }

        [Test]
        public void TryChoose_UnlaunchableLink_SkipsColumn()
        {
            // D20: a diagonal pair, (0,0) with (1,1), blocks column 0; column 1's front B10 is free.
            var level = Level(TwoColorRows, new[] { "A10 B10", "B10 A10" }, links: new[] { (0, 0), (1, 1) });
            var sim = new Sim(level, Config);
            Assert.IsFalse(sim.State.Queue.IsFrontGroupLaunchable(0));

            var input = Choose(new AutoplayRule(), sim);

            Assert.AreEqual(SimInput.LaunchFromQueue(1), input);
        }

        [Test]
        public void TryChoose_GroupLargerThanFreeTrays_SkipsColumn()
        {
            // A horizontal pair across columns 0 and 1 needs both Trays; one is taken by column 2's A10.
            var level = Level(TwoColorRows, new[] { "A10", "B10", "A10 B10" }, trays: 2, links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(2));
            Assert.AreEqual(1, sim.State.FreeTrays);
            Assert.IsTrue(sim.State.Queue.IsFrontGroupLaunchable(0), "the pair itself is launchable");

            var input = Choose(new AutoplayRule(), sim);

            Assert.AreEqual(SimInput.LaunchFromQueue(2), input, "column 2's B10 fits on the one free Tray");
        }

        [Test]
        public void TryChoose_SameTick_NoSecondInput()
        {
            var sim = new Sim(TwoColorLevel(), Config);
            var rule = new AutoplayRule();
            Choose(rule, sim);

            Assert.IsFalse(rule.TryChoose(sim.State, out _), "the sim has not stepped, so the first tap is still pending");
            StepIdle(sim, 1);
            Assert.IsTrue(rule.TryChoose(sim.State, out _));
        }

        [Test]
        public void TryChoose_Won_ReturnsFalse()
        {
            var sim = new Sim(TinyLevel(), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Phase == SimPhase.Won, MaxTicks);
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);

            Assert.IsFalse(new AutoplayRule().TryChoose(sim.State, out _));
        }

        [Test]
        public void TryChoose_OnDevPerf_NeverRejectedAndKeepsTraysBusy()
        {
            // The level autoplay is for: every chosen tap is accepted by the simulation, and every Tray is in use.
            var sim = new Sim(DevPerf(), Config);
            var rule = new AutoplayRule();
            var minFreeTrays = sim.State.TrayCount;
            for (var i = 0; i < 600; i++)
            {
                var events = rule.TryChoose(sim.State, out var input) ? sim.Step(new[] { input }) : sim.Step(null);
                foreach (var simEvent in events)
                {
                    Assert.IsNotInstanceOf<InputRejected>(simEvent, $"tick {sim.State.Tick}");
                }

                if (sim.State.FreeTrays < minFreeTrays)
                {
                    minFreeTrays = sim.State.FreeTrays;
                }
            }

            Assert.AreEqual(0, minFreeTrays, "all Trays used: heavy firing");
        }
    }
}
