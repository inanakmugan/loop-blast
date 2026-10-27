using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// One Board Element of a <see cref="LevelDraft"/>: a rectangle with a type,
    /// a palette index, a hit count and, for a Door, its housing end. Immutable
    /// and unchecked, like <see cref="DraftShooter"/>; <see cref="ElementTools"/>
    /// keeps it on the board and clear of other elements, and the validator
    /// reports the rest.
    /// </summary>
    public sealed class DraftElement
    {
        /// <summary>The <see cref="ColorIndex"/> of an element type without a Color (a Key).</summary>
        public const int NoColor = -1;

        /// <summary>What kind of element this is.</summary>
        public ElementType Type { get; }

        /// <summary>Palette index of the element's Color; <see cref="NoColor"/> for a Key.</summary>
        public int ColorIndex { get; }

        /// <summary>True when the type has a Color and a hit count to edit (not a Key).</summary>
        public bool HasColor => ElementRules.HasColorAndHitCount(Type);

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

        /// <summary>
        /// For a Door, true when the housing is at the left or top end (D37);
        /// kept by every copy, so moves and pastes keep the housing end.
        /// </summary>
        public bool HousingAtStart { get; }

        /// <summary>Creates an element.</summary>
        public DraftElement(ElementType type, int colorIndex, int x, int y, int width, int height, int hitCount, bool housingAtStart = false)
        {
            Type = type;
            ColorIndex = colorIndex;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            HitCount = hitCount;
            HousingAtStart = housingAtStart;
        }

        /// <summary>A 1x1 Key at (x, y): no Color, hit count 0 (D35).</summary>
        public static DraftElement Key(int x, int y) => new DraftElement(ElementType.Key, NoColor, x, y, 1, 1, 0);

        /// <summary>A copy with another Color.</summary>
        public DraftElement WithColor(int colorIndex) => new DraftElement(Type, colorIndex, X, Y, Width, Height, HitCount, HousingAtStart);

        /// <summary>A copy with another hit count.</summary>
        public DraftElement WithHitCount(int hitCount) => new DraftElement(Type, ColorIndex, X, Y, Width, Height, hitCount, HousingAtStart);

        /// <summary>A copy whose top-left corner is (x, y), same size.</summary>
        public DraftElement WithPosition(int x, int y) => new DraftElement(Type, ColorIndex, x, y, Width, Height, HitCount, HousingAtStart);

        /// <summary>A copy with the housing at the other end.</summary>
        public DraftElement WithHousingFlipped() => new DraftElement(Type, ColorIndex, X, Y, Width, Height, HitCount, !HousingAtStart);

        /// <summary>True when (x, y) lies inside the rectangle.</summary>
        public bool Contains(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;

        /// <summary>True when every field is equal.</summary>
        public bool ContentEquals(DraftElement other) =>
            other != null && Type == other.Type && ColorIndex == other.ColorIndex && X == other.X && Y == other.Y &&
            Width == other.Width && Height == other.Height && HitCount == other.HitCount && HousingAtStart == other.HousingAtStart;
    }
}
