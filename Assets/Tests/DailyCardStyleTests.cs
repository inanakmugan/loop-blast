using LoopBlast.Runtime;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 46 (D81): a Daily calendar day's card by state: today yellow, a claimed day cream and faded with the check,
    /// a later day plain cream.
    /// </summary>
    public sealed class DailyCardStyleTests
    {
        private const float ClaimedAlpha = 0.45f;

        [TestCase(DailyDayState.Today, ToyCardImage.Yellow)]
        [TestCase(DailyDayState.Claimed, ToyCardImage.Cream)]
        [TestCase(DailyDayState.Upcoming, ToyCardImage.Cream)]
        public void ImageOf_TodayYellow_OthersCream(DailyDayState state, ToyCardImage expected)
        {
            Assert.AreEqual(expected, DailyCardStyle.ImageOf(state));
        }

        [TestCase(DailyDayState.Today, 1f)]
        [TestCase(DailyDayState.Claimed, ClaimedAlpha)]
        [TestCase(DailyDayState.Upcoming, 1f)]
        public void AlphaOf_OnlyClaimedFaded(DailyDayState state, float expected)
        {
            Assert.AreEqual(expected, DailyCardStyle.AlphaOf(state, ClaimedAlpha));
        }

        [TestCase(DailyDayState.Today, false)]
        [TestCase(DailyDayState.Claimed, true)]
        [TestCase(DailyDayState.Upcoming, false)]
        public void HasCheck_OnlyClaimed(DailyDayState state, bool expected)
        {
            Assert.AreEqual(expected, DailyCardStyle.HasCheck(state));
        }
    }
}
