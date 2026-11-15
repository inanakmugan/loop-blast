using System;
using System.Collections.Generic;
using System.IO;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>What the window must ask before saving.</summary>
    public enum SaveCheck
    {
        /// <summary>Save without asking.</summary>
        Proceed,

        /// <summary>The draft's id names another existing level; ask before overwriting it.</summary>
        ConfirmOverwrite
    }

    /// <summary>
    /// One editing session of the Level Editor window: the draft and its history,
    /// the file it came from, what was last loaded or saved (for the dirty
    /// marker and the save prompts), a version that changes whenever the draft
    /// does, and the single message line. Decisions come back as values; the
    /// window turns them into dialogs, so everything here is testable.
    /// </summary>
    public sealed class EditorSession
    {
        /// <summary>Id of a draft made with New.</summary>
        public const string NewLevelId = "new_level";

        /// <summary>Board columns of a draft made with New.</summary>
        public const int NewLevelWidth = 12;

        /// <summary>Board rows of a draft made with New.</summary>
        public const int NewLevelHeight = 12;

        private readonly string folder;
        private readonly IReadOnlyList<DraftColor> starterPalette;
        private readonly DraftEditor editor;
        private LevelDraft snapshot;
        private PixelImportResult lastImport;
        private int lastImportVersion;

        /// <summary>
        /// Starts with a New draft; levels are loaded from and saved to
        /// <paramref name="folder"/>. New drafts get <paramref name="starterPalette"/>
        /// (the window passes pink and cyan from the master palette); null keeps
        /// <see cref="LevelDraft.NewEmpty"/>'s own starter colors.
        /// </summary>
        public EditorSession(string folder, IReadOnlyList<DraftColor> starterPalette = null)
        {
            this.folder = folder ?? throw new ArgumentNullException(nameof(folder));
            this.starterPalette = starterPalette;
            editor = new DraftEditor(NewEmptyDraft());
            snapshot = editor.Current;
        }

        /// <summary>The draft as it stands. Never mutate it; change it through <see cref="Apply"/>.</summary>
        public LevelDraft Current => editor.Current;

        /// <summary>Undo and redo steps of the current draft.</summary>
        public DraftHistory History => editor.History;

        /// <summary>Level file name the draft was loaded from or last saved as; null for a never-saved New draft.</summary>
        public string OpenedFrom { get; private set; }

        /// <summary>Changes every time <see cref="Current"/> is replaced (an edit, undo, redo, New or Open); never repeats.</summary>
        public int Version { get; private set; }

        /// <summary>True when the draft differs from what was last loaded or saved.</summary>
        public bool IsDirty => !Current.ContentEquals(snapshot);

        /// <summary>The message line: the last rejected edit or another notice; null when there is none.</summary>
        public string Message { get; private set; }

        /// <summary>True when <see cref="Message"/> reports a failure rather than a notice.</summary>
        public bool IsMessageError { get; private set; }

        /// <summary>The question asked before unsaved changes are lost.</summary>
        public string SavePromptText => $"Save changes to {Current.Id}?";

        /// <summary>The last picture import whose outliers Accept nearest may still fill, or null.</summary>
        public PixelImportResult PendingImport => lastImport != null && lastImportVersion == Version ? lastImport : null;

        /// <summary>True when the draft is still exactly what the last import produced and that import left outliers.</summary>
        public bool CanAcceptNearest => PendingImport != null && PendingImport.Outliers.Count > 0;

        /// <summary>
        /// Applies one undoable edit. A rejected edit sets the message line and
        /// changes nothing; a successful one clears the message line.
        /// </summary>
        public EditResult Apply(string label, Action<LevelDraft> change)
        {
            var before = editor.Current;
            var result = editor.Apply(label, change);
            if (!result.IsSuccess)
            {
                SetMessage(result.Error, true);
                return result;
            }

            ClearMessage();
            BumpIfReplaced(before);
            return result;
        }

        /// <summary>Reverts the last step; false when there is none.</summary>
        public bool Undo() => Step(editor.Undo);

        /// <summary>Reapplies the last undone step; false when there is none.</summary>
        public bool Redo() => Step(editor.Redo);

        /// <summary>Discards the draft for a blank <see cref="NewLevelId"/> board. Ask first when <see cref="IsDirty"/>.</summary>
        public void New()
        {
            Reset(NewEmptyDraft(), null);
            ClearMessage();
        }

        /// <summary>
        /// Loads level <paramref name="name"/>, discarding the draft. Ask first
        /// when <see cref="IsDirty"/>. On failure the draft is kept and the
        /// message line says why.
        /// </summary>
        public bool Open(string name)
        {
            var load = LevelFiles.Load(folder, name);
            if (!load.Succeeded)
            {
                SetMessage(load.Error, true);
                return false;
            }

            Reset(load.Draft, name);
            ClearMessage();
            return true;
        }

        /// <summary>
        /// Opens <paramref name="draft"/> as a new, never-saved draft (Image to
        /// Level's Open as Draft, Module 34): no file is read or written, the
        /// history starts empty and the draft counts as unsaved until the owner
        /// saves it with the usual commands. Ask first when <see cref="IsDirty"/>.
        /// </summary>
        public void OpenUnsaved(LevelDraft draft)
        {
            Reset(draft ?? throw new ArgumentNullException(nameof(draft)), null);
            snapshot = NewEmptyDraft();
            ClearMessage();
        }

        /// <summary>
        /// Puts back a session kept across a domain reload: the draft, what was
        /// last loaded or saved (so <see cref="IsDirty"/> is as before) and the
        /// file it came from. The undo history is not kept and starts empty.
        /// </summary>
        public void Restore(LevelDraft current, LevelDraft savedSnapshot, string openedFrom)
        {
            if (savedSnapshot == null)
            {
                throw new ArgumentNullException(nameof(savedSnapshot));
            }

            Reset(current ?? throw new ArgumentNullException(nameof(current)), openedFrom);
            snapshot = savedSnapshot;
            ClearMessage();
        }

        /// <summary>The draft and saved snapshot as a <see cref="RecoveredSession"/>, for writing before a domain reload.</summary>
        public RecoveredSession ToRecovered(int selectedColor) => new RecoveredSession(Current, snapshot, OpenedFrom, selectedColor);

        /// <summary>
        /// Whether saving needs a confirmation: the draft's id differs from the
        /// file it was opened from (or it was never saved) and a level file with
        /// that id already exists.
        /// </summary>
        public SaveCheck CheckSave()
        {
            var id = Current.Id;
            if (string.IsNullOrEmpty(id) || id == OpenedFrom)
            {
                return SaveCheck.Proceed;
            }

            return File.Exists(LevelCatalog.PathOf(folder, id)) ? SaveCheck.ConfirmOverwrite : SaveCheck.Proceed;
        }

        /// <summary>
        /// Writes the draft as &lt;id&gt;.json. A draft with a new id becomes a new
        /// file; the file it was opened from is never deleted. On success the
        /// draft is clean and the message line notes the path and any validator
        /// errors (which warn but do not block); on failure the message line
        /// lists what blocked the save.
        /// </summary>
        public SaveResult Save()
        {
            var result = LevelFiles.Save(folder, Current);
            if (!result.Succeeded)
            {
                SetMessage("Not saved: " + string.Join(" ", result.Problems), true);
                return result;
            }

            snapshot = Current;
            OpenedFrom = Current.Id;
            if (result.ValidationErrors.Count > 0)
            {
                SetMessage($"Saved {result.Path} with {result.ValidationErrors.Count} validator error(s); see the live panel.", true);
            }
            else
            {
                SetMessage($"Saved {result.Path}.", false);
            }

            return result;
        }

        /// <summary>Remembers <paramref name="import"/> for Accept nearest; call right after applying its board.</summary>
        public void RememberImport(PixelImportResult import)
        {
            lastImport = import ?? throw new ArgumentNullException(nameof(import));
            lastImportVersion = Version;
        }

        /// <summary>Shows <paramref name="message"/> in the message line until the next successful edit.</summary>
        public void SetMessage(string message, bool isError)
        {
            Message = message;
            IsMessageError = isError;
        }

        /// <summary>Empties the message line.</summary>
        public void ClearMessage() => SetMessage(null, false);

        private bool Step(Func<bool> step)
        {
            var before = editor.Current;
            if (!step())
            {
                return false;
            }

            ClearMessage();
            BumpIfReplaced(before);
            return true;
        }

        private void Reset(LevelDraft draft, string openedFrom)
        {
            editor.Reset(draft);
            snapshot = draft;
            OpenedFrom = openedFrom;
            lastImport = null;
            Version++;
        }

        private void BumpIfReplaced(LevelDraft before)
        {
            if (!ReferenceEquals(before, editor.Current))
            {
                Version++;
            }
        }

        // NewEmpty's own entries are first renamed out of the starter's way, the starter colors appended, then the
        // (unused) defaults removed, all through PaletteTools so the usual name, symbol and hex checks apply.
        private LevelDraft NewEmptyDraft()
        {
            var draft = LevelDraft.NewEmpty(NewLevelId, NewLevelWidth, NewLevelHeight);
            if (starterPalette == null || starterPalette.Count == 0)
            {
                return draft;
            }

            var defaults = draft.Palette.Count;
            for (var i = 0; i < defaults; i++)
            {
                var taken = new List<DraftColor>(draft.Palette);
                taken.AddRange(starterPalette);
                PaletteTools.Rename(draft, i, PaletteSuggestions.NextName(taken));
                PaletteTools.SetSymbol(draft, i, PaletteSuggestions.NextSymbol(taken));
            }

            foreach (var color in starterPalette)
            {
                PaletteTools.Add(draft, color.Name, color.Symbol, color.Hex);
            }

            for (var i = defaults - 1; i >= 0; i--)
            {
                PaletteTools.Remove(draft, i);
            }

            return draft;
        }
    }
}
