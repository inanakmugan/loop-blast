using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class CoreSmokeTests
    {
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
