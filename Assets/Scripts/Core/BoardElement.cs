using System;
using System.Collections.Generic;

namespace LoopBlast.Core
{
    /// <summary>
    /// One Board Element of a level, on the element layer above the Cube grid.
    /// Immutable. It covers a rectangle of Cells; whether it blocks rays, which
    /// Color it accepts and its Hit Demand come from <see cref="ElementRules"/>.
    /// Palette, bounds, overlap and HitCount are not checked here: they are
    /// <see cref="LevelValidator"/> codes, so a broken element must be constructible.
    /// </summary>
    public sealed class BoardElement
    {
        /// <summary>Index in <see cref="LevelData.Elements"/>; the simulation and its events name the element by it.</summary>
        public int Id { get; }

        /// <summary>What kind of element this is.</summary>
        public ElementType Type { get; }

        /// <summary>The element's Color; null for a type without one (a Key, D35).</summary>
        public ColorId? Color { get; }

        /// <summary>Left column of the rectangle.</summary>
        public int X { get; }

        /// <summary>Top row of the rectangle.</summary>
        public int Y { get; }

        /// <summary>Columns covered; at least 1.</summary>
        public int Width { get; }

        /// <summary>Rows covered; at least 1.</summary>
        public int Height { get; }

        /// <summary>
        /// Hits the element takes before it is gone (a Hard Pixel's number); for
        /// a Pipe, its capacity (D38). Valid levels have at least 1.
        /// </summary>
        public int HitCount { get; }

        /// <summary>
        /// For a Door: true when the housing is at the left end of a horizontal
        /// Door or the top end of a vertical one, false for the right or bottom
        /// end (D37). The Door retracts toward this end. False for other types.
        /// </summary>
        public bool HousingAtStart { get; }

        /// <summary>The covered Cells, row by row from the top, left to right.</summary>
        public IReadOnlyList<Coord> Cells { get; }

        /// <summary>
        /// Creates an element covering the rectangle (x, y, width, height) with
        /// <see cref="HousingAtStart"/> false. Throws for a negative id or a width
        /// or height below 1.
        /// </summary>
        public BoardElement(int id, ElementType type, ColorId? color, int x, int y, int width, int height, int hitCount)
            : this(id, type, color, x, y, width, height, hitCount, false)
        {
        }

        /// <summary>
        /// Creates an element covering the rectangle (x, y, width, height); a
        /// Door's housing end comes from <paramref name="housingAtStart"/>.
        /// Throws for a negative id or a width or height below 1.
        /// </summary>
        public BoardElement(int id, ElementType type, ColorId? color, int x, int y, int width, int height, int hitCount, bool housingAtStart)
        {
            if (id < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "Element id must not be negative.");
            }

            if (width < 1 || height < 1)
            {
                throw new ArgumentException($"Element {id} ({type}) must be at least 1x1, got {width}x{height}.", nameof(width));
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

        /// <summary>True when <paramref name="cell"/> is one of <see cref="Cells"/>.</summary>
        public bool Covers(Coord cell) => cell.X >= X && cell.X < X + Width && cell.Y >= Y && cell.Y < Y + Height;
    }
}
