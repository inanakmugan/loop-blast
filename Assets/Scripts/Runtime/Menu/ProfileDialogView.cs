using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of input on the Profile dialog asked for.</summary>
    public enum ProfileAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>The close button.</summary>
        Close,

        /// <summary>The Edit button: ask for the name.</summary>
        Edit,

        /// <summary>A picker avatar; <see cref="ProfileDialogView.PickedIndex"/> is which.</summary>
        Pick
    }

    /// <summary>
    /// The Profile dialog (Module 47, D82) on the D80 recipe: the blue toy panel, the purple "Profile" plate and the red
    /// toy close. Top to bottom (<see cref="ProfileLayout"/>): the player's avatar large on the white disc; the name in
    /// white panel headline text beside the blue Edit button, the two centred together; the picker, every avatar on its
    /// white disc as a toy button with the yellow card behind the current one; and two cream cards with "Levels completed"
    /// and "Best win streak" in navy. Every part is built once with the menus; a pick or a new name only rewrites what
    /// changed. Draws <see cref="ProfilePresenter"/>; the app root acts on <see cref="Poll"/>.
    /// </summary>
    public sealed class ProfileDialogView : DialogView
    {
        private const int StatCount = 2;

        private readonly ProfileLayout layout;
        private readonly AvatarBadgeView avatar;
        private readonly TextMeshPro nameText;
        private readonly UiButton editButton;
        private readonly AvatarBadgeView[] picks;
        private readonly UiCard mark;
        private readonly TextMeshPro[] statValues = new TextMeshPro[StatCount];
        private readonly UiButton[] dialogButtons;
        private string shownName;
        private int markedIndex = -1;
        private string shownLevels;
        private string shownStreak;

        /// <summary>Creates the hidden dialog under <paramref name="parent"/> with <paramref name="avatarCount"/> avatars in its picker.</summary>
        public ProfileDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int avatarCount, int baseOrder)
            : base(parent, "Profile", sprites, config, ProfileLayout.From(config.ProfileSizes, avatarCount).Size, ProfilePresenter.Title, baseOrder)
        {
            var sizes = config.ProfileSizes;
            layout = ProfileLayout.From(sizes, avatarCount);

            avatar = AvatarBadgeView.Make(Root, "Avatar", sprites, config, sizes.AvatarSize, baseOrder);
            avatar.SetLocalPosition(layout.AvatarCenter);

            nameText = Headline("Name", new Vector2(0f, layout.NameRowY), config.ProfileNameFontSize);
            nameText.rectTransform.sizeDelta = new Vector2(layout.NameMaxWidth, Layout.TextBoxHeight);
            editButton = Button("Edit", sizes.EditButtonSize, ProfilePresenter.EditLabel, UiButtonKind.Second);

            // The yellow mark under the discs: the card behind the current avatar, reaching the mark padding past its face.
            mark = new UiCard(Root, "Mark", sprites, config, layout.MarkRect(0).size, baseOrder + UiLayout.DialogLayer.Inner);
            mark.SetImage(ToyCardImage.Yellow);
            picks = new AvatarBadgeView[avatarCount];
            dialogButtons = new UiButton[avatarCount + 2];
            for (var i = 0; i < picks.Length; i++)
            {
                picks[i] = AvatarBadgeView.MakeButton(Root, "Pick" + (i + 1), sprites, config, sizes.PickerAvatarSize, baseOrder);
                picks[i].SetLocalPosition(layout.PickerCenter(i));
                picks[i].Show(i);
                dialogButtons[i] = picks[i].Button;
            }

            dialogButtons[avatarCount] = editButton;
            dialogButtons[avatarCount + 1] = CloseButton;

            var labelLine = UiLayout.LineHeight(config.CardTextFontSize);
            var valueLine = UiLayout.LineHeight(config.ProfileStatValueFontSize);
            layout.StatLines(labelLine, valueLine, out var labelY, out var valueY);
            var labels = new[] { ProfilePresenter.LevelsLabel, ProfilePresenter.StreakLabel };
            for (var i = 0; i < StatCount; i++)
            {
                var center = layout.StatCardCenter(i);
                Card("StatCard" + (i + 1), new Rect(center.x - layout.StatCardWidth / 2f, center.y - sizes.StatCardHeight / 2f, layout.StatCardWidth,
                    sizes.StatCardHeight));
                var label = CardDisplay("StatLabel" + (i + 1), new Vector2(center.x, labelY), config.CardTextFontSize);
                label.SetText(labels[i]);
                FitText(label, labels[i], config.CardTextFontSize, layout.StatCardWidth - 2f * config.DialogPadding.x);
                statValues[i] = CardDisplay("StatValue" + (i + 1), new Vector2(center.x, valueY), config.ProfileStatValueFontSize);
            }
        }

        /// <summary>The avatar of the last <see cref="ProfileAction.Pick"/>.</summary>
        public int PickedIndex { get; private set; } = -1;

        /// <summary>Test hook: the dialog's size.</summary>
        internal Vector2 DialogSize => Size;

        /// <summary>Test hook: the large avatar's index.</summary>
        internal int ShownAvatarIndex => avatar.Index;

        /// <summary>Test hook: the large avatar's picture.</summary>
        internal Sprite ShownAvatarSprite => avatar.PictureSprite;

        /// <summary>Test hook: the name shown.</summary>
        internal string ShownName => nameText.text;

        /// <summary>Test hook: the picker avatar the yellow mark sits behind.</summary>
        internal int MarkedIndex => markedIndex;

        /// <summary>Test hook: the shown stats, levels then streak.</summary>
        internal string StatText(int index) => statValues[index].text;

        /// <summary>Test hook: the world centre of picker avatar <paramref name="index"/>'s face (a tap there picks it).</summary>
        internal Vector2 PickerWorldCenter(int index) => picks[index].Root.position;

        /// <summary>Test hook: the world centre of the Edit button's face.</summary>
        internal Vector2 EditWorldCenter => editButton.Root.position;

        /// <summary>Draws <paramref name="presenter"/>: the name, the avatar and its mark, and the stats; rewrites only what changed.</summary>
        public void Refresh(ProfilePresenter presenter)
        {
            if (!string.Equals(presenter.Name, shownName, System.StringComparison.Ordinal))
            {
                shownName = presenter.Name;
                nameText.SetText(shownName);
                var width = FitText(nameText, shownName, Config.ProfileNameFontSize, layout.NameMaxWidth);
                layout.NameRow(width, out var nameX, out var editX);
                nameText.transform.localPosition = new Vector2(nameX, layout.NameRowY);
                editButton.SetLocalPosition(new Vector2(editX, layout.NameRowY));
            }

            var index = presenter.AvatarIndex;
            avatar.Show(index);
            if (index != markedIndex)
            {
                markedIndex = index;
                mark.SetRect(layout.MarkRect(index));
            }

            if (!string.Equals(presenter.LevelsText, shownLevels, System.StringComparison.Ordinal))
            {
                shownLevels = presenter.LevelsText;
                statValues[0].SetText(shownLevels);
            }

            if (!string.Equals(presenter.StreakText, shownStreak, System.StringComparison.Ordinal))
            {
                shownStreak = presenter.StreakText;
                statValues[1].SetText(shownStreak);
            }
        }

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public ProfileAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return ProfileAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == null)
            {
                return ProfileAction.None;
            }

            if (tapped == editButton)
            {
                return ProfileAction.Edit;
            }

            for (var i = 0; i < picks.Length; i++)
            {
                if (tapped == picks[i].Button)
                {
                    PickedIndex = i;
                    return ProfileAction.Pick;
                }
            }

            return ProfileAction.Close;
        }

        /// <summary>Advances the motion and the press squash of every button, the picker's included.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);

        /// <summary>Forgets what is shown, so the next <see cref="Refresh"/> redraws everything (a new session).</summary>
        public void Invalidate()
        {
            shownName = null;
            shownLevels = null;
            shownStreak = null;
            markedIndex = -1;
        }

        // Back to the font size, then shrunk only when the text is wider than its room; returns its width.
        private static float FitText(TextMeshPro text, string value, float fontSize, float available)
        {
            text.fontSize = fontSize;
            var width = text.GetPreferredValues(value).x;
            text.fontSize = DialogLayout.FittedFontSize(fontSize, width, available);
            return Mathf.Min(width, available);
        }
    }
}
