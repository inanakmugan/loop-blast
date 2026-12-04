using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The pause button at the top left of the level HUD (Module 32). It replaces the HUD mute button of Module 23;
    /// sound is switched in the pause panel. Hidden once the level is won or lost (the result overlay takes over).
    /// Module 42 (D76): the kit's round navy button with the white pause icon, in the same place and size, untinted
    /// on every tier and without a press squash, as before. Shows what it is told.
    /// </summary>
    public sealed class PauseButtonView
    {
        private readonly Transform root;

        // How far the title row sits above its 9:16 place (Module 27).
        private Vector2 offset;

        /// <summary>Creates the button under <paramref name="parent"/> at its 9:16 place until <see cref="ApplyLayout"/>.</summary>
        public PauseButtonView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            if (config == null)
            {
                throw new System.ArgumentNullException(nameof(config));
            }

            root = new GameObject("PauseButton").transform;
            root.SetParent(parent, false);
            var center = Layout.PauseButtonPosition;
            var size = Layout.PauseButtonSize;
            Face = sprites.MakeSprite(root, "Face", sprites.Kit.ButtonRound, Color.white, Layout.Sorting.PauseButton);
            Face.transform.localPosition = center;
            Face.transform.localScale = SpriteLibrary.FitScale(Face.sprite, size, size);
            Icon = sprites.MakeSprite(root, "Icon", sprites.Kit.IconPause, Color.white, Layout.Sorting.PauseButtonIcon);
            Icon.transform.localPosition = center;
            Icon.transform.localScale = SpriteLibrary.FitInside(Icon.sprite, size * config.PauseIconFraction);
        }

        /// <summary>Test hook (Module 42): the round button image.</summary>
        internal SpriteRenderer Face { get; }

        /// <summary>Test hook (Module 42): the pause icon.</summary>
        internal SpriteRenderer Icon { get; }

        /// <summary>Whether it shows.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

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
    }
}
