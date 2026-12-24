using System.Collections.Generic;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The storage keys of the saved data (Module 31), shared by the app root,
    /// the Game scene, Loop Blast > Dev > Clear Saved Data and the Play Mode
    /// tests that set them aside. The markers a WebGL player's storage may add
    /// (LocalStorageTextStorage, Module 53) are not listed: it clears them itself,
    /// and the users of these lists work on the Editor's PlayerPrefs, which never
    /// holds one.
    /// </summary>
    public static class SaveKeys
    {
        /// <summary>The Meta snapshot (progress, coins, hearts, boosters).</summary>
        public const string MetaState = "LoopBlast.MetaState";

        /// <summary>The text of the last unreadable Meta snapshot.</summary>
        public const string MetaStateBackup = "LoopBlast.MetaState.Backup";

        /// <summary>The settings record (D65), kept by Clear Saved Data.</summary>
        public const string Settings = "LoopBlast.Settings";

        /// <summary>Every key Clear Saved Data removes: the snapshot and its backup (a new array per call, no shared state).</summary>
        public static IReadOnlyList<string> ClearedBySaveReset() => new[] { MetaState, MetaStateBackup };

        /// <summary>Every key the game writes (a new array per call).</summary>
        public static IReadOnlyList<string> All() => new[] { MetaState, MetaStateBackup, Settings };
    }
}
