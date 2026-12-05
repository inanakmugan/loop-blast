namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Win Streak screen's rows (Module 46 follow-up), pure, by the stack gap rule of the other dialogs: the title
    /// plate's reach (its face and lip), one gap, the "Streak N" line, one gap, the tick labels standing on the bar, one
    /// gap, the chest cards one gap apart (each card's lip reserved), one gap, the rules line, one gap, the panel's
    /// padding. Distances are from the screen's top edge.
    /// </summary>
    public static class WinStreakLayout
    {
        /// <summary>The title plate's reach below the top edge: its face centre's drop and lip (<paramref name="plateStackDrop"/>) and half its face.</summary>
        public static float PlateReach(float plateStackDrop, float plateFaceHeight) => plateStackDrop + plateFaceHeight / 2f;

        /// <summary>The "Streak N" line's centre: one gap under the plate.</summary>
        public static float StreakDrop(float plateReach, float gap, float streakLine) => plateReach + gap + streakLine / 2f;

        /// <summary>The bar's centre: one gap under the streak line, then the tick labels' line standing on the bar.</summary>
        public static float BarDrop(float streakDrop, float streakLine, float gap, float tickLine, float barHeight) =>
            streakDrop + streakLine / 2f + gap + tickLine + barHeight / 2f;

        /// <summary>
        /// Whether checkpoint <paramref name="index"/> of <paramref name="count"/> draws a tick (second follow-up): every one
        /// but the last, whose step the bar's end marks; a tick there would poke out over the track's outline.
        /// </summary>
        public static bool HasTick(int index, int count) => index >= 0 && index < count - 1;

        /// <summary>How far a tick label's centre sits above the bar's centre: it stands on the bar.</summary>
        public static float TickLabelLift(float barHeight, float tickLine) => barHeight / 2f + tickLine / 2f;

        /// <summary>The first chest card's face centre: one gap under the bar.</summary>
        public static float FirstChestDrop(float barDrop, float barHeight, float gap, float chestSize) => barDrop + barHeight / 2f + gap + chestSize / 2f;

        /// <summary>The distance between two chest card centres: the face, its lip and one gap.</summary>
        public static float ChestPitch(float chestSize, float lip, float gap) => chestSize + lip + gap;

        /// <summary>
        /// The screen's height for <paramref name="chests"/> chest rows (at least one): the last card's face and lip, one gap,
        /// the rules line, one gap and the padding.
        /// </summary>
        public static float Height(float firstChestDrop, int chests, float chestSize, float lip, float gap, float rulesLine, float padding)
        {
            var rows = chests < 1 ? 1 : chests;
            return firstChestDrop + (rows - 1) * ChestPitch(chestSize, lip, gap) + chestSize / 2f + lip + gap + rulesLine + gap + padding;
        }

        /// <summary>The rules line's centre from the screen's bottom edge: the padding, one gap, half the line.</summary>
        public static float RulesRise(float padding, float gap, float rulesLine) => padding + gap + rulesLine / 2f;
    }
}
