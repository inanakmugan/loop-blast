using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 47 (D82): the Profile dialog's presenter over a fake session: the avatar pick, the stats and the labels.
    /// Module 47 third follow-up: the name dialog's Save goes through Rename (the cleaned name saved, an empty field
    /// keeping the name); the browser and Dev prompts are gone.
    /// </summary>
    public sealed class ProfilePresenterTests
    {
        // The kit's 12 avatars (UiKitSet.AvatarCount).
        private const int Avatars = 12;

        private static (UiTestSession Test, ProfilePresenter Profile) Make()
        {
            var test = new UiTestSession();
            return (test, new ProfilePresenter(test.Session, Avatars));
        }

        [Test]
        public void Rename_TypedName_SavesTheCleanedName()
        {
            var (test, profile) = Make();

            Assert.IsTrue(profile.Rename("Ada Lovelace "));

            Assert.AreEqual("Ada Lovelace", profile.Name, "a trailing space is trimmed");
            Assert.AreEqual("Ada Lovelace", test.NewSession().Profile.Name, "saved");
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Player")]
        public void Rename_EmptyOrSame_KeepsTheName(string typed)
        {
            var (_, profile) = Make();

            Assert.IsFalse(profile.Rename(typed));

            Assert.AreEqual("Player", profile.Name);
        }

        [Test]
        public void NameMaxLength_TheMetaLimit()
        {
            Assert.AreEqual(12, Make().Profile.NameMaxLength);
        }

        [Test]
        public void AvatarIndex_NoChoice_TheNamesAvatar_ThenThePick()
        {
            var (test, profile) = Make();
            Assert.AreEqual(AvatarBadge.AvatarIndex("Player", Avatars), profile.AvatarIndex, "a new player: the name's avatar");

            var other = (profile.AvatarIndex + 1) % Avatars;
            Assert.IsTrue(profile.Pick(other));

            Assert.AreEqual(other, profile.AvatarIndex);
            Assert.AreEqual(other, test.NewSession().Profile.AvatarChoice, "saved at once");
            Assert.IsFalse(profile.Pick(other), "the same pick changes nothing shown");
        }

        // A new name moves the avatar only while nothing was picked.
        [Test]
        public void AvatarIndex_AfterAPick_NameChangeKeepsIt()
        {
            var (_, profile) = Make();
            profile.Pick(4);

            profile.Rename("Someone Else");

            Assert.AreEqual(4, profile.AvatarIndex);
        }

        [TestCase(-1)]
        [TestCase(Avatars)]
        public void Pick_OutsideTheAvatars_Throws(int index)
        {
            var (_, profile) = Make();

            Assert.Throws<ArgumentOutOfRangeException>(() => profile.Pick(index));
        }

        [Test]
        public void Stats_LevelsCompletedAndBestStreak()
        {
            var (test, profile) = Make();
            Assert.AreEqual("0", profile.LevelsText);
            Assert.AreEqual("0", profile.StreakText);

            test.WinLevels(4);

            Assert.AreEqual(4, profile.LevelsCompleted);
            Assert.AreEqual("4", profile.LevelsText);
            Assert.AreEqual(test.Session.BestWinStreak, profile.BestWinStreak);
        }

        [Test]
        public void Labels()
        {
            Assert.AreEqual("Profile", ProfilePresenter.Title);
            Assert.AreEqual("Edit", ProfilePresenter.EditLabel);
            Assert.AreEqual("Levels completed", ProfilePresenter.LevelsLabel);
            Assert.AreEqual("Best win streak", ProfilePresenter.StreakLabel);
        }

        [Test]
        public void Constructor_NoAvatars_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ProfilePresenter(new UiTestSession().Session, 0));
        }
    }
}
