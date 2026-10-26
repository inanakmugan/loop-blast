using System;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// The current draft plus its history. Every edit goes through
    /// <see cref="Apply"/>, which runs the change on a clone, so a change that
    /// throws can never leave a half-applied draft or a stray history entry.
    /// </summary>
    public sealed class DraftEditor
    {
        /// <summary>The draft as it stands. Replaced, never mutated, by each step.</summary>
        public LevelDraft Current { get; private set; }

        /// <summary>Undo and redo steps.</summary>
        public DraftHistory History { get; } = new DraftHistory();

        /// <summary>Starts editing <paramref name="draft"/> with an empty history.</summary>
        public DraftEditor(LevelDraft draft)
        {
            Current = draft ?? throw new ArgumentNullException(nameof(draft));
        }

        /// <summary>
        /// Applies <paramref name="change"/> as one undoable step named
        /// <paramref name="label"/>. A change that throws ArgumentException or
        /// InvalidOperationException (the tools' rejection types) is reported as
        /// a failure; any other exception propagates. Either way the draft and
        /// history are as they were. A change that alters nothing records no step.
        /// </summary>
        public EditResult Apply(string label, Action<LevelDraft> change)
        {
            if (change == null)
            {
                throw new ArgumentNullException(nameof(change));
            }

            var next = Current.Clone();
            try
            {
                change(next);
            }
            catch (ArgumentException exception)
            {
                return EditResult.Failure(exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                return EditResult.Failure(exception.Message);
            }

            if (next.ContentEquals(Current))
            {
                return EditResult.Success;
            }

            History.Record(label, Current);
            Current = next;
            return EditResult.Success;
        }

        /// <summary>Reverts the last step; false when there is none.</summary>
        public bool Undo()
        {
            if (!History.TryUndo(Current, out var previous))
            {
                return false;
            }

            Current = previous;
            return true;
        }

        /// <summary>Reapplies the last undone step; false when there is none.</summary>
        public bool Redo()
        {
            if (!History.TryRedo(Current, out var next))
            {
                return false;
            }

            Current = next;
            return true;
        }

        /// <summary>Switches to another draft (new or loaded level) and clears the history.</summary>
        public void Reset(LevelDraft draft)
        {
            Current = draft ?? throw new ArgumentNullException(nameof(draft));
            History.Clear();
        }
    }
}
