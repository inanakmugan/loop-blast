using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The pause button at the top left of the level HUD (Module 32): a round
    /// button in the booster-button style (a light disc in a darker rim, tier
    /// tinted) with two rounded bars. It replaces the HUD mute button of Module
    /// 23; sound is switched in the pause panel. Hidden once the level is won or
    /// lost (the result overlay takes over). Shows what it is told.
    /// </summary>
    public sealed class PauseButtonView
    {
        private readonly Transform root;
        private readonly SpriteRenderer rim;
        private readonly SpriteRenderer disc;

        // How far the title row sits above its 9:16 place (Module 27).
        private Vector2 offset;

        /// <summary>Creates the button under <paramref name="parent"/> at its 9:16 place until <see cref="ApplyLayout"/>.</summary>
        public PauseButtonView(Transform parent, SpriteLibrary sprites)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            root = new GameObject("PauseButton").transform;
            root.SetParent(parent, false);
            var center = Layout.PauseButtonPosition;
            var size = Layout.PauseButtonSize;
            rim = sprites.MakeSprite(root, "Rim", sprites.Circle, Layout.BoosterRimColor, Layout.Sorting.PauseButton);
            rim.transform.localPosition = center;
            rim.transform.localScale = new Vector3(size, size, 1f);
            var discSize = size * (1f - 2f * Layout.BoosterRimFraction);
            disc = sprites.MakeSprite(root, "Disc", sprites.Circle, Layout.BoosterDiscColor, Layout.Sorting.PauseButtonDisc);
            disc.transform.localPosition = center;
            disc.transform.localScale = new Vector3(discSize, discSize, 1f);

            var barSize = new Vector2(size * Layout.PauseBarWidthFraction, size * Layout.PauseBarHeightFraction);
            var halfSpacing = size * Layout.PauseBarSpacingFraction / 2f;
            Bar(sprites, "BarLeft", center + new Vector2(-halfSpacing, 0f), barSize);
            Bar(sprites, "BarRight", center + new Vector2(halfSpacing, 0f), barSize);
        }

        /// <summary>Whether it shows.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Colours the rim and disc (the tier tint on Hard and Very Hard levels, D65).</summary>
        public void SetColors(Color rimColor, Color discColor)
        {
            rim.color = rimColor;
            disc.color = discColor;
        }

        /// <summary>Shows or hides the button.</summary>
        public void SetVisible(bool isVisible)
        {
            if (root.gameObject.activeSelf != isVisible)
            {
                root.gameObject.SetActive(isVisible);
            }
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

        /// <summary>True when <paramref name="worldPoint"/> is on the visible button.</summary>
        public bool HitTest(Vector2 worldPoint) =>
            IsVisible && (worldPoint - (Layout.PauseButtonPosition + offset)).sqrMagnitude <= Layout.PauseButtonSize * Layout.PauseButtonSize / 4f;

        private void Bar(SpriteLibrary sprites, string name, Vector2 center, Vector2 size)
        {
            var bar = sprites.MakeRounded(root, name, Layout.MuteIconColor, Layout.Sorting.PauseButtonIcon);
            bar.transform.localPosition = center;
            SpriteLibrary.SetRoundedRect(bar, size, size.x / 2f);
        }
    }
}
