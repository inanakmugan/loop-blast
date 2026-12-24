using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Art > Remove Liberation Sans (Module 54, D93): TextMesh Pro's sample font sits in a Resources folder, so
    /// it ships whether or not a text uses it. Once Apply Lighter Build Settings has made one of the game's fonts the
    /// default, this lists the sample's files in one confirmation dialog and moves them to the trash. It refuses while an
    /// asset still uses one of them. A second run finds nothing and changes nothing.
    /// </summary>
    public static class RemoveLiberationSans
    {
        /// <summary>The menu path.</summary>
        public const string MenuPath = "Loop Blast/Art/Remove Liberation Sans";

        /// <summary>
        /// TextMesh Pro's own shader graphs name the font's atlas as a preview texture. Nothing uses the graphs, so they do
        /// not hold the font back; without it their preview is empty.
        /// </summary>
        public const string UnusedGraphFolder = "Assets/TextMesh Pro/Shaders/";

        private const string CommandName = "Remove Liberation Sans";
        private const string GraphExtension = ".shadergraph";
        private const string AssetsRoot = "Assets/";
        private const string SourceFolder = "Assets/TextMesh Pro/Fonts";
        private const string FontFolder = "Assets/TextMesh Pro/Resources/Fonts & Materials";

        /// <summary>The sample font's files: the source, its licence, the two font assets and the two materials.</summary>
        public static IReadOnlyList<string> Files { get; } = new[]
        {
            SourceFolder + "/LiberationSans.ttf",
            SourceFolder + "/LiberationSans - OFL.txt",
            FontFolder + "/LiberationSans SDF.asset",
            FontFolder + "/LiberationSans SDF - Fallback.asset",
            FontFolder + "/LiberationSans SDF - Drop Shadow.mat",
            FontFolder + "/LiberationSans SDF - Outline.mat"
        };

        [MenuItem(MenuPath)]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var allPaths = AssetDatabase.GetAllAssetPaths();
            var found = Existing(allPaths);
            if (found.Count == 0)
            {
                Debug.Log($"{CommandName}: nothing to remove.");
                return;
            }

            var references = FindReferences(allPaths, path => AssetDatabase.GetDependencies(path, false));
            if (references.Count > 0)
            {
                var refusal = $"Still in use; nothing was removed. Run {LoopBlast.EditorTools.Release.LighterBuildSettings.MenuPath} first.\n\n"
                              + string.Join("\n", references);
                Debug.LogError($"{CommandName}: {refusal}");
                EditorUtility.DisplayDialog(CommandName, refusal, "OK");
                return;
            }

            // A folder that holds nothing else goes with its files.
            var trash = new List<string>(found);
            trash.AddRange(new[] { SourceFolder, FontFolder }.Where(folder => IsLeftEmpty(allPaths, folder)));
            var message = new StringBuilder();
            message.AppendLine("Move these to the trash?");
            message.AppendLine();
            foreach (var path in trash)
            {
                message.AppendLine(path);
            }

            if (!EditorUtility.DisplayDialog(CommandName, message.ToString(), "Move to trash", "Cancel"))
            {
                Debug.Log($"{CommandName}: cancelled; nothing changed.");
                return;
            }

            var failed = new List<string>();
            AssetDatabase.MoveAssetsToTrash(trash.ToArray(), failed);
            foreach (var path in trash.Where(path => !failed.Contains(path)))
            {
                Debug.Log($"{CommandName}: moved {path} to the trash.");
            }

            foreach (var path in failed)
            {
                Debug.LogError($"{CommandName}: could not move {path} to the trash.");
            }
        }

        /// <summary>The sample font's files among <paramref name="allPaths"/>.</summary>
        public static IReadOnlyList<string> Existing(IEnumerable<string> allPaths)
        {
            var known = new HashSet<string>(allPaths, StringComparer.Ordinal);
            return Files.Where(known.Contains).ToList();
        }

        /// <summary>
        /// One line per asset of <paramref name="allPaths"/> that uses one of the sample font's files, by
        /// <paramref name="dependenciesOf"/>; the files themselves and TextMesh Pro's unused shader graphs do not count.
        /// </summary>
        public static IReadOnlyList<string> FindReferences(IEnumerable<string> allPaths, Func<string, IEnumerable<string>> dependenciesOf)
        {
            var files = new HashSet<string>(Files, StringComparer.Ordinal);
            var lines = new List<string>();
            foreach (var path in allPaths)
            {
                if (!path.StartsWith(AssetsRoot, StringComparison.Ordinal) || files.Contains(path) || IsUnusedGraph(path))
                {
                    continue;
                }

                lines.AddRange(dependenciesOf(path).Where(files.Contains).Select(file => $"{path} uses {file}"));
            }

            return lines;
        }

        private static bool IsUnusedGraph(string path) =>
            path.StartsWith(UnusedGraphFolder, StringComparison.Ordinal) && path.EndsWith(GraphExtension, StringComparison.OrdinalIgnoreCase);

        private static bool IsLeftEmpty(IEnumerable<string> allPaths, string folder)
        {
            var isFolder = false;
            foreach (var path in allPaths)
            {
                isFolder |= path == folder;
                if (path.StartsWith(folder + "/", StringComparison.Ordinal) && !Files.Contains(path))
                {
                    return false;
                }
            }

            return isFolder;
        }
    }
}
