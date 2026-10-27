using System;
using UnityEngine;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// Reads and writes level files. Writing uses JsonUtility's pretty print so
    /// files are human-diffable and a write of a loaded level reproduces the file.
    /// </summary>
    public static class LevelJson
    {
        /// <summary>The only file format version this build reads and writes.</summary>
        public const int FormatVersion = 1;

        /// <summary>
        /// Serializes <paramref name="dto"/> as pretty-printed JSON. JsonUtility
        /// always writes every field, so optional keys are left out through
        /// mirror classes: a level without elements has no "elements" key, a
        /// level without Locks has no "locked" key on any queue cell, and a level
        /// without Doors has no "housingAtStart" key on any element. Files
        /// written before those fields existed stay byte-identical.
        /// </summary>
        public static string Write(LevelDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            var hasElements = dto.elements != null && dto.elements.Length > 0;
            var hasLocks = HasLocks(dto.queue);
            if (hasElements && !HasDoors(dto.elements))
            {
                var elements = WithoutHousing(dto.elements);
                if (hasLocks)
                {
                    var withoutHousing = new LevelWithoutHousingDto
                    {
                        formatVersion = dto.formatVersion,
                        id = dto.id,
                        name = dto.name,
                        palette = dto.palette,
                        board = dto.board,
                        queue = dto.queue,
                        trayCount = dto.trayCount,
                        slotCount = dto.slotCount,
                        elements = elements
                    };
                    return JsonUtility.ToJson(withoutHousing, true);
                }

                var withoutLockedOrHousing = new LevelWithoutLockedOrHousingDto
                {
                    formatVersion = dto.formatVersion,
                    id = dto.id,
                    name = dto.name,
                    palette = dto.palette,
                    board = dto.board,
                    queue = WithoutLocked(dto.queue),
                    trayCount = dto.trayCount,
                    slotCount = dto.slotCount,
                    elements = elements
                };
                return JsonUtility.ToJson(withoutLockedOrHousing, true);
            }

            if (hasElements && hasLocks)
            {
                return JsonUtility.ToJson(dto, true);
            }

            if (hasLocks)
            {
                var withoutElements = new LevelWithoutElementsDto
                {
                    formatVersion = dto.formatVersion,
                    id = dto.id,
                    name = dto.name,
                    palette = dto.palette,
                    board = dto.board,
                    queue = dto.queue,
                    trayCount = dto.trayCount,
                    slotCount = dto.slotCount
                };
                return JsonUtility.ToJson(withoutElements, true);
            }

            var queue = WithoutLocked(dto.queue);
            if (hasElements)
            {
                var withoutLocked = new LevelWithoutLockedDto
                {
                    formatVersion = dto.formatVersion,
                    id = dto.id,
                    name = dto.name,
                    palette = dto.palette,
                    board = dto.board,
                    queue = queue,
                    trayCount = dto.trayCount,
                    slotCount = dto.slotCount,
                    elements = dto.elements
                };
                return JsonUtility.ToJson(withoutLocked, true);
            }

            var plain = new LevelWithoutElementsOrLockedDto
            {
                formatVersion = dto.formatVersion,
                id = dto.id,
                name = dto.name,
                palette = dto.palette,
                board = dto.board,
                queue = queue,
                trayCount = dto.trayCount,
                slotCount = dto.slotCount
            };
            return JsonUtility.ToJson(plain, true);
        }

        /// <summary>
        /// Parses a level file. Throws FormatException when the text is not valid
        /// JSON or formatVersion is missing or not <see cref="FormatVersion"/>.
        /// </summary>
        public static LevelDto Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("Level JSON is empty.");
            }

            LevelDto dto;
            try
            {
                dto = JsonUtility.FromJson<LevelDto>(json);
            }
            catch (ArgumentException exception)
            {
                throw new FormatException("Level JSON could not be parsed: " + exception.Message, exception);
            }

            if (dto == null)
            {
                throw new FormatException("Level JSON could not be parsed.");
            }

            if (dto.formatVersion != FormatVersion)
            {
                throw new FormatException(
                    $"Level '{dto.id}' has formatVersion {dto.formatVersion} (0 means missing); expected {FormatVersion}.");
            }

            return dto;
        }

        private static bool HasLocks(QueueDto queue)
        {
            if (queue?.cells == null)
            {
                return false;
            }

            foreach (var cell in queue.cells)
            {
                if (cell != null && cell.locked)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasDoors(ElementDto[] elements)
        {
            foreach (var element in elements)
            {
                if (element != null && element.type == LevelMapper.DoorTypeName)
                {
                    return true;
                }
            }

            return false;
        }

        private static ElementWithoutHousingDto[] WithoutHousing(ElementDto[] elements)
        {
            var result = new ElementWithoutHousingDto[elements.Length];
            for (var i = 0; i < result.Length; i++)
            {
                var element = elements[i];
                result[i] = element == null
                    ? null
                    : new ElementWithoutHousingDto
                    {
                        type = element.type,
                        color = element.color,
                        x = element.x,
                        y = element.y,
                        width = element.width,
                        height = element.height,
                        hitCount = element.hitCount
                    };
            }

            return result;
        }

        private static QueueWithoutLockedDto WithoutLocked(QueueDto queue)
        {
            if (queue == null)
            {
                return null;
            }

            QueueCellWithoutLockedDto[] cells = null;
            if (queue.cells != null)
            {
                cells = new QueueCellWithoutLockedDto[queue.cells.Length];
                for (var i = 0; i < cells.Length; i++)
                {
                    var cell = queue.cells[i];
                    cells[i] = cell == null
                        ? null
                        : new QueueCellWithoutLockedDto
                        {
                            column = cell.column,
                            row = cell.row,
                            color = cell.color,
                            ammo = cell.ammo,
                            hidden = cell.hidden,
                            linkId = cell.linkId
                        };
                }
            }

            return new QueueWithoutLockedDto { columnCount = queue.columnCount, cells = cells };
        }

        /// <summary>
        /// <see cref="LevelDto"/> without its elements field: the same field names
        /// in the same order (a test keeps them in step), used only for writing.
        /// </summary>
        [Serializable]
        internal sealed class LevelWithoutElementsDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueDto queue;
            public int trayCount;
            public int slotCount;
        }

        /// <summary><see cref="LevelDto"/> whose queue cells have no locked field; used only for writing.</summary>
        [Serializable]
        internal sealed class LevelWithoutLockedDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueWithoutLockedDto queue;
            public int trayCount;
            public int slotCount;
            public ElementDto[] elements;
        }

        /// <summary><see cref="LevelDto"/> without elements and without locked fields; used only for writing.</summary>
        [Serializable]
        internal sealed class LevelWithoutElementsOrLockedDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueWithoutLockedDto queue;
            public int trayCount;
            public int slotCount;
        }

        /// <summary><see cref="LevelDto"/> whose elements have no housingAtStart field; used only for writing.</summary>
        [Serializable]
        internal sealed class LevelWithoutHousingDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueDto queue;
            public int trayCount;
            public int slotCount;
            public ElementWithoutHousingDto[] elements;
        }

        /// <summary><see cref="LevelDto"/> without locked fields and without housingAtStart fields; used only for writing.</summary>
        [Serializable]
        internal sealed class LevelWithoutLockedOrHousingDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueWithoutLockedDto queue;
            public int trayCount;
            public int slotCount;
            public ElementWithoutHousingDto[] elements;
        }

        /// <summary><see cref="ElementDto"/> without its housingAtStart field.</summary>
        [Serializable]
        internal sealed class ElementWithoutHousingDto
        {
            public string type;
            public int color;
            public int x;
            public int y;
            public int width;
            public int height;
            public int hitCount;
        }

        /// <summary><see cref="QueueDto"/> with cells that have no locked field.</summary>
        [Serializable]
        internal sealed class QueueWithoutLockedDto
        {
            public int columnCount;
            public QueueCellWithoutLockedDto[] cells;
        }

        /// <summary><see cref="QueueCellDto"/> without its locked field.</summary>
        [Serializable]
        internal sealed class QueueCellWithoutLockedDto
        {
            public int column;
            public int row;
            public int color;
            public int ammo;
            public bool hidden;
            public int linkId;
        }
    }
}
