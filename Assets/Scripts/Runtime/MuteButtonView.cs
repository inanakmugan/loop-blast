using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The mute button at the top right of the HUD (Module 23): a round button
    /// in the booster-button style (a light disc in a darker rim) with a speaker
    /// icon, crossed out while muted. It draws above the win and loss overlay,
    /// like the development "Dev" button, so sound can be switched on every
    /// screen of a level. Shows what it is told; SoundPlayer owns the state.
    /// </summary>
    public sealed class MuteButtonView
    {
        private readonly Transform root;
        private readonly SpriteRenderer rim;
        private readonly SpriteRenderer disc;
        private readonly SpriteRenderer icon;
        private readonly SpriteLibrary sprites;
        private bool? shownMuted;

        // How far the title row sits above its 9:16 place (Module 27).
        private Vector2 offset;

        /// <summary>Creates the button under <paramref name="parent"/>, showing sound on, at its 9:16 place until <see cref="ApplyLayout"/>.</summary>
        public MuteButtonView(Transform parent, SpriteLibrary sprites)
        {
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            root = new GameObject("MuteButton").transform;
            root.SetParent(parent, false);
            var center = Layout.MuteButtonPosition;
            var size = Layout.MuteButtonSize;

            rim = sprites.MakeSprite(root, "Rim", sprites.Circle, Layout.BoosterRimColor, Layout.Sorting.MuteButton);
            rim.transform.localPosition = center;
            rim.transform.localScale = new Vector3(size, size, 1f);

            var discSize = size * (1f - 2f * Layout.BoosterRimFraction);
            disc = sprites.MakeSprite(root, "Disc", sprites.Circle, Layout.BoosterDiscColor, Layout.Sorting.MuteButtonDisc);
            disc.transform.localPosition = center;
            disc.transform.localScale = new Vector3(discSize, discSize, 1f);

            icon = sprites.MakeSprite(root, "Icon", sprites.Speaker, Layout.MuteIconColor, Layout.Sorting.MuteButtonIcon);
            icon.transform.localPosition = center;
            var iconSize = size * Layout.MuteIconFraction;
            icon.transform.localScale = new Vector3(iconSize, iconSize, 1f);
            SetMuted(false);
        }

        /// <summary>Colours the rim and disc (the tier tint on Hard and Very Hard levels, D65).</summary>
        public void SetColors(Color rimColor, Color discColor)
        {
            rim.color = rimColor;
            disc.color = discColor;
        }

        /// <summary>Shows the speaker crossed out when <paramref name="isMuted"/>; changes the sprite only when the state changed.</summary>
        public void SetMuted(bool isMuted)
        {
            if (shownMuted == isMuted)
            {
                return;
            }

            shownMuted = isMuted;
            icon.sprite = isMuted ? sprites.SpeakerMuted : sprites.Speaker;
        }

        /// <summary>Moves the button with the title row of <paramref name="layout"/>, so it stays on the top safe edge (Module 27).</summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            offset = layout.TitleRowOffset;
            var position = new Vector3(offset.x, offset.y, 0f);
            if (root.localPosition != position)
            {
                root.localPosition = position;
            }
        }

        /// <summary>True when <paramref name="worldPoint"/> is on the button.</summary>
        public bool HitTest(Vector2 worldPoint) =>
            (worldPoint - (Layout.MuteButtonPosition + offset)).sqrMagnitude <= Layout.MuteButtonSize * Layout.MuteButtonSize / 4f;
    }
}
