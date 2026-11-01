using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The mute button at the top right of the HUD (Module 23): a round button
    /// in the booster-button style (a light disc in a darker rim) with a speaker
    /// icon, crossed out while muted. It draws above the win and loss overlay,
    /// like the development "Levels" button, so sound can be switched on every
    /// screen of a level. Shows what it is told; SoundPlayer owns the state.
    /// </summary>
    public sealed class MuteButtonView
    {
        private readonly SpriteRenderer icon;
        private bool? shownMuted;

        /// <summary>Creates the button under <paramref name="parent"/>, showing sound on.</summary>
        public MuteButtonView(Transform parent)
        {
            var root = new GameObject("MuteButton").transform;
            root.SetParent(parent, false);
            var center = Layout.MuteButtonPosition;
            var size = Layout.MuteButtonSize;

            var rim = SpriteLibrary.MakeSprite(root, "Rim", SpriteLibrary.Circle, Layout.BoosterRimColor, Layout.Sorting.MuteButton);
            rim.transform.localPosition = center;
            rim.transform.localScale = new Vector3(size, size, 1f);

            var discSize = size * (1f - 2f * Layout.BoosterRimFraction);
            var disc = SpriteLibrary.MakeSprite(root, "Disc", SpriteLibrary.Circle, Layout.BoosterDiscColor, Layout.Sorting.MuteButtonDisc);
            disc.transform.localPosition = center;
            disc.transform.localScale = new Vector3(discSize, discSize, 1f);

            icon = SpriteLibrary.MakeSprite(root, "Icon", SpriteLibrary.Speaker, Layout.MuteIconColor, Layout.Sorting.MuteButtonIcon);
            icon.transform.localPosition = center;
            var iconSize = size * Layout.MuteIconFraction;
            icon.transform.localScale = new Vector3(iconSize, iconSize, 1f);
            SetMuted(false);
        }

        /// <summary>Shows the speaker crossed out when <paramref name="isMuted"/>; changes the sprite only when the state changed.</summary>
        public void SetMuted(bool isMuted)
        {
            if (shownMuted == isMuted)
            {
                return;
            }

            shownMuted = isMuted;
            icon.sprite = isMuted ? SpriteLibrary.SpeakerMuted : SpriteLibrary.Speaker;
        }

        /// <summary>True when <paramref name="worldPoint"/> is on the button.</summary>
        public bool HitTest(Vector2 worldPoint) =>
            (worldPoint - Layout.MuteButtonPosition).sqrMagnitude <= Layout.MuteButtonSize * Layout.MuteButtonSize / 4f;
    }
}
