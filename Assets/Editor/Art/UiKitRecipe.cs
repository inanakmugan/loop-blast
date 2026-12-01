using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// The UI kit recipe (Module 40, D74), pure so it runs in tests without Unity: which source files exist, and how
    /// one becomes a kit sprite. Pixels below the alpha threshold (the generator's haze) are cleared, the image is
    /// cropped to its shape (no square padding, so a stretched part has no empty margin) and resampled so its longer
    /// side has the configured size; the threshold is applied once more after resampling. The background is opaque
    /// and goes through unchanged.
    /// </summary>
    public static class UiKitRecipe
    {
        private const byte OpaqueAlpha = 255;

        /// <summary>Source file names, also the output names.</summary>
        public static class Files
        {
            /// <summary>The screen background; opaque, outside any atlas.</summary>
            public const string Background = "menu_bg.png";

            /// <summary>The current level's node.</summary>
            public const string NodeCurrent = "node_current.png";

            /// <summary>A won level's node.</summary>
            public const string NodeWon = "node_won.png";

            /// <summary>A locked level's node.</summary>
            public const string NodeLocked = "node_locked.png";

            /// <summary>A Hard level's node.</summary>
            public const string NodeHard = "node_hard.png";

            /// <summary>A Very Hard level's node.</summary>
            public const string NodeVeryHard = "node_veryhard.png";

            /// <summary>A path segment, upright.</summary>
            public const string Path = "path.png";

            /// <summary>The wide orange button (for later screens; the map no longer uses it).</summary>
            public const string ButtonPlay = "button_play.png";

            /// <summary>The wide green button: the current node's PLAY pill.</summary>
            public const string ButtonGreen = "button_green.png";

            /// <summary>The pill boxes.</summary>
            public const string TopbarPill = "topbar_pill.png";

            /// <summary>The round navy button.</summary>
            public const string ButtonRound = "button_round.png";

            /// <summary>The round navy disc of the side buttons.</summary>
            public const string MedallionDisc = "medallion_disc.png";

            /// <summary>The red alert badge.</summary>
            public const string BadgeAlert = "badge_alert.png";

            /// <summary>The tab bar.</summary>
            public const string TabbarBg = "tabbar_bg.png";

            /// <summary>The selected tab.</summary>
            public const string TabSelected = "tab_selected.png";

            /// <summary>The settings gear.</summary>
            public const string IconGear = "icon_gear.png";

            /// <summary>The "+".</summary>
            public const string IconPlus = "icon_plus.png";

            /// <summary>The check of a won node.</summary>
            public const string IconCheck = "icon_check.png";
        }

        /// <summary>The files that become sprites of the kit atlas, in the order they are reported.</summary>
        public static IReadOnlyList<string> SpriteFiles { get; } = new[]
        {
            Files.NodeCurrent, Files.NodeWon, Files.NodeLocked, Files.NodeHard, Files.NodeVeryHard, Files.Path, Files.ButtonPlay,
            Files.ButtonGreen, Files.TopbarPill, Files.ButtonRound, Files.MedallionDisc, Files.BadgeAlert, Files.TabbarBg, Files.TabSelected,
            Files.IconGear, Files.IconPlus, Files.IconCheck
        };

        /// <summary>Every source file: the background, then the sprites.</summary>
        public static IReadOnlyList<string> FileNames { get; } = AllFiles();

        /// <summary>
        /// <paramref name="source"/> as a kit sprite whose longer side is <paramref name="longestSide"/> pixels. Throws
        /// ArgumentException when no pixel reaches <paramref name="alphaThreshold"/>.
        /// </summary>
        public static RgbaImage Process(RgbaImage source, int longestSide, int alphaThreshold)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (longestSide <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(longestSide), longestSide, "The sprite size must be positive.");
            }

            var cleared = UiIconRecipe.ClearBelow(source, alphaThreshold);
            var bounds = SpriteProcessing.AlphaBounds(cleared, 1);
            if (bounds.IsEmpty)
            {
                throw new ArgumentException($"No pixel has an alpha of at least {alphaThreshold}.");
            }

            var resampled = SpriteProcessing.FitLongest(SpriteProcessing.Crop(cleared, bounds), longestSide);
            return UiIconRecipe.ClearBelow(resampled, alphaThreshold);
        }

        /// <summary>The background as it is; throws ArgumentException when a pixel is not opaque or a side exceeds <paramref name="maxSide"/>.</summary>
        public static RgbaImage ProcessBackground(RgbaImage source, int maxSide)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (Math.Max(source.Width, source.Height) > maxSide)
            {
                throw new ArgumentException($"The background is {source.Width} x {source.Height}; its longer side may be at most {maxSide}.");
            }

            for (var p = 3; p < source.Pixels.Length; p += RgbaImage.BytesPerPixel)
            {
                if (source.Pixels[p] != OpaqueAlpha)
                {
                    throw new ArgumentException("The background must be opaque.");
                }
            }

            return source;
        }

        /// <summary>
        /// Why a slice border does not fit an output of <paramref name="width"/> x <paramref name="height"/> pixels, or
        /// null: no side may be negative, and opposite sides must leave at least one pixel to stretch.
        /// </summary>
        public static string BorderError(int width, int height, int left, int bottom, int right, int top)
        {
            if (left < 0 || bottom < 0 || right < 0 || top < 0)
            {
                return $"the border ({left}, {bottom}, {right}, {top}) has a negative side.";
            }

            if (left + right >= width)
            {
                return $"the left and right border ({left} + {right}) leave nothing of the {width} px width.";
            }

            return bottom + top >= height ? $"the bottom and top border ({bottom} + {top}) leave nothing of the {height} px height." : null;
        }

        /// <summary>
        /// <paramref name="image"/> without its border: the plain middle only. The path is drawn from it in short pieces
        /// along a curve, so the sprite must not carry the round ends. The border must fit (<see cref="BorderError"/>).
        /// </summary>
        public static RgbaImage CutBorder(RgbaImage image, int left, int bottom, int right, int top)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            return SpriteProcessing.Crop(image, new PixelRect(left, top, image.Width - left - right, image.Height - bottom - top));
        }

        /// <summary>The smallest power of two that holds <paramref name="side"/> pixels (an importer's max size).</summary>
        public static int PowerOfTwoFor(int side, int smallest)
        {
            var size = smallest;
            while (size < side)
            {
                size *= 2;
            }

            return size;
        }

        private static IReadOnlyList<string> AllFiles()
        {
            var names = new List<string> { Files.Background };
            names.AddRange(SpriteFiles);
            return names;
        }
    }
}
