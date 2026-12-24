using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Art > Remove Unused Kit Images (Module 46, D81): finds the old kit images nothing needs any more
    /// (<see cref="UnusedKitImages"/>: PNGs in Assets/Art/UI/Kit plus Assets/Art/Sprites/slot.png that no asset other than
    /// a sprite atlas references and the kit config does not list; toy parts, coin packs, medals and avatars are
    /// never touched, an icon only when nothing uses it, Module 53), lists them in one confirmation dialog and, on yes, takes them out of every sprite atlas, drops any kit
    /// config entry still naming them, and moves them to the trash with AssetDatabase.MoveAssetsToTrash, together with
    /// any atlas the run left empty. Every name is logged. A second run finds nothing and changes nothing. This is the
    /// only place the old images are removed; nothing else deletes them.
    /// </summary>
    public static class RemoveUnusedKitImages
    {
        private const string CommandName = "Remove Unused Kit Images";
        private const string AtlasFilter = "t:SpriteAtlas";
        private const string AssetsRoot = "Assets/";
        private const string SpritesProperty = "sprites";
        private const string FileProperty = "file";
        private static readonly string[] AtlasExtensions = { ".spriteatlasv2", ".spriteatlas" };

        [MenuItem("Loop Blast/Art/Remove Unused Kit Images")]
        private static void RunFromMenu()
        {
            var found = FindUnused();
            if (found.Count == 0)
            {
                Debug.Log($"{CommandName}: nothing to remove.");
                return;
            }

            var message = new StringBuilder();
            message.AppendLine($"Move these {found.Count} images to the trash? They are also taken out of their sprite atlases, and an atlas left empty goes too.");
            message.AppendLine();
            foreach (var path in found)
            {
                message.AppendLine(path);
            }

            if (!EditorUtility.DisplayDialog(CommandName, message.ToString(), "Move to trash", "Cancel"))
            {
                Debug.Log($"{CommandName}: cancelled; nothing changed.");
                return;
            }

            Remove(found);
        }

        /// <summary>The images nothing needs any more, sorted; empty when there is nothing to remove.</summary>
        public static IReadOnlyList<string> FindUnused()
        {
            var allPaths = AssetDatabase.GetAllAssetPaths();
            var candidates = allPaths.Where(UnusedKitImages.IsCandidate).ToList();
            if (candidates.Count == 0)
            {
                return candidates;
            }

            var candidateSet = new HashSet<string>(candidates, StringComparer.Ordinal);
            var referenced = new HashSet<string>(StringComparer.Ordinal);
            foreach (var path in allPaths)
            {
                if (!path.StartsWith(AssetsRoot, StringComparison.Ordinal) || IsAtlas(path) || candidateSet.Contains(path))
                {
                    continue;
                }

                foreach (var dependency in AssetDatabase.GetDependencies(path, false))
                {
                    if (dependency != path && candidateSet.Contains(dependency))
                    {
                        referenced.Add(dependency);
                    }
                }
            }

            var config = AssetDatabase.LoadAssetAtPath<UiKitImportConfig>(UiKitImportConfig.AssetPath);
            var listed = config != null ? new HashSet<string>(config.FileNames, StringComparer.Ordinal) : new HashSet<string>(StringComparer.Ordinal);
            return UnusedKitImages.Find(candidates, referenced, listed);
        }

        private static void Remove(IReadOnlyList<string> found)
        {
            var removed = new HashSet<string>(found, StringComparer.Ordinal);
            var trash = new List<string>(found);
            foreach (var guid in AssetDatabase.FindAssets(AtlasFilter))
            {
                var atlasPath = AssetDatabase.GUIDToAssetPath(guid);
                if (RemoveFromAtlas(atlasPath, removed))
                {
                    trash.Add(atlasPath);
                }
            }

            RemoveConfigEntries(removed);
            var failed = new List<string>();
            var isMoved = AssetDatabase.MoveAssetsToTrash(trash.ToArray(), failed);
            AssetDatabase.SaveAssets();
            foreach (var path in trash.Where(path => !failed.Contains(path)))
            {
                Debug.Log($"{CommandName}: moved {path} to the trash.");
            }

            foreach (var path in failed)
            {
                Debug.LogError($"{CommandName}: could not move {path} to the trash.");
            }

            if (isMoved && failed.Count == 0)
            {
                Debug.Log($"{CommandName}: done, {trash.Count} files moved to the trash.");
            }
        }

        // Takes the removed images out of the atlas at atlasPath; true when that leaves it empty, so it goes to the trash too.
        private static bool RemoveFromAtlas(string atlasPath, ICollection<string> removed)
        {
            if (!IsAtlas(atlasPath))
            {
                return false;
            }

            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            if (atlas == null)
            {
                return false;
            }

            var packables = atlas.GetPackables();
            var packablePaths = packables.Select(AssetDatabase.GetAssetPath).ToList();
            var toRemove = packables.Where(packable => removed.Contains(AssetDatabase.GetAssetPath(packable))).ToArray();
            if (toRemove.Length == 0)
            {
                return false;
            }

            var asset = SpriteAtlasAsset.Load(atlasPath);
            asset.Remove(toRemove);
            SpriteAtlasAsset.Save(asset, atlasPath);
            AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceSynchronousImport);
            foreach (var packable in toRemove)
            {
                Debug.Log($"{CommandName}: took {AssetDatabase.GetAssetPath(packable)} out of {atlasPath}.");
            }

            return UnusedKitImages.IsLeftEmpty(packablePaths, removed);
        }

        // Drops any kit config sprite entry that names a removed image (an asset saved before Module 46).
        private static void RemoveConfigEntries(ICollection<string> removed)
        {
            var config = AssetDatabase.LoadAssetAtPath<UiKitImportConfig>(UiKitImportConfig.AssetPath);
            if (config == null)
            {
                return;
            }

            var names = new HashSet<string>(removed.Select(path => path.Substring(path.LastIndexOf('/') + 1)), StringComparer.Ordinal);
            var serialized = new SerializedObject(config);
            var sprites = serialized.FindProperty(SpritesProperty);
            var isChanged = false;
            for (var i = sprites.arraySize - 1; i >= 0; i--)
            {
                var file = sprites.GetArrayElementAtIndex(i).FindPropertyRelative(FileProperty).stringValue;
                if (names.Contains(file))
                {
                    sprites.DeleteArrayElementAtIndex(i);
                    isChanged = true;
                    Debug.Log($"{CommandName}: removed {file} from {UiKitImportConfig.AssetPath}.");
                }
            }

            if (isChanged)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(config);
            }
        }

        private static bool IsAtlas(string path) => AtlasExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
    }
}
