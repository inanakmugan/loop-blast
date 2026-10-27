using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Booster counts spend only on the simulation's confirmation (Module 09, D34).</summary>
    public sealed class BoosterCountsTests
    {
        private static BoosterCounts Counts(int each = DevBoosterCounts.DefaultCount)
        {
            var counts = new BoosterCounts();
            counts.Reset(new DevBoosterCounts(each, each, each, each));
            return counts;
        }

        [Test]
        public void Reset_DefaultSetting_ThreeOfEach()
        {
            var counts = new BoosterCounts();

            counts.Reset(new DevBoosterCounts());

            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                Assert.AreEqual(3, counts.Available((BoosterKind)i));
            }
        }

        [Test]
        public void TryReserve_ThenAccepted_CountDrops()
        {
            var counts = Counts();

            Assert.IsTrue(counts.TryReserve(BoosterKind.AddTray));
            Assert.AreEqual(2, counts.Available(BoosterKind.AddTray), "a use in flight is not available");
            Assert.IsTrue(counts.Handle(new TraysAdded(4, 6)));

            Assert.AreEqual(2, counts.Available(BoosterKind.AddTray));
        }

        [Test]
        public void TryReserve_ThenRejected_CountRestored()
        {
            var counts = Counts();
            counts.TryReserve(BoosterKind.Shuffle);

            counts.Handle(new InputRejected(4, SimInput.UseShuffle(), InputRejectReason.NotEnoughMovable));

            Assert.AreEqual(3, counts.Available(BoosterKind.Shuffle));
        }

        [Test]
        public void TryReserve_NoneLeft_False()
        {
            var counts = Counts(1);

            Assert.IsTrue(counts.TryReserve(BoosterKind.Hand));
            Assert.IsFalse(counts.TryReserve(BoosterKind.Hand), "two quick taps cannot spend past zero");
        }

        [Test]
        public void Handle_AcceptedEachKind_SpendsThatKindOnly()
        {
            var counts = Counts();
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                counts.TryReserve((BoosterKind)i);
            }

            counts.Handle(new HandUsed(0, 0, 1));
            counts.Handle(new SuperShooterUsed(0, new ColorId(0)));

            Assert.AreEqual(2, counts.Available(BoosterKind.Hand));
            Assert.AreEqual(2, counts.Available(BoosterKind.SuperShooter));
            counts.Handle(new InputRejected(0, SimInput.UseAddTray(), InputRejectReason.TrayCapReached));
            Assert.AreEqual(3, counts.Available(BoosterKind.AddTray));
        }

        [Test]
        public void Handle_NothingInFlight_Ignored()
        {
            var counts = Counts();

            Assert.IsFalse(counts.Handle(new TraysAdded(0, 6)));
            Assert.IsFalse(counts.Handle(new InputRejected(0, SimInput.LaunchFromQueue(0), InputRejectReason.NoFrontShooter)));
            Assert.AreEqual(3, counts.Available(BoosterKind.AddTray));
        }

        [Test]
        public void Reset_DropsInFlight()
        {
            var counts = Counts();
            counts.TryReserve(BoosterKind.AddTray);

            counts.Reset(new DevBoosterCounts());

            Assert.AreEqual(3, counts.Available(BoosterKind.AddTray));
        }
    }
}
