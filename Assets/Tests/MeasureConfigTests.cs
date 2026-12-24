using LoopBlast.EditorTools.Capture;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 54: the settings of Measure Performance.</summary>
    public sealed class MeasureConfigTests
    {
        private MeasureConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<MeasureConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Validate_Defaults_NoErrors() => Assert.IsEmpty(config.Validate());

        [TestCase("countedRuns", 0)]
        [TestCase("leadInFrames", -1)]
        [TestCase("stillFrames", 0)]
        [TestCase("busyFrames", 0)]
        [TestCase("maxDiscardedRuns", -1)]
        [TestCase("largestLevelsPercent", 0)]
        [TestCase("largestLevelsPercent", 101)]
        public void Validate_ValueOutOfRange_NamesTheField(string field, int value)
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty(field).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var errors = config.Validate();
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains(field, errors[0]);
        }

        [Test]
        public void ProjectAsset_Exists_AndIsValid()
        {
            var asset = AssetDatabase.LoadAssetAtPath<MeasureConfig>(MeasureConfig.AssetPath);
            Assert.IsNotNull(asset, "run " + MeasureConfigDefaults.MenuPath);
            Assert.IsEmpty(asset.Validate());
        }
    }
}
