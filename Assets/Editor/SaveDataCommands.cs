using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.Serialization;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Loop Blast > Dev > Clear Saved Data (Module 31): deletes the saved Meta
    /// snapshot and its backup from the Editor's storage through the game's own
    /// save store, so the next Play starts a new player. The settings record
    /// (mute) is kept (D65). Refuses in Play mode, where the running app root
    /// holds the state and would save it again; the map's Dev panel has its own
    /// Clear Saved Data button for that. Changes nothing when nothing is saved.
    /// </summary>
    public static class SaveDataCommands
    {
        private const string CommandName = "Clear Saved Data";

        [MenuItem("Loop Blast/Dev/Clear Saved Data")]
        private static void ClearSavedData()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first, or use Clear Saved Data in the map's Dev panel.", "OK");
                return;
            }

            var storage = new PlayerPrefsTextStorage();
            var present = new List<string>();
            foreach (var key in SaveKeys.ClearedBySaveReset())
            {
                if (storage.HasKey(key))
                {
                    present.Add(key);
                }
            }

            if (present.Count == 0)
            {
                Debug.Log($"{CommandName}: nothing saved; nothing changed.");
                return;
            }

            var store = new TextSaveStore(storage, SaveKeys.MetaState, SaveKeys.MetaStateBackup, MetaConfig.Default, LevelTierTable.Default,
                new SystemClock(), Debug.LogWarning);
            store.Delete();
            Debug.Log($"{CommandName}: removed {string.Join(", ", present)}; {SaveKeys.Settings} kept.");
        }
    }
}
