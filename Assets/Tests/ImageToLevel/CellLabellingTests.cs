using System.Linq;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    /// <summary>Step 4: cells by pixel vote, the outline rule and dark details.</summary>
    public sealed class CellLabellingTests
    {
        private const string Navy = "#0B1A40";

        // Outline pixels up to one cell thick, in parts of at least one cell's area, so small pictures can show the rule.
        private static ImageToLevelSettings OutlineSettings() => Settings(v => v.outlineMinAreaPerMille = 1000);

        [Test]
        public void Label_CellTakesTheLargestArea_NotTheAverage()
        {
            // 4x4 pixels per cell; the left cell is 10 red and 6 blue pixels. An average would be purple; the vote is red.
            var image = SyntheticImage.Solid(8, 4, Blue).Rect(0, 0, 4, 2, Red).Rect(0, 2, 2, 1, Red).Build();

            var labels = LabelsOf(image, 2, boardWidth: 2, boardHeight: 1);

            Assert.AreEqual(2, labels.Count);
            var red = labels.Centroids.ToList().IndexOf(ColorSpace.ToOkLab(Red));
            Assert.AreEqual(red, labels.Label(0, 0));
            Assert.AreNotEqual(red, labels.Label(1, 0));
        }

        [Test]
        public void Label_EqualAreas_LowerClusterIndexWins()
        {
            // The right cell is half red, half blue; red is the larger cluster overall, so it is cluster 0.
            var image = SyntheticImage.Solid(8, 4, Red).Rect(6, 0, 2, 4, Blue).Build();

            var labels = LabelsOf(image, 2, boardWidth: 2, boardHeight: 1);

            Assert.AreEqual(0, labels.Label(1, 0));
            Assert.AreEqual(1, labels.Count, "Blue won no cell and is dropped.");
            Assert.AreEqual(2, labels.ClusterCount);
        }

        [Test]
        public void Label_ThinStripes_StayApart()
        {
            // Alternating 4-pixel red and yellow stripes on a 4-pixel grid: every cell is one pure colour.
            var builder = new SyntheticImage(16, 4);
            for (var x = 0; x < 16; x++)
            {
                builder.Rect(x, 0, 1, 4, x / 4 % 2 == 0 ? Red : Yellow);
            }

            var labels = LabelsOf(builder.Build(), 2, boardWidth: 4, boardHeight: 1);

            Assert.AreEqual(labels.Label(0, 0), labels.Label(2, 0));
            Assert.AreEqual(labels.Label(1, 0), labels.Label(3, 0));
            Assert.AreNotEqual(labels.Label(0, 0), labels.Label(1, 0));
        }

        [Test]
        public void Label_EdgeBlendPixels_DoNotColourACell()
        {
            // A red square whose outer ring of pixels is a red-white blend (anti-aliasing), on white. With 4 pixels per
            // cell the blend never has the largest area in a cell: the Board holds red only, no halo colour.
            var image = SyntheticImage.Solid(16, 16, White).Rect(4, 4, 8, 8, "#F29C9A").Rect(5, 5, 6, 6, Red).Build();

            var labels = LabelsOf(image, 2, removeBackground: true, boardWidth: 4, boardHeight: 4);

            Assert.AreEqual(1, labels.Count);
            Assert.AreEqual(ColorSpace.ToOkLab(Red), labels.Centroids[0]);
            Assert.AreEqual(4, labels.CellCounts[0]);
        }

        [Test]
        public void Label_DarkOutline_MergedIntoTheFill()
        {
            // Yellow with a 5-pixel navy stroke down each side, 8 pixels per cell: the stroke has the largest area in the
            // side cells (40 of 64 pixels), so it takes them unless outlines are merged.
            var image = SyntheticImage.Solid(32, 32, Yellow).Rect(0, 0, 5, 32, Navy).Rect(27, 0, 5, 32, Navy).Build();

            var kept = LabelsOf(image, 2, OutlineSettings(), mergeOutlines: false, boardWidth: 4, boardHeight: 4);
            var merged = LabelsOf(image, 2, OutlineSettings(), mergeOutlines: true, boardWidth: 4, boardHeight: 4);

            Assert.AreEqual(2, kept.Count, "With outlines kept the strokes take the side cells.");
            Assert.AreEqual(1, merged.Count);
            Assert.AreEqual(16, merged.CellCounts[0]);
            Assert.IsTrue(merged.OutlinesMerged);
            Assert.AreEqual(merged.DarkPixels, merged.ThinDarkPixels, "Both strokes are outline.");
            Assert.AreEqual(1000, merged.ThinSharePerMille);
            Assert.AreEqual(8, merged.OutlineCells);
            Assert.AreEqual(8, merged.ThinRunPixels);
        }

        [Test]
        public void Label_ThickDarkArea_IsNotOutline()
        {
            // A navy block 2 cells wide and tall is a fill, not an outline: it keeps its cells with outlines merged.
            var image = SyntheticImage.Transparent(32, 32).Rect(0, 0, 32, 32, Yellow).Rect(8, 8, 16, 16, Navy).Build();

            var labels = LabelsOf(image, 2, OutlineSettings(), mergeOutlines: true, boardWidth: 4, boardHeight: 4);

            Assert.AreEqual(2, labels.Count);
            Assert.AreEqual(4, labels.CellCounts[labels.IsDark.ToList().IndexOf(true)]);
            Assert.AreEqual(0, labels.ThinDarkPixels);
        }

        [Test]
        public void Label_SmallDarkDetailAcrossFourCells_IsGivenItsCentreCell()
        {
            // A 4x4 navy eye centred on a cell corner covers a quarter of each of four 8-pixel cells: it wins no vote,
            // but it is a quarter... make it 6x6 (0.56 of a cell): still under half of every cell, yet a dark detail.
            var image = SyntheticImage.Transparent(32, 32).Rect(0, 0, 32, 32, Yellow).Rect(13, 13, 6, 6, Navy).Build();

            var labels = LabelsOf(image, 2, mergeOutlines: true, boardWidth: 4, boardHeight: 4);

            Assert.AreEqual(1, labels.DarkDetails);
            Assert.AreEqual(1, labels.DarkDetailsForced);
            var dark = labels.IsDark.ToList().IndexOf(true);
            Assert.AreEqual(1, labels.CellCounts[dark]);
            Assert.AreEqual(dark, labels.Label(1, 1));
        }

        [Test]
        public void Label_TinyDarkSpeck_IsNotADetail()
        {
            var image = SyntheticImage.Transparent(32, 32).Rect(0, 0, 32, 32, Yellow).Rect(15, 15, 2, 2, Navy).Build();

            var labels = LabelsOf(image, 2, mergeOutlines: true, boardWidth: 4, boardHeight: 4);

            Assert.AreEqual(0, labels.DarkDetails);
            Assert.AreEqual(1, labels.Count);
        }

        [Test]
        public void Label_OwnHex_IsTheClusterMean()
        {
            var labels = LabelsOf(SyntheticImage.Solid(4, 4, "#123456").Build(), 1);

            Assert.AreEqual("#123456", labels.OwnHex[0]);
            Assert.IsTrue(labels.IsDark[0] == (ColorSpace.ToOkLab("#123456").L < 3600));
        }

        [Test]
        public void Label_SameInput_SameGrid()
        {
            var image = new SyntheticImage(24, 24).Noise(8).Build();

            CollectionAssert.AreEqual(LabelsOf(image, 5, boardWidth: 12, boardHeight: 12).ToGrid(), LabelsOf(image, 5, boardWidth: 12, boardHeight: 12).ToGrid());
        }
    }
}
