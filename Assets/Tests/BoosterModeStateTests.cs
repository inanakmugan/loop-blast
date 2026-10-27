using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Hand mode and the Super Shooter colour pick (Module 09, D29).</summary>
    public sealed class BoosterModeStateTests
    {
        [Test]
        public void TryEnter_FromNone_EntersMode()
        {
            var mode = new BoosterModeState();

            Assert.IsTrue(mode.TryEnter(BoosterMode.Hand));
            Assert.AreEqual(BoosterMode.Hand, mode.Mode);
            Assert.IsFalse(mode.TryEnter(BoosterMode.ColorPick), "one mode at a time");
        }

        // D29: closing Hand with its close button spends nothing.
        [Test]
        public void TryClose_NoPickSent_LeavesMode()
        {
            var mode = new BoosterModeState();
            mode.TryEnter(BoosterMode.Hand);

            Assert.IsTrue(mode.TryClose());
            Assert.AreEqual(BoosterMode.None, mode.Mode);
        }

        [Test]
        public void Handle_HandAccepted_LeavesMode()
        {
            var mode = new BoosterModeState();
            mode.TryEnter(BoosterMode.Hand);
            mode.TryBeginPick();

            var isRefused = mode.Handle(new HandUsed(3, 0, 2));

            Assert.IsFalse(isRefused);
            Assert.AreEqual(BoosterMode.None, mode.Mode);
        }

        // D29: a refused pick keeps Hand mode so the player can pick again.
        [Test]
        public void Handle_HandRejected_StaysInModeAndReportsRefusal()
        {
            var mode = new BoosterModeState();
            mode.TryEnter(BoosterMode.Hand);
            mode.TryBeginPick();

            var isRefused = mode.Handle(new InputRejected(3, SimInput.UseHand(0, 2), InputRejectReason.NotEnoughTrays));

            Assert.IsTrue(isRefused);
            Assert.AreEqual(BoosterMode.Hand, mode.Mode);
            Assert.IsFalse(mode.IsAwaitingResult);
            Assert.IsTrue(mode.TryBeginPick());
        }

        [Test]
        public void TryBeginPick_AlreadyWaiting_False()
        {
            var mode = new BoosterModeState();
            mode.TryEnter(BoosterMode.ColorPick);

            Assert.IsTrue(mode.TryBeginPick());
            Assert.IsFalse(mode.TryBeginPick());
            Assert.IsFalse(mode.TryClose(), "cannot close while a pick is in flight");
        }

        [Test]
        public void Handle_OtherBoosterAccepted_ModeUnchanged()
        {
            var mode = new BoosterModeState();
            mode.TryEnter(BoosterMode.ColorPick);
            mode.TryBeginPick();

            mode.Handle(new HandUsed(1, 0, 0));
            Assert.AreEqual(BoosterMode.ColorPick, mode.Mode);

            mode.Handle(new SuperShooterUsed(1, new ColorId(0)));
            Assert.AreEqual(BoosterMode.None, mode.Mode);
        }

        [Test]
        public void TryBeginPick_NoMode_False()
        {
            Assert.IsFalse(new BoosterModeState().TryBeginPick());
        }

        [Test]
        public void Reset_LeavesModeAtOnce()
        {
            var mode = new BoosterModeState();
            mode.TryEnter(BoosterMode.Hand);
            mode.TryBeginPick();

            mode.Reset();

            Assert.AreEqual(BoosterMode.None, mode.Mode);
            Assert.IsFalse(mode.IsAwaitingResult);
        }
    }
}
