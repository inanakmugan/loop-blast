using System;
using LoopBlast.Meta;
using LoopBlast.Platform;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 47 (D82): the profile through MetaSession over a fake clock and an in-memory store: a new player's name and
    /// no avatar choice, the name rules on a new name, the avatar choice, both saved and read by the next launch, and the
    /// best win streak.
    /// </summary>
    public sealed class MetaSessionProfileTests
    {
        private const int WinStreakLevel = 9;

        private FakeClock clock;
        private InMemorySaveStore store;

        [SetUp]
        public void SetUp()
        {
            clock = new FakeClock(EventFixtures.SeasonStart.AddHours(1));
            store = new InMemorySaveStore();
        }

        private MetaSession NewSession() =>
            new MetaSession(clock, store, MetaConfig.Default, UnlockSchedule.Default, LevelTierTable.Default, EventFixtures.Catalog());

        private static void Win(MetaSession session)
        {
            var level = session.CurrentLevel;
            Assert.IsTrue(session.TryStartLevel(level), $"level {level} starts");
            session.RecordWin(level, 100, false);
        }

        private static void Lose(MetaSession session)
        {
            var level = session.CurrentLevel;
            Assert.IsTrue(session.TryStartLevel(level), $"level {level} starts");
            session.RecordLoss(level);
        }

        [Test]
        public void NewPlayer_DefaultName_NoAvatarChoice()
        {
            var session = NewSession();

            Assert.AreEqual("Player", session.Profile.Name);
            Assert.AreEqual(PlayerProfile.NoAvatarChoice, session.Profile.AvatarChoice);
            Assert.IsFalse(session.Profile.HasAvatarChoice);
        }

        [Test]
        public void SetPlayerName_AppliesTheRules_SavesForTheNextLaunch()
        {
            var session = NewSession();

            Assert.IsTrue(session.SetPlayerName("  Grace   Hopper!! "));

            Assert.AreEqual("Grace Hopper", session.Profile.Name);
            Assert.AreEqual("Grace Hopper", NewSession().Profile.Name, "saved");
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("!!!")]
        [TestCase("Player")]
        public void SetPlayerName_CancelledEmptyOrSame_KeepsTheName(string answer)
        {
            var session = NewSession();
            var saves = store.SaveCount;

            Assert.IsFalse(session.SetPlayerName(answer));

            Assert.AreEqual("Player", session.Profile.Name);
            Assert.AreEqual(saves, store.SaveCount, "nothing saved");
        }

        [Test]
        public void SetAvatarChoice_Saved_SameChoiceChangesNothing()
        {
            var session = NewSession();

            Assert.IsTrue(session.SetAvatarChoice(5));
            Assert.AreEqual(5, NewSession().Profile.AvatarChoice, "saved");
            var saves = store.SaveCount;
            Assert.IsFalse(session.SetAvatarChoice(5));
            Assert.AreEqual(saves, store.SaveCount);
            Assert.IsTrue(session.SetAvatarChoice(PlayerProfile.NoAvatarChoice), "back to the name's avatar");
        }

        [Test]
        public void SetAvatarChoice_BelowNone_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NewSession().SetAvatarChoice(-2));
        }

        // The profile survives every other change to the state (a win, a loss, a booster, the daily record).
        [Test]
        public void Profile_KeptThroughOtherChanges()
        {
            var session = NewSession();
            session.SetPlayerName("Ada");
            session.SetAvatarChoice(3);

            Win(session);
            Lose(session);
            session.CreditCoins(10);

            Assert.AreEqual("Ada", session.Profile.Name);
            Assert.AreEqual(3, session.Profile.AvatarChoice);
        }

        [Test]
        public void BestWinStreak_NoWinStreakYet_Zero()
        {
            Assert.AreEqual(0, NewSession().BestWinStreak);
        }

        // The highest streak the Win Streak showed: rises with each win, stays after a loss and after the top checkpoint's restart.
        [Test]
        public void BestWinStreak_RisesStaysAfterLossAndRestart()
        {
            var session = NewSession();
            session.DevSetCurrentLevel(WinStreakLevel);
            Win(session);
            Win(session);
            Assert.AreEqual(2, session.BestWinStreak);

            Lose(session);
            Assert.AreEqual(2, session.BestWinStreak, "a loss keeps the best");

            for (var i = 0; i < 10; i++)
            {
                Win(session);
            }

            Assert.AreEqual(0, session.State.EventOf(EventFixtures.StreakId).Points, "the streak restarted after its top checkpoint");
            Assert.AreEqual(10, session.BestWinStreak, "the top it reached");
            Assert.AreEqual(10, NewSession().BestWinStreak, "saved");
        }
    }
}
