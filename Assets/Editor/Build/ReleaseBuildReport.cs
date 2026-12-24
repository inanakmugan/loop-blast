using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using LoopBlast.Runtime;

namespace LoopBlast.EditorTools.Release
{
    /// <summary>One file of the build folder: its size on disk and, for a compressed file, its decompressed size.</summary>
    public readonly struct BuildFileSize
    {
        /// <summary>Creates an entry; <paramref name="uncompressedBytes"/> is <see cref="BuildFileSize.Unknown"/> when it could not be read.</summary>
        public BuildFileSize(string path, long onDiskBytes, bool isCompressed, long uncompressedBytes)
        {
            Path = path;
            OnDiskBytes = onDiskBytes;
            IsCompressed = isCompressed;
            UncompressedBytes = isCompressed ? uncompressedBytes : onDiskBytes;
        }

        /// <summary>The decompressed size of a compressed file that could not be decompressed.</summary>
        public const long Unknown = -1;

        /// <summary>Path relative to the build folder, with forward slashes.</summary>
        public string Path { get; }

        /// <summary>Bytes on disk: what a browser downloads.</summary>
        public long OnDiskBytes { get; }

        /// <summary>Whether the file is Brotli or gzip compressed (.br, .gz).</summary>
        public bool IsCompressed { get; }

        /// <summary>Bytes after decompression; equal to <see cref="OnDiskBytes"/> for a plain file.</summary>
        public long UncompressedBytes { get; }
    }

    /// <summary>A count and a byte total of packed assets.</summary>
    public readonly struct PackedTotal
    {
        /// <summary>Creates a total.</summary>
        public PackedTotal(int count, long bytes)
        {
            Count = count;
            Bytes = bytes;
        }

        /// <summary>Number of assets.</summary>
        public int Count { get; }

        /// <summary>Their packed bytes.</summary>
        public long Bytes { get; }

        /// <summary>This total with one more asset of <paramref name="bytes"/>.</summary>
        public PackedTotal Plus(long bytes) => new PackedTotal(Count + 1, Bytes + bytes);
    }

    /// <summary>Everything the release build report states (Module 50), gathered by the build command.</summary>
    public sealed class ReleaseBuildFacts
    {
        /// <summary>
        /// Creates the facts of one build. <paramref name="assetBytes"/> is every packed asset's size by path (null: none
        /// known); <paramref name="missingClasses"/> is null when the engine classes could not be checked.
        /// </summary>
        public ReleaseBuildFacts(DateTime builtAtLocal, string unityVersion, string bundleVersion, string result, int errors, int warnings,
            TimeSpan duration, string settingsSummary, IReadOnlyList<BuildFileSize> files, PackedTotal resources, PackedTotal textMeshProResources,
            PackedTotal devLevels, IReadOnlyDictionary<string, long> assetBytes = null, IReadOnlyList<CodeMadeClass> missingClasses = null)
        {
            AssetBytes = assetBytes ?? new Dictionary<string, long>();
            MissingClasses = missingClasses;
            BuiltAtLocal = builtAtLocal;
            UnityVersion = unityVersion;
            BundleVersion = bundleVersion;
            Result = result;
            Errors = errors;
            Warnings = warnings;
            Duration = duration;
            SettingsSummary = settingsSummary;
            Files = files ?? throw new ArgumentNullException(nameof(files));
            Resources = resources;
            TextMeshProResources = textMeshProResources;
            DevLevels = devLevels;
        }

        /// <summary>When the build ended, local time.</summary>
        public DateTime BuiltAtLocal { get; }

        /// <summary>The Editor version that made it.</summary>
        public string UnityVersion { get; }

        /// <summary>PlayerSettings.bundleVersion: the version Settings shows.</summary>
        public string BundleVersion { get; }

        /// <summary>The build result (Succeeded, Failed, Cancelled...).</summary>
        public string Result { get; }

        /// <summary>Errors the build reported.</summary>
        public int Errors { get; }

        /// <summary>Warnings the build reported.</summary>
        public int Warnings { get; }

        /// <summary>How long the build took.</summary>
        public TimeSpan Duration { get; }

        /// <summary>The release settings, one line.</summary>
        public string SettingsSummary { get; }

        /// <summary>Every file of the build folder.</summary>
        public IReadOnlyList<BuildFileSize> Files { get; }

        /// <summary>Assets packed from any Resources folder.</summary>
        public PackedTotal Resources { get; }

        /// <summary>The part of <see cref="Resources"/> from TextMesh Pro's Resources folder.</summary>
        public PackedTotal TextMeshProResources { get; }

        /// <summary>The part of <see cref="Resources"/> that is development levels (shipped, unreachable in a release build).</summary>
        public PackedTotal DevLevels { get; }

        /// <summary>Every packed asset's size in the data, by path (Module 54).</summary>
        public IReadOnlyDictionary<string, long> AssetBytes { get; }

