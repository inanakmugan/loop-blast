using LoopBlast.Simulation;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The end-of-level overlay: a full-screen dim, a title and one button. Shown
    /// on Won or Lost; the button means "restart this level" in both cases.
    /// </summary>
    public sealed class OverlayView
    {
        /// <summary>Title after a win.</summary>
        public const string WonTitle = "Level complete";

        /// <summary>Button label after a win.</summary>
        public const string WonButton = "Play again";

        /// <summary>Title after a Slot overflow loss (MECHANICS 7).</summary>
        public const string SlotOverflowTitle = "Out of space!";

        /// <summary>Title after a stall loss (D15), presented as Locked (D23).</summary>
        public const string StallTitle = "Locked!";

        /// <summary>Button label after a loss.</summary>
        public const string LostButton = "Retry";

        private readonly Transform root;
        private readonly SpriteRenderer dim;
        private readonly TextMeshPro title;
        private readonly TextMeshPro buttonLabel;

        /// <summary>True while the overlay is showing.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Creates the hidden overlay under <paramref name="parent"/>.</summary>
        public OverlayView(Transform parent, SpriteLibrary sprites)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            root = new GameObject("Overlay").transform;
            root.SetParent(parent, false);

            dim = sprites.MakeSquare(root, "Dim", Layout.OverlayDimColor, Vector2.one, Layout.Sorting.Overlay);

            title = sprites.MakeText(root, "Title", Layout.OverlayTitleFontSize, Layout.Sorting.OverlayContent);
            title.transform.localPosition = Layout.OverlayTitlePosition;

            var button = sprites.MakeSquare(
                root, "Button", Layout.OverlayButtonColor, Layout.OverlayButtonSize, Layout.Sorting.OverlayContent);
            button.transform.localPosition = Layout.OverlayButtonPosition;

            buttonLabel = sprites.MakeText(root, "ButtonLabel", Layout.OverlayButtonFontSize, Layout.Sorting.OverlayText);
            buttonLabel.transform.localPosition = Layout.OverlayButtonPosition;

            root.gameObject.SetActive(false);
        }

        /// <summary>Shows the win overlay covering <paramref name="camera"/>'s view.</summary>
        public void ShowWon(Camera camera) => Show(camera, WonTitle, WonButton);

        /// <summary>Shows the loss overlay with the line for <paramref name="reason"/>.</summary>
        public void ShowLost(Camera camera, LossReason reason) =>
            Show(camera, reason == LossReason.Stall ? StallTitle : SlotOverflowTitle, LostButton);

        /// <summary>Hides the overlay.</summary>
        public void Hide() => root.gameObject.SetActive(false);

        /// <summary>True when the overlay is showing and <paramref name="worldPoint"/> is on its button.</summary>
        public bool HitButton(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return false;
            }

            var center = Layout.OverlayButtonPosition;
            var half = Layout.OverlayButtonSize / 2f;
            return Mathf.Abs(worldPoint.x - center.x) <= half.x && Mathf.Abs(worldPoint.y - center.y) <= half.y;
        }

        /// <summary>After a screen change (Module 27): the dim of a showing overlay covers <paramref name="camera"/>'s new view.</summary>
        public void Refit(Camera camera)
        {
            if (IsVisible)
            {
                FitDim(camera);
            }
        }

        // The dim is sized to the camera so it covers any aspect.
        private void FitDim(Camera camera)
        {
            var height = camera.orthographicSize * 2f;
            dim.transform.localPosition = (Vector2)camera.transform.position;
            dim.transform.localScale = new Vector3(height * camera.aspect, height, 1f);
        }

        private void Show(Camera camera, string titleText, string buttonText)
        {
            FitDim(camera);
            title.SetText(titleText);
            buttonLabel.SetText(buttonText);
            root.gameObject.SetActive(true);
        }
    }
}
