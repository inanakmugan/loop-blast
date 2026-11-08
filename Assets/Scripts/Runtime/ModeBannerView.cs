using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// A booster mode banner: a title, a close button and, for Hand, the dim
    /// panel of the grown Queue area. Hidden until <see cref="Show"/>. Where it
    /// sits comes from the <see cref="ScreenLayout"/> (Module 27): the Hand
    /// banner at the top of its panel, the "Pick a color" banner where the
    /// hidden booster bar is.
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
        private readonly bool isHand;
        private readonly SpriteRenderer panel;
        private readonly TextMeshPro titleText;
        private readonly SpriteRenderer close;
        private readonly TextMeshPro closeText;
        private Vector2 closeCenter;

        /// <summary>True while the banner is showing.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>
        /// Creates a hidden banner titled <paramref name="title"/>; with <paramref name="isHandBanner"/> it is the
        /// Hand banner, which also dims the grown Queue area. Laid out for 9:16 until <see cref="ApplyLayout"/>.
        /// </summary>
        public ModeBannerView(Transform parent, string name, string title, bool isHandBanner, SpriteLibrary sprites)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            isHand = isHandBanner;
            root = new GameObject(name).transform;
            root.SetParent(parent, false);

            if (isHand)
            {
                panel = sprites.MakeSquare(root, "Panel", Layout.HandPanelColor, Vector2.one, Layout.Sorting.HandPanel);
            }

            titleText = sprites.MakeText(root, "Title", Layout.BannerFontSize, Layout.Sorting.BannerText);
            titleText.SetText(title);

            close = sprites.MakeSquare(root, "Close", Layout.CloseButtonColor, Vector2.one * Layout.CloseButtonSize, Layout.Sorting.Banner);
            closeText = sprites.MakeText(root, "CloseLabel", Layout.BannerFontSize, Layout.Sorting.BannerText);
            closeText.SetText(CloseLabel);

            ApplyLayout(ScreenLayout.Reference);
            root.gameObject.SetActive(false);
        }

        /// <summary>Moves the banner (and the Hand panel) to <paramref name="layout"/>.</summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            var y = isHand ? layout.HandBannerY : layout.PickBannerY;
            if (panel != null)
            {
                // Full reference width; its bottom is under the booster strip, which draws over it.
                var height = layout.HandPanelTopY - layout.HandPanelBottomY;
                panel.transform.localScale = new Vector3(Layout.ReferenceHalfWidth * 2f, height, 1f);
                panel.transform.localPosition = new Vector2(0f, layout.HandPanelBottomY + height / 2f);
            }

            titleText.transform.localPosition = new Vector2(0f, y);
            closeCenter = new Vector2(Layout.BannerCloseX, y);
            close.transform.localPosition = closeCenter;
            closeText.transform.localPosition = closeCenter;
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
