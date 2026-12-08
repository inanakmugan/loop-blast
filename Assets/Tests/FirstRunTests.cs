using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.Serialization;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 first-run check: a clean save (a private browser window, or a new itch.io upload path) starts a new
    /// player at level 1 with its tutorial, the default name "Player" and its avatar, the starting coins and full hearts,
    /// no boosters; nothing on the map is unlocked yet; the one thing a first run writes is the progress snapshot.
    /// </summary>
    public sealed class FirstRunTests
    {
        private const string Key = "Test.MetaState";
        private const string BackupKey = "Test.MetaState.Backup";

        // The default name's avatar (FNV-1a of "Player" modulo the 12 avatars); Module 47 shows it until a choice is made.
        private const int PlayerNameAvatar = 4;
        private const int AvatarCount = 12;

        private DictionaryTextStorage storage;
        private FakeClock clock;
        private List<string> warnings;

        [SetUp]
        public void SetUp()
        {
            storage = new DictionaryTextStorage();
            clock = new FakeClock(MetaTime.Start);
            warnings = new List<string>();
        }

        [TearDown]
        public void TearDown() => CollectionAssert.IsEmpty(warnings, "a clean first run warns about nothing");

        private MetaSession NewSession() =>
            new MetaSession(clock, new TextSaveStore(storage, Key, BackupKey, MetaConfig.Default, LevelTierTable.Default, clock, warnings.Add),
                MetaConfig.Default, UnlockSchedule.Default, LevelTierTable.Default, EventCatalog.None);

        [Test]
        public void NewSession_CleanSave_Level1WithDefaults()
        {
            var session = NewSession();

            Assert.AreEqual(1, session.CurrentLevel);
            Assert.AreEqual(500, session.State.Wallet.Coins, "starting coins (D25)");
            Assert.AreEqual(5, session.HeartCount, "hearts full");
            Assert.AreEqual(MetaConfig.Default.MaxHearts, session.HeartCount);
            Assert.IsFalse(session.IsUnlimitedHearts);
            Assert.AreEqual(MetaState.NoPendingAttempt, session.State.PendingAttempt);
            Assert.AreEqual(MetaState.NoPendingAttempt, session.RecoveredLossLevel);
            Assert.IsFalse(session.State.Continues.IsFreeContinueUsed, "the first continue is still free");
        }

        [Test]
        public void NewSession_CleanSave_NoBoosters()
        {
            var session = NewSession();

            foreach (var count in session.State.Boosters.Counts)
            {
                Assert.AreEqual(0, count);
            }
        }

        [Test]
        public void NewSession_CleanSave_DefaultNameAndItsAvatar()
        {
            var session = NewSession();

            Assert.AreEqual("Player", session.State.Profile.Name, "D82");
            Assert.IsFalse(session.State.Profile.HasAvatarChoice);
            Assert.AreEqual(PlayerNameAvatar, AvatarBadge.PlayerAvatarIndex(session.State.Profile.AvatarChoice, session.State.Profile.Name,
                AvatarCount));
        }

        [Test]
        public void NewSession_CleanSave_Level1TutorialShowsNothingElseUnlocked()
        {
            var session = NewSession();
            var script = TutorialScriptJson.Read(SimTestHelpers.ShippedTutorialJson());

            var tutorial = TutorialPresenter.ForLevel(script, session, 1);

            Assert.IsTrue(tutorial.HasTutorial, "level 1 teaches picking a Shooter");
            Assert.IsFalse(tutorial.IsComplete, "and a new player has not seen it");
            Assert.AreEqual(Feature.TutorialPickShooter, script.TutorialAt(session.Schedule, 1).Feature);
            Assert.IsFalse(session.IsDailyUnlocked, "Daily Rewards open at level 4");
            Assert.IsFalse(session.Schedule.IsUnlocked(Feature.WinStreak, session.CurrentLevel));
            Assert.IsFalse(session.Schedule.IsUnlocked(Feature.PixelPass, session.CurrentLevel));
        }

        [Test]
        public void NewSession_CleanSave_WritesOnlyTheSnapshot()
        {
            NewSession();

            Assert.IsTrue(storage.HasKey(Key), "the new player is saved at once");
            Assert.IsFalse(storage.HasKey(BackupKey), "no backup without an unreadable save");
            Assert.AreEqual(1, storage.FlushCount);
        }

        [Test]
        public void NewSession_AfterFirstRun_LoadsTheSamePlayer()
        {
            NewSession();

            var second = NewSession();

            Assert.AreEqual(1, second.CurrentLevel);
            Assert.AreEqual(500, second.State.Wallet.Coins);
            Assert.AreEqual("Player", second.State.Profile.Name);
        }
    }
}
