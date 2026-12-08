namespace LoopBlast.UI
{
    /// <summary>
    /// Who a level run belongs to (Module 50). Carried by the Game scene's level request, never stored in the save:
    /// the mode decides which meta writes a run may make, through <see cref="LevelModeRules"/> only.
    /// </summary>
    public enum LevelMode
    {
        /// <summary>A campaign attempt started from the map: hearts, rewards, events and progress as the rules say.</summary>
        Campaign,

        /// <summary>
        /// A level opened from Level Select (Module 50): it never changes campaign or economy state. Only tutorial seen
        /// flags may be saved.
        /// </summary>
        FreePlay,

        /// <summary>The development level list (and a Game scene started on its own): no meta write at all.</summary>
        Development
    }

    /// <summary>
    /// The one place that says which meta writes a level run of each <see cref="LevelMode"/> makes (Module 50). Every
    /// write site on the level path (the level loop's records, the booster strip, Booster purchase, the win screen, the
    /// continue offer, the intro cards' grants and the tutorial flags) asks this table instead of testing the mode
    /// itself, so free play cannot change campaign or economy state by a forgotten branch. Pure functions.
    /// </summary>
    public static class LevelModeRules
    {
        /// <summary>The heart gate at the start and the heart a loss costs.</summary>
        public static bool SpendsHearts(LevelMode mode) => mode == LevelMode.Campaign;

        /// <summary>
        /// The attempt's records through the level loop: the pending attempt, the win (progress), the loss, a restart and
        /// a leave, and the cancel of a level that failed to load.
        /// </summary>
        public static bool RecordsResult(LevelMode mode) => mode == LevelMode.Campaign;

        /// <summary>Win coins, the x2, chests, event points and tier rewards: the campaign win screen.</summary>
        public static bool PaysRewards(LevelMode mode) => mode == LevelMode.Campaign;

        /// <summary>The continue offer after a loss (paid or free) and the loss warning before giving up.</summary>
        public static bool OffersContinue(LevelMode mode) => mode == LevelMode.Campaign;

        /// <summary>A booster use taken from the saved inventory.</summary>
        public static bool SpendsBoosters(LevelMode mode) => mode == LevelMode.Campaign;

        /// <summary>The green "+" of a booster at 0: Booster purchase and its coin-pack card.</summary>
        public static bool OffersBoosterPurchase(LevelMode mode) => mode == LevelMode.Campaign;

        /// <summary>A booster intro card takes its waiting BoosterIntro grant ("1 free").</summary>
        public static bool TakesBoosterIntroGrant(LevelMode mode) => mode == LevelMode.Campaign;

        /// <summary>
        /// The level's tutorial steps and intro cards run, and the seen flags of the steps and New Feature cards are saved
        /// (a booster intro card's flag follows <see cref="SavesBoosterCardFlag"/>).
        /// </summary>
        public static bool SavesTutorialFlags(LevelMode mode) => mode != LevelMode.Development;

        /// <summary>
        /// A booster intro card closed in this run saves its seen flag (Module 50 follow-up): only in the campaign, so a
        /// card seen in free play still shows at its level in the campaign, with its "1 free" line.
        /// </summary>
        public static bool SavesBoosterCardFlag(LevelMode mode) => mode == LevelMode.Campaign;

        /// <summary>The pause panel's Restart and Return, and a declined continue, go through the single loss warning first.</summary>
        public static bool WarnsBeforeLoss(LevelMode mode) => mode == LevelMode.Campaign;

        /// <summary>
        /// The level's result goes to the map's host as dialogs (the campaign's result flow or the free play card), not the
        /// development overlay; Auto is never offered on it.
        /// </summary>
        public static bool IsHostedResult(LevelMode mode) => mode != LevelMode.Development;

        /// <summary>The level runs with the fixed free play booster set and shows the "Free play" tag.</summary>
        public static bool IsFreePlay(LevelMode mode) => mode == LevelMode.FreePlay;

        /// <summary>The map hosts the development level list (when the run has a host).</summary>
        public static bool ShowsLevelList(LevelMode mode) => mode == LevelMode.Development;

        /// <summary>
        /// Which pause panel a level of <paramref name="mode"/> opens: the campaign's, free play's, the level list's when
        /// <paramref name="hasLevelList"/>, else the Game scene's own (no Return).
        /// </summary>
        public static LevelRun PauseRun(LevelMode mode, bool hasLevelList)
        {
            switch (mode)
            {
                case LevelMode.Campaign:
                    return LevelRun.Campaign;
                case LevelMode.FreePlay:
                    return LevelRun.FreePlay;
                default:
                    return hasLevelList ? LevelRun.LevelList : LevelRun.Direct;
            }
        }
    }
}
