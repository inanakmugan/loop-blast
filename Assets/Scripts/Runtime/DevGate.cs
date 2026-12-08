namespace LoopBlast.Runtime
{
    /// <summary>
    /// The map's development decisions (Module 50 release check) as pure functions of the
    /// development flag, so a test can force the flag off. The app root passes
    /// Debug.isDebugBuild, which is true in the Editor and in a Development Build and false in
    /// the release build, so none of these reaches a player of the public build.
    /// </summary>
    public static class DevGate
    {
        /// <summary>Whether the map has its Dev button and Dev panel.</summary>
        public static bool HasDevPanel(bool isDebugBuild) => isDebugBuild;

        /// <summary>Whether campaign levels use the development booster counts: the Dev panel option, development builds only.</summary>
        public static bool IsDevBoostersOn(bool isDebugBuild, bool isOptionOn) => isDebugBuild && isOptionOn;

        /// <summary>
        /// Whether startup diagnostics (the clock offsets, an unfinished attempt counted as a loss) go to the console.
        /// The state they describe is the same either way; a release build simply does not log it.
        /// </summary>
        public static bool IsStartupDiagnosticsLogged(bool isDebugBuild) => isDebugBuild;
    }
}
