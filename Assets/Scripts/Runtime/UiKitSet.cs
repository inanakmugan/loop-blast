using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The image UI kit (Module 40, D74): the background, nodes, path, buttons, pills, frames, badge, tab bar and
    /// marks the map screen is drawn with, and the display font with its outlined material. The sprites are written
    /// by Loop Blast > Art > Import UI Kit, the font by Loop Blast > Art > Build Display Font; Setup Menu Scene assigns
    /// the set to AppRoot, which hands it to <see cref="SpriteLibrary"/>; Setup Game Scene assigns it to GameBootstrap.
    /// Nothing loads it during play, and both scenes refuse to start while any entry is missing. Module 41 (D75): the
    /// dialog kit, with the frame and ribbon images of the Hard and Very Hard tiers (D67). Module 42 (D76): the coin
    /// pack pictures, the leaderboard medals, the pause and effects icons and the booster badges. Module 43 (D78): the
    /// toy parts drawn by Tools/ToyKit/toy_kit.py, each with its face (<see cref="ToySprite"/>); the map uses them, the
    /// other screens keep the older images until their module. Module 44 (D79): the level screen's toy parts (pause,
    /// tier title plates, Slot well, the booster disc and its navy and green count badges). Module 45 (D80): the dialog
    /// parts (tier panels, cream card, the blue, red and grey buttons, close, track, fill and knob). Module 46 (D81): the
    /// yellow card and the avatar disc; the old image kit's entries are gone, leaving the icons, coin pack pictures and
    /// medals (illustrations, Module 47) beside the toy parts. Module 47 (D82): the 12 robot avatars
    /// (<see cref="AvatarOf"/>), kit sprites in the kit atlas.
    /// </summary>
    public sealed class UiKitSet : ScriptableObject
    {
        [SerializeField] private Sprite iconGear;
        [SerializeField] private Sprite iconPlus;
        [SerializeField] private Sprite iconCheck;
        [SerializeField] private Sprite iconClose;
        [SerializeField] private Sprite iconResume;
        [SerializeField] private Sprite iconRestart;
        [SerializeField] private Sprite iconHome;
        [SerializeField] private Sprite iconSound;
        [SerializeField] private Sprite iconSoundOff;
        [SerializeField] private Sprite iconMusic;
        [SerializeField] private Sprite iconVibration;

        // Module 42 (D76).
        [SerializeField] private Sprite coinPack1;
        [SerializeField] private Sprite coinPack2;
        [SerializeField] private Sprite coinPack3;
        [SerializeField] private Sprite coinPack4;
        [SerializeField] private Sprite coinPack5;
        [SerializeField] private Sprite coinPack6;
        [SerializeField] private Sprite medalGold;
        [SerializeField] private Sprite medalSilver;
        [SerializeField] private Sprite medalBronze;
        [SerializeField] private Sprite iconPause;
        [SerializeField] private Sprite iconEffects;

        // Module 47 (D82): the 12 robot avatars, in the order of AvatarOf.
        [SerializeField] private Sprite avatar01;
        [SerializeField] private Sprite avatar02;
        [SerializeField] private Sprite avatar03;
        [SerializeField] private Sprite avatar04;
        [SerializeField] private Sprite avatar05;
        [SerializeField] private Sprite avatar06;
        [SerializeField] private Sprite avatar07;
        [SerializeField] private Sprite avatar08;
        [SerializeField] private Sprite avatar09;
        [SerializeField] private Sprite avatar10;
        [SerializeField] private Sprite avatar11;
        [SerializeField] private Sprite avatar12;

        // Module 43 (D78): the toy parts, each with the room and lip of its image.
        [SerializeField] private ToySprite toyBackground;
        [SerializeField] private ToySprite toyPill;
        [SerializeField] private ToySprite toyButtonSquareOrange;
        [SerializeField] private ToySprite toyButtonRoundNavy;
        [SerializeField] private ToySprite toyButtonRoundBlue;
        [SerializeField] private ToySprite toyPlate;
        [SerializeField] private ToySprite toyBadge;
        [SerializeField] private ToySprite toyButtonYellow;
        [SerializeField] private ToySprite toyPathGold;
        [SerializeField] private ToySprite toyPathCream;
        [SerializeField] private ToySprite toyTabBar;
        [SerializeField] private ToySprite toyTabSelected;
        [SerializeField] private ToySprite toyGlow;
        [SerializeField] private ToySprite toyNodeCurrent;
        [SerializeField] private ToySprite toyNodeWon;
        [SerializeField] private ToySprite toyNodeLocked;
        [SerializeField] private ToySprite toyNodeHard;
        [SerializeField] private ToySprite toyNodeVeryHard;

        // Module 44 (D79): the level screen's toy parts.
        [SerializeField] private ToySprite toyButtonPause;
        [SerializeField] private ToySprite toyPlatePurple;
        [SerializeField] private ToySprite toyPlateRed;
        [SerializeField] private ToySprite toyPlateMagenta;
        [SerializeField] private ToySprite toySlot;
        [SerializeField] private ToySprite toyDisc;
        [SerializeField] private ToySprite toyBadgeCountNavy;
        [SerializeField] private ToySprite toyBadgeCountGreen;

        // Module 45 (D80): the dialog parts.
        [SerializeField] private ToySprite toyPanelBlue;
        [SerializeField] private ToySprite toyPanelRed;
        [SerializeField] private ToySprite toyPanelMagenta;
        [SerializeField] private ToySprite toyCardCream;
        [SerializeField] private ToySprite toyButtonBlue;
        [SerializeField] private ToySprite toyButtonRed;
        [SerializeField] private ToySprite toyButtonGrey;
        [SerializeField] private ToySprite toyButtonClose;
        [SerializeField] private ToySprite toyTrack;
        [SerializeField] private ToySprite toyFill;
        [SerializeField] private ToySprite toyKnob;

        // Module 46 (D81): the pages' parts.
        [SerializeField] private ToySprite toyCardYellow;
        [SerializeField] private ToySprite toyAvatarDisc;
        [SerializeField] private TMP_FontAsset displayFont;
        [SerializeField] private Material displayMaterial;

        /// <summary>The menus' gradient with its motif pattern (Module 43); opaque, outside any atlas.</summary>
        public ToySprite ToyBackground => toyBackground;

        /// <summary>The navy pill of the top bar; sliced across.</summary>
        public ToySprite ToyPill => toyPill;

        /// <summary>The square orange button of the top bar's "+".</summary>
        public ToySprite ToyButtonSquareOrange => toyButtonSquareOrange;

        /// <summary>The round navy button: Settings, Dev.</summary>
        public ToySprite ToyButtonRoundNavy => toyButtonRoundNavy;

        /// <summary>The round blue button of the side columns.</summary>
        public ToySprite ToyButtonRoundBlue => toyButtonRoundBlue;

        /// <summary>The navy label plate under side buttons and nodes; sliced across.</summary>
        public ToySprite ToyPlate => toyPlate;

        /// <summary>The red alert badge.</summary>
        public ToySprite ToyBadge => toyBadge;

        /// <summary>The yellow main button (Play); sliced across.</summary>
        public ToySprite ToyButtonYellow => toyButtonYellow;

        /// <summary>A path strip up to the current node.</summary>
        public ToySprite ToyPathGold => toyPathGold;

        /// <summary>A path strip ahead of the current node.</summary>
        public ToySprite ToyPathCream => toyPathCream;

        /// <summary>The tab bar strip with its navy top edge, stretched across the screen.</summary>
        public ToySprite ToyTabBar => toyTabBar;

        /// <summary>The raised purple selected tab; sliced across.</summary>
        public ToySprite ToyTabSelected => toyTabSelected;

        /// <summary>The soft white glow behind the current node.</summary>
        public ToySprite ToyGlow => toyGlow;

        /// <summary>The toy node of <paramref name="state"/> on a level of <paramref name="tier"/> (<see cref="MapNodeStyle.ImageOf"/>).</summary>
        public ToySprite ToyNodeOf(MapNodeState state, DifficultyTier tier)
        {
            switch (MapNodeStyle.ImageOf(state, tier))
            {
                case MapNodeImage.Won:
                    return toyNodeWon;
                case MapNodeImage.Locked:
                    return toyNodeLocked;
                case MapNodeImage.Hard:
                    return toyNodeHard;
                case MapNodeImage.VeryHard:
                    return toyNodeVeryHard;
                default:
                    return toyNodeCurrent;
            }
        }

        /// <summary>The level screen's yellow pause button with its white bars drawn in (Module 44).</summary>
        public ToySprite ToyButtonPause => toyButtonPause;

        /// <summary>
        /// The level title plate of a level of <paramref name="tier"/> (D79): purple for normal levels, red for Hard,
        /// magenta for Very Hard; sliced across.
        /// </summary>
        public ToySprite ToyTitlePlateOf(DifficultyTier tier) =>
            tier == DifficultyTier.Hard ? toyPlateRed : tier == DifficultyTier.VeryHard ? toyPlateMagenta : toyPlatePurple;

        /// <summary>A recessed Slot well (Module 44); its face is the Slot.</summary>
        public ToySprite ToySlot => toySlot;

        /// <summary>The flat indigo disc under each booster's icon (D79 as updated); its face is the booster's tap area.</summary>
        public ToySprite ToyDisc => toyDisc;

        /// <summary>A booster's count badge: navy with the count, green with the "+" while <paramref name="isEmpty"/>; sliced across.</summary>
        public ToySprite ToyBadgeCount(bool isEmpty) => isEmpty ? toyBadgeCountGreen : toyBadgeCountNavy;

        /// <summary>
        /// The dialog panel on a level of <paramref name="tier"/> (Module 45, D80): blue, red on Hard, magenta on Very Hard;
        /// sliced both ways.
        /// </summary>
        public ToySprite ToyPanelOf(DifficultyTier tier) =>
            tier == DifficultyTier.Hard ? toyPanelRed : tier == DifficultyTier.VeryHard ? toyPanelMagenta : toyPanelBlue;

        /// <summary>The cream card of rows, boxes and event cards (Module 45); sliced both ways, tinted to highlight.</summary>
        public ToySprite ToyCardCream => toyCardCream;

        /// <summary>The wide toy button of <paramref name="kind"/>, grey while disabled (<see cref="DialogButtonStyle.ImageOf"/>); sliced across.</summary>
        public ToySprite ToyButtonOf(UiButtonKind kind, bool isEnabled)
        {
            switch (DialogButtonStyle.ImageOf(kind, isEnabled))
            {
                case DialogButtonImage.Blue:
                    return toyButtonBlue;
                case DialogButtonImage.Red:
                    return toyButtonRed;
                case DialogButtonImage.Grey:
                    return toyButtonGrey;
                default:
                    return toyButtonYellow;
            }
        }

        /// <summary>The red close button with its white X drawn in (Module 45); its face is the tap area.</summary>
        public ToySprite ToyButtonClose => toyButtonClose;

        /// <summary>The dark track of bars and sliders (Module 45); sliced across.</summary>
        public ToySprite ToyTrack => toyTrack;

        /// <summary>The white fill of bars and sliders, tinted per use (Module 45); sliced across.</summary>
        public ToySprite ToyFill => toyFill;

        /// <summary>The slider and switch knob (Module 45).</summary>
        public ToySprite ToyKnob => toyKnob;

        /// <summary>
        /// The card of <paramref name="image"/> (Module 46, D81): cream for rows and boxes, yellow for the player's Leaderboard
        /// row and today's Daily card; both sliced both ways with the same face.
        /// </summary>
        public ToySprite ToyCardOf(ToyCardImage image) => image == ToyCardImage.Yellow ? toyCardYellow : toyCardCream;

        /// <summary>The white toy disc of a Leaderboard avatar slot (Module 46), tinted per player; placed by its face.</summary>
        public ToySprite ToyAvatarDisc => toyAvatarDisc;

        /// <summary>The settings gear.</summary>
        public Sprite IconGear => iconGear;

        /// <summary>The "+" of the top bar's buttons.</summary>
        public Sprite IconPlus => iconPlus;

        /// <summary>The check of a won node.</summary>
        public Sprite IconCheck => iconCheck;

        /// <summary>The white "X" of the close button.</summary>
        public Sprite IconClose => iconClose;

        /// <summary>The Resume icon.</summary>
        public Sprite IconResume => iconResume;

        /// <summary>The Restart icon.</summary>
        public Sprite IconRestart => iconRestart;

        /// <summary>The Map icon.</summary>
        public Sprite IconHome => iconHome;

        /// <summary>Sound on.</summary>
        public Sprite IconSound => iconSound;

        /// <summary>The effects row's sparkle (Module 42).</summary>
        public Sprite IconEffects => iconEffects;

        /// <summary>The pause icon (Module 42); no reader since Module 44, kept with the other icons until Module 47.</summary>
        public Sprite IconPause => iconPause;

        /// <summary>How many coin pack pictures the kit has (Module 42): the shop shows at most this many packs.</summary>
        public const int CoinPackArtCount = 6;

        /// <summary>
        /// The picture of the coin pack at <paramref name="index"/> by amount, smallest first (Module 42, D76): from a
        /// small stack of coins to a full chest. Null outside 0..<see cref="CoinPackArtCount"/> - 1.
        /// </summary>
        public Sprite CoinPackArt(int index)
        {
            switch (index)
            {
                case 0:
                    return coinPack1;
                case 1:
                    return coinPack2;
                case 2:
                    return coinPack3;
                case 3:
                    return coinPack4;
                case 4:
                    return coinPack5;
                case 5:
                    return coinPack6;
                default:
                    return null;
            }
        }

        /// <summary>The leaderboard medal of <paramref name="rank"/> (Module 42): gold, silver and bronze for 1 to 3, else null.</summary>
        public Sprite MedalOf(int rank)
        {
            switch (rank)
            {
                case 1:
                    return medalGold;
                case 2:
                    return medalSilver;
                case 3:
                    return medalBronze;
                default:
                    return null;
            }
        }

        /// <summary>How many avatars the kit has (Module 47, D82): the picker's choices and the Leaderboard's hash range.</summary>
        public const int AvatarCount = 12;

        /// <summary>
        /// The avatar at <paramref name="index"/> (Module 47, D82): 0 pink with a bow, 1 blue with headphones, 2 green with
        /// a sprout, 3 yellow with a crown, 4 orange with a cap, 5 purple with glasses, 6 red with a headband, 7 teal with a
        /// star, 8 white with a night cap, 9 magenta with a bow tie, 10 turquoise with a propeller, 11 navy with
        /// sunglasses. Null outside 0..<see cref="AvatarCount"/> - 1.
        /// </summary>
        public Sprite AvatarOf(int index)
        {
            switch (index)
            {
                case 0:
                    return avatar01;
                case 1:
                    return avatar02;
                case 2:
                    return avatar03;
                case 3:
                    return avatar04;
                case 4:
                    return avatar05;
                case 5:
                    return avatar06;
                case 6:
                    return avatar07;
                case 7:
                    return avatar08;
                case 8:
                    return avatar09;
                case 9:
                    return avatar10;
                case 10:
                    return avatar11;
                case 11:
                    return avatar12;
                default:
                    return null;
            }
        }

        /// <summary>Sound off.</summary>
        public Sprite IconSoundOff => iconSoundOff;

        /// <summary>The music row's icon.</summary>
        public Sprite IconMusic => iconMusic;

        /// <summary>The haptics row's icon; no row exists yet (D54).</summary>
        public Sprite IconVibration => iconVibration;

        /// <summary>The display font (Lilita One).</summary>
        public TMP_FontAsset DisplayFont => displayFont;

        /// <summary>Its one shared material, with the outline and the soft shadow.</summary>
        public Material DisplayMaterial => displayMaterial;

        /// <summary>Names of the entries that are not assigned; empty when the set is complete.</summary>
        public IReadOnlyList<string> MissingEntries()
        {
            var missing = new List<string>();
            Check(missing, iconGear, nameof(iconGear));
            Check(missing, iconPlus, nameof(iconPlus));
            Check(missing, iconCheck, nameof(iconCheck));
            Check(missing, iconClose, nameof(iconClose));
            Check(missing, iconResume, nameof(iconResume));
            Check(missing, iconRestart, nameof(iconRestart));
            Check(missing, iconHome, nameof(iconHome));
            Check(missing, iconSound, nameof(iconSound));
            Check(missing, iconSoundOff, nameof(iconSoundOff));
            Check(missing, iconMusic, nameof(iconMusic));
            Check(missing, iconVibration, nameof(iconVibration));
            Check(missing, coinPack1, nameof(coinPack1));
            Check(missing, coinPack2, nameof(coinPack2));
            Check(missing, coinPack3, nameof(coinPack3));
            Check(missing, coinPack4, nameof(coinPack4));
            Check(missing, coinPack5, nameof(coinPack5));
            Check(missing, coinPack6, nameof(coinPack6));
            Check(missing, medalGold, nameof(medalGold));
            Check(missing, medalSilver, nameof(medalSilver));
            Check(missing, medalBronze, nameof(medalBronze));
            Check(missing, iconPause, nameof(iconPause));
            Check(missing, iconEffects, nameof(iconEffects));
            Check(missing, avatar01, nameof(avatar01));
            Check(missing, avatar02, nameof(avatar02));
            Check(missing, avatar03, nameof(avatar03));
            Check(missing, avatar04, nameof(avatar04));
            Check(missing, avatar05, nameof(avatar05));
            Check(missing, avatar06, nameof(avatar06));
            Check(missing, avatar07, nameof(avatar07));
            Check(missing, avatar08, nameof(avatar08));
            Check(missing, avatar09, nameof(avatar09));
            Check(missing, avatar10, nameof(avatar10));
            Check(missing, avatar11, nameof(avatar11));
            Check(missing, avatar12, nameof(avatar12));
            Check(missing, toyBackground.Sprite, nameof(toyBackground));
            Check(missing, toyPill.Sprite, nameof(toyPill));
            Check(missing, toyButtonSquareOrange.Sprite, nameof(toyButtonSquareOrange));
            Check(missing, toyButtonRoundNavy.Sprite, nameof(toyButtonRoundNavy));
            Check(missing, toyButtonRoundBlue.Sprite, nameof(toyButtonRoundBlue));
            Check(missing, toyPlate.Sprite, nameof(toyPlate));
            Check(missing, toyBadge.Sprite, nameof(toyBadge));
            Check(missing, toyButtonYellow.Sprite, nameof(toyButtonYellow));
            Check(missing, toyPathGold.Sprite, nameof(toyPathGold));
            Check(missing, toyPathCream.Sprite, nameof(toyPathCream));
            Check(missing, toyTabBar.Sprite, nameof(toyTabBar));
            Check(missing, toyTabSelected.Sprite, nameof(toyTabSelected));
            Check(missing, toyGlow.Sprite, nameof(toyGlow));
            Check(missing, toyNodeCurrent.Sprite, nameof(toyNodeCurrent));
            Check(missing, toyNodeWon.Sprite, nameof(toyNodeWon));
            Check(missing, toyNodeLocked.Sprite, nameof(toyNodeLocked));
            Check(missing, toyNodeHard.Sprite, nameof(toyNodeHard));
            Check(missing, toyNodeVeryHard.Sprite, nameof(toyNodeVeryHard));
            Check(missing, toyButtonPause.Sprite, nameof(toyButtonPause));
            Check(missing, toyPlatePurple.Sprite, nameof(toyPlatePurple));
            Check(missing, toyPlateRed.Sprite, nameof(toyPlateRed));
            Check(missing, toyPlateMagenta.Sprite, nameof(toyPlateMagenta));
            Check(missing, toySlot.Sprite, nameof(toySlot));
            Check(missing, toyDisc.Sprite, nameof(toyDisc));
            Check(missing, toyBadgeCountNavy.Sprite, nameof(toyBadgeCountNavy));
            Check(missing, toyBadgeCountGreen.Sprite, nameof(toyBadgeCountGreen));
            Check(missing, toyPanelBlue.Sprite, nameof(toyPanelBlue));
            Check(missing, toyPanelRed.Sprite, nameof(toyPanelRed));
            Check(missing, toyPanelMagenta.Sprite, nameof(toyPanelMagenta));
            Check(missing, toyCardCream.Sprite, nameof(toyCardCream));
            Check(missing, toyButtonBlue.Sprite, nameof(toyButtonBlue));
            Check(missing, toyButtonRed.Sprite, nameof(toyButtonRed));
            Check(missing, toyButtonGrey.Sprite, nameof(toyButtonGrey));
            Check(missing, toyButtonClose.Sprite, nameof(toyButtonClose));
            Check(missing, toyTrack.Sprite, nameof(toyTrack));
            Check(missing, toyFill.Sprite, nameof(toyFill));
            Check(missing, toyKnob.Sprite, nameof(toyKnob));
            Check(missing, toyCardYellow.Sprite, nameof(toyCardYellow));
            Check(missing, toyAvatarDisc.Sprite, nameof(toyAvatarDisc));
            Check(missing, displayFont, nameof(displayFont));
            Check(missing, displayMaterial, nameof(displayMaterial));
            return missing;
        }

        private static void Check(List<string> missing, Object value, string name)
        {
            if (value == null)
            {
                missing.Add(name);
            }
        }
    }
}
