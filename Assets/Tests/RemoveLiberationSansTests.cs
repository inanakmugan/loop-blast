using System;
using System.Collections.Generic;
using LoopBlast.EditorTools;
using LoopBlast.EditorTools.Art;
using NUnit.Framework;
using UnityEditor;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 54 (D93): Loop Blast > Art > Remove Liberation Sans refuses while an asset uses the sample font, and the
    /// project no longer has it (the Project_ test is red until the command has been run once).
    /// </summary>
    public sealed class RemoveLiberationSansTests
    {
        private const string Graph = RemoveLiberationSans.UnusedGraphFolder + "TMP_SDF-URP Unlit.shadergraph";
        private const string Scene = "Assets/Scenes/Game.unity";

        // Only the listed asset uses the font; every other asset uses nothing.
        private static IReadOnlyList<string> FindWith(string user) =>
            RemoveLiberationSans.FindReferences(new[] { user, Scene, RemoveLiberationSans.Files[0], "Packages/x/y.asset" },
                path => path == user ? new[] { RemoveLiberationSans.Files[2] } : Array.Empty<string>());

        [Test]
        public void FindReferences_StillDefault_Refuses()
        {
            var references = FindWith(TmpEmojiSettings.SettingsPath);

            Assert.AreEqual(1, references.Count);
            StringAssert.StartsWith(TmpEmojiSettings.SettingsPath, references[0]);
        }

        // The font's own files use each other, and TextMesh Pro's shader graphs, which nothing uses, name its atlas.
        [Test]
        public void FindReferences_OwnFilesAndUnusedGraphs_DoNotCount()
        {
            CollectionAssert.IsEmpty(FindWith(RemoveLiberationSans.Files[3]));
            CollectionAssert.IsEmpty(FindWith(Graph));
        }

        // What makes it safe to let the graphs pass: no other asset uses one of them.
        [Test]
        public void Project_UnusedGraphs_AreUnused()
        {
            foreach (var path in AssetDatabase.GetAllAssetPaths())
            {
                if (!path.StartsWith("Assets/", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (var used in AssetDatabase.GetDependencies(path, false))
                {
                    Assert.IsFalse(used != path && used.StartsWith(RemoveLiberationSans.UnusedGraphFolder, StringComparison.Ordinal)
                                   && used.EndsWith(".shadergraph", StringComparison.Ordinal), $"{path} uses {used}");
                }
            }
        }

        [Test]
        public void Project_LiberationSans_IsGone()
        {
            CollectionAssert.IsEmpty(RemoveLiberationSans.Existing(AssetDatabase.GetAllAssetPaths()), "run " + RemoveLiberationSans.MenuPath);
        }
    }
}
