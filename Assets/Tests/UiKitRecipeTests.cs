using System;
using System.Linq;
using LoopBlast.EditorTools.Art;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 40 (D74): the UI kit recipe on plain pixel arrays.</summary>
    public sealed class UiKitRecipeTests
    {
        private const int Threshold = 16;
        private const byte Haze = 10;

        // A clear 100 x 60 image with haze in the corner and an opaque 40 x 20 box at (30, 10).
        private static RgbaImage Box()
        {
            var image = RgbaImage.Blank(100, 60);
            image.Set(0, 0, 255, 255, 0, Haze);
            for (var y = 10; y < 30; y++)
            {
                for (var x = 30; x < 70; x++)
                {
                    image.Set(x, y, 200, 100, 0, 255);
                }
            }

            return image;
        }

        // Cropped to the shape itself: no square padding, the haze neither kept nor counted.
        [Test]
        public void Process_CropsToTheShape_LongestSideAsAsked()
        {
            var result = UiKitRecipe.Process(Box(), 20, Threshold);

            Assert.AreEqual(20, result.Width);
            Assert.AreEqual(10, result.Height);
            Assert.AreEqual(255, result.Alpha(0, 0));
            Assert.AreEqual(255, result.Alpha(19, 9));
        }

        [Test]
        public void Process_NoPixelBelowTheThresholdLeft()
        {
            var image = Box();
            image.Set(30, 10, 200, 100, 0, 20);

            var result = UiKitRecipe.Process(image, 15, Threshold);

            for (var i = 3; i < result.Pixels.Length; i += RgbaImage.BytesPerPixel)
            {
                Assert.IsTrue(result.Pixels[i] == 0 || result.Pixels[i] >= Threshold);
            }
        }

        [Test]
        public void Process_OnlyHaze_Throws()
        {
            var image = RgbaImage.Blank(8, 8);
            image.Set(2, 2, 255, 255, 255, Haze);

            Assert.Throws<ArgumentException>(() => UiKitRecipe.Process(image, 8, Threshold));
        }

        [Test]
        public void ProcessBackground_Opaque_Unchanged()
        {
            var image = RgbaImage.Blank(4, 6);
            for (var i = 3; i < image.Pixels.Length; i += RgbaImage.BytesPerPixel)
            {
                image.Pixels[i] = 255;
            }

            Assert.AreSame(image, UiKitRecipe.ProcessBackground(image, 64));
        }

        [Test]
        public void ProcessBackground_TransparentOrTooLarge_Throws()
        {
            Assert.Throws<ArgumentException>(() => UiKitRecipe.ProcessBackground(RgbaImage.Blank(4, 6), 64));
            Assert.Throws<ArgumentException>(() => UiKitRecipe.ProcessBackground(RgbaImage.Blank(4, 6), 5));
        }

        [Test]
        public void BorderError_FitsOrNamesTheSide()
        {
            Assert.IsNull(UiKitRecipe.BorderError(100, 50, 40, 0, 40, 0));
            StringAssert.Contains("width", UiKitRecipe.BorderError(100, 50, 60, 0, 40, 0));
            StringAssert.Contains("height", UiKitRecipe.BorderError(100, 50, 0, 25, 0, 25));
            StringAssert.Contains("negative", UiKitRecipe.BorderError(100, 50, -1, 0, 0, 0));
        }

        [TestCase(96, 128)]
        [TestCase(128, 128)]
        [TestCase(690, 1024)]
        [TestCase(5, 32)]
        public void PowerOfTwoFor_SmallestThatHolds(int side, int expected)
        {
            Assert.AreEqual(expected, UiKitRecipe.PowerOfTwoFor(side, 32));
        }

        // Module 46 (D81): the icons, pack pictures and medals left of the old kit (19 since Module 53 dropped the three
        // unused icons), and the 39 toy parts (Module 43's eighteen, Module 44's eight, Module 45's eleven and Module 46's
        // two). Module 47 (D82): the 12 avatars join the kit sprites.
        [Test]
        public void FileNames_SeventyDistinct_ThirtyOneKitSprites()
        {
            Assert.AreEqual(70, UiKitRecipe.FileNames.Count);
            Assert.AreEqual(70, UiKitRecipe.FileNames.Distinct().Count());
            Assert.AreEqual(31, UiKitRecipe.SpriteFiles.Count);
            Assert.AreEqual(39, UiKitRecipe.ToyFiles.Count);
            CollectionAssert.DoesNotContain(UiKitRecipe.ToySpriteFiles, UiKitRecipe.Files.ToyMenuBg);
        }

        // Module 46 (D81): the old kit's names are gone; every kit sprite left is an icon, a coin pack or a medal.
        [Test]
        public void SpriteFiles_OnlyIconsPacksAndMedals()
        {
            foreach (var name in UiKitRecipe.SpriteFiles)
            {
                Assert.IsTrue(name.StartsWith("icon_") || name.StartsWith("coin_pack_") || name.StartsWith("medal_") || name.StartsWith("avatar_"), name);
            }

            foreach (var old in new[] { "menu_bg.png", "path.png", "topbar_pill.png", "dialog_panel.png", "dialog_title.png", "card_inner.png", "badge_blue.png" })
            {
                CollectionAssert.DoesNotContain(UiKitRecipe.FileNames, old);
            }
        }

        // Module 47 (D82): the 12 avatars, in AvatarOf order, are kit sprites (kit atlas, not toy parts); the sheet is not imported.
        [Test]
        public void AvatarFiles_TwelveKitSprites_SheetNotImported()
        {
            Assert.AreEqual(12, UiKitRecipe.AvatarFiles.Count);
            for (var i = 0; i < UiKitRecipe.AvatarFiles.Count; i++)
            {
                var file = UiKitRecipe.AvatarFiles[i];
                Assert.AreEqual($"avatar_{i + 1:00}.png", file);
                CollectionAssert.Contains(UiKitRecipe.SpriteFiles, file);
                Assert.IsFalse(UiKitRecipe.IsToy(file), file);
            }

            CollectionAssert.DoesNotContain(UiKitRecipe.FileNames, "avatars_sheet.png");
        }

        // Module 46: the two new parts are toy parts packed into the toy atlas.
        [Test]
        public void ToyFiles_CardYellowAndAvatarDisc()
        {
            CollectionAssert.Contains(UiKitRecipe.ToySpriteFiles, "toy_card_yellow.png");
            CollectionAssert.Contains(UiKitRecipe.ToySpriteFiles, "toy_avatar_disc.png");
        }

        // Module 43 (D78): every toy part, and only those, carries the prefix; no other kit file does.
        [Test]
        public void ToyFiles_AllPrefixed_NoOldKitFileIs()
        {
            Assert.IsTrue(UiKitRecipe.ToyFiles.All(UiKitRecipe.IsToy));
            Assert.IsFalse(UiKitRecipe.SpriteFiles.Any(UiKitRecipe.IsToy));
            Assert.IsFalse(UiKitRecipe.IsToy(null));
            Assert.IsTrue(UiKitRecipe.IsBackground(UiKitRecipe.Files.ToyMenuBg));
            CollectionAssert.IsSubsetOf(UiKitRecipe.ToyFiles, UiKitRecipe.FileNames);
        }

        // Module 43: a toy part goes through as drawn: the soft shadow's faint pixels are kept, nothing is cropped or resampled.
        [Test]
        public void ProcessToy_AsDrawn_HazeKeptSizeKept()
        {
            var source = Box();

            var result = UiKitRecipe.ProcessToy(source, 100, 60);

            Assert.AreSame(source, result);
            Assert.AreEqual(Haze, result.Alpha(0, 0), "the faint pixel stays");
            Assert.AreEqual(100, result.Width);
            Assert.AreEqual(60, result.Height);
        }

        // A toy part of another size than its config entry is refused: it is never resampled to fit.
        [Test]
        public void ProcessToy_OtherSize_ThrowsNamingBothSizes()
        {
            var exception = Assert.Throws<ArgumentException>(() => UiKitRecipe.ProcessToy(Box(), 128, 134));

            StringAssert.Contains("100 x 60", exception.Message);
            StringAssert.Contains("128 x 134", exception.Message);
        }

        // Module 42 (D76): the pack pictures, medals and the effects icon are kit sprites.
        [Test]
        public void SpriteFiles_Module42Images()
        {
            CollectionAssert.IsSubsetOf(new[]
            {
                "coin_pack_1.png", "coin_pack_2.png", "coin_pack_3.png", "coin_pack_4.png", "coin_pack_5.png", "coin_pack_6.png",
                "medal_gold.png", "medal_silver.png", "medal_bronze.png", "icon_effects.png"
            }, UiKitRecipe.SpriteFiles);
        }
    }
}
