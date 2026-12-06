using System;
using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Save format 2 (Module 35): the tutorial flags round-trip, a format 1 save migrates with the levels already
    /// passed counted as seen, the migrated state is written as format 2 (so it migrates once), and bad flag data
    /// is refused through the store's backup path.
    /// </summary>
    public sealed class MetaStateMigrationTests
    {
        private static readonly DateTime Now = MetaTime.Start;

        private static MetaState Read(string json) => MetaStateMapper.Read(json, MetaConfig.Default, LevelTierTable.Default, Now);

        // A format 1 save as Module 31 to 34 wrote it: no tutorials key.
        private static string Version1(int highestCompleted) =>
            "{\"formatVersion\":1,\"coins\":620,\"progression\":{\"highestCompleted\":" + highestCompleted + "}}";

        [Test]
        public void CurrentFormatVersion_Is2()
        {
            Assert.AreEqual(2, MetaState.CurrentFormatVersion);
            Assert.AreEqual(2, MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now).FormatVersion);
        }

        [Test]
        public void Read_Version1NewPlayer_NothingSeen()
        {
            var state = Read(Version1(0));

            Assert.AreEqual(0, state.Tutorials.SeenThroughLevel, "level 1 still teaches");
            Assert.AreEqual(MetaState.CurrentFormatVersion, state.FormatVersion);
            Assert.AreEqual(620, state.Wallet.Coins);
        }

        [Test]
        public void Read_Version1At12_LevelsPassedCountAsSeen()
        {
            var state = Read(Version1(12));

            Assert.AreEqual(12, state.Tutorials.SeenThroughLevel);
            Assert.IsTrue(state.Tutorials.IsLevelCovered(1), "the level 1 tutorial does not show again");
            Assert.IsTrue(state.Tutorials.IsBoosterCardSeen(BoosterId.SuperShooter, 11));
            Assert.IsTrue(state.Tutorials.IsFeatureCardSeen(Feature.HardPixel, 10));
            Assert.IsFalse(state.Tutorials.IsFeatureCardSeen(Feature.Key, 13), "the next card still shows");
        }

        [Test]
        public void Read_Version1_WritesVersion2_AndReadsBackTheSame()
        {
            var migrated = Read(Version1(12));
            var written = MetaStateMapper.Write(migrated);

            StringAssert.Contains("\"formatVersion\":2", written);
            var again = Read(written);

            Assert.AreEqual(12, again.Tutorials.SeenThroughLevel);
            Assert.AreEqual(migrated.Progression.HighestCompleted, again.Progression.HighestCompleted);
        }

        // After the migration, progress made in format 2 is never re-migrated: level 13 won later stays unseen.
        [Test]
        public void Read_Version2_DoesNotMigrateAgain()
        {
            var state = Read(Version1(12)).WithProgression(Read(Version1(12)).Progression.RecordWin(13, 500));

            var again = Read(MetaStateMapper.Write(state));

            Assert.AreEqual(13, again.Progression.HighestCompleted);
            Assert.AreEqual(12, again.Tutorials.SeenThroughLevel);
        }

        [Test]
        public void WriteRead_Version2_EveryFlagRoundTrips()
        {
            var flags = TutorialFlags.None.WithStepsDone(1, 3).WithStepsDone(3, 1).WithFeatureCardSeen(Feature.Door)
                .WithFeatureCardSeen(Feature.Key).WithBoosterCardSeen(BoosterId.Shuffle).WithSeenThroughLevel(2);
            var state = MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now).WithTutorials(flags);

            var read = Read(MetaStateMapper.Write(state));

            Assert.AreEqual(3, read.Tutorials.StepsDone(1));
            Assert.AreEqual(1, read.Tutorials.StepsDone(3));
            CollectionAssert.AreEqual(new[] { Feature.Key, Feature.Door }, read.Tutorials.SeenFeatures());
            CollectionAssert.AreEqual(new[] { false, false, true, false }, read.Tutorials.BoosterCardsSeen);
            Assert.AreEqual(2, read.Tutorials.SeenThroughLevel);
        }

        [Test]
        public void Write_FeatureCardsByName()
        {
            var state = MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now).WithTutorials(TutorialFlags.None.WithFeatureCardSeen(Feature.Door));

            StringAssert.Contains("\"featureCardsSeen\":[\"Door\"]", MetaStateMapper.Write(state));
        }

        [Test]
        public void Read_Version2WithoutTutorials_NewPlayerFlags()
        {
            var state = Read("{\"formatVersion\":2,\"progression\":{\"highestCompleted\":12}}");

            Assert.AreEqual(0, state.Tutorials.SeenThroughLevel, "only format 1 counts passed levels as seen");
        }

        // Module 38 follow-up: a format 2 save written before the Slots-full flag existed reads as not seen.
        [Test]
        public void Read_Version2WithoutSlotsFullKey_NotSeen()
        {
            var state = Read("{\"formatVersion\":2,\"tutorials\":{\"stepLevels\":[1,2,3],\"stepsDone\":[3,4,2],\"seenThroughLevel\":0}}");

            Assert.IsFalse(state.Tutorials.IsSlotsFullStepFlagSet);
            Assert.IsFalse(state.Tutorials.IsSlotsFullStepSeen(3));
            Assert.AreEqual(2, state.Tutorials.StepsDone(3), "the rest reads as before");
            Assert.AreEqual(MetaState.CurrentFormatVersion, state.FormatVersion);
        }

        [Test]
        public void Write_SlotsFullStepSeen_RoundTripsInFormat2()
        {
            var state = MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now);
            var seen = state.WithTutorials(state.Tutorials.WithSlotsFullStepSeen());

            var written = MetaStateMapper.Write(seen);

            StringAssert.Contains("\"formatVersion\":2", written);
            StringAssert.Contains("\"slotsFullStepSeen\":true", written);
            Assert.IsTrue(Read(written).Tutorials.IsSlotsFullStepFlagSet);
            Assert.IsFalse(Read(MetaStateMapper.Write(state)).Tutorials.IsSlotsFullStepFlagSet);
        }

        [Test]
        public void Read_ShortBoosterCardArray_Padded()
        {
            var state = Read("{\"formatVersion\":2,\"tutorials\":{\"boosterCardsSeen\":[true]}}");

            CollectionAssert.AreEqual(new[] { true, false, false, false }, state.Tutorials.BoosterCardsSeen);
        }

        [TestCase("{\"formatVersion\":2,\"tutorials\":{\"featureCardsSeen\":[\"Teleporter\"]}}")]
        [TestCase("{\"formatVersion\":2,\"tutorials\":{\"featureCardsSeen\":[\"3\"]}}")]
        [TestCase("{\"formatVersion\":2,\"tutorials\":{\"boosterCardsSeen\":[true,true,true,true,true]}}")]
        public void Read_BadFlags_Throws(string json)
        {
            Assert.Throws<FormatException>(() => Read(json));
        }

        [Test]
        public void Read_StepArraysOfDifferentLength_Throws()
        {
            Assert.Catch<ArgumentException>(() => Read("{\"formatVersion\":2,\"tutorials\":{\"stepLevels\":[1,2],\"stepsDone\":[1]}}"));
        }

        [Test]
        public void TextSaveStore_BadFlags_BackupAndFreshStart()
        {
            var storage = new DictionaryTextStorage();
            const string key = "save";
            const string backup = "save_backup";
            var bad = "{\"formatVersion\":2,\"tutorials\":{\"featureCardsSeen\":[\"Teleporter\"]}}";
            storage.SetString(key, bad);
            string warning = null;
            var store = new TextSaveStore(storage, key, backup, MetaConfig.Default, LevelTierTable.Default, new FakeClock(Now), text => warning = text);

            Assert.IsFalse(store.TryLoad(out _));
            Assert.AreEqual(bad, storage.GetString(backup));
            Assert.IsNotNull(warning);
        }

        [Test]
        public void TextSaveStore_Version1_LoadsMigrated()
        {
            var storage = new DictionaryTextStorage();
            storage.SetString("save", Version1(5));
            var store = new TextSaveStore(storage, "save", "save_backup", MetaConfig.Default, LevelTierTable.Default, new FakeClock(Now), _ => { });

            Assert.IsTrue(store.TryLoad(out var state));
            Assert.AreEqual(5, state.Tutorials.SeenThroughLevel);
            store.Save(state);
            StringAssert.Contains("\"formatVersion\":2", storage.GetString("save"));
        }

        // ---- Module 47 (D82): the profile and the best streak, new keys of format 2 ----

        // A save written by this build reads back with the name, the avatar and the best streak intact.
        [Test]
        public void WriteRead_ProfileAndBestStreak_RoundTrip()
        {
            var state = MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now)
                .WithProfile(new PlayerProfile("İnan Şeyma", 7))
                .WithEvent(new EventProgress("win-streak", 2, 0, 0, false, 10));

            var again = Read(MetaStateMapper.Write(state));

            Assert.AreEqual("İnan Şeyma", again.Profile.Name);
            Assert.AreEqual(7, again.Profile.AvatarChoice);
            Assert.AreEqual(2, again.EventOf("win-streak").Points);
            Assert.AreEqual(10, again.EventOf("win-streak").BestPoints);
            Assert.AreEqual(MetaState.CurrentFormatVersion, again.FormatVersion, "still format 2");
        }

        [Test]
        public void WriteRead_NoAvatarChoice_RoundTrips()
        {
            var state = MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now);

            var again = Read(MetaStateMapper.Write(state));

            Assert.AreEqual("Player", again.Profile.Name);
            Assert.AreEqual(PlayerProfile.NoAvatarChoice, again.Profile.AvatarChoice);
        }

        // An older format 2 save (Modules 35 to 46) has no profile and no best: the default name, no choice, best = points.
        [Test]
        public void Read_OlderVersion2_DefaultProfile_BestStartsAtTheStreak()
        {
            var state = Read("{\"formatVersion\":2,\"coins\":620,\"events\":[{\"eventId\":\"win-streak\",\"points\":4,\"freeTiersPaid\":1," +
                             "\"paidTiersPaid\":0,\"hasPaidTrack\":false}]}");

            Assert.AreEqual("Player", state.Profile.Name);
            Assert.AreEqual(PlayerProfile.NoAvatarChoice, state.Profile.AvatarChoice);
            Assert.AreEqual(4, state.EventOf("win-streak").BestPoints, "started at the current streak");
            Assert.AreEqual(620, state.Wallet.Coins);
        }

        [Test]
        public void Read_Version1_DefaultProfile()
        {
            var state = Read(Version1(3));

            Assert.AreEqual("Player", state.Profile.Name);
            Assert.AreEqual(PlayerProfile.NoAvatarChoice, state.Profile.AvatarChoice);
        }

        // A hand-edited name is cleaned on load; nothing usable left reads as the default name.
        [TestCase("  Ada<script>  ", "Adascript")]
        [TestCase("!!!", "Player")]
        [TestCase("", "Player")]
        public void Read_SavedName_CleanedByTheRules(string saved, string expected)
        {
            var state = Read("{\"formatVersion\":2,\"profile\":{\"name\":\"" + saved + "\",\"avatar\":2}}");

            Assert.AreEqual(expected, state.Profile.Name);
            Assert.AreEqual(2, state.Profile.AvatarChoice);
        }

        // A choice past the kit's avatars is kept (the menus show the name's avatar for it); one below "none" is refused.
        [Test]
        public void Read_AvatarChoice_PastTheKitKept_BelowNoneRefused()
        {
            Assert.AreEqual(40, Read("{\"formatVersion\":2,\"profile\":{\"name\":\"Ada\",\"avatar\":40}}").Profile.AvatarChoice);
            Assert.Throws<FormatException>(() => Read("{\"formatVersion\":2,\"profile\":{\"name\":\"Ada\",\"avatar\":-2}}"));
        }

        // A best below the saved points cannot be a state; the store keeps the text as a backup and starts fresh.
        [Test]
        public void TextSaveStore_BestBelowPoints_BackupAndFreshStart()
        {
            var storage = new DictionaryTextStorage();
            var bad = "{\"formatVersion\":2,\"events\":[{\"eventId\":\"win-streak\",\"points\":4,\"freeTiersPaid\":1,\"paidTiersPaid\":0," +
                      "\"hasPaidTrack\":false,\"bestPoints\":2}]}";
            storage.SetString("save", bad);
            var store = new TextSaveStore(storage, "save", "save_backup", MetaConfig.Default, LevelTierTable.Default, new FakeClock(Now), _ => { });

            Assert.IsFalse(store.TryLoad(out _));
            Assert.AreEqual(bad, storage.GetString("save_backup"));
        }

        // Through the store: a profile saved by this build loads in the next launch.
        [Test]
        public void TextSaveStore_Profile_SavedAndLoaded()
        {
            var storage = new DictionaryTextStorage();
            var store = new TextSaveStore(storage, "save", "save_backup", MetaConfig.Default, LevelTierTable.Default, new FakeClock(Now), _ => { });
            store.Save(MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now).WithProfile(new PlayerProfile("Ada", 11)));

            Assert.IsTrue(store.TryLoad(out var state));
            Assert.AreEqual("Ada", state.Profile.Name);
            Assert.AreEqual(11, state.Profile.AvatarChoice);
        }
    }
}
