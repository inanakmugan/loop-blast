using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class ResultRevealTests
    {
        [Test]
        public void Advance_NothingPlaying_RevealsAtOnce()
        {
            var reveal = new ResultReveal();
            reveal.Begin(0.5f);

            Assert.IsTrue(reveal.Advance(0.016f, false));
            Assert.IsFalse(reveal.IsPending);
        }

        // The last projectiles and pops finish first.
        [Test]
        public void Advance_WhileEffectsPlay_Waits()
        {
            var reveal = new ResultReveal();
            reveal.Begin(0.5f);

            Assert.IsFalse(reveal.Advance(0.1f, true));
            Assert.IsFalse(reveal.Advance(0.1f, true));
            Assert.IsTrue(reveal.Advance(0.1f, false));
        }

        // Effects that never settle cannot hold the result back beyond the cap.
        [Test]
        public void Advance_BusyPastTheCap_RevealsAnyway()
        {
            var reveal = new ResultReveal();
            reveal.Begin(0.5f);

            Assert.IsFalse(reveal.Advance(0.3f, true));
            Assert.IsTrue(reveal.Advance(0.3f, true));
        }

        [Test]
        public void Advance_AfterReveal_ReportsOnlyOnce()
        {
            var reveal = new ResultReveal();
            reveal.Begin(0.5f);
            reveal.Advance(0.1f, false);

            Assert.IsFalse(reveal.Advance(0.1f, false));
        }

        [Test]
        public void Advance_ZeroCap_RevealsAtOnceEvenWhenBusy()
        {
            var reveal = new ResultReveal();
            reveal.Begin(0f);

            Assert.IsTrue(reveal.Advance(0f, true));
        }

        [Test]
        public void Clear_PendingReveal_NeverReveals()
        {
            var reveal = new ResultReveal();
            reveal.Begin(0.5f);

            reveal.Clear();

            Assert.IsFalse(reveal.IsPending);
            Assert.IsFalse(reveal.Advance(1f, false));
        }

        [Test]
        public void Advance_NeverBegun_NeverReveals()
        {
            Assert.IsFalse(new ResultReveal().Advance(1f, false));
        }
    }
}