        /// <summary>Engine classes the game makes in code that the build left out (Module 54); null when not checked.</summary>
        public IReadOnlyList<CodeMadeClass> MissingClasses { get; }
    }

    /// <summary>
    /// The text of Builds/WebGL-Release-report.txt (Module 50) and the file sizes it needs. Format is pure, so the
    /// report's wording is tested without a build.
    /// </summary>
    public static class ReleaseBuildReport
    {
        /// <summary>Extension of a Brotli-compressed build file.</summary>
        public const string BrotliExtension = ".br";

        /// <summary>Extension of a gzip-compressed build file.</summary>
        public const string GzipExtension = ".gz";

        /// <summary>Marks the data file among the build files (name.data, name.data.br...).</summary>
        public const string DataMarker = ".data";

        /// <summary>A path segment every Resources folder has.</summary>
        public const string ResourcesSegment = "/Resources/";

        /// <summary>TextMesh Pro's Resources folder.</summary>
        public const string TextMeshProResourcesFolder = "Assets/TextMesh Pro/Resources/";

        /// <summary>The level files' folder.</summary>
        public const string LevelsFolder = "Assets/Resources/" + LevelLoader.LevelsFolder;

        /// <summary>The first line of a WebGL Test report (Module 50 device fixes): the test build is never the public one.</summary>
        public const string TestBuildWarning = "TEST BUILD FOR DEVICE TESTING ONLY. Never upload this as the public build.";

        /// <summary>How many of the largest assets the report lists (Module 54).</summary>
        public const int LargestAssetCount = 30;

        private const string Title = "Loop Blast WebGL release build";
        private const string TestTitle = "Loop Blast WebGL test build (no LTO)";
        private const double BytesPerMegabyte = 1024d * 1024d;
        private const string Indent = "  ";

        // Stream.CopyTo's default buffer size; only the count of bytes is kept.
        private const int ReadBufferBytes = 81920;

        /// <summary>Whether <paramref name="assetPath"/> is in a Resources folder (always packed into the data).</summary>
        public static bool IsResource(string assetPath) =>
            assetPath != null && assetPath.Replace('\\', '/').IndexOf(ResourcesSegment, StringComparison.Ordinal) >= 0;

        /// <summary>Whether <paramref name="assetPath"/> is in TextMesh Pro's Resources folder.</summary>
        public static bool IsTextMeshProResource(string assetPath) =>
            assetPath != null && assetPath.Replace('\\', '/').StartsWith(TextMeshProResourcesFolder, StringComparison.Ordinal);

        /// <summary>Whether <paramref name="assetPath"/> is a development level file (Resources/Levels/dev_...).</summary>
        public static bool IsDevLevel(string assetPath) =>
            assetPath != null && assetPath.Replace('\\', '/').StartsWith(LevelsFolder + RuntimeLevelCatalog.DevPrefix, StringComparison.Ordinal);

        /// <summary>The release report text.</summary>
        public static string Format(ReleaseBuildFacts facts) => Format(facts, false);

