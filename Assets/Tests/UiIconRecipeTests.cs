using System;
using System.Linq;
using LoopBlast.EditorTools.Art;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 39 (D73): the UI icon recipe clears the generator's haze, keeps the shape square and centred, and sizes it.</summary>
    public sealed class UiIconRecipeTests
    {
        private const int Threshold = 8;
        private const int Size = 32;
        private const byte Haze = 4;
        private const byte Body = 200;

        // A 60 x 40 canvas: an opaque 20 x 10 body at (30, 20) inside a 1-pixel ring of haze, and haze in one corner.
        private static RgbaImage Source()
        {
            var image = RgbaImage.Blank(60, 40);
            for (var y = 19; y <= 30; y++)
            {
                for (var x = 29; x <= 50; x++)
                {
                    var isBody = x >= 30 && x < 50 && y >= 20 && y < 30;
                    image.Set(x, y, 255, 120, 0, isBody ? Body : Haze);
                }
            }

            image.Set(0, 0, 255, 0, 0, Haze);
            return image;
        }

        [Test]
        public void FileNames_TheNineIcons()
        {
            CollectionAssert.AreEquivalent(
                new[] { "coin.png", "heart.png", "chest.png", "star.png", "streak.png", "gift.png", "tab_shop.png", "tab_map.png", "tab_leaderboard.png" },
                UiIconRecipe.FileNames);
        }

        [Test]
        public void MissingFiles_NamesEveryMissingFileInOrder()
        {
            var missing = UiIconRecipe.MissingFiles(name => name != UiIconRecipe.Files.Heart && name != UiIconRecipe.Files.TabMap);

            CollectionAssert.AreEqual(new[] { UiIconRecipe.Files.Heart, UiIconRecipe.Files.TabMap }, missing);
            CollectionAssert.IsEmpty(UiIconRecipe.MissingFiles(name => true));
        }

        [Test]
        public void ClearBelow_HazeBecomesFullyTransparent_BodyKept()
        {
            var cleared = UiIconRecipe.ClearBelow(Source(), Threshold);

            Assert.AreEqual(0, cleared.Alpha(0, 0));
            Assert.AreEqual(0, cleared.Pixels[0], "the red of pixel (0, 0) cleared with its alpha");
            Assert.AreEqual(0, cleared.Alpha(29, 19));
            Assert.AreEqual(Body, cleared.Alpha(30, 20));
        }

        [Test]
        public void Process_OutputIsSquareOfTheSize()
        {
            var icon = UiIconRecipe.Process(Source(), Size, Threshold);

            Assert.AreEqual(Size, icon.Width);
            Assert.AreEqual(Size, icon.Height);
        }

        // The haze sets no bounds: the 20 x 10 body fills the width and sits centred on the square.
        [Test]
        public void Process_CroppedToTheBodyAndCentred()
        {
            var icon = UiIconRecipe.Process(Source(), Size, Threshold);

            Assert.Greater(icon.Alpha(0, Size / 2), 0, "the body reaches the left edge");
            Assert.Greater(icon.Alpha(Size - 1, Size / 2), 0, "and the right edge");
            Assert.AreEqual(0, icon.Alpha(Size / 2, 0), "transparent above the centred body");
            Assert.AreEqual(0, icon.Alpha(Size / 2, Size - 1), "and below it");
        }

        [Test]
        public void Process_NoAlphaBetweenOneAndTheThreshold()
        {
            var icon = UiIconRecipe.Process(Source(), Size, Threshold);

            var alphas = Enumerable.Range(0, icon.Width * icon.Height).Select(i => icon.Pixels[i * RgbaImage.BytesPerPixel + 3]);
            Assert.IsFalse(alphas.Any(a => a > 0 && a < Threshold));
        }

        [Test]
        public void Process_OnlyHaze_ThrowsNamingTheThreshold()
        {
            var image = RgbaImage.Blank(10, 10);
            image.Set(5, 5, 255, 255, 255, Haze);

            var error = Assert.Throws<ArgumentException>(() => UiIconRecipe.Process(image, Size, Threshold));
            StringAssert.Contains(Threshold.ToString(), error.Message);
        }
    }
}
