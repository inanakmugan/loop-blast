namespace LoopBlast.Runtime
{
    /// <summary>
    /// Decides which level the Game scene plays. The Editor's dev tools can set an
    /// override for the current session; player builds always use the scene's
    /// serialized name. The existence check stays in LevelLoader.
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
        /// Returns <paramref name="overrideName"/> when it is non-empty (not null,
        /// empty or whitespace), otherwise <paramref name="serializedName"/>.
        /// </summary>
        public static string Resolve(string serializedName, string overrideName) =>
            string.IsNullOrWhiteSpace(overrideName) ? serializedName : overrideName;
    }
}
