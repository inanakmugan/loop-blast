using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class FinaleWaveTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void Brightness_UnderTheHead_IsFull()
        {
            Assert.AreEqual(1f, FinaleWave.Brightness(0.4f, 0.4f, 0.12f), Tolerance);
        }

        [Test]
        public void Brightness_AtHalfWidth_IsDark()
        {
            Assert.AreEqual(0f, FinaleWave.Brightness(0.52f, 0.4f, 0.12f), Tolerance);
            Assert.AreEqual(0f, FinaleWave.Brightness(0.9f, 0.4f, 0.12f), Tolerance);
        }

        [Test]
        public void Brightness_HalfwayToTheEdge_IsHalf()
        {
            Assert.AreEqual(0.5f, FinaleWave.Brightness(0.46f, 0.4f, 0.12f), Tolerance);
        }

        // The wave runs once: nothing lights before it starts or after it has gone round.
        [TestCase(0f)]
        [TestCase(1f)]
        public void Brightness_WaveNotRunning_IsDark(float progress)
        {
            Assert.AreEqual(0f, FinaleWave.Brightness(progress, progress, 0.12f), Tolerance);
        }

        [Test]
        public void Brightness_FractionPastOneLap_WrapsOntoTheTrack()
        {
            Assert.AreEqual(FinaleWave.Brightness(0.3f, 0.3f, 0.12f), FinaleWave.Brightness(1.3f, 0.3f, 0.12f), Tolerance);
        }
    }
}
