using System.Collections.Generic;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 39 follow-up: a calendar box's rewards (day 7 holds three) never overlap and stay inside the box, under
    /// the day label, each amount under its own icon. Module 46 (D81): the label and the amounts are cream text at the
    /// card text size (38 px), the amounts no longer grow with the icon, and the boxes are taller to keep day 7's icons.
    /// </summary>
    public sealed class DailyBoxLayoutTests
    {
        // UiConfig's and the calendar view's defaults.
        private static readonly Vector2 BoxSize = new Vector2(3.4f, 5.5f);
        private const float DayLabelYFraction = DailyBoxLayout.DayLabelYFraction;
        private const float DayFontSize = 6.33f;
        private const float MaxSide = 1.3f;
        private const int PerRow = 2;
        private const float Gap = 0.12f;
        private const float AmountFontSize = 6.33f;
        private const float GapFraction = 0.08f;
        private const float MinIconSide = 0.75f;
        private const float Epsilon = 1e-4f;

        private static Rect Content => DailyBoxLayout.ContentRect(BoxSize, BoxSize.y * DayLabelYFraction, DayFontSize, Gap);

        // Module 46: day 7's three rewards keep icons of at least UiConfig dailyMinRewardIconSize with 38 px amounts.
        [Test]
        public void IconSide_ThreeRewards_AtLeastTheMinimum()
        {
            Assert.GreaterOrEqual(DailyBoxLayout.IconSide(3, PerRow, Content, MaxSide, Gap, AmountFontSize, GapFraction), MinIconSide);
        }

        // Module 46 second follow-up: a one-reward day's icon at its own 120 px fits above its 38 px amount; Day 7 keeps its size.
        [Test]
        public void IconSide_SingleRewardLarger_DaySevenUnchanged()
        {
            const float single = 2f;

            Assert.AreEqual(single, DailyBoxLayout.IconSide(1, PerRow, Content, single, Gap, AmountFontSize, GapFraction), Epsilon);
            var center = DailyBoxLayout.IconCenter(0, 1, PerRow, Content, single, Gap, AmountFontSize, GapFraction);
            var amount = DailyBoxLayout.AmountRect(center, single, DailyBoxLayout.Pitch(1, PerRow, Content), Gap, AmountFontSize, GapFraction);
            Assert.IsTrue(Inside(DailyBoxLayout.IconRect(center, single), Content), "the icon inside the box");
            Assert.IsTrue(Inside(amount, Content), "the amount inside the box");
        }

        // Module 46: the amount keeps its size whatever the icon's.
        [Test]
        public void AmountRect_HeightIsTheAmountLine_WhateverTheIcon()
        {
            var small = DailyBoxLayout.AmountRect(Vector2.zero, 0.5f, 1.5f, Gap, AmountFontSize, GapFraction);
            var large = DailyBoxLayout.AmountRect(Vector2.zero, 1.3f, 1.5f, Gap, AmountFontSize, GapFraction);

            Assert.AreEqual(UiLayout.LineHeight(AmountFontSize), small.height, Epsilon);
            Assert.AreEqual(small.height, large.height, Epsilon);
        }

        // Module 46: with the default sizes the two rows of boxes stay clear of the title plate and the Claim button.
        [Test]
        public void BlockFits_DefaultCalendar_TrueAndTooTallFalse()
        {
            const float dialogHeight = 20f;
            const float plateBottom = 10f - 0.167f - 1.467f / 2f;

            Assert.IsTrue(DailyBoxLayout.BlockFits(dialogHeight, 2, BoxSize, 5.9f, 0.1f, 1.06f, plateBottom, 2.133f, 0.6f));
            Assert.IsFalse(DailyBoxLayout.BlockFits(dialogHeight, 2, new Vector2(3.4f, 7f), 7.4f, 0.1f, 1.06f, plateBottom, 2.133f, 0.6f));
        }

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
            var first = DailyBoxLayout.IconCenter(0, 3, PerRow, Content, 1f, Gap, AmountFontSize, GapFraction);
            var third = DailyBoxLayout.IconCenter(2, 3, PerRow, Content, 1f, Gap, AmountFontSize, GapFraction);

            Assert.Less(third.y, first.y, "the third reward on the second row");
            Assert.AreEqual(Content.center.x, third.x, Epsilon, "a lone reward is centred");
        }

        [Test]
        public void IconSide_OneReward_TheLargestAllowed()
        {
            Assert.AreEqual(MaxSide, DailyBoxLayout.IconSide(1, PerRow, Content, MaxSide, Gap, AmountFontSize, GapFraction), Epsilon);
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
            side = DailyBoxLayout.IconSide(count, perRow, content, MaxSide, Gap, AmountFontSize, GapFraction);
            var pitch = DailyBoxLayout.Pitch(count, perRow, content);
            var rects = new List<Rect>();
            for (var i = 0; i < count; i++)
            {
                var center = DailyBoxLayout.IconCenter(i, count, perRow, content, side, Gap, AmountFontSize, GapFraction);
                rects.Add(DailyBoxLayout.IconRect(center, side));
                var amount = DailyBoxLayout.AmountRect(center, side, pitch, Gap, AmountFontSize, GapFraction);
                Assert.LessOrEqual(amount.yMax, center.y - side / 2f + Epsilon, $"amount {i} under its icon");
                rects.Add(amount);
            }

            return rects;
        }

        private static bool Inside(Rect rect, Rect area) =>
            rect.xMin >= area.xMin - Epsilon && rect.xMax <= area.xMax + Epsilon && rect.yMin >= area.yMin - Epsilon && rect.yMax <= area.yMax + Epsilon;
    }
}
