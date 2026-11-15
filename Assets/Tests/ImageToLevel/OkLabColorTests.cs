using LoopBlast.ImageToLevel;
using NUnit.Framework;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class OkLabColorTests
    {
        [Test]
        public void DistanceSquared_IsSumOfSquares()
        {
            Assert.AreEqual(9 + 16 + 144, new OkLabColor(1, 2, 3).DistanceSquared(new OkLabColor(4, 6, 15)));
        }

        [Test]
        public void Distance_IsInOkLabUnits()
        {
            Assert.AreEqual(0.5, new OkLabColor(0, 0, 0).Distance(new OkLabColor(3000, 4000, 0)), 1e-12);
        }

        [Test]
        public void ThresholdSquared_MatchesDistanceSquared()
        {
            Assert.AreEqual(800L * 800L, OkLabColor.ThresholdSquared(0.08));
        }

        [Test]
        public void Equals_SameComponents_True()
        {
            Assert.AreEqual(new OkLabColor(1, 2, 3), new OkLabColor(1, 2, 3));
            Assert.AreNotEqual(new OkLabColor(1, 2, 3), new OkLabColor(1, 2, 4));
        }
    }
}
