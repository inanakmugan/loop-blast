using LoopBlast.EditorTools;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 52: Loop Blast > Config > Turn Off TMP Emoji. No text in the game uses TMP sprite tags or emoji, so TMP
    /// Settings has no default sprite asset and emoji support off, and the EmojiOne sample is not part of the build.
    /// </summary>
    public sealed class TmpEmojiSettingsTests
    {
        private TMP_Settings settings;
        private TMP_SpriteAsset spriteAsset;

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<TMP_Settings>();
            spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            var serialized = new SerializedObject(settings);
            serialized.FindProperty(TmpEmojiSettings.DefaultSpriteAssetProperty).objectReferenceValue = spriteAsset;
            serialized.FindProperty(TmpEmojiSettings.EmojiSupportProperty).boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(spriteAsset);
        }

        [Test]
        public void Apply_SpriteAssetAndEmojiOn_BothClearedTwoChanges()
        {
            var changes = TmpEmojiSettings.Apply(settings);

            Assert.AreEqual(2, changes.Count, string.Join("\n", changes));
            var serialized = new SerializedObject(settings);
            Assert.IsNull(serialized.FindProperty(TmpEmojiSettings.DefaultSpriteAssetProperty).objectReferenceValue);
            Assert.IsFalse(serialized.FindProperty(TmpEmojiSettings.EmojiSupportProperty).boolValue);
        }

        // Compare before save: a second run changes nothing and reports nothing.
        [Test]
        public void Apply_Twice_SecondChangesNothing()
        {
            TmpEmojiSettings.Apply(settings);

            CollectionAssert.IsEmpty(TmpEmojiSettings.Apply(settings));
        }

        // The project's own settings, after the owner has run the command: nothing reaches the EmojiOne sample.
        [Test]
        public void ProjectSettings_NoDefaultSpriteAsset_EmojiSupportOff()
        {
            var project = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpEmojiSettings.SettingsPath);
            Assert.IsNotNull(project, TmpEmojiSettings.SettingsPath);
            var serialized = new SerializedObject(project);
            Assert.IsNull(serialized.FindProperty(TmpEmojiSettings.DefaultSpriteAssetProperty).objectReferenceValue,
                "run " + TmpEmojiSettings.MenuPath);
            Assert.IsFalse(serialized.FindProperty(TmpEmojiSettings.EmojiSupportProperty).boolValue, "run " + TmpEmojiSettings.MenuPath);
        }
    }
}
