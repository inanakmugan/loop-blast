using System;
using System.Collections.Generic;

namespace LoopBlast.Core
{
    /// <summary>
    /// One Board Element of a level, on the element layer above the Cube grid.
    /// Immutable. Most types cover a rectangle of Cells; a Snake covers a path
    /// (<see cref="Snake"/>) whose bounding rectangle is derived from it. Whether
    /// it blocks rays, which Color it accepts and its Hit Demand come from
    /// <see cref="ElementRules"/>. Palette, bounds, overlap, HitCount and a
    /// Snake's path shape are not checked here: they are
    /// <see cref="LevelValidator"/> codes, so a broken element must be constructible.
    /// </summary>
    public sealed class BoardElement
    {
        private static readonly IReadOnlyList<PipeStage> NoStages = Array.AsReadOnly(Array.Empty<PipeStage>());

        /// <summary>Most Cells a rectangle element may cover: the largest array length an element's Cells can have.</summary>
        public const int MaxCells = int.MaxValue;

        /// <summary>Index in <see cref="LevelData.Elements"/>; the simulation and its events name the element by it.</summary>
        public int Id { get; }

        /// <summary>What kind of element this is.</summary>
        public ElementType Type { get; }

        /// <summary>The element's Color; null for a type without one (a Key, D35); for a Pipe, its first stage's Color (D47).</summary>
        public ColorId? Color { get; }

        /// <summary>Left column of the rectangle; for a Snake, of its path's bounding rectangle.</summary>
        public int X { get; }

        /// <summary>Top row of the rectangle; for a Snake, of its path's bounding rectangle.</summary>
        public int Y { get; }

        /// <summary>Columns covered; at least 1.</summary>
        public int Width { get; }

        /// <summary>Rows covered; at least 1.</summary>
        public int Height { get; }

        /// <summary>
        /// Hits the element takes before it is gone (a Hard Pixel's number); for
        /// a Pipe, the capacity of all its stages together (D38, D47); for a
        /// Snake, its path length, derived and never stored in a file (D44); for
        /// Ice, its count (D42). Valid levels have at least 1.
        /// </summary>
        public int HitCount { get; }

        /// <summary>
        /// A Pipe's colour chain in order (D47): one stage for a single-colour
        /// Pipe, whose Color and capacity are <see cref="Color"/> and
        /// <see cref="HitCount"/>. Empty for every other type, and for a Pipe
        /// built without a Color (left to ElementColorNotInPalette).
        /// </summary>
        public IReadOnlyList<PipeStage> Stages { get; }

        /// <summary>
        /// For a Door: true when the housing is at the left end of a horizontal
        /// Door or the top end of a vertical one, false for the right or bottom
        /// end (D37). The Door retracts toward this end. False for other types.
        /// </summary>
        public bool HousingAtStart { get; }

        /// <summary>
        /// The covered Cells: row by row from the top, left to right; for a Snake,
        /// its path in order from the head (index 0) to the nest (last).
        /// </summary>
        public IReadOnlyList<Coord> Cells { get; }

        /// <summary>
        /// Creates an element covering the rectangle (x, y, width, height) with
        /// <see cref="HousingAtStart"/> false. Throws for a negative id, a width
        /// or height below 1, or a Snake (use <see cref="Snake"/>).
        /// </summary>
        public BoardElement(int id, ElementType type, ColorId? color, int x, int y, int width, int height, int hitCount)
            : this(id, type, color, x, y, width, height, hitCount, false)
        {
        }

        /// <summary>
        /// Creates an element covering the rectangle (x, y, width, height); a
        /// Door's housing end comes from <paramref name="housingAtStart"/>. A
        /// Pipe gets one stage of its Color and hit count (use <see cref="Pipe"/>
        /// for a chain). Throws for a negative id, a width or height below 1, or
        /// a Snake (use <see cref="Snake"/>).
        /// </summary>
        public BoardElement(int id, ElementType type, ColorId? color, int x, int y, int width, int height, int hitCount, bool housingAtStart)
            : this(id, type, color, x, y, width, height, hitCount, housingAtStart,
                type == ElementType.Pipe && color.HasValue ? new[] { new PipeStage(color.Value, hitCount) } : null)
        {
        }

