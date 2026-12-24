using LoopBlast.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 53 (D91): Loop Blast > Config > Turn Off HDR on copies of the project's render pipeline asset, and the
    /// project's own asset with HDR off (red until the command has been run once). Unity only; not in the CI list.
    /// </summary>
    public sealed class HdrSettingsTests
    {
        private RenderPipelineAsset copy;

        [TearDown]
        public void TearDown()
        {
            if (copy != null)
            {
                Object.DestroyImmediate(copy);
            }
        }

        private static RenderPipelineAsset ProjectAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(HdrSettings.AssetPath);
            Assert.IsNotNull(asset, HdrSettings.AssetPath);
            return asset;
        }

        private static bool IsHdrOn(RenderPipelineAsset asset) => new SerializedObject(asset).FindProperty(HdrSettings.HdrProperty).boolValue;

        // A copy with HDR set, so the tests do not depend on whether the command has been run.
        private RenderPipelineAsset NewCopy(bool isHdrOn)
        {
            copy = Object.Instantiate(ProjectAsset());
            var serialized = new SerializedObject(copy);
            serialized.FindProperty(HdrSettings.HdrProperty).boolValue = isHdrOn;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        [Test]
        public void Apply_HdrOn_TurnsItOffAndReportsIt()
        {
            var asset = NewCopy(true);

            var changes = HdrSettings.Apply(asset);

            Assert.AreEqual(1, changes.Count);
            Assert.IsFalse(IsHdrOn(asset));
        }

        [Test]
        public void Apply_HdrOff_ChangesNothing()
        {
            var asset = NewCopy(false);

            CollectionAssert.IsEmpty(HdrSettings.Apply(asset));
            Assert.IsFalse(IsHdrOn(asset));
        }

        [Test]
        public void ProjectAsset_HdrOff()
        {
            Assert.IsFalse(IsHdrOn(ProjectAsset()), "run " + HdrSettings.MenuPath);
        }
    }
}
