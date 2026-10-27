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
        /// always writes array fields, so a level without elements is written
        /// through <see cref="LevelWithoutElementsDto"/> and its file has no
        /// "elements" key, byte-identical to files written before elements existed.
        /// </summary>
        public static string Write(LevelDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            if (dto.elements != null && dto.elements.Length > 0)
            {
                return JsonUtility.ToJson(dto, true);
            }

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
    }
}
