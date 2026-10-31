using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class PendingRetractsTests
    {
        private static PendingRetracts Make()
        {
            var retracts = new PendingRetracts();
            retracts.Resize(3);
            return retracts;
        }

        // Module 22: a Door or Snake step starts when its own projectile lands.
        [Test]
        public void Land_HitThatShortened_ReturnsItsLength()
        {
            var retracts = Make();
            retracts.AddShot(1);

            Assert.IsTrue(retracts.SetLatestLength(1, 7));
            Assert.AreEqual(7, retracts.Land(1));
        }

        [Test]
        public void Land_HitThatDidNotShorten_ReturnsNoStep()
        {
            var retracts = Make();
            retracts.AddShot(1);

            Assert.AreEqual(PendingRetracts.NoStep, retracts.Land(1));
        }

        // Several projectiles to one Door: each landing takes its own step, in firing order.
        [Test]
        public void Land_ThreeShotsInFlight_StepsInOrder()
        {
            var retracts = Make();
            retracts.AddShot(0);
            retracts.SetLatestLength(0, 9);
            retracts.AddShot(0);
            retracts.AddShot(0);
            retracts.SetLatestLength(0, 8);

            Assert.AreEqual(9, retracts.Land(0));
            Assert.AreEqual(PendingRetracts.NoStep, retracts.Land(0));
            Assert.AreEqual(8, retracts.Land(0));
            Assert.AreEqual(0, retracts.Count(0));
        }

        // No projectile in flight (the pool was exhausted): the caller steps at once.
        [Test]
        public void SetLatestLength_NothingInFlight_IsRefused()
        {
            Assert.IsFalse(Make().SetLatestLength(2, 4));
        }

        [Test]
        public void Land_OtherElement_IsUntouched()
        {
            var retracts = Make();
            retracts.AddShot(0);
            retracts.SetLatestLength(0, 5);

            Assert.AreEqual(PendingRetracts.NoStep, retracts.Land(1));
            Assert.AreEqual(1, retracts.Count(0));
        }

        [Test]
        public void Clear_DropsEveryWaitingStep()
        {
            var retracts = Make();
            retracts.AddShot(0);
            retracts.SetLatestLength(0, 5);

            retracts.Clear();

            Assert.AreEqual(0, retracts.Count(0));
            Assert.AreEqual(PendingRetracts.NoStep, retracts.Land(0));
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void UnknownElement_IsIgnored(int elementId)
        {
            var retracts = Make();
            retracts.AddShot(elementId);

            Assert.AreEqual(0, retracts.Count(elementId));
            Assert.IsFalse(retracts.SetLatestLength(elementId, 2));
            Assert.AreEqual(PendingRetracts.NoStep, retracts.Land(elementId));
        }
    }
}
