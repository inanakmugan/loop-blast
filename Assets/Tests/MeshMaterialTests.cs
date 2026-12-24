using System.Collections.Generic;
using System.IO;
using System.Linq;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 54: Unity fills the per-sprite tint and flip only for SpriteRenderers. A MeshRenderer whose shader reads them
    /// gets whatever stands there once the SRP Batcher is off (the Snake's body was invisible), so no mesh of the game may
    /// draw with such a shader. Needs Loop Blast > Art > Build Gameplay Sprites.
    /// </summary>
    public sealed class MeshMaterialTests
    {
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
        private const string UiIconsPath = "Assets/Art/UI/UiIcons.asset";
        private const string ScriptsFolder = "Assets/Scripts";

        // The two values, and the functions and macro names through which the package's own include files read them.
        private static readonly string[] PerSpriteNames =
        {
            "unity_SpriteColor", "unity_SpriteProps", "unity_SpriteFlip", "SetUpSpriteInstanceProperties"
        };

        private EffectsConfig effects;
        private SpriteLibrary sprites;
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            effects = AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath);
            sprites = new SpriteLibrary(
                AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath), AssetDatabase.LoadAssetAtPath<GameplaySprites>(GameplaySpritesPath),
                AssetDatabase.LoadAssetAtPath<UiIconSet>(UiIconsPath), effects);
            root = new GameObject("MeshMaterialTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            sprites?.Dispose();
        }

        // The Snake's body and shadow, and the texts, which TextMesh Pro draws with a MeshRenderer as well.
        [Test]
        public void MeshRenderers_SnakeAndTexts_ShaderReadsNoPerSpriteValue()
        {
            var snake = new SnakeView(root.transform, effects, this, sprites);
            snake.Show(new[] { Vector2.right, Vector2.zero, Vector2.left }, 3, 1f, Color.green);
            sprites.MakeText(root.transform, "Text", 1f, 0);
            sprites.MakeNumberText(root.transform, "NumberText", 1f, 0);
            sprites.MakeUiText(root.transform, "UiText", 1f, 0);

            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);

            Assert.AreEqual(5, renderers.Length, "body, shadow and three texts");
            foreach (var renderer in renderers)
            {
                CollectionAssert.IsEmpty(PerSpriteNamesIn(renderer.sharedMaterial), renderer.name);
            }
        }

        // The check itself sees the values where they are: both sprite shaders read them.
        [Test]
        public void SpriteShaders_ReadThePerSpriteValues()
        {
            CollectionAssert.IsNotEmpty(PerSpriteNamesIn(sprites.TintedMaterial));
            CollectionAssert.IsNotEmpty(PerSpriteNamesIn(sprites.SpriteMaterial));
        }

        // A new mesh in the game must come through MakeMesh, and its view must be added to the test above.
        [Test]
        public void MeshRenderers_AreMadeOnlyForTheSnake()
        {
            var sources = Directory.GetFiles(ScriptsFolder, "*.cs", SearchOption.AllDirectories);

            CollectionAssert.AreEquivalent(new[] { "SpriteLibrary.cs" }, FilesWith(sources, "AddComponent<MeshRenderer>"));
            CollectionAssert.AreEquivalent(new[] { "SnakeView.cs" }, FilesWith(sources, "SpriteLibrary.MakeMesh("));
        }

        // A shadow stays black: no gloss, while the body shows it. Both show the body's texture.
        [Test]
        public void SnakeMaterials_BodyHasGloss_ShadowHasNone()
        {
            Assert.AreEqual(1f, sprites.SnakeMaterial.GetFloat("_Gloss"));
            Assert.AreEqual(0f, sprites.SnakeShadowMaterial.GetFloat("_Gloss"));
            Assert.AreEqual(sprites.Art.SnakeBody, sprites.SnakeMaterial.mainTexture);
            Assert.AreEqual(sprites.Art.SnakeBody, sprites.SnakeShadowMaterial.mainTexture);
        }

        private static List<string> PerSpriteNamesIn(Material material)
        {
            var path = AssetDatabase.GetAssetPath(material.shader);
            Assert.IsNotEmpty(path, material.name + ": its shader is a file that can be read");
            var source = File.ReadAllText(FileUtil.GetPhysicalPath(path));
            return PerSpriteNames.Where(name => source.Contains(name)).ToList();
        }

        private static List<string> FilesWith(IEnumerable<string> files, string text) =>
            files.Where(file => File.ReadAllText(file).Contains(text)).Select(Path.GetFileName).ToList();
    }
}
