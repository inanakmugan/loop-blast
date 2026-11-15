using System;
using LoopBlast.ImageToLevel;
using NUnit.Framework;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class DeterministicMathTests
    {
        [TestCase(0.0, 0.0)]
        [TestCase(1.0, 1.0)]
        [TestCase(8.0, 2.0)]
        [TestCase(27.0, 3.0)]
        [TestCase(0.125, 0.5)]
        [TestCase(-64.0, -4.0)]
        [TestCase(1e-6, 0.01)]
        public void Cbrt_KnownCubes_ReturnsExactRoot(double x, double expected)
        {
            Assert.AreEqual(expected, DeterministicMath.Cbrt(x), 1e-12);
        }

        [Test]
        public void Cbrt_ManyValues_CubesBack()
        {
            for (var i = 1; i < 2000; i++)
            {
                var x = i / 997.0;
                var y = DeterministicMath.Cbrt(x);
                Assert.AreEqual(x, y * y * y, 1e-12 * Math.Max(1, x), "x = " + x);
            }
        }

        [TestCase(32.0, 2.0)]
        [TestCase(1.0, 1.0)]
        [TestCase(1.0 / 32, 0.5)]
        [TestCase(243.0, 3.0)]
        public void FifthRoot_KnownPowers_ReturnsExactRoot(double x, double expected)
        {
            Assert.AreEqual(expected, DeterministicMath.FifthRoot(x), 1e-12);
        }

        [Test]
        public void FifthRoot_Negative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicMath.FifthRoot(-1));
        }

        [Test]
        public void Pow24_MatchesDefinition()
        {
            for (var i = 0; i <= 100; i++)
            {
                var x = i / 100.0;
                Assert.AreEqual(Math.Pow(x, 2.4), DeterministicMath.Pow24(x), 1e-12, "x = " + x);
            }
        }

        [TestCase(2.5, 3)]
        [TestCase(2.49, 2)]
        [TestCase(-2.5, -2)]
        public void RoundToLong_RoundsHalfUp(double x, long expected)
        {
            Assert.AreEqual(expected, DeterministicMath.RoundToLong(x));
        }

        [TestCase(7, 2, 4)]
        [TestCase(-7, 2, -4)]
        [TestCase(5, 3, 2)]
        [TestCase(-5, 3, -2)]
        public void DivideRounded_RoundsHalfAwayFromZero(long dividend, long divisor, long expected)
        {
            Assert.AreEqual(expected, DeterministicMath.DivideRounded(dividend, divisor));
        }
    }
}
