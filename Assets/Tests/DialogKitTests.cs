using LoopBlast.Meta;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 41 (D75): the kit pieces on the imported kit. The button family and its grey disabled look, the tier images
    /// of the frame and ribbon, the bar. Needs Import UI Kit and Build Display Font.
    /// </summary>
    public sealed class DialogKitTests
    {
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
        private const string UiIconsPath = "Assets/Art/UI/UiIcons.asset";
        private const string UiKitPath = "Assets/Art/UI/UiKit.asset";
        private static readonly Vector2 Size = new Vector2(5.6f, 2.2f);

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
            root = new GameObject("DialogKitTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            sprites?.Dispose();
            Object.DestroyImmediate(config);
        }

        // Green main, blue second, red leave, orange special (D75); four different images.
        [Test]
        public void ButtonOf_EveryKind_ItsOwnImage()
        {
            Assert.AreSame(kit.ButtonGreen, kit.ButtonOf(UiButtonKind.Main));
            Assert.AreSame(kit.ButtonPlay, kit.ButtonOf(UiButtonKind.Special));
            CollectionAssert.AllItemsAreUnique(new[]
            {
                kit.ButtonOf(UiButtonKind.Main), kit.ButtonOf(UiButtonKind.Second), kit.ButtonOf(UiButtonKind.Leave), kit.ButtonOf(UiButtonKind.Special),
                kit.ButtonGrey
            });
        }

        // One shape for the family, so swapping the image never changes a button's size.
        [Test]
        public void ButtonOf_EveryKind_OneSizeAndBorder()
        {
            foreach (UiButtonKind kind in System.Enum.GetValues(typeof(UiButtonKind)))
            {
                Assert.AreEqual(kit.ButtonGrey.border, kit.ButtonOf(kind).border, kind.ToString());
                Assert.AreEqual(kit.ButtonGrey.rect.size, kit.ButtonOf(kind).rect.size, kind.ToString());
            }
        }

        [Test]
        public void MakeKit_DisabledGrey_EnabledItsKindAgain()
        {
            var button = UiButton.MakeKit(root.transform, "Button", sprites, config, UiButtonKind.Leave, Size, 0);
            Assert.AreSame(kit.ButtonOf(UiButtonKind.Leave), Face(button).sprite);

            button.SetEnabled(false);
            Assert.AreSame(kit.ButtonGrey, Face(button).sprite);
            Assert.AreEqual(Color.white, Face(button).color, "the grey image, not a tint");

            button.SetEnabled(true);
            Assert.AreSame(kit.ButtonOf(UiButtonKind.Leave), Face(button).sprite);
        }

        // The continue offer: orange when it costs coins, green when it is free.
        [Test]
        public void SetKind_SwapsTheImage()
        {
            var button = UiButton.MakeKit(root.transform, "Button", sprites, config, UiButtonKind.Special, Size, 0);
            Assert.AreSame(kit.ButtonPlay, Face(button).sprite);

            button.SetKind(UiButtonKind.Main);

            Assert.AreSame(kit.ButtonGreen, Face(button).sprite);
        }

        // Behaviour stays: a kit button takes exactly the taps the drawn one took, its face and the shadow under it.
        [Test]
        public void Contains_KitAndDrawnButton_SameTaps()
        {
            var kitButton = UiButton.MakeKit(root.transform, "Kit", sprites, config, UiButtonKind.Main, Size, 0);
            var drawn = new UiButton(root.transform, "Drawn", sprites, config, Size, UiLayout.ButtonFontSize, 0, false);
            for (var x = -3.2f; x <= 3.2f; x += 0.2f)
            {
                for (var y = -1.7f; y <= 1.7f; y += 0.1f)
                {
                    var point = new Vector2(x, y);
                    Assert.AreEqual(drawn.Contains(point), kitButton.Contains(point), point.ToString());
                }
            }
        }

        // The image covers the drawn button's face and shadow, no more.
        [Test]
        public void MakeKit_ImageCoversFaceAndShadow()
        {
            var button = UiButton.MakeKit(root.transform, "Kit", sprites, config, UiButtonKind.Main, Size, 0);
            var bounds = Face(button).bounds;

            Assert.AreEqual(Size.x, bounds.size.x, 1e-3f);
            Assert.AreEqual(Size.y / 2f, bounds.max.y, 1e-3f);
            Assert.AreEqual(-Size.y / 2f - UiLayout.ButtonShadowDrop, bounds.min.y, 1e-3f);
        }

        [Test]
        public void Frame_TierImages_NormalRestores()
        {
            var frame = new UiDialogFrame(root.transform, sprites, config, new Vector2(14f, 13f), 0);
            var panel = root.transform.Find("Frame").GetComponent<SpriteRenderer>();
            var ribbon = root.transform.Find("Ribbon").GetComponent<SpriteRenderer>();
            foreach (DifficultyTier tier in new[] { DifficultyTier.Hard, DifficultyTier.VeryHard, DifficultyTier.Normal })
            {
                frame.SetTier(tier);
                Assert.AreSame(kit.DialogPanelOf(tier), panel.sprite, tier.ToString());
                Assert.AreSame(kit.DialogTitleOf(tier), ribbon.sprite, tier.ToString());
                Assert.AreEqual(14f, panel.bounds.size.x, 1e-3f, tier + ": the size stays");
            }

            CollectionAssert.AllItemsAreUnique(new[]
            {
                kit.DialogPanelOf(DifficultyTier.Normal), kit.DialogPanelOf(DifficultyTier.Hard), kit.DialogPanelOf(DifficultyTier.VeryHard),
                kit.DialogTitleOf(DifficultyTier.Normal), kit.DialogTitleOf(DifficultyTier.Hard), kit.DialogTitleOf(DifficultyTier.VeryHard)
            });
        }

        [Test]
        public void Bar_EmptyHidden_FilledTinted()
        {
            var bar = new UiProgressBar(root.transform, "Bar", sprites, config, new Vector2(7f, 0.8f), Color.red, 0);
            var fill = bar.Root.Find("Fill").GetComponent<SpriteRenderer>();
            Assert.IsFalse(fill.gameObject.activeSelf, "empty");

            bar.SetFraction(0.5f);

            Assert.IsTrue(fill.gameObject.activeSelf);
            Assert.AreEqual(Color.red, fill.color);
            Assert.AreEqual(0f, fill.bounds.max.x, 1e-3f, "half of a centred bar");
        }

        // Module 41 follow-up: a dialog under another is hidden, keeps its place in the flow, and comes back.
        [Test]
        public void SetCovered_HiddenThenBack_OneDim()
        {
            var notice = new NoticeDialogView(root.transform, sprites, config, 0);
            notice.Open();

            notice.SetCovered(true);
            Assert.IsTrue(notice.IsCovered);
            Assert.IsTrue(notice.IsShown, "still open in the flow");
            Assert.IsFalse(notice.Root.gameObject.activeSelf, "not drawn");
            Assert.AreEqual(0f, notice.Alpha, "the dialog on top dims, not this one");

            notice.SetCovered(false);
            Assert.IsFalse(notice.IsCovered);
            Assert.IsTrue(notice.Root.gameObject.activeSelf, "drawn again");
            Assert.AreEqual(1f, notice.Alpha);
        }

        [Test]
        public void SetCovered_ClosedWhileCovered_GoneAndNotBroughtBack()
        {
            var notice = new NoticeDialogView(root.transform, sprites, config, 0);
            notice.Open();
            notice.SetCovered(true);

            notice.Close();
            notice.SetCovered(false);

            Assert.IsFalse(notice.IsShown);
            Assert.IsFalse(notice.Root.gameObject.activeSelf);
        }

        [Test]
        public void SetCovered_NotOpen_Nothing()
        {
            var notice = new NoticeDialogView(root.transform, sprites, config, 0);

            notice.SetCovered(true);

            Assert.IsFalse(notice.IsCovered);
            Assert.IsFalse(notice.IsShown);
        }

        // Module 41 follow-up: the Sound switch, the knob at the right end and the track filled while on.
        [Test]
        public void Switch_OnRightAndFilled_OffLeftAndEmpty()
        {
            var sound = new UiSwitch(root.transform, sprites, config, 0);
            var knob = root.transform.Find("Switch/Knob");
            var fill = root.transform.Find("Switch/Fill");

            Assert.IsFalse(sound.IsOn);
            Assert.Less(knob.localPosition.x, 0f, "off: knob left");
            Assert.IsFalse(fill.gameObject.activeSelf, "off: empty");

            sound.SetOn(true);

            Assert.Greater(knob.localPosition.x, 0f, "on: knob right");
            Assert.IsTrue(fill.gameObject.activeSelf, "on: filled");
            Assert.AreEqual(config.SoundSwitchSize.x - config.SoundSwitchSize.y, 2f * knob.localPosition.x, 1e-4f, "at the round end");
        }

        private static SpriteRenderer Face(UiButton button) => button.Root.Find("Face").GetComponent<SpriteRenderer>();
    }
}
