using System.Collections.Generic;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The settings record (Module 31, D65): its own key, defaults, never throws.</summary>
    public sealed class SettingsStoreTests
    {
        private const string Key = "Test.Settings";

        [Test]
        public void Load_NothingSaved_Defaults()
        {
            var store = new SettingsStore(new DictionaryTextStorage(), Key, _ => Assert.Fail("no warning expected"));

            Assert.IsFalse(store.Load().IsMuted);
        }

        [Test]
        public void SaveThenLoad_MuteKeptAndFlushed()
        {
            var storage = new DictionaryTextStorage();
            var store = new SettingsStore(storage, Key, _ => { });

            store.Save(GameSettings.Defaults().WithMuted(true));

            Assert.IsTrue(new SettingsStore(storage, Key, _ => { }).Load().IsMuted);
            Assert.AreEqual(1, storage.FlushCount);
        }

        [Test]
        public void Load_Unreadable_DefaultsAndOneWarning()
        {
            var storage = new DictionaryTextStorage();
            storage.SetString(Key, "garbage");
            var warnings = new List<string>();

            var settings = new SettingsStore(storage, Key, warnings.Add).Load();

            Assert.IsFalse(settings.IsMuted);
            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void Load_MissingKeys_Defaults()
        {
            var storage = new DictionaryTextStorage();
            storage.SetString(Key, "{}");

            Assert.IsFalse(new SettingsStore(storage, Key, _ => { }).Load().IsMuted);
        }
    }
}
