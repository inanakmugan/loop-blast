using System;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class EffectPoolTests
    {
        [Test]
        public void TryTake_UpToCapacity_HandsOutEverySlotOnce()
        {
            var pool = new EffectPool(3);

            Assert.IsTrue(pool.TryTake(out var a));
            Assert.IsTrue(pool.TryTake(out var b));
            Assert.IsTrue(pool.TryTake(out var c));

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, new[] { a, b, c });
            Assert.AreEqual(3, pool.ActiveCount);
        }

        // D52: an exhausted pool skips the effect; it never grows.
        [Test]
        public void TryTake_Exhausted_FailsAndDoesNotGrow()
        {
            var pool = new EffectPool(1);
            pool.TryTake(out _);

            Assert.IsFalse(pool.TryTake(out var index));
            Assert.AreEqual(-1, index);
            Assert.AreEqual(1, pool.Capacity);
        }

        [Test]
        public void Return_ThenTryTake_ReusesTheSlot()
        {
            var pool = new EffectPool(1);
            pool.TryTake(out var first);

            Assert.IsTrue(pool.Return(first));
            Assert.IsTrue(pool.TryTake(out var second));
            Assert.AreEqual(first, second);
        }

        [Test]
        public void Return_Twice_SecondIsRefused()
        {
            var pool = new EffectPool(2);
            pool.TryTake(out var index);
            pool.Return(index);

            Assert.IsFalse(pool.Return(index));
            Assert.AreEqual(0, pool.ActiveCount);
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void Return_OutOfRange_IsRefused(int index)
        {
            Assert.IsFalse(new EffectPool(2).Return(index));
        }

        [Test]
        public void Clear_WithSlotsInUse_FreesThemAll()
        {
            var pool = new EffectPool(2);
            pool.TryTake(out _);
            pool.TryTake(out _);

            pool.Clear();

            Assert.AreEqual(0, pool.ActiveCount);
            Assert.IsFalse(pool.IsActive(0));
            Assert.IsTrue(pool.TryTake(out var index));
            Assert.AreEqual(0, index);
        }

        [Test]
        public void Constructor_NegativeCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new EffectPool(-1));
        }
    }
}
