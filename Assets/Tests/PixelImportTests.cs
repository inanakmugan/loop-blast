using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Picture import against the palette; colors are exact, outliers are never merged (D10).</summary>
    public sealed class PixelImportTests
    {
        private static readonly IReadOnlyList<DraftColor> RedBlue = new[]
        {
            new DraftColor("red", 'R', "#FF0000"),
            new DraftColor("blue", 'B', "#0000FF")
        };

        private const byte Opaque = 255;

        [Test]
        public void Import_ExactColors_MatchEntries()
        {
            var rgba = Pixels((255, 0, 0, Opaque), (0, 0, 255, Opaque));

            var result = PixelImport.Import(2, 1, rgba, RedBlue);

            Assert.AreEqual(0, result[0, 0]);
            Assert.AreEqual(1, result[1, 0]);
            Assert.AreEqual(0, result.Outliers.Count);
        }

        [Test]
        public void Import_WithinTolerance_MatchesNearest()
        {
            // Distance sqrt(10^2 + 10^2 + 10^2) = 17.3, inside the default 24.
            var rgba = Pixels((245, 10, 10, Opaque));

            var result = PixelImport.Import(1, 1, rgba, RedBlue);

            Assert.AreEqual(0, result[0, 0]);
            Assert.AreEqual(0, result.Outliers.Count);
        }

        [Test]
        public void Import_Outlier_LeftEmptyAndReportedGroupedByColor()
        {
            var rgba = Pixels((255, 0, 0, Opaque), (200, 0, 0, Opaque), (0, 255, 0, Opaque), (200, 0, 0, Opaque));

            var result = PixelImport.Import(2, 2, rgba, RedBlue);

            Assert.AreEqual(LevelDraft.EmptyCell, result[1, 0]);
            Assert.AreEqual(LevelDraft.EmptyCell, result[0, 1]);
            Assert.AreEqual(LevelDraft.EmptyCell, result[1, 1]);
            Assert.AreEqual(3, result.Outliers.Count);
            Assert.AreEqual(2, result.Groups.Count);
            var darkRed = result.Groups[0];
            Assert.AreEqual("#C80000", darkRed.Hex);
            Assert.AreEqual(0, darkRed.NearestIndex);
            Assert.AreEqual(55.0, darkRed.NearestDistance, 1e-9);
            CollectionAssert.AreEqual(new[] { new Coord(1, 0), new Coord(1, 1) }, darkRed.Positions);
            Assert.AreEqual("#00FF00", result.Groups[1].Hex);
        }

        // Two shades closer together than the tolerance (24).
        private static readonly IReadOnlyList<DraftColor> TwoReds = new[]
        {
            new DraftColor("red", 'R', "#FF0000"),
            new DraftColor("darkRed", 'D', "#F00A00"),
            new DraftColor("blue", 'B', "#0000FF")
        };

        // L6 (Module 30): a pixel within tolerance of two entries is flagged, never merged into the nearest silently;
        // the report names the nearest two with their distances.
        [Test]
        public void Import_WithinToleranceOfTwoEntries_AmbiguousOutlierNamingBoth()
        {
            var rgba = Pixels((250, 4, 0, Opaque));

            var result = PixelImport.Import(1, 1, rgba, TwoReds);

            Assert.AreEqual(LevelDraft.EmptyCell, result[0, 0]);
            var outlier = result.Outliers[0];
            Assert.IsTrue(outlier.IsAmbiguous);
            Assert.AreEqual(0, outlier.NearestIndex, "red is nearer");
            Assert.AreEqual(System.Math.Sqrt(5 * 5 + 4 * 4), outlier.NearestDistance, 1e-9);
            Assert.AreEqual(1, outlier.SecondIndex);
            Assert.AreEqual(System.Math.Sqrt(10 * 10 + 6 * 6), outlier.SecondDistance, 1e-9);
            Assert.IsTrue(result.Groups[0].IsAmbiguous);
            Assert.AreEqual(1, result.Groups[0].SecondIndex);
        }

        // An exact colour is flagged too when another entry lies within tolerance of it, whatever the distances.
        [Test]
        public void Import_ExactColorNearAnotherEntry_FlaggedAmbiguous()
        {
            var result = PixelImport.Import(1, 1, Pixels((255, 0, 0, Opaque)), TwoReds);

            Assert.AreEqual(1, result.Outliers.Count);
            Assert.AreEqual(0, result.Outliers[0].NearestDistance, 1e-9);
            Assert.IsTrue(result.Outliers[0].IsAmbiguous);
        }

        // An exact tie between two entries: the lower index is the nearest; Accept Nearest takes it as an explicit step.
        [Test]
        public void AcceptNearest_ExactTie_TakesTheLowerIndex()
        {
            var tied = new[] { new DraftColor("a", 'A', "#100000"), new DraftColor("b", 'B', "#000010") };
            var report = PixelImport.Import(1, 1, Pixels((8, 0, 8, Opaque)), tied);
            Assert.IsTrue(report.Outliers[0].IsAmbiguous);
            Assert.AreEqual(report.Outliers[0].NearestDistance, report.Outliers[0].SecondDistance, 1e-9);

            var accepted = PixelImport.AcceptNearest(report);

            Assert.AreEqual(0, accepted[0, 0]);
            Assert.AreEqual(0, accepted.Outliers.Count);
        }

        // A pixel within tolerance of one entry only still matches it.
        [Test]
        public void Import_WithinToleranceOfOneEntryOnly_NotAmbiguous()
        {
            var result = PixelImport.Import(1, 1, Pixels((0, 0, 240, Opaque)), TwoReds);

            Assert.AreEqual(2, result[0, 0]);
            Assert.AreEqual(0, result.Outliers.Count);
        }

        [Test]
        public void Import_AlphaBelowCutoff_EmptyAndNotReported()
        {
            var rgba = Pixels((0, 255, 0, PixelImport.DefaultAlphaCutoff - 1), (255, 0, 0, PixelImport.DefaultAlphaCutoff));

            var result = PixelImport.Import(2, 1, rgba, RedBlue);

            Assert.AreEqual(LevelDraft.EmptyCell, result[0, 0]);
            Assert.AreEqual(0, result[1, 0]);
            Assert.AreEqual(0, result.Outliers.Count);
        }

        [Test]
        public void Import_RowZero_IsTheTopRow()
        {
            var rgba = Pixels((255, 0, 0, Opaque), (0, 0, 255, Opaque));

            var result = PixelImport.Import(1, 2, rgba, RedBlue);

            Assert.AreEqual(0, result[0, 0]);
            Assert.AreEqual(1, result[0, 1]);
        }

        [Test]
        public void AcceptNearest_Outliers_TakeNearestEntryAsSeparateStep()
        {
            var report = PixelImport.Import(2, 1, Pixels((200, 0, 0, Opaque), (0, 0, 150, Opaque)), RedBlue);

            var accepted = PixelImport.AcceptNearest(report);

            Assert.AreEqual(LevelDraft.EmptyCell, report[0, 0]);
            Assert.AreEqual(0, accepted[0, 0]);
            Assert.AreEqual(1, accepted[1, 0]);
            Assert.AreEqual(0, accepted.Outliers.Count);
        }

        [Test]
        public void PaletteFromPixels_DistinctColors_MostFrequentFirst()
        {
            var rgba = Pixels(
                (0, 0, 255, Opaque),
                (255, 0, 0, Opaque),
                (255, 0, 0, Opaque),
                (0, 255, 0, Opaque),
                (9, 9, 9, 0));

            var proposal = PixelImport.PaletteFromPixels(5, 1, rgba);

            Assert.IsTrue(proposal.Succeeded, proposal.Error);
            Assert.AreEqual(3, proposal.Colors.Count);
            Assert.AreEqual("#FF0000", proposal.Colors[0].Hex);
            Assert.AreEqual("color1", proposal.Colors[0].Name);
            Assert.AreEqual('A', proposal.Colors[0].Symbol);
            Assert.AreEqual("#0000FF", proposal.Colors[1].Hex);
            Assert.AreEqual('B', proposal.Colors[1].Symbol);
            Assert.AreEqual("#00FF00", proposal.Colors[2].Hex);
            Assert.AreEqual("color3", proposal.Colors[2].Name);
        }

        [Test]
        public void PaletteFromPixels_AboveMaximum_FailsWithCount()
        {
            var pixels = new List<(int, int, int, int)>();
            for (var i = 0; i <= PixelImport.MaxPaletteColors; i++)
            {
                pixels.Add((i * 10, 0, 0, Opaque));
            }

            var proposal = PixelImport.PaletteFromPixels(pixels.Count, 1, Pixels(pixels.ToArray()));

            Assert.IsFalse(proposal.Succeeded);
            StringAssert.Contains((PixelImport.MaxPaletteColors + 1).ToString(), proposal.Error);
            Assert.AreEqual(0, proposal.Colors.Count);
        }

        private static byte[] Pixels(params (int R, int G, int B, int A)[] pixels)
        {
            var bytes = new byte[pixels.Length * 4];
            for (var i = 0; i < pixels.Length; i++)
            {
                bytes[i * 4] = (byte)pixels[i].R;
                bytes[i * 4 + 1] = (byte)pixels[i].G;
                bytes[i * 4 + 2] = (byte)pixels[i].B;
                bytes[i * 4 + 3] = (byte)pixels[i].A;
            }

            return bytes;
        }
    }
}
