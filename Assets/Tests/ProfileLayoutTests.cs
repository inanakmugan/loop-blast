using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 47 (D82): the Profile dialog's layout at the UiConfig defaults: one even stack gap between the title plate,
    /// the large avatar (its lip reserved), the name row, the picker and the stat cards; the picker grid and the stat
    /// cards inside the face; the yellow mark clear of every neighbour's disc; the name and Edit centred together; the
    /// text at its minimums; the dialog inside the 9:16 reference height. Unity only (UiConfig); not in the CI list.
    /// </summary>
    public sealed class ProfileLayoutTests
    {
        private const float Epsilon = 0.0005f;
        private const int Avatars = UiKitSet.AvatarCount;

        private UiConfig config;
        private ProfileSizes sizes;
        private ProfileLayout layout;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<UiConfig>();
            sizes = config.ProfileSizes;
            layout = ProfileLayout.From(sizes, Avatars);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        private float Top => layout.Height / 2f;

        private float Bottom => -layout.Height / 2f;

        private float AvatarLip => sizes.AvatarSize * UiConfig.AvatarDiscLipFraction;

        [Test]
        public void Defaults_FitAndInsideTheReferenceHeight()
        {
            Assert.IsTrue(layout.FitsWidth);
            Assert.AreEqual(3, layout.Rows, "12 avatars in rows of 4");
            Assert.Less(layout.Height, 2f * Layout.ReferenceHalfHeight);
            Assert.AreEqual(new Vector2(16f, layout.Height), layout.Size);
        }

        // The Module 45 rule: every visible gap is the one stack gap, the lips and the button drop reserved.
        [Test]
        public void Stack_EvenGaps()
        {
            var gap = sizes.Gap;
            var plateBottom = Top - sizes.TitlePlateDrop - sizes.TitlePlateHeight / 2f;
            var avatarTop = layout.AvatarCenter.y + sizes.AvatarSize / 2f;
            var avatarBottom = layout.AvatarCenter.y - sizes.AvatarSize / 2f - AvatarLip;
            Assert.AreEqual(gap, plateBottom - avatarTop, Epsilon, "plate to avatar");

            var editTop = layout.NameRowY + sizes.EditButtonSize.y / 2f;
            var editBottom = layout.NameRowY - sizes.EditButtonSize.y / 2f - UiLayout.ButtonShadowDrop;
            Assert.AreEqual(gap, avatarBottom - editTop, Epsilon, "avatar to the name row");

            var markTop = layout.MarkRect(0).yMax;
            var markBottom = layout.MarkRect(Avatars - 1).yMin - sizes.CardLip;
            Assert.AreEqual(gap, editBottom - markTop, Epsilon, "name row to the picker's top mark");

            var cardTop = layout.StatCardY + sizes.StatCardHeight / 2f;
            var cardBottom = layout.StatCardY - sizes.StatCardHeight / 2f - sizes.CardLip;
            Assert.AreEqual(gap, markBottom - cardTop, Epsilon, "picker to the stat cards");
            Assert.AreEqual(gap + sizes.Padding.y, cardBottom - Bottom, Epsilon, "one gap and the padding under the cards");
        }

        // Rows of four, left to right, the grid centred and inside the face with room for the mark.
        [Test]
        public void Picker_GridCentredInsideTheFace()
        {
            var half = sizes.ContentWidth / 2f;
            for (var i = 0; i < Avatars; i++)
            {
                var mark = layout.MarkRect(i);
                Assert.GreaterOrEqual(mark.xMin, -half - Epsilon, $"avatar {i} mark inside the face");
                Assert.LessOrEqual(mark.xMax, half + Epsilon, $"avatar {i} mark inside the face");
            }

            Assert.AreEqual(-layout.PickerCenter(3).x, layout.PickerCenter(0).x, Epsilon, "centred");
            Assert.AreEqual(layout.PickerCenter(0).y, layout.PickerCenter(3).y, Epsilon, "one row");
            Assert.AreEqual(sizes.PickerAvatarSize + sizes.PickerGap.y, layout.PickerCenter(0).y - layout.PickerCenter(4).y, Epsilon, "next row");
            Assert.AreEqual(sizes.PickerAvatarSize + sizes.PickerGap.x, layout.PickerCenter(1).x - layout.PickerCenter(0).x, Epsilon);
        }

        // The yellow card behind the current avatar never covers a neighbour's disc face (its tap area), in any direction.
        [Test]
        public void Mark_ClearOfEveryNeighboursDisc()
        {
            Assert.IsTrue(ProfileLayout.MarkClearsNeighbours(sizes));
            var face = sizes.PickerAvatarSize;
            for (var marked = 0; marked < Avatars; marked++)
            {
                var mark = layout.MarkRect(marked);
                mark.yMin -= sizes.CardLip;
                for (var other = 0; other < Avatars; other++)
                {
                    if (other == marked)
                    {
                        continue;
                    }

                    var center = layout.PickerCenter(other);
                    var disc = new Rect(center.x - face / 2f, center.y - face / 2f, face, face);
                    Assert.IsFalse(mark.Overlaps(disc), $"the mark of {marked} reaches disc {other}");
                }
            }
        }

        // The name and the Edit button side by side, centred together; a long name is held to the room the row leaves.
        [Test]
        public void NameRow_CentredTogether_LongNameHeldToItsRoom()
        {
            layout.NameRow(4f, out var nameX, out var editX);
            var left = nameX - 2f;
            var right = editX + sizes.EditButtonSize.x / 2f;
            Assert.AreEqual(-right, left, Epsilon, "centred");
            Assert.AreEqual(sizes.NameGap, editX - sizes.EditButtonSize.x / 2f - (nameX + 2f), Epsilon, "one gap between");

            layout.NameRow(100f, out nameX, out editX);
            Assert.LessOrEqual(editX + sizes.EditButtonSize.x / 2f, sizes.ContentWidth / 2f + Epsilon, "the button stays inside");
            Assert.AreEqual(sizes.ContentWidth - sizes.EditButtonSize.x - sizes.NameGap, layout.NameMaxWidth, Epsilon);
        }

        // Two cream cards side by side, one stack gap apart, inside the face; the label over the number fits the card.
        [Test]
        public void StatCards_SideBySideInsideTheFace()
        {
            var left = layout.StatCardCenter(0);
            var right = layout.StatCardCenter(1);
            Assert.AreEqual(left.y, right.y);
            Assert.AreEqual(-left.x, right.x, Epsilon);
            Assert.AreEqual(sizes.Gap, right.x - layout.StatCardWidth / 2f - (left.x + layout.StatCardWidth / 2f), Epsilon);
            Assert.AreEqual(sizes.ContentWidth / 2f, right.x + layout.StatCardWidth / 2f, Epsilon);

            layout.StatLines(UiLayout.LineHeight(config.CardTextFontSize), UiLayout.LineHeight(config.ProfileStatValueFontSize), out var labelY,
                out var valueY);
            Assert.Greater(labelY, valueY, "the label over the number");
            Assert.LessOrEqual(labelY + UiLayout.LineHeight(config.CardTextFontSize) / 2f, layout.StatCardY + sizes.StatCardHeight / 2f + Epsilon);
            Assert.GreaterOrEqual(valueY - UiLayout.LineHeight(config.ProfileStatValueFontSize) / 2f, layout.StatCardY - sizes.StatCardHeight / 2f - Epsilon);
        }

        // Module 45 text minimums: the name is a headline, the labels and numbers card text.
        [Test]
        public void Text_AtLeastTheMinimums()
        {
            Assert.GreaterOrEqual(config.ProfileNameFontSize, config.MinHeadlineFontSize);
            Assert.GreaterOrEqual(config.CardTextFontSize, config.MinCardTextFontSize);
            Assert.GreaterOrEqual(config.ProfileStatValueFontSize, config.MinCardTextFontSize);
        }

        // Module 47 note: the Leaderboard disc at 2.0 units keeps a visible margin, lip included, inside the 150 px row card.
        [Test]
        public void LeaderboardAvatar_DiscWithItsLip_ClearsTheRowCard()
        {
            Assert.IsTrue(LeaderboardRowLayout.AvatarClearsCard(config.AvatarDiscFaceSize, 0f, UiConfig.AvatarDiscLipFraction,
                config.LeaderboardRowFaceHeight));
            Assert.IsFalse(LeaderboardRowLayout.AvatarClearsCard(config.LeaderboardRowFaceHeight, 0f, UiConfig.AvatarDiscLipFraction,
                config.LeaderboardRowFaceHeight), "a disc as tall as the card does not");
            Assert.IsTrue(LeaderboardRowLayout.Parts(config.LeaderboardListArea.width, config.LeaderboardRowFaceHeight, config.LeaderboardRowSizes).Fits);
        }
    }
}
