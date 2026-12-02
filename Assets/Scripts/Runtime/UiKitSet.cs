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
    /// dialog kit, with the frame and ribbon images of the Hard and Very Hard tiers (D67).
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
        [SerializeField] private TMP_FontAsset displayFont;
        [SerializeField] private Material displayMaterial;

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

        /// <summary>Sound on; also the effects row's icon.</summary>
        public Sprite IconSound => iconSound;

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
