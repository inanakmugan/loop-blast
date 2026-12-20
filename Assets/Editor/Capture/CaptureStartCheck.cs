namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// When a capture may run (Modules 41 and 51), as pure rules. The command starts from Edit Mode, because the save is
    /// set aside before the game loads it; the capture half runs only in Play Mode and only behind a verified save backup.
    /// </summary>
    public static class CaptureStartCheck
    {
        /// <summary>Why the menu command <paramref name="commandName"/> may not start now; null when it may.</summary>
        public static string CommandRefusal(string commandName, bool isPlaying, bool isCompiling, bool isRunPending)
        {
            if (isPlaying)
            {
                return $"Stop Play Mode first, then run {commandName} again. The run starts Play Mode itself, on a set-aside save.";
            }

            if (isCompiling)
            {
                return $"Unity is compiling scripts; run {commandName} again when it has finished.";
            }

            return isRunPending ? "A capture run is already in progress." : null;
        }

        /// <summary>Why the capture half may not run now; null when it may.</summary>
        public static string RunnerRefusal(bool isPlaying, bool hasVerifiedBackup)
        {
            if (!isPlaying)
            {
                return "The capture runs only in Play Mode.";
            }

            return hasVerifiedBackup ? null : "There is no verified save backup, so the capture did not touch the game.";
        }
    }
}
