using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class MusicDuckTests
    {
        private const float Tolerance = 1e-5f;

        [Test]
        public void Mix_New_IsZero() => Assert.AreEqual(0f, new MusicDuck().Mix);

        [Test]
        public void Advance_HalfwayThroughDuck_IsHalfMix()
        {
            var duck = new MusicDuck();
            duck.RampTo(1f, 0.2f);
            Assert.AreEqual(0.5f, duck.Advance(0.1f), Tolerance);
        }

        [Test]
        public void Advance_PastRamp_HoldsTarget()
        {
            var duck = new MusicDuck();
            duck.RampTo(1f, 0.2f);
            duck.Advance(0.15f);
            Assert.AreEqual(1f, duck.Advance(0.15f), Tolerance);
            Assert.AreEqual(1f, duck.Advance(1f), Tolerance);
        }

        [Test]
        public void RampTo_FromMidway_StartsFromCurrentMix()
        {
            var duck = new MusicDuck();
            duck.RampTo(1f, 0.2f);
            duck.Advance(0.1f);
            duck.RampTo(0f, 0.5f);
            Assert.AreEqual(0.25f, duck.Advance(0.25f), Tolerance);
            Assert.AreEqual(0f, duck.Advance(0.25f), Tolerance);
        }

        [Test]
        public void RampTo_ZeroSeconds_Jumps()
        {
            var duck = new MusicDuck();
            duck.RampTo(1f, 0f);
            Assert.AreEqual(1f, duck.Mix);
        }

        [Test]
        public void RampTo_OutOfRange_IsClamped()
        {
            var duck = new MusicDuck();
            duck.RampTo(2f, 0f);
            Assert.AreEqual(1f, duck.Target);
        }
    }
}