        /// <summary>
        /// The report text; a test build's (Module 50 device fixes) starts with <see cref="TestBuildWarning"/> and has its
        /// own title.
        /// </summary>
        public static string Format(ReleaseBuildFacts facts, bool isTestBuild)
        {
            if (facts == null)
            {
                throw new ArgumentNullException(nameof(facts));
            }

            var text = new StringBuilder();
            if (isTestBuild)
            {
                text.AppendLine(TestBuildWarning);
            }

            text.AppendLine(isTestBuild ? TestTitle : Title);
            text.Append("Built ").Append(facts.BuiltAtLocal.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
                .Append(", Unity ").Append(facts.UnityVersion).Append(", version ").AppendLine(facts.BundleVersion);
            text.Append("Result ").Append(facts.Result).Append(", ").Append(facts.Errors.ToString(CultureInfo.InvariantCulture)).Append(" errors, ")
                .Append(facts.Warnings.ToString(CultureInfo.InvariantCulture)).Append(" warnings, ").AppendLine(Duration(facts.Duration));
            text.Append("Settings: ").AppendLine(facts.SettingsSummary);

            text.AppendLine("Files (on disk / uncompressed):");
            long download = 0;
            long uncompressed = 0;
            var isUncompressedKnown = true;
            long dataBytes = BuildFileSize.Unknown;
            foreach (var file in facts.Files)
            {
                download += file.OnDiskBytes;
                if (file.UncompressedBytes == BuildFileSize.Unknown)
                {
                    isUncompressedKnown = false;
                }
                else
                {
                    uncompressed += file.UncompressedBytes;
                }

                if (Path.GetFileName(file.Path).IndexOf(DataMarker, StringComparison.Ordinal) >= 0)
                {
                    dataBytes = file.UncompressedBytes;
                }

                text.Append(Indent).Append(file.Path).Append(' ').Append(Megabytes(file.OnDiskBytes));
                if (file.IsCompressed)
                {
                    text.Append(" / ").Append(Megabytes(file.UncompressedBytes));
                }

                text.AppendLine();
            }

            text.Append("Download total (on disk): ").Append(Megabytes(download)).Append("; uncompressed total: ")
                .AppendLine(isUncompressedKnown ? Megabytes(uncompressed) : "unknown");
            text.Append("Data size (uncompressed): ").AppendLine(Megabytes(dataBytes));
            text.Append("Resources in the data: ").Append(Total(facts.Resources)).Append("; TextMesh Pro Resources ")
                .Append(Total(facts.TextMeshProResources)).Append("; dev levels ").Append(Total(facts.DevLevels))
                .AppendLine(" (shipped, unreachable in a release build)");
            AppendClasses(text, facts.MissingClasses);
            AppendLargestAssets(text, facts.AssetBytes);
            return text.ToString();
        }

        // A class left out would only fail in the player, when the code first makes one.
        private static void AppendClasses(StringBuilder text, IReadOnlyList<CodeMadeClass> missing)
        {
            if (missing == null)
            {
                text.AppendLine("Engine classes the code makes: not checked (no class list from this build)");
                return;
            }

            if (missing.Count == 0)
            {
                text.AppendLine("Engine classes the code makes: all in the build");
                return;
            }

            foreach (var entry in missing)
            {
                text.Append("WARNING: the build left out ").Append(entry.ClassName).Append(" (module ").Append(entry.Module).Append("), which ")
                    .Append(entry.MadeBy).AppendLine(" makes. Do not upload this build.");
            }
        }

        private static void AppendLargestAssets(StringBuilder text, IReadOnlyDictionary<string, long> assetBytes)
        {
            var assets = new List<KeyValuePair<string, long>>(assetBytes);
            assets.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
            var count = Math.Min(assets.Count, LargestAssetCount);
            text.Append("Largest assets in the data (uncompressed), ").Append(count.ToString(CultureInfo.InvariantCulture)).Append(" of ")
                .Append(assets.Count.ToString(CultureInfo.InvariantCulture)).AppendLine(":");
            for (var i = 0; i < count; i++)
            {
                text.Append(Indent).Append(assets[i].Key).Append(' ').AppendLine(Megabytes(assets[i].Value));
            }
        }

        /// <summary>
        /// Every file under <paramref name="folder"/>, sorted by path, with the decompressed size of each .br and .gz
        /// file (read in memory, nothing written); <see cref="BuildFileSize.Unknown"/> when one cannot be decompressed.
        /// </summary>
        public static IReadOnlyList<BuildFileSize> ReadFolder(string folder)
        {
            var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            var sizes = new List<BuildFileSize>(files.Length);
            foreach (var file in files)
            {
                var relative = file.Substring(folder.Length).TrimStart('/', '\\').Replace('\\', '/');
                var onDisk = new FileInfo(file).Length;
                var isBrotli = file.EndsWith(BrotliExtension, StringComparison.Ordinal);
                var isGzip = file.EndsWith(GzipExtension, StringComparison.Ordinal);
                var isCompressed = isBrotli || isGzip;
                sizes.Add(new BuildFileSize(relative, onDisk, isCompressed, isCompressed ? DecompressedLength(file, isBrotli) : onDisk));
            }

            return sizes;
        }

        private static long DecompressedLength(string file, bool isBrotli)
        {
            try
            {
                using (var input = File.OpenRead(file))
                using (var stream = isBrotli ? (Stream)new BrotliStream(input, CompressionMode.Decompress) : new GZipStream(input, CompressionMode.Decompress))
                {
                    var buffer = new byte[ReadBufferBytes];
                    long total = 0;
                    int read;
                    while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        total += read;
                    }

                    // A file that is not really compressed can decode to nothing without an exception.
                    return total == 0 && input.Length > 0 ? BuildFileSize.Unknown : total;
                }
            }
            catch (Exception exception) when (exception is IOException || exception is InvalidDataException || exception is InvalidOperationException
                || exception is DllNotFoundException || exception is EntryPointNotFoundException || exception is NotSupportedException)
            {
                // The report says "unknown" rather than failing a build that succeeded.
                return BuildFileSize.Unknown;
            }
        }

        private static string Megabytes(long bytes) =>
            bytes == BuildFileSize.Unknown ? "unknown" : (bytes / BytesPerMegabyte).ToString("0.00", CultureInfo.InvariantCulture) + " MB";

        private static string Total(PackedTotal total) => total.Count.ToString(CultureInfo.InvariantCulture) + " assets, " + Megabytes(total.Bytes);

        private static string Duration(TimeSpan duration) =>
            ((int)duration.TotalMinutes).ToString(CultureInfo.InvariantCulture) + " min " + duration.Seconds.ToString(CultureInfo.InvariantCulture) + " s";
    }
}
