using LoopBlast.ImageToLevel;
using NUnit.Framework;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class ResamplerTests
    {
        private static CellImage Resample(RgbaImage image, int width, int height) =>
            Resampler.Resample(image, AlphaMask.Compute(image, ImageToLevelSettings.DefaultAlphaThreshold), width, height);

        [Test]
        public void Resample_IntegerDownscale_EachCellIsItsBlock()
        {
            var image = SyntheticImage.Solid(4, 4, "#FF0000").Rect(2, 0, 2, 2, "#0000FF").Build();

            var cells = Resample(image, 2, 2);

            Assert.AreEqual(((byte)255, (byte)0, (byte)0), cells.Srgb(0, 0));
            Assert.AreEqual(((byte)0, (byte)0, (byte)255), cells.Srgb(1, 0));
            Assert.AreEqual(1000, cells.CoveragePerMille(1, 1));
        }

        [Test]
        public void Resample_BlackAndWhiteChecker_AveragesInLinearLight()
        {
            // The mean of black and white in linear light is sRGB 188; an sRGB average would give 128.
            var image = new SyntheticImage(2, 2).Checker(1, "#000000", "#FFFFFF").Build();

            var cells = Resample(image, 1, 1);

            Assert.AreEqual(188, cells.Srgb(0, 0).R);
        }

        [Test]
        public void Resample_ThreePixelsToTwoCells_SplitsTheMiddlePixel()
        {
            // Cell 0 covers pixel 0 and half of pixel 1; cell 1 covers the other half and pixel 2.
            var image = SyntheticImage.Solid(3, 1, "#000000").Pixel(1, 0, "#FFFFFF").Build();

            var cells = Resample(image, 2, 1);

            Assert.AreEqual(ColorSpace.LinearMax / 3, cells.LinearR(0, 0), 1);
            Assert.AreEqual(cells.LinearR(0, 0), cells.LinearR(1, 0));
        }

        [Test]
        public void Resample_Upscale_RepeatsPixels()
        {
            var image = SyntheticImage.Solid(2, 1, "#FF0000").Pixel(1, 0, "#00FF00").Build();

            var cells = Resample(image, 4, 1);

            Assert.AreEqual(255, cells.Srgb(1, 0).R);
            Assert.AreEqual(255, cells.Srgb(2, 0).G);
        }

        [Test]
        public void Resample_HalfTransparentCell_HasHalfCoverageAndOpaqueColour()
        {
            var image = SyntheticImage.Transparent(2, 2).Rect(0, 0, 2, 1, "#FF0000").Build();

            var cells = Resample(image, 1, 1);

            Assert.AreEqual(500, cells.CoveragePerMille(0, 0));
            Assert.AreEqual(((byte)255, (byte)0, (byte)0), cells.Srgb(0, 0));
        }

        [Test]
        public void BoardSize_Landscape_ShortSideFollowsAspect()
        {
            var size = BoardSize.For(300, 200, ImageToLevelTestSupport.Options(longSide: 21), ImageToLevelSettings.Default);
            Assert.AreEqual((21, 14), (size.Width, size.Height));
        }

        [Test]
        public void BoardSize_Portrait_LongSideIsHeight()
        {
            var size = BoardSize.For(100, 200, ImageToLevelTestSupport.Options(longSide: 30), ImageToLevelSettings.Default);
            Assert.AreEqual((15, 30), (size.Width, size.Height));
            Assert.AreEqual(0, size.AspectErrorPerMille);
        }

        [Test]
        public void BoardSize_VeryWide_ClampsShortSideAndReportsError()
        {
            var size = BoardSize.For(1000, 100, ImageToLevelTestSupport.Options(longSide: 20), ImageToLevelSettings.Default);
            Assert.AreEqual((20, 10), (size.Width, size.Height));
            Assert.AreEqual(800, size.AspectErrorPerMille);
        }

        [Test]
        public void BoardSize_Override_UsesBothSides()
        {
            var options = new ConversionOptions(20, 3, 3, TargetTier.Normal, overrideSize: true, width: 12, height: 33);
            var size = BoardSize.For(100, 100, options, ImageToLevelSettings.Default);
            Assert.AreEqual((12, 33), (size.Width, size.Height));
        }

        [Test]
        public void Thumbnail_LargeImage_LongSideIsTheLimit()
        {
            var thumb = Resampler.Thumbnail(SyntheticImage.Solid(400, 200, "#123456").Build(), 128, 128);
            Assert.AreEqual((128, 64), (thumb.Width, thumb.Height));
            Assert.AreEqual(0x12, thumb.R(5, 5));
            Assert.AreEqual(255, thumb.A(5, 5));
        }

        [Test]
        public void Thumbnail_SmallImage_NotEnlarged()
        {
            var thumb = Resampler.Thumbnail(SyntheticImage.Solid(20, 10, "#123456").Build(), 128, 128);
            Assert.AreEqual((20, 10), (thumb.Width, thumb.Height));
        }
    }
}
