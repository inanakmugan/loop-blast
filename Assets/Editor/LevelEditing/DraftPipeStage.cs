namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// One stage of a Pipe's colour chain in a <see cref="LevelDraft"/> (D47).
    /// Immutable and unchecked like <see cref="DraftTubeMember"/>; the validator
    /// reports a capacity below 1 or a Color outside the palette.
    /// </summary>
    public sealed class DraftPipeStage
    {
        /// <summary>Palette index of the stage's Color.</summary>
        public int ColorIndex { get; }

        /// <summary>Refills the stage gives.</summary>
        public int Capacity { get; }

        /// <summary>Creates a stage.</summary>
        public DraftPipeStage(int colorIndex, int capacity)
        {
            ColorIndex = colorIndex;
            Capacity = capacity;
        }

        /// <summary>A copy with another Color.</summary>
        public DraftPipeStage WithColor(int colorIndex) => new DraftPipeStage(colorIndex, Capacity);

        /// <summary>A copy with another capacity.</summary>
        public DraftPipeStage WithCapacity(int capacity) => new DraftPipeStage(ColorIndex, capacity);

        /// <summary>True when every field is equal.</summary>
        public bool ContentEquals(DraftPipeStage other) => other != null && ColorIndex == other.ColorIndex && Capacity == other.Capacity;
    }
}
