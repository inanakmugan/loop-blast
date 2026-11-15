using System;
using System.IO;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// Where the batch command writes: Claude outputs/image-levels/&lt;source
    /// folder name&gt;/ under the project root, never anywhere under Assets (so
    /// never into Assets/Resources/Levels). Path arithmetic only; no file access.
    /// </summary>
    public static class OutputPaths
    {
        /// <summary>The output root relative to the project root.</summary>
        public const string OutputRoot = "Claude outputs/image-levels";

        /// <summary>Folder of the level files inside a run folder.</summary>
        public const string LevelsFolder = "levels";

        /// <summary>Folder of the pictures inside a run folder.</summary>
        public const string ImagesFolder = "images";

        /// <summary>The report's file name.</summary>
        public const string ReportFile = "REPORT.md";

        /// <summary>Suffix of a source thumbnail: "&lt;id&gt;_source.png".</summary>
        public const string SourceSuffix = "_source.png";

        /// <summary>Suffix of a Board picture: "&lt;id&gt;_board.png".</summary>
        public const string BoardSuffix = "_board.png";

        private const string AssetsFolder = "Assets";

        /// <summary>The run folder for <paramref name="sourceFolder"/>: the output root plus the source folder's own name.</summary>
        public static string RunFolder(string projectRoot, string sourceFolder)
        {
            if (string.IsNullOrEmpty(projectRoot) || string.IsNullOrEmpty(sourceFolder))
            {
                throw new ArgumentException("Project root and source folder are needed.");
            }

            var name = Path.GetFileName(Path.GetFullPath(sourceFolder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrEmpty(name))
            {
                name = "images";
            }

            return Path.GetFullPath(Path.Combine(projectRoot, OutputRoot, name));
        }

        /// <summary>True when <paramref name="path"/> is outside the project's Assets folder.</summary>
        public static bool IsSafeOutput(string projectRoot, string path)
        {
            if (string.IsNullOrEmpty(projectRoot) || string.IsNullOrEmpty(path))
            {
                return false;
            }

            var assets = Normalize(Path.Combine(projectRoot, AssetsFolder));
            var full = Normalize(path);
            return !(full.Equals(assets, StringComparison.OrdinalIgnoreCase)
                || full.StartsWith(assets + "/", StringComparison.OrdinalIgnoreCase));
        }

        private static string Normalize(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');
    }
}
