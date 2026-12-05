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

        [Test]
        public void CutBorder_KeepsTheMiddle()
        {
            var image = RgbaImage.Blank(10, 20);
            image.Set(2, 3, 9, 8, 7, 255);

            var result = UiKitRecipe.CutBorder(image, 2, 5, 1, 3);

            Assert.AreEqual(7, result.Width);
            Assert.AreEqual(12, result.Height);
            Assert.AreEqual(255, result.Alpha(0, 0), "left 2, top 3");
        }

        // Module 40's eighteen, Module 41's eighteen, Module 42's thirteen, Module 43's eighteen, Module 44's eight and
        // Module 45's eleven toy parts.
        [Test]
        public void FileNames_EightySixDistinct_BackgroundNotASprite()
        {
            Assert.AreEqual(86, UiKitRecipe.FileNames.Count);
            Assert.AreEqual(86, UiKitRecipe.FileNames.Distinct().Count());
            Assert.AreEqual(48, UiKitRecipe.SpriteFiles.Count);
            CollectionAssert.DoesNotContain(UiKitRecipe.SpriteFiles, UiKitRecipe.Files.Background);
        }

        // Module 43 (D78): every toy part, and only those, carries the prefix; no old kit file does.
        [Test]
        public void ToyFiles_AllPrefixed_NoOldKitFileIs()
        {
            Assert.IsTrue(UiKitRecipe.ToyFiles.All(UiKitRecipe.IsToy));
            Assert.IsFalse(UiKitRecipe.SpriteFiles.Any(UiKitRecipe.IsToy));
            Assert.IsFalse(UiKitRecipe.IsToy(UiKitRecipe.Files.Background));
            Assert.IsFalse(UiKitRecipe.IsToy(null));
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

        // Module 42 (D76): the pack pictures, medals, pause and effects icons and booster badges are kit sprites.
        [Test]
        public void SpriteFiles_Module42Images()
        {
            CollectionAssert.IsSubsetOf(new[]
            {
                "coin_pack_1.png", "coin_pack_2.png", "coin_pack_3.png", "coin_pack_4.png", "coin_pack_5.png", "coin_pack_6.png",
                "medal_gold.png", "medal_silver.png", "medal_bronze.png", "icon_pause.png", "icon_effects.png", "badge_blue.png", "badge_green.png"
            }, UiKitRecipe.SpriteFiles);
        }

        // Module 41: the tier images are made by the import, so they are never asked for as sources.
        [Test]
        public void TierFiles_FourDistinct_NoSources()
        {
            Assert.AreEqual(4, UiKitRecipe.TierFiles.Distinct().Count());
            CollectionAssert.IsEmpty(UiKitRecipe.TierFiles.Intersect(UiKitRecipe.FileNames));
        }

        // A blue frame with a lavender face, a white highlight and a clear corner.
        private static RgbaImage Frame()
        {
            var image = RgbaImage.Blank(4, 4);
            for (var y = 0; y < 4; y++)
            {
                for (var x = 0; x < 4; x++)
                {
                    image.Set(x, y, 0, 100, 250, 255);
                }
            }

            image.Set(0, 0, 0, 0, 0, 0);
            image.Set(1, 1, 0xE8, 0xE6, 0xFB, 255);
            image.Set(2, 1, 255, 255, 255, 255);
            return image;
        }

        [Test]
        public void ShiftHue_FrameTakesTheHue_FaceHighlightAndAlphaKept()
        {
            var source = Frame();

            var result = UiKitRecipe.ShiftHue(source, 0.0, 1.0, 1.0, 0.2, 0.35);

            Assert.AreEqual((250, 0, 0), Pixel(result, 3, 3), "blue to red, saturation and value kept");
            Assert.AreEqual(Pixel(source, 1, 1), Pixel(result, 1, 1), "the light face");
            Assert.AreEqual(Pixel(source, 2, 1), Pixel(result, 2, 1), "the highlight");
            Assert.AreEqual(0, result.Alpha(0, 0));
            Assert.AreEqual(255, result.Alpha(3, 3));
            Assert.AreEqual((0, 100, 250), Pixel(source, 3, 3), "the source is untouched");
        }

        [Test]
        public void ShiftHue_ValueAndSaturationFactors_Applied()
        {
            var result = UiKitRecipe.ShiftHue(Frame(), 0.0, 0.5, 0.8, 0.2, 0.35);

            Assert.AreEqual((200, 100, 100), Pixel(result, 3, 3));
        }

        // Shades keep their distance in hue: a pixel 20 degrees off the main hue stays 20 degrees off.
        [Test]
        public void ShiftHue_ShadesKeepTheirDistance()
        {
            var image = Frame();
            image.Set(3, 0, 0, 183, 250, 255);

            var result = UiKitRecipe.ShiftHue(image, 120.0, 1.0, 1.0, 0.2, 0.35);

            Assert.AreEqual((0, 250, 0), Pixel(result, 3, 3));
            Assert.AreEqual((83, 250, 0), Pixel(result, 3, 0), "hue 196 was 20 under the main 216; now 100, 20 under 120");
        }

        // Between the two saturations a pixel takes a share of the change, so no edge shows.
        [Test]
        public void ShiftHue_BetweenTheSaturations_PartOfTheChange()
        {
            var image = Frame();
            image.Set(3, 0, 180, 200, 250, 255);

            var shifted = Pixel(UiKitRecipe.ShiftHue(image, 0.0, 1.0, 1.0, 0.2, 0.36), 3, 0);

            Assert.Greater(shifted.Item1, 180);
            Assert.Less(shifted.Item1, 250);
            Assert.Less(shifted.Item3, 250);
        }

        [Test]
        public void ShiftHue_NoColour_ThrowsOrBadSaturations_Throws()
        {
            var grey = RgbaImage.Blank(2, 2);
            grey.Set(0, 0, 120, 120, 120, 255);

            Assert.Throws<ArgumentException>(() => UiKitRecipe.ShiftHue(grey, 0.0, 1.0, 1.0, 0.2, 0.35));
            Assert.Throws<ArgumentException>(() => UiKitRecipe.ShiftHue(Frame(), 0.0, 1.0, 1.0, 0.35, 0.35));
        }

        [Test]
        public void MainHue_MostCommonColouredPixel()
        {
            Assert.AreEqual(216, UiKitRecipe.MainHue(Frame(), 0.35));
        }

        private static (int, int, int) Pixel(RgbaImage image, int x, int y)
        {
            var p = (y * image.Width + x) * RgbaImage.BytesPerPixel;
            return (image.Pixels[p], image.Pixels[p + 1], image.Pixels[p + 2]);
        }
    }
}
