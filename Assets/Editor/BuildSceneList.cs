using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// The one definition of the Build Settings scene list (Module 31), shared by
    /// Setup Menu Scene and Setup Game Scene so the two commands never fight:
    /// index 0 Assets/Scenes/Menu.unity (enabled, the first scene of a build),
    /// index 1 Assets/Scenes/Game.unity (enabled, loaded additively), then every
    /// other entry in its order, with SampleScene disabled. A scene file that
    /// does not exist yet is left out until its command creates it. Compares
    /// first and writes only on a difference.
    /// </summary>
    public static class BuildSceneList
    {
        /// <summary>The Menu scene.</summary>
        public const string MenuScenePath = "Assets/Scenes/Menu.unity";

        /// <summary>
        /// Brings the build list to the order above; adds a line per difference to <paramref name="changes"/> and
        /// writes the list only when there is one.
        /// </summary>
        public static void Ensure(List<string> changes)
        {
            var current = EditorBuildSettings.scenes;
            var wanted = new List<EditorBuildSettingsScene>();
            foreach (var path in new[] { MenuScenePath, SceneSetup.ScenePath })
            {
                if (File.Exists(path))
                {
                    wanted.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            foreach (var entry in current)
            {
                if (entry.path == MenuScenePath || entry.path == SceneSetup.ScenePath || Contains(wanted, entry.path))
                {
                    continue;
                }

                wanted.Add(new EditorBuildSettingsScene(entry.path, entry.enabled && entry.path != SceneSetup.SampleScenePath));
            }

            if (Same(current, wanted))
            {
                return;
            }

            for (var i = 0; i < wanted.Count; i++)
            {
                var index = IndexOf(current, wanted[i].path);
                if (index < 0)
                {
                    changes.Add($"added {wanted[i].path} to the build scene list at index {i}");
                }
                else if (index != i || current[index].enabled != wanted[i].enabled)
                {
                    changes.Add($"build scene list: {wanted[i].path} now at index {i}, {(wanted[i].enabled ? "enabled" : "disabled")}");
                }
            }

            var dropped = current.Length + CountAdded(current, wanted) - wanted.Count;
            if (dropped > 0)
            {
                changes.Add($"build scene list: {dropped} duplicate or missing-scene entries removed");
            }

            EditorBuildSettings.scenes = wanted.ToArray();
        }

        private static bool Same(EditorBuildSettingsScene[] current, List<EditorBuildSettingsScene> wanted)
        {
            if (current.Length != wanted.Count)
            {
                return false;
            }

            for (var i = 0; i < current.Length; i++)
            {
                if (current[i].path != wanted[i].path || current[i].enabled != wanted[i].enabled)
                {
                    return false;
                }
            }

            return true;
        }

        private static int CountAdded(EditorBuildSettingsScene[] current, List<EditorBuildSettingsScene> wanted) =>
            wanted.FindAll(scene => IndexOf(current, scene.path) < 0).Count;

        private static bool Contains(List<EditorBuildSettingsScene> list, string path) => list.Exists(scene => scene.path == path);

        private static int IndexOf(EditorBuildSettingsScene[] scenes, string path)
        {
            for (var i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == path)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
