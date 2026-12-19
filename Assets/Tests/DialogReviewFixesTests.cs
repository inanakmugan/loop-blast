using System.IO;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using LoopBlast.TestSupport;
using LoopBlast.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 41 review fixes on the imported kit: the intro card sized to its content with "Got it" and its art
    /// filling the box, the settings panel sized to its content, the larger chest amounts, the Credits pages and the
    /// loss overlay's body. Needs Import UI Kit, Build Gameplay Sprites and Build Display Font.
    /// </summary>
    public sealed class DialogReviewFixesTests
    {
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
        private const string UiIconsPath = "Assets/Art/UI/UiIcons.asset";
        private const string UiKitPath = "Assets/Art/UI/UiKit.asset";
        private const string TutorialsPath = "Assets/Resources/Tutorial/tutorials.json";
        private const string CreditsPath = "Assets/Resources/Credits.txt";
        private const float Epsilon = 1e-3f;

        private UiConfig config;
        private EffectsConfig effects;
        private SpriteLibrary sprites;
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(UiKitPath);
            Assert.IsNotNull(kit, UiKitPath + " (run Loop Blast > Art > Import UI Kit)");
            config = ScriptableObject.CreateInstance<UiConfig>();
            effects = AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath);
            sprites = new SpriteLibrary(
                AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath), AssetDatabase.LoadAssetAtPath<GameplaySprites>(GameplaySpritesPath),
                AssetDatabase.LoadAssetAtPath<UiIconSet>(UiIconsPath), effects, kit);
            root = new GameObject("DialogReviewFixesTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            sprites?.Dispose();
            Object.DestroyImmediate(config);
        }

        // ---- intro cards ----

        [Test]
        public void IntroCard_TitleLargerThanTheLine_GotItInsteadOfTapToContinue()
        {
            var view = Intro(Card(16));

            Assert.AreEqual(config.IntroTitleFontSize, Text(view.Root, "Name").fontSize);
            Assert.Greater(Text(view.Root, "Name").fontSize, Text(view.Root, "Line").fontSize + 2f, "clearly larger");
            var gotIt = view.Root.Find("GotIt");
            Assert.IsNotNull(gotIt);
            Assert.IsTrue(gotIt.gameObject.activeSelf);
            Assert.AreEqual(IntroCard.GotItLabel, gotIt.GetComponentInChildren<TextMeshPro>(true).text);
            Assert.IsNull(view.Root.Find("Hint"), "no \"Tap to continue\" text");
        }

        // The card is as tall as its content: one gap under the ribbon, between the parts, and above the frame's face.
        [Test]
        public void IntroCard_SizedToContent_EvenGapAboveTheFrame()
        {
            var view = Intro(Card(16));
            var height = Frame(view.Root).y;
            var button = view.Root.Find("GotIt").localPosition.y;

            var buttonBottom = button - config.DialogButtonSize.y / 2f - UiLayout.ButtonShadowDrop;
            Assert.AreEqual(-height / 2f + config.DialogPadding.y + config.DialogStackGap, buttonBottom, Epsilon, "one gap above the panel's padding");

            // Module 45 follow-up: measured between drawn edges. The card renderer sits half its lip under its face (the
            // toy placement), so the face is found from the renderer and the card part's lip; the plate's lip counts too.
            var face = config.FeaturePictureBox + 2f * config.CardPadding;
            var cardRenderer = view.Root.Find("PictureCard");
            var part = sprites.Kit.ToyCardCream;
            var cardFaceCenter = cardRenderer.localPosition.y + part.Lip / 2f * cardRenderer.localScale.y / part.Sprite.pixelsPerUnit;
            var cardTop = cardFaceCenter + face / 2f;
            var cardLipBottom = cardFaceCenter - face / 2f - config.CardLip;
            var name = view.Root.Find("Name").localPosition.y;
            var titleHalf = UiLayout.LineHeight(config.IntroTitleFontSize) / 2f;
            var plateDrawnBottom = height / 2f - config.DialogTitleDrop - config.DialogTitleFaceHeight / 2f - config.DialogTitleLip;
            Assert.AreEqual(config.DialogStackGap, plateDrawnBottom - (name + titleHalf), Epsilon, "a gap under the title plate's lip");
            Assert.AreEqual(config.DialogStackGap, name - titleHalf - cardTop, Epsilon, "a gap under the title");
            var line = Text(view.Root, "Line");
            var lineTop = line.transform.localPosition.y + line.rectTransform.sizeDelta.y / 2f;
            Assert.AreEqual(config.DialogStackGap, cardLipBottom - lineTop, Epsilon, "a gap under the card's lip");
        }

        // A booster card with its gift adds the "1 free" line and one more gap.
        [Test]
        public void IntroCard_FreeLine_OneLineAndAGapTaller()
        {
            var booster = Card(4);
            Assert.IsTrue(booster.IsBooster && booster.HasFreeGift, "the Add Tray card with its gift");
            var view = Intro(booster);

            Assert.IsTrue(view.Root.Find("Free").gameObject.activeSelf);
            Assert.AreEqual(config.ButtonTextColor, Text(view.Root, "Free").color, "Module 45: white on the panel, not green");
            var free = view.Root.Find("Free").localPosition.y;
            var button = view.Root.Find("GotIt").localPosition.y;
            Assert.Greater(free, button, "the gift above the button");
        }

        // Wide art fills the art card's width up to introArtFill; the aspect ratio stays.
        [Test]
        public void IntroCard_DoorArt_FillsTheCardWidth()
        {
            var view = Intro(Card(16));

            var art = view.ArtBoundsOnCard;
            Assert.AreEqual(view.ArtBox.x * config.IntroArtFill, art.width, 0.05f, "the Door fills the width");
            Assert.Less(art.height, view.ArtBox.y * config.IntroArtFill);
            Assert.AreEqual(view.Root.Find("PictureCard").localPosition.y, art.center.y, 0.05f, "centred on its card");
            Assert.AreEqual(0f, art.center.x, 0.05f);
        }

        // Every feature and map card in tutorials.json: the art fills the art card up to introArtFill on its limiting side,
        // never more on the other, every part kind is measured, and every part is drawn under the one picture root.
        [Test]
        public void IntroCard_EveryPictureInTheData_FillsItsBox()
        {
            var script = TutorialScriptJson.Read(File.ReadAllText(TutorialsPath));
            var cards = 0;
            foreach (var feature in script.FeatureCards)
            {
                var level = LevelOf(feature);
                AssertFills(Intro(Card(level)), feature.Title);
                cards++;
            }

            for (var i = 0; i < script.MapCards.Count; i++)
            {
                var card = MapCard(script, script.MapCards[i]);
                AssertFills(Intro(card), card.Title);
                cards++;
            }

            Assert.AreEqual(script.FeatureCards.Count + script.MapCards.Count, cards);
        }

        [Test]
        public void IntroCard_Snake_DrawnUnderThePictureRoot()
        {
            var view = Intro(Card(UnlockSchedule.Default.LevelOf(Feature.Snake)));

            Assert.IsNotNull(view.Root.Find("Picture/Snake"), "scaled with the rest of the art");
            Assert.AreEqual(view.ArtBox.x * config.IntroArtFill, view.ArtBoundsOnCard.width, 0.05f, "the Snake fills the width");
        }

        [Test]
        public void SpriteOf_Gift_TheMapsDailyIcon()
        {
            SpriteAssert.SameAsset(sprites.Icons.Gift, IntroCardView.SpriteOf(sprites, PictureSprite.Gift, out var isTinted));
            Assert.IsFalse(isTinted);
        }

        [Test]
        public void TutorialData_DailyRewardsCard_TheGift()
        {
            var script = TutorialScriptJson.Read(File.ReadAllText(TutorialsPath));
            var daily = script.MapCards[0];

            Assert.AreEqual(Feature.DailyRewards, daily.Features[0]);
            Assert.AreEqual(1, daily.Picture.Count);
            Assert.AreEqual(PictureSprite.Gift, daily.Picture[0].Sprite);
        }

        // ---- settings and pause panel ----

        [Test]
        public void SettingsPanel_Map_VersionOneGapAboveTheFrameCreditsAboveIt()
        {
            var view = new SettingsPanelView(root.transform, sprites, config, 0);
            view.Configure(PausePresenter.ForMap("1.0", config.SliderStep));
            var height = Frame(view.Root).y;

            var version = view.Root.Find("Version").localPosition.y;
            Assert.AreEqual(-height / 2f + config.DialogPadding.y + config.DialogStackGap + UiLayout.LineHeight(config.DialogNoteFontSize) / 2f,
                version, Epsilon);
            Assert.AreEqual(config.DialogNoteFontSize, Text(view.Root, "Version").fontSize, "Module 45 follow-up: a 34 px note");
            Assert.AreEqual(config.CardTextFontSize, Text(view.Root, "MusicLabel").fontSize, "Module 45 follow-up: 38 px on the card");
            var credits = view.Root.Find("Credits");
            Assert.IsTrue(credits.gameObject.activeSelf);
            Assert.Greater(credits.localPosition.y - config.WideButtonSize.y / 2f - UiLayout.ButtonShadowDrop, version, "Credits above the version");
            Assert.Less(height, UiLayout.PausePanelSize.y, "no empty space under Credits");
        }

        // Module 45 follow-up: the pause panel's visible gaps between drawn edges: the plate's lip, Resume, Restart, Map,
        // the rows card (face and lip), the version line, the padding.
        [Test]
        public void SettingsPanel_PauseInLevel_OneEvenVisibleGap()
        {
            var view = new SettingsPanelView(root.transform, sprites, config, 0);
            view.Configure(PausePresenter.ForLevel(LevelRun.Campaign, "1.0", config.SliderStep));
            var height = Frame(view.Root).y;
            var gap = config.DialogStackGap;
            var button = config.WideButtonSize.y;
            var drop = UiLayout.ButtonShadowDrop;

            var resume = view.Root.Find("Resume").localPosition.y;
            var plateDrawnBottom = height / 2f - config.DialogTitleDrop - config.DialogTitleFaceHeight / 2f - config.DialogTitleLip;
            Assert.AreEqual(gap, plateDrawnBottom - (resume + button / 2f), Epsilon, "the plate's lip to Resume");
            var leave = view.Root.Find("Return").localPosition.y;
            var cardRenderer = view.Root.Find("RowsCard");
            var part = sprites.Kit.ToyCardCream;
            var ppu = part.Sprite.pixelsPerUnit;
            var faceHeight = cardRenderer.GetComponent<SpriteRenderer>().size.y * cardRenderer.localScale.y - (2f * part.Room + part.Lip) / ppu * cardRenderer.localScale.y;
            var faceCenter = cardRenderer.localPosition.y + part.Lip / 2f * cardRenderer.localScale.y / ppu;
            Assert.AreEqual(gap, leave - button / 2f - drop - (faceCenter + faceHeight / 2f), Epsilon, "Map's lip to the rows card");
            var version = view.Root.Find("Version").localPosition.y;
            Assert.AreEqual(gap, faceCenter - faceHeight / 2f - config.CardLip - (version + UiLayout.LineHeight(config.DialogNoteFontSize) / 2f), Epsilon,
                "the card's lip to the version line");
        }

        [Test]
        public void SettingsPanel_PauseInLevel_SizedToItsOwnRows()
        {
            var view = new SettingsPanelView(root.transform, sprites, config, 0);
            view.Configure(PausePresenter.ForLevel(LevelRun.Campaign, "1.0", config.SliderStep));
            var pause = Frame(view.Root).y;
            Assert.IsFalse(view.Root.Find("Credits").gameObject.activeSelf, "no Credits in a level");

            view.Configure(PausePresenter.ForMap("1.0", config.SliderStep));
            var settings = Frame(view.Root).y;

            Assert.IsTrue(view.Root.Find("Credits").gameObject.activeSelf, "Credits on the map");
            Assert.Greater(pause, settings, "three buttons on the pause panel against Credits alone");
        }

        // ---- Win Streak chest rows ----

        [Test]
        public void RewardStrip_AmountFontSize_Used()
        {
            var strip = new RewardStrip(root.transform, "Strip", sprites, config, 2, 0);
            strip.Show(new[] { Reward.CoinReward(100) }, 1f, 1f, 1f, -1, config.StreakRewardFontSize);

            Assert.AreEqual(config.StreakRewardFontSize, Text(strip.Root, "Amount0").fontSize, Epsilon);

            strip.Show(new[] { Reward.CoinReward(100) }, 1f, 1f, 1f);
            Assert.AreEqual(config.RewardAmountFontPerSide, Text(strip.Root, "Amount0").fontSize, Epsilon, "the shared rule otherwise");
        }

        [Test]
        public void WinStreakHeight_FollowsTheChests()
        {
            var two = WinStreakPageView.HeightFor(config, 2);
            var three = WinStreakPageView.HeightFor(config, 3);

            Assert.Greater(three, two);
            Assert.Less(three, config.EventScreenSize.y, "three chests leave no empty area under them");
        }

        // ---- Credits ----

        // The shipped credits fit one page at the readable size; the paging is checked on a text that cannot fit.
        [Test]
        public void Credits_ShippedText_ReadableSizeAtLeastOnePage()
        {
            var view = new CreditsDialogView(root.transform, sprites, config, 0, File.ReadAllText(CreditsPath));
            view.OpenFirstPage();

            Assert.AreEqual(config.CreditsFontSize, Text(view.Root, "Body").fontSize);
            Assert.AreEqual(config.CardTextColor, Text(view.Root, "Body").color, "Module 45: navy on its cream card");
            SpriteAssert.SameAsset(sprites.Kit.ToyCardCream.Sprite, view.Root.Find("TextCard").GetComponent<SpriteRenderer>().sprite, "Module 45: the card");
            Assert.GreaterOrEqual(view.PageCount, 1);
            Assert.AreEqual(view.PageCount > 1, view.Root.Find("Next").gameObject.activeSelf, "Next only when there is a second page");
        }

        [Test]
        public void Credits_LongText_PagesWithBackAndNextWhereThereIsAPage()
        {
            var credits = File.ReadAllText(CreditsPath);
            var view = new CreditsDialogView(root.transform, sprites, config, 0, credits + "\n\n" + credits + "\n\n" + credits + "\n\n" + credits);

            // The game's own path: the pages are counted as the page opens, once the text has woken and been laid out.
            view.OpenFirstPage();

            Assert.AreEqual(config.CreditsFontSize, Text(view.Root, "Body").fontSize, "the readable size, not shrunk to fit");
            Assert.Greater(view.PageCount, 1, "four times the credits take more than one page");
            Assert.IsFalse(view.Root.Find("Back").gameObject.activeSelf, "no Back on the first page");
            Assert.IsTrue(view.Root.Find("Next").gameObject.activeSelf);
            Assert.AreEqual("1/" + view.PageCount, Text(view.Root, "Page").text);

            view.ShowPage(view.PageCount);

            Assert.IsTrue(view.Root.Find("Back").gameObject.activeSelf);
            Assert.IsFalse(view.Root.Find("Next").gameObject.activeSelf, "no Next on the last page");
            Assert.AreEqual(view.PageCount, Text(view.Root, "Body").pageToDisplay);

            // Opened again: back on the first page with the same count.
            var pages = view.PageCount;
            view.OpenFirstPage();

            Assert.AreEqual(1, view.Page);
            Assert.AreEqual(pages, view.PageCount);
            Assert.IsFalse(view.Root.Find("Back").gameObject.activeSelf);
        }

        // Module 41 review fixes: the page label never overlaps Back or Next, and nothing moves from page to page.
        [Test]
        public void Credits_PageLabel_ClearOfBackAndNextOnEveryPage()
        {
            var credits = File.ReadAllText(CreditsPath);
            var view = new CreditsDialogView(root.transform, sprites, config, 0, credits + "\n\n" + credits + "\n\n" + credits + "\n\n" + credits);
            view.OpenFirstPage();
            var backX = view.Root.Find("Back").localPosition.x;
            var nextX = view.Root.Find("Next").localPosition.x;
            var labelX = view.Root.Find("Page").localPosition.x;

            for (var page = 1; page <= view.PageCount; page++)
            {
                view.ShowPage(page);
                var label = TextRect(view.Root, "Page");
                Assert.IsFalse(label.Overlaps(ButtonRect(view.Root, "Back")), $"page {page}: the label clear of Back");
                Assert.IsFalse(label.Overlaps(ButtonRect(view.Root, "Next")), $"page {page}: the label clear of Next");
                Assert.AreEqual(backX, view.Root.Find("Back").localPosition.x, Epsilon, "Back keeps its slot");
                Assert.AreEqual(nextX, view.Root.Find("Next").localPosition.x, Epsilon, "Next keeps its slot");
                Assert.AreEqual(labelX, view.Root.Find("Page").localPosition.x, Epsilon, "the label keeps its slot");
            }

            Assert.AreEqual(0f, labelX, Epsilon, "the label centred");
            Assert.AreEqual(-backX, nextX, Epsilon, "Back and Next on both sides");
        }

        [Test]
        public void Credits_ShortText_OnePageNoButtons()
        {
            var view = new CreditsDialogView(root.transform, sprites, config, 0, "Short.");
            view.OpenFirstPage();

            Assert.AreEqual(1, view.PageCount);
            Assert.IsFalse(view.Root.Find("Back").gameObject.activeSelf);
            Assert.IsFalse(view.Root.Find("Next").gameObject.activeSelf);
            Assert.IsFalse(view.Root.Find("Page").gameObject.activeSelf);
        }

        // ---- loss overlay ----

        [TestCase(LossReason.SlotOverflow, ContinueOfferPresenter.OutOfSpaceLine)]
        [TestCase(LossReason.Stall, ContinueOfferPresenter.LockedLine)]
        public void Overlay_Lost_TheContinueOffersArtAndLine(LossReason reason, string line)
        {
            var overlay = new OverlayView(root.transform, sprites, config);
            var camera = Camera();

            overlay.ShowLost(camera, reason, false);

            var panel = root.transform.Find("Overlay/Panel");
            Assert.AreEqual(line, Text(panel, "LossLine").text);
            Assert.IsTrue(panel.Find("LossIcon").gameObject.activeSelf);
            var icon = panel.Find("LossIcon");
            SpriteAssert.SameAsset(reason == LossReason.Stall ? sprites.Art.Lock : sprites.Kit.ToySlot.Sprite, icon.GetComponent<SpriteRenderer>().sprite,
                "Module 44: the toy Slot well for \"Out of space\"");
            if (reason != LossReason.Stall)
            {
                var face = sprites.Kit.ToySlot.Face.WorldSize(icon.localScale.x, sprites.Kit.ToySlot.Sprite.pixelsPerUnit);
                Assert.AreEqual(UiLayout.ContinueIconSize, face.x, 0.0001f, "the well's face fills the art box's width");
                Assert.AreEqual(face.x, face.y, 0.0001f, "its aspect kept");
            }
            Assert.Greater(panel.Find("LossLine").localPosition.y, panel.Find("Primary").localPosition.y, "the line above Retry");
            Assert.AreEqual(config.ButtonTextColor, Text(panel, "LossLine").color, "Module 45: white on the panel");
            SpriteAssert.SameAsset(sprites.Kit.ToyPanelOf(LoopBlast.Meta.DifficultyTier.Normal).Sprite, panel.Find("Frame").GetComponent<SpriteRenderer>().sprite,
                "Module 45: the toy panel");
        }

        [Test]
        public void Overlay_Won_NoLossBody()
        {
            var overlay = new OverlayView(root.transform, sprites, config);
            var camera = Camera();
            overlay.ShowLost(camera, LossReason.SlotOverflow, false);

            overlay.ShowWon(camera, false);

            var panel = root.transform.Find("Overlay/Panel");
            Assert.IsFalse(panel.Find("LossIcon").gameObject.activeSelf);
            Assert.IsFalse(panel.Find("LossLine").gameObject.activeSelf);
        }

        // ---- helpers ----

        // The first intro card a player reaching level by the Dev jump sees at its start.
        private static IntroCard Card(int level)
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(level);
            Assert.IsTrue(test.Session.TryStartLevel(level));
            var intro = LevelIntroPresenter.ForLevel(TutorialScriptJson.Read(File.ReadAllText(TutorialsPath)), test.Session, level);
            Assert.IsTrue(intro.TryOpenNext(), "level " + level + " opens a card");
            return intro.Current;
        }

        private IntroCardView Intro(IntroCard card)
        {
            var view = new IntroCardView(root.transform, sprites, config, effects, 0);
            view.Configure(card, card.IsBooster ? sprites.Art.BoosterAddTray : null);
            return view;
        }

        private Camera Camera()
        {
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.orthographic = true;
            return camera;
        }

        // Module 45: the dialog's size is the toy panel's face, its drawn size less the shadow room and the lip.
        private Vector2 Frame(Transform dialog)
        {
            var frame = dialog.Find("Frame").GetComponent<SpriteRenderer>();
            var part = sprites.Kit.ToyPanelOf(LoopBlast.Meta.DifficultyTier.Normal);
            var ppu = part.Sprite.pixelsPerUnit;
            var outside = new Vector2(2f * part.Room, 2f * part.Room + part.Lip) / ppu;
            return Vector2.Scale(frame.size - outside, frame.transform.localScale);
        }

        private static TextMeshPro Text(Transform parent, string name) => parent.Find(name).GetComponent<TextMeshPro>();

        // A text's box in its parent's units.
        private static Rect TextRect(Transform parent, string name)
        {
            var text = Text(parent, name);
            var size = text.rectTransform.sizeDelta;
            return new Rect((Vector2)text.transform.localPosition - size / 2f, size);
        }

        // A dialog button's face and the shadow under it, in its parent's units.
        private Rect ButtonRect(Transform parent, string name)
        {
            var center = (Vector2)parent.Find(name).localPosition;
            var size = config.DialogButtonSize;
            return new Rect(center.x - size.x / 2f, center.y - size.y / 2f - UiLayout.ButtonShadowDrop, size.x, size.y + UiLayout.ButtonShadowDrop);
        }

        // The art fills the art card up to introArtFill on one side and stays within it on the other, and every drawn sprite
        // of the picture sits inside the art card (so the fit reached all of them).
        private void AssertFills(IntroCardView view, string title)
        {
            var art = view.ArtBoundsOnCard;
            var room = view.ArtBox * config.IntroArtFill;
            const float Tolerance = 0.05f;
            var isWidthFull = Mathf.Abs(art.width - room.x) < Tolerance;
            var isHeightFull = Mathf.Abs(art.height - room.y) < Tolerance;
            Assert.IsTrue(isWidthFull || isHeightFull, $"{title}: art {art.size} fills one side of {room}");
            Assert.LessOrEqual(art.width, room.x + Tolerance, title + ": within the width");
            Assert.LessOrEqual(art.height, room.y + Tolerance, title + ": within the height");

            var picture = view.Root.Find("Picture");
            var cardCenter = (Vector2)view.Root.Find("PictureCard").localPosition;
            var cardRect = new Rect(cardCenter - view.ArtBox / 2f, view.ArtBox);
            var drawn = 0;
            foreach (var renderer in picture.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (!IsShownUnder(renderer.transform, picture) || renderer.sprite == null)
                {
                    continue;
                }

                drawn++;
                var center = (Vector2)view.Root.InverseTransformPoint(renderer.transform.position);
                Assert.IsTrue(cardRect.Contains(center), $"{title}: {renderer.name} at {center} on the art card {cardRect}");
            }

            Assert.Greater(drawn, 0, title + ": the card draws its art");
        }

        // The feature card's level: where its last feature is introduced (UnlockSchedule).
        private static int LevelOf(FeatureCard card)
        {
            var level = 0;
            foreach (var feature in card.Features)
            {
                level = Mathf.Max(level, UnlockSchedule.Default.LevelOf(feature));
            }

            return level;
        }

        // A "Now unlocked" map card as it arrives on the map at its level.
        private static IntroCard MapCard(TutorialScript script, FeatureCard card)
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(LevelOf(card));
            var arrivals = new MapArrivalPresenter(script, test.Session);
            arrivals.Begin();
            Assert.AreEqual(MapArrival.Card, arrivals.TryNext(), card.Title + " arrives");
            Assert.AreEqual(card.Title, arrivals.Current.Title);
            return arrivals.Current;
        }

        // Shown once the card opens: active itself and every parent up to the picture root.
        private static bool IsShownUnder(Transform transform, Transform picture)
        {
            for (var t = transform; t != null && t != picture; t = t.parent)
            {
                if (!t.gameObject.activeSelf)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
