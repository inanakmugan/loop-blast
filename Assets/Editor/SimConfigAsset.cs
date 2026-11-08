using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Brings Assets/Resources/SimConfig.asset in line with SimConfig's fields
    /// (Module 30): writes the keys the file lacks (maxStepsPerFrame, D64, and
    /// every field added since the asset was last saved) and drops the keys no
    /// field reads any more (trayCount and slotCount, removed in Module 29).
    /// It changes no value: a missing key already loads as its code default,
    /// and Unity re-serializes the values the game loads today. Compares the
    /// file's keys with the fields first and saves nothing when they match, so
    /// it can be run any number of times. Logs every field value before and
    /// after, and fails loudly if one changed.
    /// </summary>
    public static class SimConfigAsset
    {
        private const string CommandName = "Update Sim Config Asset";
        private const string ScriptProperty = "m_Script";

        // Top-level fields of a MonoBehaviour asset are indented by two spaces below its "MonoBehaviour:" line.
        private const string FieldIndent = "  ";

        [MenuItem("Loop Blast/Config/Update Sim Config Asset")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var path = SceneSetup.SimConfigPath;
            var asset = AssetDatabase.LoadAssetAtPath<SimConfig>(path);
            if (asset == null || !File.Exists(path))
            {
                EditorUtility.DisplayDialog(CommandName, $"{path} not found. Run Loop Blast > Setup Game Scene first.", "OK");
                return;
            }

            var fields = FieldNames(asset);
            var fileKeys = FileKeys(File.ReadAllText(path));
            var added = fields.Where(field => !fileKeys.Contains(field)).ToList();
            var removed = fileKeys.Where(key => !fields.Contains(key)).ToList();
            if (added.Count == 0 && removed.Count == 0)
            {
                Debug.Log($"{CommandName}: {path} already has exactly SimConfig's fields; nothing saved.");
                return;
            }

            var question = $"{path} will be saved again with exactly SimConfig's fields. No value changes.\n\n" +
                           $"Keys added: {Describe(added)}\nKeys removed: {Describe(removed)}";
            if (!EditorUtility.DisplayDialog(CommandName, question, "Save", "Cancel"))
            {
                return;
            }

            var before = Values(asset);
            AssetDatabase.ForceReserializeAssets(new[] { path }, ForceReserializeAssetsOptions.ReserializeAssets);
            AssetDatabase.Refresh();

            var reloaded = AssetDatabase.LoadAssetAtPath<SimConfig>(path);
            var after = Values(reloaded);
            var keysAfter = FileKeys(File.ReadAllText(path));
            var missing = fields.Where(field => !keysAfter.Contains(field)).ToList();
            var orphans = keysAfter.Where(key => !fields.Contains(key)).ToList();
            var changed = before.Keys.Where(key => !after.TryGetValue(key, out var value) || value != before[key]).ToList();

            foreach (var pair in before)
            {
                Debug.Log($"{CommandName}: {pair.Key} before {pair.Value}, after {(after.TryGetValue(pair.Key, out var value) ? value : "(missing)")}");
            }

            Debug.Log($"{CommandName}: keys added {Describe(added)}; keys removed {Describe(removed)}.");
            if (missing.Count > 0 || orphans.Count > 0 || changed.Count > 0)
            {
                var message = $"After saving: missing keys {Describe(missing)}, orphan keys {Describe(orphans)}, changed values {Describe(changed)}.";
                Debug.LogError($"{CommandName}: {message}");
                EditorUtility.DisplayDialog(CommandName, message, "OK");
            }
        }

        /// <summary>The top-level field keys written in a MonoBehaviour asset file, without Unity's own m_ keys.</summary>
        public static HashSet<string> FileKeys(string yaml)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var isInBehaviour = false;
            foreach (var rawLine in yaml.Split('\n'))
            {
                var line = rawLine.TrimEnd('\r');
                if (line.StartsWith("MonoBehaviour:", StringComparison.Ordinal))
                {
                    isInBehaviour = true;
                    continue;
                }

                if (!isInBehaviour || !line.StartsWith(FieldIndent, StringComparison.Ordinal) || line.Length <= FieldIndent.Length ||
                    char.IsWhiteSpace(line[FieldIndent.Length]))
                {
                    continue;
                }

                var colon = line.IndexOf(':');
                if (colon <= FieldIndent.Length)
                {
                    continue;
                }

                var key = line.Substring(FieldIndent.Length, colon - FieldIndent.Length);
                if (!key.StartsWith("m_", StringComparison.Ordinal))
                {
                    keys.Add(key);
                }
            }

            return keys;
        }

        // The serialized field names of SimConfig, in declaration order.
        private static HashSet<string> FieldNames(SimConfig asset)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var property = new SerializedObject(asset).GetIterator();
            var enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (property.propertyPath != ScriptProperty)
                {
                    names.Add(property.propertyPath);
                }
            }

            return names;
        }

        // Every serialized value the game loads, by property path, children of nested fields included.
        private static Dictionary<string, string> Values(SimConfig asset)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            var property = new SerializedObject(asset).GetIterator();
            while (property.Next(true))
            {
                if (property.propertyPath.StartsWith("m_", StringComparison.Ordinal) ||
                    property.hasChildren && property.propertyType == SerializedPropertyType.Generic)
                {
                    continue;
                }

                values[property.propertyPath] = ValueText(property);
            }

            return values;
        }

        private static string ValueText(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                    return property.longValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Boolean:
                    return property.boolValue ? "true" : "false";
                case SerializedPropertyType.Float:
                    return property.doubleValue.ToString("R", CultureInfo.InvariantCulture);
                case SerializedPropertyType.String:
                    return property.stringValue;
                case SerializedPropertyType.Enum:
                    return property.intValue.ToString(CultureInfo.InvariantCulture);
                default:
                    return property.propertyType.ToString();
            }
        }

        private static string Describe(IReadOnlyCollection<string> names) => names.Count == 0 ? "none" : string.Join(", ", names);
    }
}
