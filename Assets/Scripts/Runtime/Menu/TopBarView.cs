using System.Globalization;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The map's top bar (Module 31), drawn over an opaque band so the path
    /// scrolls under it: a heart with the count on it, "MAX" or the countdown
    /// next to it and a "+" below the cap; a coin with the count. Module 32 adds
    /// a "+" after the coin count (the demo shop) and the settings gear at the
    /// right of the bar (D66). Draws what <see cref="TopBarPresenter"/> returns
    /// and rewrites text only when a value changed.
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

        // The same for the coin count and its "+".
        private float coinsLeft;
        private float coinsWidth;

        /// <summary>Creates the bar under <paramref name="parent"/>.</summary>
        public TopBarView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            root = new GameObject("TopBar").transform;
            root.SetParent(parent, false);
            band = sprites.MakeSquare(root, "Band", config.TopBarColor, Vector2.one, UiLayout.Sorting.Band);

            heart = sprites.MakeSprite(root, "Heart", sprites.Icons.Heart, Color.white, UiLayout.Sorting.BarContent);
            heart.transform.localScale = SpriteLibrary.FitInside(heart.sprite, UiLayout.TopBarIconSize);
            heartCount = sprites.MakeUiText(root, "HeartCount", UiLayout.HeartCountFontSize, UiLayout.Sorting.BarText);
            heartCount.color = config.ButtonTextColor;
            timer = sprites.MakeUiText(root, "HeartTimer", UiLayout.TopBarFontSize, UiLayout.Sorting.BarText);
            timer.color = config.ButtonTextColor;
            timer.alignment = TextAlignmentOptions.Left;

            Plus = Badge(root, "Plus", sprites, config);

            coin = sprites.MakeSprite(root, "Coin", sprites.Icons.Coin, Color.white, UiLayout.Sorting.BarContent);
            coin.transform.localScale = SpriteLibrary.FitInside(coin.sprite, UiLayout.TopBarIconSize);
            coins = sprites.MakeUiText(root, "Coins", UiLayout.TopBarFontSize, UiLayout.Sorting.BarText);
            coins.color = config.ButtonTextColor;
            coins.alignment = TextAlignmentOptions.Left;
            CoinPlus = Badge(root, "CoinPlus", sprites, config);

            Settings = new UiButton(root, "Settings", sprites, config, new Vector2(UiLayout.PlusButtonSize, UiLayout.PlusButtonSize),
                UiLayout.PlusBadgeFontSize, UiLayout.Sorting.BarContent - UiLayout.DialogLayer.ButtonShadow, true, UiLayout.PlusButtonSize / 2f);
            Settings.SetLabel(string.Empty);
            DrawGear(Settings.Root, sprites, config);
        }

        /// <summary>The "+" next to the hearts; hidden at the cap and while unlimited.</summary>
        public UiButton Plus { get; }

        /// <summary>The "+" after the coin count: the demo shop (Module 32).</summary>
        public UiButton CoinPlus { get; }

        /// <summary>The settings gear at the right of the bar (Module 32, D66).</summary>
        public UiButton Settings { get; }

        /// <summary>Test hook (Module 39): the heart icon's renderer.</summary>
        internal SpriteRenderer HeartIcon => heart;

        /// <summary>Test hook (Module 39): the coin icon's renderer.</summary>
        internal SpriteRenderer CoinIcon => coin;

        /// <summary>Where the coin icon sits, local to the bar's parent (the coin burst's target).</summary>
        public Vector2 CoinIconPosition => coin.transform.localPosition;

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
            coinsLeft = layout.CoinTextLeft;
            coins.rectTransform.sizeDelta = new Vector2(UiLayout.TimerTextWidth, Layout.TextBoxHeight);
            coins.transform.localPosition = new Vector2(coinsLeft + UiLayout.TimerTextWidth / 2f, coinCenter.y);
            PlaceCoinPlus();
            Settings.SetLocalPosition(layout.SettingsButton);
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
                var text = coinCount.ToString(CultureInfo.InvariantCulture);
                coins.SetText(text);
                coinsWidth = coins.GetPreferredValues(text).x;
                PlaceCoinPlus();
            }
        }

        /// <summary>Advances the press squash of the bar's buttons.</summary>
        public void Animate(float deltaSeconds)
        {
            Plus.Animate(deltaSeconds);
            CoinPlus.Animate(deltaSeconds);
            Settings.Animate(deltaSeconds);
        }

        // The "+" badge right after the drawn hearts text, centred on its line, so it moves when the text width changes.
        private void PlacePlus() => Plus.SetLocalPosition(new Vector2(MenuLayout.HeartPlusCenterX(timerLeft, timerWidth), timerY));

        private void PlaceCoinPlus() =>
            CoinPlus.SetLocalPosition(new Vector2(MenuLayout.HeartPlusCenterX(coinsLeft, coinsWidth), coin.transform.localPosition.y));

        /// <summary>Forgets what is shown, so the next <see cref="Refresh"/> redraws everything (a new session).</summary>
        public void Invalidate()
        {
            shownHearts = null;
            shownCoins = int.MinValue;
        }

        private static UiButton Badge(Transform parent, string name, SpriteLibrary sprites, UiConfig config)
        {
            var badge = new UiButton(parent, name, sprites, config, new Vector2(UiLayout.PlusBadgeSize, UiLayout.PlusBadgeSize),
                UiLayout.PlusBadgeFontSize, UiLayout.Sorting.BarContent - UiLayout.DialogLayer.ButtonShadow, false, UiLayout.PlusBadgeSize / 2f);
            badge.SetLabel(PlusLabel);
            return badge;
        }

        // A code-drawn gear on the button's face: a ring of rounded teeth, a disc over them and a hole in the middle.
        private static void DrawGear(Transform button, SpriteLibrary sprites, UiConfig config)
        {
            var size = UiLayout.PlusButtonSize;
            var order = UiLayout.Sorting.BarContent - UiLayout.DialogLayer.ButtonShadow + UiLayout.DialogLayer.Icon;
            var tooth = new Vector2(size * UiLayout.GearToothFraction.x, size * UiLayout.GearToothFraction.y);
            for (var i = 0; i < UiLayout.GearTeeth / 2; i++)
            {
                // Each bar spans the gear's diameter, so it draws two opposite teeth.
                var bar = sprites.MakeRounded(button, "Tooth" + i, config.ButtonTextColor, order);
                SpriteLibrary.SetRoundedRect(bar, tooth, tooth.x / 2f);
                bar.transform.localRotation = Quaternion.Euler(0f, 0f, 360f / UiLayout.GearTeeth * i);
            }

            var body = sprites.MakeSprite(button, "GearBody", sprites.Circle, config.ButtonTextColor, order);
            body.transform.localScale = new Vector3(size * UiLayout.GearBodyFraction, size * UiLayout.GearBodyFraction, 1f);
            var hole = sprites.MakeSprite(button, "GearHole", sprites.Circle, config.SecondaryButtonColor, order + 1);
            hole.transform.localScale = new Vector3(size * UiLayout.GearHoleFraction, size * UiLayout.GearHoleFraction, 1f);
        }
    }
}
