using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class UiMotionTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void OutBack_Ends_ZeroAndOne()
        {
            Assert.AreEqual(0f, UiMotion.OutBack(0f, 1.4f), Tolerance);
            Assert.AreEqual(1f, UiMotion.OutBack(1f, 1.4f), Tolerance);
        }

        [Test]
        public void OutBack_WithOvershoot_PassesOne()
        {
            var peak = 0f;
            for (var i = 0; i <= 100; i++)
            {
                peak = System.Math.Max(peak, UiMotion.OutBack(i / 100f, 1.4f));
            }

            Assert.Greater(peak, 1f);
        }

        [Test]
        public void OutBack_NoOvershoot_NeverPassesOne()
        {
            for (var i = 0; i <= 100; i++)
            {
                Assert.LessOrEqual(UiMotion.OutBack(i / 100f, 0f), 1f + Tolerance);
            }
        }

        [Test]
        public void Pulse_StartAndPeak()
        {
            Assert.AreEqual(1f, UiMotion.Pulse(0f, 0.9f, 1.08f), Tolerance);
            Assert.AreEqual(1.08f, UiMotion.Pulse(0.45f, 0.9f, 1.08f), Tolerance);
            Assert.AreEqual(1f, UiMotion.Pulse(0.9f, 0.9f, 1.08f), Tolerance);
        }

        [Test]
        public void MapScroll_Move_ClampedToBounds()
        {
            var scroll = new MapScroll(0f, 10f, 6f);

            scroll.Move(-3f);
            Assert.AreEqual(0f, scroll.Position);
            scroll.Move(25f);
            Assert.AreEqual(10f, scroll.Position);
        }

        [Test]
        public void MapScroll_Release_CoastsThenStops()
        {
            var scroll = new MapScroll(0f, 100f, 6f);
            scroll.JumpTo(50f);

            scroll.Release(10f);
            scroll.Advance(0.1f);

            Assert.Greater(scroll.Position, 50f);
            for (var i = 0; i < 200 && scroll.IsCoasting; i++)
            {
                scroll.Advance(0.1f);
            }

            Assert.IsFalse(scroll.IsCoasting, "the inertia decays to a stop");
        }

        [Test]
        public void MapScroll_CoastIntoLimit_StopsThere()
        {
            var scroll = new MapScroll(0f, 10f, 1f);
            scroll.JumpTo(9f);

            scroll.Release(100f);
            scroll.Advance(0.1f);

            Assert.AreEqual(10f, scroll.Position);
            Assert.IsFalse(scroll.IsCoasting);
        }

        [Test]
        public void MapScroll_SetBounds_KeepsPositionInside()
        {
            var scroll = new MapScroll(0f, 100f, 6f);
            scroll.JumpTo(80f);

            scroll.SetBounds(0f, 40f);

            Assert.AreEqual(40f, scroll.Position);
        }

        // Module 46 follow-up: a list of whole rows settles on the nearest row at rest, within the limits.
        [Test]
        public void MapScroll_SnapTarget_NearestWholeRowClamped()
        {
            var scroll = new MapScroll(0f, 10f, 6f);

            scroll.JumpTo(4.4f);
            Assert.AreEqual(3f, scroll.SnapTarget(3f), 1e-4f, "1.47 rows rounds to one");
            scroll.JumpTo(4.6f);
            Assert.AreEqual(6f, scroll.SnapTarget(3f), 1e-4f, "1.53 rows rounds to two");
            scroll.JumpTo(4.4f);
            Assert.AreEqual(4f, scroll.SnapTarget(4f), 1e-4f);
            scroll.JumpTo(10f);
            Assert.AreEqual(10f, scroll.SnapTarget(6f), 1e-4f, "two rows of 6 is past the limit");
            Assert.AreEqual(10f, scroll.SnapTarget(0f), "no pitch keeps the position");
        }

        [Test]
        public void MapScroll_SettleTo_EasesOntoTheRow_NotWhileCoasting()
        {
            var scroll = new MapScroll(0f, 30f, 6f);
            scroll.JumpTo(4f);
            scroll.Release(5f);
            scroll.SettleTo(3f, 0.1f);
            Assert.AreEqual(4f, scroll.Position, "a coast is not settled");

            scroll.JumpTo(4f);
            scroll.SettleTo(3f, 0.1f);
            Assert.Less(scroll.Position, 4f);
            Assert.Greater(scroll.Position, 3f);
            for (var i = 0; i < 200; i++)
            {
                scroll.SettleTo(3f, 0.1f);
            }

            Assert.AreEqual(3f, scroll.Position, "lands exactly on the row");
        }
    }
}
