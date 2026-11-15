using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    /// <summary>Background removal on pixels, and the cells' foreground from pixel coverage.</summary>
    public sealed class BackgroundRemovalTests
    {
        [Test]
        public void Remove_TransparentImage_OpaquePixelsAreForeground()
        {
            var image = SyntheticImage.Transparent(10, 10).Rect(2, 2, 6, 6, Red).Build();

            var (_, pixels) = PixelsOf(image);

            Assert.AreEqual(BackgroundMode.Transparency, pixels.Mode);
            Assert.AreEqual(36, pixels.ForegroundCount);
            Assert.IsTrue(pixels.IsForeground(2, 2));
            Assert.IsFalse(pixels.IsForeground(1, 1));
        }

        [Test]
        public void Remove_SubjectOnWhite_FloodRemovesTheBackground()
        {
            var image = SyntheticImage.Solid(10, 10, White).Rect(3, 3, 4, 4, Blue).Build();

            var (_, pixels) = PixelsOf(image);

            Assert.AreEqual(BackgroundMode.Flood, pixels.Mode);
            Assert.AreEqual(16, pixels.ForegroundCount);
            Assert.AreEqual(1000, pixels.EdgeDominancePerMille);
            Assert.AreEqual(ColorSpace.ToOkLab(White), pixels.DominantEdgeColor);
        }

        [Test]
        public void Remove_EnclosedWhite_IsKept()
        {
            // A white hole inside a blue ring cannot be reached from the edge.
            var image = SyntheticImage.Solid(10, 10, White).Rect(2, 2, 6, 6, Blue).Rect(4, 4, 2, 2, White).Build();

            var (_, pixels) = PixelsOf(image);

            Assert.AreEqual(36, pixels.ForegroundCount);
            Assert.IsTrue(pixels.IsForeground(4, 4));
        }

        [Test]
        public void Remove_GradientTowardSubject_DoesNotCreepIn()
        {
            // A bar of greys on white, each column 12 darker: every neighbour pair is within tolerance, but only the
            // first column is within tolerance of the white edge colour, so the fill stops there.
            var builder = SyntheticImage.Solid(12, 12, White);
            for (var i = 0; i < 6; i++)
            {
                var v = (byte)(243 - i * 12);
                builder.Rect(3 + i, 3, 1, 6, ColorSpace.FormatHex(v, v, v));
            }

            var (_, pixels) = PixelsOf(builder.Build());

            Assert.IsFalse(pixels.IsForeground(3, 5));
            Assert.IsTrue(pixels.IsForeground(4, 5));
            Assert.IsTrue(pixels.IsForeground(8, 5));
        }

        [Test]
        public void Remove_OffColourPixels_AreCountedOnlyWhenNotTheBackgroundsColour()
        {
            // The cream block is removed with the white background (within the flood tolerance) but is off-colour; the
            // plain white around the blue block is not.
            var image = SyntheticImage.Solid(12, 12, White).Rect(2, 2, 8, 4, Blue).Rect(2, 6, 8, 4, "#FFF6E6").Build();

            var (_, pixels) = PixelsOf(image);

            Assert.AreEqual(32, pixels.ForegroundCount);
            Assert.AreEqual(32, pixels.OffColourRemovedCount);
            Assert.AreEqual(0, PixelsOf(SyntheticImage.Solid(12, 12, White).Rect(2, 2, 8, 4, Blue).Build()).Pixels.OffColourRemovedCount);
        }

        [Test]
        public void Remove_StripedBorder_LowEdgeDominance()
        {
            var (_, pixels) = PixelsOf(new SyntheticImage(10, 10).Checker(1, Red, Blue).Build());

            Assert.AreEqual(500, pixels.EdgeDominancePerMille);
        }

        [Test]
        public void Remove_Disabled_KeepsEveryOpaquePixel()
        {
            var image = SyntheticImage.Solid(10, 10, White).Rect(3, 3, 4, 4, Blue).Build();

            var (_, pixels) = PixelsOf(image, removeBackground: false);

            Assert.AreEqual(BackgroundMode.Off, pixels.Mode);
            Assert.AreEqual(100, pixels.ForegroundCount);
        }

        [Test]
        public void ToCells_CoverageThreshold_DecidesTheCell()
        {
            // 4x4 pixels per cell. Cell (0,0) is 8/16 covered, cell (1,0) 7/16.
            var image = SyntheticImage.Transparent(8, 4).Rect(0, 0, 4, 2, Red).Rect(4, 0, 4, 1, Red).Rect(4, 1, 3, 1, Red).Build();
            var (_, pixels) = PixelsOf(image);

            var cells = BackgroundRemoval.ToCells(pixels, 2, 1, 500);

            Assert.IsTrue(cells.IsForeground(0, 0));
            Assert.IsFalse(cells.IsForeground(1, 0));
            Assert.AreEqual(1, cells.ForegroundCount);
            Assert.IsFalse(cells.IsFlooded(1, 0), "Only flood mode has flooded cells.");
        }

        [Test]
        public void ToCells_FloodMode_BackgroundCellsAreFlooded()
        {
            var (_, pixels) = PixelsOf(SyntheticImage.Solid(8, 8, White).Rect(2, 2, 4, 4, Blue).Build());

            var cells = BackgroundRemoval.ToCells(pixels, 4, 4, 500);

            Assert.IsTrue(cells.IsFlooded(0, 0));
            Assert.IsFalse(cells.IsFlooded(1, 1));
            Assert.AreEqual(4, cells.ForegroundCount);
        }

        [Test]
        public void PixelColors_IndexesDistinctOpaqueColours()
        {
            var image = SyntheticImage.Transparent(3, 1).Pixel(0, 0, Red).Pixel(2, 0, Red).Build();

            var colors = PixelColors.Build(image, AlphaMask.Compute(image, 128));

            Assert.AreEqual(1, colors.Count);
            Assert.AreEqual(0, colors.IndexAt(2, 0));
            Assert.AreEqual(PixelColors.None, colors.IndexAt(1, 0));
            Assert.AreEqual(ColorSpace.ToOkLab(Red), colors.Lab(0));
        }
    }
}
