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
            Assert.IsNotNull(material, SpriteMaterialPath);
            Assert.IsNotNull(art, GameplaySpritesPath);
            Assert.IsNotNull(config, EffectsConfigPath);

            var sprites = new SpriteLibrary(material, art, config);
            var square = sprites.Square;
            Assert.IsTrue(square != null);
            Assert.IsNotNull(sprites.Counts);

            sprites.Dispose();
            Assert.DoesNotThrow(sprites.Dispose);

            Assert.IsTrue(square == null, "the generated square was destroyed");
            Assert.IsNull(sprites.Square);
            Assert.IsNull(sprites.Counts);
        }

        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
    }
}
