using LoopBlast.EditorTools.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 40: the UI kit import settings' defaults and validation.</summary>
    public sealed class UiKitImportConfigTests
    {
        private UiKitImportConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiKitImportConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Defaults_NoErrors_EveryStretchablePartHasABorder()
        {
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(16, config.AlphaThreshold);
            Assert.AreEqual(128f, config.PixelsPerUnit);
            Assert.AreEqual(2048, config.AtlasMaxSize);
            Assert.AreEqual(new Vector4(168f, 0f, 104f, 0f), config.EntryOf(UiKitRecipe.Files.ButtonPlay).Border);
            Assert.AreEqual(new Vector4(72f, 0f, 72f, 0f), config.EntryOf(UiKitRecipe.Files.TopbarPill).Border);
            Assert.AreEqual(config.EntryOf(UiKitRecipe.Files.ButtonPlay).Border, config.EntryOf(UiKitRecipe.Files.ButtonGreen).Border);
            Assert.AreEqual(config.EntryOf(UiKitRecipe.Files.ButtonPlay).LongestSide, config.EntryOf(UiKitRecipe.Files.ButtonGreen).LongestSide);
            Assert.IsTrue(config.EntryOf(UiKitRecipe.Files.Path).IsBorderCut, "the path keeps its plain middle only");
            Assert.AreEqual(Vector4.zero, config.EntryOf(UiKitRecipe.Files.Path).Border);
            Assert.AreEqual(new Vector4(42f, 0f, 42f, 46f), config.EntryOf(UiKitRecipe.Files.TabbarBg).Border);
            Assert.AreEqual(new Vector4(96f, 16f, 96f, 88f), config.EntryOf(UiKitRecipe.Files.TabSelected).Border);
            Assert.AreEqual(Vector4.zero, config.EntryOf(UiKitRecipe.Files.MedallionDisc).Border);
            Assert.AreEqual(Vector4.zero, config.EntryOf(UiKitRecipe.Files.NodeCurrent).Border);
            Assert.AreEqual(config.EntryOf(UiKitRecipe.Files.NodeCurrent).LongestSide, config.EntryOf(UiKitRecipe.Files.NodeHard).LongestSide);
            Assert.AreEqual(config.EntryOf(UiKitRecipe.Files.NodeCurrent).LongestSide, config.EntryOf(UiKitRecipe.Files.NodeVeryHard).LongestSide);
        }

        [Test]
        public void Validate_BrokenValues_NamesTheFields()
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("alphaThreshold").intValue = 256;
            serialized.FindProperty("pixelsPerUnit").floatValue = 0f;
            serialized.FindProperty("atlasPadding").intValue = -1;
            serialized.FindProperty("atlasMaxSize").intValue = 1000;
            serialized.FindProperty("backgroundMaxSize").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("alphaThreshold", errors);
            StringAssert.Contains("pixelsPerUnit", errors);
            StringAssert.Contains("atlasPadding", errors);
            StringAssert.Contains("atlasMaxSize", errors);
            StringAssert.Contains("backgroundMaxSize", errors);
        }

        [Test]
        public void Validate_MissingRepeatedOrOversizedEntry_Named()
        {
            var serialized = new SerializedObject(config);
            var sprites = serialized.FindProperty("sprites");
            sprites.GetArrayElementAtIndex(0).FindPropertyRelative("file").stringValue = UiKitRecipe.Files.NodeWon;
            sprites.GetArrayElementAtIndex(6).FindPropertyRelative("longestSide").intValue = 5000;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("repeated", errors);
            StringAssert.Contains("no entry for " + UiKitRecipe.Files.NodeCurrent, errors);
            StringAssert.Contains("Apply UI Kit Import Defaults", errors);
            StringAssert.Contains(UiKitRecipe.Files.ButtonPlay, errors);
        }
    }
}
