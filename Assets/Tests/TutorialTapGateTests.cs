using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The tutorial input gate of the Game scene (Module 35, D65): during a forced step only a tap on the target
    /// reaches the game; the pause button (plan review answer 1), the development menu and the result overlay are
    /// never gated. Also the simulation-to-tutorial event mapping of the tee.
    /// </summary>
    public sealed class TutorialTapGateTests
    {
        private static TutorialPresenter Level1Started()
        {
            var presenter = TutorialPresenter.ForLevel(TutorialFixtures.Valid(), new UiTestSession().Session, 1);
            presenter.Begin(0);
            return presenter;
        }

        [Test]
        public void Passes_TapStep_OnlyTheTargetColumn()
        {
            var tutorial = Level1Started();

            Assert.IsTrue(TutorialTapGate.Passes(new Tap(TapKind.Column, 0), tutorial));
            Assert.IsFalse(TutorialTapGate.Passes(new Tap(TapKind.Column, 1), tutorial));
            Assert.IsFalse(TutorialTapGate.Passes(new Tap(TapKind.Slot, 0), tutorial));
            Assert.IsFalse(TutorialTapGate.Passes(new Tap(TapKind.Booster, 0), tutorial));
            Assert.IsFalse(TutorialTapGate.Passes(new Tap(TapKind.TemporarySlot, 0), tutorial));
            Assert.IsFalse(TutorialTapGate.Passes(new Tap(TapKind.HandEntry, 0, 2), tutorial));
            Assert.IsFalse(TutorialTapGate.Passes(new Tap(TapKind.BoardCell, 3, 4), tutorial));
        }

        [TestCase(TapKind.Pause)]
        [TestCase(TapKind.DevMenu)]
        [TestCase(TapKind.Auto)]
        [TestCase(TapKind.Levels)]
        [TestCase(TapKind.Map)]
        [TestCase(TapKind.Restart)]
        [TestCase(TapKind.ResultSecondary)]
        [TestCase(TapKind.None)]
        public void Passes_NonGameplayTap_AlwaysDuringAStep(TapKind kind)
        {
            Assert.IsTrue(TutorialTapGate.Passes(new Tap(kind, 0), Level1Started()));
        }

        [Test]
        public void Passes_NoTutorial_Everything()
        {
            Assert.IsTrue(TutorialTapGate.Passes(new Tap(TapKind.Column, 1), null));
            Assert.IsTrue(TutorialTapGate.Passes(new Tap(TapKind.Slot, 3), TutorialPresenter.None()));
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
