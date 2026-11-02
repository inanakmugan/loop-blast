using System;
using System.Collections.Generic;

namespace LoopBlast.Core
{
    /// <summary>
    /// One authored level. The constructor guarantees structure, including that
    /// every Cube and Shooter Color is in the palette; gameplay invariants (I1,
    /// I1a, link geometry) are reported by <see cref="LevelValidator"/>.
    /// </summary>
    public sealed class LevelData
    {
        /// <summary>Stable identifier, non-empty, characters a-z, 0-9 and '_' only (e.g. "level_001").</summary>
        public string Id { get; }

        /// <summary>Display name; never null, may be empty.</summary>
        public string Name { get; }

        /// <summary>The level's Colors.</summary>
        public Palette Palette { get; }

        /// <summary>The picture to clear.</summary>
        public Board Board { get; }

        /// <summary>The starting Queue.</summary>
        public QueueLayout Queue { get; }

        /// <summary>Tray total at the Gate. At least 1.</summary>
        public int TrayCount { get; }

        /// <summary>Number of Slots. At least 1.</summary>
        public int SlotCount { get; }

        /// <summary>
        /// Board Elements beyond Cubes, each at the index equal to its Id; empty
        /// for a Cubes-only level. Their Color, bounds, overlap and HitCount are
        /// left to <see cref="LevelValidator"/>, so a broken element can be loaded
        /// and reported rather than thrown for.
        /// </summary>
        public IReadOnlyList<BoardElement> Elements { get; }

        /// <summary>Creates a level without Board Elements; see the full constructor.</summary>
        public LevelData(string id, string name, Palette palette, Board board, QueueLayout queue, int trayCount, int slotCount)
            : this(id, name, palette, board, queue, trayCount, slotCount, Array.Empty<BoardElement>())
        {
        }

        /// <summary>
        /// Creates a level. Throws ArgumentException naming the id, the board cell
        /// or the queue position that is malformed or uses a Color outside the
        /// palette, or the element that is null or whose Id is not its index.
        /// </summary>
        public LevelData(
            string id,
            string name,
            Palette palette,
            Board board,
            QueueLayout queue,
            int trayCount,
            int slotCount,
            IReadOnlyList<BoardElement> elements)
        {
            if (!IsValidId(id))
            {
                throw new ArgumentException($"Level id '{id}' must be non-empty and use only a-z, 0-9 and '_'.", nameof(id));
            }

            Name = name ?? throw new ArgumentNullException(nameof(name), $"Level '{id}' name must not be null.");
            Palette = palette ?? throw new ArgumentNullException(nameof(palette));
            Board = board ?? throw new ArgumentNullException(nameof(board));
            Queue = queue ?? throw new ArgumentNullException(nameof(queue));

            if (trayCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(trayCount), trayCount, $"Level '{id}' TrayCount must be at least 1.");
            }

            if (slotCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount), slotCount, $"Level '{id}' SlotCount must be at least 1.");
            }

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var color = board[x, y];
                    if (color.HasValue && color.Value.Value >= palette.Count)
                    {
                        throw new ArgumentException(
                            $"Level '{id}' board cell {new Coord(x, y)} uses {color.Value}, which is not in the {palette.Count}-entry palette.",
                            nameof(board));
                    }
                }
            }

            for (var i = 0; i < queue.Cells.Count; i++)
            {
                var cell = queue.Cells[i];
                // A Hammer's Color 0 is a placeholder (D56); there is nothing to check.
                if (!cell.IsHammer && cell.Shooter.Color.Value >= palette.Count)
                {
                    throw new ArgumentException(
                        $"Level '{id}' queue cell (column {cell.Column}, row {cell.Row}) uses {cell.Shooter.Color}, which is not in the {palette.Count}-entry palette.",
                        nameof(queue));
                }

                var tube = cell.TubeContents;
                for (var k = 1; k < tube.Count; k++)
                {
                    if (tube[k].Color.Value >= palette.Count)
                    {
                        throw new ArgumentException(
                            $"Level '{id}' Tube at queue cell (column {cell.Column}, row {cell.Row}) member {k} uses {tube[k].Color}, which is not in the {palette.Count}-entry palette.",
                            nameof(queue));
                    }
                }
            }

            if (elements == null)
            {
                throw new ArgumentNullException(nameof(elements), $"Level '{id}' elements must not be null.");
            }

            var elementCopy = new BoardElement[elements.Count];
            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                if (element == null)
                {
                    throw new ArgumentException($"Level '{id}' element at index {i} is null.", nameof(elements));
                }

                if (element.Id != i)
                {
                    throw new ArgumentException($"Level '{id}' element at index {i} has id {element.Id}; ids must equal their index.", nameof(elements));
                }

                elementCopy[i] = element;
            }

            Id = id;
            TrayCount = trayCount;
            SlotCount = slotCount;
            Elements = Array.AsReadOnly(elementCopy);
        }

        private static bool IsValidId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            for (var i = 0; i < id.Length; i++)
            {
                var c = id[i];
                var isAllowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
                if (!isAllowed)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
