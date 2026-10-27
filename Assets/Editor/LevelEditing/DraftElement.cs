using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// One Board Element of a <see cref="LevelDraft"/>: a rectangle with a type,
    /// a palette index and a hit count. Immutable and unchecked, like
    /// <see cref="DraftShooter"/>; <see cref="ElementTools"/> keeps it on the board
    /// and clear of other elements, and the validator reports the rest.
    /// </summary>
    public sealed class DraftElement
    {
        /// <summary>What kind of element this is.</summary>
        public ElementType Type { get; }

        /// <summary>Palette index of the element's Color.</summary>
        public int ColorIndex { get; }

        /// <summary>Left column.</summary>
        public int X { get; }

        /// <summary>Top row.</summary>
        public int Y { get; }

        /// <summary>Columns covered.</summary>
        public int Width { get; }

        /// <summary>Rows covered.</summary>
        public int Height { get; }

        /// <summary>Hits needed before the element is gone.</summary>
        public int HitCount { get; }

        /// <summary>Creates an element.</summary>
        public DraftElement(ElementType type, int colorIndex, int x, int y, int width, int height, int hitCount)
        {
            Type = type;
            ColorIndex = colorIndex;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            HitCount = hitCount;
        }

        /// <summary>A copy with another Color.</summary>
        public DraftElement WithColor(int colorIndex) => new DraftElement(Type, colorIndex, X, Y, Width, Height, HitCount);

        /// <summary>A copy with another hit count.</summary>
        public DraftElement WithHitCount(int hitCount) => new DraftElement(Type, ColorIndex, X, Y, Width, Height, hitCount);

        /// <summary>A copy whose top-left corner is (x, y), same size.</summary>
        public DraftElement WithPosition(int x, int y) => new DraftElement(Type, ColorIndex, x, y, Width, Height, HitCount);

        /// <summary>True when (x, y) lies inside the rectangle.</summary>
        public bool Contains(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;

        /// <summary>True when every field is equal.</summary>
        public bool ContentEquals(DraftElement other) =>
            other != null && Type == other.Type && ColorIndex == other.ColorIndex && X == other.X && Y == other.Y &&
            Width == other.Width && Height == other.Height && HitCount == other.HitCount;
    }
}
