using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.TestSupport;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 on the imported kit: the Level Select dialog's nodes, marks and scrolling; the settings panel with its
    /// Level Select button and the Level Select panel between the top bar and the tab bar at 9:16; the level screen's
    /// "Free play" tag clear of the title plate and the Dev button for every campaign level's label. The title row moves
    /// as one at every D61 aspect, so the tag's place against the plate and the buttons is the same on all of them. Needs
    /// Import UI Kit, Build Gameplay Sprites and Build Display Font.
    /// </summary>
    public sealed class LevelSelectDialogViewTests
    {
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
        private const string UiIconsPath = "Assets/Art/UI/UiIcons.asset";
        private const string UiKitPath = "Assets/Art/UI/UiKit.asset";
        private const float Tolerance = 1e-3f;

        private UiConfig config;
        private EffectsConfig effects;
        private UiKitSet kit;
        private SpriteLibrary sprites;
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(UiKitPath);
            Assert.IsNotNull(kit, UiKitPath + " (run Loop Blast > Art > Import UI Kit)");
            config = ScriptableObject.CreateInstance<UiConfig>();
            effects = AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath);
            sprites = new SpriteLibrary(
                AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath), AssetDatabase.LoadAssetAtPath<GameplaySprites>(GameplaySpritesPath),
                AssetDatabase.LoadAssetAtPath<UiIconSet>(UiIconsPath), effects, kit);
            root = new GameObject("LevelSelectDialogViewTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            sprites?.Dispose();
            Object.DestroyImmediate(config);
        }

        private LevelSelectDialogView View(LevelSelectPresenter presenter) =>
            new LevelSelectDialogView(root.transform, sprites, config, UiLayout.Sorting.DialogOver, presenter);

        [Test]
        public void Refresh_NewPlayer_EveryLevelItsTierColourNoneGrey()
        {
            var t = new UiTestSession();
            var presenter = new LevelSelectPresenter(t.Session, config.LevelSelectColumns);
            var view = View(presenter);
            view.Refresh(presenter, 0);

            Assert.AreEqual(t.Tiers.LevelCount, view.NodeCount);
            for (var level = 1; level <= view.NodeCount; level++)
            {
                var tier = t.Tiers.TierOf(level);
                var state = level == 1 ? MapNodeState.Current : MapNodeState.Won;
                SpriteAssert.SameAsset(kit.ToyNodeOf(state, tier).Sprite, view.NodeSprite(level), $"level {level}");
                SpriteAssert.NotSameAsset(kit.ToyNodeOf(MapNodeState.Locked, DifficultyTier.Normal).Sprite, view.NodeSprite(level), "never grey");
                Assert.IsTrue(view.IsNodeNumberShown(level), "every node shows its number");
                Assert.IsFalse(view.IsNodeCheckShown(level), "nothing won yet");
            }

            Assert.AreEqual(1, view.GlowLevel);
            Assert.AreEqual(LevelSelectPresenter.NoteText, view.Note.text);
        }

        [Test]
        public void Refresh_AfterThreeWins_ChecksBelowTheCurrentLevelAndItsGlow()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var presenter = new LevelSelectPresenter(t.Session, config.LevelSelectColumns);
            var view = View(presenter);
            view.Refresh(presenter, 0);

            for (var level = 1; level <= 3; level++)
            {
                Assert.IsTrue(view.IsNodeCheckShown(level), $"level {level}: the check beside its number");
                Assert.IsTrue(view.IsNodeNumberShown(level));
            }

            Assert.IsFalse(view.IsNodeCheckShown(4));
            Assert.IsFalse(view.IsNodeCheckShown(5), "beyond the current level: no check, same look otherwise");
            Assert.AreEqual(4, view.GlowLevel);
            SpriteAssert.SameAsset(kit.ToyNodeOf(MapNodeState.Current, t.Tiers.TierOf(4)).Sprite, view.NodeSprite(4));
        }

        [Test]
        public void Refresh_Focus_ItsRowShowsRowsOutsideTheListHidden()
        {
            var t = new UiTestSession();
            var presenter = new LevelSelectPresenter(t.Session, config.LevelSelectColumns);
            var view = View(presenter);
            var last = view.NodeCount;

            view.Refresh(presenter, last);

            Assert.IsTrue(view.IsNodeShown(last), "the last level's row");
            Assert.IsFalse(view.IsNodeShown(1), "the first row scrolled off");
            Assert.Greater(view.ScrollPosition, 0f);

            view.Refresh(presenter, 1);

            Assert.IsTrue(view.IsNodeShown(1));
            Assert.IsFalse(view.IsNodeShown(last));
            Assert.AreEqual(0f, view.ScrollPosition, Tolerance);
        }

        // The settings panel with Level Select, and the Level Select panel, between the top bar and the tab bar at 9:16.
        [Test]
        public void Panels_FitBetweenTheTopBarAndTheTabBarAt916()
        {
            var layout = MenuLayout.From(ScreenLayout.Reference, config.TabBarHeight, config.TabStripHeight, config.TabSelectedReach);
            var settings = new SettingsPanelView(root.transform, sprites, config, UiLayout.Sorting.Dialog);
            settings.Configure(PausePresenter.ForMap("1.0", config.SliderStep));

            Assert.IsTrue(settings.LevelSelectButton.Root.gameObject.activeSelf, "Level Select on the map's settings panel");
            AssertFits(layout, settings.PanelHeight, "the settings panel");
            AssertFits(layout, config.LevelSelectPanelSize.y, "the Level Select panel");

            settings.Configure(PausePresenter.ForLevel(LevelRun.FreePlay, "1.0", config.SliderStep));
            Assert.IsFalse(settings.LevelSelectButton.Root.gameObject.activeSelf, "never on a level's pause panel");
        }

        private void AssertFits(MenuLayout layout, float height, string what)
        {
            var center = layout.DialogCenter.y;
            var plateTop = center + DialogLayout.TitlePlateCenter(new Vector2(0f, height), config.DialogTitleDrop).y + config.DialogTitleFaceHeight / 2f;
            var top = Mathf.Max(center + height / 2f, plateTop);
            var bottom = center - height / 2f;
            Assert.LessOrEqual(top, layout.TopBar.yMin + Tolerance, $"{what} ({height} tall) reaches the top bar");
            Assert.GreaterOrEqual(bottom, layout.TabBar.yMax - Tolerance, $"{what} ({height} tall) reaches the tab bar");
        }

        // For every campaign level's label, the tag sits right of the plate, clear of it, of the Dev button and of the
        // reference edge, on the plate's row.
        [Test]
        public void FreePlayTag_EveryLevel_ClearOfThePlateAndTheTopButtons()
        {
            var hud = new HudView(root.transform, Vector2.zero, effects, new object(), sprites, config);
            hud.SetFreePlay(true);
            Assert.IsTrue(hud.IsFreePlayShown);
            var devLeft = Layout.DevButtonPosition.x - Layout.DevButtonSize.x / 2f;
            var pauseRight = config.PauseFaceCenter.x + config.PauseFaceWidth / 2f;
            for (var level = 1; level <= LevelTierTable.Default.LevelCount; level++)
            {
                hud.SetLevel(LevelLoader.Load(CampaignLevels.IdOf(level)));
                var tag = hud.FreePlayTagRect;
                var plate = hud.PlateRect;

                Assert.Greater(tag.xMin, plate.xMax, $"level {level}: the tag clears the plate");
                Assert.Less(tag.xMax, devLeft, $"level {level}: the tag clears the Dev button");
                Assert.LessOrEqual(tag.xMax, Layout.ReferenceHalfWidth, $"level {level}: inside the reference width");
                Assert.Greater(plate.xMin, pauseRight, $"level {level}: the plate clears the pause button");
                Assert.AreEqual(plate.center.y, tag.center.y, Tolerance, "on the plate's row");
                Assert.LessOrEqual(tag.yMax, Layout.ReferenceHalfHeight, "inside the reference height");
            }

            hud.SetFreePlay(false);
            Assert.IsFalse(hud.IsFreePlayShown);
        }
    }
}
