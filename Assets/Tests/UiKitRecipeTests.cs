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

        [Test]
        public void FileNames_EighteenDistinct_BackgroundNotASprite()
        {
            Assert.AreEqual(18, UiKitRecipe.FileNames.Count);
            Assert.AreEqual(18, UiKitRecipe.FileNames.Distinct().Count());
            Assert.AreEqual(17, UiKitRecipe.SpriteFiles.Count);
            CollectionAssert.DoesNotContain(UiKitRecipe.SpriteFiles, UiKitRecipe.Files.Background);
        }
    }
}
