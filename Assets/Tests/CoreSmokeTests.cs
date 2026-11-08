using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class CoreSmokeTests
    {
        // L7: the hash is a fixed function of X and Y, the same in every process (HashCode.Combine is seeded per process).
        [Test]
        public void Coord_GetHashCode_FixedFunctionOfXAndY()
        {
            Assert.AreEqual((3 * 397) ^ 5, new Coord(3, 5).GetHashCode());
            Assert.AreEqual(0, Coord.Zero.GetHashCode());
            Assert.AreEqual((-2 * 397) ^ 7, new Coord(-2, 7).GetHashCode());
        }

        [Test]
        public void Coord_Equality_ComparesByValue()
        {
            var a = new Coord(3, 4);
            var b = new Coord(3, 4);
            var c = new Coord(4, 3);

            Assert.IsTrue(a == b);
            Assert.IsTrue(a.Equals(b));
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.IsTrue(a != c);
            Assert.AreEqual(new Coord(0, 0), Coord.Zero);
        }

        [Test]
        public void Coord_Offset_AddsDeltas()
        {
            var start = new Coord(2, 5);

            var moved = start.Offset(3, -7);

            Assert.AreEqual(new Coord(5, -2), moved);
            Assert.AreEqual(new Coord(2, 5), start);
        }

        [Test]
        public void Coord_ToString_FormatsAsTuple()
        {
            var coord = new Coord(-1, 12);

            var text = coord.ToString();

            Assert.AreEqual("(-1, 12)", text);
        }
    }
}
