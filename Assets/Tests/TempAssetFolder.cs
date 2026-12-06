using System;
using UnityEditor;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Temporary asset folders for the tests that write through the AssetDatabase (Module 47 fifth follow-up). Every test
    /// case gets its own folder, Assets/Tests/&lt;prefix&gt;_&lt;guid&gt;, never reused, so no case writes a path another
    /// case has just deleted: on Windows a file deleted a moment ago can stay locked (a file watcher or an antivirus scan),
    /// and writing the same .meta path then fails ("Cannot open file ... .meta for write"). A GUID makes the name unique
    /// without any static counter. <see cref="DeleteLeftovers"/> removes folders an earlier or aborted run left behind; it
    /// only ever looks at the direct subfolders of Assets/Tests whose name is the prefix itself (the old fixed folder) or
    /// the prefix followed by "_".
    /// </summary>
    internal static class TempAssetFolder
    {
        /// <summary>The folder every temporary test folder lives in.</summary>
        public const string Parent = "Assets/Tests";

        // Every temporary folder's name starts with this, so the clean-up can never match a real test folder.
        private const string RequiredPrefix = "Temp";
        private const string Separator = "_";

        /// <summary>A new, unused folder path for one test case: Assets/Tests/&lt;prefix&gt;_&lt;guid&gt;. Throws on a prefix not starting with "Temp".</summary>
        public static string NewPath(string prefix) => Parent + "/" + Checked(prefix) + Separator + Guid.NewGuid().ToString("N");

        /// <summary>
        /// Deletes every direct subfolder of Assets/Tests named <paramref name="prefix"/> or <paramref name="prefix"/>_...,
        /// the folders of an earlier or aborted run. Nothing else is touched. Throws on a prefix not starting with "Temp".
        /// </summary>
        public static void DeleteLeftovers(string prefix)
        {
            var name = Checked(prefix);
            foreach (var folder in AssetDatabase.GetSubFolders(Parent))
            {
                var child = folder.Substring(Parent.Length + 1);
                if (string.Equals(child, name, StringComparison.Ordinal) || child.StartsWith(name + Separator, StringComparison.Ordinal))
                {
                    AssetDatabase.DeleteAsset(folder);
                }
            }
        }

        /// <summary>Deletes <paramref name="path"/> when it is a folder (a test case's own folder at its end).</summary>
        public static void Delete(string path)
        {
            if (!string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static string Checked(string prefix)
        {
            if (string.IsNullOrEmpty(prefix) || !prefix.StartsWith(RequiredPrefix, StringComparison.Ordinal) || prefix.Contains("/"))
            {
                throw new ArgumentException($"A temporary folder prefix starts with \"{RequiredPrefix}\" and has no '/' (is '{prefix}').", nameof(prefix));
            }

            return prefix;
        }
    }
}
