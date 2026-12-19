using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.TestSupport;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 41 (D75), Module 45 (D80): the dialog pieces on the imported toy kit. The button family and its grey disabled
    /// look, the tier panels and title plates, the cream card, the bar, the switch and the close, each placed by its face
    /// (the shadow room and the lip outside it). Needs Import UI Kit and Build Display Font.
    /// </summary>
    public sealed class DialogKitTests
    {
        private const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string GameplaySpritesPath = "Assets/Art/GameplaySprites.asset";
        private const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";
        private const string UiIconsPath = "Assets/Art/UI/UiIcons.asset";
        private const string UiKitPath = "Assets/Art/UI/UiKit.asset";
        private const float Epsilon = 1e-3f;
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

        // D80: Main and Special yellow, Second blue, Leave red, disabled grey; four different parts.
        [Test]
        public void ToyButtonOf_EveryKind_TheStylesPart()
        {
            SpriteAssert.SameAsset(kit.ToyButtonYellow.Sprite, kit.ToyButtonOf(UiButtonKind.Main, true).Sprite);
            SpriteAssert.SameAsset(kit.ToyButtonYellow.Sprite, kit.ToyButtonOf(UiButtonKind.Special, true).Sprite);
            foreach (UiButtonKind kind in System.Enum.GetValues(typeof(UiButtonKind)))
            {
                SpriteAssert.SameAsset(kit.ToyButtonOf(UiButtonKind.Main, false).Sprite, kit.ToyButtonOf(kind, false).Sprite, kind + " disabled is grey");
            }

            CollectionAssert.AllItemsAreUnique(new[]
            {
                kit.ToyButtonOf(UiButtonKind.Main, true).Sprite, kit.ToyButtonOf(UiButtonKind.Second, true).Sprite,
                kit.ToyButtonOf(UiButtonKind.Leave, true).Sprite, kit.ToyButtonOf(UiButtonKind.Main, false).Sprite
            });
        }

        // One shape for the family, so swapping the part never changes a button's size.
        [Test]
        public void ToyButtonOf_EveryKindAndState_OneSizeBorderAndFace()
        {
            var yellow = kit.ToyButtonYellow;
            foreach (UiButtonKind kind in System.Enum.GetValues(typeof(UiButtonKind)))
            {
                foreach (var isEnabled in new[] { true, false })
                {
                    var part = kit.ToyButtonOf(kind, isEnabled);
                    Assert.AreEqual(yellow.Sprite.border, part.Sprite.border, kind + " " + isEnabled);
                    Assert.AreEqual(yellow.Sprite.rect.size, part.Sprite.rect.size, kind + " " + isEnabled);
                    Assert.AreEqual(yellow.Face.Rect, part.Face.Rect, kind + " " + isEnabled);
                }
            }
        }

        [Test]
        public void MakeKit_DisabledGrey_EnabledItsKindAgain()
        {
            var button = UiButton.MakeKit(root.transform, "Button", sprites, config, UiButtonKind.Leave, Size, 0);
            SpriteAssert.SameAsset(kit.ToyButtonOf(UiButtonKind.Leave, true).Sprite, Face(button).sprite);

            button.SetEnabled(false);
            SpriteAssert.SameAsset(kit.ToyButtonOf(UiButtonKind.Leave, false).Sprite, Face(button).sprite);
            Assert.AreEqual(Color.white, Face(button).color, "the grey part, not a tint");

            button.SetEnabled(true);
            SpriteAssert.SameAsset(kit.ToyButtonOf(UiButtonKind.Leave, true).Sprite, Face(button).sprite);
        }

        // The continue offer: Special while it costs coins, Main when free; both yellow (D80), the second blue.
        [Test]
        public void SetKind_SwapsThePart()
        {
            var button = UiButton.MakeKit(root.transform, "Button", sprites, config, UiButtonKind.Special, Size, 0);
            SpriteAssert.SameAsset(kit.ToyButtonYellow.Sprite, Face(button).sprite);

            button.SetKind(UiButtonKind.Main);
            SpriteAssert.SameAsset(kit.ToyButtonYellow.Sprite, Face(button).sprite);

            button.SetKind(UiButtonKind.Second);
            SpriteAssert.SameAsset(kit.ToyButtonOf(UiButtonKind.Second, true).Sprite, Face(button).sprite);
        }

        // Behaviour stays (Module 45 plan review): a kit button takes exactly the taps the drawn one took, its face and
        // the drop under it.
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

        // The toy part's face is the button's size; the shadow room and the lip lie outside it.
        [Test]
        public void MakeKit_FaceIsTheSize_RoomAndLipOutside()
        {
            var button = UiButton.MakeKit(root.transform, "Kit", sprites, config, UiButtonKind.Main, Size, 0);
            var part = kit.ToyButtonYellow;
            var ppu = part.Sprite.pixelsPerUnit;
            var scale = Size.y * ppu / part.Face.Rect.height;
            var bounds = Face(button).bounds;

            Assert.AreEqual(Size.x + 2f * part.Room * scale / ppu, bounds.size.x, Epsilon);
            Assert.AreEqual(Size.y / 2f + part.Room * scale / ppu, bounds.max.y, Epsilon);
            Assert.AreEqual(-Size.y / 2f - (part.Room + part.Lip) * scale / ppu, bounds.min.y, Epsilon);
        }

        [Test]
        public void Frame_TierPanelsAndPlates_NormalRestores()
        {
            var frame = new UiDialogFrame(root.transform, sprites, config, new Vector2(14f, 13f), 0);
            var panel = root.transform.Find("Frame").GetComponent<SpriteRenderer>();
            var plate = root.transform.Find("TitlePlate").GetComponent<SpriteRenderer>();
            var room = kit.ToyPanelOf(DifficultyTier.Normal).Room / kit.ToyPanelOf(DifficultyTier.Normal).Sprite.pixelsPerUnit;
            foreach (var tier in new[] { DifficultyTier.Hard, DifficultyTier.VeryHard, DifficultyTier.Normal })
            {
                frame.SetTier(tier);
                SpriteAssert.SameAsset(kit.ToyPanelOf(tier).Sprite, panel.sprite, tier.ToString());
                SpriteAssert.SameAsset(kit.ToyTitlePlateOf(tier).Sprite, plate.sprite, tier.ToString());
                Assert.AreEqual(14f + 2f * room, panel.bounds.size.x, Epsilon, tier + ": the face stays 14 wide");
            }

            CollectionAssert.AllItemsAreUnique(new[]
            {
                kit.ToyPanelOf(DifficultyTier.Normal).Sprite, kit.ToyPanelOf(DifficultyTier.Hard).Sprite, kit.ToyPanelOf(DifficultyTier.VeryHard).Sprite
            });
        }

        // D80: the panel stretches both ways at its drawn scale; its face is the dialog's size, room and lip outside.
        [Test]
        public void Frame_PanelFace_TheDialogSizeBothWays()
        {
            var size = new Vector2(15f, 21f);
            new UiDialogFrame(root.transform, sprites, config, size, 0);
            var panel = root.transform.Find("Frame").GetComponent<SpriteRenderer>();
            var part = kit.ToyPanelOf(DifficultyTier.Normal);
            var ppu = part.Sprite.pixelsPerUnit;

            Assert.AreEqual(SpriteDrawMode.Sliced, panel.drawMode);
            Assert.AreEqual(config.DialogPanelScale, panel.transform.localScale.x, Epsilon, "drawn at the configured scale");
            Assert.AreEqual(-size.x / 2f - part.Room / ppu, panel.bounds.min.x, Epsilon);
            Assert.AreEqual(size.x / 2f + part.Room / ppu, panel.bounds.max.x, Epsilon);
            Assert.AreEqual(size.y / 2f + part.Room / ppu, panel.bounds.max.y, Epsilon);
            Assert.AreEqual(-size.y / 2f - (part.Room + part.Lip) / ppu, panel.bounds.min.y, Epsilon);
        }

        // The plate's face is centred on the panel's top edge; a short title keeps the drawn plate, a long one widens it.
        [Test]
        public void Frame_TitlePlate_OnTheTopEdgeWidensForALongTitle()
        {
            var size = new Vector2(15f, 13f);
            var frame = new UiDialogFrame(root.transform, sprites, config, size, 0);
            var plate = root.transform.Find("TitlePlate").GetComponent<SpriteRenderer>();
            var title = root.transform.Find("Title").GetComponent<TMPro.TextMeshPro>();
            var part = kit.ToyTitlePlateOf(DifficultyTier.Normal);
            var ppu = part.Sprite.pixelsPerUnit;
            frame.SetTitle("Paused");
            Assert.AreEqual(size.y / 2f - config.DialogTitleDrop, FaceCenterY(plate, part), Epsilon, "on the top edge");
            Assert.AreEqual(config.DialogTitleMinWidth, FaceWidth(plate, part), Epsilon, "a short title: the drawn plate");
            Assert.AreEqual(config.DialogTitleFaceHeight, (plate.bounds.size.y - (2f * part.Room + part.Lip) * plate.transform.localScale.y / ppu),
                Epsilon, "the drawn face height");

            frame.SetTitle("A really rather long title for a plate");
            var max = DialogLayout.TitlePlateMaxWidth(size, config.CloseFaceWidth, config.CloseFaceOffset, config.DialogTitleSideGap,
                config.DialogTitleMaxWidth);
            Assert.Greater(FaceWidth(plate, part), config.DialogTitleMinWidth, "widened through its slice");
            Assert.LessOrEqual(FaceWidth(plate, part), max + Epsilon, "never past the room beside the close");
            Assert.LessOrEqual(title.fontSize, config.DialogTitleFontSize);
        }

        [Test]
        public void Card_CreamPart_FaceIsTheRect()
        {
            var card = new UiCard(root.transform, "Card", sprites, config, Vector2.one, 0);
            var rect = new Rect(-4f, -1f, 10f, 3f);
            card.SetRect(rect);
            var renderer = root.transform.Find("Card").GetComponent<SpriteRenderer>();
            var part = kit.ToyCardCream;
            var ppu = part.Sprite.pixelsPerUnit;

            SpriteAssert.SameAsset(part.Sprite, renderer.sprite);
            Assert.AreEqual(rect.xMin - part.Room / ppu, renderer.bounds.min.x, Epsilon);
            Assert.AreEqual(rect.xMax + part.Room / ppu, renderer.bounds.max.x, Epsilon);
            Assert.AreEqual(rect.yMax + part.Room / ppu, renderer.bounds.max.y, Epsilon);
            Assert.AreEqual(rect.yMin - (part.Room + part.Lip) / ppu, renderer.bounds.min.y, Epsilon);
        }

        [Test]
        public void Bar_ToyTrackAndFill_EmptyHiddenFilledTinted()
        {
            var size = new Vector2(7f, 0.8f);
            var bar = new UiProgressBar(root.transform, "Bar", sprites, config, size, Color.red, 0);
            var fill = bar.Root.Find("Fill").GetComponent<SpriteRenderer>();
            SpriteAssert.SameAsset(kit.ToyTrack.Sprite, bar.Root.Find("Track").GetComponent<SpriteRenderer>().sprite);
            SpriteAssert.SameAsset(kit.ToyFill.Sprite, fill.sprite);
            Assert.IsFalse(fill.gameObject.activeSelf, "empty");

            bar.SetFraction(0.5f);

            Assert.IsTrue(fill.gameObject.activeSelf);
            Assert.AreEqual(Color.red, fill.color);
            var rect = DialogLayout.BarFill(size, 0.5f, config.BarFillInsetFraction);
            var part = kit.ToyFill;
            var room = part.Room * fill.transform.localScale.x / part.Sprite.pixelsPerUnit;
            Assert.AreEqual(0f, rect.xMax, Epsilon, "half of a centred bar");
            Assert.AreEqual(rect.xMax + room, fill.bounds.max.x, Epsilon, "the fill's face ends at the half");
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

        // D80: the toy close straddles the panel's top right corner; its face is the tap area.
        [Test]
        public void Close_ToyPartAtTheCorner_FaceIsTheTapArea()
        {
            var notice = new NoticeDialogView(root.transform, sprites, config, 0);
            var close = notice.Root.Find("Close");
            SpriteAssert.SameAsset(kit.ToyButtonClose.Sprite, close.Find("Face").GetComponent<SpriteRenderer>().sprite);
            Assert.AreEqual(DialogLayout.CloseFaceCenter(UiLayout.NoticeSize, config.CloseFaceOffset), (Vector2)close.localPosition);
            Assert.AreEqual(config.CloseFaceWidth, FaceWidth(close.Find("Face").GetComponent<SpriteRenderer>(), kit.ToyButtonClose), Epsilon);
        }

        // Module 41 follow-up: the Sound switch, the knob at the right end and the track filled while on.
        [Test]
        public void Switch_OnRightAndFilled_OffLeftAndEmpty()
        {
            var sound = new UiSwitch(root.transform, sprites, config, 0);
            var knob = root.transform.Find("Switch/Knob");
            var fill = root.transform.Find("Switch/Fill");

            SpriteAssert.SameAsset(kit.ToyKnob.Sprite, knob.GetComponent<SpriteRenderer>().sprite, "Module 45: the toy knob");
            Assert.IsFalse(sound.IsOn);
            Assert.Less(knob.localPosition.x, 0f, "off: knob left");
            Assert.IsFalse(fill.gameObject.activeSelf, "off: empty");

            sound.SetOn(true);

            Assert.Greater(knob.localPosition.x, 0f, "on: knob right");
            Assert.IsTrue(fill.gameObject.activeSelf, "on: filled");
            Assert.AreEqual(config.SoundSwitchSize.x - config.SoundSwitchSize.y, 2f * knob.localPosition.x, 1e-4f, "at the round end");
        }

        // Module 45 second follow-up (D80, ART-STYLE section 2): text on cream is the body font with its plain material, no
        // outline and no drop, in navy.
        [Test]
        public void MakeCardText_BodyFontPlainMaterialNavy()
        {
            var text = sprites.MakeCardText(root.transform, "Card", config.CardTextFontSize, 0, config.CardTextColor);

            AssertCreamStyle(text, "MakeCardText");
            Assert.AreEqual(config.CardTextColor, text.color, "navy");
            Assert.AreEqual(config.CardTextFontSize, text.fontSize);
        }

        // Every text the section 3 dialogs place on a cream card, through the shared helpers, takes the cream style at no
        // less than its minimum; the loss "-1" keeps its red.
        [Test]
        public void CreamCardTexts_EveryDialog_BodyFontNoOutlineNoDropAtTheirMinimums()
        {
            var card = config.MinCardTextFontSize;
            var settings = new SettingsPanelView(root.transform, sprites, config, 0).Root;
            AssertCream(settings, "SoundLabel", card);
            AssertCream(settings, "MusicLabel", card);
            AssertCream(settings, "EffectsLabel", card);
            var heart = new HeartRefillDialogView(root.transform, sprites, config).Root;
            AssertCream(heart, "TimerLabel", card);
            AssertCream(heart, "TimerValue", card);
            var purchase = new BoosterPurchaseDialogView(root.transform, sprites, config, 0).Root;
            AssertCream(purchase, "Name", card);
            AssertCream(purchase, "Description", card);
            AssertCream(new ContinueOfferView(root.transform, sprites, config, 0).Root, "Line", card);
            var warning = new LossWarningView(root.transform, sprites, config, 0).Root;
            AssertCream(warning, "Caption0", card);
            AssertCream(warning, "Amount0", card);
            Assert.AreEqual(config.HeartColor, Text(warning, "Amount0").color, "the -1 keeps its red");
            AssertCream(new DefeatedCardView(root.transform, sprites, config, 0).Root, "Lost", card);
            AssertCream(new CoinPackCardView(root.transform, sprites, config, 0).Root, "Pack0/Amount", card);
            AssertCream(new EventRewardsDialogView(root.transform, sprites, config, 0).Root, "Rewards/Amount0", 0f);
            var win = new WinScreenView(root.transform, sprites, config, 0).Root;
            foreach (var part in new[] { "Title", "Gain", "Goal", "Note" })
            {
                AssertCream(win, "EventCard0/" + part, card);
            }

            AssertCream(win, "EventCard0/Reward0/Gain", card);
            var credits = new CreditsDialogView(root.transform, sprites, config, 0, "Credits").Root;
            AssertCream(credits, "Body", 0f);
            Assert.AreEqual(config.CreditsFontSize, Text(credits, "Body").fontSize, "the long Credits text at 32 px");
        }

        // Text on colour is unchanged: the title and the panel lines stay in the display font with their outline.
        [Test]
        public void ColourTexts_StayInTheDisplayFont()
        {
            var notice = new NoticeDialogView(root.transform, sprites, config, 0).Root;
            Assert.AreSame(kit.DisplayFont, Text(notice, "Title").font, "the title plate's text");
            Assert.AreSame(kit.DisplayFont, Text(notice, "Line").font, "a panel line");
            Assert.IsTrue(Text(notice, "Line").fontSharedMaterial.IsKeywordEnabled(TMPro.ShaderUtilities.Keyword_Outline), "outlined on colour");
        }

        private void AssertCream(Transform dialog, string path, float minimumSize)
        {
            var text = Text(dialog, path);
            AssertCreamStyle(text, dialog.name + "/" + path);
            if (text.color != config.HeartColor)
            {
                Assert.AreEqual(config.CardTextColor, text.color, dialog.name + "/" + path + ": navy");
            }

            Assert.GreaterOrEqual(text.fontSize, minimumSize, dialog.name + "/" + path + ": at least its minimum");
        }

        private void AssertCreamStyle(TMPro.TextMeshPro text, string name)
        {
            Assert.AreSame(sprites.CardTextFont, text.font, name + ": the body font");
            Assert.AreSame(sprites.CardTextMaterial, text.fontSharedMaterial, name + ": the plain body material");
            var material = text.fontSharedMaterial;
            Assert.IsFalse(material.IsKeywordEnabled(TMPro.ShaderUtilities.Keyword_Outline), name + ": no outline");
            Assert.IsFalse(material.IsKeywordEnabled(TMPro.ShaderUtilities.Keyword_Underlay), name + ": no drop");
            Assert.AreEqual(0f, material.GetFloat(TMPro.ShaderUtilities.ID_OutlineWidth), name + ": no outline width");
        }

        private static TMPro.TextMeshPro Text(Transform dialog, string path)
        {
            var child = dialog.Find(path);
            Assert.IsNotNull(child, dialog.name + "/" + path);
            return child.GetComponent<TMPro.TextMeshPro>();
        }

        private static SpriteRenderer Face(UiButton button) => button.Root.Find("Face").GetComponent<SpriteRenderer>();

        // A toy renderer's face width: its drawn width less the shadow room on both sides.
        private static float FaceWidth(SpriteRenderer renderer, ToySprite part)
        {
            var ppu = part.Sprite.pixelsPerUnit;
            var drawn = renderer.drawMode == SpriteDrawMode.Simple ? part.Sprite.rect.width / ppu : renderer.size.x;
            return (drawn - 2f * part.Room / ppu) * renderer.transform.localScale.x;
        }

        // A toy renderer's face centre: half the lip above the image's centre.
        private static float FaceCenterY(SpriteRenderer renderer, ToySprite part) =>
            renderer.transform.localPosition.y + part.Lip / 2f * renderer.transform.localScale.y / part.Sprite.pixelsPerUnit;
    }
}
