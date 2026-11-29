using System.Collections.Generic;
using LoopBlast.UI;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The nine UI icons (Module 39, D73): full-colour images drawn with a white tint wherever a coin, heart, chest,
    /// Pixel Pass star or Win Streak flame shows, the gift on the map's Daily button and the three tab icons. Written
    /// only by Loop Blast > Art > Import UI Icons; Setup Menu Scene and Setup Game Scene assign it to AppRoot and
    /// GameBootstrap, which hand it to <see cref="SpriteLibrary"/>. Nothing loads it during play, and the views refuse
    /// to start while any entry is missing.
    /// </summary>
    public sealed class UiIconSet : ScriptableObject
    {
        [SerializeField] private Sprite coin;
        [SerializeField] private Sprite heart;
        [SerializeField] private Sprite chest;
        [SerializeField] private Sprite star;
        [SerializeField] private Sprite streak;
        [SerializeField] private Sprite gift;
        [SerializeField] private Sprite tabShop;
        [SerializeField] private Sprite tabMap;
        [SerializeField] private Sprite tabLeaderboard;

        /// <summary>The coin: wallet, prices, coin rewards and the coin burst.</summary>
        public Sprite Coin => coin;

        /// <summary>The heart: lives and unlimited-hearts rewards.</summary>
        public Sprite Heart => heart;

        /// <summary>A Win Streak checkpoint chest.</summary>
        public Sprite Chest => chest;

        /// <summary>The Pixel Pass star (never the Key Board Element).</summary>
        public Sprite Star => star;

        /// <summary>The Win Streak flame.</summary>
        public Sprite Streak => streak;

        /// <summary>The gift on the map's daily rewards button.</summary>
        public Sprite Gift => gift;

        /// <summary>The Shop tab.</summary>
        public Sprite TabShop => tabShop;

        /// <summary>The Map tab.</summary>
        public Sprite TabMap => tabMap;

        /// <summary>The Leaderboard tab.</summary>
        public Sprite TabLeaderboard => tabLeaderboard;

        /// <summary>The icon of <paramref name="tab"/>.</summary>
        public Sprite TabOf(MapTab tab)
        {
            switch (tab)
            {
                case MapTab.Shop:
                    return tabShop;
                case MapTab.Leaderboard:
                    return tabLeaderboard;
                default:
                    return tabMap;
            }
        }

        /// <summary>Names of the entries that are not assigned; empty when the set is complete.</summary>
        public IReadOnlyList<string> MissingEntries()
        {
            var missing = new List<string>();
            Check(missing, coin, nameof(coin));
            Check(missing, heart, nameof(heart));
            Check(missing, chest, nameof(chest));
            Check(missing, star, nameof(star));
            Check(missing, streak, nameof(streak));
            Check(missing, gift, nameof(gift));
            Check(missing, tabShop, nameof(tabShop));
            Check(missing, tabMap, nameof(tabMap));
            Check(missing, tabLeaderboard, nameof(tabLeaderboard));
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
