using System;
using System.IO;
using UnityEditor;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// Loop Blast > Dev > Measure Performance (Module 54): plays the game in the Editor and writes what its frames cost
    /// to Claude outputs/performance, so that a change can be compared with the state before it. Editor only.
    /// <see cref="CaptureRun"/> sets the owner's save aside and restores it, as for the capture commands.
    /// </summary>
    public static class MeasurePerformance
    {
        /// <summary>The command's menu path.</summary>
        public const string MenuPath = "Loop Blast/Dev/Measure Performance";

        /// <summary>The job's id across the domain reload.</summary>
        internal const string JobId = "measure";

        /// <summary>The command's name in dialogs and logs.</summary>
        internal const string CommandName = "Measure Performance";

        private const string OutputFolder = "Claude outputs/performance";

        /// <summary>The command as a job of the shared run.</summary>
        internal static CaptureJob CreateJob()
        {
            var output = Path.GetFullPath(Path.Combine(CaptureRun.ProjectRoot, OutputFolder));
            return new CaptureJob(JobId, CommandName, output, TryCheckSettings, (out string error) => TryCreateFolder(output, out error),
                config => new MeasureRunner(config, LoadSettings(), output));
        }

        [MenuItem(MenuPath)]
        private static void Run() => CaptureRun.Start(CreateJob());

        private static MeasureConfig LoadSettings() => AssetDatabase.LoadAssetAtPath<MeasureConfig>(MeasureConfig.AssetPath);

        private static bool TryCheckSettings(out string error)
        {
            var settings = LoadSettings();
            if (settings == null)
            {
                error = $"{MeasureConfig.AssetPath} is missing. Run {MeasureConfigDefaults.MenuPath.Replace("/", " > ")} once, then run this again.";
                return false;
            }

            var errors = settings.Validate();
            error = errors.Count > 0 ? $"{MeasureConfig.AssetPath} is invalid: {string.Join(" ", errors)}" : null;
            return errors.Count == 0;
        }

        private static bool TryCreateFolder(string output, out string error)
        {
            try
            {
                Directory.CreateDirectory(output);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                error = $"Could not prepare {output}: {exception.Message}";
                return false;
            }

            error = null;
            return true;
        }
    }
}
