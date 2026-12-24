using System;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 53 (D88): the web save's storage over a browser of the test's own. The browser comes first, a refused write
    /// goes to the fallback, and the newest copy is the one read back, for each key on its own and in the next session.
    /// </summary>
    public sealed class LocalStorageTextStorageTests
    {
        private const string Key = "Test.Save";
        private const string OtherKey = "Test.Settings";
        private const string Old = "old text";
        private const string New = "new text";
        private const string Newest = "newest text";

        private FakeBrowser browser;
        private DictionaryTextStorage fallback;
        private List<string> warnings;
        private LocalStorageTextStorage storage;

        [SetUp]
        public void SetUp()
        {
            browser = new FakeBrowser();
            fallback = new DictionaryTextStorage();
            warnings = new List<string>();
            storage = NewSession();
        }

        private LocalStorageTextStorage NewSession() => new LocalStorageTextStorage(browser, fallback, warnings.Add);

        // What a storage says about a key, null for absent; HasKey and GetString must agree.
        private static string Read(ITextStorage from, string key)
        {
            if (from.HasKey(key))
            {
                return from.GetString(key);
            }

            Assert.AreEqual(string.Empty, from.GetString(key), "an absent key reads as empty text");
            return null;
        }

        [Test]
        public void SetString_Accepted_ReadFromTheBrowserFallbackUntouched()
        {
            storage.SetString(Key, New);

            Assert.AreEqual(New, Read(storage, Key));
            Assert.AreEqual(New, browser.Values[Key]);
            CollectionAssert.IsEmpty(fallback.Keys);
            CollectionAssert.IsEmpty(warnings);
        }

        [Test]
        public void HasKeyAndGetString_NothingAnywhere_FalseAndEmpty()
        {
            Assert.IsFalse(storage.HasKey(Key));
            Assert.AreEqual(string.Empty, storage.GetString(Key));
            CollectionAssert.IsEmpty(warnings, "an absent key is no refusal");
        }

        [Test]
        public void GetString_OnlyTheFallbackHasIt_ReadsTheFallback()
        {
            fallback.SetString(Key, Old);

            Assert.AreEqual(Old, Read(storage, Key));
        }

        [Test]
        public void GetString_ReadThrows_ReadsTheFallback()
        {
            browser.Values[Key] = New;
            browser.Reads = Answer.Throw;
            fallback.SetString(Key, Old);

            Assert.AreEqual(Old, Read(storage, Key));
            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void SetString_Refused_GoesToTheFallbackAndRemovesTheOlderCopy()
        {
            storage.SetString(Key, Old);
            browser.Writes = Answer.Refuse;

            storage.SetString(Key, New);

            Assert.AreEqual(New, Read(storage, Key));
            Assert.AreEqual(New, Read(NewSession(), Key));
            Assert.IsFalse(browser.Values.ContainsKey(Key));
            CollectionAssert.AreEquivalent(new[] { Key }, fallback.Keys, "no marker is needed");
        }

        [Test]
        public void SetString_WriteThrows_CountsAsRefused()
        {
            storage.SetString(Key, Old);
            browser.Writes = Answer.Throw;

            storage.SetString(Key, New);

            Assert.AreEqual(New, Read(storage, Key));
            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void SetString_RefusedAndRemovalRefused_NewerCopyReadInANewSession()
        {
            AssertNewerCopyWinsWhenRemoval(Answer.Refuse);
        }

        [Test]
        public void SetString_RefusedAndRemovalThrows_NewerCopyReadInANewSession()
        {
            AssertNewerCopyWinsWhenRemoval(Answer.Throw);
        }

        private void AssertNewerCopyWinsWhenRemoval(Answer removals)
        {
            storage.SetString(Key, Old);
            browser.Writes = Answer.Refuse;
            browser.Removals = removals;

            storage.SetString(Key, New);

            Assert.AreEqual(Old, browser.Values[Key], "the older copy is still there");
            Assert.AreEqual(New, Read(storage, Key));
            Assert.AreEqual(New, Read(NewSession(), Key), "the marker outlives the session");
        }

        [Test]
        public void SetString_AcceptedAfterRefused_ClearsMarkerAndFallbackCopy()
        {
            storage.SetString(Key, Old);
            browser.Writes = Answer.Refuse;
            browser.Removals = Answer.Refuse;
            storage.SetString(Key, New);
            browser.Writes = Answer.Accept;

            storage.SetString(Key, Newest);

            CollectionAssert.IsEmpty(fallback.Keys);
            Assert.AreEqual(Newest, Read(storage, Key));
            Assert.AreEqual(Newest, Read(NewSession(), Key));
        }

        [Test]
        public void SetString_TwoKeysOneRefused_EachReadsItsOwnNewestCopy()
        {
            storage.SetString(Key, Old);
            storage.SetString(OtherKey, Old);
            browser.Removals = Answer.Refuse;
            browser.RefusedKey = Key;

            storage.SetString(Key, New);
            storage.SetString(OtherKey, Newest);

            var next = NewSession();
            Assert.AreEqual(New, Read(next, Key), "the refused key reads the fallback");
            Assert.AreEqual(Newest, Read(next, OtherKey), "the accepted key reads the browser");
            Assert.AreEqual(Newest, browser.Values[OtherKey]);
        }

        [Test]
        public void DeleteKey_RemovesFromBothPlaces()
        {
            browser.Values[Key] = New;
            fallback.SetString(Key, Old);

            storage.DeleteKey(Key);

            Assert.IsNull(Read(storage, Key));
            CollectionAssert.IsEmpty(browser.Values);
            CollectionAssert.IsEmpty(fallback.Keys);
        }

        [Test]
        public void DeleteKey_RemovalRefused_ReadsAbsentAlsoInANewSession()
        {
            storage.SetString(Key, New);
            browser.Removals = Answer.Refuse;

            storage.DeleteKey(Key);

            Assert.AreEqual(New, browser.Values[Key], "the browser still holds it");
            Assert.IsNull(Read(storage, Key));
            Assert.IsNull(Read(NewSession(), Key));
        }

        [Test]
        public void DeleteKey_RemovalThrows_ReadsAbsent()
        {
            storage.SetString(Key, New);
            browser.Removals = Answer.Throw;

            storage.DeleteKey(Key);

            Assert.IsNull(Read(storage, Key));
        }

        [Test]
        public void SetString_AfterARefusedDelete_ReadsTheNewValue()
        {
            storage.SetString(Key, Old);
            browser.Removals = Answer.Refuse;
            storage.DeleteKey(Key);

            storage.SetString(Key, New);

            Assert.AreEqual(New, Read(storage, Key));
            Assert.AreEqual(New, Read(NewSession(), Key));
        }

        [Test]
        public void Flush_NothingWrittenToTheFallback_NotPassedOn()
        {
            storage.SetString(Key, New);
            storage.Flush();
            storage.DeleteKey(Key);
            storage.Flush();

            Assert.AreEqual(0, fallback.FlushCount);
        }

        [Test]
        public void Flush_AfterARefusedWrite_PassedOnOnce()
        {
            browser.Writes = Answer.Refuse;
            storage.SetString(Key, New);

            storage.Flush();
            storage.Flush();

            Assert.AreEqual(1, fallback.FlushCount);
        }

        [Test]
        public void Refused_Twice_WarnsOnce()
        {
            browser.Writes = Answer.Refuse;
            browser.Removals = Answer.Refuse;

            storage.SetString(Key, Old);
            storage.SetString(OtherKey, New);
            storage.DeleteKey(Key);

            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void BrowserBlockedEntirely_EveryCallWorksOnTheFallback()
        {
            browser.Reads = Answer.Refuse;
            browser.Writes = Answer.Refuse;
            browser.Removals = Answer.Refuse;

            storage.SetString(Key, Old);
            storage.SetString(Key, New);
            storage.SetString(OtherKey, New);
            storage.DeleteKey(OtherKey);

            Assert.AreEqual(New, Read(storage, Key));
            Assert.AreEqual(New, Read(NewSession(), Key));
            Assert.IsNull(Read(storage, OtherKey));
        }

        [Test]
        public void TextSaveStore_UnreadableSave_BackedUpThroughTheNewStorage()
        {
            const string unreadable = "{ this is not json";
            const string backupKey = Key + ".Backup";
            browser.Values[Key] = unreadable;
            var store = new TextSaveStore(storage, Key, backupKey, MetaConfig.Default, LevelTierTable.Default, new FakeClock(MetaTime.Start),
                warnings.Add);

            Assert.IsFalse(store.TryLoad(out _));

            Assert.AreEqual(unreadable, browser.Values[backupKey]);
            Assert.IsFalse(browser.Values.ContainsKey(Key));
            Assert.AreEqual(1, warnings.Count, "the store's own warning");
        }

        private enum Answer
        {
            Accept,
            Refuse,
            Throw
        }

        /// <summary>A browser storage that refuses, or throws, on request.</summary>
        private sealed class FakeBrowser : IBrowserStorage
        {
            public Dictionary<string, string> Values { get; } = new Dictionary<string, string>();

            public Answer Reads { get; set; }

            public Answer Writes { get; set; }

            public Answer Removals { get; set; }

            /// <summary>The one key whose writes are refused, whatever <see cref="Writes"/> says.</summary>
            public string RefusedKey { get; set; }

            public bool TryRead(string key, out string value)
            {
                value = null;
                return IsAccepted(Reads) && Values.TryGetValue(key, out value);
            }

            public bool TryWrite(string key, string value)
            {
                if (!IsAccepted(Writes) || key == RefusedKey)
                {
                    return false;
                }

                Values[key] = value;
                return true;
            }

            public bool TryRemove(string key)
            {
                if (!IsAccepted(Removals))
                {
                    return false;
                }

                Values.Remove(key);
                return true;
            }

            private static bool IsAccepted(Answer answer) =>
                answer == Answer.Throw ? throw new InvalidOperationException("The test's browser throws.") : answer == Answer.Accept;
        }
    }
}
