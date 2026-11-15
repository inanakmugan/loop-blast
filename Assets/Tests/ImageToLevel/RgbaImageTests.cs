using System;
using LoopBlast.ImageToLevel;
using NUnit.Framework;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class RgbaImageTests
    {
        [Test]
        public void Constructor_WrongLength_Throws()
        {
            Assert.Throws<ArgumentException>(() => new RgbaImage(2, 2, new byte[15]));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RgbaImage(0, 2, new byte[0]));
        }

        [Test]
        public void Constructor_CopiesBytes()
        {
            var bytes = new byte[] { 1, 2, 3, 4 };
            var image = new RgbaImage(1, 1, bytes);
            bytes[0] = 99;
            Assert.AreEqual(1, image.R(0, 0));
        }

        [Test]
        public void Accessors_RowZeroIsTop()
        {
            var image = SyntheticImage.Transparent(2, 2).Pixel(1, 0, "#102030", 40).Build();
            Assert.AreEqual(0x10, image.R(1, 0));
            Assert.AreEqual(0x20, image.G(1, 0));
            Assert.AreEqual(0x30, image.B(1, 0));
            Assert.AreEqual(40, image.A(1, 0));
            Assert.AreEqual(0, image.A(1, 1));
        }

        [Test]
        public void Crop_TakesTheRectangle()
        {
            var image = SyntheticImage.Solid(4, 3, "#000000").Pixel(2, 1, "#FF0000").Build();
            var cropped = image.Crop(1, 1, 2, 2);
            Assert.AreEqual(2, cropped.Width);
            Assert.AreEqual(255, cropped.R(1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => image.Crop(3, 0, 2, 1));
        }

        [Test]
        public void ContentEquals_ComparesBytes()
        {
            var a = SyntheticImage.Solid(2, 2, "#FF0000").Build();
            Assert.IsTrue(a.ContentEquals(SyntheticImage.Solid(2, 2, "#FF0000").Build()));
            Assert.IsFalse(a.ContentEquals(SyntheticImage.Solid(2, 2, "#FF0001").Build()));
        }
    }
}
