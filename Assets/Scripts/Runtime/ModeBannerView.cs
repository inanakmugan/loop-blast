using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// A booster mode banner: a title, a close button and, for Hand, the dim
    /// panel of the grown Queue area. Hidden until <see cref="Show"/>.
    /// </summary>
    public sealed class ModeBannerView
    {
        /// <summary>Banner title in Hand mode.</summary>
        public const string HandTitle = "HAND";

        /// <summary>Banner title in Super Shooter colour-pick mode.</summary>
        public const string PickTitle = "Pick a color";

        /// <summary>Label of the close button.</summary>
        public const string CloseLabel = "X";

        private readonly Transform root;
        private readonly Vector2 closeCenter;

        /// <summary>True while the banner is showing.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>
        /// Creates a hidden banner titled <paramref name="title"/> at height
        /// <paramref name="y"/>; with <paramref name="hasPanel"/> it also dims the
        /// grown Queue area of Hand mode.
        /// </summary>
        public ModeBannerView(Transform parent, string name, string title, float y, bool hasPanel)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);

            if (hasPanel)
            {
                var height = Layout.HandPanelTopY - Layout.HandPanelBottomY;
                var panel = SpriteLibrary.MakeSquare(
                    root, "Panel", Layout.HandPanelColor, new Vector2(Layout.ReferenceHalfWidth * 2f, height), Layout.Sorting.HandPanel);
                panel.transform.localPosition = new Vector2(0f, Layout.HandPanelBottomY + height / 2f);
            }

            var titleText = SpriteLibrary.MakeText(root, "Title", Layout.BannerFontSize, Layout.Sorting.BannerText);
            titleText.transform.localPosition = new Vector2(0f, y);
            titleText.SetText(title);

            closeCenter = new Vector2(Layout.BannerCloseX, y);
            var close = SpriteLibrary.MakeSquare(
                root, "Close", Layout.CloseButtonColor, Vector2.one * Layout.CloseButtonSize, Layout.Sorting.Banner);
            close.transform.localPosition = closeCenter;
            var closeText = SpriteLibrary.MakeText(root, "CloseLabel", Layout.BannerFontSize, Layout.Sorting.BannerText);
            closeText.transform.localPosition = closeCenter;
            closeText.SetText(CloseLabel);

            root.gameObject.SetActive(false);
        }

        /// <summary>Shows or hides the banner.</summary>
        public void Show(bool isVisible)
        {
            if (root.gameObject.activeSelf != isVisible)
            {
                root.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>True when the banner is showing and <paramref name="worldPoint"/> is on its close button.</summary>
        public bool HitClose(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return false;
            }

            var half = Layout.CloseButtonSize / 2f;
            return Mathf.Abs(worldPoint.x - closeCenter.x) <= half && Mathf.Abs(worldPoint.y - closeCenter.y) <= half;
        }
    }
}
