using System;
using System.IO;
using UnityEditor;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// Loop Blast > Capture > Portfolio Shots (Module 51): plays the game and saves the six portfolio screenshots
    /// (<see cref="PortfolioShotList"/>) to media/screens at 1080x1920. The moments of the play shots are values of
    /// DialogCaptureConfig; the same values give the same images. Editor only. <see cref="CaptureRun"/> sets the owner's
    /// save aside and restores it. Images are taken into Library first, so a shot that fails keeps the older file.
    /// </summary>
    public static class PortfolioShots
    {
        /// <summary>The command's menu path.</summary>
        public const string MenuPath = "Loop Blast/Capture/Portfolio Shots";

        /// <summary>The job's id across the domain reload.</summary>
        internal const string JobId = "portfolio";

        /// <summary>The command's name in dialogs and logs.</summary>
        internal const string CommandName = "Portfolio Shots";

        private const string StagingFolder = "Library/LoopBlast/PortfolioShots";

        /// <summary>The command as a job of the shared run.</summary>
        internal static CaptureJob CreateJob()
        {
            var output = FullPath(PortfolioShotList.Folder);
            var staging = FullPath(StagingFolder);
            return new CaptureJob(JobId, CommandName, output, NoCheck, (out string error) => TryCreateFolders(output, staging, out error),
                config => new PortfolioShotsRunner(config, output, staging));
        }

        [MenuItem(MenuPath)]
        private static void Run() => CaptureRun.Start(CreateJob());

        private static string FullPath(string folder) => Path.GetFullPath(Path.Combine(CaptureRun.ProjectRoot, folder));

        private static bool NoCheck(out string error)
        {
            error = null;
            return true;
        }

        private static bool TryCreateFolders(string output, string staging, out string error)
        {
            try
            {
                Directory.CreateDirectory(output);
                Directory.CreateDirectory(staging);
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
