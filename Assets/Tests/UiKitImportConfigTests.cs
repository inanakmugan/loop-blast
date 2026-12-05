using LoopBlast.EditorTools.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 40: the UI kit import settings' defaults and validation (Module 43: the toy parts).</summary>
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

        // Module 43 (D78): every toy part at the size, border, room and lip toy_kit.py draws it (the spec's section 1).
        [TestCase(UiKitRecipe.Files.ToyMenuBg, 1080, 1920, 0, 0, 0, 0, 0)]
        [TestCase(UiKitRecipe.Files.ToyPillNavy, 232, 96, 52, 52, 6, 0, 0)]
        [TestCase(UiKitRecipe.Files.ToyButtonSquareOrange, 128, 134, 0, 0, 28, 6, 72)]
        [TestCase(UiKitRecipe.Files.ToyButtonRoundNavy, 156, 166, 0, 0, 28, 10, 100)]
        [TestCase(UiKitRecipe.Files.ToyButtonRoundBlue, 204, 214, 0, 0, 28, 10, 148)]
        [TestCase(UiKitRecipe.Files.ToyPlateNavy, 136, 62, 26, 26, 6, 4, 46)]
        [TestCase(UiKitRecipe.Files.ToyBadgeRed, 60, 64, 0, 0, 6, 4, 48)]
        [TestCase(UiKitRecipe.Files.ToyButtonYellow, 556, 198, 80, 80, 28, 14, 128)]
        [TestCase(UiKitRecipe.Files.ToyPathGold, 54, 64, 0, 0, 0, 0, 64)]
        [TestCase(UiKitRecipe.Files.ToyPathCream, 54, 64, 0, 0, 0, 0, 64)]
        [TestCase(UiKitRecipe.Files.ToyTabbar, 8, 126, 0, 0, 0, 0, 126)]
        [TestCase(UiKitRecipe.Files.ToyTabSelected, 306, 216, 64, 64, 28, 10, 150)]
        [TestCase(UiKitRecipe.Files.ToyGlow, 256, 256, 0, 0, 0, 0, 256)]
        [TestCase(UiKitRecipe.Files.ToyNodeCurrent, 256, 256, 0, 0, 28, 12, 188)]
        [TestCase(UiKitRecipe.Files.ToyNodeWon, 256, 256, 0, 0, 28, 12, 188)]
        [TestCase(UiKitRecipe.Files.ToyNodeLocked, 256, 256, 0, 0, 28, 12, 188)]
        [TestCase(UiKitRecipe.Files.ToyNodeHard, 256, 256, 0, 0, 28, 12, 188)]
        [TestCase(UiKitRecipe.Files.ToyNodeVeryHard, 256, 256, 0, 0, 28, 12, 188)]
        [TestCase(UiKitRecipe.Files.ToyButtonPause, 168, 170, 0, 0, 28, 10, 104)]
        [TestCase(UiKitRecipe.Files.ToyPlatePurple, 416, 154, 64, 64, 28, 10, 88)]
        [TestCase(UiKitRecipe.Files.ToyPlateRed, 416, 154, 64, 64, 28, 10, 88)]
        [TestCase(UiKitRecipe.Files.ToyPlateMagenta, 416, 154, 64, 64, 28, 10, 88)]
        [TestCase(UiKitRecipe.Files.ToySlot, 162, 162, 0, 0, 6, 0, 150)]
        [TestCase(UiKitRecipe.Files.ToyDisc, 172, 172, 0, 0, 14, 0, 144)]
        [TestCase(UiKitRecipe.Files.ToyBadgeCountNavy, 70, 65, 32, 32, 7, 5, 46)]
        [TestCase(UiKitRecipe.Files.ToyBadgeCountGreen, 70, 65, 32, 32, 7, 5, 46)]
        [TestCase(UiKitRecipe.Files.ToyButtonBlue, 556, 198, 80, 80, 28, 14, 128)]
        [TestCase(UiKitRecipe.Files.ToyButtonRed, 556, 198, 80, 80, 28, 14, 128)]
        [TestCase(UiKitRecipe.Files.ToyButtonGrey, 556, 198, 80, 80, 28, 14, 128)]
        [TestCase(UiKitRecipe.Files.ToyButtonClose, 144, 148, 0, 0, 28, 8, 84)]
        [TestCase(UiKitRecipe.Files.ToyTrack, 312, 46, 27, 27, 6, 0, 34)]
        [TestCase(UiKitRecipe.Files.ToyFill, 304, 30, 15, 15, 2, 0, 26)]
        [TestCase(UiKitRecipe.Files.ToyKnob, 70, 74, 0, 0, 7, 4, 56)]
        public void Defaults_ToyPart_AsDrawn(string file, int width, int height, int left, int right, int room, int lip, int faceHeight)
        {
            var entry = config.ToyEntryOf(file);

            Assert.AreEqual(width, entry.Width);
            Assert.AreEqual(height, entry.Height);
            Assert.AreEqual(new Vector4(left, 0f, right, 0f), entry.Border, "sliced parts stretch across only");
            Assert.AreEqual(room, entry.Room);
            Assert.AreEqual(lip, entry.Lip);
            Assert.IsNull(entry.Error());
            if (faceHeight > 0)
            {
                Assert.AreEqual(faceHeight, entry.Face.Rect.height, file);
            }
        }

        // Module 45 (D80): the panels and the card are sliced both ways, at the borders toy_kit.py writes in the manifest;
        // their faces are as drawn (panel 440 x 400, card 300 x 200).
        [TestCase(UiKitRecipe.Files.ToyPanelBlue, 496, 470, 86, 100, 86, 86, 28, 14, 440, 400)]
        [TestCase(UiKitRecipe.Files.ToyPanelRed, 496, 470, 86, 100, 86, 86, 28, 14, 440, 400)]
        [TestCase(UiKitRecipe.Files.ToyPanelMagenta, 496, 470, 86, 100, 86, 86, 28, 14, 440, 400)]
        [TestCase(UiKitRecipe.Files.ToyCardCream, 314, 220, 44, 50, 44, 44, 7, 6, 300, 200)]
        public void Defaults_ToyPartSlicedBothWays_AsDrawn(string file, int width, int height, int left, int bottom, int right, int top, int room,
            int lip, int faceWidth, int faceHeight)
        {
            var entry = config.ToyEntryOf(file);

            Assert.AreEqual(width, entry.Width);
            Assert.AreEqual(height, entry.Height);
            Assert.AreEqual(new Vector4(left, bottom, right, top), entry.Border);
            Assert.IsTrue(LoopBlast.Runtime.ToyFace.IsSlicedBothWays(entry.Border));
            Assert.AreEqual(room, entry.Room);
            Assert.AreEqual(lip, entry.Lip);
            Assert.IsNull(entry.Error());
            Assert.AreEqual(new Rect(room, room + lip, faceWidth, faceHeight), entry.Face.Rect, "the face excludes the room and the lip");
        }

        [Test]
        public void Defaults_ToyParts_OnePerFileAt60PixelsPerUnit()
        {
            Assert.AreEqual(UiKitRecipe.ToyFiles.Count, config.ToyParts.Count);
            Assert.AreEqual(37, UiKitRecipe.ToyFiles.Count, "Module 43's 18, Module 44's 8 and Module 45's 11");
            Assert.AreEqual(60f, config.ToyPixelsPerUnit);
            CollectionAssert.DoesNotContain(UiKitRecipe.ToySpriteFiles, UiKitRecipe.Files.ToyMenuBg, "the background stays out of the atlas");
            Assert.AreEqual(36, UiKitRecipe.ToySpriteFiles.Count);
            CollectionAssert.DoesNotContain(UiKitRecipe.FileNames, "toy_kit_manifest.txt");
        }

        [Test]
        public void Validate_BrokenToyParts_Named()
        {
            var serialized = new SerializedObject(config);
            var parts = serialized.FindProperty("toyParts");
            parts.GetArrayElementAtIndex(2).FindPropertyRelative("file").stringValue = UiKitRecipe.Files.ToyPillNavy;
            parts.GetArrayElementAtIndex(3).FindPropertyRelative("room").intValue = 90;
            parts.GetArrayElementAtIndex(7).FindPropertyRelative("left").intValue = 500;
            parts.GetArrayElementAtIndex(12).FindPropertyRelative("width").intValue = 4000;
            serialized.FindProperty("toyPixelsPerUnit").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("repeated", errors);
            StringAssert.Contains("no entry for " + UiKitRecipe.Files.ToyButtonSquareOrange, errors);
            StringAssert.Contains(UiKitRecipe.Files.ToyButtonRoundNavy + ": room 90", errors);
            StringAssert.Contains(UiKitRecipe.Files.ToyButtonYellow + ": the left and right border", errors);
            StringAssert.Contains(UiKitRecipe.Files.ToyGlow + " of 4000", errors);
            StringAssert.Contains("toyPixelsPerUnit", errors);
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
