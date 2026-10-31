using LoopBlast.EditorTools.Art;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class SpriteProcessingTests
    {
        private const int Floor = 8;
        private const int Shape = 128;

        // A transparent canvas; shapes are drawn with Fill and Stripes.
        private static RgbaImage Canvas(int width, int height) => RgbaImage.Blank(width, height);

        private static void Fill(RgbaImage image, int x, int y, int width, int height, byte luminance = 255, byte alpha = 255)
        {
            for (var py = y; py < y + height; py++)
            {
                for (var px = x; px < x + width; px++)
                {
                    image.Set(px, py, luminance, luminance, luminance, alpha);
                }
            }
        }

        // Opaque vertical stripes: dark for the first half of every period, light for the rest.
        private static RgbaImage Stripes(int width, int height, int period)
        {
            var image = Canvas(width, height);
            for (var x = 0; x < width; x++)
            {
                Fill(image, x, 0, 1, height, x % period < period / 2 ? (byte)40 : (byte)220);
            }

            return image;
        }

        [Test]
        public void Clean_SmallSeparateIsland_IsRemovedAndMainShapeKept()
        {
            var image = Canvas(40, 40);
            Fill(image, 5, 5, 20, 20);
            Fill(image, 35, 35, 1, 1);

            var cleaned = SpriteProcessing.Clean(image, Floor, 0.01);

            Assert.AreEqual(0, cleaned.Alpha(35, 35));
            Assert.AreEqual(255, cleaned.Alpha(5, 5));
            Assert.AreEqual(255, cleaned.Alpha(24, 24));
        }

        [Test]
        public void Clean_IslandLargerThanFraction_IsKept()
        {
            var image = Canvas(40, 40);
            Fill(image, 5, 5, 20, 20);
            Fill(image, 30, 30, 4, 4);

            var cleaned = SpriteProcessing.Clean(image, Floor, 0.002);

            Assert.AreEqual(255, cleaned.Alpha(31, 31));
        }

        [Test]
        public void Clean_AlphaBelowFloor_BecomesTransparent()
        {
            var image = Canvas(10, 10);
            Fill(image, 0, 0, 10, 10, 255, 4);
            Fill(image, 2, 2, 5, 5);

            var cleaned = SpriteProcessing.Clean(image, Floor, 0.002);

            Assert.AreEqual(0, cleaned.Alpha(0, 0));
            Assert.AreEqual(255, cleaned.Alpha(3, 3));
        }

        [Test]
        public void Trim_ShapeInsideCanvas_CutsToItsAlphaBounds()
        {
            var image = Canvas(30, 20);
            Fill(image, 4, 6, 10, 7);

            var bounds = SpriteProcessing.AlphaBounds(image, Shape);
            var trimmed = SpriteProcessing.Trim(image, Shape);

            Assert.AreEqual(new PixelRect(4, 6, 10, 7), bounds);
            Assert.AreEqual(10, trimmed.Width);
            Assert.AreEqual(7, trimmed.Height);
            Assert.AreEqual(255, trimmed.Alpha(0, 0));
        }

        [TestCase(20)]
        [TestCase(37)]
        public void MeasurePeriod_StripedImage_ReturnsStripePeriodNotAMultiple(int period)
        {
            var image = Stripes(period * 9, 12, period);

            var measured = SpriteProcessing.MeasurePeriod(image, 0, image.Width, 0, image.Height, 8, 0.9);

            Assert.AreEqual(period, measured);
        }

        [Test]
        public void MeasurePeriod_FlatImage_ReturnsZero()
        {
            var image = Canvas(200, 10);
            Fill(image, 0, 0, 200, 10, 128);

            Assert.AreEqual(0, SpriteProcessing.MeasurePeriod(image, 0, 200, 0, 10, 8, 0.9));
        }

        [Test]
        public void WholePeriods_StraightColumns_CentresWholePeriods()
        {
            var rect = SpriteProcessing.WholePeriods(10, 109, 3, 20, 30);

            Assert.AreEqual(new PixelRect(15, 3, 90, 20), rect);
        }

        [Test]
        public void MeasureBand_ThinnerEnds_ReportsOnlyFullThicknessColumns()
        {
            var image = Canvas(100, 30);
            Fill(image, 10, 5, 80, 20);
            Fill(image, 2, 10, 8, 10);
            Fill(image, 90, 10, 8, 10);

            var band = SpriteProcessing.MeasureBand(image, Shape, 1);

            Assert.AreEqual(5, band.Top);
            Assert.AreEqual(20, band.Thickness);
            Assert.AreEqual(10, band.FirstFullColumn);
            Assert.AreEqual(89, band.LastFullColumn);
        }

        [Test]
        public void LuminancePercentile_MedianAndTop_ReadFromOpaquePixels()
        {
            var image = Canvas(10, 10);
            Fill(image, 0, 0, 10, 6, 100);
            Fill(image, 0, 6, 10, 3, 180);
            Fill(image, 0, 9, 10, 1, 250);

            Assert.AreEqual(100, SpriteProcessing.LuminancePercentile(image, Shape, 0.5));
            Assert.AreEqual(250, SpriteProcessing.LuminancePercentile(image, Shape, 0.99));
        }

        [Test]
        public void OpaqueWidthFraction_BodyOnCanvas_IsItsShareOfTheWidth()
        {
            var image = Canvas(100, 100);
            Fill(image, 10, 20, 80, 50);

            Assert.AreEqual(0.8, SpriteProcessing.OpaqueWidthFraction(image, Shape), 1e-9);
        }

        [Test]
        public void Resample_HalfSize_AveragesPremultipliedWithoutDarkFringe()
        {
            var image = Canvas(2, 2);
            image.Set(0, 0, 255, 0, 0, 255);

            var resampled = SpriteProcessing.Resample(image, 1, 1);

            Assert.AreEqual(255, resampled.Pixels[0]);
            Assert.AreEqual(64, resampled.Pixels[3]);
        }

        [Test]
        public void FirstWiderColumn_HeadOnNeck_ReturnsWhereItWidens()
        {
            var image = Canvas(50, 30);
            Fill(image, 0, 10, 30, 10);
            Fill(image, 30, 5, 20, 20);

            Assert.AreEqual(30, SpriteProcessing.FirstWiderColumn(image, 10, 0.05, Shape));
        }

        [Test]
        public void PackTinted_FaceEdgeAndHighlight_ShadeAndMaskWhereExpected()
        {
            // 60 face pixels at 160, 20 edge pixels at 80, 20 highlight pixels at 250; alpha kept.
            var image = Canvas(10, 10);
            Fill(image, 0, 0, 10, 6, 160);
            Fill(image, 0, 6, 10, 2, 80);
            Fill(image, 0, 8, 10, 2, 250, 200);

            var packed = SpriteProcessing.PackTinted(image, Shape, 1.0, 0.99, 0.5);

            var face = (0 * 10 + 0) * RgbaImage.BytesPerPixel;
            var edge = (6 * 10 + 0) * RgbaImage.BytesPerPixel;
            var highlight = (8 * 10 + 0) * RgbaImage.BytesPerPixel;
            Assert.AreEqual(255, packed.Pixels[face], "A face shows the full Colour.");
            Assert.AreEqual(0, packed.Pixels[face + 1], "A face has no gloss.");
            Assert.AreEqual(128, packed.Pixels[edge], "An edge at half the face luminance is half shade.");
            Assert.AreEqual(255, packed.Pixels[highlight], "A highlight keeps the full Colour under its gloss.");
            Assert.Greater(packed.Pixels[highlight + 1], 0, "A highlight carries the gloss.");
            Assert.AreEqual(200, packed.Pixels[highlight + 3]);
        }

        [Test]
        public void DarkComponentBounds_HoleInsideLightRing_IgnoresDarkOutside()
        {
            var image = Canvas(40, 40);
            Fill(image, 0, 0, 40, 40, 240);
            Fill(image, 10, 8, 16, 14, 150);
            Fill(image, 14, 12, 8, 6, 20);
            Fill(image, 0, 36, 40, 4, 150);

            var hole = SpriteProcessing.DarkComponentBounds(image, 180, Shape);

            Assert.AreEqual(new PixelRect(10, 8, 16, 14), hole);
        }
    }
}
