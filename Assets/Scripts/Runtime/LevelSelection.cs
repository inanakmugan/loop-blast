namespace LoopBlast.Runtime
{
    /// <summary>
    /// Decides which level the Game scene plays. The Editor's dev tools can set an
    /// override for the current session; release player builds always use the
    /// scene's serialized name. Development Builds (and the Editor on request)
    /// start on the level list instead. The existence check stays in LevelLoader.
    /// </summary>
    public static class LevelSelection
    {
        /// <summary>
        /// UnityEditor.SessionState key holding the Editor-only level override.
        /// SessionState is cleared when Unity restarts, so an override never
        /// outlives the session that set it.
        /// </summary>
        public const string EditorOverrideKey = "LoopBlast.LevelSelection.EditorOverride";

        /// <summary>
        /// UnityEditor.SessionState bool key that asks the next Play to start on
        /// the level list. One-shot: GameBootstrap erases it when it reads it, so
        /// the Play after that starts the scene's level again.
        /// </summary>
        public const string EditorPickerKey = "LoopBlast.LevelSelection.EditorPicker";

        /// <summary>
        /// Whether the Game scene starts on the development level list. In the
        /// Editor only <paramref name="editorFlag"/> decides, because
        /// Debug.isDebugBuild is always true there; in a player only
        /// <paramref name="isDebugBuild"/> (Development Build) decides, so a
        /// release build never shows the list.
        /// </summary>
        public static bool IsPickerActive(bool isEditor, bool isDebugBuild, bool editorFlag) =>
            isEditor ? editorFlag : isDebugBuild;

        /// <summary>
        /// Returns <paramref name="overrideName"/> when it is non-empty (not null,
        /// empty or whitespace), otherwise <paramref name="serializedName"/>.
        /// </summary>
        public static string Resolve(string serializedName, string overrideName) =>
            string.IsNullOrWhiteSpace(overrideName) ? serializedName : overrideName;
    }
}
