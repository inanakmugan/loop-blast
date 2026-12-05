using System.Linq;
using System.Reflection;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>R1 (Module 30): SpriteLibrary is an instance with no static state.</summary>
    public sealed class SpriteLibraryTests
    {
        private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // CLAUDE.md "No mutable statics": only consts may be static fields; no static property holds a resource.
        [Test]
        public void SpriteLibrary_NoStaticFieldsOrProperties()
        {
            var type = typeof(SpriteLibrary);

            var fields = type.GetFields(AnyStatic).Where(field => !field.IsLiteral).Select(field => field.Name).ToList();
            var properties = type.GetProperties(AnyStatic).Select(property => property.Name).ToList();

            CollectionAssert.IsEmpty(fields, "static fields");
            CollectionAssert.IsEmpty(properties, "static properties");
        }

        // The library is created and released by its owner (GameBootstrap), not used as a static service.
        [Test]
        public void SpriteLibrary_IsADisposableInstanceType()
        {
            var type = typeof(SpriteLibrary);

            Assert.IsFalse(type.IsAbstract && type.IsSealed, "not a static class");
            Assert.IsTrue(typeof(System.IDisposable).IsAssignableFrom(type));
        }

        // Module 30 condition: an instance built from the project's assets releases what it made, and a second
        // Dispose does nothing.
        [Test]
        public void Dispose_Twice_ReleasesOnceAndDoesNotThrow()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            var art = AssetDatabase.LoadAssetAtPath<GameplaySprites>(GameplaySpritesPath);
            var config = AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath);
            var icons = AssetDatabase.LoadAssetAtPath<UiIconSet>(UiIconsPath);
            Assert.IsNotNull(material, SpriteMaterialPath);
            Assert.IsNotNull(art, GameplaySpritesPath);
            Assert.IsNotNull(config, EffectsConfigPath);
            Assert.IsNotNull(icons, UiIconsPath + " (run Loop Blast > Art > Import UI Icons)");

            var sprites = new SpriteLibrary(material, art, icons, config);
            var square = sprites.Square;
            Assert.IsTrue(square != null);
            Assert.IsNotNull(sprites.Counts);
            Assert.AreSame(icons, sprites.Icons);

            sprites.Dispose();
            Assert.DoesNotThrow(sprites.Dispose);

            Assert.IsTrue(square == null, "the generated square was destroyed");
            Assert.IsNull(sprites.Square);
            Assert.IsNull(sprites.Counts);
            Assert.IsTrue(icons != null, "the icon set is an asset and stays");
        }

        // Module 39: the views cannot draw without the icons, so a missing or incomplete set is refused by name.
        [Test]
        public void Constructor_NoOrIncompleteIconSet_ThrowsNamingTheCommand()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            var art = AssetDatabase.LoadAssetAtPath<GameplaySprites>(GameplaySpritesPath);
            var config = AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath);
            var empty = ScriptableObject.CreateInstance<UiIconSet>();
            try
            {
                var none = Assert.Throws<System.InvalidOperationException>(() => new SpriteLibrary(material, art, null, config));
                StringAssert.Contains("Import UI Icons", none.Message);
                var incomplete = Assert.Throws<System.InvalidOperationException>(() => new SpriteLibrary(material, art, empty, config));
                StringAssert.Contains("coin", incomplete.Message);
                StringAssert.Contains("Import UI Icons", incomplete.Message);
            }
            finally
            {
                Object.DestroyImmediate(empty);
            }
        }

        // Module 40: no kit is fine (a test without dialogs), an incomplete one is refused by name.
        [Test]
        public void Constructor_IncompleteKit_ThrowsNamingTheCommands()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            var art = AssetDatabase.LoadAssetAtPath<GameplaySprites>(GameplaySpritesPath);
            var config = AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath);
            var icons = AssetDatabase.LoadAssetAtPath<UiIconSet>(UiIconsPath);
            var empty = ScriptableObject.CreateInstance<UiKitSet>();
            try
            {
                var incomplete = Assert.Throws<System.InvalidOperationException>(() => new SpriteLibrary(material, art, icons, config, empty));
                StringAssert.Contains("toyButtonYellow", incomplete.Message);
                StringAssert.Contains("toyCardYellow", incomplete.Message);
                StringAssert.Contains("Import UI Kit", incomplete.Message);
                StringAssert.Contains("Build Display Font", incomplete.Message);
            }
            finally
            {
                Object.DestroyImmediate(empty);
            }
        }

        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
        private const string UiIconsPath = "Assets/Art/UI/UiIcons.asset";
    }
}
