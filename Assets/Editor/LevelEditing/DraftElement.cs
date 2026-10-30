using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// One Board Element of a <see cref="LevelDraft"/>: a rectangle with a type,
    /// a palette index, a hit count and, for a Door, its housing end; or a Snake
    /// (<see cref="Snake"/>), whose path is the source of truth and whose
    /// rectangle is the path's bounding rectangle. Immutable and unchecked, like
    /// <see cref="DraftShooter"/>; <see cref="ElementTools"/> keeps it on the
    /// board and clear of other elements, and the validator reports the rest.
    /// </summary>
    public sealed class DraftElement
    {
        /// <summary>The <see cref="ColorIndex"/> of an element type without a Color (a Key).</summary>
        public const int NoColor = -1;

        private static readonly IReadOnlyList<(int X, int Y)> NoPath = Array.AsReadOnly(Array.Empty<(int X, int Y)>());
        private static readonly IReadOnlyList<DraftPipeStage> NoStages = Array.AsReadOnly(Array.Empty<DraftPipeStage>());

        /// <summary>What kind of element this is.</summary>
        public ElementType Type { get; }

        /// <summary>Palette index of the element's Color; <see cref="NoColor"/> for a Key; a Pipe's first stage Color (D47).</summary>
        public int ColorIndex { get; }

        /// <summary>True when the type has a Color to edit (not a Key, Wall or Ice).</summary>
        public bool HasColor => ElementRules.HasColor(Type);

        /// <summary>True when the type has a hit count to edit (not a Key, Wall or Snake); Ice's is its count.</summary>
        public bool HasHitCount => ElementRules.HasStoredHitCount(Type);

        /// <summary>Left column; for a Snake, of its path's bounding rectangle.</summary>
        public int X { get; }

        /// <summary>Top row; for a Snake, of its path's bounding rectangle.</summary>
        public int Y { get; }

        /// <summary>Columns covered.</summary>
        public int Width { get; }

        /// <summary>Rows covered.</summary>
        public int Height { get; }

        /// <summary>
        /// Hits needed before the element is gone; 0 for a Snake, whose hits are
        /// its path length (D44); a Pipe's capacity over all its stages (D47).
        /// </summary>
        public int HitCount { get; }

        /// <summary>
        /// A Pipe's colour chain in order (D47), at least one stage; empty for
        /// every other type. The source of truth for a Pipe: <see cref="ColorIndex"/>
        /// and <see cref="HitCount"/> are its first stage and its total.
        /// </summary>
        public IReadOnlyList<DraftPipeStage> Stages { get; }

        /// <summary>True for a Pipe.</summary>
        public bool IsPipe => Type == ElementType.Pipe;

        /// <summary>
        /// For a Door, true when the housing is at the left or top end (D37);
        /// kept by every copy, so moves and pastes keep the housing end.
        /// </summary>
        public bool HousingAtStart { get; }

        /// <summary>A Snake's path, head first, nest last (D44); empty for every other type.</summary>
        public IReadOnlyList<(int X, int Y)> Path { get; }

        /// <summary>True for a Snake.</summary>
        public bool IsSnake => Type == ElementType.Snake;

        /// <summary>
        /// Creates a rectangle element; a Pipe gets one stage of
        /// <paramref name="colorIndex"/> and <paramref name="hitCount"/> (use
        /// <see cref="Pipe"/> for a chain). Throws for a Snake (use <see cref="Snake"/>).
        /// </summary>
        public DraftElement(ElementType type, int colorIndex, int x, int y, int width, int height, int hitCount, bool housingAtStart = false)
        {
            if (type == ElementType.Snake)
            {
                throw new ArgumentException("A Snake is made from its path with DraftElement.Snake.", nameof(type));
            }

            Type = type;
            ColorIndex = colorIndex;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            HitCount = hitCount;
            HousingAtStart = housingAtStart;
            Path = NoPath;
            Stages = type == ElementType.Pipe ? Array.AsReadOnly(new[] { new DraftPipeStage(colorIndex, hitCount) }) : NoStages;
        }

        private DraftElement(int x, int y, int width, int height, DraftPipeStage[] stages)
        {
            Type = ElementType.Pipe;
            ColorIndex = stages[0].ColorIndex;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            var total = 0;
            foreach (var stage in stages)
            {
                total += stage.Capacity;
            }

            HitCount = total;
            Path = NoPath;
            Stages = Array.AsReadOnly(stages);
        }

        private DraftElement(int colorIndex, (int X, int Y)[] path)
        {
            Type = ElementType.Snake;
            ColorIndex = colorIndex;
            var left = int.MaxValue;
            var top = int.MaxValue;
            var right = int.MinValue;
            var bottom = int.MinValue;
            foreach (var cell in path)
            {
                left = Math.Min(left, cell.X);
                top = Math.Min(top, cell.Y);
                right = Math.Max(right, cell.X);
                bottom = Math.Max(bottom, cell.Y);
            }

            X = left;
            Y = top;
            Width = right - left + 1;
            Height = bottom - top + 1;
            Path = Array.AsReadOnly(path);
            Stages = NoStages;
        }

        /// <summary>
        /// A Pipe covering (x, y, width, height) with <paramref name="stages"/> in
        /// order (D47); the list is copied and not checked. Throws for a null list,
        /// an empty one or a null stage.
        /// </summary>
        public static DraftElement Pipe(int x, int y, int width, int height, IReadOnlyList<DraftPipeStage> stages)
        {
            if (stages == null)
            {
                throw new ArgumentNullException(nameof(stages));
            }

            if (stages.Count == 0)
            {
                throw new ArgumentException("A Pipe needs at least one stage.", nameof(stages));
            }

            var copy = new DraftPipeStage[stages.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = stages[i] ?? throw new ArgumentException($"Pipe stage {i} is null.", nameof(stages));
            }

            return new DraftElement(x, y, width, height, copy);
        }

        /// <summary>A 1x1 Key at (x, y): no Color, hit count 0 (D35).</summary>
        public static DraftElement Key(int x, int y) => new DraftElement(ElementType.Key, NoColor, x, y, 1, 1, 0);

        /// <summary>
        /// A Snake along <paramref name="path"/>, head first (D44); the path is
        /// copied and not checked. Throws for a null or empty path.
        /// </summary>
        public static DraftElement Snake(int colorIndex, IReadOnlyList<(int X, int Y)> path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (path.Count == 0)
            {
                throw new ArgumentException("A Snake needs at least one Cell in its path.", nameof(path));
            }

            var copy = new (int X, int Y)[path.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = path[i];
            }

            return new DraftElement(colorIndex, copy);
        }

        /// <summary>
        /// Every Cell the element covers: a Snake's path in order, otherwise the
        /// rectangle row by row. A new list on every call.
        /// </summary>
        public IReadOnlyList<(int X, int Y)> Cells
        {
            get
            {
                if (IsSnake)
                {
                    return Path;
                }

                var cells = new List<(int X, int Y)>(Math.Max(0, Width) * Math.Max(0, Height));
                for (var y = Y; y < Y + Height; y++)
                {
                    for (var x = X; x < X + Width; x++)
                    {
                        cells.Add((x, y));
                    }
                }

                return cells;
            }
        }

        /// <summary>A copy with another Color; for a Pipe, of its first stage.</summary>
        public DraftElement WithColor(int colorIndex)
        {
            if (IsSnake)
            {
                return Snake(colorIndex, Path);
            }

            if (IsPipe)
            {
                var stages = StagesCopy();
                stages[0] = stages[0].WithColor(colorIndex);
                return new DraftElement(X, Y, Width, Height, stages);
            }

            return new DraftElement(Type, colorIndex, X, Y, Width, Height, HitCount, HousingAtStart);
        }

        /// <summary>
        /// A copy with another hit count; for a one-stage Pipe, its capacity.
        /// Throws for a Snake, which stores none, and for a Pipe with several
        /// stages, whose capacities are set per stage (<see cref="WithStages"/>).
        /// </summary>
        public DraftElement WithHitCount(int hitCount)
        {
            if (IsSnake)
            {
                throw new InvalidOperationException("A Snake's hits are its path length; it has no hit count to set.");
            }

            if (IsPipe && Stages.Count > 1)
            {
                throw new InvalidOperationException("A Pipe chain's capacity is set per stage.");
            }

            return new DraftElement(Type, ColorIndex, X, Y, Width, Height, hitCount, HousingAtStart);
        }

        /// <summary>A Pipe with <paramref name="stages"/> in place of its own, same rectangle. Throws for another type or an empty list.</summary>
        public DraftElement WithStages(IReadOnlyList<DraftPipeStage> stages)
        {
            if (!IsPipe)
            {
                throw new InvalidOperationException($"A {Type} has no stages.");
            }

            return Pipe(X, Y, Width, Height, stages);
        }

        /// <summary>
        /// A copy with every palette index i (the element's Color and every Pipe
        /// stage's) replaced by map[i]; indices outside the map stay.
        /// </summary>
        public DraftElement Renumbered(int[] map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            if (!IsPipe)
            {
                return ColorIndex >= 0 && ColorIndex < map.Length ? WithColor(map[ColorIndex]) : this;
            }

            var stages = StagesCopy();
            for (var s = 0; s < stages.Length; s++)
            {
                var color = stages[s].ColorIndex;
                if (color >= 0 && color < map.Length)
                {
                    stages[s] = stages[s].WithColor(map[color]);
                }
            }

            return new DraftElement(X, Y, Width, Height, stages);
        }

        /// <summary>True when the element uses palette index <paramref name="colorIndex"/>: its Color, or any Pipe stage's.</summary>
        public bool UsesColor(int colorIndex)
        {
            if (!IsPipe)
            {
                return ColorIndex == colorIndex;
            }

            foreach (var stage in Stages)
            {
                if (stage.ColorIndex == colorIndex)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A copy whose top-left corner is (x, y), same size; a Snake's path moves with it.</summary>
        public DraftElement WithPosition(int x, int y)
        {
            if (IsPipe)
            {
                return new DraftElement(x, y, Width, Height, StagesCopy());
            }

            if (!IsSnake)
            {
                return new DraftElement(Type, ColorIndex, x, y, Width, Height, HitCount, HousingAtStart);
            }

            var dx = x - X;
            var dy = y - Y;
            var moved = new (int X, int Y)[Path.Count];
            for (var i = 0; i < moved.Length; i++)
            {
                moved[i] = (Path[i].X + dx, Path[i].Y + dy);
            }

            return new DraftElement(ColorIndex, moved);
        }

        /// <summary>A copy with the housing at the other end.</summary>
        public DraftElement WithHousingFlipped() => new DraftElement(Type, ColorIndex, X, Y, Width, Height, HitCount, !HousingAtStart);

        /// <summary>A Snake with head and nest swapped (the path reversed). Throws for another type.</summary>
        public DraftElement Reversed()
        {
            if (!IsSnake)
            {
                throw new InvalidOperationException($"A {Type} has no path to reverse.");
            }

            var reversed = new (int X, int Y)[Path.Count];
            for (var i = 0; i < reversed.Length; i++)
            {
                reversed[i] = Path[Path.Count - 1 - i];
            }

            return new DraftElement(ColorIndex, reversed);
        }

        /// <summary>
        /// The element flipped left-right on a board <paramref name="boardWidth"/>
        /// wide: a rectangle moves to its mirror position and a horizontal Door's
        /// housing changes ends; every Snake Cell is mirrored and the head stays
        /// the head.
        /// </summary>
        public DraftElement MirroredHorizontal(int boardWidth)
        {
            if (IsSnake)
            {
                var mirrored = new (int X, int Y)[Path.Count];
                for (var i = 0; i < mirrored.Length; i++)
                {
                    mirrored[i] = (boardWidth - 1 - Path[i].X, Path[i].Y);
                }

                return new DraftElement(ColorIndex, mirrored);
            }

            var moved = WithPosition(boardWidth - X - Width, Y);
            return Type == ElementType.Door && Width > 1 ? moved.WithHousingFlipped() : moved;
        }

        /// <summary>
        /// The element flipped top-bottom on a board <paramref name="boardHeight"/>
        /// high: a rectangle moves to its mirror position and a vertical Door's
        /// housing changes ends; every Snake Cell is mirrored and the head stays
        /// the head.
        /// </summary>
        public DraftElement MirroredVertical(int boardHeight)
        {
            if (IsSnake)
            {
                var mirrored = new (int X, int Y)[Path.Count];
                for (var i = 0; i < mirrored.Length; i++)
                {
                    mirrored[i] = (Path[i].X, boardHeight - 1 - Path[i].Y);
                }

                return new DraftElement(ColorIndex, mirrored);
            }

            var moved = WithPosition(X, boardHeight - Y - Height);
            return Type == ElementType.Door && Height > 1 ? moved.WithHousingFlipped() : moved;
        }

        /// <summary>True when (x, y) is one of the element's Cells: inside the rectangle, or on a Snake's path.</summary>
        public bool Contains(int x, int y)
        {
            if (x < X || x >= X + Width || y < Y || y >= Y + Height)
            {
                return false;
            }

            if (!IsSnake)
            {
                return true;
            }

            for (var i = 0; i < Path.Count; i++)
            {
                if (Path[i].X == x && Path[i].Y == y)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The element's top-most, then left-most Cell: with its rectangle it
        /// names the element uniquely, since elements never share a Cell (two
        /// Snakes can share a bounding rectangle), and it survives a Reverse.
        /// </summary>
        public (int X, int Y) Anchor
        {
            get
            {
                if (!IsSnake)
                {
                    return (X, Y);
                }

                var anchor = Path[0];
                foreach (var cell in Path)
                {
                    if (cell.Y < anchor.Y || (cell.Y == anchor.Y && cell.X < anchor.X))
                    {
                        anchor = cell;
                    }
                }

                return anchor;
            }
        }

        /// <summary>True when every field is equal, a Snake's path included.</summary>
        public bool ContentEquals(DraftElement other)
        {
            if (other == null || Type != other.Type || ColorIndex != other.ColorIndex || X != other.X || Y != other.Y ||
                Width != other.Width || Height != other.Height || HitCount != other.HitCount || HousingAtStart != other.HousingAtStart ||
                Path.Count != other.Path.Count || Stages.Count != other.Stages.Count)
            {
                return false;
            }

            for (var i = 0; i < Path.Count; i++)
            {
                if (Path[i] != other.Path[i])
                {
                    return false;
                }
            }

            for (var i = 0; i < Stages.Count; i++)
            {
                if (!Stages[i].ContentEquals(other.Stages[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private DraftPipeStage[] StagesCopy()
        {
            var copy = new DraftPipeStage[Stages.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = Stages[i];
            }

            return copy;
        }
    }
}
