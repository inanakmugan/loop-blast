using System;
using System.Collections.Generic;
using System.Linq;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class MasterMappingTests
    {
        private const string Navy = "#0B1A40";

        private static RgbaImage TwoBands(string top, string rest) => SyntheticImage.Solid(6, 6, rest).Rect(0, 0, 6, 2, top).Build();

        [Test]
        public void ExcludedNames_Defaults_NavyAndBlackOnly()
        {
            // Module 34 follow-up B: only entries too close to the board panel colour are left out; white and beige stay.
            CollectionAssert.AreEqual(new[] { "navy", "black" }, MasterMapping.ExcludedNames(Master, ImageToLevelSettings.Default));
        }

        [Test]
        public void ExcludedNames_FollowTheDistanceThreshold()
        {
            CollectionAssert.IsEmpty(MasterMapping.ExcludedNames(Master, Settings(v => v.panelExclusionDistance = 0)));
            CollectionAssert.Contains(MasterMapping.ExcludedNames(Master, Settings(v => v.panelExclusionDistance = 0.2)), "purple");
        }

        [Test]
        public void Map_ExactMasterColours_MapToThemselves()
        {
            var result = MasterMapping.Map(LabelsOf(TwoBands(Green, Red), 2), true, Master, ImageToLevelSettings.Default);

            Assert.IsTrue(result.Succeeded);
            CollectionAssert.AreEqual(new[] { "red", "green" }, result.Colors.Select(c => c.Name).ToArray());
            Assert.AreEqual(0, result.TotalDistance, 0.001);
            CollectionAssert.AreEqual(new[] { MappingRule.Nearest, MappingRule.Nearest }, result.Rules);
        }

        [Test]
        public void Map_WhiteSubjectPart_MapsToWhite()
        {
            var result = MasterMapping.Map(LabelsOf(TwoBands("#FAFAFA", Red), 2), true, Master, ImageToLevelSettings.Default);

            CollectionAssert.AreEqual(new[] { "red", "white" }, result.Colors.Select(c => c.Name).ToArray());
        }

        [Test]
        public void Map_TwoClustersWantTheSameEntry_GetDistinctEntries()
        {
            var result = MasterMapping.Map(LabelsOf(TwoBands("#C62828", "#E53935"), 2), true, Master, ImageToLevelSettings.Default);

            Assert.IsTrue(result.Succeeded);
            Assert.AreEqual(2, result.Colors.Select(c => c.Name).Distinct().Count());
            Assert.AreEqual("red", result.Colors[0].Name);
        }

        [Test]
        public void Map_TotalDistance_EqualsBruteForceMinimum()
        {
            // No dark rule and no exclusion, so the whole mapping is the least-total-distance assignment.
            var settings = Settings(v =>
            {
                v.darkLightnessMax = 0;
                v.panelExclusionDistance = 0;
            });
            for (var seed = 1; seed <= 5; seed++)
            {
                var labels = LabelsOf(new SyntheticImage(10, 10).Noise(seed).Build(), 4, settings);
                var small = Master.Take(7).ToList();

                var result = MasterMapping.Map(labels, true, small, settings);

                Assert.AreEqual(BruteForce(labels, small), result.TotalDistance, 1e-9, "seed " + seed);
                Assert.AreEqual(labels.Count, result.Colors.Select(c => c.Name).Distinct().Count());
            }
        }

        [Test]
        public void Map_DarkColour_NoDarkEntryAllowed_TakesThePreferredEntry()
        {
            // Navy and black are excluded, so no allowed entry is dark: the dark colour takes the preferred entry, brown.
            var result = MasterMapping.Map(LabelsOf(TwoBands(Navy, Yellow), 2), true, Master, ImageToLevelSettings.Default);

            CollectionAssert.AreEqual(new[] { "yellow", "brown" }, result.Colors.Select(c => c.Name).ToArray());
            Assert.AreEqual(MappingRule.PreferredDark, result.Rules[1]);
        }

        [Test]
        public void Map_DarkColour_NoPreferredEntry_TakesTheDarkestAllowed()
        {
            var settings = Settings(v => v.preferredDarkEntries = new string[0]);

            var result = MasterMapping.Map(LabelsOf(TwoBands(Navy, Yellow), 2, settings), true, Master, settings);

            Assert.AreEqual("purple", result.Colors[1].Name);
            Assert.AreEqual(MappingRule.DarkestAllowed, result.Rules[1]);
        }

        [Test]
        public void Map_DarkColour_PreferredListOrder_IsFollowed()
        {
            var settings = Settings(v => v.preferredDarkEntries = new[] { "teal", "brown" });

            var result = MasterMapping.Map(LabelsOf(TwoBands(Navy, Yellow), 2, settings), true, Master, settings);

            Assert.AreEqual("teal", result.Colors[1].Name);
        }

        [Test]
        public void Map_DarkColour_PreferredTooCloseToAMappedColour_IsSkipped()
        {
            // With a huge minimum distance brown is "too close" to yellow, and so is every entry: the plain darkest wins.
            var settings = Settings(v => v.minClusterDistance = 1.0);

            var result = MasterMapping.Map(LabelsOf(TwoBands(Navy, Yellow), 2, settings), true, Master, settings);

            Assert.AreEqual("purple", result.Colors[1].Name);
            Assert.AreEqual(MappingRule.DarkestAllowed, result.Rules[1]);
        }

        [Test]
        public void Map_DarkColour_DarkEntryAllowed_TakesTheNearestDarkEntry()
        {
            var settings = Settings(v =>
            {
                v.panelExclusionDistance = 0;
                v.darkLightnessMax = 0.4;
            });

            var result = MasterMapping.Map(LabelsOf(TwoBands("#283593", Yellow), 2, settings), true, Master, settings);

            Assert.AreEqual("navy", result.Colors[1].Name);
            Assert.AreEqual(MappingRule.DarkEntry, result.Rules[1]);
        }

        [Test]
        public void Map_DarkColour_PreferredEntryTakenByAFill_TakesTheDarkestAllowed()
        {
            // A brown fill holds brown; the dark colour then takes the darkest allowed entry left, purple.
            var image = SyntheticImage.Solid(6, 6, "#8D6E63").Rect(0, 0, 6, 2, Navy).Build();

            var result = MasterMapping.Map(LabelsOf(image, 2), true, Master, ImageToLevelSettings.Default);

            CollectionAssert.AreEqual(new[] { "brown", "purple" }, result.Colors.Select(c => c.Name).ToArray());
            Assert.AreEqual(MappingRule.DarkestAllowed, result.Rules[1]);
        }

        [Test]
        public void Map_MoreColoursThanEntries_Fails()
        {
            var labels = LabelsOf(new SyntheticImage(10, 10).Noise(1).Build(), 5);

            var result = MasterMapping.Map(labels, true, Master.Take(3).ToList(), ImageToLevelSettings.Default);

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains("only 3 are available", result.Error);
        }

        [Test]
        public void Map_MasterOff_KeepsTheClusterColours()
        {
            var result = MasterMapping.Map(LabelsOf(TwoBands("#ABCDEF", "#123456"), 2), false, null, ImageToLevelSettings.Default);

            Assert.IsFalse(result.UsedMaster);
            Assert.AreEqual("#123456", result.Colors[0].Hex);
            Assert.AreEqual("#ABCDEF", result.Colors[1].Hex);
            Assert.AreEqual(("color1", 'A'), (result.Colors[0].Name, result.Colors[0].Symbol));
            Assert.AreEqual(MappingRule.Own, result.Rules[0]);
        }

        [Test]
        public void Map_Ties_TakeTheLowerEntryIndex()
        {
            var twins = new List<NamedColor> { new NamedColor("first", 'F', Red), new NamedColor("second", 'S', Red) };

            var result = MasterMapping.Map(LabelsOf(SyntheticImage.Solid(4, 4, Red).Build(), 1), true, twins, ImageToLevelSettings.Default);

            Assert.AreEqual("first", result.Colors[0].Name);
        }

        private static double BruteForce(LabelResult labels, List<NamedColor> entries)
        {
            var best = double.PositiveInfinity;
            void Search(int cluster, bool[] used, double total)
            {
                if (cluster == labels.Count)
                {
                    best = Math.Min(best, total);
                    return;
                }

                for (var e = 0; e < entries.Count; e++)
                {
                    if (used[e])
                    {
                        continue;
                    }

                    used[e] = true;
                    Search(cluster + 1, used, total + labels.Centroids[cluster].Distance(entries[e].Lab));
                    used[e] = false;
                }
            }

            Search(0, new bool[entries.Count], 0);
            return best;
        }
    }
}
