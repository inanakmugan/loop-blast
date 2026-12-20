using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LoopBlast.Serialization;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>One saved key in the capture's save backup: present with its value, or absent.</summary>
    public readonly struct SavedKey
    {
        /// <summary>A key and what it held.</summary>
        public SavedKey(string key, bool isPresent, string value)
        {
            Key = key;
            IsPresent = isPresent;
            Value = isPresent ? value ?? string.Empty : string.Empty;
        }

        /// <summary>The storage key.</summary>
        public string Key { get; }

        /// <summary>Whether the key held a value.</summary>
        public bool IsPresent { get; }

        /// <summary>The value; empty when absent.</summary>
        public string Value { get; }
    }

    /// <summary>
    /// Protects the owner's save during Capture All Dialogs (Module 41 review tooling): the save keys are written to a
    /// backup file, read back and compared before anything is cleared; restore puts every key back exactly (keys that
    /// were absent are deleted) and deletes the file only after the storage matches it. Never overwrites a backup that
    /// is still waiting. Works on any <see cref="ITextStorage"/>, so tests use a dictionary.
    /// </summary>
    public static class CaptureSaveGuard
    {
        /// <summary>The first line of a backup file.</summary>
        public const string Header = "LoopBlast capture save backup 1";

        private const char Separator = '\t';
        private const string PresentFlag = "1";
        private const string AbsentFlag = "0";

        /// <summary>The backup text of <paramref name="keys"/> as <paramref name="storage"/> holds them now.</summary>
        public static string Serialize(ITextStorage storage, IReadOnlyList<string> keys)
        {
            var text = new StringBuilder(Header).Append('\n');
            foreach (var key in keys)
            {
                if (string.IsNullOrEmpty(key) || key.IndexOf(Separator) >= 0 || key.IndexOf('\n') >= 0)
                {
                    throw new ArgumentException($"Save key '{key}' cannot be backed up.", nameof(keys));
                }

                var isPresent = storage.HasKey(key);
                text.Append(key).Append(Separator).Append(isPresent ? PresentFlag : AbsentFlag).Append(Separator);
                if (isPresent)
                {
                    text.Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(storage.GetString(key))));
                }

                text.Append('\n');
            }

            return text.ToString();
        }

        /// <summary>Reads a backup text; false with the reason when it is not one.</summary>
        public static bool TryParse(string text, out List<SavedKey> entries, out string error)
        {
            entries = new List<SavedKey>();
            var lines = (text ?? string.Empty).Split('\n');
            if (lines.Length == 0 || lines[0] != Header)
            {
                error = "The backup file does not start with its header.";
                return false;
            }

            for (var i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0)
                {
                    continue;
                }

                var parts = lines[i].Split(Separator);
                if (parts.Length != 3 || parts[0].Length == 0 || (parts[1] != PresentFlag && parts[1] != AbsentFlag))
                {
                    error = $"Line {i + 1} of the backup file is not a saved key.";
                    return false;
                }

                var isPresent = parts[1] == PresentFlag;
                string value;
                try
                {
                    value = isPresent ? Encoding.UTF8.GetString(Convert.FromBase64String(parts[2])) : string.Empty;
                }
                catch (FormatException)
                {
                    error = $"Line {i + 1} of the backup file has an unreadable value.";
                    return false;
                }

                entries.Add(new SavedKey(parts[0], isPresent, value));
            }

            error = null;
            return true;
        }

        /// <summary>
        /// Writes the backup of <paramref name="keys"/> to <paramref name="backupPath"/>, reads it back and compares it
        /// with the text and with the storage. True only when every step succeeded; the storage is never changed here.
        /// Refuses when a backup already exists at that path.
        /// </summary>
        public static bool TryBackUp(ITextStorage storage, IReadOnlyList<string> keys, string backupPath, out string error)
        {
            if (File.Exists(backupPath))
            {
                error = $"A save backup from an earlier run is still waiting at {backupPath}; it was not overwritten.";
                return false;
            }

            try
            {
                var text = Serialize(storage, keys);
                var folder = Path.GetDirectoryName(backupPath);
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                File.WriteAllText(backupPath, text, new UTF8Encoding(false));
                var readBack = File.ReadAllText(backupPath, Encoding.UTF8);
                if (!string.Equals(text, readBack, StringComparison.Ordinal))
                {
                    error = "The save backup read back differently from what was written.";
                    return false;
                }

                if (!TryParse(readBack, out var entries, out error) || !Matches(storage, entries, out error))
                {
                    return false;
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                                              || exception is ArgumentException || exception is NotSupportedException)
            {
                error = $"The save backup could not be written: {exception.Message}";
                return false;
            }

            error = null;
            return true;
        }

        /// <summary>Whether a readable backup waits at <paramref name="backupPath"/>; the capture half refuses to run without one.</summary>
        public static bool HasVerifiedBackup(string backupPath)
        {
            try
            {
                return File.Exists(backupPath) && TryParse(File.ReadAllText(backupPath, Encoding.UTF8), out _, out _);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>Deletes <paramref name="keys"/> and flushes; false when any key is still there afterwards.</summary>
        public static bool TryClear(ITextStorage storage, IReadOnlyList<string> keys, out string error)
        {
            foreach (var key in keys)
            {
                storage.DeleteKey(key);
            }

            storage.Flush();
            foreach (var key in keys)
            {
                if (storage.HasKey(key))
                {
                    error = $"Save key {key} could not be cleared.";
                    return false;
                }
            }

            error = null;
            return true;
        }

        /// <summary>
        /// Puts every key of the backup at <paramref name="backupPath"/> back into <paramref name="storage"/>, flushes,
        /// checks and then deletes the file. On any failure the file is kept and false says why.
        /// </summary>
        public static bool TryRestore(ITextStorage storage, string backupPath, out string error)
        {
            try
            {
                if (!File.Exists(backupPath))
                {
                    error = $"There is no save backup at {backupPath}.";
                    return false;
                }

                if (!TryParse(File.ReadAllText(backupPath, Encoding.UTF8), out var entries, out error))
                {
                    return false;
                }

                foreach (var entry in entries)
                {
                    if (entry.IsPresent)
                    {
                        storage.SetString(entry.Key, entry.Value);
                    }
                    else
                    {
                        storage.DeleteKey(entry.Key);
                    }
                }

                storage.Flush();
                if (!Matches(storage, entries, out error))
                {
                    return false;
                }

                File.Delete(backupPath);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                error = $"The save could not be restored: {exception.Message}";
                return false;
            }

            error = null;
            return true;
        }

        private static bool Matches(ITextStorage storage, List<SavedKey> entries, out string error)
        {
            foreach (var entry in entries)
            {
                var isPresent = storage.HasKey(entry.Key);
                if (isPresent != entry.IsPresent || (isPresent && !string.Equals(storage.GetString(entry.Key), entry.Value, StringComparison.Ordinal)))
                {
                    error = $"Save key {entry.Key} does not match its backup.";
                    return false;
                }
            }

            error = null;
            return true;
        }
    }
}
