using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 42 (D76): the leaderboard's medal rows. Module 46 (D81): the rows on the toy panel: the parts of a row in
    /// order inside the card, rows at least 150 px, even gaps, the player's row yellow, and the list area (Module 46
    /// follow-up: from one stack gap under "Demo" to the face's content edge, filled with rows, no covers).
    /// </summary>
    public sealed class LeaderboardRowLayoutTests
    {
        private const float Tolerance = 0.0001f;

        // UiConfig's defaults: a 150 px face, a 6 px lip, a 15 px gap; the row parts' sizes.
        private const float Face = 2.5f;
        private const float Lip = 0.1f;
        private const float Gap = 0.25f;
        private const float PixelsPerUnit = 60f;
        private const float MinRowPixels = 150f;
        private static readonly LeaderboardRowSizes Sizes = new LeaderboardRowSizes(0.4f, 1.6f, 0.3f, 1.4f, Vector2.zero, 3.4f, 6.33f / 6f);
        private static readonly Vector2 Panel = new Vector2(16f, 24f);
        private static readonly Vector2 Padding = new Vector2(0.6f, 0.6f);

        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        [TestCase(4, false)]
        [TestCase(0, false)]
        [TestCase(50, false)]
        public void HasMedal_GoldSilverBronzeOnly(int rank, bool expected) => Assert.AreEqual(expected, LeaderboardRowLayout.HasMedal(rank));

        [Test]
        public void MedalHeight_AShareOfTheFace_RowsDoNotGrow()
        {
            Assert.AreEqual(2.5f, LeaderboardRowLayout.MedalHeight(2.5f, 1f), Tolerance);
            Assert.AreEqual(1.25f, LeaderboardRowLayout.MedalHeight(2.5f, 0.5f), Tolerance);
        }

        [Test]
        public void NumberCenter_OnTheFaceBelowTheMedalsCentre()
        {
            var center = new Vector2(-6.88f, 0f);

            var number = LeaderboardRowLayout.NumberCenter(center, 1.7f, 0.34f);

            Assert.AreEqual(center.x, number.x, Tolerance);
            Assert.AreEqual(-0.5f * 1.7f + 0.34f * 1.7f, number.y, Tolerance);
            Assert.Less(number.y, center.y, "the ribbon is on top, so the face is below the picture's centre");
            Assert.AreEqual(center, LeaderboardRowLayout.NumberCenter(center, 1.7f, 0.5f));
        }

        // D81: the player's row is the yellow card, every other row the cream one.
        [Test]
        public void CardOf_PlayerYellow_OthersCream()
        {
            Assert.AreEqual(ToyCardImage.Yellow, LeaderboardRowLayout.CardOf(true));
            Assert.AreEqual(ToyCardImage.Cream, LeaderboardRowLayout.CardOf(false));
        }

        // Rank, avatar, name and levels left to right inside the card, none overlapping, on the panel's row width.
        [TestCase(14.6f)]
        [TestCase(12f)]
        public void Parts_InOrderInsideTheCard_NoOverlap(float width)
        {
            var parts = LeaderboardRowLayout.Parts(width, Face, Sizes);

            Assert.IsTrue(parts.Fits);
            var rankRight = parts.RankCenter.x + parts.RankWidth / 2f;
            var avatarLeft = parts.AvatarCenter.x - Sizes.AvatarSize / 2f;
            var avatarRight = parts.AvatarCenter.x + Sizes.AvatarSize / 2f;
            Assert.GreaterOrEqual(parts.RankCenter.x - parts.RankWidth / 2f, -width / 2f, "the rank inside the card");
            Assert.LessOrEqual(rankRight, avatarLeft, "the avatar right of the rank");
            Assert.LessOrEqual(avatarRight, parts.Name.xMin, "the name right of the avatar");
            Assert.LessOrEqual(parts.Name.xMax, parts.Levels.xMin, "the levels right of the name");
            Assert.LessOrEqual(parts.Levels.xMax, width / 2f, "the levels inside the card");
            Assert.LessOrEqual(Sizes.AvatarSize / 2f, Face / 2f, "the avatar inside the card's height");
            Assert.LessOrEqual(parts.Name.height, Face);
        }

        [Test]
        public void Parts_TooNarrow_DoesNotFit()
        {
            Assert.IsFalse(LeaderboardRowLayout.Parts(6f, Face, Sizes).Fits);
        }

        // ART-STYLE section 5: list rows at least 150 px at the 1080 x 1920 capture size (60 px per unit).
        [Test]
        public void Rows_AtLeast150Pixels()
        {
            Assert.GreaterOrEqual(Face * PixelsPerUnit, MinRowPixels - Tolerance);
        }

        // Every visible gap between two cards is the gap: the pitch reserves the lip under each face.
        [Test]
        public void RowCenters_EvenGapsBetweenCards()
        {
            var pitch = LeaderboardRowLayout.Pitch(Face, Lip, Gap);
            var top = ListArea().yMax;
            for (var i = 0; i < 4; i++)
            {
                var upper = LeaderboardRowLayout.RowCenterY(i, top, pitch, Face, 0f);
                var lower = LeaderboardRowLayout.RowCenterY(i + 1, top, pitch, Face, 0f);
                var visibleGap = upper - Face / 2f - Lip - (lower + Face / 2f);
                Assert.AreEqual(Gap, visibleGap, Tolerance, $"between rows {i} and {i + 1}");
            }
        }

        // Module 46 follow-up: at rest the first card's top is on the list area's top, one stack gap under "Demo"; no empty band.
        [Test]
        public void RowCenterY_FirstCardTopOnTheListTop_ScrollByWholeRows()
        {
            var pitch = LeaderboardRowLayout.Pitch(Face, Lip, Gap);
            var top = ListArea().yMax;

            Assert.AreEqual(top, LeaderboardRowLayout.RowCenterY(0, top, pitch, Face, 0f) + Face / 2f, Tolerance);
            Assert.AreEqual(top, LeaderboardRowLayout.RowCenterY(3, top, pitch, Face, 3f * pitch) + Face / 2f, Tolerance, "scrolled by three rows");
        }

        // At the farthest scroll the last card's lip rests on the list area's bottom, the face's content edge.
        [Test]
        public void ScrollViewHeight_LastCardRestsOnTheListBottom()
        {
            const int rows = 50;
            var area = ListArea();
            var pitch = LeaderboardRowLayout.Pitch(Face, Lip, Gap);
            var max = rows * pitch - LeaderboardRowLayout.ScrollViewHeight(area, Gap);

            var last = LeaderboardRowLayout.RowCenterY(rows - 1, area.yMax, pitch, Face, max);

            Assert.AreEqual(area.yMin, last - Face / 2f - Lip, Tolerance);
        }

        // The list area sits under the "Demo" note and inside the face's padding (clear of the lower tone band).
        [Test]
        public void ListArea_UnderTheDemoNote_InsideThePadding()
        {
            const float plateDrop = 0.167f;
            const float plateHeight = 1.467f;
            const float stackGap = 0.6f;
            const float demoLine = 5.67f / 6f;

            var area = LeaderboardRowLayout.ListArea(Panel, Padding, plateDrop, plateHeight, stackGap, demoLine);
            var demoY = LeaderboardRowLayout.DemoCenterY(Panel, plateDrop, plateHeight, stackGap, demoLine);

            Assert.AreEqual(demoY - demoLine / 2f - stackGap, area.yMax, Tolerance);
            Assert.AreEqual(Panel.y / 2f - plateDrop - plateHeight / 2f - stackGap - demoLine / 2f, demoY, Tolerance);
            Assert.AreEqual(-Panel.y / 2f + Padding.y, area.yMin, Tolerance);
            Assert.AreEqual(Panel.x - 2f * Padding.x, area.width, Tolerance);
        }

        // A row is drawn only while its whole card is in the list area, so nothing of it shows past the list area.
        [Test]
        public void IsRowShown_OnlyWhileTheWholeCardIsInTheListArea()
        {
            var area = ListArea();

            Assert.IsTrue(LeaderboardRowLayout.IsRowShown(0f, area, Face / 2f, Face / 2f + Lip));
            Assert.IsTrue(LeaderboardRowLayout.IsRowShown(area.yMax - Face / 2f, area, Face / 2f, Face / 2f + Lip));
            Assert.IsFalse(LeaderboardRowLayout.IsRowShown(area.yMax - Face / 2f + 0.01f, area, Face / 2f, Face / 2f + Lip));
            Assert.IsFalse(LeaderboardRowLayout.IsRowShown(area.yMin + Face / 2f, area, Face / 2f, Face / 2f + Lip), "the lip would hang out");
        }

        private static Rect ListArea() => LeaderboardRowLayout.ListArea(Panel, Padding, 0.167f, 1.467f, 0.6f, 5.67f / 6f);
    }
}
