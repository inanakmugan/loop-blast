using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LoopBlast.EditorTools.Testing
{
    /// <summary>
    /// The two files of Loop Blast > Dev > Run Tests And Save Results (Module 41 review tooling): tests.txt and
    /// tests_previous.txt in &lt;project&gt;/Claude outputs. Before a run, tests.txt is renamed to tests_previous.txt
    /// (an older one replaced). The guard: only those two names directly inside the given folder are ever written,
    /// moved or deleted; a relative folder, a ".." segment or a folder that is a link is refused. Plain System.IO.
    /// </summary>
    public static class TestResultsFile
    {
        /// <summary>The results of the latest run.</summary>
        public const string LatestName = "tests.txt";

        /// <summary>The results of the run before.</summary>
        public const string PreviousName = "tests_previous.txt";

        private const string ParentSegment = "..";

        /// <summary>Whether <paramref name="folder"/> is one this tool may write in: rooted, no "..", not a link.</summary>
        public static bool IsAllowedFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Path.IsPathRooted(folder))
            {
                return false;
            }

            foreach (var segment in folder.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            {
                if (segment == ParentSegment)
                {
                    return false;
                }
            }

            return !Directory.Exists(folder) || (new DirectoryInfo(folder).Attributes & FileAttributes.ReparsePoint) == 0;
        }

        /// <summary>
        /// Renames tests.txt to tests_previous.txt in <paramref name="folder"/> (created when missing), replacing an
        /// older tests_previous.txt; nothing to do without a tests.txt. False with the reason when refused or failed.
        /// </summary>
        public static bool TryRotate(string folder, out string error)
        {
            if (!IsAllowedFolder(folder))
            {
                error = $"Refused to touch files in {folder}: the folder must be a full path without \"..\" and not a link.";
                return false;
            }

            try
            {
                Directory.CreateDirectory(folder);
                var latest = Path.Combine(folder, LatestName);
                var previous = Path.Combine(folder, PreviousName);
                if (File.Exists(latest))
                {
                    if (File.Exists(previous))
                    {
                        File.Delete(previous);
                    }

                    File.Move(latest, previous);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                error = $"Could not rename {LatestName} in {folder}: {exception.Message}";
                return false;
            }

            error = null;
            return true;
        }

        /// <summary>Writes <paramref name="lines"/> as tests.txt in <paramref name="folder"/>; false with the reason when refused or failed.</summary>
        public static bool TryWrite(string folder, IReadOnlyList<string> lines, out string error)
        {
            if (!IsAllowedFolder(folder))
            {
                error = $"Refused to write in {folder}: the folder must be a full path without \"..\" and not a link.";
                return false;
            }

            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllLines(Path.Combine(folder, LatestName), lines, new UTF8Encoding(false));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                error = $"Could not write {LatestName} in {folder}: {exception.Message}";
                return false;
            }

            error = null;
            return true;
        }
    }
}
