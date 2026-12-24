using LoopBlast.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 54 (D93): Loop Blast > Config > Turn Off SRP Batcher and its way back, on copies of the project's render
    /// pipeline asset, and the project's own asset with the batcher off (red until the command has been run once).
    /// </summary>
    public sealed class BatcherSettingsTests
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
            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(BatcherSettings.AssetPath);
            Assert.IsNotNull(asset, BatcherSettings.AssetPath);
            return asset;
        }

        private static bool IsBatcherOn(RenderPipelineAsset asset) =>
            new SerializedObject(asset).FindProperty(BatcherSettings.BatcherProperty).boolValue;

        // A copy with the batcher set, so the tests do not depend on whether the command has been run.
        private RenderPipelineAsset NewCopy(bool isOn)
        {
            copy = Object.Instantiate(ProjectAsset());
            var serialized = new SerializedObject(copy);
            serialized.FindProperty(BatcherSettings.BatcherProperty).boolValue = isOn;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        [Test]
        public void Apply_Off_ChangesOnce()
        {
            var asset = NewCopy(true);

            Assert.AreEqual(1, BatcherSettings.Apply(asset, false).Count);
            Assert.IsFalse(IsBatcherOn(asset));
            CollectionAssert.IsEmpty(BatcherSettings.Apply(asset, false));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Apply_AlreadySet_ChangesNothing(bool isOn)
        {
            var asset = NewCopy(isOn);

            CollectionAssert.IsEmpty(BatcherSettings.Apply(asset, isOn));
            Assert.AreEqual(isOn, IsBatcherOn(asset));
        }

        [Test]
        public void Apply_OnAfterOff_Restores()
        {
            var asset = NewCopy(true);
            BatcherSettings.Apply(asset, false);

            Assert.AreEqual(1, BatcherSettings.Apply(asset, true).Count);
            Assert.IsTrue(IsBatcherOn(asset));
        }

        [Test]
        public void Project_SrpBatcher_IsOff()
        {
            Assert.IsFalse(IsBatcherOn(ProjectAsset()), "run " + BatcherSettings.OffMenuPath);
        }
    }
}
