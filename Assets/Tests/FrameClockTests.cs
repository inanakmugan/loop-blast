using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>D64 frame stepping and the M4 frozen alpha (Module 30).</summary>
    public sealed class FrameClockTests
    {
        private const double Tick = 1.0 / 60.0;
        private const float Tolerance = 1e-4f;

        private static FrameClock Clock(int maxSteps)
        {
            var clock = new FrameClock(maxSteps);
            clock.Reset(60);
            return clock;
        }

        // D64: a frame covering many ticks runs at most the configured count; the rest is dropped, not caught up.
        [TestCase(4, 10.5, 4)]
        [TestCase(2, 10.5, 2)]
        [TestCase(4, 2.5, 2)]
        [TestCase(1, 3.0, 1)]
        public void BeginFrame_LongFrame_StepsCappedByTheConfigValue(int maxSteps, double ticksOfTime, int expected)
        {
            var clock = Clock(maxSteps);

            Assert.AreEqual(expected, clock.BeginFrame(ticksOfTime * Tick));
        }

        // D64: the dropped time is gone; only the fraction of a tick carries into the next frame.
        [Test]
        public void BeginFrame_AfterACappedFrame_NoCatchUp()
        {
            var clock = Clock(4);
            clock.BeginFrame(10.5 * Tick);

            Assert.AreEqual(0.5f, clock.Alpha, Tolerance);
            Assert.AreEqual(1, clock.BeginFrame(0.6 * Tick), "the half tick left plus 0.6 make one, not five");
        }

        // Frame time below a tick runs nothing and only moves the alpha.
        [Test]
        public void BeginFrame_ShortFrames_AccumulateIntoATick()
        {
            var clock = Clock(4);

            Assert.AreEqual(0, clock.BeginFrame(0.4 * Tick));
            Assert.AreEqual(0.4f, clock.Alpha, Tolerance);
            Assert.AreEqual(1, clock.BeginFrame(0.7 * Tick));
            Assert.AreEqual(0.1f, clock.Alpha, Tolerance);
        }

        // M4: the level ends during a frame; the alpha stays at the one the previous frame was drawn with, so no Bot
        // steps back (alpha 0 drew every Bot up to one tick behind where it was).
        [Test]
        public void Freeze_DuringAFrame_KeepsThePreviousFramesAlpha()
        {
            var clock = Clock(4);
            clock.BeginFrame(0.7 * Tick);
            Assert.AreEqual(0.7f, clock.Alpha, Tolerance);

            clock.BeginFrame(0.6 * Tick);
            clock.Freeze();

            Assert.AreEqual(0.7f, clock.Alpha, Tolerance);
            Assert.AreEqual(0, clock.BeginFrame(5 * Tick), "nothing runs once frozen");
            Assert.AreEqual(0.7f, clock.Alpha, Tolerance, "and the alpha keeps its value");
        }

        // Restart releases the frozen alpha.
        [Test]
        public void Reset_AfterFreeze_AlphaZeroAndRunningAgain()
        {
            var clock = Clock(4);
            clock.BeginFrame(0.7 * Tick);
            clock.Freeze();

            clock.Reset(60);

            Assert.AreEqual(0f, clock.Alpha, Tolerance);
            Assert.AreEqual(1, clock.BeginFrame(Tick));
        }

        // Module 33: a continue thaws the clock; ticks run again from the frozen alpha, so no Bot jumps.
        [Test]
        public void Thaw_AfterFreeze_RunsAgainFromTheShownAlpha()
        {
            var clock = Clock(4);
            clock.BeginFrame(0.7 * Tick);
            clock.BeginFrame(0.6 * Tick);
            clock.Freeze();

            clock.Thaw();

            Assert.AreEqual(0.7f, clock.Alpha, Tolerance);
            Assert.AreEqual(1, clock.BeginFrame(0.35 * Tick), "0.7 kept plus 0.35 passes one tick");
            Assert.AreEqual(0.05f, clock.Alpha, Tolerance);
        }

        [Test]
        public void Thaw_NotFrozen_ChangesNothing()
        {
            var clock = Clock(4);
            clock.BeginFrame(0.4 * Tick);

            clock.Thaw();

            Assert.AreEqual(0.4f, clock.Alpha, Tolerance);
        }

        [Test]
        public void Constructor_NoStepsPerFrame_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new FrameClock(0));
        }
    }
}
