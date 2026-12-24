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
        public void Defaults_NoErrors()
        {
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(16, config.AlphaThreshold);
            Assert.AreEqual(128f, config.PixelsPerUnit);
            Assert.AreEqual(2048, config.AtlasMaxSize);
        }

        // Module 42 (D76): the pack pictures, medals and icons are not sliced; their output sizes.
        [Test]
        public void Defaults_KitSprites_NotSlicedAtTheirSizes()
        {
            var sizes = new[]
            {
                (UiKitRecipe.Files.CoinPack1, 256), (UiKitRecipe.Files.CoinPack2, 256), (UiKitRecipe.Files.CoinPack3, 256),
                (UiKitRecipe.Files.CoinPack4, 256), (UiKitRecipe.Files.CoinPack5, 256), (UiKitRecipe.Files.CoinPack6, 256),
                (UiKitRecipe.Files.MedalGold, 192), (UiKitRecipe.Files.MedalSilver, 192), (UiKitRecipe.Files.MedalBronze, 192),
                (UiKitRecipe.Files.IconEffects, 128), (UiKitRecipe.Files.IconGear, 96), (UiKitRecipe.Files.IconPlus, 96),
                (UiKitRecipe.Files.IconCheck, 160)
            };
            foreach (var (file, side) in sizes)
            {
                Assert.AreEqual(Vector4.zero, config.EntryOf(file).Border, file);
                Assert.AreEqual(side, config.EntryOf(file).LongestSide, file);
            }
        }

        // Module 47 (D82): each avatar is a 256 px kit sprite, not sliced.
        [Test]
        public void Defaults_Avatars_NotSliced256()
        {
            foreach (var file in UiKitRecipe.AvatarFiles)
            {
                Assert.AreEqual(Vector4.zero, config.EntryOf(file).Border, file);
                Assert.AreEqual(256, config.EntryOf(file).LongestSide, file);
            }
        }

        // Module 47: the avatar disc's lip share UiConfig's Leaderboard check uses is the kit entry's (face 84 px, lip 5 px).
        [Test]
        public void AvatarDisc_LipFraction_MatchesTheKitEntry()
        {
            var entry = config.ToyEntryOf(UiKitRecipe.Files.ToyAvatarDisc);
            var face = entry.Width - 2 * entry.Room;
            Assert.AreEqual((float)entry.Lip / face, LoopBlast.Runtime.UiConfig.AvatarDiscLipFraction, 1e-6f);
        }

        // Module 46 (D81): the import reads only the names the config lists: the 31 kit sprites (Module 47: with the 12
        // avatars; Module 53: without the three unused icons) and the 39 toy parts, no old kit name.
        [Test]
        public void FileNames_ListedNamesOnly_NoOldKitName()
        {
            CollectionAssert.AreEquivalent(UiKitRecipe.FileNames, config.FileNames);
            Assert.AreEqual(70, config.FileNames.Count);
            foreach (var old in new[] { "menu_bg.png", "node_current.png", "path.png", "button_play.png", "topbar_pill.png", "dialog_panel.png",
                         "dialog_title.png", "card_inner.png", "slider_knob.png", "badge_green.png", "medallion_frame.png" })
            {
                CollectionAssert.DoesNotContain(config.FileNames, old);
            }
        }

        // Module 46: the old kit's tier images and the path's cut border went with it.
        [Test]
        public void Module46_OldKitFieldsRemoved()
        {
            var serialized = new SerializedObject(config);

            Assert.IsNull(serialized.FindProperty("tiers"));
            Assert.IsNull(serialized.FindProperty("tierKeptSaturation"));
            Assert.IsNull(serialized.FindProperty("tierFullSaturation"));
            Assert.IsNull(serialized.FindProperty("sprites").GetArrayElementAtIndex(0).FindPropertyRelative("isBorderCut"));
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
        [TestCase(UiKitRecipe.Files.ToyAvatarDisc, 98, 103, 0, 0, 7, 5, 84)]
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
        [TestCase(UiKitRecipe.Files.ToyCardYellow, 314, 220, 44, 50, 44, 44, 7, 6, 300, 200)]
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
            Assert.AreEqual(39, UiKitRecipe.ToyFiles.Count, "Module 43's 18, Module 44's 8, Module 45's 11 and Module 46's 2");
            Assert.AreEqual(60f, config.ToyPixelsPerUnit);
            CollectionAssert.DoesNotContain(UiKitRecipe.ToySpriteFiles, UiKitRecipe.Files.ToyMenuBg, "the background stays out of the atlas");
            Assert.AreEqual(38, UiKitRecipe.ToySpriteFiles.Count);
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
            EntryNamed(sprites, UiKitRecipe.Files.IconGear).FindPropertyRelative("file").stringValue = UiKitRecipe.Files.IconPlus;
            EntryNamed(sprites, UiKitRecipe.Files.IconHome).FindPropertyRelative("longestSide").intValue = 5000;
            EntryNamed(sprites, UiKitRecipe.Files.IconSound).FindPropertyRelative("file").stringValue = "menu_bg.png";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("repeated", errors);
            StringAssert.Contains("no entry for " + UiKitRecipe.Files.IconGear, errors);
            StringAssert.Contains("Apply UI Kit Import Defaults", errors);
            StringAssert.Contains(UiKitRecipe.Files.IconHome, errors);
            StringAssert.Contains("'menu_bg.png', which is unknown", errors, "an old kit name is refused (Module 46)");
        }

        // Module 53: an entry by its file name, so a change of the list cannot shift which entry a test edits.
        private static SerializedProperty EntryNamed(SerializedProperty entries, string file)
        {
            for (var i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("file").stringValue == file)
                {
                    return entry;
                }
            }

            throw new AssertionException($"{entries.name} has no entry for {file}.");
        }
    }
}
