using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of input on the pause or settings panel asked for.</summary>
    public enum SettingsAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>Resume (pause panel), or the close button.</summary>
        Resume,

        /// <summary>Restart the level.</summary>
        Restart,

        /// <summary>Back to the map, or to the level list.</summary>
        Return,

        /// <summary>The Sound row's toggle.</summary>
        ToggleSound,

        /// <summary>The Credits button (settings panel).</summary>
        Credits,

        /// <summary>The Level Select button (settings panel, Module 50).</summary>
        LevelSelect,

        /// <summary>The music slider moved; <see cref="SettingsPanelView.Raw"/> holds its position.</summary>
        MusicMoved,

        /// <summary>The music slider was let go: save now.</summary>
        MusicReleased,

        /// <summary>The effects slider moved.</summary>
        EffectsMoved,

        /// <summary>The effects slider was let go: save now.</summary>
        EffectsReleased
    }

    /// <summary>
    /// The pause panel of a level and the settings panel of the map (Module 32),
    /// one view configured by a <see cref="PausePresenter"/>: Resume, Restart and
    /// Return in a level; the Sound toggle, the Music and Effects sliders and the
    /// version line in both; Credits on the map. Every part is built once and
    /// shown or hidden; rows close up when a button is hidden. Module 41 (D75): kit
    /// buttons with their icons, the sound rows on a card, the round Sound toggle.
    /// Module 45 (D80): the toy buttons, the rows on a cream card with navy labels
    /// and navy icons, the toy sliders and switch, the version line white.
    /// Module 50: the settings panel's Level Select button, between the rows card and Credits, in every build.
    /// </summary>
    public sealed class SettingsPanelView : DialogView
    {
        private const int SoundRows = 3;

        // At most: Resume, Restart, Return, the rows card, Level Select, Credits, the version line.
        private const int MaxParts = 7;

        private readonly UiButton resume;
        private readonly UiButton restart;
        private readonly UiButton leave;
        private readonly UiButton sound;
        private readonly UiButton levelSelect;
        private readonly UiButton credits;
        private readonly UiSlider music;
        private readonly UiSlider effects;
        private readonly TextMeshPro soundLabel;
        private readonly TextMeshPro musicLabel;
        private readonly TextMeshPro effectsLabel;
        private readonly TextMeshPro version;
        private readonly SpriteRenderer soundIcon;
        private readonly SpriteRenderer musicIcon;
        private readonly SpriteRenderer effectsIcon;
        private readonly UiSwitch soundSwitch;
        private readonly UiCard rowsCard;
        private readonly UiButton[] dialogButtons;
        private readonly float[] partHeights = new float[MaxParts];
        private readonly float[] partCenters = new float[MaxParts];
        private bool? shownMuted;

        /// <summary>Creates the hidden panel under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public SettingsPanelView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "SettingsPanel", sprites, config, UiLayout.PausePanelSize, PausePresenter.PauseTitle, baseOrder)
        {
            var kit = sprites.Kit;
            resume = Button("Resume", config.WideButtonSize, PausePresenter.ResumeLabel, UiButtonKind.Main, kit.IconResume);
            restart = Button("Restart", config.WideButtonSize, PausePresenter.RestartLabel, UiButtonKind.Second, kit.IconRestart);
            leave = Button("Return", config.WideButtonSize, PausePresenter.MapLabel, UiButtonKind.Second, kit.IconHome);
            levelSelect = Button("LevelSelect", config.WideButtonSize, PausePresenter.LevelSelectLabel, UiButtonKind.Second);
            credits = Button("Credits", config.WideButtonSize, PausePresenter.CreditsLabel, UiButtonKind.Second);
            rowsCard = Card("RowsCard", 0f, UiLayout.RowsCardSize.x, UiLayout.PanelRowSpacing);
            // Module 41 follow-up: the switch is a picture under an invisible button (the tap and the squash), as wide
            // as the switch with its knob and as tall as a slider's reach.
            var switchSize = config.SoundSwitchSize;
            var hitSize = new Vector2(switchSize.x + config.SliderKnobFaceSize - switchSize.y, UiLayout.SliderKnobSize + 2f * UiLayout.SliderHitPadding);
            sound = UiButton.MakeImage(Root, "Sound", sprites, config, null, hitSize, 0f, baseOrder);
            soundSwitch = new UiSwitch(sound.Root, sprites, config, baseOrder);
            soundLabel = RowLabel("SoundLabel", PausePresenter.SoundLabel);
            musicLabel = RowLabel("MusicLabel", PausePresenter.MusicLabel);
            effectsLabel = RowLabel("EffectsLabel", PausePresenter.EffectsLabel);
            soundIcon = RowIcon("SoundIcon", kit.IconSound);
            musicIcon = RowIcon("MusicIcon", kit.IconMusic);

            // The effects row's icon: one sprite reference, swapped when its own image comes (Module 42).
            effectsIcon = RowIcon("EffectsIcon", kit.IconEffects);
            music = new UiSlider(Root, "Music", sprites, config, baseOrder);
            effects = new UiSlider(Root, "Effects", sprites, config, baseOrder);
            version = Line("Version", 0f, config.DialogNoteFontSize);
            dialogButtons = new[] { resume, restart, leave, sound, levelSelect, credits, CloseButton };
        }

        /// <summary>The slider position of the last MusicMoved, MusicReleased, EffectsMoved or EffectsReleased.</summary>
        public float Raw { get; private set; }

        /// <summary>Shows the buttons <paramref name="presenter"/> offers, in rows from the top, and its values.</summary>
        public void Configure(PausePresenter presenter)
        {
            SetTitle(presenter.Title);
            leave.SetLabel(presenter.ReturnLabel);
            version.SetText(presenter.VersionText);

            // Module 41 review fixes: the panel sized to what it shows, one even gap between the parts: the buttons,
            // the card of three rows, Credits (settings only) and the version line.
            var reach = UiLayout.RowsCardSize.y;
            var rowsHeight = (SoundRows - 1) * UiLayout.PanelRowSpacing + 2f * reach;
            var buttonPart = DialogLayout.ButtonPart(Config.WideButtonSize.y);
            var count = 0;
            var resumePart = AddPart(presenter.HasResume, buttonPart, ref count);
            var restartPart = AddPart(presenter.HasRestart, buttonPart, ref count);
            var leavePart = AddPart(presenter.HasReturn, buttonPart, ref count);

            // Module 45 follow-up: the rows card's part holds its lip, the stack starts under the plate's lip.
            var rowsPart = AddPart(true, DialogLayout.CardPart(rowsHeight, Config.CardLip), ref count);
            var levelSelectPart = AddPart(presenter.HasLevelSelect, buttonPart, ref count);
            var creditsPart = AddPart(presenter.HasCredits, buttonPart, ref count);
            var versionPart = AddPart(true, UiLayout.LineHeight(Config.DialogNoteFontSize), ref count);
            var height = DialogLayout.Stack(partHeights, count, Config.DialogStackGap, Config.DialogTitleStackDrop, Config.DialogTitleFaceHeight,
                Config.DialogPadding.y, partCenters);
            Resize(new Vector2(UiLayout.PausePanelSize.x, height));
            PlaceButton(resume, resumePart);
            PlaceButton(restart, restartPart);
            PlaceButton(leave, leavePart);
            PlaceButton(levelSelect, levelSelectPart);
            PlaceButton(credits, creditsPart);
            version.transform.localPosition = new Vector2(0f, partCenters[versionPart]);

            // Module 41 follow-up: three rows of one layout: icon, label, control.
            var y = DialogLayout.CardInStack(partCenters[rowsPart], Config.CardLip) + rowsHeight / 2f - reach;
            var width = UiLayout.RowsCardSize.x;
            rowsCard.SetRect(Rect.MinMaxRect(-width / 2f, y - (SoundRows - 1) * UiLayout.PanelRowSpacing - reach, width / 2f, y + reach));
            PlaceRow(soundLabel, soundIcon, y);
            sound.SetLocalPosition(new Vector2(DialogLayout.SwitchCenterX(UiLayout.RowControlX, UiLayout.SliderWidth, Config.SoundSwitchSize.x), y));
            y -= UiLayout.PanelRowSpacing;
            PlaceRow(musicLabel, musicIcon, y);
            music.SetLocalPosition(new Vector2(UiLayout.RowControlX, y));
            y -= UiLayout.PanelRowSpacing;
            PlaceRow(effectsLabel, effectsIcon, y);
            effects.SetLocalPosition(new Vector2(UiLayout.RowControlX, y));
            Refresh(presenter);
        }

        /// <summary>Test hook (Module 41 review fixes): the panel's height now.</summary>
        internal float Height => Size.y;

        /// <summary>Test hook: the Credits button.</summary>
        internal UiButton CreditsButton => credits;

        /// <summary>The Level Select button (Module 50; shown on the map's settings panel only).</summary>
        public UiButton LevelSelectButton => levelSelect;

        /// <summary>The panel's height now (Module 50: public for the fit checks).</summary>
        public float PanelHeight => Size.y;

        /// <summary>Test hook: the version line's centre.</summary>
        internal float VersionY => version.transform.localPosition.y;

        // A part of the stack when shown: its index, or -1.
        private int AddPart(bool isShown, float height, ref int count)
        {
            if (!isShown)
            {
                return -1;
            }

            partHeights[count] = height;
            return count++;
        }

        /// <summary>Draws the Sound toggle and the slider values of <paramref name="presenter"/>.</summary>
        public void Refresh(PausePresenter presenter)
        {
            if (shownMuted != presenter.IsMuted)
            {
                shownMuted = presenter.IsMuted;
                soundSwitch.SetOn(!presenter.IsMuted);
                soundIcon.sprite = presenter.IsMuted ? Sprites.Kit.IconSoundOff : Sprites.Kit.IconSound;
                FitRowIcon(soundIcon);
            }

            music.SetValue(presenter.MusicVolume);
            effects.SetValue(presenter.EffectsVolume);
        }

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public SettingsAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                music.Cancel();
                effects.Cancel();
                return SettingsAction.None;
            }

            if (music.Poll(input, out var raw, out var isReleased))
            {
                Press.Cancel();
                Raw = raw;
                return isReleased ? SettingsAction.MusicReleased : SettingsAction.MusicMoved;
            }

            if (effects.Poll(input, out raw, out isReleased))
            {
                Press.Cancel();
                Raw = raw;
                return isReleased ? SettingsAction.EffectsReleased : SettingsAction.EffectsMoved;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == null)
            {
                return SettingsAction.None;
            }

            if (tapped == restart)
            {
                return SettingsAction.Restart;
            }

            if (tapped == leave)
            {
                return SettingsAction.Return;
            }

            if (tapped == sound)
            {
                return SettingsAction.ToggleSound;
            }

            if (tapped == levelSelect)
            {
                return SettingsAction.LevelSelect;
            }

            return tapped == credits ? SettingsAction.Credits : SettingsAction.Resume;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);

        // Shows a full-width row button on its stack part, or hides it (part -1).
        private void PlaceButton(UiButton button, int part)
        {
            button.SetVisible(part >= 0);
            if (part >= 0)
            {
                button.SetLocalPosition(new Vector2(0f, DialogLayout.ButtonInStack(partCenters[part])));
            }
        }

        // One row layout (Module 41 follow-up): the icon on the left, the label after it at one x for every row.
        private static void PlaceRow(TextMeshPro label, SpriteRenderer icon, float y)
        {
            label.transform.localPosition = new Vector2(UiLayout.RowLabelLeft + UiLayout.RowLabelWidth / 2f, y);
            icon.transform.parent.localPosition = new Vector2(UiLayout.RowIconX, y);
        }

        // Module 45 (D80): a row's label on the cream card, navy in the display font.
        private TextMeshPro RowLabel(string name, string text)
        {
            var label = CardDisplay(name, Vector2.zero, Config.CardTextFontSize);
            label.alignment = TextAlignmentOptions.Left;
            label.rectTransform.sizeDelta = new Vector2(UiLayout.RowLabelWidth, Layout.TextBoxHeight);
            label.SetText(text);
            return label;
        }

        // Module 45 (D80): the kit's white icons are tinted navy on the cream card; the navy disc under them is gone.
        private SpriteRenderer RowIcon(string name, Sprite icon)
        {
            var root = new GameObject(name).transform;
            root.SetParent(Root, false);
            var picture = Sprites.MakeSprite(root, "Icon", icon, Config.CardIconColor, BaseOrder + UiLayout.DialogLayer.Icon);
            FitRowIcon(picture);
            return picture;
        }

        private void FitRowIcon(SpriteRenderer icon) => icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, Config.RowIconSize);

        /// <summary>Test hook (Module 41): the Resume button's face.</summary>
        internal Sprite ResumeSprite => resume.FaceSprite;

        /// <summary>Test hook (Module 41 follow-up): the Sound row's icon, the speaker on or off.</summary>
        internal Sprite SoundIcon => soundIcon.sprite;

        /// <summary>Test hook (Module 42): the Effects row's icon, the sparkle.</summary>
        internal Sprite EffectsIcon => effectsIcon.sprite;

        /// <summary>Test hook (Module 45): the Music row's icon renderer (navy on the card).</summary>
        internal SpriteRenderer MusicIconRenderer => musicIcon;

        /// <summary>Test hook (Module 45): the Sound switch.</summary>
        internal UiSwitch SoundSwitch => soundSwitch;

        /// <summary>Test hook (Module 41 follow-up): whether the Sound switch shows on.</summary>
        internal bool IsSoundSwitchOn => soundSwitch.IsOn;

        /// <summary>Test hook (Module 41 follow-up): the centres of the Sound, Music and Effects rows' labels and icons.</summary>
        internal Vector2[] RowLabelPositions => new Vector2[]
        {
            soundLabel.transform.localPosition, musicLabel.transform.localPosition, effectsLabel.transform.localPosition
        };

        /// <summary>Test hook (Module 41): the Music slider.</summary>
        internal UiSlider Music => music;
    }

    /// <summary>
    /// The Credits page over the map's settings panel (Module 32): the plain text
    /// of Assets/Resources/Credits.txt (made from CREDITS.md by Loop Blast > UI >
    /// Update Credits Text), wrapped to the panel; close returns to Settings.
    /// </summary>
    public sealed class CreditsDialogView : DialogView
    {
        /// <summary>Title.</summary>
        public const string TitleText = "Credits";

        /// <summary>Shown when the credits file is missing.</summary>
        public const string MissingText = "Credits are not available in this build.";

        /// <summary>The previous page.</summary>
        public const string BackLabel = "Back";

        /// <summary>The next page.</summary>
        public const string NextLabel = "Next";

        /// <summary>The page line; {0} is the page shown, {1} the number of pages.</summary>
        public const string PageFormat = "{0}/{1}";

        private const float TextInset = 1.5f;
        private const float TextTop = 1f;

        private readonly TextMeshPro body;
        private readonly UiCard textCard;
        private readonly TextMeshPro pageLine;
        private readonly UiButton back;
        private readonly UiButton next;
        private readonly UiButton[] dialogButtons;

        /// <summary>
        /// Creates the hidden page under <paramref name="parent"/> with <paramref name="text"/> (null or empty: a
        /// placeholder). Module 41 review fixes: the text in UiConfig creditsFontSize, split into pages by TMP's page
        /// mode, with Back and Next under it and the page line between them; the pages are counted when it opens.
        /// </summary>
        public CreditsDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder, string text)
            : base(parent, "Credits", sprites, config, UiLayout.CreditsSize, TitleText, baseOrder)
        {
            var size = UiLayout.CreditsSize;
            var buttonSize = config.DialogButtonSize;
            var buttonsY = -size.y / 2f + config.DialogPadding.y + config.DialogStackGap + UiLayout.ButtonShadowDrop + buttonSize.y / 2f;
            // Three fixed slots (Module 41 review fixes): Back, the page label centred, Next; hidden buttons keep their slots.
            var buttonX = DialogLayout.PageRowButtonX(buttonSize.x, config.CreditsPageLabelWidth, config.CreditsPageGap);
            back = Button("Back", buttonSize, BackLabel, UiButtonKind.Second);
            back.SetLocalPosition(new Vector2(-buttonX, buttonsY));
            next = Button("Next", buttonSize, NextLabel, UiButtonKind.Second);
            next.SetLocalPosition(new Vector2(buttonX, buttonsY));
            pageLine = Line("Page", buttonsY, config.DialogNoteFontSize);
            pageLine.rectTransform.sizeDelta = new Vector2(config.CreditsPageLabelWidth, UiLayout.LineHeight(config.DialogNoteFontSize));

            // Module 45 (D80): the long text on a cream card in navy, the card its text box with the card padding round it.
            body = CardLine("Body", 0f, config.CreditsFontSize);
            var width = size.x - 2f * TextInset;
            var top = size.y / 2f - UiLayout.DialogTitleInset - TextTop;
            var bottom = buttonsY + buttonSize.y / 2f + config.DialogStackGap;
            var height = top - bottom;
            var pad = config.CardPadding;
            textCard = Card("TextCard", Rect.MinMaxRect(-width / 2f - pad, bottom - pad, width / 2f + pad, top + pad));
            body.textWrappingMode = TextWrappingModes.Normal;
            body.overflowMode = TextOverflowModes.Page;
            body.alignment = TextAlignmentOptions.TopLeft;
            body.rectTransform.sizeDelta = new Vector2(width, height);
            body.transform.localPosition = new Vector2(0f, top - height / 2f);
            body.SetText(string.IsNullOrEmpty(text) ? MissingText : text);
            dialogButtons = new[] { CloseButton, back, next };
            ShowPage(1);
        }

        /// <summary>
        /// Pages the text takes at the credits size; 1 until the page opens. TMP lays text out only once its object has
        /// woken, which an object under the hidden dialog never has, so the pages are counted on <see cref="OpenFirstPage"/>.
        /// </summary>
        public int PageCount { get; private set; } = 1;

        /// <summary>
        /// Opens the page on its first page: the dialog comes in (its root, and so the text, active), the text is laid
        /// out now and its pages counted, then Back, Next and the page line follow that count.
        /// </summary>
        public void OpenFirstPage()
        {
            Open();
            body.ForceMeshUpdate();
            PageCount = Mathf.Max(1, body.textInfo.pageCount);
            ShowPage(1);
        }

        /// <summary>The page shown, from 1.</summary>
        public int Page { get; private set; }

        /// <summary>Test hook (Module 45): the cream card under the text.</summary>
        internal UiCard TextCard => textCard;

        /// <summary>Test hook (Module 45): the body's colour (navy on the card).</summary>
        internal Color BodyColor => body.color;

        /// <summary>Test hook (Module 41 review fixes): the body's font size.</summary>
        internal float BodyFontSize => body.fontSize;

        /// <summary>Test hook: the page line as drawn.</summary>
        internal string PageShown => pageLine.text;

        /// <summary>Test hook: Back and Next.</summary>
        internal UiButton BackButton => back;

        /// <summary>Test hook: Next.</summary>
        internal UiButton NextButton => next;

        /// <summary>Shows page <paramref name="page"/> (clamped to 1..<see cref="PageCount"/>); Back and Next only where there is a page to go to.</summary>
        public void ShowPage(int page)
        {
            Page = Mathf.Clamp(page, 1, PageCount);
            body.pageToDisplay = Page;
            back.SetVisible(Page > 1);
            next.SetVisible(Page < PageCount);
            pageLine.gameObject.SetActive(PageCount > 1);
            pageLine.SetText(string.Format(System.Globalization.CultureInfo.InvariantCulture, PageFormat, Page, PageCount));
        }

        /// <summary>True on the frame the close button was tapped; Back and Next turn the page here.</summary>
        public bool Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return false;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == back)
            {
                ShowPage(Page - 1);
                return false;
            }

            if (tapped == next)
            {
                ShowPage(Page + 1);
                return false;
            }

            return tapped != null;
        }

        /// <summary>Test hook (Module 41 capture): Next, exactly as a tap on it; nothing on the last page, where it is hidden.</summary>
        internal void PressNext()
        {
            if (Page < PageCount)
            {
                ShowPage(Page + 1);
            }
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);
    }
}
