using System;
using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class ColorIdTests
    {
        [Test]
        public void Equality_SameValue_AreEqual()
        {
            var a = new ColorId(2);
            var b = new ColorId(2);

            Assert.IsTrue(a == b);
            Assert.IsTrue(a.Equals((object)b));
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        }

        [Test]
        public void Equality_DifferentValue_AreNotEqual()
        {
            var a = new ColorId(0);
            var b = new ColorId(1);

            Assert.IsTrue(a != b);
            Assert.IsFalse(a.Equals(b));
        }

        [Test]
        public void Constructor_NegativeValue_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ColorId(-1));
        }

        [Test]
        public void ToString_FormatsWithColorPrefix()
        {
            var color = new ColorId(3);

            var text = color.ToString();

            Assert.AreEqual("Color3", text);
        }
    }
}
