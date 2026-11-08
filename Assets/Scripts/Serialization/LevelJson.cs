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
        /// without Doors or Snakes has no "housingAtStart" key on any element,
        /// and a level without Snakes has no "path" key on any element, and a
        /// level without Tubes has no "tube" key on any queue cell. A level with
        /// a Tube writes the full shape instead: "locked" and "tube" on every
        /// cell, every element key but "stages", and "elements" even when empty.
        /// "stages" is written only by a level with a Pipe chain (D47), which
        /// writes the full shape too, "stages" on every element. "hammer" is
        /// written only by a level with a Plank or a Hammer (D56), which writes
        /// every queue and element key and "elements" even when empty. A Tube
        /// member is written with "color" and "ammo" only, unless a member after
        /// the first is hidden, Locked or a Hammer (always invalid, L4): then the
        /// full LevelDto shape is written, flags on every Tube member. Files
        /// written before those fields existed stay byte-identical. The last
        /// key, "surprise", is written only when the list is not empty: the
        /// body of a one-field wrapper written by JsonUtility is spliced in
        /// before the closing brace, which gives the same text a mirror class
        /// with that field would (a test compares the two).
        /// </summary>
        public static string Write(LevelDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            var json = WriteWithoutSurprise(dto);
            if (dto.surprise == null || dto.surprise.Length == 0)
            {
                return json;
            }

            var wrapper = JsonUtility.ToJson(new SurpriseOnlyDto { surprise = dto.surprise }, true);
            var wrapperOpen = wrapper.IndexOf('{');
            var wrapperClose = wrapper.LastIndexOf('}');
            var body = wrapper.Substring(wrapperOpen + 1, wrapperClose - wrapperOpen - 1);
            var close = json.LastIndexOf('}');
            return json.Substring(0, close).TrimEnd() + "," + body + json.Substring(close);
        }

        private static string WriteWithoutSurprise(LevelDto dto)
        {
            if (HasTubeMemberFlags(dto.queue))
            {
                // Module 29 (L4): a later Tube member with a flag, always an invalid
                // level, writes the full shape with the flags on every Tube member.
                var flagged = new LevelFullWithTubeFlagsDto
                {
                    formatVersion = dto.formatVersion,
                    id = dto.id,
                    name = dto.name,
                    palette = dto.palette,
                    board = dto.board,
                    queue = dto.queue,
                    trayCount = dto.trayCount,
                    slotCount = dto.slotCount,
                    elements = dto.elements ?? Array.Empty<ElementDto>()
                };
                return JsonUtility.ToJson(flagged, true);
            }

            if (HasHammers(dto.queue) || (dto.elements != null && HasType(dto.elements, LevelMapper.PlankTypeName)))
            {
                // Module 25: the full shape, every queue key with "hammer" and every element key with "stages".
                var full = new LevelFullDto
                {
                    formatVersion = dto.formatVersion,
                    id = dto.id,
                    name = dto.name,
                    palette = dto.palette,
                    board = dto.board,
                    queue = Full(dto.queue),
                    trayCount = dto.trayCount,
                    slotCount = dto.slotCount,
                    elements = dto.elements ?? Array.Empty<ElementDto>()
                };
                return JsonUtility.ToJson(full, true);
            }

            if (HasChains(dto.elements))
            {
                // Module 20: the full shape, every queue and element key, like a Tube level.
                var withStages = new LevelWithStagesDto
                {
                    formatVersion = dto.formatVersion,
                    id = dto.id,
                    name = dto.name,
                    palette = dto.palette,
                    board = dto.board,
                    queue = WithoutHammer(dto.queue),
                    trayCount = dto.trayCount,
                    slotCount = dto.slotCount,
                    elements = dto.elements
                };
                return JsonUtility.ToJson(withStages, true);
            }

            if (HasTubes(dto.queue))
            {
                // Module 18: the full shape, so no further mirror classes are needed.
                var withTube = new LevelWithTubeDto
                {
                    formatVersion = dto.formatVersion,
                    id = dto.id,
                    name = dto.name,
                    palette = dto.palette,
                    board = dto.board,
                    queue = WithoutHammer(dto.queue),
                    trayCount = dto.trayCount,
                    slotCount = dto.slotCount,
                    elements = WithoutStages(dto.elements ?? Array.Empty<ElementDto>())
                };
                return JsonUtility.ToJson(withTube, true);
            }

            var hasElements = dto.elements != null && dto.elements.Length > 0;
            var hasLocks = HasLocks(dto.queue);
            var hasSnakes = hasElements && HasType(dto.elements, LevelMapper.SnakeTypeName);
            if (hasElements && !hasSnakes && HasType(dto.elements, LevelMapper.DoorTypeName))
            {
                // Doors without Snakes: housingAtStart on every element, no path key (Module 17).
                var elementsWithoutPath = WithoutPath(dto.elements);
                if (hasLocks)
                {
                    var withoutPath = new LevelWithoutPathDto
                    {
                        formatVersion = dto.formatVersion,
                        id = dto.id,
                        name = dto.name,
                        palette = dto.palette,
                        board = dto.board,
                        queue = WithoutTube(dto.queue),
                        trayCount = dto.trayCount,
                        slotCount = dto.slotCount,
                        elements = elementsWithoutPath
                    };
                    return JsonUtility.ToJson(withoutPath, true);
                }

                var withoutLockedOrPath = new LevelWithoutLockedOrPathDto
                {
                    formatVersion = dto.formatVersion,
                    id = dto.id,
                    name = dto.name,
                    palette = dto.palette,
                    board = dto.board,
                    queue = WithoutLocked(dto.queue),
                    trayCount = dto.trayCount,
                    slotCount = dto.slotCount,
                    elements = elementsWithoutPath
                };
                return JsonUtility.ToJson(withoutLockedOrPath, true);
            }

            if (hasElements && !hasSnakes)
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
                        queue = WithoutTube(dto.queue),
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
                var withoutSurprise = new LevelWithoutSurpriseDto
                {
                    formatVersion = dto.formatVersion,
                    id = dto.id,
                    name = dto.name,
                    palette = dto.palette,
                    board = dto.board,
                    queue = WithoutTube(dto.queue),
                    trayCount = dto.trayCount,
                    slotCount = dto.slotCount,
                    elements = WithoutStages(dto.elements)
                };
                return JsonUtility.ToJson(withoutSurprise, true);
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
                    queue = WithoutTube(dto.queue),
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
                    elements = WithoutStages(dto.elements)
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

        private static bool HasTubes(QueueDto queue)
        {
            if (queue?.cells == null)
            {
                return false;
            }

            foreach (var cell in queue.cells)
            {
                if (cell?.tube != null && cell.tube.Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasHammers(QueueDto queue)
        {
            if (queue?.cells == null)
            {
                return false;
            }

            foreach (var cell in queue.cells)
            {
                if (cell != null && cell.hammer)
                {
                    return true;
                }
            }

            return false;
        }

        // L4: true when a Tube member after the first is hidden, Locked or a Hammer.
        private static bool HasTubeMemberFlags(QueueDto queue)
        {
            if (queue?.cells == null)
            {
                return false;
            }

            foreach (var cell in queue.cells)
            {
                if (cell?.tube == null)
                {
                    continue;
                }

                for (var k = 1; k < cell.tube.Length; k++)
                {
                    var member = cell.tube[k];
                    if (member != null && (member.hidden || member.locked || member.hammer))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Tube members as written by every level without member flags: color and ammo only.
        private static TubeMemberWithoutFlagsDto[] WithoutFlags(TubeMemberDto[] tube)
        {
            if (tube == null)
            {
                return null;
            }

            var result = new TubeMemberWithoutFlagsDto[tube.Length];
            for (var k = 0; k < result.Length; k++)
            {
                var member = tube[k];
                result[k] = member == null ? null : new TubeMemberWithoutFlagsDto { color = member.color, ammo = member.ammo };
            }

            return result;
        }

        private static QueueFullDto Full(QueueDto queue)
        {
            if (queue == null)
            {
                return null;
            }

            QueueCellFullDto[] cells = null;
            if (queue.cells != null)
            {
                cells = new QueueCellFullDto[queue.cells.Length];
                for (var i = 0; i < cells.Length; i++)
                {
                    var cell = queue.cells[i];
                    cells[i] = cell == null
                        ? null
                        : new QueueCellFullDto
                        {
                            column = cell.column,
                            row = cell.row,
                            color = cell.color,
                            ammo = cell.ammo,
                            hidden = cell.hidden,
                            linkId = cell.linkId,
                            locked = cell.locked,
                            tube = WithoutFlags(cell.tube),
                            hammer = cell.hammer
                        };
                }
            }

            return new QueueFullDto { columnCount = queue.columnCount, cells = cells };
        }

        private static QueueWithoutHammerDto WithoutHammer(QueueDto queue)
        {
            if (queue == null)
            {
                return null;
            }

            QueueCellWithoutHammerDto[] cells = null;
            if (queue.cells != null)
            {
                cells = new QueueCellWithoutHammerDto[queue.cells.Length];
                for (var i = 0; i < cells.Length; i++)
                {
                    var cell = queue.cells[i];
                    cells[i] = cell == null
                        ? null
                        : new QueueCellWithoutHammerDto
                        {
                            column = cell.column,
                            row = cell.row,
                            color = cell.color,
                            ammo = cell.ammo,
                            hidden = cell.hidden,
                            linkId = cell.linkId,
                            locked = cell.locked,
                            tube = WithoutFlags(cell.tube)
                        };
                }
            }

            return new QueueWithoutHammerDto { columnCount = queue.columnCount, cells = cells };
        }

        private static QueueWithoutTubeDto WithoutTube(QueueDto queue)
        {
            if (queue == null)
            {
                return null;
            }

            QueueCellWithoutTubeDto[] cells = null;
            if (queue.cells != null)
            {
                cells = new QueueCellWithoutTubeDto[queue.cells.Length];
                for (var i = 0; i < cells.Length; i++)
                {
                    var cell = queue.cells[i];
                    cells[i] = cell == null
                        ? null
                        : new QueueCellWithoutTubeDto
                        {
                            column = cell.column,
                            row = cell.row,
                            color = cell.color,
                            ammo = cell.ammo,
                            hidden = cell.hidden,
                            linkId = cell.linkId,
                            locked = cell.locked
                        };
                }
            }

            return new QueueWithoutTubeDto { columnCount = queue.columnCount, cells = cells };
        }

        private static bool HasType(ElementDto[] elements, string typeName)
        {
            foreach (var element in elements)
            {
                if (element != null && element.type == typeName)
                {
                    return true;
                }
            }

            return false;
        }

        // True when a Pipe carries a stage list; LevelMapper writes one only for a chain (D47).
        private static bool HasChains(ElementDto[] elements)
        {
            if (elements == null)
            {
                return false;
            }

            foreach (var element in elements)
            {
                if (element != null && element.type == LevelMapper.PipeTypeName && element.stages != null && element.stages.Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static ElementWithoutStagesDto[] WithoutStages(ElementDto[] elements)
        {
            var result = new ElementWithoutStagesDto[elements.Length];
            for (var i = 0; i < result.Length; i++)
            {
                var element = elements[i];
                result[i] = element == null
                    ? null
                    : new ElementWithoutStagesDto
                    {
                        type = element.type,
                        color = element.color,
                        x = element.x,
                        y = element.y,
                        width = element.width,
                        height = element.height,
                        hitCount = element.hitCount,
                        housingAtStart = element.housingAtStart,
                        path = element.path
                    };
            }

            return result;
        }

        private static ElementWithoutPathDto[] WithoutPath(ElementDto[] elements)
        {
            var result = new ElementWithoutPathDto[elements.Length];
            for (var i = 0; i < result.Length; i++)
            {
                var element = elements[i];
                result[i] = element == null
                    ? null
                    : new ElementWithoutPathDto
                    {
                        type = element.type,
                        color = element.color,
                        x = element.x,
                        y = element.y,
                        width = element.width,
                        height = element.height,
                        hitCount = element.hitCount,
                        housingAtStart = element.housingAtStart
                    };
            }

            return result;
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
            public QueueWithoutTubeDto queue;
            public int trayCount;
            public int slotCount;
        }

        /// <summary>
        /// <see cref="LevelDto"/> without its surprise field, which Write adds by
        /// splicing; used only for writing.
        /// </summary>
        [Serializable]
        internal sealed class LevelWithoutSurpriseDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueWithoutTubeDto queue;
            public int trayCount;
            public int slotCount;
            public ElementWithoutStagesDto[] elements;
        }

        /// <summary>The surprise field alone; Write splices its body into the level text.</summary>
        [Serializable]
        internal sealed class SurpriseOnlyDto
        {
            public SurpriseCellDto[] surprise;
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
            public ElementWithoutStagesDto[] elements;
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
            public QueueWithoutTubeDto queue;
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

        /// <summary><see cref="LevelDto"/> whose elements have no path field; used only for writing.</summary>
        [Serializable]
        internal sealed class LevelWithoutPathDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueWithoutTubeDto queue;
            public int trayCount;
            public int slotCount;
            public ElementWithoutPathDto[] elements;
        }

        /// <summary><see cref="LevelDto"/> without locked fields and without path fields; used only for writing.</summary>
        [Serializable]
        internal sealed class LevelWithoutLockedOrPathDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueWithoutLockedDto queue;
            public int trayCount;
            public int slotCount;
            public ElementWithoutPathDto[] elements;
        }

        /// <summary><see cref="ElementDto"/> without its stages field.</summary>
        [Serializable]
        internal sealed class ElementWithoutStagesDto
        {
            public string type;
            public int color;
            public int x;
            public int y;
            public int width;
            public int height;
            public int hitCount;
            public bool housingAtStart;
            public PathCellDto[] path;
        }

        /// <summary><see cref="ElementDto"/> without its stages and path fields.</summary>
        [Serializable]
        internal sealed class ElementWithoutPathDto
        {
            public string type;
            public int color;
            public int x;
            public int y;
            public int width;
            public int height;
            public int hitCount;
            public bool housingAtStart;
        }

        /// <summary><see cref="ElementDto"/> without its housingAtStart, path and stages fields.</summary>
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

        /// <summary>
        /// <see cref="LevelDto"/> without its surprise field and with the full
        /// queue shape and every element field but stages; written for every
        /// level with a Tube and no Pipe chain.
        /// </summary>
        [Serializable]
        internal sealed class LevelWithTubeDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueWithoutHammerDto queue;
            public int trayCount;
            public int slotCount;
            public ElementWithoutStagesDto[] elements;
        }

        /// <summary>
        /// <see cref="LevelDto"/> without its surprise field and with the full
        /// queue and element shapes, stages included; written for every level
        /// with a Pipe chain (Module 20).
        /// </summary>
        [Serializable]
        internal sealed class LevelWithStagesDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueWithoutHammerDto queue;
            public int trayCount;
            public int slotCount;
            public ElementDto[] elements;
        }

        /// <summary>
        /// <see cref="LevelDto"/> without its surprise field and with every queue
        /// and element key, Tube members without their flags; written for every
        /// level with a Plank or a Hammer (Module 25).
        /// </summary>
        [Serializable]
        internal sealed class LevelFullDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueFullDto queue;
            public int trayCount;
            public int slotCount;
            public ElementDto[] elements;
        }

        /// <summary>
        /// <see cref="LevelDto"/> without its surprise field, with every queue
        /// and element key and the flags on every Tube member; written only for a
        /// level where a Tube member after the first is hidden, Locked or a Hammer
        /// (Module 29, L4), which is always invalid.
        /// </summary>
        [Serializable]
        internal sealed class LevelFullWithTubeFlagsDto
        {
            public int formatVersion;
            public string id;
            public string name;
            public PaletteEntryDto[] palette;
            public BoardDto board;
            public QueueDto queue;
            public int trayCount;
            public int slotCount;
            public ElementDto[] elements;
        }

        /// <summary><see cref="QueueDto"/> with cells whose Tube members have no flags.</summary>
        [Serializable]
        internal sealed class QueueFullDto
        {
            public int columnCount;
            public QueueCellFullDto[] cells;
        }

        /// <summary><see cref="QueueCellDto"/> with every key, its Tube members without flags.</summary>
        [Serializable]
        internal sealed class QueueCellFullDto
        {
            public int column;
            public int row;
            public int color;
            public int ammo;
            public bool hidden;
            public int linkId;
            public bool locked;
            public TubeMemberWithoutFlagsDto[] tube;
            public bool hammer;
        }

        /// <summary><see cref="TubeMemberDto"/> without its hidden, locked and hammer fields.</summary>
        [Serializable]
        internal sealed class TubeMemberWithoutFlagsDto
        {
            public int color;
            public int ammo;
        }

        /// <summary><see cref="QueueDto"/> with cells that have no hammer field.</summary>
        [Serializable]
        internal sealed class QueueWithoutHammerDto
        {
            public int columnCount;
            public QueueCellWithoutHammerDto[] cells;
        }

        /// <summary><see cref="QueueCellDto"/> without its hammer field; used by Tube and chain levels (Modules 18, 20).</summary>
        [Serializable]
        internal sealed class QueueCellWithoutHammerDto
        {
            public int column;
            public int row;
            public int color;
            public int ammo;
            public bool hidden;
            public int linkId;
            public bool locked;
            public TubeMemberWithoutFlagsDto[] tube;
        }

        /// <summary><see cref="QueueDto"/> with cells that have no tube field.</summary>
        [Serializable]
        internal sealed class QueueWithoutTubeDto
        {
            public int columnCount;
            public QueueCellWithoutTubeDto[] cells;
        }

        /// <summary><see cref="QueueCellDto"/> without its tube field.</summary>
        [Serializable]
        internal sealed class QueueCellWithoutTubeDto
        {
            public int column;
            public int row;
            public int color;
            public int ammo;
            public bool hidden;
            public int linkId;
            public bool locked;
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
