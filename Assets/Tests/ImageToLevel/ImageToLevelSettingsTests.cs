using System;
using System.Linq;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class ImageToLevelSettingsTests
    {
        [Test]
        public void Default_IsValid()
        {
            CollectionAssert.IsEmpty(ImageToLevelSettings.Default.Errors);
        }

        [Test]
        public void Default_TierCounts_AreTheCampaignMedians()
        {
            // Medians of the shipped levels per LevelTierTable tier (Module 34, Q3): Trays 5 everywhere; Slots 5, 4, 4.
            var s = ImageToLevelSettings.Default;
            Assert.AreEqual((5, 5), (s.TrayCount(TargetTier.Normal), s.SlotCount(TargetTier.Normal)));
            Assert.AreEqual((5, 4), (s.TrayCount(TargetTier.Hard), s.SlotCount(TargetTier.Hard)));
            Assert.AreEqual((5, 4), (s.TrayCount(TargetTier.VeryHard), s.SlotCount(TargetTier.VeryHard)));
        }

        [Test]
        public void Default_Bands_AreD60()
        {
            var s = ImageToLevelSettings.Default;
            Assert.AreEqual((5, 20), (s.BandMin(TargetTier.Normal), s.BandMax(TargetTier.Normal)));
            Assert.AreEqual((20, 40), (s.BandMin(TargetTier.Hard), s.BandMax(TargetTier.Hard)));
            Assert.AreEqual((40, 65), (s.BandMin(TargetTier.VeryHard), s.BandMax(TargetTier.VeryHard)));
        }

        [Test]
        public void Default_LoopKnobs()
        {
            var s = ImageToLevelSettings.Default;
            Assert.AreEqual(3, s.MinSlotCount);
            CollectionAssert.AreEqual(new[] { 0 }, s.HiddenPercentSteps);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, s.LinkCountSteps);
            Assert.AreEqual(24, s.TryLimit);
            Assert.AreEqual(1, s.SeedsPerProfile);
        }

        [Test]
        public void Default_QualityFields()
        {
            var s = ImageToLevelSettings.Default;
            Assert.AreEqual(0.16, s.MaxMappingDistance);
            CollectionAssert.AreEqual(new[] { "brown" }, s.PreferredDarkEntries);
            Assert.AreEqual(0.015, s.BackgroundExactTolerance);
            Assert.AreEqual(50, s.SubjectEatenWarnPerMille);
        }

        [Test]
        public void Validate_ExactToleranceAboveTheFloodTolerance_Rejected()
        {
            var settings = Settings(v => v.backgroundExactTolerance = 0.07);
            Assert.IsTrue(settings.Errors.Any(e => e.StartsWith("backgroundExactTolerance", StringComparison.Ordinal)));
        }

        [Test]
        public void Validate_MaxMappingDistanceZero_Rejected()
        {
            var settings = Settings(v => v.maxMappingDistance = 0);
            Assert.IsTrue(settings.Errors.Any(e => e.StartsWith("maxMappingDistance", StringComparison.Ordinal)));
        }

        [TestCase("hiddenPercentSteps")]
        [TestCase("linkCountSteps")]
        public void Validate_StepsMustRise(string field)
        {
            var settings = Settings(v =>
            {
                if (field == "hiddenPercentSteps")
                {
                    v.hiddenPercentSteps = new[] { 0, 20, 10 };
                }
                else
                {
                    v.linkCountSteps = new int[0];
                }
            });

            Assert.IsTrue(settings.Errors.Any(e => e.StartsWith(field, StringComparison.Ordinal)), string.Join(" ", settings.Errors));
        }

        [TestCase("alphaThreshold")]
        [TestCase("minIslandSize")]
        [TestCase("minClusterDistance")]
        [TestCase("tryLimit")]
        [TestCase("measureSeeds")]
        [TestCase("previewBackgroundHex")]
        [TestCase("roundingMinColorCells")]
        [TestCase("panelExclusionDistance")]
        [TestCase("clusterSampleLimit")]
        [TestCase("darkLightnessMax")]
        [TestCase("outlineMaxThicknessPerMille")]
        [TestCase("outlineMinAreaPerMille")]
        [TestCase("darkDetailMinAreaPerMille")]
        [TestCase("minSlotCount")]
        public void Validate_BadField_NamesIt(string field)
        {
            var settings = Settings(v =>
            {
                switch (field)
                {
                    case "alphaThreshold": v.alphaThreshold = 0; break;
                    case "minIslandSize": v.minIslandSize = 1; break;
                    case "minClusterDistance": v.minClusterDistance = 0; break;
                    case "tryLimit": v.tryLimit = 0; break;
                    case "measureSeeds": v.measureSeeds = 0; break;
                    case "previewBackgroundHex": v.previewBackgroundHex = "blue"; break;
                    case "roundingMinColorCells": v.roundingMinColorCells = 15; break;
                    case "panelExclusionDistance": v.panelExclusionDistance = -0.1; break;
                    case "clusterSampleLimit": v.clusterSampleLimit = 1; break;
                    case "darkLightnessMax": v.darkLightnessMax = 2; break;
                    case "outlineMaxThicknessPerMille": v.outlineMaxThicknessPerMille = -1; break;
                    case "outlineMinAreaPerMille": v.outlineMinAreaPerMille = -1; break;
                    case "darkDetailMinAreaPerMille": v.darkDetailMinAreaPerMille = 0; break;
                    case "minSlotCount": v.minSlotCount = 0; break;
                }
            });

            Assert.IsFalse(settings.IsValid);
            Assert.IsTrue(settings.Errors.Any(e => e.StartsWith(field, StringComparison.Ordinal)), string.Join(" ", settings.Errors));
        }

        [Test]
        public void Validate_SlotsAboveTrays_Rejected()
        {
            var settings = Settings(v => v.slotCounts = new[] { 6, 4, 4 });
            Assert.IsTrue(settings.Errors.Any(e => e.StartsWith("slotCounts[Normal]", StringComparison.Ordinal)));
        }

        [Test]
        public void Validate_TierArrayWrongLength_Rejected()
        {
            var settings = Settings(v => v.bandMinPercent = new[] { 5, 20 });
            Assert.IsTrue(settings.Errors.Any(e => e.StartsWith("bandMinPercent needs 3", StringComparison.Ordinal)));
        }

        [Test]
        public void Validate_DefaultRangeOutsideHardRange_Rejected()
        {
            var settings = Settings(v => v.defaultColorMax = 9);
            Assert.IsTrue(settings.Errors.Any(e => e.StartsWith("defaultColorMax", StringComparison.Ordinal)));
        }

        [Test]
        public void Constructor_CopiesArrays()
        {
            var values = new ImageToLevelSettingsValues();
            var settings = new ImageToLevelSettings(values);
            values.slotCounts[0] = 1;
            Assert.AreEqual(5, settings.SlotCount(TargetTier.Normal));
        }

        [Test]
        public void Differences_Defaults_None()
        {
            CollectionAssert.IsEmpty(ImageToLevelSettings.Differences(new ImageToLevelSettingsValues(), new ImageToLevelSettingsValues()));
        }

        [Test]
        public void Differences_ChangedFieldsAndArrays_Listed()
        {
            var changed = new ImageToLevelSettingsValues { tryLimit = 3 };
            changed.bandMaxPercent[1] = 41;
            CollectionAssert.AreEqual(new[] { "bandMaxPercent", "tryLimit" },
                ImageToLevelSettings.Differences(changed, new ImageToLevelSettingsValues()).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        }
    }
}
