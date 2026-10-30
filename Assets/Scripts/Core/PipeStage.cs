using System;

namespace LoopBlast.Core
{
    /// <summary>
    /// One stage of a Pixel Pipe's colour chain (D47): while it is the Pipe's
    /// current stage, destroyed Cubes of <see cref="Color"/> are refilled from
    /// it, <see cref="Capacity"/> times. Its capacity is Hit Demand of its own
    /// Color. Unchecked: a capacity below 1 or a Color outside the palette is
    /// the validator's PipeStageInvalid.
    /// </summary>
    public readonly struct PipeStage : IEquatable<PipeStage>
    {
        /// <summary>The Color this stage refills.</summary>
        public ColorId Color { get; }

        /// <summary>Refills this stage gives before the Pipe moves on; at least 1 in a valid level.</summary>
        public int Capacity { get; }

        /// <summary>Creates a stage.</summary>
        public PipeStage(ColorId color, int capacity)
        {
            Color = color;
            Capacity = capacity;
        }

        /// <inheritdoc />
        public bool Equals(PipeStage other) => Color == other.Color && Capacity == other.Capacity;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is PipeStage other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => unchecked(Color.GetHashCode() * 397 ^ Capacity);

        /// <summary>Value equality.</summary>
        public static bool operator ==(PipeStage left, PipeStage right) => left.Equals(right);

        /// <summary>Value inequality.</summary>
        public static bool operator !=(PipeStage left, PipeStage right) => !left.Equals(right);

        /// <inheritdoc />
        public override string ToString() => $"{Color} x{Capacity}";
    }
}
