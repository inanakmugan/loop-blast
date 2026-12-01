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
    /// the set to AppRoot, which hands it to <see cref="SpriteLibrary"/>. Nothing loads it during play, and the menu
    /// refuses to start while any entry is missing.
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
