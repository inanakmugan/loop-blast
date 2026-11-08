using System;
using System.IO;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>How reading the recovery file went.</summary>
    public enum RecoveryOutcome
    {
        /// <summary>No file: start as usual (reopen the last level).</summary>
        None,

        /// <summary>The file held a session to restore.</summary>
        Restored,

        /// <summary>The file could not be read or parsed: warn once and start as usual.</summary>
        Unreadable
    }

    /// <summary>The editor session kept across a domain reload.</summary>
    public sealed class RecoveredSession
    {
        /// <summary>The draft as it was.</summary>
        public LevelDraft Current { get; }

        /// <summary>What was last loaded or saved, so the dirty state comes back exactly.</summary>
        public LevelDraft Snapshot { get; }

        /// <summary>Level file the draft came from, or null for a never-saved draft.</summary>
        public string OpenedFrom { get; }

        /// <summary>Selected palette index in the window.</summary>
        public int SelectedColor { get; }

        /// <summary>Bundles the parts.</summary>
        public RecoveredSession(LevelDraft current, LevelDraft snapshot, string openedFrom, int selectedColor)
        {
            Current = current ?? throw new ArgumentNullException(nameof(current));
            Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            OpenedFrom = openedFrom;
            SelectedColor = selectedColor;
        }
    }

    /// <summary>
    /// Keeps the Level Editor's draft across a domain reload (a recompile or
    /// entering Play mode) in <see cref="DefaultPath"/>, under Library so it is
    /// never committed. Written before the reload, read and deleted when the
    /// window comes back. Reading never throws: a broken file is reported as
    /// <see cref="RecoveryOutcome.Unreadable"/> with a message.
    /// </summary>
    public static class DraftRecovery
    {
        /// <summary>Project-relative path of the recovery file.</summary>
        public const string DefaultPath = "Library/LoopBlast/LevelEditorDraft.json";

        /// <summary>Writes <paramref name="session"/> to <paramref name="path"/>, creating the folder.</summary>
        public static void Write(string path, RecoveredSession session)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            var dto = new RecoveryDto
            {
                current = DraftSnapshot.ToDto(session.Current),
                snapshot = DraftSnapshot.ToDto(session.Snapshot),
                hasOpenedFrom = session.OpenedFrom != null,
                openedFrom = session.OpenedFrom ?? string.Empty,
                selectedColor = session.SelectedColor
            };

            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllText(path, JsonUtility.ToJson(dto));
        }

        /// <summary>
        /// Reads the file at <paramref name="path"/>: <see cref="RecoveryOutcome.None"/>
        /// when there is none, <see cref="RecoveryOutcome.Restored"/> with the
        /// session, or <see cref="RecoveryOutcome.Unreadable"/> with a warning.
        /// </summary>
        public static RecoveryOutcome Read(string path, out RecoveredSession session, out string warning)
        {
            session = null;
            warning = null;
            if (!File.Exists(path))
            {
                return RecoveryOutcome.None;
            }

            try
            {
                var dto = JsonUtility.FromJson<RecoveryDto>(File.ReadAllText(path));
                if (dto == null)
                {
                    throw new FormatException("the file is empty.");
                }

                session = new RecoveredSession(
                    DraftSnapshot.FromDto(dto.current),
                    DraftSnapshot.FromDto(dto.snapshot),
                    dto.hasOpenedFrom ? dto.openedFrom : null,
                    dto.selectedColor);
                return RecoveryOutcome.Restored;
            }
            catch (Exception exception)
            {
                // L6 (Module 30): whatever rebuilding the draft throws, the window must finish OnEnable; the bad
                // file goes, so the next reload does not hit it again.
                session = null;
                var deleted = TryDelete(path) ? "deleted it" : "could not delete it";
                warning = $"Level Editor: could not restore the draft from '{path}' ({exception.GetType().Name}: {exception.Message}); " +
                          $"{deleted} and reopened the last level instead.";
                return RecoveryOutcome.Unreadable;
            }
        }

        // Deletes the file without throwing; false when it could not be removed.
        private static bool TryDelete(string path)
        {
            try
            {
                Delete(path);
                return !File.Exists(path);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// How the window starts: after a domain reload the file at
        /// <paramref name="path"/> holds the session, which is restored into
        /// <paramref name="session"/> (selected color in <paramref name="selectedColor"/>);
        /// on a fresh open there is no file and <paramref name="session"/> keeps its
        /// New draft. An unreadable file also leaves the New draft and sets
        /// <paramref name="warning"/>. The file is deleted either way, so it is used once.
        /// </summary>
        public static RecoveryOutcome Start(EditorSession session, string path, out int selectedColor, out string warning)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            selectedColor = 0;
            var outcome = Read(path, out var recovered, out warning);
            if (outcome == RecoveryOutcome.Restored)
            {
                session.Restore(recovered.Current, recovered.Snapshot, recovered.OpenedFrom);
                selectedColor = recovered.SelectedColor;
            }

            Delete(path);
            return outcome;
        }

        /// <summary>Deletes the file at <paramref name="path"/> if it exists; never throws for a missing file.</summary>
        public static void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        // JsonUtility needs public fields; the names are the JSON keys. Explicit initialisers keep CS0649 quiet:
        // the class is private, so only JsonUtility writes these fields when reading.
        [Serializable]
        private sealed class RecoveryDto
        {
            public DraftDto current = null;
            public DraftDto snapshot = null;
            public bool hasOpenedFrom = false;
            public string openedFrom = null;
            public int selectedColor = 0;
        }
    }
}
