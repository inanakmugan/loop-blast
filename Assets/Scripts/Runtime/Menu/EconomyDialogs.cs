using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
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

        private const float IconY = FixedDialogRows.Purchase.IconY;
        private const float NameY = FixedDialogRows.Purchase.NameY;
        private const float DescriptionY = FixedDialogRows.Purchase.DescriptionY;
        private const float PackY = FixedDialogRows.Purchase.PackY;
        private const float BuyY = FixedDialogRows.Purchase.BuyY;
        private const float CoinsY = FixedDialogRows.Purchase.CoinsY;

        // The card under the icon, the name and the line (Module 41).
        private const float CardY = FixedDialogRows.Purchase.CardY;
        private const float CardHeight = FixedDialogRows.Purchase.CardHeight;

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
            // Module 45 (D80): the name and the line on the cream card in navy; "x3" and the coins white on the panel.
            boosterName = CardDisplay("Name", new Vector2(0f, NameY), config.CardTextFontSize);
            description = CardLine("Description", DescriptionY, config.CardTextFontSize);
            pack = Headline("Pack", new Vector2(0f, PackY), config.PanelHeadlineFontSize);
            buy = Button("Buy", config.DialogButtonSize, string.Empty, UiButtonKind.Special);
            buy.SetLocalPosition(new Vector2(0f, BuyY));
            coins = Line("Coins", CoinsY, config.DialogNoteFontSize);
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
    /// amount, one or two demo packs and the demo note. Draws a
    /// <see cref="CoinPackCardPresenter"/>; used over Heart refill on the map and
    /// over Booster purchase in a level. Module 42 (D76): each pack is a row of the
    /// Shop's parts (<see cref="CoinPackParts"/>: picture, coin and amount, the
    /// orange demo price) and the note line is the Shop's.
    /// </summary>
    public sealed class CoinPackCardView : DialogView
    {
        /// <summary>Returned by <see cref="Poll"/> for the close button.</summary>
        public const int ClosePicked = -2;

        /// <summary>Returned by <see cref="Poll"/> when nothing was tapped.</summary>
        public const int NothingPicked = -1;

        private readonly TextMeshPro missing;
        private readonly CoinPackParts[] packs = new CoinPackParts[CoinPackCardPresenter.MaxOffers];
        private readonly UiButton[] dialogButtons;

        /// <summary>
        /// Creates the hidden card under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>. Module 42
        /// follow-up: the lines and rows follow <see cref="UiConfig.CoinCardStack"/>, the missing line close under the
        /// ribbon and room above every row for its tag.
        /// </summary>
        public CoinPackCardView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "CoinPackCard", sprites, config, UiLayout.CoinCardSize, CoinPackCardPresenter.Title, baseOrder)
        {
            var places = config.CoinCardStack(packs.Length);
            // Module 45 follow-up: the missing line in the panel line size, the amounts in the card text size, the demo
            // note in the note size (the Shop page keeps its own sizes until Module 46).
            missing = Line("Missing", places.MissingY, config.PanelLineFontSize);
            var rowSize = new Vector2(CardWidth, config.CoinCardRowHeight);
            var parts = ShopLayout.RowParts(rowSize, config.PackSizes(config.CoinCardPriceWidth));
            for (var i = 0; i < packs.Length; i++)
            {
                packs[i] = new CoinPackParts(Root, "Pack" + i, sprites, config, rowSize, parts, baseOrder, true, config.CardTextFontSize);
                packs[i].Button.SetLocalPosition(new Vector2(0f, places.RowY(i)));
            }

            var demo = Line("Demo", places.NoteY, config.DialogNoteFontSize);
            demo.SetText(CoinPackCardPresenter.DemoLabel);
            dialogButtons = new[] { packs[0].Button, packs[1].Button, CloseButton };
        }

        /// <summary>Test hook (Module 42): the row of shown offer <paramref name="index"/>.</summary>
        internal CoinPackParts PackRow(int index) => packs[index];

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
    /// two columns with its tag, and the demo note. Draws a
    /// <see cref="ShopPresenter"/>; the app root credits and starts the burst.
    /// Module 36 (D70): the shop is the Shop tab's full-screen page, centred in
    /// the page area between the tab bar and the top bar, with no close button,
    /// no dim and no in or out motion; the tab slide moves it sideways.
    /// Module 42 (D76): the kit's frame with the "Shop" ribbon, the packs as
    /// cards (<see cref="CoinPackParts"/>) in a grid between the ribbon and the
    /// note line "Prices are for demo only. Purchases are free."
    /// </summary>
    public sealed class ShopDialogView : DialogView
    {
        private Vector2 pageCenter;

        /// <summary>Returned by <see cref="Poll"/> for the close button.</summary>
        public const int ClosePicked = -2;

        /// <summary>Returned by <see cref="Poll"/> when nothing was tapped.</summary>
        public const int NothingPicked = -1;

        private readonly List<CoinPackParts> packs = new List<CoinPackParts>();
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden shop under <paramref name="parent"/> with one card per pack of <paramref name="packCount"/>.</summary>
        public ShopDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder, int packCount)
            : base(parent, "Shop", sprites, config, UiLayout.ShopSize, ShopPresenter.Title, baseOrder)
        {
            dialogButtons = new UiButton[packCount + 1];
            var area = config.ShopGridArea;
            var columns = config.ShopColumns;
            var rows = ShopLayout.RowsFor(packCount, columns);
            for (var i = 0; i < packCount; i++)
            {
                var cell = ShopLayout.Cell(area, i, columns, rows, config.ShopCardGap, config.ShopRowGap);
                var parts = ShopLayout.CardParts(cell.size, config.PackSizes(config.CoinCardPriceWidth));
                var pack = new CoinPackParts(Root, "Pack" + i, sprites, config, cell.size, parts, baseOrder, true);
                pack.Button.SetLocalPosition(cell.center);
                packs.Add(pack);
                dialogButtons[i] = pack.Button;
            }

            dialogButtons[packCount] = CloseButton;
            SetCloseVisible(false);
            var noteHeight = UiLayout.LineHeight(config.ShopNoteFontSize);
            var note = Line("Demo", ShopLayout.NoteCenter(UiLayout.ShopSize, config.DialogPadding, noteHeight, config.ShopGap).y, config.ShopNoteFontSize);
            note.SetText(ShopPresenter.DemoLabel);
        }

        /// <summary>Test hook (Module 42): the card of pack <paramref name="index"/>.</summary>
        internal CoinPackParts Pack(int index) => packs[index];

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

        /// <summary>Shows every offer of <paramref name="presenter"/> (picture, amount, demo price, tag, enabled).</summary>
        public void Refresh(ShopPresenter presenter)
        {
            var offers = presenter.Offers();
            for (var i = 0; i < packs.Count && i < offers.Count; i++)
            {
                packs[i].Show(offers[i]);
            }
        }

        /// <summary>World centre of pack <paramref name="index"/>'s button.</summary>
        public Vector2 PackCenter(int index) => packs[index].Button.Root.position;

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

        private const float LineY = FixedDialogRows.Notice.LineY;
        private const float OkY = FixedDialogRows.Notice.OkY;

        private readonly TextMeshPro line;
        private readonly UiButton ok;
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden notice under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public NoticeDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "Notice", sprites, config, UiLayout.NoticeSize, TitleText, baseOrder)
        {
            line = Line("Line", LineY, config.PanelLineFontSize);
            ok = Button("Ok", config.DialogButtonSize, OkLabel, UiButtonKind.Main);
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
