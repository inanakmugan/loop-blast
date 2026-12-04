using LoopBlast.EditorTools.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 40: the UI kit import settings' defaults and validation.</summary>
    public sealed class UiKitImportConfigTests
    {
        private UiKitImportConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiKitImportConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Defaults_NoErrors_EveryStretchablePartHasABorder()
        {
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(16, config.AlphaThreshold);
            Assert.AreEqual(128f, config.PixelsPerUnit);
            Assert.AreEqual(2048, config.AtlasMaxSize);
            Assert.AreEqual(new Vector4(168f, 0f, 104f, 0f), config.EntryOf(UiKitRecipe.Files.ButtonPlay).Border);
            Assert.AreEqual(new Vector4(72f, 0f, 72f, 0f), config.EntryOf(UiKitRecipe.Files.TopbarPill).Border);
            Assert.AreEqual(config.EntryOf(UiKitRecipe.Files.ButtonPlay).Border, config.EntryOf(UiKitRecipe.Files.ButtonGreen).Border);
            Assert.AreEqual(config.EntryOf(UiKitRecipe.Files.ButtonPlay).LongestSide, config.EntryOf(UiKitRecipe.Files.ButtonGreen).LongestSide);
            Assert.IsTrue(config.EntryOf(UiKitRecipe.Files.Path).IsBorderCut, "the path keeps its plain middle only");
            Assert.AreEqual(Vector4.zero, config.EntryOf(UiKitRecipe.Files.Path).Border);
            Assert.AreEqual(new Vector4(42f, 0f, 42f, 46f), config.EntryOf(UiKitRecipe.Files.TabbarBg).Border);
            Assert.AreEqual(new Vector4(96f, 16f, 96f, 88f), config.EntryOf(UiKitRecipe.Files.TabSelected).Border);
            Assert.AreEqual(Vector4.zero, config.EntryOf(UiKitRecipe.Files.MedallionDisc).Border);
            Assert.AreEqual(Vector4.zero, config.EntryOf(UiKitRecipe.Files.NodeCurrent).Border);
            Assert.AreEqual(config.EntryOf(UiKitRecipe.Files.NodeCurrent).LongestSide, config.EntryOf(UiKitRecipe.Files.NodeHard).LongestSide);
            Assert.AreEqual(config.EntryOf(UiKitRecipe.Files.NodeCurrent).LongestSide, config.EntryOf(UiKitRecipe.Files.NodeVeryHard).LongestSide);
        }

        // Module 42 (D76): the new images are not sliced; their output sizes.
        [Test]
        public void Defaults_Module42Images_NotSlicedAtTheirSizes()
        {
            var sizes = new[]
            {
                (UiKitRecipe.Files.CoinPack1, 256), (UiKitRecipe.Files.CoinPack2, 256), (UiKitRecipe.Files.CoinPack3, 256),
                (UiKitRecipe.Files.CoinPack4, 256), (UiKitRecipe.Files.CoinPack5, 256), (UiKitRecipe.Files.CoinPack6, 256),
                (UiKitRecipe.Files.MedalGold, 192), (UiKitRecipe.Files.MedalSilver, 192), (UiKitRecipe.Files.MedalBronze, 192),
                (UiKitRecipe.Files.IconPause, 128), (UiKitRecipe.Files.IconEffects, 128), (UiKitRecipe.Files.BadgeBlue, 96),
                (UiKitRecipe.Files.BadgeGreen, 96)
            };
            foreach (var (file, side) in sizes)
            {
                Assert.AreEqual(Vector4.zero, config.EntryOf(file).Border, file);
                Assert.AreEqual(side, config.EntryOf(file).LongestSide, file);
                Assert.IsFalse(config.EntryOf(file).IsBorderCut, file);
            }

            Assert.AreEqual(config.EntryOf(UiKitRecipe.Files.BadgeAlert).LongestSide, config.EntryOf(UiKitRecipe.Files.BadgeBlue).LongestSide);
        }

        // Module 41: the dialog kit's borders; every button of the family is cut like button_play.
        [Test]
        public void Defaults_DialogKitBorders()
        {
            Assert.AreEqual(new Vector4(125f, 125f, 125f, 125f), config.EntryOf(UiKitRecipe.Files.DialogPanel).Border);
            Assert.AreEqual(new Vector4(165f, 0f, 154f, 0f), config.EntryOf(UiKitRecipe.Files.DialogTitle).Border);
            Assert.AreEqual(new Vector4(62f, 44f, 50f, 50f), config.EntryOf(UiKitRecipe.Files.CardInner).Border);
            Assert.AreEqual(new Vector4(48f, 0f, 48f, 0f), config.EntryOf(UiKitRecipe.Files.ProgressTrack).Border);
            Assert.AreEqual(new Vector4(36f, 0f, 36f, 0f), config.EntryOf(UiKitRecipe.Files.ProgressFill).Border);
            var button = config.EntryOf(UiKitRecipe.Files.ButtonPlay);
            foreach (var file in new[] { UiKitRecipe.Files.ButtonBlue, UiKitRecipe.Files.ButtonRed, UiKitRecipe.Files.ButtonGrey })
            {
                Assert.AreEqual(button.Border, config.EntryOf(file).Border, file);
                Assert.AreEqual(button.LongestSide, config.EntryOf(file).LongestSide, file);
            }

            foreach (var file in new[] { UiKitRecipe.Files.ButtonRoundRed, UiKitRecipe.Files.SliderKnob, UiKitRecipe.Files.IconClose, UiKitRecipe.Files.IconVibration })
            {
                Assert.AreEqual(Vector4.zero, config.EntryOf(file).Border, file);
            }
        }

        [Test]
        public void Defaults_TierImages_OnePerFileFromThePanelAndTheRibbon()
        {
            Assert.AreEqual(UiKitRecipe.TierFiles.Count, config.Tiers.Count);
            foreach (var tier in config.Tiers)
            {
                CollectionAssert.Contains(UiKitRecipe.TierFiles, tier.File);
                CollectionAssert.Contains(new[] { UiKitRecipe.Files.DialogPanel, UiKitRecipe.Files.DialogTitle }, tier.Source, tier.File);
            }
        }

        [Test]
        public void Validate_BrokenTiers_Named()
        {
            var serialized = new SerializedObject(config);
            var tiers = serialized.FindProperty("tiers");
            tiers.GetArrayElementAtIndex(0).FindPropertyRelative("file").stringValue = UiKitRecipe.Files.DialogTitleHard;
            tiers.GetArrayElementAtIndex(1).FindPropertyRelative("hue").floatValue = 400f;
            tiers.GetArrayElementAtIndex(3).FindPropertyRelative("source").stringValue = "missing.png";
            serialized.FindProperty("tierKeptSaturation").floatValue = 0.5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("repeated", errors);
            StringAssert.Contains("no entry for " + UiKitRecipe.Files.DialogPanelHard, errors);
            StringAssert.Contains("hue", errors);
            StringAssert.Contains("missing.png", errors);
            StringAssert.Contains("tierKeptSaturation", errors);
        }

        [Test]
        public void Validate_BrokenValues_NamesTheFields()
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("alphaThreshold").intValue = 256;
            serialized.FindProperty("pixelsPerUnit").floatValue = 0f;
            serialized.FindProperty("atlasPadding").intValue = -1;
            serialized.FindProperty("atlasMaxSize").intValue = 1000;
            serialized.FindProperty("backgroundMaxSize").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("alphaThreshold", errors);
            StringAssert.Contains("pixelsPerUnit", errors);
            StringAssert.Contains("atlasPadding", errors);
            StringAssert.Contains("atlasMaxSize", errors);
            StringAssert.Contains("backgroundMaxSize", errors);
        }

        [Test]
        public void Validate_MissingRepeatedOrOversizedEntry_Named()
        {
            var serialized = new SerializedObject(config);
            var sprites = serialized.FindProperty("sprites");
            sprites.GetArrayElementAtIndex(0).FindPropertyRelative("file").stringValue = UiKitRecipe.Files.NodeWon;
            sprites.GetArrayElementAtIndex(6).FindPropertyRelative("longestSide").intValue = 5000;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("repeated", errors);
            StringAssert.Contains("no entry for " + UiKitRecipe.Files.NodeCurrent, errors);
            StringAssert.Contains("Apply UI Kit Import Defaults", errors);
            StringAssert.Contains(UiKitRecipe.Files.ButtonPlay, errors);
        }
    }
}
