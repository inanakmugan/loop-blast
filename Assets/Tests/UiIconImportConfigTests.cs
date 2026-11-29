using LoopBlast.EditorTools.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 39: the UI icon import settings' defaults and validation.</summary>
    public sealed class UiIconImportConfigTests
    {
        private UiIconImportConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiIconImportConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Defaults_SpecValues_NoErrors()
        {
            Assert.AreEqual(256, config.OutputSize);
            Assert.AreEqual(8, config.AlphaThreshold);
            Assert.AreEqual(FilterMode.Bilinear, config.FilterMode);
            Assert.AreEqual(TextureImporterCompression.Compressed, config.AtlasCompression);
            Assert.IsFalse(config.AtlasCrunchedCompression);
            CollectionAssert.IsEmpty(config.Validate());
        }

        [Test]
        public void Validate_BrokenValues_NamesTheFields()
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("outputSize").intValue = 300;
            serialized.FindProperty("alphaThreshold").intValue = 256;
            serialized.FindProperty("atlasPadding").intValue = -1;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("outputSize", errors);
            StringAssert.Contains("alphaThreshold", errors);
            StringAssert.Contains("atlasPadding", errors);
        }

        [Test]
        public void Validate_AtlasTooSmallForNineIcons_Named()
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("atlasMaxSize").intValue = 512;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("atlasMaxSize", string.Join(" ", config.Validate()));
        }
    }
}
