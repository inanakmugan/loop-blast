using System;
using System.Collections.Generic;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class PaletteClusteringTests
    {
        private static RgbaImage ThreeColours() => SyntheticImage.Solid(12, 12, Red)
            .Rect(0, 0, 12, 3, Yellow)
            .Rect(0, 9, 12, 3, Blue)
            .Build();

        private static List<OkLabColor> Points(RgbaImage image, int limit = int.MaxValue)
        {
            var (colors, pixels) = PixelsOf(image, removeBackground: false);
            return PaletteClustering.Sample(colors, pixels, limit);
        }

        [Test]
        public void Cluster_ThreeFlatColours_FindsThem()
        {
            var result = ClustersOf(ThreeColours(), 3);

            Assert.AreEqual(3, result.Count);
            CollectionAssert.AreEqual(new[] { 72, 36, 36 }, result.Sizes);
            Assert.AreEqual(KMeansStop.Converged, result.Stop);
            Assert.AreEqual(0, result.Error);
            Assert.AreEqual(144, result.PointCount);
        }

        [Test]
        public void Cluster_LargestFirst_ThenDarker()
        {
            var result = ClustersOf(ThreeColours(), 3);

            Assert.AreEqual(ColorSpace.ToOkLab(Red), result.Centroids[0]);
            Assert.AreEqual(ColorSpace.ToOkLab(Blue), result.Centroids[1]);
            Assert.AreEqual(ColorSpace.ToOkLab(Yellow), result.Centroids[2]);
            Assert.AreEqual(1, result.Nearest(ColorSpace.ToOkLab("#1E80E0")));
        }

        [Test]
        public void Cluster_FewerDistinctColoursThanAsked_ReturnsFewer()
        {
            var result = ClustersOf(new SyntheticImage(8, 8).Checker(2, Red, Blue).Build(), 5);

            Assert.AreEqual(5, result.RequestedCount);
            Assert.AreEqual(2, result.Count);
        }

        [Test]
        public void Cluster_SameInput_SameResult()
        {
            var image = new SyntheticImage(16, 16).Noise(7).Build();

            var a = ClustersOf(image, 5);
            var b = ClustersOf(image, 5);

            CollectionAssert.AreEqual(a.Centroids, b.Centroids);
            CollectionAssert.AreEqual(a.Sizes, b.Sizes);
            Assert.AreEqual(a.Error, b.Error);
        }

        [Test]
        public void Cluster_NoisyImage_HasExactlyKClusters()
        {
            var image = new SyntheticImage(16, 16).Noise(3).Build();

            for (var k = 3; k <= 8; k++)
            {
                Assert.AreEqual(k, ClustersOf(image, k).Count, "k = " + k);
            }
        }

        [Test]
        public void Cluster_IterationLimitOne_ReportsTheLimit()
        {
            var result = ClustersOf(new SyntheticImage(16, 16).Noise(5).Build(), 6, Settings(v => v.kMeansMaxIterations = 1));

            Assert.AreEqual(KMeansStop.IterationLimit, result.Stop);
            Assert.AreEqual(1, result.Iterations);
        }

        [Test]
        public void Cluster_MoreRestarts_NeverWorse()
        {
            var image = new SyntheticImage(16, 16).Noise(11).Build();

            var one = ClustersOf(image, 6, Settings(v => v.kMeansRestarts = 1));
            var five = ClustersOf(image, 6, Settings(v => v.kMeansRestarts = 5));

            Assert.LessOrEqual(five.Error, one.Error);
        }

        [Test]
        public void Sample_OnlyForegroundPixels()
        {
            var (colors, pixels) = PixelsOf(SyntheticImage.Transparent(6, 6).Rect(1, 1, 4, 4, Red).Build());

            var points = PaletteClustering.Sample(colors, pixels, 1000);

            Assert.AreEqual(16, points.Count);
            Assert.AreEqual(ColorSpace.ToOkLab(Red), points[0]);
        }

        [Test]
        public void Sample_AboveTheLimit_TakesEveryNthPixelInScanOrder()
        {
            // 144 pixels, limit 50: stride 3, so pixels 0, 3, 6... (48 of them).
            var points = Points(ThreeColours(), 50);

            Assert.AreEqual(48, points.Count);
            Assert.AreEqual(ColorSpace.ToOkLab(Yellow), points[0]);
            Assert.AreEqual(ColorSpace.ToOkLab(Blue), points[47]);
        }

        [Test]
        public void Cluster_NoPoints_NoClusters()
        {
            Assert.AreEqual(0, PaletteClustering.Cluster(new List<OkLabColor>(), 3, ImageToLevelSettings.Default).Count);
        }

        [Test]
        public void Cluster_ZeroK_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PaletteClustering.Cluster(Points(ThreeColours()), 0, ImageToLevelSettings.Default));
        }
    }
}
