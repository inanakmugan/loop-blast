namespace LoopBlast.Runtime
{
    /// <summary>
    /// Decides whether the development performance tools of Module 24 (the FPS
    /// readout and Auto, which lives in the Dev panel since Module 27) exist and show. They are created in
    /// development builds and the Editor only, so a release build has no object
    /// for them. Development player builds always show them; in the Editor they
    /// are hidden unless Loop Blast > Dev > Show Perf Tools is checked, so they
    /// stay out of screenshots. Module 42 (D76): the fps readout has its own rule, the Dev panel's fps option
    /// (<see cref="IsFpsShown"/>); Auto keeps this one.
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

        /// <summary>
        /// Whether the fps readout shows on a level the map started (Module 42, D76): only while the map's Dev panel fps
        /// option <paramref name="isFpsOptionOn"/> is on, and never in a release build. Off by default, so neither a
        /// development player nor a capture shows it unless asked.
        /// </summary>
        public static bool IsFpsShown(bool isDebugBuild, bool isFpsOptionOn) => IsCreated(isDebugBuild) && isFpsOptionOn;

        /// <summary>
        /// Whether the fps readout shows on a level started without the Menu scene (Play Level..., Play in Game.unity),
        /// where there is no Dev panel (Module 42): in the Editor only, while Loop Blast > Dev > Show Perf Tools
        /// (<paramref name="editorShow"/>) is checked. Development players always start through the Menu scene.
        /// </summary>
        public static bool IsFpsShownDirect(bool isEditor, bool isDebugBuild, bool editorShow) => IsCreated(isDebugBuild) && isEditor && editorShow;
    }
}
