using System.Collections.Generic;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Brings Assets/Resources/SoundConfig.asset to the defaults written in
    /// SoundConfig's code (Module 23), after a spec change moves them. Setup
    /// Game Scene only creates the asset when it is missing and assigns the
    /// clips, so it never overwrites values tuned by ear; this command does,
    /// field by field, after listing what differs and asking. The clips are
    /// not code defaults and are left alone (Setup Game Scene owns them).
    /// Compares first: when every field already matches it changes and saves
    /// nothing, so it can be run any number of times.
    /// </summary>
    public static class SoundConfigDefaults
    {
        private const string CommandName = "Apply Sound Config Defaults";
        private const string ScriptProperty = "m_Script";
        private const string CuesField = "cues";
        private const string MusicClipField = "musicClip";

        // The fields of one cue entry that have code defaults; the clip has none.
        private static readonly IReadOnlyList<string> CueValueFields =
            System.Array.AsReadOnly(new[] { "cue", "volume", "pitchSpread", "minIntervalSeconds", "maxVoices", "priority" });

        [MenuItem("Loop Blast/Audio/Apply Sound Config Defaults")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<SoundConfig>(SceneSetup.SoundConfigPath);
            if (asset == null)
            {
                EditorUtility.DisplayDialog(
                    CommandName, $"{SceneSetup.SoundConfigPath} not found. Run Loop Blast > Setup Game Scene first; it creates the asset with the defaults.", "OK");
                return;
            }

            var defaults = ScriptableObject.CreateInstance<SoundConfig>();
            try
            {
                var differing = Differences(asset, defaults);
                if (differing.Count == 0)
                {
                    Debug.Log($"{CommandName}: {SceneSetup.SoundConfigPath} already holds the defaults.");
                    return;
                }

                var replacesTable = differing.Contains(CuesField);
                var question = $"These fields of {SceneSetup.SoundConfigPath} differ from the code defaults and will be overwritten:\n\n" +
                               string.Join("\n", differing) +
                               (replacesTable ? "\n\nThe cue table is malformed and is replaced whole; run Setup Game Scene afterwards to assign its clips." : string.Empty);
                if (!EditorUtility.DisplayDialog(CommandName, question, "Apply defaults", "Cancel"))
                {
                    return;
                }

                var target = new SerializedObject(asset);
                var source = new SerializedObject(defaults);
                foreach (var path in differing)
                {
                    target.CopyFromSerializedProperty(source.FindProperty(path));
                }

                target.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);

                var left = Differences(asset, defaults);
                if (left.Count > 0)
                {
                    var message = $"After saving, these fields still differ: {string.Join(", ", left)}.";
                    Debug.LogError($"{CommandName}: {message}");
                    EditorUtility.DisplayDialog(CommandName, message, "OK");
                    return;
                }

                foreach (var path in differing)
                {
                    Debug.Log($"{CommandName}: {path} set to its default");
                }

                if (replacesTable)
                {
                    Debug.LogWarning($"{CommandName}: the cue table was replaced; run Loop Blast > Setup Game Scene to assign its clips.");
                }
            }
            finally
            {
                Object.DestroyImmediate(defaults);
            }
        }

        // Property paths whose values differ between the asset and the defaults, clips excluded. A cue table of the
        // wrong size is one entry, "cues", copied whole.
        private static List<string> Differences(SoundConfig asset, SoundConfig defaults)
        {
            var differing = new List<string>();
            var target = new SerializedObject(asset);
            var source = new SerializedObject(defaults);
            var property = source.GetIterator();
            var enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                var path = property.propertyPath;
                if (path == ScriptProperty || path == MusicClipField)
                {
                    continue;
                }

                var current = target.FindProperty(path);
                if (path == CuesField)
                {
                    AddCueDifferences(current, property, differing);
                    continue;
                }

                if (current == null || !SerializedProperty.DataEquals(current, property))
                {
                    differing.Add(path);
                }
            }

            return differing;
        }

        private static void AddCueDifferences(SerializedProperty current, SerializedProperty defaults, List<string> differing)
        {
            if (current == null || !current.isArray || current.arraySize != defaults.arraySize)
            {
                differing.Add(CuesField);
                return;
            }

            for (var i = 0; i < defaults.arraySize; i++)
            {
                var defaultEntry = defaults.GetArrayElementAtIndex(i);
                var currentEntry = current.GetArrayElementAtIndex(i);
                foreach (var field in CueValueFields)
                {
                    var wanted = defaultEntry.FindPropertyRelative(field);
                    var actual = currentEntry.FindPropertyRelative(field);
                    if (actual == null || !SerializedProperty.DataEquals(actual, wanted))
                    {
                        differing.Add(wanted.propertyPath);
                    }
                }
            }
        }
    }
}
