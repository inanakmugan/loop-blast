using System;

namespace LoopBlast.UI
{
    /// <summary>The map's bottom tabs (Module 36, D70), left to right.</summary>
    public enum MapTab
    {
        /// <summary>The demo shop as a full screen.</summary>
        Shop = 0,

        /// <summary>The level map with Play.</summary>
        Map = 1,

        /// <summary>The representative leaderboard.</summary>
        Leaderboard = 2
    }

    /// <summary>
    /// Which bottom tab shows (Module 36): Shop, Map or Leaderboard, starting on Map. A change reports the slide
    /// direction from the tab order, so the view moves the new page in from the side of the tab that was tapped.
    /// The coin "+" of the top bar goes to the Shop tab (one shop); Back goes to the Map tab. Plain C#.
    /// </summary>
    public sealed class MapTabsPresenter
    {
        /// <summary>Number of tabs.</summary>
        public const int TabCount = 3;

        /// <summary>Label of the Shop tab.</summary>
        public const string ShopLabel = "Shop";

        /// <summary>Label of the Map tab.</summary>
        public const string MapLabel = "Map";

        /// <summary>Label of the Leaderboard tab.</summary>
        public const string LeaderboardLabel = "Leaderboard";

        /// <summary>The tab showing now.</summary>
        public MapTab Current { get; private set; } = MapTab.Map;

        /// <summary>The full screen of <paramref name="tab"/> on the menu's screen stack.</summary>
        public static ScreenId ScreenOf(MapTab tab)
        {
            switch (tab)
            {
                case MapTab.Shop:
                    return ScreenId.Shop;
                case MapTab.Leaderboard:
                    return ScreenId.Leaderboard;
                default:
                    return ScreenId.Map;
            }
        }

        /// <summary>The label of <paramref name="tab"/>.</summary>
        public static string LabelOf(MapTab tab)
        {
            switch (tab)
            {
                case MapTab.Shop:
                    return ShopLabel;
                case MapTab.Leaderboard:
                    return LeaderboardLabel;
                default:
                    return MapLabel;
            }
        }

        /// <summary>
        /// Shows <paramref name="tab"/>. False, with <paramref name="direction"/> 0, when it already shows; otherwise
        /// <paramref name="direction"/> is +1 when the new tab lies right of the old one (pages move left) and -1 when left.
        /// Throws on a value that is not a tab.
        /// </summary>
        public bool Select(MapTab tab, out int direction)
        {
            if ((int)tab < 0 || (int)tab >= TabCount)
            {
                throw new ArgumentOutOfRangeException(nameof(tab), tab, "Not a map tab.");
            }

            direction = Math.Sign((int)tab - (int)Current);
            if (direction == 0)
            {
                return false;
            }

            Current = tab;
            return true;
        }

        /// <summary>The coin "+" of the top bar: the Shop tab (D70, one shop).</summary>
        public bool SelectShopFromCoinPlus(out int direction) => Select(MapTab.Shop, out direction);

        /// <summary>The back action on a tab: back to the Map tab; false on the Map tab itself.</summary>
        public bool Back(out int direction) => Select(MapTab.Map, out direction);

        /// <summary>Back to the Map tab at once (a level ends, a new session); returns whether it changed.</summary>
        public bool Reset()
        {
            var changed = Current != MapTab.Map;
            Current = MapTab.Map;
            return changed;
        }
    }
}
