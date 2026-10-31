using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Hand-mode Queue scroll range (D29: the Queue scrolls when it does not fit).</summary>
    public sealed class QueueScrollTests
    {
        [Test]
        public void MaxOffset_AllRowsFit_Zero()
        {
            Assert.AreEqual(0f, QueueScroll.MaxOffset(3, 2f, 6f));
            Assert.AreEqual(0f, QueueScroll.MaxOffset(0, 2f, 6f));
        }

        [Test]
        public void MaxOffset_TooManyRows_BringsDeepestRowToBottom()
        {
            Assert.AreEqual(4f, QueueScroll.MaxOffset(6, 2f, 6f), 1e-5f);
        }

        [TestCase(-1f, 0f)]
        [TestCase(2f, 2f)]
        [TestCase(9f, 4f)]
        public void Clamp_KeepsOffsetInRange(float offset, float expected)
        {
            Assert.AreEqual(expected, QueueScroll.Clamp(offset, 4f), 1e-5f);
        }

        [Test]
        public void Clamp_NegativeMax_Zero()
        {
            Assert.AreEqual(0f, QueueScroll.Clamp(3f, -1f));
        }

        [Test]
        public void IsVisible_EdgesInclusive()
        {
            Assert.IsTrue(QueueScroll.IsVisible(-5f, -5f, -12f));
            Assert.IsTrue(QueueScroll.IsVisible(-12f, -5f, -12f));
            Assert.IsFalse(QueueScroll.IsVisible(-4f, -5f, -12f));
            Assert.IsFalse(QueueScroll.IsVisible(-13f, -5f, -12f));
        }

        // With the shipped layout (Queue Bots 2.25 since the Module 21 restyle), a 3-row Queue fits and a 4-row one scrolls.
        [Test]
        public void MaxOffset_ShippedLayout_ThreeRowsFitFourScroll()
        {
            var span = Layout.HandQueueFrontRowY - Layout.HandQueueBottomY;

            Assert.AreEqual(0f, QueueScroll.MaxOffset(3, Layout.QueueRowPitch, span));
            Assert.Greater(QueueScroll.MaxOffset(4, Layout.QueueRowPitch, span), 0f);
        }
    }
}
