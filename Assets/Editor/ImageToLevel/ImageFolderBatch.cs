using System;
using System.Collections.Generic;
using System.IO;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.ImageToLevel;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.ImageToLevel
{
    /// <summary>What a batch run did. Immutable.</summary>
    public sealed class BatchResult
    {
        /// <summary>The run folder.</summary>
        public string RunFolder { get; }

        /// <summary>One entry per image handled, in file order.</summary>
        public IReadOnlyList<ShowcaseEntry> Entries { get; }

        /// <summary>Files written (unchanged files are not rewritten and not listed).</summary>
        public IReadOnlyList<string> Written { get; }

        /// <summary>True when the owner cancelled.</summary>
        public bool Cancelled { get; }

        /// <summary>Why the run stopped before converting anything; null otherwise.</summary>
        public string Error { get; }

        internal BatchResult(string runFolder, List<ShowcaseEntry> entries, List<string> written, bool cancelled, string error)
        {
            RunFolder = runFolder;
            Entries = entries.AsReadOnly();
            Written = written.AsReadOnly();
            Cancelled = cancelled;
            Error = error;
        }
    }

    /// <summary>
    /// The core of Loop Blast > Levels > Image Folder to Levels: every PNG and
    /// JPG directly in a folder (ordinal file order) through the pipeline and
    /// the playability loop with the given options, then level files, pictures
    /// and REPORT.md in the run folder. Every path is checked with
    /// <see cref="OutputPaths.IsSafeOutput"/> before writing, so nothing is
    /// ever written under Assets (never into Assets/Resources/Levels). Files
    /// whose content is unchanged are not rewritten.
    /// </summary>
    public static class ImageFolderBatch
    {
        /// <summary>
        /// Converts <paramref name="sourceFolder"/> into <paramref name="runFolder"/>.
        /// <paramref name="isCancelled"/> is asked before every step with a label
        /// and progress 0..1. <paramref name="projectRoot"/> is the folder whose
        /// Assets must never be written.
        /// </summary>
        public static BatchResult Run(
            string sourceFolder,
            string runFolder,
            string projectRoot,
            ConversionOptions options,
            ImageToLevelInputs inputs,
            Func<string, float, bool> isCancelled)
        {
            if (options == null || inputs == null)
            {
                throw new ArgumentNullException(options == null ? nameof(options) : nameof(inputs));
            }

            var entries = new List<ShowcaseEntry>();
            var written = new List<string>();
            if (!Directory.Exists(sourceFolder))
            {
                return new BatchResult(runFolder, entries, written, false, $"Folder '{sourceFolder}' not found.");
            }

            if (!OutputPaths.IsSafeOutput(projectRoot, runFolder))
            {
                return new BatchResult(runFolder, entries, written, false, $"Refusing to write under Assets: '{runFolder}'.");
            }

            var files = new List<string>();
            foreach (var file in Directory.GetFiles(sourceFolder))
            {
                if (ImageFiles.IsImage(file))
                {
                    files.Add(file);
                }
            }

            files.Sort(StringComparer.Ordinal);
            var levelsFolder = Path.Combine(runFolder, OutputPaths.LevelsFolder);
            var imagesFolder = Path.Combine(runFolder, OutputPaths.ImagesFolder);
            var cancelled = false;
            for (var i = 0; i < files.Count && !cancelled; i++)
            {
                var file = files[i];
                var fileName = Path.GetFileName(file);
                var image = ImageFiles.Read(file, out var error);
                if (image == null)
                {
                    entries.Add(new ShowcaseEntry(fileName, error));
                    continue;
                }

                var loop = new PlayabilityLoop(image, fileName, options, inputs.Settings, inputs.Master, new DraftQueueBuilder(), inputs.Config);
                var index = i;
                var result = ImageToLevelRunner.Run(
                    loop,
                    isCancelled == null ? null : new Func<string, float, bool>((label, progress) =>
                        isCancelled($"Image {index + 1} of {files.Count}, {fileName}: {label}", (index + progress) / files.Count)),
                    out _);
                cancelled = result.Cancelled;
                entries.Add(new ShowcaseEntry(fileName, image.Width, image.Height, result));

                var settings = inputs.Settings;
                Write(projectRoot, Path.Combine(imagesFolder, result.Id + OutputPaths.SourceSuffix),
                    ImageFiles.EncodePng(Resampler.Thumbnail(image, settings.ThumbnailMaxPixels, settings.AlphaThreshold)), written);
                if (result.PreviewBoard != null)
                {
                    Write(projectRoot, Path.Combine(imagesFolder, result.Id + OutputPaths.BoardSuffix),
                        ImageFiles.EncodePng(BoardPicture.Render(result.PreviewBoard, settings.PreviewCellPixels, settings.PreviewGapPixels, settings.PreviewBackgroundHex)),
                        written);
                }

                if (result.Level != null)
                {
                    var levelPath = Path.Combine(levelsFolder, result.Id + ".json");
                    RequireSafe(projectRoot, levelPath);
                    var before = File.Exists(levelPath) ? File.ReadAllText(levelPath) : null;
                    var save = LevelFiles.Save(levelsFolder, LevelDraft.FromLevel(result.Level));
                    if (!save.Succeeded)
                    {
                        Debug.LogError($"{fileName}: level not saved: {string.Join(" ", save.Problems)}");
                    }
                    else if (before != File.ReadAllText(levelPath))
                    {
                        written.Add(levelPath);
                    }
                }
            }

            var report = ShowcaseReport.Markdown(sourceFolder, options, inputs.Settings, entries, cancelled);
            var reportPath = Path.Combine(runFolder, OutputPaths.ReportFile);
            RequireSafe(projectRoot, reportPath);
            if (ImageFiles.WriteIfChanged(reportPath, report))
            {
                written.Add(reportPath);
            }

            return new BatchResult(runFolder, entries, written, cancelled, null);
        }

        private static void Write(string projectRoot, string path, byte[] bytes, List<string> written)
        {
            RequireSafe(projectRoot, path);
            if (ImageFiles.WriteIfChanged(path, bytes))
            {
                written.Add(path);
            }
        }

        private static void RequireSafe(string projectRoot, string path)
        {
            if (!OutputPaths.IsSafeOutput(projectRoot, path))
            {
                throw new InvalidOperationException($"Refusing to write under Assets: '{path}'.");
            }
        }
    }

    /// <summary>
    /// Loop Blast > Levels > Image Folder to Levels (Module 34): asks for a
    /// folder of PNG and JPG files and converts them with the Image to Level
    /// panel's settings into Claude outputs/image-levels/&lt;folder name&gt;/
    /// (levels/, images/, REPORT.md), behind a cancelable progress bar.
    /// </summary>
    public static class ImageFolderToLevelsCommand
    {
        private const string CommandName = "Image Folder to Levels";

        [MenuItem("Loop Blast/Levels/Image Folder to Levels")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var inputs = ImageToLevelInputs.Load(out var error);
            if (inputs == null)
            {
                EditorUtility.DisplayDialog(CommandName, error, "OK");
                return;
            }

            var folder = EditorUtility.OpenFolderPanel(CommandName, ImageToLevelPrefs.LastFolder, string.Empty);
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            ImageToLevelPrefs.LastFolder = folder;
            var options = ImageToLevelPrefs.Load(inputs.Settings);
            var optionErrors = options.Validate(inputs.Settings);
            if (optionErrors.Count > 0)
            {
                EditorUtility.DisplayDialog(CommandName, "The panel's settings are invalid: " + string.Join(" ", optionErrors), "OK");
                return;
            }

            if (inputs.Note != null)
            {
                Debug.LogWarning($"{CommandName}: {inputs.Note}");
            }

            var projectRoot = Path.GetDirectoryName(Application.dataPath);
            var runFolder = OutputPaths.RunFolder(projectRoot, folder);
            BatchResult result;
            try
            {
                result = ImageFolderBatch.Run(folder, runFolder, projectRoot, options, inputs, ImageToLevelRunner.ProgressBar(CommandName));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (result.Error != null)
            {
                EditorUtility.DisplayDialog(CommandName, result.Error, "OK");
                return;
            }

            foreach (var entry in result.Entries)
            {
                Debug.Log($"{CommandName}: {entry.FileName}: " + (entry.DecodeError ?? ShowcaseReport.VerdictLine(entry.Result)));
            }

            Debug.Log($"{CommandName}: {result.Entries.Count} image(s){(result.Cancelled ? ", cancelled" : string.Empty)}, " +
                      $"{result.Written.Count} file(s) written to {result.RunFolder}.");
            EditorUtility.RevealInFinder(Path.Combine(result.RunFolder, OutputPaths.ReportFile));
        }
    }
}
