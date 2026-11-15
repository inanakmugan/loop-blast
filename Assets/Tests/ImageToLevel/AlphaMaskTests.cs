using System;
using LoopBlast.ImageToLevel;
using NUnit.Framework;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class AlphaMaskTests
    {
        [Test]
        public void Compute_ThresholdEdge_BelowIsBackground()
        {
            var image = SyntheticImage.Transparent(2, 1).Pixel(0, 0, "#FF0000", 127).Pixel(1, 0, "#FF0000", 128).Build();

            var mask = AlphaMask.Compute(image, 128);

            Assert.IsFalse(mask.IsOpaque(0, 0));
            Assert.IsTrue(mask.IsOpaque(1, 0));
            Assert.AreEqual(1, mask.OpaqueCount);
            Assert.IsTrue(mask.HasTransparency);
        }

        [Test]
        public void Compute_OpaqueImage_HasNoTransparency()
        {
            var mask = AlphaMask.Compute(SyntheticImage.Solid(3, 3, "#FFFFFF").Build(), 128);
            Assert.IsFalse(mask.HasTransparency);
            Assert.AreEqual(9, mask.OpaqueCount);
        }

        [Test]
        public void Compute_Bounds_EncloseOpaquePixels()
        {
            var image = SyntheticImage.Transparent(10, 8).Rect(2, 3, 4, 2, "#00FF00").Build();

            var mask = AlphaMask.Compute(image, 128);

            Assert.AreEqual((2, 3, 4, 2), (mask.BoundsX, mask.BoundsY, mask.BoundsWidth, mask.BoundsHeight));
        }

        [Test]
        public void Compute_AllTransparent_EmptyBounds()
        {
            var mask = AlphaMask.Compute(SyntheticImage.Transparent(4, 4).Build(), 128);
            Assert.AreEqual(0, mask.OpaqueCount);
            Assert.AreEqual(0, mask.BoundsWidth);
        }

        [Test]
        public void Compute_BadThreshold_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AlphaMask.Compute(SyntheticImage.Transparent(1, 1).Build(), 0));
        }
    }
}
