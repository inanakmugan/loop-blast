using LoopBlast.Runtime;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 (D85): the map's Dev button exists only when the app root asks for it (development builds,
    /// <see cref="DevGate.HasDevPanel"/>); built as the release build builds it, the map has no Dev button. Needs Import
    /// UI Kit and Build Display Font, as the other view tests.
    /// </summary>
    public sealed class MapViewDevButtonTests
    {
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
        private const string UiIconsPath = "Assets/Art/UI/UiIcons.asset";
        private const string UiKitPath = "Assets/Art/UI/UiKit.asset";
        private const string DevButtonPath = "Map/Page/Dev";

        private UiConfig config;
        private SpriteLibrary sprites;
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(UiKitPath);
            Assert.IsNotNull(kit, UiKitPath + " (run Loop Blast > Art > Import UI Kit)");
            config = ScriptableObject.CreateInstance<UiConfig>();
            sprites = new SpriteLibrary(
                AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath), AssetDatabase.LoadAssetAtPath<GameplaySprites>(GameplaySpritesPath),
                AssetDatabase.LoadAssetAtPath<UiIconSet>(UiIconsPath), AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath), kit);
            root = new GameObject("MapViewDevButtonTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            sprites?.Dispose();
            Object.DestroyImmediate(config);
        }

        [Test]
        public void MapView_ReleaseBuild_NoDevButton()
        {
            Build(DevGate.HasDevPanel(false));

            Assert.IsNotNull(root.transform.Find("Map/Page/Play"), "the map itself is built");
            Assert.IsNull(root.transform.Find(DevButtonPath), "no Dev button in a release build");
        }

        [Test]
        public void MapView_DevelopmentBuild_HasDevButton()
        {
            Build(DevGate.HasDevPanel(true));

            Assert.IsNotNull(root.transform.Find(DevButtonPath));
        }

        private void Build(bool hasDevButton)
        {
            var test = new UiTestSession();
            new MapView(root.transform, sprites, config, new MapPresenter(test.Session), hasDevButton);
        }
    }
}
