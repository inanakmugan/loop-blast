using System.Collections.Generic;
using System.Linq;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    /// <summary>Step 3b: shades of one game colour merge before the distinct-entry mapping.</summary>
    public sealed class ClusterMergingTests
    {
        private const string DarkRed = "#C62828";
        private const string Navy = "#0B1A40";
        private const string DeepNavy = "#050D24";

        private static RgbaImage Bands(params string[] colours)
        {
            var image = new SyntheticImage(8, colours.Length * 4);
            for (var i = 0; i < colours.Length; i++)
            {
                // Each later band one row shorter than the first, so cluster order (largest first) is the band order.
                image.Rect(0, i * 4, 8 - i, 4, colours[i]);
                image.Rect(8 - i, i * 4, i, 4, colours[0]);
            }

            return image.Build();
        }

        [Test]
        public void Apply_TwoShadesOfOneEntry_MergeIntoOneCluster()
        {
            var clusters = ClustersOf(Bands(Red, Blue, DarkRed), 3);

            var result = ClusterMerging.Apply(clusters, Master, ImageToLevelSettings.Default);

            Assert.AreEqual(3, clusters.Count);
            Assert.AreEqual(2, result.Clusters.Count);
            Assert.AreEqual(3, result.Clusters.MemberCount);
            var merge = result.Decisions.Single();
            Assert.AreEqual(MergeReason.SameEntry, merge.Reason);
            Assert.AreEqual("red", merge.FromEntry);
            Assert.AreEqual(ColorSpace.ToOkLab(DarkRed), merge.From);
            StringAssert.StartsWith("a second red shade", merge.Line());
        }

        [Test]
        public void Apply_MergedCluster_KeepsBothShadesPixels()
        {
            var result = ClusterMerging.Apply(ClustersOf(Bands(Red, Blue, DarkRed), 3), Master, ImageToLevelSettings.Default).Clusters;

            var red = result.Nearest(ColorSpace.ToOkLab(Red));
            Assert.AreEqual(red, result.Nearest(ColorSpace.ToOkLab(DarkRed)));
            Assert.AreNotEqual(red, result.Nearest(ColorSpace.ToOkLab(Blue)));
            Assert.AreEqual(96, result.Sizes.Sum());
        }

        [Test]
        public void Apply_DistinctEntries_NothingMerges()
        {
            var clusters = ClustersOf(Bands(Red, Blue, Yellow), 3);

            var result = ClusterMerging.Apply(clusters, Master, ImageToLevelSettings.Default);

            CollectionAssert.IsEmpty(result.Decisions);
            CollectionAssert.AreEqual(clusters.Centroids, result.Clusters.Centroids);
        }

        [Test]
        public void Apply_ColourFarFromEveryEntry_JoinsItsNearestCluster()
        {
            // With only red, blue and green as entries, yellow's nearest entry is far beyond the maximum mapping distance
            // and no other cluster shares it once the limit is what decides: use entries where yellow is alone on green.
            var entries = new List<NamedColor> { Master[0], Master[7], Master[4] };
            var clusters = ClustersOf(Bands(Red, Blue, "#C8D400"), 3);
            var nearest = entries[ClusterMerging.NearestEntry(ColorSpace.ToOkLab("#C8D400"), entries)];
            Assert.AreEqual("green", nearest.Name, "The test colour must be nearest green.");
            Assert.Greater(ColorSpace.ToOkLab("#C8D400").Distance(nearest.Lab), ImageToLevelSettings.DefaultMaxMappingDistance);

            var result = ClusterMerging.Apply(clusters, entries, ImageToLevelSettings.Default);

            Assert.AreEqual(2, result.Clusters.Count);
            var merge = result.Decisions.Single();
            Assert.AreEqual(MergeReason.TooFar, merge.Reason);
            Assert.AreEqual("green", merge.FromEntry);
            StringAssert.Contains("from its nearest entry green", merge.Line());
        }

        [Test]
        public void Apply_ColourWithinTheMaximum_StaysItsOwnColour()
        {
            var entries = new List<NamedColor> { Master[0], Master[7], Master[4] };
            var settings = Settings(v => v.maxMappingDistance = 1.0);

            var result = ClusterMerging.Apply(ClustersOf(Bands(Red, Blue, "#C8D400"), 3), entries, settings);

            Assert.AreEqual(3, result.Clusters.Count);
        }

        [Test]
        public void Apply_DarkClusters_AreLeftToTheDarkRules()
        {
            // Two dark shades would share a nearest entry, but dark clusters never merge here.
            var result = ClusterMerging.Apply(ClustersOf(Bands(Yellow, Navy, DeepNavy), 3), Master, ImageToLevelSettings.Default);

            Assert.AreEqual(3, result.Clusters.Count);
            CollectionAssert.IsEmpty(result.Decisions);
        }

        [Test]
        public void Merge_WeightsTheCentreBySize()
        {
            var clusters = ClustersOf(Bands(Red, Blue, DarkRed), 3);

            var merged = clusters.Merge(new[] { 0, 1, 0 });

            var red = ColorSpace.ToOkLab(Red);
            var dark = ColorSpace.ToOkLab(DarkRed);
            long big = clusters.Sizes[0];
            long small = clusters.Sizes[2];
            Assert.AreEqual((int)DeterministicMath.DivideRounded(big * red.L + small * dark.L, big + small), merged.Centroids[0].L);
            Assert.AreEqual((int)(big + small), merged.Sizes[0]);
        }

        [Test]
        public void Pipeline_TwoShadeSubject_OneColourOnTheBoard()
        {
            // A red square with a darker red half on transparent: one game colour, not red plus a far-off second entry.
            var image = SyntheticImage.Transparent(48, 48).Rect(4, 4, 40, 40, Red).Rect(4, 24, 40, 20, DarkRed).Rect(16, 16, 16, 16, Blue).Build();
            var options = Options(3, 3);
            var prepared = ImagePipeline.Prepare(image, options, Settings());

            var result = ImagePipeline.ForColorCount(prepared, 3, options, Master, Settings());

            CollectionAssert.AreEquivalent(new[] { "red", "blue" }, result.Board.Palette.Select(p => p.Name).ToArray());
            Assert.AreEqual(1, result.Merges.Count);
            StringAssert.Contains("a second red shade", ShowcaseReport.MergeText(result));
        }
    }
}
