namespace LoopBlast.Meta
{
    /// <summary>
    /// The four boosters as Meta knows them, in booster-bar order (MECHANICS 9).
    /// Meta cannot see the Runtime BoosterKind, so it keeps its own id; the
    /// values match BoosterKind one to one and Runtime maps between them.
    /// </summary>
    public enum BoosterId
    {
        /// <summary>Tray total +1 for the current level.</summary>
        AddTray = 0,

        /// <summary>Pick any Queue entry (D29).</summary>
        Hand = 1,

        /// <summary>Permute the unlinked Queue entries (D17).</summary>
        Shuffle = 2,

        /// <summary>Clear one Color everywhere (D40).</summary>
        SuperShooter = 3
    }

    /// <summary>Facts about <see cref="BoosterId"/> shared by inventory and schedule.</summary>
    public static class BoosterIds
    {
        /// <summary>Number of boosters; inventory arrays are this long.</summary>
        public const int Count = 4;

        /// <summary>The unlock feature that introduces <paramref name="id"/>.</summary>
        public static Feature FeatureOf(BoosterId id)
        {
            switch (id)
            {
                case BoosterId.AddTray:
                    return Feature.AddTray;
                case BoosterId.Hand:
                    return Feature.Hand;
                case BoosterId.Shuffle:
                    return Feature.Shuffle;
                case BoosterId.SuperShooter:
                    return Feature.SuperShooter;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(id), id, "Unknown booster.");
            }
        }
    }
}
