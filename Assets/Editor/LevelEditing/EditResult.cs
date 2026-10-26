namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>Outcome of <see cref="DraftEditor.Apply"/>: success, or the message of the rejected change.</summary>
    public readonly struct EditResult
    {
        /// <summary>True when the change was applied (or changed nothing).</summary>
        public bool IsSuccess { get; }

        /// <summary>Why the change was rejected; null on success.</summary>
        public string Error { get; }

        private EditResult(bool isSuccess, string error)
        {
            IsSuccess = isSuccess;
            Error = error;
        }

        /// <summary>The successful result.</summary>
        public static EditResult Success => new EditResult(true, null);

        /// <summary>A rejected change with its message.</summary>
        public static EditResult Failure(string error) => new EditResult(false, error);
    }
}
