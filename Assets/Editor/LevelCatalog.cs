using System;
using System.Collections.Generic;
using System.IO;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Lists the level files the dev tools offer, so the Play Level window and
    /// the batch commands always agree on what "every level" means.
    /// </summary>
    public static class LevelCatalog
    {
        /// <summary>Project-relative folder that holds the level JSON files.</summary>
        public const string DefaultFolder = "Assets/Resources/Levels";

        private const string LevelExtension = ".json";

        /// <summary>
        /// Level names (file name without extension) of the <c>.json</c> files
        /// directly in <paramref name="folder"/>, sorted ordinally. Other files,
        /// including <c>.meta</c>, are ignored. A missing folder yields an empty
        /// list rather than an exception, so a fresh clone still opens the tools.
        /// </summary>
        public static IReadOnlyList<string> List(string folder)
        {
            if (!Directory.Exists(folder))
            {
                return Array.Empty<string>();
            }

            var names = new List<string>();
            foreach (var path in Directory.GetFiles(folder))
            {
                if (string.Equals(Path.GetExtension(path), LevelExtension, StringComparison.OrdinalIgnoreCase))
                {
                    names.Add(Path.GetFileNameWithoutExtension(path));
                }
            }

            names.Sort(StringComparer.Ordinal);
            return names.AsReadOnly();
        }

        /// <summary>Path of level <paramref name="name"/> inside <paramref name="folder"/>.</summary>
        public static string PathOf(string folder, string name) => Path.Combine(folder, name + LevelExtension);
    }
}
