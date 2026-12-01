using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// The UI icon recipe (Module 39, D73), pure so it runs in tests without Unity: which nine source files exist,
    /// and how one source becomes an icon. The generated sources carry a faint, almost transparent haze around the
    /// shape; every pixel with alpha below the threshold becomes fully transparent, the image is cut to the box of
    /// what is left, padded to a centred square so the icon keeps its proportions, and resampled to the output size
    /// with premultiplied area averaging (no edge fringe). The threshold is applied once more after resampling, so
    /// no output pixel has an alpha between 1 and the threshold.
    /// </summary>
    public static class UiIconRecipe
    {
        /// <summary>Source file names, also the output names.</summary>
        public static class Files
        {
            /// <summary>The coin.</summary>
            public const string Coin = "coin.png";

            /// <summary>The heart.</summary>
            public const string Heart = "heart.png";

            /// <summary>The Win Streak chest.</summary>
            public const string Chest = "chest.png";

            /// <summary>The Pixel Pass star.</summary>
            public const string Star = "star.png";

            /// <summary>The Win Streak flame.</summary>
            public const string Streak = "streak.png";

            /// <summary>The Daily button's gift.</summary>
            public const string Gift = "gift.png";

            /// <summary>The Shop tab.</summary>
            public const string TabShop = "tab_shop.png";

            /// <summary>The Map tab.</summary>
            public const string TabMap = "tab_map.png";

            /// <summary>The Leaderboard tab.</summary>
            public const string TabLeaderboard = "tab_leaderboard.png";
        }

        /// <summary>Every source file, in the order they are reported.</summary>
        public static IReadOnlyList<string> FileNames { get; } = new[]
        {
            Files.Coin, Files.Heart, Files.Chest, Files.Star, Files.Streak, Files.Gift, Files.TabShop, Files.TabMap, Files.TabLeaderboard
        };

        /// <summary>The source files <paramref name="exists"/> does not find, in <see cref="FileNames"/> order; empty when all are there.</summary>
        public static IReadOnlyList<string> MissingFiles(Func<string, bool> exists) => MissingFiles(FileNames, exists);

        /// <summary>The <paramref name="names"/> that <paramref name="exists"/> does not find, in their order (shared with the UI kit).</summary>
        public static IReadOnlyList<string> MissingFiles(IReadOnlyList<string> names, Func<string, bool> exists)
        {
            if (names == null)
            {
                throw new ArgumentNullException(nameof(names));
            }

            if (exists == null)
            {
                throw new ArgumentNullException(nameof(exists));
            }

            var missing = new List<string>();
            foreach (var name in names)
            {
                if (!exists(name))
                {
                    missing.Add(name);
                }
            }

            return missing;
        }

        /// <summary>
        /// <paramref name="source"/> as an icon of <paramref name="outputSize"/> square pixels (see the class
        /// summary). Throws ArgumentException when no pixel reaches <paramref name="alphaThreshold"/>.
        /// </summary>
        public static RgbaImage Process(RgbaImage source, int outputSize, int alphaThreshold)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (outputSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(outputSize), outputSize, "The icon size must be positive.");
            }

            var cleared = ClearBelow(source, alphaThreshold);
            var bounds = SpriteProcessing.AlphaBounds(cleared, 1);
            if (bounds.IsEmpty)
            {
                throw new ArgumentException($"No pixel has an alpha of at least {alphaThreshold}.");
            }

            var square = CenteredSquare(cleared, bounds);
            var resampled = SpriteProcessing.Resample(square, outputSize, outputSize);
            return ClearBelow(resampled, alphaThreshold);
        }

        /// <summary>A copy of <paramref name="image"/> with every pixel whose alpha is below <paramref name="alphaThreshold"/> set to (0, 0, 0, 0).</summary>
        public static RgbaImage ClearBelow(RgbaImage image, int alphaThreshold)
        {
            var pixels = (byte[])image.Pixels.Clone();
            for (var p = 0; p < pixels.Length; p += RgbaImage.BytesPerPixel)
            {
                if (pixels[p + 3] < alphaThreshold)
                {
                    Array.Clear(pixels, p, RgbaImage.BytesPerPixel);
                }
            }

            return new RgbaImage(image.Width, image.Height, pixels);
        }

        // The pixels inside bounds, centred on a transparent square as wide as the longer side.
        private static RgbaImage CenteredSquare(RgbaImage image, PixelRect bounds)
        {
            var side = Math.Max(bounds.Width, bounds.Height);
            var result = RgbaImage.Blank(side, side);
            var offsetX = (side - bounds.Width) / 2;
            var offsetY = (side - bounds.Height) / 2;
            for (var y = 0; y < bounds.Height; y++)
            {
                Array.Copy(
                    image.Pixels, ((bounds.Y + y) * image.Width + bounds.X) * RgbaImage.BytesPerPixel,
                    result.Pixels, ((offsetY + y) * side + offsetX) * RgbaImage.BytesPerPixel,
                    bounds.Width * RgbaImage.BytesPerPixel);
            }

            return result;
        }
    }
}