        private BoardElement(
            int id, ElementType type, ColorId? color, int x, int y, int width, int height, int hitCount, bool housingAtStart, PipeStage[] stages)
        {
            RequireId(id);
            if (type == ElementType.Snake)
            {
                throw new ArgumentException($"Element {id} is a Snake; build it from its path with BoardElement.Snake.", nameof(type));
            }

            if (width < 1 || height < 1)
            {
                throw new ArgumentException($"Element {id} ({type}) must be at least 1x1, got {width}x{height}.", nameof(width));
            }

            // M2: checked in 64 bits before any Cell is allocated; a file is checked
            // against its Board earlier, in LevelMapper.
            if ((long)width * height > MaxCells)
            {
                throw new ArgumentException($"Element {id} ({type}) is {width}x{height}, more than {MaxCells} Cells.", nameof(width));
            }

            Id = id;
            Type = type;
            Color = color;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            HitCount = hitCount;
            HousingAtStart = housingAtStart;
            Stages = stages == null ? NoStages : Array.AsReadOnly(stages);

            var cells = new Coord[width * height];
            for (var row = 0; row < height; row++)
            {
                for (var column = 0; column < width; column++)
                {
                    cells[row * width + column] = new Coord(x + column, y + row);
                }
            }

            Cells = Array.AsReadOnly(cells);
        }

        private BoardElement(int id, ColorId? color, Coord[] path)
        {
            Id = id;
            Type = ElementType.Snake;
            Color = color;
            HitCount = path.Length;
            HousingAtStart = false;
            Stages = NoStages;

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
            Cells = Array.AsReadOnly(path);
        }

        /// <summary>
        /// Creates a Snake (D44) along <paramref name="path"/>, head first, nest
        /// last; the path is copied. Its rectangle is the path's bounding
        /// rectangle and its <see cref="HitCount"/> the path length. A broken,
        /// self-overlapping or 1-Cell path is accepted for the validator to
        /// report. Throws for a negative id or a null or empty path.
        /// </summary>
        public static BoardElement Snake(int id, ColorId? color, IReadOnlyList<Coord> path)
        {
            RequireId(id);
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (path.Count == 0)
            {
                throw new ArgumentException($"Element {id} (Snake) needs at least one Cell in its path.", nameof(path));
            }

            var copy = new Coord[path.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = path[i];
            }

            return new BoardElement(id, color, copy);
        }

        /// <summary>
        /// Creates a Pipe (D47) covering the rectangle (x, y, width, height) with
        /// <paramref name="stages"/> in order; the list is copied. Its
        /// <see cref="Color"/> is the first stage's and its <see cref="HitCount"/>
        /// the sum of the capacities. Throws for a negative id, a width or height
        /// below 1, or a null or empty list.
        /// </summary>
        public static BoardElement Pipe(int id, int x, int y, int width, int height, IReadOnlyList<PipeStage> stages)
        {
            RequireId(id);
            if (stages == null)
            {
                throw new ArgumentNullException(nameof(stages));
            }

            if (stages.Count == 0)
            {
                throw new ArgumentException($"Element {id} (Pipe) needs at least one stage.", nameof(stages));
            }

            var copy = new PipeStage[stages.Count];
            var total = 0;
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = stages[i];
                total += stages[i].Capacity;
            }

            return new BoardElement(id, ElementType.Pipe, copy[0].Color, x, y, width, height, total, false, copy);
        }

        /// <summary>True when <paramref name="cell"/> is one of <see cref="Cells"/>.</summary>
        public bool Covers(Coord cell)
        {
            if (Type != ElementType.Snake)
            {
                return cell.X >= X && cell.X < X + Width && cell.Y >= Y && cell.Y < Y + Height;
            }

            for (var i = 0; i < Cells.Count; i++)
            {
                if (Cells[i] == cell)
                {
                    return true;
                }
            }

            return false;
        }

        private static void RequireId(int id)
        {
            if (id < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "Element id must not be negative.");
            }
        }
    }
}
