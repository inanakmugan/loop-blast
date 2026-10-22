using System;
using LoopBlast.Core;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// Converts between the file DTOs and the Core model. ToModel builds the model
    /// through its constructors, so structural errors surface with their messages;
    /// it does not run LevelValidator. ToDto is the exact inverse.
    /// </summary>
    public static class LevelMapper
    {
        /// <summary>The linkId value a DTO uses for "no link".</summary>
        public const int NoLinkId = -1;

        /// <summary>Builds a LevelData; throws ArgumentException naming the malformed element.</summary>
        public static LevelData ToModel(LevelDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            if (dto.palette == null)
            {
                throw new ArgumentException($"Level '{dto.id}' has no palette.", nameof(dto));
            }

            var entries = new PaletteEntry[dto.palette.Length];
            for (var i = 0; i < dto.palette.Length; i++)
            {
                var entryDto = dto.palette[i];
                if (entryDto == null)
                {
                    throw new ArgumentException($"Level '{dto.id}' palette entry at index {i} is null.", nameof(dto));
                }

                if (entryDto.symbol == null || entryDto.symbol.Length != 1)
                {
                    throw new ArgumentException(
                        $"Level '{dto.id}' palette entry {entryDto.id} ('{entryDto.name}') symbol '{entryDto.symbol}' must be exactly one character.",
                        nameof(dto));
                }

                entries[i] = new PaletteEntry(new ColorId(entryDto.id), entryDto.name, entryDto.symbol[0], entryDto.hex);
            }

            var palette = new Palette(entries);

            if (dto.board == null || dto.board.rows == null)
            {
                throw new ArgumentException($"Level '{dto.id}' has no board rows.", nameof(dto));
            }

            var board = Board.FromRows(dto.board.rows, palette);
            if (board.Width != dto.board.width || board.Height != dto.board.height)
            {
                throw new ArgumentException(
                    $"Level '{dto.id}' board declares {dto.board.width}x{dto.board.height} but its rows are {board.Width}x{board.Height}.",
                    nameof(dto));
            }

            if (dto.queue == null || dto.queue.cells == null)
            {
                throw new ArgumentException($"Level '{dto.id}' has no queue cells.", nameof(dto));
            }

            var cells = new QueueCell[dto.queue.cells.Length];
            for (var i = 0; i < dto.queue.cells.Length; i++)
            {
                var cellDto = dto.queue.cells[i];
                if (cellDto == null)
                {
                    throw new ArgumentException($"Level '{dto.id}' queue cell at index {i} is null.", nameof(dto));
                }

                var shooter = new ShooterDef(new ColorId(cellDto.color), cellDto.ammo, cellDto.hidden);
                int? linkId = cellDto.linkId == NoLinkId ? (int?)null : cellDto.linkId;
                cells[i] = new QueueCell(cellDto.column, cellDto.row, shooter, linkId);
            }

            var queue = new QueueLayout(dto.queue.columnCount, cells);
            return new LevelData(dto.id, dto.name, palette, board, queue, dto.trayCount, dto.slotCount);
        }

        /// <summary>Builds the file DTO for <paramref name="level"/>, with formatVersion set to the current version.</summary>
        public static LevelDto ToDto(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var palette = new PaletteEntryDto[level.Palette.Count];
            for (var i = 0; i < palette.Length; i++)
            {
                var entry = level.Palette.Entries[i];
                palette[i] = new PaletteEntryDto
                {
                    id = entry.Id.Value,
                    name = entry.Name,
                    symbol = entry.Symbol.ToString(),
                    hex = entry.Hex
                };
            }

            var board = level.Board;
            var rows = new string[board.Height];
            var rowChars = new char[board.Width];
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var color = board[x, y];
                    rowChars[x] = color.HasValue ? level.Palette[color.Value].Symbol : Board.EmptySymbol;
                }

                rows[y] = new string(rowChars);
            }

            var queueCells = level.Queue.Cells;
            var cells = new QueueCellDto[queueCells.Count];
            for (var i = 0; i < cells.Length; i++)
            {
                var cell = queueCells[i];
                cells[i] = new QueueCellDto
                {
                    column = cell.Column,
                    row = cell.Row,
                    color = cell.Shooter.Color.Value,
                    ammo = cell.Shooter.Ammo,
                    hidden = cell.Shooter.Hidden,
                    linkId = cell.LinkId ?? NoLinkId
                };
            }

            return new LevelDto
            {
                formatVersion = LevelJson.FormatVersion,
                id = level.Id,
                name = level.Name,
                palette = palette,
                board = new BoardDto { width = board.Width, height = board.Height, rows = rows },
                queue = new QueueDto { columnCount = level.Queue.ColumnCount, cells = cells },
                trayCount = level.TrayCount,
                slotCount = level.SlotCount
            };
        }
    }
}
