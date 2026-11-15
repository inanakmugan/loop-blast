using System.Linq;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class SuitabilityCheckTests
    {
        private static CheckResult Find(PreparedImage prepared, CheckKind kind) => prepared.Checks.Single(c => c.Kind == kind);

        private static CheckResult Find(ColorCountResult result, CheckKind kind) => result.Checks.Single(c => c.Kind == kind);

        [Test]
        public void TooFewForegroundCells_JustPastThreshold_Refuses()
        {
            var count = ImagePipeline.Prepare(Badge(), Options(), Settings()).Background.ForegroundCount;

            var refused = ImagePipeline.Prepare(Badge(), Options(), Settings(v => v.minForegroundCells = count + 1));
            var passed = ImagePipeline.Prepare(Badge(), Options(), Settings(v => v.minForegroundCells = count));

            Assert.IsFalse(Find(refused, CheckKind.TooFewForegroundCells).Passed);
            Assert.IsTrue(refused.IsRefused);
            Assert.AreEqual(count, Find(refused, CheckKind.TooFewForegroundCells).Value);
            Assert.AreEqual(count + 1, Find(refused, CheckKind.TooFewForegroundCells).Threshold);
            Assert.IsTrue(Find(passed, CheckKind.TooFewForegroundCells).Passed);
        }

        [Test]
        public void NotSeparable_StripedBorder_RefusesBelowThreshold()
        {
            var image = new SyntheticImage(12, 12).Checker(1, Red, Blue).Build();

            var refused = ImagePipeline.Prepare(image, Options(), Settings(v => v.minEdgeDominancePerMille = 501));
            var passed = ImagePipeline.Prepare(image, Options(), Settings(v => v.minEdgeDominancePerMille = 500));

            Assert.AreEqual(500, Find(refused, CheckKind.NotSeparable).Value);
            Assert.IsFalse(Find(refused, CheckKind.NotSeparable).Passed);
            StringAssert.Contains("50.0% of the edge cells", Find(refused, CheckKind.NotSeparable).Text);
            Assert.IsTrue(Find(passed, CheckKind.NotSeparable).Passed);
        }

        [Test]
        public void NotSeparable_TransparencyMode_IsNotChecked()
        {
            Assert.IsFalse(ImagePipeline.Prepare(Badge(), Options(), Settings()).Checks.Any(c => c.Kind == CheckKind.NotSeparable));
        }

        [Test]
        public void MasterPaletteTooSmall_FewerEntriesThanColours_Refuses()
        {
            // Shades that are not dark merge until each has its own entry, so only dark colours (left to the dark rules)
            // can outnumber the entries: yellow plus two clearly different dark colours against two entries.
            var image = SyntheticImage.Transparent(48, 48)
                .Rect(4, 4, 40, 20, Yellow).Rect(4, 24, 20, 20, "#0B1A40").Rect(24, 24, 20, 20, "#000000")
                .Build();
            var prepared = ImagePipeline.Prepare(image, Options(), Settings());
            var tiny = Master.Take(2).ToList();

            var result = ImagePipeline.ForColorCount(prepared, 3, Options(), tiny, Settings());

            var check = Find(result, CheckKind.MasterPaletteTooSmall);
            Assert.IsFalse(check.Passed);
            Assert.AreEqual(2, check.Value);
            Assert.AreEqual(3, check.Threshold);
            Assert.IsTrue(result.IsRefused);
            Assert.IsNull(result.Board);
        }

        [Test]
        public void ColorsTooClose_TwoNearReds_RefusesAboveTheirDistance()
        {
            var image = SyntheticImage.Solid(12, 12, "#E53935").Rect(0, 0, 12, 6, "#EE4444").Build();
            // Master palette off: with it on, the two reds share the nearest entry and merge before this check.
            var options = Options(2, 2, master: false, background: false);
            var prepared = ImagePipeline.Prepare(image, options, Settings(v => v.colorCountMin = 2));
            var distance = Find(ImagePipeline.ForColorCount(prepared, 2, options, Master, Settings(v => v.colorCountMin = 2)), CheckKind.ColorsTooClose).Value;

            var refused = ImagePipeline.ForColorCount(prepared, 2, options, Master, Settings(v =>
            {
                v.colorCountMin = 2;
                v.minClusterDistance = distance + 0.001;
            }));
            var passed = ImagePipeline.ForColorCount(prepared, 2, options, Master, Settings(v =>
            {
                v.colorCountMin = 2;
                v.minClusterDistance = distance - 0.001;
            }));

            Assert.IsFalse(Find(refused, CheckKind.ColorsTooClose).Passed);
            Assert.IsTrue(Find(passed, CheckKind.ColorsTooClose).Passed);
        }

        [Test]
        public void TooNoisy_RandomPixels_RefusesAboveLimit()
        {
            var image = new SyntheticImage(16, 16).Noise(21).Build();
            var options = Options(6, 6, longSide: 16, background: false);
            var prepared = ImagePipeline.Prepare(image, options, Settings());
            var noise = Find(ImagePipeline.ForColorCount(prepared, 6, options, Master, Settings()), CheckKind.TooNoisy).Value;

            var refused = ImagePipeline.ForColorCount(prepared, 6, options, Master, Settings(v => v.maxNoisePerMille = (int)noise - 1));
            var passed = ImagePipeline.ForColorCount(prepared, 6, options, Master, Settings(v => v.maxNoisePerMille = (int)noise));

            Assert.Greater(noise, 0);
            Assert.IsFalse(Find(refused, CheckKind.TooNoisy).Passed);
            Assert.IsTrue(Find(passed, CheckKind.TooNoisy).Passed);
        }

        [Test]
        public void SubjectEatenByBackground_CreamPartOnWhite_Warns()
        {
            // A blue cap on a cream stem, on white: cream is within the flood tolerance of white, so the stem is removed
            // with the background, but it is not the background's colour. 48 cream pixels against 96 blue ones: 50%.
            var prepared = ImagePipeline.Prepare(CapAndStem(), Options(longSide: 20), Settings());

            var check = Find(prepared, CheckKind.SubjectEatenByBackground);
            Assert.AreEqual(48, prepared.Pixels.OffColourRemovedCount);
            Assert.AreEqual(96, prepared.Pixels.ForegroundCount);
            Assert.AreEqual(500, check.Value);
            Assert.AreEqual(50, check.Threshold);
            Assert.IsFalse(check.Passed);
            Assert.IsTrue(check.IsWarning);
            Assert.AreEqual(SuitabilityCheck.SubjectEatenAdvice, check.Advice);
            StringAssert.Contains("48 removed pixels are more than 0.015 from the background colour", check.Text);
            Assert.IsFalse(prepared.IsRefused, "A warning never refuses.");
        }

        [Test]
        public void SubjectEatenByBackground_Threshold_WarnsOnlyAboveIt()
        {
            var at = ImagePipeline.Prepare(CapAndStem(), Options(longSide: 20), Settings(v => v.subjectEatenWarnPerMille = 500));
            var below = ImagePipeline.Prepare(CapAndStem(), Options(longSide: 20), Settings(v => v.subjectEatenWarnPerMille = 499));

            Assert.IsTrue(Find(at, CheckKind.SubjectEatenByBackground).Passed);
            Assert.IsFalse(Find(below, CheckKind.SubjectEatenByBackground).Passed);
        }

        [Test]
        public void SubjectEatenByBackground_GapBetweenParts_DoesNotWarn()
        {
            // Two blue parts with plain background between them, and a notch: gaps are the background's own colour.
            var image = SyntheticImage.Solid(20, 20, White)
                .Rect(2, 2, 6, 16, Blue).Rect(12, 2, 6, 16, Blue).Rect(8, 14, 4, 4, Blue)
                .Build();

            var prepared = ImagePipeline.Prepare(image, Options(longSide: 20), Settings());

            var check = Find(prepared, CheckKind.SubjectEatenByBackground);
            Assert.AreEqual(0, check.Value);
            Assert.IsTrue(check.Passed);
        }

        [Test]
        public void SubjectEatenByBackground_TransparentImage_IsNotChecked()
        {
            Assert.IsFalse(ImagePipeline.Prepare(Badge(), Options(), Settings()).Checks.Any(c => c.Kind == CheckKind.SubjectEatenByBackground));
        }

        private static RgbaImage CapAndStem() => SyntheticImage.Solid(20, 20, White)
            .Rect(4, 4, 12, 8, Blue)
            .Rect(6, 12, 8, 6, "#FFF6E6")
            .Build();

        [Test]
        public void Line_ShowsValueAndThreshold()
        {
            var check = Find(ImagePipeline.Prepare(Badge(), Options(), Settings(v => v.minForegroundCells = 1000)), CheckKind.TooFewForegroundCells);
            StringAssert.StartsWith("REFUSED TooFewForegroundCells:", check.Line());
            StringAssert.Contains("at least 1000 needed", check.Line());
        }
    }
}
