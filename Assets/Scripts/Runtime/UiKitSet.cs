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
    /// parts (tier panels, cream card, the blue, red and grey buttons, close, track, fill and knob).
    /// </summary>
    public sealed class UiKitSet : ScriptableObject
    {
        [SerializeField] private Sprite background;
        [SerializeField] private Sprite nodeCurrent;
        [SerializeField] private Sprite nodeWon;
        [SerializeField] private Sprite nodeLocked;
        [SerializeField] private Sprite nodeHard;
        [SerializeField] private Sprite nodeVeryHard;
        [SerializeField] private Sprite path;
        [SerializeField] private Sprite buttonPlay;
        [SerializeField] private Sprite buttonGreen;
        [SerializeField] private Sprite pill;
        [SerializeField] private Sprite buttonRound;
        [SerializeField] private Sprite medallionDisc;
        [SerializeField] private Sprite badgeAlert;
        [SerializeField] private Sprite tabBar;
        [SerializeField] private Sprite tabSelected;
        [SerializeField] private Sprite iconGear;
        [SerializeField] private Sprite iconPlus;
        [SerializeField] private Sprite iconCheck;
        [SerializeField] private Sprite dialogPanel;
        [SerializeField] private Sprite dialogPanelHard;
        [SerializeField] private Sprite dialogPanelVeryHard;
        [SerializeField] private Sprite dialogTitle;
        [SerializeField] private Sprite dialogTitleHard;
        [SerializeField] private Sprite dialogTitleVeryHard;
        [SerializeField] private Sprite cardInner;
        [SerializeField] private Sprite progressTrack;
        [SerializeField] private Sprite progressFill;
        [SerializeField] private Sprite sliderKnob;
        [SerializeField] private Sprite buttonBlue;
        [SerializeField] private Sprite buttonRed;
        [SerializeField] private Sprite buttonGrey;
        [SerializeField] private Sprite buttonRoundRed;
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
        [SerializeField] private Sprite badgeBlue;
        [SerializeField] private Sprite badgeGreen;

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

        /// <summary>The opaque screen background, outside any atlas.</summary>
        public Sprite Background => background;

        /// <summary>The wide green button, the PLAY pill of the map's current node; sliced across.</summary>
        public Sprite ButtonGreen => buttonGreen;

        /// <summary>A short upright piece of the path without round ends; the map lays it along the curve.</summary>
        public Sprite Path => path;

        /// <summary>The wide orange button; sliced across. For later screens: the map no longer uses it.</summary>
        public Sprite ButtonPlay => buttonPlay;

        /// <summary>The pill box; sliced across.</summary>
        public Sprite Pill => pill;

        /// <summary>The round navy button.</summary>
        public Sprite ButtonRound => buttonRound;

        /// <summary>The round navy disc of the side buttons.</summary>
        public Sprite MedallionDisc => medallionDisc;

        /// <summary>The red alert badge.</summary>
        public Sprite BadgeAlert => badgeAlert;

        /// <summary>The tab bar; sliced, its plain bottom stretching past the safe edge.</summary>
        public Sprite TabBar => tabBar;

        /// <summary>The selected tab; sliced.</summary>
        public Sprite TabSelected => tabSelected;

        /// <summary>The settings gear.</summary>
        public Sprite IconGear => iconGear;

        /// <summary>The "+" of the top bar's buttons.</summary>
        public Sprite IconPlus => iconPlus;

        /// <summary>The check of a won node.</summary>
        public Sprite IconCheck => iconCheck;

        /// <summary>The white card of rows and boxes (Module 41); sliced on every side, tinted to highlight.</summary>
        public Sprite CardInner => cardInner;

        /// <summary>The track of progress bars and sliders; sliced across.</summary>
        public Sprite ProgressTrack => progressTrack;

        /// <summary>The white fill of progress bars and sliders; sliced across, tinted per use.</summary>
        public Sprite ProgressFill => progressFill;

        /// <summary>The slider's knob.</summary>
        public Sprite SliderKnob => sliderKnob;

        /// <summary>The wide grey button every kind shows while disabled; sliced across.</summary>
        public Sprite ButtonGrey => buttonGrey;

        /// <summary>The round red close button.</summary>
        public Sprite ButtonRoundRed => buttonRoundRed;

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

        /// <summary>The level screen's pause icon (Module 42), on the round button.</summary>
        public Sprite IconPause => iconPause;

        /// <summary>The blue badge under a booster's count (Module 42).</summary>
        public Sprite BadgeBlue => badgeBlue;

        /// <summary>The green badge under an empty booster's "+" (Module 42).</summary>
        public Sprite BadgeGreen => badgeGreen;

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

        /// <summary>Sound off.</summary>
        public Sprite IconSoundOff => iconSoundOff;

        /// <summary>The music row's icon.</summary>
        public Sprite IconMusic => iconMusic;

        /// <summary>The haptics row's icon; no row exists yet (D54).</summary>
        public Sprite IconVibration => iconVibration;

        /// <summary>The wide button image of <paramref name="kind"/> (Module 41); sliced across.</summary>
        public Sprite ButtonOf(UiButtonKind kind)
        {
            switch (kind)
            {
                case UiButtonKind.Second:
                    return buttonBlue;
                case UiButtonKind.Leave:
                    return buttonRed;
                case UiButtonKind.Special:
                    return buttonPlay;
                default:
                    return buttonGreen;
            }
        }

        /// <summary>The dialog frame on a level of <paramref name="tier"/> (D67, Module 41); sliced on every side.</summary>
        public Sprite DialogPanelOf(DifficultyTier tier) =>
            tier == DifficultyTier.Hard ? dialogPanelHard : tier == DifficultyTier.VeryHard ? dialogPanelVeryHard : dialogPanel;

        /// <summary>The title ribbon on a level of <paramref name="tier"/> (D67, Module 41); sliced across.</summary>
        public Sprite DialogTitleOf(DifficultyTier tier) =>
            tier == DifficultyTier.Hard ? dialogTitleHard : tier == DifficultyTier.VeryHard ? dialogTitleVeryHard : dialogTitle;

        /// <summary>The display font (Lilita One).</summary>
        public TMP_FontAsset DisplayFont => displayFont;

        /// <summary>Its one shared material, with the outline and the soft shadow.</summary>
        public Material DisplayMaterial => displayMaterial;

        /// <summary>The node image of <paramref name="state"/> on a level of <paramref name="tier"/> (<see cref="MapNodeStyle.ImageOf"/>).</summary>
        public Sprite NodeOf(MapNodeState state, DifficultyTier tier)
        {
            switch (MapNodeStyle.ImageOf(state, tier))
            {
                case MapNodeImage.Won:
                    return nodeWon;
                case MapNodeImage.Locked:
                    return nodeLocked;
                case MapNodeImage.Hard:
                    return nodeHard;
                case MapNodeImage.VeryHard:
                    return nodeVeryHard;
                default:
                    return nodeCurrent;
            }
        }

        /// <summary>Names of the entries that are not assigned; empty when the set is complete.</summary>
        public IReadOnlyList<string> MissingEntries()
        {
            var missing = new List<string>();
            Check(missing, background, nameof(background));
            Check(missing, nodeCurrent, nameof(nodeCurrent));
            Check(missing, nodeWon, nameof(nodeWon));
            Check(missing, nodeLocked, nameof(nodeLocked));
            Check(missing, nodeHard, nameof(nodeHard));
            Check(missing, nodeVeryHard, nameof(nodeVeryHard));
            Check(missing, path, nameof(path));
            Check(missing, buttonPlay, nameof(buttonPlay));
            Check(missing, buttonGreen, nameof(buttonGreen));
            Check(missing, pill, nameof(pill));
            Check(missing, buttonRound, nameof(buttonRound));
            Check(missing, medallionDisc, nameof(medallionDisc));
            Check(missing, badgeAlert, nameof(badgeAlert));
            Check(missing, tabBar, nameof(tabBar));
            Check(missing, tabSelected, nameof(tabSelected));
            Check(missing, iconGear, nameof(iconGear));
            Check(missing, iconPlus, nameof(iconPlus));
            Check(missing, iconCheck, nameof(iconCheck));
            Check(missing, dialogPanel, nameof(dialogPanel));
            Check(missing, dialogPanelHard, nameof(dialogPanelHard));
            Check(missing, dialogPanelVeryHard, nameof(dialogPanelVeryHard));
            Check(missing, dialogTitle, nameof(dialogTitle));
            Check(missing, dialogTitleHard, nameof(dialogTitleHard));
            Check(missing, dialogTitleVeryHard, nameof(dialogTitleVeryHard));
            Check(missing, cardInner, nameof(cardInner));
            Check(missing, progressTrack, nameof(progressTrack));
            Check(missing, progressFill, nameof(progressFill));
            Check(missing, sliderKnob, nameof(sliderKnob));
            Check(missing, buttonBlue, nameof(buttonBlue));
            Check(missing, buttonRed, nameof(buttonRed));
            Check(missing, buttonGrey, nameof(buttonGrey));
            Check(missing, buttonRoundRed, nameof(buttonRoundRed));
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
            Check(missing, badgeBlue, nameof(badgeBlue));
            Check(missing, badgeGreen, nameof(badgeGreen));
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
