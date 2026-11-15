using System;
using LoopBlast.ImageToLevel;
using NUnit.Framework;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class ColorSpaceTests
    {
        [Test]
        public void ToLinear_Ends_AreZeroAndMax()
        {
            Assert.AreEqual(0, ColorSpace.ToLinear(0));
            Assert.AreEqual(ColorSpace.LinearMax, ColorSpace.ToLinear(255));
        }

        [Test]
        public void ToLinear_MidGrey_IsAboutOneFifth()
        {
            // sRGB 128 is about 21.6% linear light.
            Assert.AreEqual(0.2158, ColorSpace.ToLinear(128) / (double)ColorSpace.LinearMax, 0.0005);
        }

        [Test]
        public void ToLinear_RisesStrictly()
        {
            for (var i = 1; i < 256; i++)
            {
                Assert.Greater(ColorSpace.ToLinear((byte)i), ColorSpace.ToLinear((byte)(i - 1)));
            }
        }

        [Test]
        public void ToSrgb_RoundTripsEveryByte()
        {
            for (var i = 0; i < 256; i++)
            {
                Assert.AreEqual(i, ColorSpace.ToSrgb(ColorSpace.ToLinear((byte)i)));
            }
        }

        [Test]
        public void ToSrgb_HalfLinear_Is188()
        {
            // The linear-light mean of black and white is sRGB 188, not 128.
            Assert.AreEqual(188, ColorSpace.ToSrgb(ColorSpace.LinearMax / 2));
        }

        // Reference values from Björn Ottosson's OKLab definition.
        [TestCase("#FFFFFF", 1.0, 0.0, 0.0)]
        [TestCase("#000000", 0.0, 0.0, 0.0)]
        [TestCase("#FF0000", 0.6279, 0.2249, 0.1258)]
        [TestCase("#00FF00", 0.8664, -0.2339, 0.1795)]
        [TestCase("#0000FF", 0.4520, -0.0325, -0.3115)]
        public void ToOkLab_PrimaryColours_MatchReference(string hex, double l, double a, double b)
        {
            var lab = ColorSpace.ToOkLab(hex);
            Assert.AreEqual(l, lab.L / (double)OkLabColor.Scale, 0.0002);
            Assert.AreEqual(a, lab.A / (double)OkLabColor.Scale, 0.0002);
            Assert.AreEqual(b, lab.B / (double)OkLabColor.Scale, 0.0002);
        }

        [Test]
        public void ParseHex_Invalid_Throws()
        {
            Assert.Throws<FormatException>(() => ColorSpace.ParseHex("red", out _, out _, out _));
            Assert.IsFalse(ColorSpace.TryParseHex("#12345", out _, out _, out _));
        }

        [Test]
        public void FormatHex_UpperCase()
        {
            Assert.AreEqual("#0AFF10", ColorSpace.FormatHex(10, 255, 16));
        }
    }
}
