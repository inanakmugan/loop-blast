using System.Globalization;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The map's top bar (Module 31), drawn over an opaque band so the path
    /// scrolls under it: a heart with the count on it, "MAX" or the countdown
    /// next to it and a "+" below the cap; a coin with the count. Draws what
    /// <see cref="TopBarPresenter"/> returns and rewrites text only when a value
    /// changed (at most once a second).
    /// </summary>
    public sealed class TopBarView
    {
        /// <summary>Label of the button that opens Heart refill.</summary>
        public const string PlusLabel = "+";

        private readonly Transform root;
        private readonly SpriteRenderer band;
        private readonly SpriteRenderer heart;
        private readonly TextMeshPro heartCount;
        private readonly TextMeshPro timer;
        private readonly SpriteRenderer coin;
        private readonly TextMeshPro coins;
        private HeartStatus? shownHearts;
        private int shownCoins = int.MinValue;

        // Where the hearts text starts and how wide it is drawn now; the "+" badge follows it.
        private float timerLeft;
        private float timerY;
        private float timerWidth;

        /// <summary>Creates the bar under <paramref name="parent"/>.</summary>
        public TopBarView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            root = new GameObject("TopBar").transform;
            root.SetParent(parent, false);
            band = sprites.MakeSquare(root, "Band", config.TopBarColor, Vector2.one, UiLayout.Sorting.Band);

            heart = sprites.MakeSprite(root, "Heart", sprites.HeartIcon, config.HeartColor, UiLayout.Sorting.BarContent);
            heart.transform.localScale = SpriteLibrary.FitInside(heart.sprite, UiLayout.TopBarIconSize);
            heartCount = sprites.MakeUiText(root, "HeartCount", UiLayout.HeartCountFontSize, UiLayout.Sorting.BarText);
            heartCount.color = config.ButtonTextColor;
            timer = sprites.MakeUiText(root, "HeartTimer", UiLayout.TopBarFontSize, UiLayout.Sorting.BarText);
            timer.color = config.ButtonTextColor;
            timer.alignment = TextAlignmentOptions.Left;

            Plus = new UiButton(root, "Plus", sprites, config, new Vector2(UiLayout.PlusBadgeSize, UiLayout.PlusBadgeSize),
                UiLayout.PlusBadgeFontSize, UiLayout.Sorting.BarContent - UiLayout.DialogLayer.ButtonShadow, false, UiLayout.PlusBadgeSize / 2f);
            Plus.SetLabel(PlusLabel);

            coin = sprites.MakeSprite(root, "Coin", sprites.Circle, config.CoinColor, UiLayout.Sorting.BarContent);
            coin.transform.localScale = new Vector3(UiLayout.TopBarIconSize, UiLayout.TopBarIconSize, 1f);
            coins = sprites.MakeUiText(root, "Coins", UiLayout.TopBarFontSize, UiLayout.Sorting.BarText);
            coins.color = config.ButtonTextColor;
            coins.alignment = TextAlignmentOptions.Left;
        }

        /// <summary>The "+" next to the hearts; hidden at the cap and while unlimited.</summary>
        public UiButton Plus { get; }

        /// <summary>Places the bar on the top safe edge of <paramref name="layout"/>.</summary>
        public void ApplyLayout(in MenuLayout layout)
        {
            var bandRect = layout.TopBand;
            band.transform.localPosition = bandRect.center;
            band.transform.localScale = new Vector3(bandRect.width, bandRect.height, 1f);

            var heartCenter = layout.HeartsIcon;
            heart.transform.localPosition = heartCenter;
            heartCount.transform.localPosition = heartCenter;
            timerLeft = layout.HeartTextLeft;
            timerY = heartCenter.y;
            timer.rectTransform.sizeDelta = new Vector2(UiLayout.TimerTextWidth, Layout.TextBoxHeight);
            timer.transform.localPosition = new Vector2(timerLeft + UiLayout.TimerTextWidth / 2f, timerY);
            PlacePlus();

            var coinCenter = layout.CoinsIcon;
            coin.transform.localPosition = coinCenter;
            var coinsLeft = coinCenter.x + UiLayout.TopBarIconSize / 2f + UiLayout.TopBarTextGap;
            coins.rectTransform.sizeDelta = new Vector2(UiLayout.TimerTextWidth, Layout.TextBoxHeight);
            coins.transform.localPosition = new Vector2(coinsLeft + UiLayout.TimerTextWidth / 2f, coinCenter.y);
        }

        /// <summary>Draws <paramref name="hearts"/> and <paramref name="coinCount"/>; rewrites only what changed.</summary>
        public void Refresh(HeartStatus hearts, int coinCount)
        {
            if (!shownHearts.HasValue || !shownHearts.Value.Equals(hearts))
            {
                shownHearts = hearts;
                heartCount.SetText(hearts.CountText);
                var timerText = hearts.TimerText;
                timer.SetText(timerText);
                timerWidth = timer.GetPreferredValues(timerText).x;
                Plus.SetVisible(hearts.CanAddHearts);
                PlacePlus();
            }

            if (coinCount != shownCoins)
            {
                shownCoins = coinCount;
                coins.SetText(coinCount.ToString(CultureInfo.InvariantCulture));
            }
        }

        // The "+" badge right after the drawn hearts text, centred on its line, so it moves when the text width changes.
        private void PlacePlus() => Plus.SetLocalPosition(new Vector2(MenuLayout.HeartPlusCenterX(timerLeft, timerWidth), timerY));

        /// <summary>Forgets what is shown, so the next <see cref="Refresh"/> redraws everything (a new session).</summary>
        public void Invalidate()
        {
            shownHearts = null;
            shownCoins = int.MinValue;
        }
    }
}
