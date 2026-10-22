using System;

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
        /// Creates a level. Throws ArgumentException naming the id, the board cell
        /// or the queue position that is malformed or uses a Color outside the palette.
        /// </summary>
        public LevelData(string id, string name, Palette palette, Board board, QueueLayout queue, int trayCount, int slotCount)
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
                if (cell.Shooter.Color.Value >= palette.Count)
                {
                    throw new ArgumentException(
                        $"Level '{id}' queue cell (column {cell.Column}, row {cell.Row}) uses {cell.Shooter.Color}, which is not in the {palette.Count}-entry palette.",
                        nameof(queue));
                }
            }

            Id = id;
            TrayCount = trayCount;
            SlotCount = slotCount;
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
