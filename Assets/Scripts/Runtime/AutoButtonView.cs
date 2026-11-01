using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The development "Auto" button right of the "Levels" button (Module 24):
    /// toggles autoplay. Its fill shows the state, the "Levels" colour when off
    /// and green when on. It draws above the win and loss overlay, like the
    /// "Levels" button. Shows what it is told; GameBootstrap owns the state.
    /// Created only in development builds and the Editor.
    /// </summary>
    public sealed class AutoButtonView
    {
        /// <summary>Label on the button.</summary>
        public const string Label = "Auto";

        private readonly Transform root;
        private readonly SpriteRenderer button;
        private bool shownOn;

        /// <summary>True while the button is showing.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Creates the hidden button under <paramref name="parent"/>, showing autoplay off.</summary>
        public AutoButtonView(Transform parent)
        {
            root = new GameObject("AutoButton").transform;
            root.SetParent(parent, false);

            button = SpriteLibrary.MakeSquare(root, "Button", Layout.LevelsButtonColor, Layout.AutoButtonSize, Layout.Sorting.AutoButton);
            button.transform.localPosition = Layout.AutoButtonPosition;

            TextMeshPro label = SpriteLibrary.MakeText(root, "Label", Layout.LevelsButtonFontSize, Layout.Sorting.AutoButtonText);
            label.transform.localPosition = Layout.AutoButtonPosition;
            label.SetText(Label);

            root.gameObject.SetActive(false);
        }

        /// <summary>Shows or hides the button.</summary>
        public void Show(bool isVisible)
        {
            if (root.gameObject.activeSelf != isVisible)
            {
                root.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>Shows autoplay on or off; changes the fill only when the state changed.</summary>
        public void SetOn(bool isOn)
        {
            if (shownOn == isOn)
            {
                return;
            }

            shownOn = isOn;
            button.color = isOn ? Layout.AutoButtonOnColor : Layout.LevelsButtonColor;
        }

        /// <summary>True when the button is showing and <paramref name="worldPoint"/> is on it.</summary>
        public bool HitTest(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return false;
            }

            var center = Layout.AutoButtonPosition;
            var half = Layout.AutoButtonSize / 2f;
            return Mathf.Abs(worldPoint.x - center.x) <= half.x && Mathf.Abs(worldPoint.y - center.y) <= half.y;
        }
    }
}
