using System.Collections.Generic;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 39 follow-up: a calendar box's rewards (day 7 holds three) never overlap and stay inside the box, under
    /// the day label, each amount under its own icon.
    /// </summary>
    public sealed class DailyBoxLayoutTests
    {
        // UiConfig's and the calendar view's defaults.
        private static readonly Vector2 BoxSize = new Vector2(3.4f, 4.6f);
        private const float DayLabelYFraction = 0.36f;
        private const float DayFontSize = 5f;
        private const float MaxSide = 1.3f;
        private const int PerRow = 2;
        private const float Gap = 0.12f;
        private const float FontPerSide = 3.6f;
        private const float GapFraction = 0.08f;
        private const float Epsilon = 1e-4f;

        private static Rect Content => DailyBoxLayout.ContentRect(BoxSize, BoxSize.y * DayLabelYFraction, DayFontSize, Gap);

        [TestCase(1, PerRow)]
        [TestCase(2, PerRow)]
        [TestCase(3, PerRow)]
        [TestCase(3, 3)]
        public void Rewards_NoIconOrAmountOverlaps_AllInsideTheBox(int count, int perRow)
        {
            var rects = Layout(count, perRow, out var side);
            var content = Content;

            Assert.Greater(side, 0f);
            for (var i = 0; i < rects.Count; i++)
            {
                Assert.IsTrue(Inside(rects[i], content), $"rect {i} inside the box's content area");
                for (var j = i + 1; j < rects.Count; j++)
                {
                    Assert.IsFalse(rects[i].Overlaps(rects[j]), $"rects {i} and {j} overlap ({count} rewards, {perRow} per row)");
                }
            }
        }

        // The owner's report: day 7's three rewards overlapped. They now sit in two rows.
        [Test]
        public void Day7_ThreeRewards_TwoRows()
        {
            Assert.AreEqual(2, DailyBoxLayout.Columns(3, PerRow));
            Assert.AreEqual(2, DailyBoxLayout.Rows(3, PerRow));
            var first = DailyBoxLayout.IconCenter(0, 3, PerRow, Content, 1f, Gap, FontPerSide, GapFraction);
            var third = DailyBoxLayout.IconCenter(2, 3, PerRow, Content, 1f, Gap, FontPerSide, GapFraction);

            Assert.Less(third.y, first.y, "the third reward on the second row");
            Assert.AreEqual(Content.center.x, third.x, Epsilon, "a lone reward is centred");
        }

        [Test]
        public void IconSide_OneReward_TheLargestAllowed()
        {
            Assert.AreEqual(MaxSide, DailyBoxLayout.IconSide(1, PerRow, Content, MaxSide, Gap, FontPerSide, GapFraction), Epsilon);
        }

        [Test]
        public void Content_UnderTheDayLabel()
        {
            var labelBottom = BoxSize.y * DayLabelYFraction - UiLayout.LineHeight(DayFontSize) / 2f;

            Assert.LessOrEqual(Content.yMax, labelBottom);
            Assert.GreaterOrEqual(Content.yMin, -BoxSize.y / 2f);
        }

        // Every icon rect, then every amount rect.
        private static List<Rect> Layout(int count, int perRow, out float side)
        {
            var content = Content;
            side = DailyBoxLayout.IconSide(count, perRow, content, MaxSide, Gap, FontPerSide, GapFraction);
            var pitch = DailyBoxLayout.Pitch(count, perRow, content);
            var rects = new List<Rect>();
            for (var i = 0; i < count; i++)
            {
                var center = DailyBoxLayout.IconCenter(i, count, perRow, content, side, Gap, FontPerSide, GapFraction);
                rects.Add(DailyBoxLayout.IconRect(center, side));
                var amount = DailyBoxLayout.AmountRect(center, side, pitch, Gap, FontPerSide, GapFraction);
                Assert.LessOrEqual(amount.yMax, center.y - side / 2f + Epsilon, $"amount {i} under its icon");
                rects.Add(amount);
            }

            return rects;
        }

        private static bool Inside(Rect rect, Rect area) =>
            rect.xMin >= area.xMin - Epsilon && rect.xMax <= area.xMax + Epsilon && rect.yMin >= area.yMin - Epsilon && rect.yMax <= area.yMax + Epsilon;
    }
}
