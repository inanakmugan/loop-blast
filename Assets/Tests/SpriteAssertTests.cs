using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.TestSupport;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 device fixes: the shared sprite check compares the asset (GUID, local file id, name, rect), not the managed
    /// wrapper, and still fails, naming both assets, when a different sprite is drawn. Needs Import UI Kit.
    /// </summary>
    public sealed class SpriteAssertTests
    {
        private const string UiKitPath = "Assets/Art/UI/UiKit.asset";
        private const int TextureSize = 4;

        private UiKitSet kit;
        private Texture2D texture;

        [SetUp]
        public void SetUp()
        {
            kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(UiKitPath);
            Assert.IsNotNull(kit, UiKitPath + " (run Loop Blast > Art > Import UI Kit)");
            texture = new Texture2D(TextureSize, TextureSize);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(texture);

        [Test]
        public void SameAsset_TheSameSprite_Passes()
        {
            var panel = kit.ToyPanelOf(DifficultyTier.Normal).Sprite;

            Assert.DoesNotThrow(() => SpriteAssert.SameAsset(panel, kit.ToyPanelOf(DifficultyTier.Normal).Sprite));
            Assert.DoesNotThrow(() => SpriteAssert.SameAsset(null, null));
            Assert.DoesNotThrow(() => SpriteAssert.NotSameAsset(panel, kit.ToyButtonYellow.Sprite));
        }

        // A wrong sprite still fails, and the message names both assets.
        [Test]
        public void SameAsset_ADifferentSprite_FailsNamingBoth()
        {
            var panel = kit.ToyPanelOf(DifficultyTier.Normal).Sprite;
            var button = kit.ToyButtonYellow.Sprite;

            var failure = Assert.Throws<AssertionException>(() => SpriteAssert.SameAsset(panel, button, "the frame"));

            StringAssert.Contains("the frame", failure.Message);
            StringAssert.Contains(panel.name, failure.Message);
            StringAssert.Contains(button.name, failure.Message);
            StringAssert.Contains(AssetDatabase.GetAssetPath(panel), failure.Message);
            StringAssert.Contains("guid", failure.Message);
            Assert.Throws<AssertionException>(() => SpriteAssert.SameAsset(panel, null));
            Assert.Throws<AssertionException>(() => SpriteAssert.NotSameAsset(panel, panel));
        }

        [Test]
        public void IsSameAsset_AnotherTierOfTheSameKind_Differs()
        {
            Assert.IsFalse(SpriteAssert.IsSameAsset(kit.ToyPanelOf(DifficultyTier.Normal).Sprite, kit.ToyPanelOf(DifficultyTier.Hard).Sprite));
        }

        // Sprites made at run time have no asset: Unity's object identity decides, and never against an asset sprite.
        [Test]
        public void IsSameAsset_RuntimeSprites_ByObjectIdentity()
        {
            var rect = new Rect(0f, 0f, TextureSize, TextureSize);
            var first = Sprite.Create(texture, rect, Vector2.zero);
            var second = Sprite.Create(texture, rect, Vector2.zero);
            try
            {
                Assert.IsTrue(SpriteAssert.IsSameAsset(first, first));
                Assert.IsFalse(SpriteAssert.IsSameAsset(first, second), "two sprites of one texture are two sprites");
                Assert.IsFalse(SpriteAssert.IsSameAsset(first, kit.ToyButtonYellow.Sprite));
                StringAssert.Contains("no asset", SpriteAssert.Describe(first));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }
    }
}
