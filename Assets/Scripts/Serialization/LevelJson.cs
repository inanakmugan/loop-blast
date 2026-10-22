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

        /// <summary>Serializes <paramref name="dto"/> as pretty-printed JSON.</summary>
        public static string Write(LevelDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            return JsonUtility.ToJson(dto, true);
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
    }
}
