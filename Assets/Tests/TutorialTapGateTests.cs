using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The tutorial input gate of the Game scene (Module 35, D87): during a step only a tap on a Tap step's target
    /// reaches the game and any other press closes the step; the pause button (plan review answer 1), the development
    /// menu and the result overlay are never gated. Also the simulation-to-tutorial event mapping of the tee.
    /// </summary>
    public sealed class TutorialTapGateTests
    {
        private static TutorialPresenter Level1Started()
        {
            var presenter = TutorialPresenter.ForLevel(TutorialFixtures.Valid(), new UiTestSession().Session, 1);
            presenter.Begin(0);
            return presenter;
        }

        private static TutorialTapRoute Press(Tap tap, TutorialPresenter tutorial) => TutorialTapGate.Route(tap, true, false, tutorial);

        [Test]
        public void Route_TapStepTarget_Passes()
        {
            Assert.AreEqual(TutorialTapRoute.Pass, Press(new Tap(TapKind.Column, 0), Level1Started()));
        }

        // D87: anywhere else closes the step, a booster button and empty space (None with a press) included.
        [TestCase(TapKind.Column, 1)]
        [TestCase(TapKind.Slot, 0)]
        [TestCase(TapKind.Booster, 0)]
        [TestCase(TapKind.TemporarySlot, 0)]
        [TestCase(TapKind.HandEntry, 0)]
        [TestCase(TapKind.BoardCell, 3)]
        [TestCase(TapKind.CloseMode, 0)]
        [TestCase(TapKind.None, 0)]
        public void Route_TapStepPressElsewhere_Closes(TapKind kind, int index)
        {
            Assert.AreEqual(TutorialTapRoute.Close, Press(new Tap(kind, index), Level1Started()));
        }

        [TestCase(TapKind.Column)]
        [TestCase(TapKind.Slot)]
        [TestCase(TapKind.None)]
        public void Route_WaitStepPressAnywhere_Closes(TapKind kind)
        {
            var tutorial = Level1Started();
            tutorial.NotifyTapSent(StepTargetKind.QueueFront, 0, 0);

            Assert.AreEqual(TutorialTapRoute.Close, Press(new Tap(kind, 0), tutorial));
        }

        // A Hand press made before the step showed arrives as a tap on its release: it neither acts nor closes.
        [TestCase(TapKind.HandEntry)]
        [TestCase(TapKind.CloseMode)]
        [TestCase(TapKind.None)]
        public void Route_StepWithoutANewPress_Drops(TapKind kind)
        {
            Assert.AreEqual(TutorialTapRoute.Drop, TutorialTapGate.Route(new Tap(kind, 0), false, false, Level1Started()));
        }

        [Test]
        public void Route_TargetWhileInputIsHeld_Closes()
        {
            Assert.AreEqual(TutorialTapRoute.Close, TutorialTapGate.Route(new Tap(TapKind.Column, 0), true, true, Level1Started()),
                "the tap cannot reach the game, and one tap must be enough");
        }

        [Test]
        public void Route_ClosedStep_EverythingPasses()
        {
            var tutorial = Level1Started();
            tutorial.Close();

            Assert.AreEqual(TutorialTapRoute.Pass, Press(new Tap(TapKind.Column, 1), tutorial));
            Assert.AreEqual(TutorialTapRoute.Pass, Press(new Tap(TapKind.Booster, 0), tutorial));
        }

        [TestCase(TapKind.Pause)]
        [TestCase(TapKind.DevMenu)]
        [TestCase(TapKind.Auto)]
        [TestCase(TapKind.Levels)]
        [TestCase(TapKind.Map)]
        [TestCase(TapKind.Restart)]
        [TestCase(TapKind.ResultSecondary)]
        public void Route_NonGameplayButton_PassesAndKeepsTheStep(TapKind kind)
        {
            var tutorial = Level1Started();

            Assert.AreEqual(TutorialTapRoute.Pass, Press(new Tap(kind, 0), tutorial));
            Assert.IsTrue(tutorial.IsShowing);
        }

        [Test]
        public void Route_NoTutorial_EverythingPasses()
        {
            Assert.AreEqual(TutorialTapRoute.Pass, Press(new Tap(TapKind.Column, 1), null));
            Assert.AreEqual(TutorialTapRoute.Pass, Press(new Tap(TapKind.Slot, 3), TutorialPresenter.None()));
            Assert.AreEqual(TutorialTapRoute.Pass, Press(Tap.None, TutorialPresenter.None()));
        }

        [Test]
        public void TryTarget_BoosterTap_MapsToItsBoosterId()
        {
            Assert.IsTrue(TutorialTapGate.TryTarget(new Tap(TapKind.Booster, (int)BoosterKind.Shuffle), out var kind, out var index));

            Assert.AreEqual(StepTargetKind.Booster, kind);
            Assert.AreEqual((int)BoosterId.Shuffle, index);
            Assert.IsFalse(TutorialTapGate.TryTarget(new Tap(TapKind.TemporarySlot, 0), out _, out _));
        }

        [Test]
        public void TryMap_EventsAStepCanWaitFor()
        {
            Assert.IsTrue(TutorialEventTee.TryMap(new ShooterParked(5, 0, 0, 11), out var parked));
            Assert.AreEqual(TutorialEvent.ShooterParked, parked);
            Assert.IsTrue(TutorialEventTee.TryMap(new SlotsFullWarning(9, true), out var full));
            Assert.AreEqual(TutorialEvent.SlotsFull, full);
            Assert.IsFalse(TutorialEventTee.TryMap(new SlotsFullWarning(12, false), out _), "the warning going off is not Slots full");
            Assert.IsFalse(TutorialEventTee.TryMap(new Won(10), out _));
        }
    }
}
