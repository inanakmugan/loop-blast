using LoopBlast.UI;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// How a Daily calendar day's card looks in each state (Module 46, D81), pure: today's day on the yellow card, a
    /// claimed day on the cream card faded (as the locked Pixel Pass rewards are) with the check at full alpha, a later
    /// day on the plain cream card. The fade comes from UiConfig dailyClaimedAlpha.
    /// </summary>
    public static class DailyCardStyle
    {
        /// <summary>The card a day of <paramref name="state"/> sits on.</summary>
        public static ToyCardImage ImageOf(DailyDayState state) => state == DailyDayState.Today ? ToyCardImage.Yellow : ToyCardImage.Cream;

        /// <summary>The alpha of a day's card and its rewards: <paramref name="claimedAlpha"/> once claimed, else opaque.</summary>
        public static float AlphaOf(DailyDayState state, float claimedAlpha) => state == DailyDayState.Claimed ? claimedAlpha : 1f;

        /// <summary>Whether the day shows the check: only once claimed.</summary>
        public static bool HasCheck(DailyDayState state) => state == DailyDayState.Claimed;
    }
}
