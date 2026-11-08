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

        /// <summary>The "type" string of a Hard Pixel element.</summary>
        public const string HardPixelTypeName = "hardPixel";

        /// <summary>The "type" string of a Key element.</summary>
        public const string KeyTypeName = "key";

        /// <summary>The "type" string of a Door element.</summary>
        public const string DoorTypeName = "door";

        /// <summary>The "type" string of a Pipe element; its hitCount is the capacity (D38), a chain's stages are in "stages" (D47).</summary>
        public const string PipeTypeName = "pipe";

        /// <summary>The "type" string of a Wall element; written with color NoColor and hitCount 0 (D39).</summary>
        public const string WallTypeName = "wall";

        /// <summary>The "type" string of a Snake element; its path is in "path", head first (D44).</summary>
        public const string SnakeTypeName = "snake";

        /// <summary>The "type" string of an Ice element; written with color NoColor, its hitCount is the count (D42).</summary>
        public const string IceTypeName = "ice";

        /// <summary>The "type" string of a Plank element; written with color NoColor, its hitCount is the count (D56).</summary>
        public const string PlankTypeName = "plank";

        /// <summary>
        /// The color value written for an element without a Color (a Key) and for
        /// a Hammer cell; never a palette index. Also the DTO default, so a missing
        /// "color" key reads as no color and is rejected where one is needed.
        /// </summary>
        public const int NoColor = -1;

        /// <summary>
        /// The DTO default of every coordinate and id whose 0 is a real value
        /// (x, y, column, row, palette id): a missing key reads as this and
        /// ToModel rejects it naming the element. Never written.
        /// </summary>
        public const int MissingValue = int.MinValue;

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

                if (entryDto.id == MissingValue)
                {
                    throw new ArgumentException($"Level '{dto.id}' palette entry at index {i} ('{entryDto.name}') has no id.", nameof(dto));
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

            if (dto.surprise != null && dto.surprise.Length > 0)
            {
                var surpriseCells = new Coord[dto.surprise.Length];
                for (var i = 0; i < surpriseCells.Length; i++)
                {
                    var cellDto = dto.surprise[i] ?? throw new ArgumentException($"Level '{dto.id}' surprise cell at index {i} is null.", nameof(dto));
                    if (cellDto.x == MissingValue || cellDto.y == MissingValue)
                    {
                        throw new ArgumentException($"Level '{dto.id}' surprise cell at index {i} has no x or no y.", nameof(dto));
                    }

                    surpriseCells[i] = new Coord(cellDto.x, cellDto.y);
                }

                try
                {
                    board = board.WithSurprise(surpriseCells);
                }
                catch (ArgumentException exception)
                {
                    throw new ArgumentException($"Level '{dto.id}': {exception.Message}", nameof(dto), exception);
                }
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

                if (cellDto.column == MissingValue || cellDto.row == MissingValue)
                {
                    throw new ArgumentException($"Level '{dto.id}' queue cell at index {i} has no column or no row.", nameof(dto));
                }

                try
                {
                    cells[i] = ToCell(cellDto);
                }
                catch (ArgumentException exception)
                {
                    throw new ArgumentException(
                        $"Level '{dto.id}' queue cell (column {cellDto.column}, row {cellDto.row}): {exception.Message}", nameof(dto), exception);
                }
            }

            var queue = new QueueLayout(dto.queue.columnCount, cells);
            var elementDtos = dto.elements ?? Array.Empty<ElementDto>();
            var elements = new BoardElement[elementDtos.Length];
            for (var i = 0; i < elementDtos.Length; i++)
            {
                var elementDto = elementDtos[i];
                if (elementDto == null)
                {
                    throw new ArgumentException($"Level '{dto.id}' element at index {i} is null.", nameof(dto));
                }

                if (!TryParseType(elementDto.type, out var type))
                {
                    throw new ArgumentException($"Level '{dto.id}' element {i} has unknown type '{elementDto.type}'.", nameof(dto));
                }

                try
                {
                    if (type == ElementType.Snake)
                    {
                        // The path is the source of truth; x, y, width, height and hitCount are derived from it (D44).
                        var pathDtos = elementDto.path ?? Array.Empty<PathCellDto>();
                        var path = new Coord[pathDtos.Length];
                        for (var p = 0; p < path.Length; p++)
                        {
                            var cellDto = pathDtos[p] ?? throw new ArgumentException($"path cell at index {p} is null.");
                            if (cellDto.x == MissingValue || cellDto.y == MissingValue)
                            {
                                throw new ArgumentException($"path cell at index {p} has no x or no y.");
                            }

                            path[p] = new Coord(cellDto.x, cellDto.y);
                        }

                        elements[i] = BoardElement.Snake(i, RequireColor(elementDto.color, "it"), path);
                        continue;
                    }

                    // M2: the rectangle is checked before BoardElement allocates its Cells.
                    RequireRectangle(elementDto, board);
                    if (type == ElementType.Pipe && elementDto.stages != null && elementDto.stages.Length > 0)
                    {
                        // The stage list is the source of truth; color and hitCount are derived from it (D47).
                        var stages = new PipeStage[elementDto.stages.Length];
                        for (var s = 0; s < stages.Length; s++)
                        {
                            var stageDto = elementDto.stages[s] ?? throw new ArgumentException($"stage at index {s} is null.");
                            stages[s] = new PipeStage(RequireColor(stageDto.color, $"stage {s}"), stageDto.capacity);
                        }

                        elements[i] = BoardElement.Pipe(i, elementDto.x, elementDto.y, elementDto.width, elementDto.height, stages);
                        continue;
                    }

                    // A Key's or Wall's color and hitCount are written as NoColor and 0 and ignored here
                    // (Ice: color NoColor and ignored, hitCount is its count);
                    // housingAtStart is read only for Doors.
                    var hasColor = ElementRules.HasColor(type);
                    elements[i] = new BoardElement(
                        i,
                        type,
                        hasColor ? RequireColor(elementDto.color, "it") : (ColorId?)null,
                        elementDto.x,
                        elementDto.y,
                        elementDto.width,
                        elementDto.height,
                        ElementRules.HasStoredHitCount(type) ? elementDto.hitCount : 0,
                        type == ElementType.Door && elementDto.housingAtStart);
                }
                catch (ArgumentException exception)
                {
                    throw new ArgumentException($"Level '{dto.id}' element {i} ({elementDto.type}): {exception.Message}", nameof(dto), exception);
                }
            }

            return new LevelData(dto.id, dto.name, palette, board, queue, dto.trayCount, dto.slotCount, elements);
        }

        // One queue cell; throws ArgumentException without the level and position,
        // which the caller adds. A Tube's list is the source of truth: the cell's
        // own color and ammo are ignored (Module 18), the cell's flags apply to its
        // first member and each later member keeps its own (L4).
        private static QueueCell ToCell(QueueCellDto cellDto)
        {
            int? linkId = cellDto.linkId == NoLinkId ? (int?)null : cellDto.linkId;
            var hasTube = cellDto.tube != null && cellDto.tube.Length > 0;
            if (cellDto.hammer && !hasTube)
            {
                // D56: color and ammo are ignored; the flags are kept for the validator.
                return new QueueCell(cellDto.column, cellDto.row, ShooterDef.Hammer(cellDto.hidden, cellDto.locked), linkId);
            }

            if (!hasTube)
            {
                var shooter = new ShooterDef(RequireColor(cellDto.color, "it"), cellDto.ammo, cellDto.hidden, cellDto.locked);
                return new QueueCell(cellDto.column, cellDto.row, shooter, linkId);
            }

            var members = new ShooterDef[cellDto.tube.Length];
            for (var k = 0; k < members.Length; k++)
            {
                var memberDto = cellDto.tube[k] ?? throw new ArgumentException($"Tube member {k} is null.");

                // A hammer flag makes a member a Hammer, which the validator rejects (D56,
                // HammerFlagsInvalid); hidden and locked members are TubeHidden and TubeLocked.
                var isHammer = k == 0 ? cellDto.hammer : memberDto.hammer;
                var isHidden = k == 0 ? cellDto.hidden : memberDto.hidden;
                var isLocked = k == 0 ? cellDto.locked : memberDto.locked;
                members[k] = isHammer
                    ? ShooterDef.Hammer(isHidden, isLocked)
                    : new ShooterDef(RequireColor(memberDto.color, $"Tube member {k}"), memberDto.ammo, isHidden, isLocked);
            }

            return new QueueCell(cellDto.column, cellDto.row, members, linkId);
        }

        // A palette index read from a file; a negative value (NoColor when the key is missing) has no Color.
        private static ColorId RequireColor(int color, string owner)
        {
            if (color < 0)
            {
                throw new ArgumentException(color == NoColor ? $"{owner} has no color." : $"{owner} has color {color}, which is not a palette index.");
            }

            return new ColorId(color);
        }

        // M2: x and y present, width and height from 1 to the Board's, so no
        // element allocates more Cells than the Board has. An element of a
        // plausible size that sticks out is left to ElementOutOfBounds.
        private static void RequireRectangle(ElementDto element, Board board)
        {
            if (element.x == MissingValue || element.y == MissingValue)
            {
                throw new ArgumentException("it has no x or no y.");
            }

            if (element.width < 1 || element.height < 1 || element.width > board.Width || element.height > board.Height)
            {
                throw new ArgumentException(
                    $"it is {element.width}x{element.height}; an element must be at least 1x1 and no larger than the {board.Width}x{board.Height} board.");
            }
        }

        /// <summary>The file name of <paramref name="type"/>; throws for a type without one.</summary>
        public static string TypeName(ElementType type)
        {
            switch (type)
            {
                case ElementType.HardPixel:
                    return HardPixelTypeName;
                case ElementType.Key:
                    return KeyTypeName;
                case ElementType.Door:
                    return DoorTypeName;
                case ElementType.Pipe:
                    return PipeTypeName;
                case ElementType.Wall:
                    return WallTypeName;
                case ElementType.Snake:
                    return SnakeTypeName;
                case ElementType.Ice:
                    return IceTypeName;
                case ElementType.Plank:
                    return PlankTypeName;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Element type has no file name.");
            }
        }

        // A Tube's members as written, the shown one first; null for an ordinary cell.
        private static TubeMemberDto[] ToTubeDto(QueueCell cell)
        {
            if (!cell.IsTube)
            {
                return null;
            }

            // The first member's flags are the cell's; later members carry their own (L4).
            var members = new TubeMemberDto[cell.TubeContents.Count];
            for (var k = 0; k < members.Length; k++)
            {
                var member = cell.TubeContents[k];
                var isLater = k > 0;
                members[k] = new TubeMemberDto
                {
                    color = member.IsHammer ? NoColor : member.Color.Value,
                    ammo = member.Ammo,
                    hidden = isLater && member.Hidden,
                    locked = isLater && member.IsLocked,
                    hammer = isLater && member.IsHammer
                };
            }

            return members;
        }

        /// <summary>The element type a file names <paramref name="name"/> (exact, case-sensitive); false when unknown.</summary>
        public static bool TryParseType(string name, out ElementType type)
        {
            switch (name)
            {
                case HardPixelTypeName:
                    type = ElementType.HardPixel;
                    return true;
                case KeyTypeName:
                    type = ElementType.Key;
                    return true;
                case DoorTypeName:
                    type = ElementType.Door;
                    return true;
                case PipeTypeName:
                    type = ElementType.Pipe;
                    return true;
                case WallTypeName:
                    type = ElementType.Wall;
                    return true;
                case SnakeTypeName:
                    type = ElementType.Snake;
                    return true;
                case IceTypeName:
                    type = ElementType.Ice;
                    return true;
                case PlankTypeName:
                    type = ElementType.Plank;
                    return true;
                default:
                    type = default;
                    return false;
            }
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
                    color = cell.IsHammer ? NoColor : cell.Shooter.Color.Value,
                    ammo = cell.Shooter.Ammo,
                    hidden = cell.Shooter.Hidden,
                    linkId = cell.LinkId ?? NoLinkId,
                    locked = cell.Shooter.IsLocked,
                    tube = ToTubeDto(cell),
                    hammer = cell.IsHammer
                };
            }

            var elements = new ElementDto[level.Elements.Count];
            for (var i = 0; i < elements.Length; i++)
            {
                var element = level.Elements[i];
                var isSnake = element.Type == ElementType.Snake;
                var path = new PathCellDto[isSnake ? element.Cells.Count : 0];
                for (var p = 0; p < path.Length; p++)
                {
                    path[p] = new PathCellDto { x = element.Cells[p].X, y = element.Cells[p].Y };
                }

                // Only a chain writes its stages; a one-stage Pipe keeps color and hitCount (D47).
                var isChain = element.Type == ElementType.Pipe && element.Stages.Count > 1;
                var stages = new PipeStageDto[isChain ? element.Stages.Count : 0];
                for (var s = 0; s < stages.Length; s++)
                {
                    stages[s] = new PipeStageDto { color = element.Stages[s].Color.Value, capacity = element.Stages[s].Capacity };
                }

                elements[i] = new ElementDto
                {
                    type = TypeName(element.Type),
                    color = element.Color.HasValue ? element.Color.Value.Value : NoColor,
                    x = element.X,
                    y = element.Y,
                    width = element.Width,
                    height = element.Height,
                    // A Snake's hits are its path length and are not stored (D44).
                    hitCount = isSnake ? 0 : element.HitCount,
                    housingAtStart = element.Type == ElementType.Door && element.HousingAtStart,
                    path = path,
                    stages = stages
                };
            }

            var surprise = new SurpriseCellDto[board.SurpriseCount];
            var surpriseIndex = 0;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board.IsSurprise(x, y))
                    {
                        surprise[surpriseIndex++] = new SurpriseCellDto { x = x, y = y };
                    }
                }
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
                slotCount = level.SlotCount,
                elements = elements,
                surprise = surprise
            };
        }
    }
}
