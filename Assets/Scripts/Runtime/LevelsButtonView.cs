using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The development "Levels" button in the top-left corner. It exists only
    /// while the level list is active and draws above the win and loss overlay,
    /// so the same button returns to the list from the game and from both
    /// end screens.
    /// </summary>
    public sealed class LevelsButtonView
    {
        /// <summary>Label on the button.</summary>
        public const string Label = "Levels";

        private readonly Transform root;

        /// <summary>True while the button is showing.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Creates the hidden button under <paramref name="parent"/>.</summary>
        public LevelsButtonView(Transform parent)
        {
            root = new GameObject("LevelsButton").transform;
            root.SetParent(parent, false);

            var button = SpriteLibrary.MakeSquare(
                root, "Button", Layout.LevelsButtonColor, Layout.LevelsButtonSize, Layout.Sorting.LevelsButton);
            button.transform.localPosition = Layout.LevelsButtonPosition;

            var label = SpriteLibrary.MakeText(root, "Label", Layout.LevelsButtonFontSize, Layout.Sorting.LevelsButtonText);
            label.transform.localPosition = Layout.LevelsButtonPosition;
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

        /// <summary>True when the button is showing and <paramref name="worldPoint"/> is on it.</summary>
        public bool HitTest(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return false;
            }

            var center = Layout.LevelsButtonPosition;
            var half = Layout.LevelsButtonSize / 2f;
            return Mathf.Abs(worldPoint.x - center.x) <= half.x && Mathf.Abs(worldPoint.y - center.y) <= half.y;
        }
    }
}
