using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 49: the Super bot's shot and pop sounds play at most N times a second.</summary>
    public sealed class SoundRateGateTests
    {
        private const float Rate = 10f;

        [Test]
        public void TryPass_First_Passes()
        {
            Assert.IsTrue(new SoundRateGate().TryPass(0f, Rate));
        }

        [Test]
        public void TryPass_SoonerThanOneOverRate_IsDropped()
        {
            var gate = new SoundRateGate();
            gate.TryPass(1f, Rate);

            Assert.IsFalse(gate.TryPass(1.05f, Rate));
        }

        [Test]
        public void TryPass_OneOverRateLater_PassesAndCountsFromThere()
        {
            var gate = new SoundRateGate();
            gate.TryPass(1f, Rate);
            gate.TryPass(1.05f, Rate);

            Assert.IsTrue(gate.TryPass(1.1f, Rate));
            Assert.IsFalse(gate.TryPass(1.15f, Rate), "a dropped play does not move the window; a passed one does");
        }

        [Test]
        public void TryPass_ManyCallsOverOneSecond_PassAtMostRatePlusOne()
        {
            var gate = new SoundRateGate();
            var passed = 0;
            for (var i = 0; i <= 600; i++)
            {
                passed += gate.TryPass(i / 600f, Rate) ? 1 : 0;
            }

            Assert.LessOrEqual(passed, (int)Rate + 1);
            Assert.GreaterOrEqual(passed, (int)Rate);
        }

        [Test]
        public void Reset_AfterAPlay_NextPassesAtOnce()
        {
            var gate = new SoundRateGate();
            gate.TryPass(1f, Rate);

            gate.Reset();

            Assert.IsTrue(gate.TryPass(1.01f, Rate));
        }

        [Test]
        public void TryPass_RateZero_NeverPasses()
        {
            Assert.IsFalse(new SoundRateGate().TryPass(0f, 0f));
        }
    }
}
