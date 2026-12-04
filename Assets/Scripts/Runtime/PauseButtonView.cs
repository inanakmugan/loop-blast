using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The pause button at the top left of the level HUD (Module 32). It replaces the HUD mute button of Module 23;
    /// sound is switched in the pause panel. Hidden once the level is won or lost (the result overlay takes over).
    /// Module 44 (D79): the toy kit's yellow pause button with its two white bars drawn in, its face
    /// UiConfig.PauseFaceWidth wide at UiConfig.PauseFaceCenter (the approved draft's place), moved with the title row;
    /// untinted on every tier and without a press squash, as before. The face is the tap area. Shows what it is told.
    /// </summary>
    public sealed class PauseButtonView
    {
        private readonly Transform root;
        private readonly Vector2 faceCenter;
        private readonly Vector2 faceSize;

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
            var part = sprites.Kit.ToyButtonPause;
            faceCenter = config.PauseFaceCenter;
            faceSize = LevelTopLayout.FaceAtWidth(config.PauseFaceWidth, part.Face.Rect.size);
            Face = sprites.MakeToy(root, "Face", part, faceSize, faceCenter, Layout.Sorting.PauseButton);
        }

        /// <summary>Test hook (Module 42, 44): the toy pause button image.</summary>
        internal SpriteRenderer Face { get; }

        /// <summary>The face in world units at the current layout: the tap area (Module 44).</summary>
        public Rect FaceRect => LevelTopLayout.FaceRect(faceCenter, offset, faceSize);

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

        /// <summary>True when <paramref name="worldPoint"/> is on the visible button's face.</summary>
        public bool HitTest(Vector2 worldPoint) => IsVisible && FaceRect.Contains(worldPoint);
    }
}
