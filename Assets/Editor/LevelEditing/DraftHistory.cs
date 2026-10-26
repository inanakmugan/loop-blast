using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Undo and redo for the level editor as whole-draft snapshots. A snapshot is
    /// a draft object nobody mutates again, so stepping back is a reference swap.
    /// This is an authoring feature; the game itself has no undo (restart only).
    /// </summary>
    public sealed class DraftHistory
    {
        /// <summary>Most undo steps kept; the oldest is dropped beyond this.</summary>
        public const int MaxEntries = 100;

        private readonly List<Entry> undo = new List<Entry>();
        private readonly List<Entry> redo = new List<Entry>();

        /// <summary>Number of steps that can be undone.</summary>
        public int UndoCount => undo.Count;

        /// <summary>Number of steps that can be redone.</summary>
        public int RedoCount => redo.Count;

        /// <summary>Label of the step <see cref="TryUndo"/> would revert, or null.</summary>
        public string UndoLabel => undo.Count > 0 ? undo[undo.Count - 1].Label : null;

        /// <summary>Label of the step <see cref="TryRedo"/> would reapply, or null.</summary>
        public string RedoLabel => redo.Count > 0 ? redo[redo.Count - 1].Label : null;

        /// <summary>
        /// Records that the step <paramref name="label"/> replaced <paramref name="before"/>.
        /// The caller must never mutate <paramref name="before"/> again. Clears redo.
        /// </summary>
        public void Record(string label, LevelDraft before)
        {
            if (before == null)
            {
                throw new ArgumentNullException(nameof(before));
            }

            undo.Add(new Entry(label, before));
            if (undo.Count > MaxEntries)
            {
                undo.RemoveAt(0);
            }

            redo.Clear();
        }

        /// <summary>Steps back from <paramref name="current"/>; false when there is nothing to undo.</summary>
        public bool TryUndo(LevelDraft current, out LevelDraft previous) => Swap(undo, redo, current, out previous);

        /// <summary>Steps forward from <paramref name="current"/>; false when there is nothing to redo.</summary>
        public bool TryRedo(LevelDraft current, out LevelDraft next) => Swap(redo, undo, current, out next);

        /// <summary>Forgets every step, for example when another level is loaded.</summary>
        public void Clear()
        {
            undo.Clear();
            redo.Clear();
        }

        private static bool Swap(List<Entry> from, List<Entry> to, LevelDraft current, out LevelDraft result)
        {
            if (current == null)
            {
                throw new ArgumentNullException(nameof(current));
            }

            if (from.Count == 0)
            {
                result = null;
                return false;
            }

            var entry = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            to.Add(new Entry(entry.Label, current));
            result = entry.Draft;
            return true;
        }

        private readonly struct Entry
        {
            public string Label { get; }

            public LevelDraft Draft { get; }

            public Entry(string label, LevelDraft draft)
            {
                Label = label;
                Draft = draft;
            }
        }
    }
}
