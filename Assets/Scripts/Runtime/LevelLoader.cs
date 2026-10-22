using System;
using System.IO;
using System.Text;
using LoopBlast.Core;
using LoopBlast.Serialization;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Loads a level file from Resources/Levels and returns it only when it passes
    /// LevelValidator, so the runtime never starts a level the simulation would
    /// reject.
    /// </summary>
    public static class LevelLoader
    {
        /// <summary>Resources folder that holds the level files.</summary>
        public const string LevelsFolder = "Levels/";

        /// <summary>
        /// Loads, parses and validates level <paramref name="levelName"/> (e.g.
        /// "level_001"). Throws FileNotFoundException naming the level when it does
        /// not exist, FormatException or ArgumentException when it is malformed, and
        /// InvalidOperationException listing the validator codes when it is invalid.
        /// </summary>
        public static LevelData Load(string levelName)
        {
            if (string.IsNullOrWhiteSpace(levelName))
            {
                throw new ArgumentException("Level name is empty.", nameof(levelName));
            }

            var asset = Resources.Load<TextAsset>(LevelsFolder + levelName);
            if (asset == null)
            {
                throw new FileNotFoundException(
                    $"Level '{levelName}' was not found at Resources/{LevelsFolder}{levelName}.json.", levelName);
            }

            var level = LevelMapper.ToModel(LevelJson.Read(asset.text));
            var errors = LevelValidator.Validate(level);
            if (errors.Count > 0)
            {
                var message = new StringBuilder($"Level '{levelName}' is invalid:");
                for (var i = 0; i < errors.Count; i++)
                {
                    message.Append("\n- ").Append(errors[i]);
                }

                throw new InvalidOperationException(message.ToString());
            }

            return level;
        }
    }
}
