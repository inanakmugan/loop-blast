using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// The UI kit recipe (Module 40, D74), pure so it runs in tests without Unity: which source files exist, and how
    /// one becomes a kit sprite. Pixels below the alpha threshold (the generator's haze) are cleared, the image is
    /// cropped to its shape (no square padding) and resampled so its longer side has the configured size; the threshold
    /// is applied once more after resampling. Module 43 (D78): toy parts go through unchanged (<see cref="ProcessToy"/>),
    /// so their baked soft shadow and their slice borders hold; the toy background is opaque and also goes through
    /// unchanged. Module 46 (D81): the old image kit of D74 to D76 is gone; the kit sprites left are the icons, the coin
    /// pack pictures and the medals (illustrations, Module 47). Module 47 (D82): the 12 avatars join them, processed like
    /// the coin packs.
    /// </summary>
    public static class UiKitRecipe
    {
        private const byte OpaqueAlpha = 255;

        /// <summary>Source file names, also the output names.</summary>
        public static class Files
        {
            /// <summary>The settings gear.</summary>
            public const string IconGear = "icon_gear.png";

            /// <summary>The "+".</summary>
            public const string IconPlus = "icon_plus.png";

            /// <summary>The check of a won node, a claimed day or a reached tier.</summary>
            public const string IconCheck = "icon_check.png";

            /// <summary>The close "X" (no reader since Module 45; kept until Module 47 with the other icons).</summary>
            public const string IconClose = "icon_close.png";

            /// <summary>Resume.</summary>
            public const string IconResume = "icon_resume.png";

            /// <summary>Restart.</summary>
            public const string IconRestart = "icon_restart.png";

            /// <summary>Back to the map.</summary>
            public const string IconHome = "icon_home.png";

            /// <summary>Sound on.</summary>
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

            /// <summary>The pause icon (no reader since Module 44; kept until Module 47 with the other icons).</summary>
            public const string IconPause = "icon_pause.png";

            /// <summary>The effects row's sparkle.</summary>
            public const string IconEffects = "icon_effects.png";

            /// <summary>Avatar 1 (Module 47, D82): pink with a bow. The source sheet avatars_sheet.png is never imported.</summary>
            public const string Avatar01 = "avatar_01.png";

            /// <summary>Avatar 2: blue with headphones.</summary>
            public const string Avatar02 = "avatar_02.png";

            /// <summary>Avatar 3: green with a sprout.</summary>
            public const string Avatar03 = "avatar_03.png";

            /// <summary>Avatar 4: yellow with a crown.</summary>
            public const string Avatar04 = "avatar_04.png";

            /// <summary>Avatar 5: orange with a cap.</summary>
            public const string Avatar05 = "avatar_05.png";

            /// <summary>Avatar 6: purple with glasses.</summary>
            public const string Avatar06 = "avatar_06.png";

            /// <summary>Avatar 7: red with a headband.</summary>
            public const string Avatar07 = "avatar_07.png";

            /// <summary>Avatar 8: teal with a star.</summary>
            public const string Avatar08 = "avatar_08.png";

            /// <summary>Avatar 9: white with a night cap.</summary>
            public const string Avatar09 = "avatar_09.png";

            /// <summary>Avatar 10: magenta with a bow tie.</summary>
            public const string Avatar10 = "avatar_10.png";

            /// <summary>Avatar 11: turquoise with a propeller.</summary>
            public const string Avatar11 = "avatar_11.png";

            /// <summary>Avatar 12: navy with sunglasses.</summary>
            public const string Avatar12 = "avatar_12.png";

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

            /// <summary>The cream card's shape in yellow (Module 46, D81): the player's Leaderboard row, today's Daily card; sliced both ways.</summary>
            public const string ToyCardYellow = "toy_card_yellow.png";

            /// <summary>The white toy disc of a Leaderboard avatar slot, tinted per player (Module 46).</summary>
            public const string ToyAvatarDisc = "toy_avatar_disc.png";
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
            Files.ToyButtonGrey, Files.ToyButtonClose, Files.ToyTrack, Files.ToyFill, Files.ToyKnob,
            Files.ToyCardYellow, Files.ToyAvatarDisc
        };

        /// <summary>The toy parts packed into the toy atlas: every one but the background.</summary>
        public static IReadOnlyList<string> ToySpriteFiles { get; } = ToyAtlasFiles();

        /// <summary>Whether <paramref name="name"/> is a toy part.</summary>
        public static bool IsToy(string name) => name != null && name.StartsWith(ToyPrefix, StringComparison.Ordinal);

        /// <summary>Whether <paramref name="name"/> is the opaque menu background, kept outside any atlas.</summary>
        public static bool IsBackground(string name) => name == Files.ToyMenuBg;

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
            Files.IconGear, Files.IconPlus, Files.IconCheck, Files.IconClose, Files.IconResume, Files.IconRestart, Files.IconHome,
            Files.IconSound, Files.IconSoundOff, Files.IconMusic, Files.IconVibration,
            Files.CoinPack1, Files.CoinPack2, Files.CoinPack3, Files.CoinPack4, Files.CoinPack5, Files.CoinPack6, Files.MedalGold,
            Files.MedalSilver, Files.MedalBronze, Files.IconPause, Files.IconEffects,
            Files.Avatar01, Files.Avatar02, Files.Avatar03, Files.Avatar04, Files.Avatar05, Files.Avatar06, Files.Avatar07, Files.Avatar08,
            Files.Avatar09, Files.Avatar10, Files.Avatar11, Files.Avatar12
        };

        /// <summary>The 12 avatars (Module 47, D82), in UiKitSet.AvatarOf order.</summary>
        public static IReadOnlyList<string> AvatarFiles { get; } = new[]
        {
            Files.Avatar01, Files.Avatar02, Files.Avatar03, Files.Avatar04, Files.Avatar05, Files.Avatar06, Files.Avatar07, Files.Avatar08,
            Files.Avatar09, Files.Avatar10, Files.Avatar11, Files.Avatar12
        };

        /// <summary>Every source file: the kit sprites, then the toy parts.</summary>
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
            var names = new List<string>(SpriteFiles);
            names.AddRange(ToyFiles);
            return names;
        }

        private static IReadOnlyList<string> ToyAtlasFiles()
        {
            var names = new List<string>();
            foreach (var name in ToyFiles)
            {
                if (!IsBackground(name))
                {
                    names.Add(name);
                }
            }

            return names;
        }
    }
}
