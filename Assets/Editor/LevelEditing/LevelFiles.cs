using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LoopBlast.Core;
using LoopBlast.Serialization;
using UnityEditor;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Loads level files into drafts and saves drafts as level files. A save
    /// keeps the line endings and final-newline state of the file it overwrites,
    /// so loading and saving an unedited level leaves its bytes unchanged; new
    /// files get LF and a final newline. The only class of the level editor core
    /// that calls UnityEditor, and only to import the written file.
    /// </summary>
    public static class LevelFiles
    {
        private const string LineFeed = "\n";
        private const string CrLf = "\r\n";
        private const string AssetsRoot = "Assets/";

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>Loads level <paramref name="name"/> from <see cref="LevelCatalog.DefaultFolder"/>.</summary>
        public static LoadResult Load(string name) => Load(LevelCatalog.DefaultFolder, name);

        /// <summary>
        /// Loads <paramref name="folder"/>/<paramref name="name"/>.json into a draft
        /// without validating it. A missing, unreadable or malformed file is an
        /// error message, never an exception.
        /// </summary>
        public static LoadResult Load(string folder, string name)
        {
            var path = LevelCatalog.PathOf(folder, name);
            try
            {
                var level = LevelMapper.ToModel(LevelJson.Read(File.ReadAllText(path)));
                return LoadResult.Success(LevelDraft.FromLevel(level));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is FormatException || exception is ArgumentException)
            {
                return LoadResult.Failure($"Could not load '{path}': {exception.Message}");
            }
        }

        /// <summary>Saves <paramref name="draft"/> to <see cref="LevelCatalog.DefaultFolder"/>.</summary>
        public static SaveResult Save(LevelDraft draft) => Save(LevelCatalog.DefaultFolder, draft);

        /// <summary>
        /// Writes <paramref name="draft"/> as <paramref name="folder"/>/&lt;id&gt;.json.
        /// Structural problems block the save and are listed; validator errors do
        /// not block it and are returned so the caller can warn. An unchanged file
        /// is not rewritten. Files under Assets/ are imported afterwards.
        /// </summary>
        public static SaveResult Save(string folder, LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var build = draft.TryBuild();
            if (!build.Succeeded)
            {
                return SaveResult.Blocked(build.Problems);
            }

            var validation = LevelValidator.Validate(build.Level);
            var path = LevelCatalog.PathOf(folder, build.Level.Id).Replace('\\', '/');
            try
            {
                var existing = File.Exists(path) ? File.ReadAllText(path) : null;
                var text = Format(LevelJson.Write(LevelMapper.ToDto(build.Level)), existing);
                if (text != existing)
                {
                    Directory.CreateDirectory(folder);
                    File.WriteAllText(path, text, Utf8NoBom);
                    if (path.StartsWith(AssetsRoot, StringComparison.Ordinal))
                    {
                        AssetDatabase.ImportAsset(path);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return SaveResult.Blocked(new[] { $"Could not write '{path}': {exception.Message}" });
            }

            return SaveResult.Saved(path, validation);
        }

        // Matches the line endings and final newline of the file being replaced.
        private static string Format(string json, string existing)
        {
            var useCrLf = existing != null && existing.Contains(CrLf);
            var endWithNewline = existing == null || existing.EndsWith(LineFeed, StringComparison.Ordinal);
            var text = json.Replace(CrLf, LineFeed).TrimEnd('\n');
            if (endWithNewline)
            {
                text += LineFeed;
            }

            return useCrLf ? text.Replace(LineFeed, CrLf) : text;
        }
    }

    /// <summary>Outcome of <see cref="LevelFiles.Load(string, string)"/>.</summary>
    public sealed class LoadResult
    {
        /// <summary>The loaded draft, or null on failure.</summary>
        public LevelDraft Draft { get; }

        /// <summary>Why loading failed; null on success.</summary>
        public string Error { get; }

        /// <summary>True when <see cref="Draft"/> holds the level.</summary>
        public bool Succeeded => Error == null;

        private LoadResult(LevelDraft draft, string error)
        {
            Draft = draft;
            Error = error;
        }

        internal static LoadResult Success(LevelDraft draft) => new LoadResult(draft, null);

        internal static LoadResult Failure(string error) => new LoadResult(null, error);
    }

    /// <summary>Outcome of <see cref="LevelFiles.Save(string, LevelDraft)"/>.</summary>
    public sealed class SaveResult
    {
        /// <summary>True when the file holds the draft.</summary>
        public bool Succeeded => Problems.Count == 0;

        /// <summary>Path written, forward slashes; null when blocked.</summary>
        public string Path { get; }

        /// <summary>What blocked the save (structural problems or an IO failure); empty on success.</summary>
        public IReadOnlyList<string> Problems { get; }

        /// <summary>Validator errors of the saved level; they warn but never block.</summary>
        public IReadOnlyList<ValidationError> ValidationErrors { get; }

        private SaveResult(string path, IReadOnlyList<string> problems, IReadOnlyList<ValidationError> validationErrors)
        {
            Path = path;
            Problems = problems;
            ValidationErrors = validationErrors;
        }

        internal static SaveResult Saved(string path, IReadOnlyList<ValidationError> validationErrors) =>
            new SaveResult(path, Array.Empty<string>(), validationErrors);

        internal static SaveResult Blocked(IReadOnlyList<string> problems) =>
            new SaveResult(null, problems, Array.Empty<ValidationError>());
    }
}
