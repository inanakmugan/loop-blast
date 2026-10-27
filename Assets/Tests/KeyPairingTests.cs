using LoopBlast.Simulation;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The Key to Lock pairing rule (D30, D35): nearest by fraction, ties left.</summary>
    public sealed class KeyPairingTests
    {
        // Width 10, two columns at 0.25 and 0.75: x 4 is at 0.45, x 5 at 0.55.
        [TestCase(0, 0)]
        [TestCase(4, 0)]
        [TestCase(5, 1)]
        [TestCase(9, 1)]
        public void NearestColumn_TwoFreeColumns_NearestByFraction(int keyX, int expected)
        {
            Assert.AreEqual(expected, KeyPairing.NearestColumn(keyX, 10, new[] { true, true }));
        }

        // D30: equal distance goes to the left Lock (x 2 of 5 is at 0.5).
        [Test]
        public void NearestColumn_Tie_LeftColumn()
        {
            Assert.AreEqual(0, KeyPairing.NearestColumn(2, 5, new[] { true, true }));
        }

        [Test]
        public void NearestColumn_NearestNotFree_NextNearestFree()
        {
            Assert.AreEqual(2, KeyPairing.NearestColumn(0, 12, new[] { false, false, true, true }));
        }

        [Test]
        public void NearestColumn_NoneFree_MinusOne()
        {
            Assert.AreEqual(-1, KeyPairing.NearestColumn(3, 10, new[] { false, false, false }));
        }
    }
}
