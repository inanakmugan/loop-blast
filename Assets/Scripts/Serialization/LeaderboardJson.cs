using System;
using LoopBlast.Meta;
using UnityEngine;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// Reads the leaderboard data file into <see cref="LeaderboardSettings"/> (Module 36). Text that is not the
    /// file (empty, not JSON, another format) throws <see cref="FormatException"/>; whether the content makes sense
    /// for the campaign is <see cref="LeaderboardSettings.Validate"/>'s job.
    /// </summary>
    public static class LeaderboardJson
    {
        /// <summary>The format this build reads.</summary>
        public const int FormatVersion = 1;

        /// <summary>The file under Resources, without extension.</summary>
        public const string ResourcePath = "Leaderboard/leaderboard";

        /// <summary>The settings in <paramref name="json"/>; throws <see cref="FormatException"/> on text that is not the file.</summary>
        public static LeaderboardSettings Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("The leaderboard file is empty.");
            }

            var dto = JsonUtility.FromJson<LeaderboardDto>(json);
            if (dto == null)
            {
                throw new FormatException("The leaderboard file is not a JSON object.");
            }

            if (dto.formatVersion != FormatVersion)
            {
                throw new FormatException($"Leaderboard file format {dto.formatVersion} is not readable by this build (format {FormatVersion}).");
            }

            return new LeaderboardSettings(dto.seed, dto.playerCount, dto.minLevels, dto.maxLevels, dto.firstWords ?? new string[0],
                dto.secondWords ?? new string[0], dto.playerName);
        }
    }
}
