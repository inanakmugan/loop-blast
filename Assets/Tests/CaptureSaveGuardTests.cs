using System;
using System.Collections.Generic;
using System.IO;
using LoopBlast.EditorTools.Capture;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 41 review tooling: the save guard of Capture All Dialogs on a dictionary storage and a temporary backup
    /// file; the owner's PlayerPrefs are never touched.
    /// </summary>
    public sealed class CaptureSaveGuardTests
    {
        private static readonly string[] Keys = { "Save.Meta", "Save.Backup", "Save.Settings" };

        private string temp;
        private string backup;
        private MemoryStorage storage;

        [SetUp]
        public void SetUp()
        {
            temp = Path.Combine(Path.GetTempPath(), "LoopBlastCaptureSaveGuardTests", Guid.NewGuid().ToString("N"));
            backup = Path.Combine(temp, "Library", "backup.txt");
            storage = new MemoryStorage();
            storage.SetString("Save.Meta", "{\"coins\":1234}\n\tline two é");
            storage.SetString("Save.Settings", string.Empty);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(temp))
            {
                Directory.Delete(temp, true);
            }
        }

        [Test]
        public void BackUpClearRestore_EveryKeyBackExactly()
        {
            Assert.IsTrue(CaptureSaveGuard.TryBackUp(storage, Keys, backup, out var error), error);
            Assert.IsTrue(CaptureSaveGuard.TryClear(storage, Keys, out error), error);
            Assert.IsFalse(storage.HasKey("Save.Meta"));

            // The run writes its own save, including a key that was absent before.
            storage.SetString("Save.Meta", "run");
            storage.SetString("Save.Backup", "run");

            Assert.IsTrue(CaptureSaveGuard.TryRestore(storage, backup, out error), error);

            Assert.AreEqual("{\"coins\":1234}\n\tline two é", storage.GetString("Save.Meta"));
            Assert.IsTrue(storage.HasKey("Save.Settings"), "an empty value is still a value");
            Assert.AreEqual(string.Empty, storage.GetString("Save.Settings"));
            Assert.IsFalse(storage.HasKey("Save.Backup"), "absent before, absent again");
            Assert.IsFalse(File.Exists(backup), "the backup goes once restored");
        }

        [Test]
        public void TryBackUp_ChangesNothingInTheStorage()
        {
            Assert.IsTrue(CaptureSaveGuard.TryBackUp(storage, Keys, backup, out var error), error);

            Assert.AreEqual(2, storage.Count);
            Assert.AreEqual(0, storage.Flushes);
        }

        [Test]
        public void TryBackUp_BackupWaiting_RefusedAndKept()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            File.WriteAllText(backup, "earlier");

            Assert.IsFalse(CaptureSaveGuard.TryBackUp(storage, Keys, backup, out var error));

            Assert.IsNotEmpty(error);
            Assert.AreEqual("earlier", File.ReadAllText(backup));
        }

        [Test]
        public void TryBackUp_CannotWrite_False()
        {
            // A folder where the file should go: the write fails, so nothing may be cleared.
            Directory.CreateDirectory(backup);

            Assert.IsFalse(CaptureSaveGuard.TryBackUp(storage, Keys, backup, out var error));

            Assert.IsNotEmpty(error);
            Assert.IsTrue(storage.HasKey("Save.Meta"));
        }

        [Test]
        public void TryRestore_UnreadableBackup_KeptAndStorageUnchanged()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            File.WriteAllText(backup, "not a backup");

            Assert.IsFalse(CaptureSaveGuard.TryRestore(storage, backup, out var error));

            Assert.IsNotEmpty(error);
            Assert.IsTrue(File.Exists(backup));
            Assert.AreEqual(2, storage.Count);
        }

        [Test]
        public void TryRestore_NoBackup_False()
        {
            Assert.IsFalse(CaptureSaveGuard.TryRestore(storage, backup, out _));
        }

        [Test]
        public void SerializeParse_RoundTrip()
        {
            var text = CaptureSaveGuard.Serialize(storage, Keys);

            Assert.IsTrue(CaptureSaveGuard.TryParse(text, out var entries, out var error), error);

            Assert.AreEqual(3, entries.Count);
            Assert.AreEqual("Save.Meta", entries[0].Key);
            Assert.IsTrue(entries[0].IsPresent);
            Assert.AreEqual(storage.GetString("Save.Meta"), entries[0].Value);
            Assert.IsFalse(entries[1].IsPresent);
        }

        private sealed class MemoryStorage : ITextStorage
        {
            private readonly Dictionary<string, string> values = new Dictionary<string, string>();

            public int Count => values.Count;

            public int Flushes { get; private set; }

            public bool HasKey(string key) => values.ContainsKey(key);

            public string GetString(string key) => values.TryGetValue(key, out var value) ? value : string.Empty;

            public void SetString(string key, string value) => values[key] = value ?? string.Empty;

            public void DeleteKey(string key) => values.Remove(key);

            public void Flush() => Flushes++;
        }
    }
}
