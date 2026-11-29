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

        // Module 38 follow-up: level 3 keeps only the Slot row info step; the Slots-full step left it.
        [Test]
        public void Level3_InfoStepEnds_TutorialComplete()
        {
            var test = new UiTestSession();
            test.WinLevels(2);
            var presenter = Level(test, 3);
            Assert.AreEqual(StepTargetKind.SlotRow, presenter.Current.Target.Kind);

            presenter.NotifyTick(180);

            Assert.IsFalse(presenter.IsShowing);
            Assert.IsTrue(presenter.IsComplete);
            Assert.AreEqual(1, test.Session.Tutorials.StepsDone(3));
        }

        // Plan review answer 8: a win marks every step done; a done tutorial never shows again.
        [Test]
        public void NotifyWon_MarksEveryStepDone_ReplayShowsNothing()
        {
            var test = new UiTestSession();
            test.WinLevels(2);
            var presenter = Level(test, 3);

            presenter.NotifyWon();

            Assert.AreEqual(1, test.Session.Tutorials.StepsDone(3));
            var replay = Level(test, 3);
            Assert.IsFalse(replay.IsShowing);
            Assert.IsTrue(replay.IsComplete);
        }

        // Module 38 follow-up: the once-only Slots-full step on the first Slots-full warning of any campaign level.
        [TestCase(4)]
        [TestCase(9)]
        [TestCase(37)]
        public void SlotsFullStep_FirstSlotsFullInAnyLevel_ShowsAndHolds(int level)
        {
            var test = new UiTestSession();
            test.WinLevels(level - 1);
            var presenter = Level(test, level);
            Assert.IsFalse(presenter.IsShowing, "nothing before the warning");

            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);

            Assert.IsTrue(presenter.IsSlotsFullStepShowing);
            Assert.AreEqual(TutorialFixtures.SlotsFullStep().Text, presenter.Current.Text);
            Assert.IsTrue(presenter.IsHoldingSim);
            Assert.IsTrue(presenter.IsGating);
            Assert.IsTrue(presenter.Accepts(StepTargetKind.Slot, 0));
            Assert.IsFalse(presenter.Accepts(StepTargetKind.Slot, 1));
            Assert.IsFalse(presenter.Accepts(StepTargetKind.QueueFront, 0));
        }

        [Test]
        public void SlotsFullStep_OtherEvents_DoNotStartIt()
        {
            var test = new UiTestSession();
            test.WinLevels(4);
            var presenter = Level(test, 5);

            presenter.NotifyEvent(TutorialEvent.ShooterParked, 10);
            presenter.NotifyEvent(TutorialEvent.FinaleEntered, 20);

            Assert.IsFalse(presenter.IsShowing);
        }

        [Test]
        public void SlotsFullStep_TapOnSlot0_EndsAndSavesTheFlag()
        {
            var test = new UiTestSession();
            test.WinLevels(4);
            var presenter = Level(test, 5);
            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);
            var shown = presenter.Revision;

            Assert.IsFalse(presenter.NotifyTapSent(StepTargetKind.Slot, 1, 900), "a refused tap ends nothing");
            Assert.IsTrue(presenter.NotifyTapSent(StepTargetKind.Slot, 0, 900));

            Assert.IsFalse(presenter.IsShowing);
            Assert.AreNotEqual(shown, presenter.Revision);
            Assert.IsTrue(test.Session.Tutorials.IsSlotsFullStepFlagSet);
            Assert.IsTrue(presenter.Accepts(StepTargetKind.QueueFront, 0), "free play again");
        }

        [Test]
        public void SlotsFullStep_Seen_NeverShowsAgain()
        {
            var test = new UiTestSession();
            test.WinLevels(4);
            var presenter = Level(test, 5);
            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);
            presenter.NotifyTapSent(StepTargetKind.Slot, 0, 900);

            presenter.NotifyEvent(TutorialEvent.SlotsFull, 1500);
            Assert.IsFalse(presenter.IsShowing, "not again in the same level");

            presenter.Begin(0);
            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);
            Assert.IsFalse(presenter.IsShowing, "not after a restart");

            var later = TutorialPresenter.ForLevel(TutorialFixtures.Valid(), test.NewSession(), 6);
            later.Begin(0);
            later.NotifyEvent(TutorialEvent.SlotsFull, 900);
            Assert.IsFalse(later.IsShowing, "not in a later level of a later session");
        }

        [Test]
        public void SlotsFullStep_SeenThenResetTutorials_ShowsOnlyAfterTheReset()
        {
            var test = new UiTestSession();
            test.WinLevels(4);
            var presenter = Level(test, 5);
            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);
            presenter.NotifyTapSent(StepTargetKind.Slot, 0, 900);

            var beforeReset = Level(test, 5);
            beforeReset.NotifyEvent(TutorialEvent.SlotsFull, 900);
            Assert.IsFalse(beforeReset.IsShowing, "seen: not before the flag is cleared");

            test.Session.DevSetTutorialsSeen(false);

            Assert.IsFalse(test.Session.Tutorials.IsSlotsFullStepFlagSet, "Reset tutorials clears the flag");
            var afterReset = Level(test, 5);
            afterReset.NotifyEvent(TutorialEvent.SlotsFull, 900);
            Assert.IsTrue(afterReset.IsSlotsFullStepShowing);
        }

        // Module 38 follow-up waiting rule: it never interrupts a step of the level; it is skipped for that attempt.
        [Test]
        public void SlotsFullStep_LevelStepShowing_SkippedForThisAttemptKeptForTheNext()
        {
            var test = new UiTestSession();
            var presenter = Level(test, 1);
            var levelStep = presenter.Current;

            presenter.NotifyEvent(TutorialEvent.SlotsFull, 5);

            Assert.IsFalse(presenter.IsSlotsFullStepShowing, "the level's step is not interrupted");
            Assert.AreSame(levelStep, presenter.Current);
            Assert.AreEqual(0, presenter.StepIndex);

            presenter.NotifyTapSent(StepTargetKind.QueueFront, 0, 6);
            presenter.NotifyEvent(TutorialEvent.ShooterParked, 300);
            presenter.NotifyTapSent(StepTargetKind.Slot, 0, 301);
            Assert.IsTrue(presenter.IsComplete);
            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);
            Assert.IsFalse(presenter.IsShowing, "skipped for the rest of this attempt");
            Assert.IsFalse(test.Session.Tutorials.IsSlotsFullStepFlagSet, "and still unseen");

            presenter.Begin(0);
            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);
            Assert.IsTrue(presenter.IsSlotsFullStepShowing, "the next attempt shows it");
        }

        [Test]
        public void SlotsFullStep_NoLevelStepShowing_ShowsInALevelWithATutorial()
        {
            var test = new UiTestSession();
            test.WinLevels(2);
            var presenter = Level(test, 3);
            presenter.NotifyTick(180);

            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);

            Assert.IsTrue(presenter.IsSlotsFullStepShowing);
            Assert.AreEqual(StepTargetKind.Slot, presenter.Current.Target.Kind);
        }

        [Test]
        public void SlotsFullStep_Showing_LevelEventsWaitAndTicksDoNotEndIt()
        {
            var test = new UiTestSession();
            test.Session.MarkTutorialStepsDone(1, 3);
            var presenter = Level(test, 1);
            presenter.NotifyEvent(TutorialEvent.SlotsFull, 400);
            Assert.IsTrue(presenter.IsSlotsFullStepShowing);

            presenter.NotifyTick(400 + TutorialScript.MaxStepTicks);
            Assert.IsTrue(presenter.IsSlotsFullStepShowing, "a Tap step waits for its tap");
            presenter.NotifyEvent(TutorialEvent.ShooterParked, 500);
            Assert.IsTrue(presenter.IsSlotsFullStepShowing);
        }

        [Test]
        public void SlotsFullStep_Won_HiddenAndStillUnseen()
        {
            var test = new UiTestSession();
            test.WinLevels(4);
            var presenter = Level(test, 5);
            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);

            presenter.NotifyWon();

            Assert.IsFalse(presenter.IsShowing);
            Assert.IsFalse(test.Session.Tutorials.IsSlotsFullStepFlagSet, "only finishing the step marks it seen");
        }

        // Dev "Set current level N" counts levels below N as taught; the step belongs to the Slots tutorial's level.
        [Test]
        public void SlotsFullStep_DevSetCurrentLevel_FollowsTheSeenThroughRule()
        {
            var slotsLevel = UnlockSchedule.Default.LevelOf(Feature.TutorialSlotsFull);
            var past = new UiTestSession();
            past.Session.DevSetCurrentLevel(slotsLevel + 1);
            var at = new UiTestSession();
            at.Session.DevSetCurrentLevel(slotsLevel);

            var pastPresenter = Level(past, slotsLevel + 1);
            pastPresenter.NotifyEvent(TutorialEvent.SlotsFull, 900);
            Assert.IsFalse(pastPresenter.IsShowing, "a jump past the Slots tutorial counts it as taught");
            Assert.IsFalse(pastPresenter.IsSlotsFullStepPending);

            var atPresenter = Level(at, slotsLevel);
            atPresenter.NotifyTick(180);
            atPresenter.NotifyEvent(TutorialEvent.SlotsFull, 900);
            Assert.IsTrue(atPresenter.IsSlotsFullStepShowing, "a jump to it does not");
        }

        [Test]
        public void SlotsFullStep_ScriptWithoutOne_NeverShows()
        {
            var presenter = TutorialPresenter.ForLevel(TutorialFixtures.WithSlotsFullStep(null), new UiTestSession().Session, 4);
            presenter.Begin(0);

            presenter.NotifyEvent(TutorialEvent.SlotsFull, 900);

            Assert.IsFalse(presenter.IsShowing);
            Assert.IsFalse(presenter.IsSlotsFullStepPending);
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
