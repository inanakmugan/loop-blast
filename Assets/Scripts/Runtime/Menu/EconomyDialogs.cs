using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// A demo coin pack button (Module 32): a button with a coin, the amount,
    /// and a "Popular" or "Best" ribbon over its top-left corner. Shared by the
    /// shop and the coin-pack card; built once, recoloured and relabelled.
    /// </summary>
    public sealed class CoinPackButton
    {
        private const float CoinInsetFraction = 0.22f;
        private const float CoinSizeFraction = 0.42f;

        private readonly UiConfig config;
        private readonly SpriteRenderer ribbon;
        private readonly TextMeshPro ribbonText;
        private readonly Vector2 size;

        /// <summary>
        /// Creates the button under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>: the kit's orange
        /// button (Module 41), or the drawn one with <paramref name="isDrawn"/> (the Shop page, until Module 42).
        /// </summary>
        public CoinPackButton(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Vector2 size, int baseOrder, bool isDrawn)
        {
            this.config = config;
            this.size = size;
            Button = isDrawn
                ? new UiButton(parent, name, sprites, config, size, UiLayout.ButtonFontSize, baseOrder, false)
                : UiButton.MakeKit(parent, name, sprites, config, UiButtonKind.Special, size, baseOrder);
            var coin = sprites.MakeSprite(Button.Root, "Coin", sprites.Icons.Coin, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            var coinSize = size.y * CoinSizeFraction;
            coin.transform.localScale = SpriteLibrary.FitInside(coin.sprite, coinSize);
            coin.transform.localPosition = new Vector2(-size.x / 2f + size.x * CoinInsetFraction / 2f + coinSize / 2f, 0f);
            ribbon = sprites.MakeRounded(Button.Root, "Ribbon", config.RibbonPopularColor, baseOrder + UiLayout.DialogTopOffset);
            SpriteLibrary.SetRoundedRect(ribbon, UiLayout.RibbonSize, UiLayout.RibbonSize.y / 2f);
            var ribbonCenter = new Vector2(-size.x / 2f + UiLayout.RibbonSize.x / 2f, size.y / 2f);
            ribbon.transform.localPosition = ribbonCenter;
            ribbonText = sprites.MakeUiText(Button.Root, "RibbonText", UiLayout.RibbonFontSize, baseOrder + UiLayout.DialogTopOffset + 1);
            ribbonText.color = config.ButtonTextColor;
            ribbonText.transform.localPosition = ribbonCenter;
        }

        /// <summary>The button itself (press, enable, place).</summary>
        public UiButton Button { get; }

        /// <summary>Shows <paramref name="offer"/>: amount, ribbon, enabled state.</summary>
        public void Show(in CoinOffer offer)
        {
            Button.SetLabel(offer.AmountText);
            Button.SetEnabled(offer.IsEnabled);
            var hasRibbon = offer.Pack.Ribbon != CoinPackRibbon.None;
            ribbon.gameObject.SetActive(hasRibbon);
            ribbonText.gameObject.SetActive(hasRibbon);
            if (hasRibbon)
            {
                ribbon.color = offer.Pack.Ribbon == CoinPackRibbon.Best ? config.RibbonBestColor : config.RibbonPopularColor;
                ribbonText.SetText(offer.RibbonText);
            }
        }

        /// <summary>The button's centre in world space (where a coin burst starts).</summary>
        public Vector2 WorldCenter => Button.Root.position;

        /// <summary>Its size.</summary>
        public Vector2 Size => size;
    }

    /// <summary>What a frame of input on Booster purchase asked for.</summary>
    public enum PurchaseAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>The price button.</summary>
        Buy,

        /// <summary>The close button.</summary>
        Close
    }

    /// <summary>
    /// The Booster purchase dialog of a level (Module 32): the booster's icon,
    /// name and one line, "x3", the price button and the coin balance. Draws a
    /// <see cref="BoosterPurchasePresenter"/>; built once and reconfigured per booster.
    /// </summary>
    public sealed class BoosterPurchaseDialogView : DialogView
    {
        /// <summary>Title.</summary>
        public const string TitleText = "More boosters";

        private const float IconY = 3.6f;
        private const float NameY = 0.9f;
        private const float DescriptionY = -0.6f;
        private const float PackY = -2.3f;
        private const float BuyY = -4.4f;
        private const float CoinsY = -6.35f;

        // The card under the icon, the name and the line (Module 41).
        private const float CardY = 2.15f;
        private const float CardHeight = 6.8f;

        private readonly SpriteRenderer icon;
        private readonly TextMeshPro boosterName;
        private readonly TextMeshPro description;
        private readonly TextMeshPro pack;
        private readonly TextMeshPro coins;
        private readonly UiButton buy;
        private readonly UiButton[] dialogButtons;
        private int shownCoins = int.MinValue;

        /// <summary>Creates the hidden dialog under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public BoosterPurchaseDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "BoosterPurchase", sprites, config, UiLayout.PurchaseSize, TitleText, baseOrder)
        {
            Card("BoosterCard", CardY, CardWidth, CardHeight);
            icon = sprites.MakeSprite(Root, "Icon", sprites.Art.BoosterAddTray, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localPosition = new Vector2(0f, IconY);
            boosterName = Display("Name", new Vector2(0f, NameY), UiLayout.DialogBodyFontSize);
            description = Line("Description", DescriptionY, UiLayout.DialogNoteFontSize);
            pack = Display("Pack", new Vector2(0f, PackY), UiLayout.DialogTitleFontSize);
            buy = Button("Buy", UiLayout.DialogButtonSize, string.Empty, UiButtonKind.Special);
            buy.SetLocalPosition(new Vector2(0f, BuyY));
            coins = Line("Coins", CoinsY, UiLayout.DialogNoteFontSize);
            dialogButtons = new[] { buy, CloseButton };
        }

        /// <summary>Shows <paramref name="presenter"/>'s booster with <paramref name="boosterIcon"/>.</summary>
        public void Configure(BoosterPurchasePresenter presenter, Sprite boosterIcon)
        {
            icon.sprite = boosterIcon;
            icon.transform.localScale = SpriteLibrary.FitInside(boosterIcon, UiLayout.PurchaseIconSize);
            boosterName.SetText(presenter.Name);
            description.SetText(presenter.Description);
            pack.SetText(presenter.PackText);
            buy.SetLabel(presenter.PriceText);
            shownCoins = int.MinValue;
            Refresh(presenter);
        }

        /// <summary>Redraws the balance when it changed (after the coin-pack card).</summary>
        public void Refresh(BoosterPurchasePresenter presenter)
        {
            if (presenter.Coins != shownCoins)
            {
                shownCoins = presenter.Coins;
                coins.SetText(presenter.CoinsText);
            }
        }

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public PurchaseAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return PurchaseAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            return tapped == null ? PurchaseAction.None : tapped == buy ? PurchaseAction.Buy : PurchaseAction.Close;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);
    }

    /// <summary>
    /// The coin-pack card (Module 32, D25): "Not enough coins", the missing
    /// amount, one or two demo packs and the "Free demo" label. Draws a
    /// <see cref="CoinPackCardPresenter"/>; used over Heart refill on the map and
    /// over Booster purchase in a level.
    /// </summary>
    public sealed class CoinPackCardView : DialogView
    {
        /// <summary>Returned by <see cref="Poll"/> for the close button.</summary>
        public const int ClosePicked = -2;

        /// <summary>Returned by <see cref="Poll"/> when nothing was tapped.</summary>
        public const int NothingPicked = -1;

        private const float MissingY = 3.4f;
        private const float FirstPackY = 0.6f;
        private const float DemoY = -5.4f;

        private readonly TextMeshPro missing;
        private readonly CoinPackButton[] packs = new CoinPackButton[2];
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden card under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public CoinPackCardView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "CoinPackCard", sprites, config, UiLayout.CoinCardSize, CoinPackCardPresenter.Title, baseOrder)
        {
            missing = Line("Missing", MissingY, UiLayout.DialogBodyFontSize);
            for (var i = 0; i < packs.Length; i++)
            {
                packs[i] = new CoinPackButton(Root, "Pack" + i, sprites, config, UiLayout.WideButtonSize, baseOrder, false);
                packs[i].Button.SetLocalPosition(new Vector2(0f, FirstPackY - i * UiLayout.PanelRowSpacing));
            }

            var demo = Line("Demo", DemoY, UiLayout.DialogNoteFontSize);
            demo.SetText(CoinPackCardPresenter.DemoLabel);
            dialogButtons = new[] { packs[0].Button, packs[1].Button, CloseButton };
        }

        /// <summary>Shows <paramref name="presenter"/>'s missing amount and packs.</summary>
        public void Configure(CoinPackCardPresenter presenter)
        {
            missing.SetText(presenter.MissingText);
            var offers = presenter.Offers();
            for (var i = 0; i < packs.Length; i++)
            {
                var isShown = i < offers.Count;
                packs[i].Button.SetVisible(isShown);
                if (isShown)
                {
                    packs[i].Show(offers[i]);
                }
            }
        }

        /// <summary>The shown offer tapped this frame (0 or 1), <see cref="ClosePicked"/>, or <see cref="NothingPicked"/>.</summary>
        public int Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return NothingPicked;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == null)
            {
                return NothingPicked;
            }

            for (var i = 0; i < packs.Length; i++)
            {
                if (tapped == packs[i].Button)
                {
                    return i;
                }
            }

            return ClosePicked;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);
    }

    /// <summary>
    /// The demo coin shop of the map (Module 32, D66): every MetaConfig pack in
    /// two columns with its ribbon, and the "Free demo" label. Draws a
    /// <see cref="ShopPresenter"/>; the app root credits and starts the burst.
    /// Module 36 (D70): the shop is the Shop tab's full-screen page, centred in
    /// the page area between the tab bar and the top bar, with no close button,
    /// no dim and no in or out motion; the tab slide moves it sideways.
    /// </summary>
    public sealed class ShopDialogView : DialogView
    {
        private Vector2 pageCenter;

        /// <summary>Returned by <see cref="Poll"/> for the close button.</summary>
        public const int ClosePicked = -2;

        /// <summary>Returned by <see cref="Poll"/> when nothing was tapped.</summary>
        public const int NothingPicked = -1;

        private const int Columns = 2;
        private const float ColumnX = 3.7f;
        private const float FirstRowY = 6f;
        private const float RowSpacing = 4.4f;
        private const float DemoInset = 2f;
        private static readonly Vector2 PackSize = new Vector2(6.8f, 3f);

        private readonly List<CoinPackButton> packs = new List<CoinPackButton>();
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden shop under <paramref name="parent"/> with one button per pack of <paramref name="packCount"/>.</summary>
        public ShopDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder, int packCount)
            : base(parent, "Shop", sprites, config, UiLayout.ShopSize, ShopPresenter.Title, baseOrder, true)
        {
            dialogButtons = new UiButton[packCount + 1];
            for (var i = 0; i < packCount; i++)
            {
                var pack = new CoinPackButton(Root, "Pack" + i, sprites, config, PackSize, baseOrder, true);
                var column = i % Columns;
                var row = i / Columns;
                pack.Button.SetLocalPosition(new Vector2(column == 0 ? -ColumnX : ColumnX, FirstRowY - row * RowSpacing));
                packs.Add(pack);
                dialogButtons[i] = pack.Button;
            }

            dialogButtons[packCount] = CloseButton;
            SetCloseVisible(false);
            var demo = Line("Demo", -UiLayout.ShopSize.y / 2f + DemoInset, UiLayout.DialogBodyFontSize);
            demo.SetText(ShopPresenter.DemoLabel);
        }

        /// <summary>Centres the page in <paramref name="layout"/>'s page area (Module 36).</summary>
        public void ApplyPageLayout(in MenuLayout layout)
        {
            pageCenter = layout.PageArea.center;
            Root.localPosition = pageCenter;
        }

        /// <summary>Shows the page at once, unscaled.</summary>
        public void ShowPage()
        {
            Press.Cancel();
            Root.localScale = Vector3.one;
            Root.gameObject.SetActive(true);
        }

        /// <summary>Hides the page at once.</summary>
        public void HidePage()
        {
            Press.Cancel();
            Root.gameObject.SetActive(false);
        }

        /// <summary>Moves the page sideways by <paramref name="offsetX"/> world units from its centre (the tab slide).</summary>
        public void SetPageOffset(float offsetX) => Root.localPosition = new Vector3(pageCenter.x + offsetX, pageCenter.y, 0f);

        /// <summary>Shows every offer of <paramref name="presenter"/> (amount, ribbon, enabled).</summary>
        public void Refresh(ShopPresenter presenter)
        {
            var offers = presenter.Offers();
            for (var i = 0; i < packs.Count && i < offers.Count; i++)
            {
                packs[i].Show(offers[i]);
            }
        }

        /// <summary>World centre of pack <paramref name="index"/>'s button.</summary>
        public Vector2 PackCenter(int index) => packs[index].WorldCenter;

        /// <summary>The pack tapped this frame, <see cref="ClosePicked"/>, or <see cref="NothingPicked"/>.</summary>
        public int Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return NothingPicked;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == null)
            {
                return NothingPicked;
            }

            for (var i = 0; i < packs.Count; i++)
            {
                if (tapped == packs[i].Button)
                {
                    return i;
                }
            }

            return ClosePicked;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);
    }

    /// <summary>A one-line notice on the map with an OK button (Module 32: a level that could not be loaded).</summary>
    public sealed class NoticeDialogView : DialogView
    {
        /// <summary>Title.</summary>
        public const string TitleText = "Sorry!";

        /// <summary>The OK button.</summary>
        public const string OkLabel = "OK";

        /// <summary>The failed level line; {0} is the level number.</summary>
        public const string LevelFailedFormat = "Level {0} could not be loaded.";

        private const float LineY = 0.4f;
        private const float OkY = -2.2f;

        private readonly TextMeshPro line;
        private readonly UiButton ok;
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden notice under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public NoticeDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "Notice", sprites, config, UiLayout.NoticeSize, TitleText, baseOrder)
        {
            line = Line("Line", LineY, UiLayout.DialogBodyFontSize);
            ok = Button("Ok", UiLayout.DialogButtonSize, OkLabel, UiButtonKind.Main);
            ok.SetLocalPosition(new Vector2(0f, OkY));
            dialogButtons = new[] { ok, CloseButton };
        }

        /// <summary>Sets the line.</summary>
        public void SetText(string text) => line.SetText(text);

        /// <summary>True on the frame OK or close was tapped.</summary>
        public bool Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return false;
            }

            return Press.Poll(input, dialogButtons) != null;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);
    }
}
