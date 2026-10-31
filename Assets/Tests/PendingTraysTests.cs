using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class PendingTraysTests
    {
        // The counter shows the old count until the flight lands (view only).
        [Test]
        public void Shown_OneTrayPending_HoldsFreeAndTotalBack()
        {
            Assert.AreEqual((5, 5), PendingTrays.Shown(6, 6, 1));
        }

        // A Tray taken by a launch during the flight: free never shows below 0.
        [Test]
        public void Shown_FreeBelowPending_ClampsAtZero()
        {
            Assert.AreEqual((0, 5), PendingTrays.Shown(0, 6, 1));
        }

        [Test]
        public void Land_ItsToken_ReleasesItsTray()
        {
            var pending = new PendingTrays();
            var token = pending.Add(0.6f);

            Assert.AreEqual(1, pending.Count);
            Assert.IsTrue(pending.Land(token));
            Assert.AreEqual(0, pending.Count);
        }

        [Test]
        public void Advance_PastTheCap_ReleasesWithoutALanding()
        {
            var pending = new PendingTrays();
            pending.Add(0.6f);

            Assert.AreEqual(0, pending.Advance(0.5f));
            Assert.AreEqual(1, pending.Advance(0.2f));
            Assert.AreEqual(0, pending.Count);
        }

        // A late landing after its cap released it must not release another flight's Tray.
        [Test]
        public void Land_AfterTheCapReleasedIt_LeavesTheOtherFlightWaiting()
        {
            var pending = new PendingTrays();
            var first = pending.Add(0.6f);
            pending.Advance(0.4f);
            pending.Add(0.6f);
            pending.Advance(0.3f);

            Assert.IsFalse(pending.Land(first));
            Assert.AreEqual(1, pending.Count);
        }

        [Test]
        public void Clear_DropsEveryWait()
        {
            var pending = new PendingTrays();
            var token = pending.Add(0.6f);

            pending.Clear();

            Assert.AreEqual(0, pending.Count);
            Assert.IsFalse(pending.Land(token));
        }
    }
}
