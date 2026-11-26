using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The game's save store (Module 31): flush on save, unreadable text, Clear Saved Data.</summary>
    public sealed class TextSaveStoreTests
    {
        private const string Key = "Test.MetaState";
        private const string BackupKey = "Test.MetaState.Backup";
        private const string SettingsKey = "Test.Settings";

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

        private TextSaveStore Store() =>
            new TextSaveStore(storage, Key, BackupKey, MetaConfig.Default, LevelTierTable.Default, clock, warnings.Add);

        private MetaSession Session() =>
            new MetaSession(clock, Store(), MetaConfig.Default, UnlockSchedule.Default, LevelTierTable.Default, EventCatalog.None);

        [Test]
        public void TryLoad_NothingSaved_False()
        {
            Assert.IsFalse(Store().TryLoad(out var state));
            Assert.IsNull(state);
            CollectionAssert.IsEmpty(warnings);
        }

        [Test]
        public void Save_WritesAndFlushes()
        {
            Session();

            Assert.IsTrue(storage.HasKey(Key));
            Assert.AreEqual(1, storage.FlushCount);
        }

        [Test]
        public void SaveThenLoad_NextSessionKeepsProgressCoinsAndHearts()
        {
            var first = Session();
            first.TryStartLevel(1);
            first.RecordWin(1, 300, false);
            first.TryStartLevel(2);
            first.RecordLoss(2);

            var second = Session();

            Assert.AreEqual(2, second.CurrentLevel);
            Assert.AreEqual(540, second.State.Wallet.Coins);
            Assert.AreEqual(4, second.HeartCount);
            CollectionAssert.IsEmpty(warnings);
        }

        [Test]
        public void TryLoad_UnreadableText_FreshStateBackupAndOneWarning()
        {
            storage.SetString(Key, "{ this is not json");

            var session = Session();

            Assert.AreEqual(500, session.State.Wallet.Coins, "a fresh state");
            Assert.AreEqual("{ this is not json", storage.GetString(BackupKey), "the bad text is kept");
            Assert.AreEqual(1, warnings.Count, "logged once");
            Assert.IsTrue(storage.HasKey(Key), "the fresh state is saved over it");
            Assert.IsTrue(Store().TryLoad(out _), "and reads back");
        }

        [Test]
        public void TryLoad_NewerFormat_TreatedAsUnreadable()
        {
            storage.SetString(Key, "{\"formatVersion\":99,\"coins\":5}");

            Assert.IsFalse(Store().TryLoad(out var state));

            Assert.IsNull(state);
            Assert.AreEqual(1, warnings.Count);
            Assert.IsFalse(storage.HasKey(Key));
            Assert.IsTrue(storage.HasKey(BackupKey));
        }

        [Test]
        public void TryLoad_InvalidValues_NeverThrows()
        {
            storage.SetString(Key, "{\"progression\":{\"highestCompleted\":-3}}");

            Assert.DoesNotThrow(() => Store().TryLoad(out _));
            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void Delete_ClearSavedData_RemovesStateAndBackupKeepsSettings()
        {
            storage.SetString(Key, "{ bad");
            Session();
            storage.SetString(SettingsKey, "{\"isMuted\":true}");

            Store().Delete();

            Assert.IsFalse(storage.HasKey(Key));
            Assert.IsFalse(storage.HasKey(BackupKey));
            Assert.IsTrue(storage.HasKey(SettingsKey), "D65: settings are a separate record");
            Assert.AreEqual(500, Session().State.Wallet.Coins, "the next session is a new player");
        }

        [Test]
        public void Constructor_SameKeyForBackup_Throws()
        {
            Assert.Throws<System.ArgumentException>(() =>
                new TextSaveStore(storage, Key, Key, MetaConfig.Default, LevelTierTable.Default, clock, warnings.Add));
        }
    }
}
