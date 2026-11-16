using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The forced tutorial steps (Module 35, D65, D69): which steps show for a progression and saved flags, their
    /// order and ends, the input gate (only the target accepts a tap), the repeat after a restart and the win.
    /// </summary>
    public sealed class TutorialPresenterTests
    {
        private static TutorialPresenter Level(UiTestSession test, int level)
        {
            var presenter = TutorialPresenter.ForLevel(TutorialFixtures.Valid(), test.Session, level);
            presenter.Begin(0);
            return presenter;
        }

        [Test]
        public void Begin_NewPlayerLevel1_FirstStepHoldsTheSimulation()
        {
            var presenter = Level(new UiTestSession(), 1);

            Assert.IsTrue(presenter.IsShowing);
            Assert.AreEqual(0, presenter.StepIndex);
            Assert.IsTrue(presenter.IsHoldingSim, "a Tap step waits for the tap");
            Assert.AreEqual(StepTargetKind.QueueFront, presenter.Current.Target.Kind);
        }

        // D65: during the first step only the target Shooter accepts input.
        [Test]
        public void Accepts_TapStep_OnlyItsTarget()
        {
            var presenter = Level(new UiTestSession(), 1);

            Assert.IsTrue(presenter.Accepts(StepTargetKind.QueueFront, 0));
            Assert.IsFalse(presenter.Accepts(StepTargetKind.QueueFront, 1));
            Assert.IsFalse(presenter.Accepts(StepTargetKind.Slot, 0));
            Assert.IsFalse(presenter.Accepts(StepTargetKind.Booster, 0));
            Assert.IsFalse(presenter.NotifyTapSent(StepTargetKind.QueueFront, 1, 0), "a refused tap ends nothing");
            Assert.AreEqual(0, presenter.StepIndex);
        }

        [Test]
        public void Accepts_WaitStep_NoGameplayTap()
        {
            var presenter = Level(new UiTestSession(), 1);
            presenter.NotifyTapSent(StepTargetKind.QueueFront, 0, 0);

            Assert.IsTrue(presenter.IsGating);
            Assert.IsFalse(presenter.IsHoldingSim, "a wait step lets the simulation run");
            Assert.IsFalse(presenter.Accepts(StepTargetKind.QueueFront, 0));
            Assert.IsFalse(presenter.Accepts(StepTargetKind.QueueFront, 1));
        }

        [Test]
        public void Steps_Level1_InOrderWithTheirEnds()
        {
            var test = new UiTestSession();
            var presenter = Level(test, 1);

            Assert.IsTrue(presenter.NotifyTapSent(StepTargetKind.QueueFront, 0, 0));
            Assert.AreEqual(1, presenter.StepIndex);
            Assert.AreEqual(1, test.Session.Tutorials.StepsDone(1), "saved after each step");

            presenter.NotifyEvent(TutorialEvent.ShooterVanished, 100);
            Assert.AreEqual(1, presenter.StepIndex, "another event does not end it");
            presenter.NotifyEvent(TutorialEvent.ShooterParked, 329);
            Assert.AreEqual(2, presenter.StepIndex);
            Assert.IsTrue(presenter.IsHoldingSim);
            Assert.AreEqual(StepTargetKind.Slot, presenter.Current.Target.Kind);

            Assert.IsTrue(presenter.NotifyTapSent(StepTargetKind.Slot, 0, 330));
            Assert.IsFalse(presenter.IsShowing);
            Assert.IsTrue(presenter.IsComplete);
            Assert.AreEqual(3, test.Session.Tutorials.StepsDone(1));
            Assert.IsTrue(presenter.Accepts(StepTargetKind.QueueFront, 1), "after the tutorial every tap goes through");
        }

        [Test]
        public void EventStep_EventNeverComes_EndsAtItsBound()
        {
            var presenter = Level(new UiTestSession(), 1);
            presenter.NotifyTapSent(StepTargetKind.QueueFront, 0, 10);

            presenter.NotifyTick(609);
            Assert.AreEqual(1, presenter.StepIndex);
            presenter.NotifyTick(610);
            Assert.AreEqual(2, presenter.StepIndex);
        }

        [Test]
        public void TicksStep_Level2_EndsAfterItsTicks()
        {
            var test = new UiTestSession();
            test.WinLevels(1);
            var presenter = Level(test, 2);
            presenter.NotifyTapSent(StepTargetKind.QueueFront, 0, 0);
            presenter.NotifyTapSent(StepTargetKind.QueueFront, 1, 0);
            presenter.NotifyTapSent(StepTargetKind.QueueFront, 2, 0);
            Assert.AreEqual(StepTargetKind.TrayCounter, presenter.Current.Target.Kind);

            presenter.NotifyTick(149);
            Assert.IsTrue(presenter.IsShowing);
            presenter.NotifyTick(150);

            Assert.IsTrue(presenter.IsComplete);
            Assert.AreEqual(4, test.Session.Tutorials.StepsDone(2));
        }

        // D65: a forced step not finished repeats after a restart; plan review answer 3: from the start of its chain.
        [Test]
        public void Begin_RestartMidChain_ResumesAtTheChainStart()
        {
            var test = new UiTestSession();
            var presenter = Level(test, 1);
            presenter.NotifyTapSent(StepTargetKind.QueueFront, 0, 0);
            Assert.AreEqual(1, presenter.StepIndex);

            presenter.Begin(0);

            Assert.AreEqual(0, presenter.StepIndex, "the Slot tap would point at an empty Slot, so the chain starts over");
            Assert.IsTrue(presenter.IsHoldingSim);
            Assert.AreEqual(1, test.Session.Tutorials.StepsDone(1), "the saved count stays");
        }

        [Test]
        public void ForLevel_NextSessionMidChain_ResumesAtTheChainStart()
        {
            var test = new UiTestSession();
            Level(test, 1).NotifyTapSent(StepTargetKind.QueueFront, 0, 0);

            var presenter = TutorialPresenter.ForLevel(TutorialFixtures.Valid(), test.NewSession(), 1);
            presenter.Begin(0);

            Assert.AreEqual(0, presenter.StepIndex);
        }

        // Plan review answer 2: the Slot row info step at the start, then the Slots-full step only if it happens.
        [Test]
        public void Level3_EventStep_WaitsForSlotsFullThenHolds()
        {
            var test = new UiTestSession();
            test.WinLevels(2);
            var presenter = Level(test, 3);
            Assert.AreEqual(StepTargetKind.SlotRow, presenter.Current.Target.Kind);
            presenter.NotifyTick(180);

            Assert.IsFalse(presenter.IsShowing, "the Slots-full step waits for its event");
            Assert.IsTrue(presenter.Accepts(StepTargetKind.QueueFront, 2), "free play meanwhile");
            Assert.IsFalse(presenter.IsComplete);

            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);

            Assert.IsTrue(presenter.IsHoldingSim);
            Assert.IsTrue(presenter.Accepts(StepTargetKind.Slot, 0));
            Assert.IsFalse(presenter.Accepts(StepTargetKind.Slot, 1));
        }

        [Test]
        public void Level3_RestartAfterTheInfoStep_OnlyTheEventStepWaits()
        {
            var test = new UiTestSession();
            test.WinLevels(2);
            var presenter = Level(test, 3);
            presenter.NotifyTick(180);

            presenter.Begin(0);

            Assert.IsFalse(presenter.IsShowing);
            Assert.AreEqual(1, presenter.StepIndex);
        }

        // Plan review answer 8: a win marks every step done, also one whose event never came.
        [Test]
        public void NotifyWon_MarksEveryStepDone_ReplayShowsNothing()
        {
            var test = new UiTestSession();
            test.WinLevels(2);
            var presenter = Level(test, 3);
            presenter.NotifyTick(180);

            presenter.NotifyWon();

            Assert.AreEqual(2, test.Session.Tutorials.StepsDone(3));
            var replay = Level(test, 3);
            Assert.IsFalse(replay.IsShowing);
            Assert.IsTrue(replay.IsComplete);
            replay.NotifyEvent(TutorialEvent.SlotsFull, 50);
            Assert.IsFalse(replay.IsShowing, "a done tutorial never shows again");
        }

        [Test]
        public void ForLevel_LevelWithoutTutorial_ShowsNothing()
        {
            var presenter = Level(new UiTestSession(), 4);

            Assert.IsFalse(presenter.HasTutorial);
            Assert.IsFalse(presenter.IsShowing);
            Assert.IsTrue(presenter.Accepts(StepTargetKind.QueueFront, 3));
        }

        // The format 1 migration and Dev "Set current level" count earlier levels as seen.
        [Test]
        public void ForLevel_LevelCoveredBySeenThrough_ShowsNothing()
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(4);

            Assert.IsFalse(Level(test, 1).IsShowing);
            Assert.IsFalse(Level(test, 3).IsShowing);
        }

        [Test]
        public void ResetTutorials_ShowsTheStepsAgain()
        {
            var test = new UiTestSession();
            Level(test, 1).NotifyWon();

            test.Session.DevSetTutorialsSeen(false);

            Assert.IsTrue(Level(test, 1).IsShowing);
        }

        [Test]
        public void Revision_ChangesWithEveryShownStep()
        {
            var presenter = Level(new UiTestSession(), 1);
            var first = presenter.Revision;

            presenter.NotifyTapSent(StepTargetKind.QueueFront, 0, 0);

            Assert.AreNotEqual(first, presenter.Revision);
        }

        [Test]
        public void None_NeverGates()
        {
            var presenter = TutorialPresenter.None();
            presenter.Begin(0);

            Assert.IsFalse(presenter.IsShowing);
            Assert.IsTrue(presenter.Accepts(StepTargetKind.Slot, 0));
            presenter.NotifyWon();
        }
    }
}
