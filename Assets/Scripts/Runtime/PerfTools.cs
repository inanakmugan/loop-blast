namespace LoopBlast.Runtime
{
    /// <summary>
    /// Decides whether the development performance tools of Module 24 (the FPS
    /// readout and Auto, which lives in the Dev panel since Module 27) exist and show. They are created in
    /// development builds and the Editor only, so a release build has no object
    /// for them. Development player builds always show them; in the Editor they
    /// are hidden unless Loop Blast > Dev > Show Perf Tools is checked, so they
    /// stay out of screenshots.
    /// </summary>
    public static class PerfTools
    {
        /// <summary>
        /// UnityEditor.EditorPrefs bool key behind Loop Blast > Dev > Show Perf
        /// Tools; read when a level starts.
        /// </summary>
        public const string EditorShowKey = "LoopBlast.PerfTools.Show";

        /// <summary>
        /// Whether the tools are created at all: only when
        /// <paramref name="isDebugBuild"/> (Debug.isDebugBuild, true in the
        /// Editor and in Development Builds).
        /// </summary>
        public static bool IsCreated(bool isDebugBuild) => isDebugBuild;

        /// <summary>
        /// Whether the tools show for a level: in the Editor only
        /// <paramref name="editorShow"/> decides; in a player they show whenever
        /// they were created.
        /// </summary>
        public static bool IsShown(bool isEditor, bool isDebugBuild, bool editorShow) =>
            IsCreated(isDebugBuild) && (!isEditor || editorShow);
    }
}
