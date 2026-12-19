using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 device fixes: the Super bot's jet fades in over the launch, holds through the sweep and fades out over
    /// the exit, on the flight's own phase lengths.
    /// </summary>
    public sealed class SuperBotJetTests
    {
        private const float Tolerance = 1e-5f;
        private const float Launch = 0.35f;
        private const float Sweep = 1.3f;
        private const float Exit = 0.35f;

        private static SuperBotTiming Timing(float launch, float sweep, float exit) =>
            new SuperBotTiming(launch, sweep, exit, 0.2f, 0.4f, 4, 0.2f, 1f, 1f, 1f, 10f, 0.1f);

        [TestCase(-0.1f, 0f)]
        [TestCase(0f, 0f)]
        [TestCase(Launch / 2f, 0.5f)]
        [TestCase(Launch, 1f)]
        [TestCase(Launch + Sweep / 2f, 1f)]
        [TestCase(Launch + Sweep, 1f)]
        [TestCase(Launch + Sweep + Exit / 2f, 0.5f)]
        [TestCase(Launch + Sweep + Exit, 0f)]
        [TestCase(Launch + Sweep + Exit + 1f, 0f)]
        public void Level_PhasesOfTheFlight(float seconds, float expected)
        {
            Assert.AreEqual(expected, SuperBotJet.Level(Timing(Launch, Sweep, Exit), seconds), Tolerance);
        }

        [Test]
        public void Level_RisesOverTheLaunchFallsOverTheExit()
        {
            var timing = Timing(Launch, Sweep, Exit);

            Assert.Less(SuperBotJet.Level(timing, Launch * 0.25f), SuperBotJet.Level(timing, Launch * 0.75f));
            Assert.Greater(SuperBotJet.Level(timing, Launch + Sweep + Exit * 0.25f), SuperBotJet.Level(timing, Launch + Sweep + Exit * 0.75f));
        }

        [Test]
        public void Level_ZeroLengthLaunchAndExit_StepsWithoutDividingByZero()
        {
            var timing = Timing(0f, Sweep, 0f);

            Assert.AreEqual(1f, SuperBotJet.Level(timing, 0f), Tolerance, "no launch: full at once");
            Assert.AreEqual(1f, SuperBotJet.Level(timing, Sweep / 2f), Tolerance);
            Assert.AreEqual(0f, SuperBotJet.Level(timing, Sweep), Tolerance, "no exit: silent at the end");
        }
    }
}
