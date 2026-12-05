using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 46 follow-up: the Win Streak rows by the stack gap rule of the other dialogs: the title plate's reach (face and
    /// lip), then one gap before every part (the streak line, the tick labels on the bar, each chest card with its lip, the
    /// rules line) and before the padding.
    /// </summary>
    public sealed class WinStreakLayoutTests
    {
        private const float Tolerance = 1e-4f;
        private const float PlateStackDrop = 0.167f;
        private const float PlateFace = 1.467f;
        private const float Gap = 0.6f;
        private const float Line = 6.67f / 6f;
        private const float Bar = 1.1f;
        private const float Chest = 3.4f;
        private const float Lip = 0.1f;
        private const float Rules = 5.67f / 6f;
        private const float Padding = 0.6f;

        private static float Reach => WinStreakLayout.PlateReach(PlateStackDrop, PlateFace);

        private static float Streak => WinStreakLayout.StreakDrop(Reach, Gap, Line);

        private static float BarDrop => WinStreakLayout.BarDrop(Streak, Line, Gap, Line, Bar);

        private static float FirstChest => WinStreakLayout.FirstChestDrop(BarDrop, Bar, Gap, Chest);

        [Test]
        public void StreakLine_OneGapUnderThePlatesLip()
        {
            Assert.AreEqual(Gap, Streak - Line / 2f - (PlateStackDrop + PlateFace / 2f), Tolerance);
        }

        [Test]
        public void TickLabels_OneGapUnderTheStreakLine_StandingOnTheBar()
        {
            var lift = WinStreakLayout.TickLabelLift(Bar, Line);
            var labelTop = BarDrop - lift - Line / 2f;

            Assert.AreEqual(Gap, labelTop - (Streak + Line / 2f), Tolerance, "a gap between the streak line and the labels");
            Assert.AreEqual(BarDrop - Bar / 2f, BarDrop - lift + Line / 2f, Tolerance, "the labels stand on the bar");
        }

        [Test]
        public void Chests_OneGapUnderTheBar_AndBetweenCards()
        {
            var pitch = WinStreakLayout.ChestPitch(Chest, Lip, Gap);

            Assert.AreEqual(Gap, FirstChest - Chest / 2f - (BarDrop + Bar / 2f), Tolerance);
            Assert.AreEqual(Gap, pitch - Chest - Lip, Tolerance, "a gap under each card's lip");
        }

        // Second follow-up: the last step draws no tick (the bar's end marks it); the others do.
        [Test]
        public void HasTick_EveryStepButTheLast()
        {
            Assert.IsTrue(WinStreakLayout.HasTick(0, 3));
            Assert.IsTrue(WinStreakLayout.HasTick(1, 3));
            Assert.IsFalse(WinStreakLayout.HasTick(2, 3), "the last step");
            Assert.IsFalse(WinStreakLayout.HasTick(0, 1), "a single step is the last");
            Assert.IsFalse(WinStreakLayout.HasTick(-1, 3));
        }

        // Second follow-up: ticks and labels sit on the fill's inner range; a full bar's fill ends exactly at the last label.
        [Test]
        public void BarInnerRange_FullFillMeetsTheLastLabel_InsideTheRim()
        {
            var track = new UnityEngine.Vector2(14f, Bar);
            const float inset = 0.12f;
            var rim = Bar * inset;

            Assert.AreEqual(-7f + rim, DialogLayout.BarInnerX(track, 0f, inset), Tolerance, "the fill's left end");
            Assert.AreEqual(7f - rim, DialogLayout.BarInnerX(track, 1f, inset), Tolerance, "the track face's right edge, not the sprite's");
            Assert.AreEqual(DialogLayout.BarInnerX(track, 1f, inset), DialogLayout.BarFill(track, DialogLayout.InnerFraction(track, 1f, inset), inset).xMax,
                Tolerance, "a full bar meets the last label");
            Assert.AreEqual(DialogLayout.BarInnerX(track, 0.6f, inset), DialogLayout.BarFill(track, DialogLayout.InnerFraction(track, 0.6f, inset), inset).xMax,
                Tolerance, "the fill reaches the 6 of 10 tick");
        }

        [TestCase(1)]
        [TestCase(3)]
        public void Height_LastCardGapRulesGapPadding(int chests)
        {
            var height = WinStreakLayout.Height(FirstChest, chests, Chest, Lip, Gap, Rules, Padding);
            var lastBottom = FirstChest + (chests - 1) * WinStreakLayout.ChestPitch(Chest, Lip, Gap) + Chest / 2f + Lip;
            var rulesCenter = height - WinStreakLayout.RulesRise(Padding, Gap, Rules);

            Assert.AreEqual(Gap, rulesCenter - Rules / 2f - lastBottom, Tolerance, "a gap above the rules");
            Assert.AreEqual(Gap + Padding, height - (rulesCenter + Rules / 2f), Tolerance, "a gap and the padding under the rules");
        }
    }
}
