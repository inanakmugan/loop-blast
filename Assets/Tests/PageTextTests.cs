using LoopBlast.Runtime;
using LoopBlast.TestSupport;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 46 (D81): every label on the five pages (Daily calendar, Pixel Pass, Win Streak, Shop, Leaderboard) uses one
    /// of the two text styles and meets its minimum: on cream and yellow cards navy Fredoka Bold in the plain body material
    /// (at least the card text size, 38 px), on colour white Lilita One with the outline (at least the note size, 34 px).
    /// No page keeps its own text colour or font. Needs Import UI Kit and Build Display Font.
    /// </summary>
    public sealed class PageTextTests
    {
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
        private const string UiIconsPath = "Assets/Art/UI/UiIcons.asset";
        private const string UiKitPath = "Assets/Art/UI/UiKit.asset";
        private const int ShopPacks = 6;
        private const int LeaderboardRows = 5;

        private UiConfig config;
        private UiKitSet kit;
        private SpriteLibrary sprites;
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(UiKitPath);
            Assert.IsNotNull(kit, UiKitPath + " (run Loop Blast > Art > Import UI Kit)");
            config = ScriptableObject.CreateInstance<UiConfig>();
            sprites = new SpriteLibrary(
                AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath), AssetDatabase.LoadAssetAtPath<GameplaySprites>(GameplaySpritesPath),
                AssetDatabase.LoadAssetAtPath<UiIconSet>(UiIconsPath), AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath), kit);
            root = new GameObject("PageTextTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            sprites?.Dispose();
            Object.DestroyImmediate(config);
        }

        [Test]
        public void DailyCalendar_EveryLabelInOneStyleAtItsMinimum() => AssertPage(new DailyRewardsDialogView(root.transform, sprites, config).Root);

        [Test]
        public void PixelPass_EveryLabelInOneStyleAtItsMinimum() => AssertPage(new PixelPassPageView(root.transform, sprites, config, 0).Root);

        [Test]
        public void WinStreak_EveryLabelInOneStyleAtItsMinimum() => AssertPage(new WinStreakPageView(root.transform, sprites, config, 0).Root);

        [Test]
        public void Shop_EveryLabelInOneStyleAtItsMinimum() => AssertPage(new ShopDialogView(root.transform, sprites, config, 0, ShopPacks).Root);

        [Test]
        public void Leaderboard_EveryLabelInOneStyleAtItsMinimum()
        {
            new LeaderboardPageView(root.transform, sprites, config, LeaderboardRows);
            AssertPage(root.transform.Find("Leaderboard"));
        }

        // D81: the Leaderboard is a panel like the Shop: the blue toy panel, the purple title plate, no ribbon and no band.
        [Test]
        public void Leaderboard_BluePanelAndTitlePlate_NoRibbonNoBand()
        {
            new LeaderboardPageView(root.transform, sprites, config, LeaderboardRows);
            var page = root.transform.Find("Leaderboard");

            SpriteAssert.SameAsset(kit.ToyPanelOf(LoopBlast.Meta.DifficultyTier.Normal).Sprite, page.Find("Frame").GetComponent<SpriteRenderer>().sprite);
            SpriteAssert.SameAsset(kit.ToyTitlePlateOf(LoopBlast.Meta.DifficultyTier.Normal).Sprite, page.Find("TitlePlate").GetComponent<SpriteRenderer>().sprite);
            Assert.IsNull(page.Find("Ribbon"));
            Assert.IsNull(page.Find("Header"));
            // Module 47 (D82): the slot is an AvatarBadgeView: the white disc, untinted, and a kit avatar on it.
            var disc = page.Find("Rows/Row0/Avatar/Disc").GetComponent<SpriteRenderer>();
            SpriteAssert.SameAsset(kit.ToyAvatarDisc.Sprite, disc.sprite);
            Assert.AreEqual(Color.white, disc.color, "untinted");
            var picture = page.Find("Rows/Row0/Avatar/Picture").GetComponent<SpriteRenderer>().sprite;
            Assert.IsTrue(IsKitAvatar(picture), "a kit avatar on the disc");
            SpriteAssert.SameAsset(kit.ToyCardOf(ToyCardImage.Cream).Sprite, page.Find("Rows/Row0/Card").GetComponent<SpriteRenderer>().sprite);
        }

        private bool IsKitAvatar(Sprite sprite)
        {
            for (var i = 0; i < UiKitSet.AvatarCount; i++)
            {
                if (sprite != null && sprite == kit.AvatarOf(i))
                {
                    return true;
                }
            }

            return false;
        }

        // Module 46 follow-up: the list area starts one stack gap under "Demo" and ends at the face's content edge; no covers.
        [Test]
        public void Leaderboard_ListAreaMarginsFollowTheStackGap_NoCovers()
        {
            new LeaderboardPageView(root.transform, sprites, config, LeaderboardRows);
            var page = root.transform.Find("Leaderboard");
            var area = config.LeaderboardListArea;

            var demo = page.Find("Demo");
            var demoBottom = demo.localPosition.y - UiLayout.LineHeight(config.DialogNoteFontSize) / 2f;
            Assert.AreEqual(demoBottom - config.DialogStackGap, area.yMax, 1e-4f, "one stack gap under the note");
            Assert.AreEqual(-UiLayout.ShopSize.y / 2f + config.DialogPadding.y, area.yMin, 1e-4f, "the face's content edge");
            Assert.IsNull(page.Find("TopCover"));
            Assert.IsNull(page.Find("BottomCover"));
        }

        // Module 46 follow-up: the Pixel Pass screen ends one padding under its last whole row; no covers.
        [Test]
        public void PixelPass_SizedToWholeRows_NoCovers()
        {
            var view = new PixelPassPageView(root.transform, sprites, config, 0).Root;
            var height = config.PixelPassScreenSize.y;
            var room = height - config.PixelPassListTopDrop - config.DialogPadding.y;
            var rows = PixelPassLayout.RowsThatFit(room, config.PassRowHeight, config.CardLip);

            Assert.Greater(rows, 0);
            Assert.AreEqual(PixelPassLayout.ContentHeight(rows, config.PassRowHeight, config.CardLip), room, 1e-4f, "no empty panel under the last row");
            Assert.LessOrEqual(height, config.EventScreenSize.y);
            Assert.IsNull(view.Find("HeaderCover"));
            Assert.IsNull(view.Find("BottomCover"));
        }

        // The Shop's tags sit on the toy navy plate with white text, at least 34 px.
        [Test]
        public void Shop_TagsOnTheNavyPlate()
        {
            var shop = new ShopDialogView(root.transform, sprites, config, 0, ShopPacks).Root;

            SpriteAssert.SameAsset(kit.ToyPlate.Sprite, shop.Find("Pack0/Tag").GetComponent<SpriteRenderer>().sprite);
            var tag = shop.Find("Pack0/TagText").GetComponent<TextMeshPro>();
            Assert.AreSame(kit.DisplayFont, tag.font);
            Assert.AreEqual(Color.white, tag.color);
            Assert.GreaterOrEqual(tag.fontSize, config.MinNoteFontSize);
        }

        private void AssertPage(Transform page)
        {
            Assert.IsNotNull(page);
            var texts = page.GetComponentsInChildren<TextMeshPro>(true);
            Assert.IsNotEmpty(texts);
            foreach (var text in texts)
            {
                var name = page.name + "/" + PathOf(text.transform, page);
                if (text.font == sprites.CardTextFont)
                {
                    Assert.AreSame(sprites.CardTextMaterial, text.fontSharedMaterial, name + ": the plain body material");
                    Assert.AreEqual(config.CardTextColor, text.color, name + ": navy");
                    Assert.GreaterOrEqual(text.fontSize, config.MinCardTextFontSize - 1e-4f, name + ": at least 38 px");
                    continue;
                }

                Assert.AreSame(kit.DisplayFont, text.font, name + ": the body font on cards or the display font on colour");
                Assert.IsTrue(text.fontSharedMaterial.IsKeywordEnabled(ShaderUtilities.Keyword_Outline), name + ": outlined on colour");
                Assert.AreEqual(Color.white, text.color, name + ": white on colour");
                Assert.GreaterOrEqual(text.fontSize, config.MinNoteFontSize - 1e-4f, name + ": at least 34 px");
            }
        }

        private static string PathOf(Transform transform, Transform page)
        {
            var path = transform.name;
            for (var parent = transform.parent; parent != null && parent != page; parent = parent.parent)
            {
                path = parent.name + "/" + path;
            }

            return path;
        }
    }
}
