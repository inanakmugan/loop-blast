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

        // Module 32: the volumes join the record next to isMuted.
        [Test]
        public void SaveThenLoad_VolumesAndMuteRoundTrip()
        {
            var storage = new DictionaryTextStorage();
            var store = new SettingsStore(storage, Key, _ => Assert.Fail("no warning expected"));

            store.Save(new GameSettings(true, 0.35f, 0.8f));
            var loaded = store.Load();

            Assert.IsTrue(loaded.IsMuted);
            Assert.AreEqual(0.35f, loaded.MusicVolume);
            Assert.AreEqual(0.8f, loaded.EffectsVolume);
            Assert.IsTrue(loaded.SameAs(new GameSettings(true, 0.35f, 0.8f)));
        }

        // A Module 31 record has no volume keys: full volume, no warning, mute kept.
        [Test]
        public void Load_Module31Record_VolumesDefaultSilently()
        {
            var storage = new DictionaryTextStorage();
            storage.SetString(Key, "{\"formatVersion\":1,\"isMuted\":true}");

            var loaded = new SettingsStore(storage, Key, _ => Assert.Fail("no warning expected")).Load();

            Assert.IsTrue(loaded.IsMuted);
            Assert.AreEqual(GameSettings.DefaultVolume, loaded.MusicVolume);
            Assert.AreEqual(GameSettings.DefaultVolume, loaded.EffectsVolume);
        }

        [Test]
        public void Load_OneVolumeMissing_OnlyThatOneDefaults()
        {
            var storage = new DictionaryTextStorage();
            storage.SetString(Key, "{\"formatVersion\":1,\"isMuted\":false,\"musicVolume\":0.25}");

            var loaded = new SettingsStore(storage, Key, _ => Assert.Fail("no warning expected")).Load();

            Assert.AreEqual(0.25f, loaded.MusicVolume);
            Assert.AreEqual(GameSettings.DefaultVolume, loaded.EffectsVolume);
        }

        [Test]
        public void Load_VolumeOutOfRange_DefaultWithOneWarningRestKept()
        {
            var storage = new DictionaryTextStorage();
            storage.SetString(Key, "{\"formatVersion\":1,\"isMuted\":true,\"musicVolume\":1.7,\"effectsVolume\":-0.5}");
            var warnings = new List<string>();

            var loaded = new SettingsStore(storage, Key, warnings.Add).Load();

            Assert.IsTrue(loaded.IsMuted, "the rest of the record is kept");
            Assert.AreEqual(GameSettings.DefaultVolume, loaded.MusicVolume);
            Assert.AreEqual(GameSettings.DefaultVolume, loaded.EffectsVolume);
            Assert.AreEqual(1, warnings.Count, "one warning for both");
        }

        [TestCase(-0.01f)]
        [TestCase(1.01f)]
        [TestCase(float.NaN)]
        public void Constructor_InvalidVolume_Throws(float volume)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GameSettings(false, volume, 1f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GameSettings(false, 1f, volume));
        }

        [Test]
        public void With_ChangesOneValueOnly()
        {
            var settings = new GameSettings(false, 0.5f, 0.6f);

            var muted = settings.WithMuted(true);
            var music = settings.WithMusicVolume(0.1f);
            var effects = settings.WithEffectsVolume(0.2f);

            Assert.IsTrue(muted.IsMuted);
            Assert.AreEqual(0.5f, muted.MusicVolume);
            Assert.AreEqual(0.1f, music.MusicVolume);
            Assert.AreEqual(0.6f, music.EffectsVolume);
            Assert.AreEqual(0.2f, effects.EffectsVolume);
            Assert.IsFalse(settings.SameAs(music));
        }
    }
}
