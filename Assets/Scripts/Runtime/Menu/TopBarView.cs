using System.Globalization;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The map's top bar (Module 31): a heart with the count on it, "MAX" or the
    /// countdown beside it and a "+" below the cap; a coin with its amount and a
    /// "+" (the demo shop, Module 32); the settings button (D66). Module 40
    /// (D74): the UI kit's pills, round buttons and marks on one centre line
    /// (<see cref="TopBarLayout"/>) without a band, so the background shows
    /// through. Module 43 (D78): toy navy pills, square orange "+" buttons on the
    /// pills' right ends and the round navy settings button, each placed by its
    /// face. Draws what <see cref="TopBarPresenter"/> returns and rewrites
    /// text only when a value changed. Module 47 (D82): the player's avatar
    /// button at the far left (<see cref="Avatar"/>), the pills narrower.
    /// </summary>
    public sealed class TopBarView
    {
        private const int ButtonOrder = UiLayout.Sorting.BarContent - UiLayout.DialogLayer.ButtonShadow;

        private readonly UiConfig config;
        private readonly Transform root;
        private readonly ToySprite pillPart;
        private readonly SpriteRenderer heartPill;
        private readonly SpriteRenderer coinPill;
        private readonly SpriteRenderer heart;
        private readonly TextMeshPro heartCount;
        private readonly TextMeshPro timer;
        private readonly SpriteRenderer coin;
        private readonly TextMeshPro coins;
        private HeartStatus? shownHearts;
        private int shownCoins = int.MinValue;

        /// <summary>Creates the bar under <paramref name="parent"/>.</summary>
        public TopBarView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            root = new GameObject("TopBar").transform;
            root.SetParent(parent, false);
            pillPart = sprites.Kit.ToyPill;
            var pillSize = new Vector2(config.TopBarPillHeight, config.TopBarPillHeight);
            heartPill = sprites.MakeToy(root, "HeartPill", pillPart, pillSize, Vector2.zero, UiLayout.Sorting.Band);
            coinPill = sprites.MakeToy(root, "CoinPill", pillPart, pillSize, Vector2.zero, UiLayout.Sorting.Band);

            heart = sprites.MakeSprite(root, "Heart", sprites.Icons.Heart, Color.white, UiLayout.Sorting.BarContent);
            heart.transform.localScale = SpriteLibrary.FitInside(heart.sprite, config.TopBarIconSize);
            heartCount = sprites.MakeDisplayText(root, "HeartCount", config.HeartCountFontSize, UiLayout.Sorting.BarText);
            heartCount.color = config.ButtonTextColor;
            timer = PillText("HeartTimer", sprites);
            Plus = Button("Plus", sprites, sprites.Kit.ToyButtonSquareOrange, sprites.Kit.IconPlus, config.TopBarPlusSize, config.TopBarPlusIconFraction);

            coin = sprites.MakeSprite(root, "Coin", sprites.Icons.Coin, Color.white, UiLayout.Sorting.BarContent);
            coin.transform.localScale = SpriteLibrary.FitInside(coin.sprite, config.TopBarIconSize);
            coins = PillText("Coins", sprites);
            CoinPlus = Button("CoinPlus", sprites, sprites.Kit.ToyButtonSquareOrange, sprites.Kit.IconPlus, config.TopBarPlusSize,
                config.TopBarPlusIconFraction);
            Settings = Button("Settings", sprites, sprites.Kit.ToyButtonRoundNavy, sprites.Kit.IconGear, config.TopBarSettingsSize,
                config.TopBarSettingsIconFraction);

            // Module 47 (D82): the player's avatar on the white disc at the far left; its face is the tap area.
            Avatar = AvatarBadgeView.MakeButton(root, "Avatar", sprites, config, config.TopBarAvatarSize, ButtonOrder);
        }

        /// <summary>The player's avatar button at the bar's left (Module 47): opens the Profile dialog.</summary>
        public AvatarBadgeView Avatar { get; }

        /// <summary>The avatar's button (its face is the tap area).</summary>
        public UiButton AvatarButton => Avatar.Button;

        /// <summary>Shows avatar <paramref name="index"/> on the button; nothing changes when it already shows.</summary>
        public void ShowAvatar(int index) => Avatar.Show(index);

        /// <summary>The "+" of the hearts; hidden at the cap and while unlimited.</summary>
        public UiButton Plus { get; }

        /// <summary>The "+" of the coins: the demo shop (Module 32).</summary>
        public UiButton CoinPlus { get; }

        /// <summary>The settings button at the right of the bar (Module 32, D66).</summary>
        public UiButton Settings { get; }

        /// <summary>Test hook (Module 39): the heart icon's renderer.</summary>
        internal SpriteRenderer HeartIcon => heart;

        /// <summary>Test hook (Module 39): the coin icon's renderer.</summary>
        internal SpriteRenderer CoinIcon => coin;

        /// <summary>Test hook (Module 40): the heart pill.</summary>
        internal SpriteRenderer HeartPill => heartPill;

        /// <summary>Test hook (Module 40): the coin pill.</summary>
        internal SpriteRenderer CoinPill => coinPill;

        /// <summary>Where the coin icon sits, local to the bar's parent (the coin burst's target).</summary>
        public Vector2 CoinIconPosition => coin.transform.localPosition;

        /// <summary>Places the bar on the top safe edge of <paramref name="layout"/>.</summary>
        public void ApplyLayout(in MenuLayout layout)
        {
            var parts = TopBarLayout.From(layout.TopBar, config.TopBarSizes);
            Avatar.SetLocalPosition(parts.Avatar);
            PlacePill(heartPill, parts.HeartPill);
            PlacePill(coinPill, parts.CoinPill);
            heart.transform.localPosition = parts.HeartIcon;
            heartCount.transform.localPosition = parts.HeartIcon;
            coin.transform.localPosition = parts.CoinIcon;
            PlaceText(timer, parts.HeartText);
            PlaceText(coins, parts.CoinText);
            Plus.SetLocalPosition(parts.HeartPlus);
            CoinPlus.SetLocalPosition(parts.CoinPlus);
            Settings.SetLocalPosition(parts.Settings);
        }

        /// <summary>Draws <paramref name="hearts"/> and <paramref name="coinCount"/>; rewrites only what changed.</summary>
        public void Refresh(HeartStatus hearts, int coinCount)
        {
            if (!shownHearts.HasValue || !shownHearts.Value.Equals(hearts))
            {
                shownHearts = hearts;
                heartCount.SetText(hearts.CountText);
                timer.SetText(hearts.TimerText);
                Plus.SetVisible(hearts.CanAddHearts);
            }

            if (coinCount != shownCoins)
            {
                shownCoins = coinCount;
                coins.SetText(coinCount.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>Advances the press squash of the bar's buttons.</summary>
        public void Animate(float deltaSeconds)
        {
            Plus.Animate(deltaSeconds);
            CoinPlus.Animate(deltaSeconds);
            Settings.Animate(deltaSeconds);
            AvatarButton.Animate(deltaSeconds);
        }

        /// <summary>Forgets what is shown, so the next <see cref="Refresh"/> redraws everything (a new session).</summary>
        public void Invalidate()
        {
            shownHearts = null;
            shownCoins = int.MinValue;
        }

        /// <summary>Test hook (Module 47): the avatar button's face centre, local to the bar's parent.</summary>
        internal Vector2 AvatarCenter => Avatar.Root.localPosition;

        private void PlacePill(SpriteRenderer pill, Rect rect) => SpriteLibrary.SetToyFace(pill, pillPart, rect.size, rect.center);

        private static void PlaceText(TextMeshPro text, Rect rect)
        {
            text.rectTransform.sizeDelta = rect.size;
            text.transform.localPosition = rect.center;
        }

        // Centred in its pill; a long amount shrinks to fit (TMP auto size, run only when the text changes).
        private TextMeshPro PillText(string name, SpriteLibrary sprites)
        {
            var text = sprites.MakeDisplayText(root, name, config.TopBarFontSize, UiLayout.Sorting.BarText);
            text.color = config.ButtonTextColor;
            text.fontSizeMin = config.TopBarMinFontSize;
            text.fontSizeMax = config.TopBarFontSize;
            text.enableAutoSizing = true;
            return text;
        }

        // A toy button with its mark, the face <paramref name="diameter"/> across.
        private UiButton Button(string name, SpriteLibrary sprites, ToySprite part, Sprite mark, float diameter, float markFraction)
        {
            var button = UiButton.MakeToy(root, name, sprites, config, part, new Vector2(diameter, diameter), 0f, ButtonOrder);
            var icon = sprites.MakeSprite(button.Root, "Mark", mark, Color.white, ButtonOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, diameter * markFraction);
            return button;
        }
    }
}
