using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The shipped tutorial steps replayed headless on the shipped levels 1 to 3 (Module 35): the run is held while a
    /// Tap step waits and its forced tap is sent at once, exactly as the Game scene does (one tick per frame here, so
    /// a hold starts on the tick its event came). Every forced tap is accepted by the simulation, and every Event
    /// step ends on its event before its tick bound. Level 1 is then played on to the win by the simple policy the
    /// Play Mode test uses. Nothing here changes a simulation rule.
    /// </summary>
    public sealed class TutorialLevelScriptTests
    {
        private const int MaxTicks = 60 * 300;

        private sealed class Run
        {
            public readonly List<string> Rejected = new List<string>();
            public readonly List<int> EventEndTicks = new List<int>();
            public Sim Sim;
            public TutorialPresenter Tutorial;
        }

        private static TutorialScript Shipped() => TutorialScriptJson.Read(SimTestHelpers.ShippedTutorialJson());

        // Plays level until its tutorial is complete or waits for an OnEvent step, sending only the forced taps.
        private static Run PlayTutorial(int level)
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(level);
            var run = new Run
            {
                Sim = new Sim(SimTestHelpers.ShippedLevel(CampaignLevels.IdOf(level)), SimTestHelpers.Config),
                Tutorial = TutorialPresenter.ForLevel(Shipped(), test.Session, level)
            };
            run.Tutorial.Begin(run.Sim.State.Tick);
            while (run.Sim.State.Tick < MaxTicks && !run.Tutorial.IsComplete && (run.Tutorial.IsShowing || run.Tutorial.StepIndex == 0))
            {
                Step(run, ForcedTap(run));
            }

            return run;
        }

        private static List<SimInput> ForcedTap(Run run)
        {
            if (!run.Tutorial.IsHoldingSim)
            {
                return null;
            }

            var target = run.Tutorial.Current.Target;
            var input = target.Kind == StepTargetKind.QueueFront ? SimInput.LaunchFromQueue(target.Index) : SimInput.LaunchFromSlot(target.Index);
            Assert.IsTrue(run.Tutorial.NotifyTapSent(target.Kind, target.Index, run.Sim.State.Tick));
            return new List<SimInput> { input };
        }

        private static void Step(Run run, List<SimInput> inputs)
        {
            var before = run.Tutorial.StepIndex;
            var wasEventStep = run.Tutorial.IsShowing && run.Tutorial.Current.End == StepEnd.Event;
            var sawEnd = false;
            foreach (var simEvent in run.Sim.Step(inputs))
            {
                if (simEvent is InputRejected rejected)
                {
                    run.Rejected.Add(rejected.ToString());
                }

                if (TryMap(simEvent, out var tutorialEvent))
                {
                    run.Tutorial.NotifyEvent(tutorialEvent, simEvent.Tick);
                    sawEnd |= wasEventStep && run.Tutorial.StepIndex != before;
                }
            }

            if (sawEnd)
            {
                run.EventEndTicks.Add(run.Sim.State.Tick);
            }

            run.Tutorial.NotifyTick(run.Sim.State.Tick);
            Assert.IsFalse(wasEventStep && !sawEnd && run.Tutorial.StepIndex != before, "an Event step ended at its bound, not on its event");
        }

        // The Runtime tee's mapping (TutorialEventTee.TryMap), repeated here because the CI build has no Runtime.
        private static bool TryMap(SimEvent simEvent, out TutorialEvent tutorialEvent)
        {
            switch (simEvent)
            {
                case ShooterLaunched _:
                    tutorialEvent = TutorialEvent.ShooterLaunched;
                    return true;
                case ShooterParked _:
                    tutorialEvent = TutorialEvent.ShooterParked;
                    return true;
                case ShooterVanished _:
                    tutorialEvent = TutorialEvent.ShooterVanished;
                    return true;
                case SlotsFullWarning warning when warning.Active:
                    tutorialEvent = TutorialEvent.SlotsFull;
                    return true;
                case FinaleEntered _:
                    tutorialEvent = TutorialEvent.FinaleEntered;
                    return true;
                default:
                    tutorialEvent = default;
                    return false;
            }
        }

        // The Play Mode test's policy: relaunch the lowest Slot that can go, else the next front column, one tap a tick.
        private static List<SimInput> PlayOn(SimState state)
        {
            if (state.FreeTrays == 0)
            {
                return null;
            }

            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                if (state.CanRelaunch(slot))
                {
                    return new List<SimInput> { SimInput.LaunchFromSlot(slot) };
                }
            }

            for (var column = 0; column < state.Queue.ColumnCount; column++)
            {
                if (state.Queue.IsFrontGroupLaunchable(column))
                {
                    return new List<SimInput> { SimInput.LaunchFromQueue(column) };
                }
            }

            return null;
        }

        [Test]
        public void Level1_ForcedTapsAccepted_ParkEndsTheWaitThenTheSlotTap()
        {
            var run = PlayTutorial(1);

            Assert.IsTrue(run.Tutorial.IsComplete);
            CollectionAssert.IsEmpty(run.Rejected);
            Assert.AreEqual(1, run.EventEndTicks.Count, "the wait ended on ShooterParked");
            Assert.Less(run.EventEndTicks[0], 600, "well inside the step's bound");
        }

        [Test]
        public void Level1_AfterTheTutorial_ThePlayModePolicyWins()
        {
            var run = PlayTutorial(1);

            while (run.Sim.State.Phase != SimPhase.Won && run.Sim.State.Phase != SimPhase.Lost && run.Sim.State.Tick < MaxTicks)
            {
                run.Sim.Step(PlayOn(run.Sim.State));
            }

            Assert.AreEqual(SimPhase.Won, run.Sim.State.Phase);
        }

        [Test]
        public void Level2_ThreeForcedTapsAccepted_TheTrayCounterWaitEnds()
        {
            var run = PlayTutorial(2);

            Assert.IsTrue(run.Tutorial.IsComplete);
            CollectionAssert.IsEmpty(run.Rejected);
        }

        // Module 38 follow-up: level 3 keeps only its Slot row info step; the Slots-full step shows in any level.
        [Test]
        public void Level3_InfoStepEnds_TutorialComplete()
        {
            var run = PlayTutorial(3);

            Assert.IsTrue(run.Tutorial.IsComplete);
            Assert.AreEqual(1, run.Tutorial.StepIndex);
            Assert.IsFalse(run.Tutorial.IsShowing);
            CollectionAssert.IsEmpty(run.Rejected);
        }
    }
}
