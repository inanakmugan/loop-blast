using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// The UI kit recipe (Module 40, D74), pure so it runs in tests without Unity: which source files exist, and how
    /// one becomes a kit sprite. Pixels below the alpha threshold (the generator's haze) are cleared, the image is
    /// cropped to its shape (no square padding, so a stretched part has no empty margin) and resampled so its longer
    /// side has the configured size; the threshold is applied once more after resampling. The background is opaque
    /// and goes through unchanged. Module 43 (D78): toy parts go through unchanged too (<see cref="ProcessToy"/>), so
    /// their baked soft shadow and their slice borders hold.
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

            /// <summary>The dialog frame with its light face (Module 41, D75).</summary>
            public const string DialogPanel = "dialog_panel.png";

            /// <summary>The title ribbon across a dialog's top edge.</summary>
            public const string DialogTitle = "dialog_title.png";

            /// <summary>The white card of rows and boxes.</summary>
            public const string CardInner = "card_inner.png";

            /// <summary>The track of progress bars and sliders.</summary>
            public const string ProgressTrack = "progress_track.png";

            /// <summary>The white fill of progress bars and sliders; tinted per use.</summary>
            public const string ProgressFill = "progress_fill.png";

            /// <summary>The slider's knob.</summary>
            public const string SliderKnob = "slider_knob.png";

            /// <summary>The wide blue button: a dialog's second action.</summary>
            public const string ButtonBlue = "button_blue.png";

            /// <summary>The wide red button: leaving, giving up.</summary>
            public const string ButtonRed = "button_red.png";

            /// <summary>The wide grey button: disabled.</summary>
            public const string ButtonGrey = "button_grey.png";

            /// <summary>The round red button: close.</summary>
            public const string ButtonRoundRed = "button_round_red.png";

            /// <summary>The close "X".</summary>
            public const string IconClose = "icon_close.png";

            /// <summary>Resume.</summary>
            public const string IconResume = "icon_resume.png";

            /// <summary>Restart.</summary>
            public const string IconRestart = "icon_restart.png";

            /// <summary>Back to the map.</summary>
            public const string IconHome = "icon_home.png";

            /// <summary>Sound on; also the effects row.</summary>
            public const string IconSound = "icon_sound.png";

            /// <summary>Sound off.</summary>
            public const string IconSoundOff = "icon_sound_off.png";

            /// <summary>The music row.</summary>
            public const string IconMusic = "icon_music.png";

            /// <summary>Haptics (no row shows it yet, D54).</summary>
            public const string IconVibration = "icon_vibration.png";

            /// <summary>The smallest coin pack's art (Module 42, D76): a small stack of coins.</summary>
            public const string CoinPack1 = "coin_pack_1.png";

            /// <summary>The second coin pack's art.</summary>
            public const string CoinPack2 = "coin_pack_2.png";

            /// <summary>The third coin pack's art.</summary>
            public const string CoinPack3 = "coin_pack_3.png";

            /// <summary>The fourth coin pack's art.</summary>
            public const string CoinPack4 = "coin_pack_4.png";

            /// <summary>The fifth coin pack's art.</summary>
            public const string CoinPack5 = "coin_pack_5.png";

            /// <summary>The largest coin pack's art: a full treasure chest.</summary>
            public const string CoinPack6 = "coin_pack_6.png";

            /// <summary>The leaderboard's first place.</summary>
            public const string MedalGold = "medal_gold.png";

            /// <summary>The leaderboard's second place.</summary>
            public const string MedalSilver = "medal_silver.png";

            /// <summary>The leaderboard's third place.</summary>
            public const string MedalBronze = "medal_bronze.png";

            /// <summary>The level screen's pause icon.</summary>
            public const string IconPause = "icon_pause.png";

            /// <summary>The effects row's sparkle.</summary>
            public const string IconEffects = "icon_effects.png";

            /// <summary>The blue badge of a booster's count.</summary>
            public const string BadgeBlue = "badge_blue.png";

            /// <summary>The green badge of an empty booster's "+".</summary>
            public const string BadgeGreen = "badge_green.png";

            /// <summary>The frame of a Hard level's dialogs; derived from <see cref="DialogPanel"/>, not a source.</summary>
            public const string DialogPanelHard = "dialog_panel_hard.png";

            /// <summary>The frame of a Very Hard level's dialogs; derived.</summary>
            public const string DialogPanelVeryHard = "dialog_panel_veryhard.png";

            /// <summary>The ribbon of a Hard level's dialogs; derived from <see cref="DialogTitle"/>.</summary>
            public const string DialogTitleHard = "dialog_title_hard.png";

            /// <summary>The ribbon of a Very Hard level's dialogs; derived.</summary>
            public const string DialogTitleVeryHard = "dialog_title_veryhard.png";

            /// <summary>The menus' toy background (Module 43): opaque, outside any atlas.</summary>
            public const string ToyMenuBg = "toy_menu_bg.png";

            /// <summary>The top bar's navy pill.</summary>
            public const string ToyPillNavy = "toy_pill_navy.png";

            /// <summary>The square orange "+" button.</summary>
            public const string ToyButtonSquareOrange = "toy_button_square_orange.png";

            /// <summary>The round navy button (Settings, Dev).</summary>
            public const string ToyButtonRoundNavy = "toy_button_round_navy.png";

            /// <summary>The round blue side button.</summary>
            public const string ToyButtonRoundBlue = "toy_button_round_blue.png";

            /// <summary>The navy label plate.</summary>
            public const string ToyPlateNavy = "toy_plate_navy.png";

            /// <summary>The red alert badge.</summary>
            public const string ToyBadgeRed = "toy_badge_red.png";

            /// <summary>The yellow Play button.</summary>
            public const string ToyButtonYellow = "toy_button_yellow.png";

            /// <summary>The path strip up to the current node.</summary>
            public const string ToyPathGold = "toy_path_gold.png";

            /// <summary>The path strip ahead of the current node.</summary>
            public const string ToyPathCream = "toy_path_cream.png";

            /// <summary>The tab bar strip.</summary>
            public const string ToyTabbar = "toy_tabbar.png";

            /// <summary>The raised selected tab.</summary>
            public const string ToyTabSelected = "toy_tab_selected.png";

            /// <summary>The current node's glow.</summary>
            public const string ToyGlow = "toy_glow.png";

            /// <summary>The current node.</summary>
            public const string ToyNodeCurrent = "toy_node_current.png";

            /// <summary>A won node.</summary>
            public const string ToyNodeWon = "toy_node_won.png";

            /// <summary>A locked node.</summary>
            public const string ToyNodeLocked = "toy_node_locked.png";

            /// <summary>A Hard node.</summary>
            public const string ToyNodeHard = "toy_node_hard.png";

            /// <summary>A Very Hard node.</summary>
            public const string ToyNodeVeryHard = "toy_node_veryhard.png";

            /// <summary>The level screen's yellow pause button, its bars drawn in (Module 44).</summary>
            public const string ToyButtonPause = "toy_button_pause.png";

            /// <summary>The level title plate of a normal level; sliced across (Module 44, D79).</summary>
            public const string ToyPlatePurple = "toy_plate_purple.png";

            /// <summary>The level title plate of a Hard level; sliced across.</summary>
            public const string ToyPlateRed = "toy_plate_red.png";

            /// <summary>The level title plate of a Very Hard level; sliced across.</summary>
            public const string ToyPlateMagenta = "toy_plate_magenta.png";

            /// <summary>A recessed Slot well (Module 44).</summary>
            public const string ToySlot = "toy_slot.png";

            /// <summary>The flat indigo disc under a booster's icon (Module 44, D79 as updated).</summary>
            public const string ToyDisc = "toy_disc.png";

            /// <summary>A booster's navy count badge; sliced across.</summary>
            public const string ToyBadgeCountNavy = "toy_badge_count_navy.png";

            /// <summary>An empty booster's green "+" badge; sliced across.</summary>
            public const string ToyBadgeCountGreen = "toy_badge_count_green.png";

            /// <summary>The blue dialog panel (Module 45, D80); sliced both ways.</summary>
            public const string ToyPanelBlue = "toy_panel_blue.png";

            /// <summary>The dialog panel of a Hard level; sliced both ways.</summary>
            public const string ToyPanelRed = "toy_panel_red.png";

            /// <summary>The dialog panel of a Very Hard level; sliced both ways.</summary>
            public const string ToyPanelMagenta = "toy_panel_magenta.png";

            /// <summary>The cream card of rows, boxes and event cards; sliced both ways.</summary>
            public const string ToyCardCream = "toy_card_cream.png";

            /// <summary>The blue second-action button; sliced across.</summary>
            public const string ToyButtonBlue = "toy_button_blue.png";

            /// <summary>The red leave button; sliced across.</summary>
            public const string ToyButtonRed = "toy_button_red.png";

            /// <summary>The grey disabled button; sliced across.</summary>
            public const string ToyButtonGrey = "toy_button_grey.png";

            /// <summary>The red close button with its white X drawn in.</summary>
            public const string ToyButtonClose = "toy_button_close.png";

            /// <summary>The dark track of bars and sliders; sliced across.</summary>
            public const string ToyTrack = "toy_track.png";

            /// <summary>The white fill of bars and sliders, tinted per use; sliced across.</summary>
            public const string ToyFill = "toy_fill.png";

            /// <summary>The slider's knob.</summary>
            public const string ToyKnob = "toy_knob.png";
        }

        /// <summary>The prefix of every toy part (D78); such files are imported as drawn.</summary>
        public const string ToyPrefix = "toy_";

        /// <summary>
        /// The toy parts drawn by Tools/ToyKit/toy_kit.py (Module 43, D78), background first. Imported as drawn: no haze
        /// clearing, crop or resample. The manifest the script writes beside them is not one of them.
        /// </summary>
        public static IReadOnlyList<string> ToyFiles { get; } = new[]
        {
            Files.ToyMenuBg, Files.ToyPillNavy, Files.ToyButtonSquareOrange, Files.ToyButtonRoundNavy, Files.ToyButtonRoundBlue,
            Files.ToyPlateNavy, Files.ToyBadgeRed, Files.ToyButtonYellow, Files.ToyPathGold, Files.ToyPathCream, Files.ToyTabbar,
            Files.ToyTabSelected, Files.ToyGlow, Files.ToyNodeCurrent, Files.ToyNodeWon, Files.ToyNodeLocked, Files.ToyNodeHard,
            Files.ToyNodeVeryHard,
            Files.ToyButtonPause, Files.ToyPlatePurple, Files.ToyPlateRed, Files.ToyPlateMagenta, Files.ToySlot, Files.ToyDisc,
            Files.ToyBadgeCountNavy, Files.ToyBadgeCountGreen,
            Files.ToyPanelBlue, Files.ToyPanelRed, Files.ToyPanelMagenta, Files.ToyCardCream, Files.ToyButtonBlue, Files.ToyButtonRed,
            Files.ToyButtonGrey, Files.ToyButtonClose, Files.ToyTrack, Files.ToyFill, Files.ToyKnob
        };

        /// <summary>The toy parts packed into the toy atlas: every one but the background.</summary>
        public static IReadOnlyList<string> ToySpriteFiles { get; } = ToyAtlasFiles();

        /// <summary>Whether <paramref name="name"/> is a toy part.</summary>
        public static bool IsToy(string name) => name != null && name.StartsWith(ToyPrefix, StringComparison.Ordinal);

        /// <summary>
        /// A toy part as it is written: the source unchanged. Throws ArgumentException when it is not exactly
        /// <paramref name="width"/> x <paramref name="height"/> pixels, since a toy part is never resampled.
        /// </summary>
        public static RgbaImage ProcessToy(RgbaImage source, int width, int height)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (source.Width != width || source.Height != height)
            {
                throw new ArgumentException($"is {source.Width} x {source.Height} px; the kit config expects {width} x {height} (toy parts are never resampled).");
            }

            return source;
        }

        /// <summary>The files that become sprites of the kit atlas, in the order they are reported.</summary>
        public static IReadOnlyList<string> SpriteFiles { get; } = new[]
        {
            Files.NodeCurrent, Files.NodeWon, Files.NodeLocked, Files.NodeHard, Files.NodeVeryHard, Files.Path, Files.ButtonPlay,
            Files.ButtonGreen, Files.TopbarPill, Files.ButtonRound, Files.MedallionDisc, Files.BadgeAlert, Files.TabbarBg, Files.TabSelected,
            Files.IconGear, Files.IconPlus, Files.IconCheck,
            Files.DialogPanel, Files.DialogTitle, Files.CardInner, Files.ProgressTrack, Files.ProgressFill, Files.SliderKnob,
            Files.ButtonBlue, Files.ButtonRed, Files.ButtonGrey, Files.ButtonRoundRed, Files.IconClose, Files.IconResume, Files.IconRestart,
            Files.IconHome, Files.IconSound, Files.IconSoundOff, Files.IconMusic, Files.IconVibration,
            Files.CoinPack1, Files.CoinPack2, Files.CoinPack3, Files.CoinPack4, Files.CoinPack5, Files.CoinPack6, Files.MedalGold,
            Files.MedalSilver, Files.MedalBronze, Files.IconPause, Files.IconEffects, Files.BadgeBlue, Files.BadgeGreen
        };

        /// <summary>
        /// The tier images (Module 41, D67, D75): made by the import from a kit sprite (<see cref="ShiftHue"/>), without a
        /// source file of their own, and packed into their own atlas.
        /// </summary>
        public static IReadOnlyList<string> TierFiles { get; } = new[]
        {
            Files.DialogPanelHard, Files.DialogPanelVeryHard, Files.DialogTitleHard, Files.DialogTitleVeryHard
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

        /// <summary>
        /// A copy of <paramref name="image"/> in another colour family (Module 41): every coloured pixel's hue moves by
        /// what brings the image's main hue (<see cref="MainHue"/>) to <paramref name="targetHue"/> degrees, and its
        /// saturation and value are scaled. Pixels of saturation up to <paramref name="keptSaturation"/> (a light face,
        /// white highlights) stay exactly as they are, pixels from <paramref name="fullSaturation"/> on take the whole
        /// change, and those between a share of it, so no edge shows. Alpha stays.
        /// </summary>
        public static RgbaImage ShiftHue(RgbaImage image, double targetHue, double saturationFactor, double valueFactor, double keptSaturation,
            double fullSaturation)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            if (!(keptSaturation >= 0.0 && fullSaturation > keptSaturation))
            {
                throw new ArgumentException($"The full saturation {fullSaturation} must be above the kept one {keptSaturation}.");
            }

            var delta = targetHue - MainHue(image, fullSaturation);
            var result = new RgbaImage(image.Width, image.Height, (byte[])image.Pixels.Clone());
            var pixels = result.Pixels;
            for (var p = 0; p < pixels.Length; p += RgbaImage.BytesPerPixel)
            {
                if (pixels[p + 3] == 0)
                {
                    continue;
                }

                ToHsv(pixels[p], pixels[p + 1], pixels[p + 2], out var hue, out var saturation, out var value);
                var share = Math.Min(1.0, (saturation - keptSaturation) / (fullSaturation - keptSaturation));
                if (share <= 0.0)
                {
                    continue;
                }

                FromHsv(hue + delta, Math.Min(1.0, saturation * saturationFactor), Math.Min(1.0, value * valueFactor), out var r, out var g, out var b);
                pixels[p] = Mix(pixels[p], r, share);
                pixels[p + 1] = Mix(pixels[p + 1], g, share);
                pixels[p + 2] = Mix(pixels[p + 2], b, share);
            }

            return result;
        }

        /// <summary>
        /// The hue most of the image has, in whole degrees: the most common one among visible pixels of at least
        /// <paramref name="minSaturation"/>. Throws ArgumentException when no pixel is that saturated.
        /// </summary>
        public static int MainHue(RgbaImage image, double minSaturation)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            var counts = new int[HueDegrees];
            var total = 0;
            for (var p = 0; p < image.Pixels.Length; p += RgbaImage.BytesPerPixel)
            {
                if (image.Pixels[p + 3] == 0)
                {
                    continue;
                }

                ToHsv(image.Pixels[p], image.Pixels[p + 1], image.Pixels[p + 2], out var hue, out var saturation, out _);
                if (saturation >= minSaturation)
                {
                    counts[(int)Math.Round(hue) % HueDegrees]++;
                    total++;
                }
            }

            if (total == 0)
            {
                throw new ArgumentException($"No pixel has a saturation of at least {minSaturation}; there is no main hue.");
            }

            return Array.IndexOf(counts, System.Linq.Enumerable.Max(counts));
        }

        private const int HueDegrees = 360;
        private const double HueSector = 60.0;

        private static byte Mix(byte from, double to, double share) => (byte)Math.Round(from + (to * OpaqueAlpha - from) * share);

        private static void ToHsv(byte red, byte green, byte blue, out double hue, out double saturation, out double value)
        {
            var max = Math.Max(red, Math.Max(green, blue));
            var min = Math.Min(red, Math.Min(green, blue));
            double range = max - min;
            value = max / (double)OpaqueAlpha;
            saturation = max == 0 ? 0.0 : range / max;
            if (max == min)
            {
                hue = 0.0;
            }
            else if (max == red)
            {
                hue = HueSector * ((green - blue) / range);
            }
            else if (max == green)
            {
                hue = HueSector * ((blue - red) / range + 2.0);
            }
            else
            {
                hue = HueSector * ((red - green) / range + 4.0);
            }

            if (hue < 0.0)
            {
                hue += HueDegrees;
            }
        }

        // Channels as 0..1.
        private static void FromHsv(double hue, double saturation, double value, out double red, out double green, out double blue)
        {
            red = HsvChannel(hue, saturation, value, 5.0);
            green = HsvChannel(hue, saturation, value, 3.0);
            blue = HsvChannel(hue, saturation, value, 1.0);
        }

        // The closed form of HSV to RGB: channel n of (5, 3, 1) is v - v * s * clamp(min(k, 4 - k), 0, 1), k = (n + h / 60) mod 6.
        private static double HsvChannel(double hue, double saturation, double value, double n)
        {
            var k = (n + hue / HueSector) % 6.0;
            if (k < 0.0)
            {
                k += 6.0;
            }

            return value - value * saturation * Math.Max(0.0, Math.Min(1.0, Math.Min(k, 4.0 - k)));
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
            names.AddRange(ToyFiles);
            return names;
        }

        private static IReadOnlyList<string> ToyAtlasFiles()
        {
            var names = new List<string>();
            foreach (var name in ToyFiles)
            {
                if (name != Files.ToyMenuBg)
                {
                    names.Add(name);
                }
            }

            return names;
        }
    }
}
