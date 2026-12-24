using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of input on the win screen asked for.</summary>
    public enum WinAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>Continue: back to the map.</summary>
        Continue,

        /// <summary>x2: start the representative ad.</summary>
        Double
    }

    /// <summary>What a frame of input on the continue offer asked for.</summary>
    public enum ContinueAction
    {
        /// <summary>Nothing (also while "Show the game" is held).</summary>
        None,

        /// <summary>Continue.</summary>
        Continue,

        /// <summary>The close button: the continue is declined.</summary>
        Decline
    }

    /// <summary>What a frame of input on the loss warning asked for.</summary>
    public enum WarningAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>The action: Give up, Restart or Leave.</summary>
        Confirm,

        /// <summary>Keep playing: back to the dialog the warning came from.</summary>
        KeepPlaying
    }

    /// <summary>What a frame of input on the Defeated card asked for.</summary>
    public enum DefeatedAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>Retry, through the heart check.</summary>
        Retry,

        /// <summary>Back to the map.</summary>
        Map
    }

    /// <summary>
    /// The win screen of a level (Module 33): "Level N", "Completed", a row of
    /// reward cards (built once, UiConfig rewardCardCapacity; this module fills one
    /// with the win coins and counts them up), Continue, and from the WinAdDouble
    /// level x2. Draws a <see cref="WinScreenPresenter"/>; tinted by the level's tier.
    /// Module 37: under the coin cards the event cards (the Win Streak, then the Pixel
    /// Pass, built once), shown together after the coin count-up, whose bars fill one
    /// after the other (<see cref="EventCardLayout"/>); the screen is as tall as the cards it
    /// shows, at most UiConfig winScreenEventsHeight, and the tier tint stays on its frame
    /// and ribbon. Module 39 (D73): "Completed" and the coin amount larger, the coin without
    /// a card, on a soft warm glow (<see cref="RewardCardRow"/>). Module 41 (D75): the event
    /// cards on the kit's card and bar; follow-up: each card shows the rewards its event paid
    /// on its note line, so no row of tier rewards stands alone under the cards. Module 45 (D80): the toy panel and
    /// title plate in the tier colour, the event cards cream with navy text and the toy bar, Continue yellow, x2 blue.
    /// </summary>
    public sealed class WinScreenView : DialogView
    {
        private readonly TextMeshPro subtitle;
        private readonly EventCardView[] eventCards = new EventCardView[EventCardCount];

        // Module 39: the coin on its glow (RewardCardRow, D73).
        private readonly RewardCardRow coinCards;
        private int shownEventCards;
        private float sequenceElapsed;

        // The win screen shows at most one card per event kind.
        private const int EventCardCount = 2;

        private readonly UiButton continueButton;
        private readonly UiButton doubleButton;
        private readonly UiButton[] dialogButtons;
        private WinScreenPresenter shown;
        private int coinCard = -1;
        private float countFrom;
        private float countTo;
        private float countElapsed;
        private int shownCount = int.MinValue;
        private bool wasDoubleOffered;

        /// <summary>Creates the hidden win screen under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public WinScreenView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "WinScreen", sprites, config, UiLayout.WinScreenSize, string.Empty, baseOrder)
        {
            SetCloseVisible(false);

            // Module 39: "Completed" and the coin amount larger; Module 41: in the display font.
            subtitle = Headline("Subtitle", new Vector2(0f, EventCardLayout.SubtitleY(UiLayout.WinScreenSize.y)), config.WinCompletedFontSize);
            subtitle.SetText(WinScreenPresenter.SubtitleText);
            coinCards = new RewardCardRow(Root, "Cards", sprites, config, config.RewardCardCapacity, baseOrder);

            continueButton = Button("Continue", config.DialogButtonSize, WinScreenPresenter.ContinueLabel, UiButtonKind.Main);

            // x2 is an ad action: the second button and a code-drawn "video" icon left of the label.
            doubleButton = Button("Double", config.DialogButtonSize, WinScreenPresenter.DoubleLabel, UiButtonKind.Second);
            AdIcon.AddTo(doubleButton.Root, sprites, config, baseOrder);
            dialogButtons = new[] { continueButton, doubleButton };
            for (var i = 0; i < eventCards.Length; i++)
            {
                eventCards[i] = new EventCardView(Root, i, sprites, config, baseOrder);
            }
        }

        /// <summary>Test hook (Module 41): the Continue button's face.</summary>
        internal Sprite ContinueSprite => continueButton.FaceSprite;

        /// <summary>Test hook: the coin number shown now.</summary>
        internal int ShownCount => shownCount;

        /// <summary>Test hook (Module 39): the icon of the first coin card.</summary>
        internal SpriteRenderer CoinCardIcon => coinCards.IconAt(0);

        /// <summary>Test hook (Module 39 follow-up): the glow under the first coin.</summary>
        internal SpriteRenderer CoinCardGlow => coinCards.GlowAt(0);

        /// <summary>Test hook (Module 39): the event card at <paramref name="index"/>.</summary>
        internal EventCardView EventCard(int index) => eventCards[index];

        /// <summary>Test hook (Module 37): event cards drawn now.</summary>
        internal int EventCardsShown
        {
            get
            {
                var count = 0;
                foreach (var card in eventCards)
                {
                    count += card.IsShown ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>Test hook (Module 37): the title of event card <paramref name="index"/> as drawn.</summary>
        internal string EventCardTitle(int index) => eventCards[index].TitleShown;

        /// <summary>Test hook (Module 41 follow-up): the gain badge of event card <paramref name="index"/> as drawn ("+2").</summary>
        internal string EventCardGain(int index) => eventCards[index].GainShown;

        /// <summary>Test hook (Module 37): the event card height of this screen's UiConfig.</summary>
        internal float EventCardHeight => Config.EventCardSize.y;

        /// <summary>Test hook (Module 37): the tallest this screen may grow (UiConfig winScreenEventsHeight).</summary>
        internal float MaxHeight => Config.WinScreenEventsHeight;

        /// <summary>Test hook (Module 37): the screen's height now.</summary>
        internal float Height => Size.y;

        /// <summary>Shows <paramref name="presenter"/>'s win: its cards from 0, Continue, and x2 when offered.</summary>
        public void Configure(WinScreenPresenter presenter)
        {
            shown = presenter;
            SetTitle(presenter.TitleText);
            coinCard = -1;

            // Module 37: the screen is as tall as the event cards it shows (D71); every row is measured from the top edge.
            shownEventCards = Mathf.Min(presenter.EventCards.Count, eventCards.Length);
            Resize(EventCardLayout.ScreenSize(shownEventCards, Config.EventCardSize.y, Config.WinScreenEventsHeight));
            var height = Size.y;
            var cardsY = EventCardLayout.CoinCardsY(height);
            var buttonsY = EventCardLayout.ButtonsY(height);
            subtitle.transform.localPosition = new Vector2(0f, EventCardLayout.SubtitleY(height));
            for (var i = 0; i < eventCards.Length; i++)
            {
                if (i < shownEventCards)
                {
                    eventCards[i].Configure(presenter.EventCards[i], new Vector2(0f, EventCardLayout.EventCardY(height, i, Config.EventCardSize.y)));
                }
                else
                {
                    eventCards[i].Hide();
                }
            }

            sequenceElapsed = 0f;

            var cards = presenter.Cards;
            coinCards.Root.localPosition = new Vector2(0f, cardsY);
            coinCards.Layout(cards.Count, 1f);
            for (var i = 0; i < coinCards.Count; i++)
            {
                var card = cards[i];
                var icon = card.IsCoins ? Sprites.Icons.Coin : null;
                if (card.IsCoins && coinCard < 0)
                {
                    coinCard = i;
                    coinCards.SetCard(i, icon, string.Empty);
                }
                else
                {
                    coinCards.SetCard(i, icon, card.Reward.ToString());
                }
            }

            coinCards.Reveal(coinCards.Count);

            wasDoubleOffered = presenter.HasDouble;
            doubleButton.SetVisible(presenter.HasDouble);
            continueButton.SetLocalPosition(new Vector2(presenter.HasDouble ? -UiLayout.DialogButtonSpacing / 2f : 0f, buttonsY));
            doubleButton.SetLocalPosition(new Vector2(UiLayout.DialogButtonSpacing / 2f, buttonsY));
            countFrom = 0f;
            countTo = presenter.ShownCoins;
            countElapsed = 0f;
            shownCount = int.MinValue;
            Refresh();
            ShowCount(0);
        }

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public WinAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return WinAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            return tapped == null ? WinAction.None : tapped == doubleButton ? WinAction.Double : WinAction.Continue;
        }

        /// <summary>Advances the motion, the press squash and the coin count-up; redraws the buttons from the presenter.</summary>
        public void Animate(float deltaSeconds)
        {
            AnimateDialog(deltaSeconds, dialogButtons);
            if (shown == null)
            {
                return;
            }

            Refresh();
            if (shown.ShownCoins != Mathf.RoundToInt(countTo))
            {
                // x2 paid out: count on from where the number is to the doubled total.
                countFrom = Mathf.Max(0, shownCount);
                countTo = shown.ShownCoins;
                countElapsed = 0f;
            }

            if (countElapsed < Config.WinCountUpSeconds)
            {
                countElapsed = Mathf.Min(Config.WinCountUpSeconds, countElapsed + deltaSeconds);
            }

            ShowCount(Mathf.RoundToInt(Mathf.Lerp(countFrom, countTo, countElapsed / Config.WinCountUpSeconds)));

            // Module 37: after the count-up every event card shows at once and their bars fill in turn (D71: no empty
            // slot while a card waits); each card's rewards come with its note once its bar has filled.
            sequenceElapsed += deltaSeconds;
            var areCardsShown = EventCardLayout.AreCardsShown(sequenceElapsed, Config.WinCountUpSeconds);
            for (var i = 0; i < shownEventCards; i++)
            {
                eventCards[i].SetShown(areCardsShown);
                eventCards[i].SetProgress(EventCardLayout.CardProgress(sequenceElapsed, i, Config.WinCountUpSeconds, Config.EventCardFillSeconds,
                    Config.EventCardDelaySeconds));
            }
        }

        private void Refresh()
        {
            continueButton.SetEnabled(shown.IsContinueEnabled);
            if (wasDoubleOffered)
            {
                doubleButton.SetEnabled(shown.IsDoubleEnabled);
                doubleButton.SetLabel(shown.DoubleText);
            }
        }

        private void ShowCount(int value)
        {
            if (coinCard < 0 || value == shownCount)
            {
                return;
            }

            shownCount = value;
            coinCards.SetAmount(coinCard, "+{0}", value);
        }
    }

    /// <summary>
    /// The continue offer (Module 33, D25, D67): title and line per loss reason,
    /// an icon (the Slot or the Lock image; the toy Slot well since Module 44), Continue with its price, the
    /// coin balance, "Show the game" and close (decline). While "Show the game" is
    /// held the dialog hides, and with it the backdrop, so the Board shows;
    /// releasing brings it back.
    /// </summary>
    public sealed class ContinueOfferView : DialogView
    {
        private const float IconY = FixedDialogRows.Continue.IconY;
        private const float LineY = FixedDialogRows.Continue.LineY;
        private const float ContinueY = FixedDialogRows.Continue.ContinueY;
        private const float ShowGameY = FixedDialogRows.Continue.ShowGameY;
        private const float CoinsY = FixedDialogRows.Continue.CoinsY;

        // The card under the icon and the line (Module 41).
        private const float CardY = FixedDialogRows.Continue.CardY;
        private const float CardHeight = FixedDialogRows.Continue.CardHeight;

        private readonly SpriteRenderer icon;
        private readonly TextMeshPro line;
        private readonly TextMeshPro coins;
        private readonly UiButton continueButton;
        private readonly UiButton showGameButton;
        private readonly UiButton[] dialogButtons;
        private int shownCoins = int.MinValue;
        private string shownPrice;

        /// <summary>Creates the hidden offer under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public ContinueOfferView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "ContinueOffer", sprites, config, UiLayout.ContinueOfferSize, string.Empty, baseOrder)
        {
            Card("ReasonCard", CardY, CardWidth, CardHeight);
            icon = sprites.MakeSprite(Root, "Icon", sprites.Kit.ToySlot.Sprite, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            sprites.ShowLossArt(icon, false, UiLayout.ContinueIconSize, new Vector2(0f, IconY));

            // Module 45 (D80): the reason's line on the cream card in navy; the coin line white on the panel.
            line = CardLine("Line", LineY, config.CardTextFontSize);
            continueButton = Button("Continue", config.WideButtonSize, string.Empty, UiButtonKind.Special);
            continueButton.SetLocalPosition(new Vector2(0f, ContinueY));
            showGameButton = Button("ShowGame", config.WideButtonSize, ContinueOfferPresenter.ShowGameLabel, UiButtonKind.Second);
            showGameButton.SetLocalPosition(new Vector2(0f, ShowGameY));
            coins = Line("Coins", CoinsY, config.DialogNoteFontSize);
            dialogButtons = new[] { continueButton, showGameButton, CloseButton };
        }

        /// <summary>Test hook (Module 41): the Continue button's face.</summary>
        internal Sprite ContinueSprite => continueButton.FaceSprite;

        /// <summary>Test hook (Module 44 follow-up): the loss picture shown (the toy Slot well or the Lock).</summary>
        internal Sprite IconSprite => icon.sprite;

        /// <summary>Whether "Show the game" is held now: the dialog is hidden.</summary>
        public bool IsShowingGame { get; private set; }

        /// <summary>Shows <paramref name="presenter"/>'s reason, price and balance.</summary>
        public void Configure(ContinueOfferPresenter presenter)
        {
            SetTitle(presenter.Title);
            line.SetText(presenter.Line);
            Sprites.ShowLossArt(icon, presenter.Kind == LossKind.Locked, UiLayout.ContinueIconSize, new Vector2(0f, IconY));
            shownCoins = int.MinValue;
            shownPrice = null;
            SetShowingGame(false);
            Refresh(presenter);
        }

        /// <summary>Redraws the price and the balance when they changed (after the coin-pack card, or the next continue).</summary>
        public void Refresh(ContinueOfferPresenter presenter)
        {
            if (presenter.ContinueText != shownPrice)
            {
                // Special when it costs coins, Main when it is free (Module 41, D75); both are yellow since Module 45 (D80).
                shownPrice = presenter.ContinueText;
                continueButton.SetKind(presenter.Price == 0 ? UiButtonKind.Main : UiButtonKind.Special);
                continueButton.SetLabel(shownPrice);
            }

            if (presenter.Coins != shownCoins)
            {
                shownCoins = presenter.Coins;
                coins.SetText(presenter.CoinsText);
            }
        }

        /// <summary>Handles one frame of <paramref name="input"/>: taps on Continue and close, and the "Show the game" hold.</summary>
        public ContinueAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                SetShowingGame(false);
                return ContinueAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);

            // Held: the press began on "Show the game" and the pointer is still down (a hidden button takes no tap).
            SetShowingGame(Press.Held == showGameButton && input.IsHeld);
            if (tapped == null || tapped == showGameButton)
            {
                return ContinueAction.None;
            }

            return tapped == continueButton ? ContinueAction.Continue : ContinueAction.Decline;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);

        private void SetShowingGame(bool isShowing)
        {
            if (IsShowingGame == isShowing)
            {
                return;
            }

            IsShowingGame = isShowing;
            Root.gameObject.SetActive(!isShowing);
        }
    }

    /// <summary>
    /// The single loss warning (Module 33, D24, D67): the action's title, the
    /// list of what it would lose (rows built once, UiLayout.MaxLossLines), the
    /// action's button and "Keep playing". Draws a <see cref="LossWarningPresenter"/>.
    /// Module 41 follow-up: each row is the item's icon with the red loss beside it
    /// ("-1") and a caption under them ("Hearts left: 4"); the card is as tall as
    /// its rows, with one even gap between the ribbon, the card, the buttons and the
    /// frame (<see cref="DialogLayout.ConfirmHeight"/>).
    /// </summary>
    public sealed class LossWarningView : DialogView
    {
        private readonly SpriteRenderer[] icons = new SpriteRenderer[UiLayout.MaxLossLines];
        private readonly TextMeshPro[] amounts = new TextMeshPro[UiLayout.MaxLossLines];
        private readonly TextMeshPro[] captions = new TextMeshPro[UiLayout.MaxLossLines];
        private readonly UiCard rowsCard;
        private readonly UiButton actionButton;
        private readonly UiButton keepButton;
        private readonly UiButton[] dialogButtons;
        private int shownRows;

        /// <summary>Creates the hidden warning under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public LossWarningView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "LossWarning", sprites, config, UiLayout.LossWarningSize, string.Empty, baseOrder)
        {
            SetCloseVisible(false);
            rowsCard = Card("RowsCard", Rect.zero);
            for (var i = 0; i < icons.Length; i++)
            {
                icons[i] = sprites.MakeSprite(Root, "Icon" + i, sprites.Icons.Heart, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
                // Module 45 second follow-up: on the cream card, the cream card style in the loss red.
                amounts[i] = CardText("Amount" + i, Vector2.zero, config.LossAmountFontSize, config.HeartColor);
                // Module 45 (D80): navy on the cream card; the red loss stays red.
                captions[i] = CardLine("Caption" + i, 0f, config.LossCaptionFontSize);
            }

            actionButton = Button("Action", config.DialogButtonSize, string.Empty, UiButtonKind.Leave);
            keepButton = Button("KeepPlaying", config.DialogButtonSize, LossWarningPresenter.KeepPlayingLabel, UiButtonKind.Main);
            dialogButtons = new[] { actionButton, keepButton };
        }

        /// <summary>Shows <paramref name="presenter"/>'s title, rows and action, on a card sized to them.</summary>
        public void Configure(LossWarningPresenter presenter)
        {
            SetTitle(presenter.Title);
            var sizes = Config.ConfirmSizes;
            shownRows = Mathf.Min(presenter.Lines.Count, icons.Length);
            Resize(new Vector2(UiLayout.LossWarningSize.x, DialogLayout.ConfirmHeight(shownRows, sizes)));
            var height = Size.y;
            rowsCard.SetRect(DialogLayout.ConfirmCard(shownRows, height, CardWidth, sizes));
            for (var i = 0; i < icons.Length; i++)
            {
                var isShown = i < shownRows;
                icons[i].gameObject.SetActive(isShown);
                amounts[i].gameObject.SetActive(isShown);
                captions[i].gameObject.SetActive(isShown);
                if (isShown)
                {
                    ShowRow(i, presenter.Lines[i], DialogLayout.ConfirmRowTop(i, shownRows, height, sizes), sizes);
                }
            }

            var buttonsY = DialogLayout.ConfirmButtonsY(shownRows, height, sizes);
            actionButton.SetLocalPosition(new Vector2(-UiLayout.DialogButtonSpacing / 2f, buttonsY));
            keepButton.SetLocalPosition(new Vector2(UiLayout.DialogButtonSpacing / 2f, buttonsY));
            actionButton.SetLabel(presenter.ActionLabel);
        }

        // The icon and the red loss centred together on the row's top line, the caption centred under them.
        private void ShowRow(int index, in LossLine line, float rowTop, in ConfirmSizes sizes)
        {
            var amount = amounts[index];
            amount.SetText(line.AmountText);
            captions[index].SetText(line.CaptionText);
            var sprite = IconOf(line.Item);
            var icon = icons[index];
            icon.gameObject.SetActive(sprite != null);
            var iconSize = sprite != null ? sizes.IconSize : 0f;
            var gap = sprite != null ? Config.LossPairGap : 0f;
            var width = amount.GetPreferredValues(line.AmountText).x;
            var y = DialogLayout.LossIconY(rowTop, sizes);
            if (sprite != null)
            {
                icon.sprite = sprite;
                icon.transform.localScale = SpriteLibrary.FitInside(sprite, iconSize);
                icon.transform.localPosition = new Vector2(DialogLayout.PairIconX(width, iconSize, gap), y);
            }

            amount.transform.localPosition = new Vector2(DialogLayout.PairLabelX(width, iconSize, gap), y);
            captions[index].transform.localPosition = new Vector2(0f, DialogLayout.LossCaptionY(rowTop, sizes));
        }

        /// <summary>Test hook (Module 41): the action button's face.</summary>
        internal Sprite ActionSprite => actionButton.FaceSprite;

        /// <summary>Test hook (Module 39): the icon of row <paramref name="index"/>, or null when it has none.</summary>
        internal Sprite LineIconOf(int index) => icons[index].gameObject.activeSelf ? icons[index].sprite : null;

        /// <summary>Test hook (Module 41 follow-up): row <paramref name="index"/>'s red loss and caption as drawn.</summary>
        internal string RowShown(int index) => amounts[index].text + " " + captions[index].text;

        /// <summary>Test hook (Module 41 follow-up): the warning's height now.</summary>
        internal float Height => Size.y;

        // The heart for the heart line, the flame for the Win Streak line, nothing for other lines.
        private Sprite IconOf(LossItem item) =>
            item.IsHeart ? Sprites.Icons.Heart : item.EventKind == EventKind.WinStreak ? Sprites.Icons.Streak : null;

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public WarningAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return WarningAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            return tapped == null ? WarningAction.None : tapped == actionButton ? WarningAction.Confirm : WarningAction.KeepPlaying;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);
    }

    /// <summary>
    /// The Defeated card (Module 33, D67): "Level N", "Defeated", the heart with
    /// its count, and when a heart is lost a second heart that rises and fades
    /// over UiConfig heartLeaveSeconds while the count drops ("-1"); the infinity
    /// sign while unlimited. Retry and Map. Draws a <see cref="DefeatedCardPresenter"/>.
    /// </summary>
    public sealed class DefeatedCardView : DialogView
    {
        private const float SubtitleY = FixedDialogRows.Defeated.SubtitleY;
        private const float HeartY = FixedDialogRows.Defeated.HeartY;
        private const float LostTextX = FixedDialogRows.Defeated.LostTextX;
        private const float ButtonsY = FixedDialogRows.Defeated.ButtonsY;

        // The card under the heart (Module 41); tall enough for the leaving heart's first part.
        private const float CardY = FixedDialogRows.Defeated.CardY;
        private const float CardHeight = FixedDialogRows.Defeated.CardHeight;

        // One under the leaving heart; the button faces that use this layer are never near it.
        private const int StayingHeartLayer = UiLayout.DialogLayer.ButtonFace;

        private readonly TextMeshPro subtitle;
        private readonly SpriteRenderer heart;
        private readonly SpriteRenderer leavingHeart;
        private readonly TextMeshPro count;
        private readonly TextMeshPro lost;
        private readonly UiButton retryButton;
        private readonly UiButton mapButton;
        private readonly UiButton[] dialogButtons;
        private DefeatedCardPresenter shown;
        private float leaveElapsed;
        private bool isLeaving;

        /// <summary>Creates the hidden card under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public DefeatedCardView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "Defeated", sprites, config, UiLayout.DefeatedSize, string.Empty, baseOrder)
        {
            SetCloseVisible(false);
            subtitle = Headline("Subtitle", new Vector2(0f, SubtitleY), config.PanelHeadlineFontSize);
            subtitle.SetText(DefeatedCardPresenter.SubtitleText);
            Card("HeartCard", CardY, CardWidth, CardHeight);
            // Module 54: the leaving heart in front of the one that stays, so its whole shape is seen rising.
            heart = sprites.MakeSprite(Root, "Heart", sprites.Icons.Heart, Color.white, baseOrder + StayingHeartLayer);
            heart.transform.localPosition = new Vector2(0f, HeartY);
            heart.transform.localScale = SpriteLibrary.FitInside(heart.sprite, UiLayout.DefeatedHeartSize);
            leavingHeart = sprites.MakeSprite(Root, "LeavingHeart", sprites.Icons.Heart, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            leavingHeart.transform.localScale = heart.transform.localScale;
            leavingHeart.gameObject.SetActive(false);
            count = Display("Count", new Vector2(0f, HeartY), UiLayout.DialogTitleFontSize);
            // Module 45 second follow-up: the "-1" sits on the cream card, in the cream card style in the loss red.
            lost = CardText("Lost", new Vector2(LostTextX, HeartY), UiLayout.DialogTitleFontSize, config.HeartColor);
            retryButton = Button("Retry", config.DialogButtonSize, DefeatedCardPresenter.RetryLabel, UiButtonKind.Main, sprites.Kit.IconRestart);
            retryButton.SetLocalPosition(new Vector2(-UiLayout.DialogButtonSpacing / 2f, ButtonsY));
            mapButton = Button("Map", config.DialogButtonSize, DefeatedCardPresenter.MapLabel, UiButtonKind.Second, sprites.Kit.IconHome);
            mapButton.SetLocalPosition(new Vector2(UiLayout.DialogButtonSpacing / 2f, ButtonsY));
            dialogButtons = new[] { retryButton, mapButton };
        }

        /// <summary>Shows <paramref name="presenter"/>'s card; a lost heart starts leaving at once.</summary>
        public void Configure(DefeatedCardPresenter presenter)
        {
            shown = presenter;
            SetTitle(presenter.TitleText);
            count.SetText(presenter.BeforeText);
            lost.SetText(string.Empty);
            isLeaving = presenter.IsHeartLost;
            leaveElapsed = 0f;
            leavingHeart.gameObject.SetActive(isLeaving);
            leavingHeart.transform.localPosition = heart.transform.localPosition;
            if (!isLeaving)
            {
                count.SetText(presenter.AfterText);
            }
        }

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public DefeatedAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return DefeatedAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            return tapped == null ? DefeatedAction.None : tapped == retryButton ? DefeatedAction.Retry : DefeatedAction.Map;
        }

        /// <summary>Advances the motion, the press squash and the leaving heart.</summary>
        public void Animate(float deltaSeconds)
        {
            AnimateDialog(deltaSeconds, dialogButtons);
            if (!isLeaving || shown == null)
            {
                return;
            }

            leaveElapsed += deltaSeconds;
            var t = Mathf.Clamp01(leaveElapsed / Config.HeartLeaveSeconds);
            leavingHeart.transform.localPosition = new Vector2(0f, HeartY + Config.HeartLeaveRise * t);
            leavingHeart.color = new Color(1f, 1f, 1f, 1f - t);
            if (t >= 1f)
            {
                isLeaving = false;
                leavingHeart.gameObject.SetActive(false);
                count.SetText(shown.AfterText);
                lost.SetText(shown.LostText);
            }
        }
    }

    /// <summary>What a frame of input on the free play result card asked for (Module 50).</summary>
    public enum FreePlayResultAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>Next level (a win) or Try again (a loss).</summary>
        Main,

        /// <summary>Back to Level Select.</summary>
        LevelSelect
    }

    /// <summary>
    /// The free play result card (Module 50) on the Defeated card's size and tier tint: "Level N", "Level complete" or
    /// "Level failed", the note on a cream card, and Next level or Try again beside Level Select (Level Select alone and
    /// centred after the last level's win). Closed only by its buttons. Draws <see cref="FreePlayResultPresenter"/>.
    /// </summary>
    public sealed class FreePlayResultView : DialogView
    {
        private readonly TextMeshPro subtitle;
        private readonly TextMeshPro note;
        private readonly UiButton nextButton;
        private readonly UiButton retryButton;
        private readonly UiButton levelSelectButton;
        private readonly UiButton[] dialogButtons;
        private UiButton mainButton;

        /// <summary>Creates the hidden card under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public FreePlayResultView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "FreePlayResult", sprites, config, UiLayout.DefeatedSize, string.Empty, baseOrder)
        {
            SetCloseVisible(false);
            subtitle = Headline("Subtitle", new Vector2(0f, FixedDialogRows.FreePlayResult.SubtitleY), config.PanelHeadlineFontSize);
            Card("NoteCard", FixedDialogRows.FreePlayResult.CardY, CardWidth, FixedDialogRows.FreePlayResult.CardHeight);
            note = CardLine("Note", FixedDialogRows.FreePlayResult.NoteY, config.CardTextFontSize);
            nextButton = Button("Next", config.DialogButtonSize, FreePlayResultPresenter.NextLabel, UiButtonKind.Main, sprites.Kit.IconResume);
            retryButton = Button("Retry", config.DialogButtonSize, FreePlayResultPresenter.RetryLabel, UiButtonKind.Main, sprites.Kit.IconRestart);
            levelSelectButton = Button("LevelSelect", config.DialogButtonSize, FreePlayResultPresenter.LevelSelectLabel, UiButtonKind.Second,
                sprites.Kit.IconHome);
            mainButton = nextButton;
            dialogButtons = new[] { nextButton, retryButton, levelSelectButton };
        }

        /// <summary>The card shown now, or null.</summary>
        public FreePlayResultPresenter Shown { get; private set; }

        /// <summary>The subtitle now.</summary>
        public string SubtitleText => subtitle.text;

        /// <summary>The note now.</summary>
        public string NoteText => note.text;

        /// <summary>Whether the main button (Next level or Try again) shows.</summary>
        public bool IsMainShown => mainButton.Root.gameObject.activeSelf;

        /// <summary>The main button's world centre (a test's tap).</summary>
        public Vector2 MainWorldCenter => mainButton.Root.position;

        /// <summary>The Level Select button's world centre (a test's tap).</summary>
        public Vector2 LevelSelectWorldCenter => levelSelectButton.Root.position;

        /// <summary>Shows <paramref name="presenter"/>'s card.</summary>
        public void Configure(FreePlayResultPresenter presenter)
        {
            Shown = presenter ?? throw new System.ArgumentNullException(nameof(presenter));
            SetTitle(presenter.TitleText);
            subtitle.SetText(presenter.SubtitleText);
            note.SetText(presenter.NoteText);
            mainButton = presenter.IsWon ? nextButton : retryButton;
            nextButton.SetVisible(presenter.IsWon && presenter.HasMain);
            retryButton.SetVisible(!presenter.IsWon);
            var y = FixedDialogRows.FreePlayResult.ButtonsY;
            if (presenter.HasMain)
            {
                mainButton.SetLocalPosition(new Vector2(-UiLayout.DialogButtonSpacing / 2f, y));
                levelSelectButton.SetLocalPosition(new Vector2(UiLayout.DialogButtonSpacing / 2f, y));
            }
            else
            {
                levelSelectButton.SetLocalPosition(new Vector2(0f, y));
            }
        }

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public FreePlayResultAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return FreePlayResultAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            return tapped == null ? FreePlayResultAction.None : tapped == levelSelectButton ? FreePlayResultAction.LevelSelect : FreePlayResultAction.Main;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);
    }

    /// <summary>
    /// One event card of the win screen (Module 37): a card with the event's name and its gain on the top line, a bar
    /// in the event's colour that fills from the old value to the new one, the goal ("1/3" wins, "Tier N") at the bar's
    /// end, checked once reached, and a note line. Module 41 follow-up: the gain is a badge ("+2", no arrow), and the
    /// rewards the event paid sit on the note line after the note, each its own icon and gain ("+50"), right-aligned and
    /// shrunk together when they would not fit. Built once with the win screen, rewards for
    /// <see cref="EventRewardsPresenter.MaxCards"/>.
    /// </summary>
    internal sealed class EventCardView
    {
        private readonly SpriteLibrary sprites;
        private readonly UiConfig config;
        private readonly Transform root;
        private readonly SpriteRenderer icon;
        private readonly TextMeshPro title;
        private readonly TextMeshPro gain;
        private readonly TextMeshPro goal;
        private readonly Transform[] rewardRoots = new Transform[EventRewardsPresenter.MaxCards];
        private readonly SpriteRenderer[] rewardIcons = new SpriteRenderer[EventRewardsPresenter.MaxCards];
        private readonly TextMeshPro[] rewardTexts = new TextMeshPro[EventRewardsPresenter.MaxCards];
        private readonly float[] rewardWidths = new float[EventRewardsPresenter.MaxCards];
        private readonly float[] rewardLefts = new float[EventRewardsPresenter.MaxCards];
        private int shownRewards;
        private readonly SpriteRenderer noteIcon;
        private readonly TextMeshPro note;
        private readonly UiCard card;
        private readonly UiProgressBar bar;
        private readonly SpriteRenderer check;
        private float fromFraction;
        private float toFraction;
        private bool isGoalReached;
        private bool hasNoteIcon;
        private float shownProgress = -1f;

        public EventCardView(Transform parent, int index, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            this.sprites = sprites;
            this.config = config;
            var size = config.EventCardSize;
            var iconSize = config.EventCardIconSize;
            var checkSize = config.EventCardCheckSize;
            var gap = config.EventCardCheckGap;
            var noteIconSize = config.EventCardNoteIconSize;
            root = new GameObject("EventCard" + index).transform;
            root.SetParent(parent, false);
            card = new UiCard(root, "Card", sprites, config, size, baseOrder + UiLayout.DialogLayer.Inner);

            // Module 39 (D73): every part has its own place (EventCardLayout), so the check never covers a count or label.
            icon = sprites.MakeSprite(root, "Icon", sprites.Icons.Streak, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, iconSize);
            icon.transform.localPosition = EventCardLayout.TitleIconRect(size, iconSize).center;
            // Module 41 review fixes: the title, goal, note and rewards in UiConfig's larger sizes.
            var titleFont = config.EventCardTitleFontSize;
            title = Text(sprites, "Title", titleFont, TextAlignmentOptions.Left, EventCardLayout.TitleRect(size, iconSize, gap, titleFont), baseOrder);
            gain = Text(sprites, "Gain", config.EventCardGainFontSize, TextAlignmentOptions.Right,
                EventCardLayout.ValueRect(size, config.EventCardGainFontSize), baseOrder);

            // Module 41: the kit's bar and check.
            var goalWidth = config.EventCardGoalWidth;
            var goalFont = config.EventCardGoalFontSize;
            var barSize = new Vector2(EventCardLayout.BarWidth(size, checkSize, gap, goalWidth), config.EventCardBarHeight);
            bar = new UiProgressBar(root, "Bar", sprites, config, barSize, Color.white, baseOrder);
            bar.Root.localPosition = new Vector2(EventCardLayout.ContentLeft(size) + barSize.x / 2f, EventCardLayout.BarY(size));
            goal = Text(sprites, "Goal", goalFont, TextAlignmentOptions.Center, EventCardLayout.GoalRect(size, checkSize, gap, goalWidth, goalFont),
                baseOrder);

            // Module 41 follow-up: the rewards on the note line, each an icon and its gain.
            for (var i = 0; i < rewardRoots.Length; i++)
            {
                rewardRoots[i] = new GameObject("Reward" + i).transform;
                rewardRoots[i].SetParent(root, false);
                rewardIcons[i] = sprites.MakeSprite(rewardRoots[i], "Icon", sprites.Icons.Coin, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
                rewardTexts[i] = sprites.MakeCardText(rewardRoots[i], "Gain", config.EventCardRewardFontSize, baseOrder + UiLayout.DialogLayer.Text,
                    config.CardTextColor);
                rewardTexts[i].alignment = TextAlignmentOptions.Left;
                rewardRoots[i].gameObject.SetActive(false);
            }

            check = sprites.MakeSprite(root, "Check", sprites.Kit.IconCheck, config.PassReachedColor, baseOrder + UiLayout.DialogLayer.Icon);
            check.transform.localScale = SpriteLibrary.FitInside(check.sprite, checkSize);
            check.transform.localPosition = EventCardLayout.CheckRect(size, checkSize).center;
            noteIcon = sprites.MakeSprite(root, "NoteIcon", sprites.Icons.Chest, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            noteIcon.transform.localScale = SpriteLibrary.FitInside(noteIcon.sprite, noteIconSize);
            noteIcon.transform.localPosition = EventCardLayout.NoteIconRect(size, noteIconSize).center;
            var noteFont = config.EventCardNoteFontSize;
            note = Text(sprites, "Note", noteFont, TextAlignmentOptions.Left, EventCardLayout.NoteRect(size, noteIconSize, gap, noteFont), baseOrder);
            root.gameObject.SetActive(false);
        }

        public bool IsShown => root.gameObject.activeSelf;

        public string TitleShown => title.text;

        public string GainShown => gain.text;

        /// <summary>Test hook (Module 41 follow-up): the goal at the bar's end as drawn ("1/3").</summary>
        public string GoalShown => goal.text;

        /// <summary>Test hook (Module 41 follow-up): the rewards on the note line, laid out for this card.</summary>
        public int RewardsShown => shownRewards;

        /// <summary>Test hook (Module 41 follow-up): reward <paramref name="index"/>'s icon and gain.</summary>
        public SpriteRenderer RewardIcon(int index) => rewardIcons[index];

        /// <summary>Test hook (Module 41 follow-up): reward <paramref name="index"/>'s gain as drawn ("+50").</summary>
        public string RewardText(int index) => rewardTexts[index].text;

        /// <summary>Test hook (Module 41): the card's sprite.</summary>
        public Sprite CardSprite => card.Sprite;

        /// <summary>Test hook (Module 41): the bar's fill.</summary>
        public SpriteRenderer BarFill => bar.Fill;

        /// <summary>Test hook (Module 45): the bar's track sprite.</summary>
        public Sprite BarTrackSprite => bar.TrackSprite;

        /// <summary>Test hook (Module 45): the title's colour (navy on the card).</summary>
        public Color TitleColor => title.color;

        /// <summary>Test hook (Module 45): the gain's colour (navy on the card).</summary>
        public Color GainColor => gain.color;

        /// <summary>Test hook (Module 39): the icon left of the title.</summary>
        public SpriteRenderer TitleIcon => icon;

        /// <summary>Test hook (Module 39): whether the chest shows left of the note.</summary>
        public bool IsNoteIconShown => noteIcon.gameObject.activeSelf;

        public void Configure(in EventCard card, Vector2 position)
        {
            root.localPosition = position;
            var isStreak = card.Kind == EventKind.WinStreak;
            icon.sprite = isStreak ? sprites.Icons.Streak : sprites.Icons.Star;
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, config.EventCardIconSize);
            title.SetText(card.Title);
            gain.SetText(card.GainText);
            goal.SetText(card.GoalText);
            note.SetText(card.NoteText);
            LayoutRewards(card.Rewards);

            // The chest goes with the Win Streak's "Chest earned!" note: a reached checkpoint pays its chest.
            hasNoteIcon = isStreak && card.IsGoalReached && !string.IsNullOrEmpty(card.NoteText);
            bar.SetTint(isStreak ? config.StreakColor : config.PassColor);
            fromFraction = card.FromFraction;
            toFraction = card.ToFraction;
            isGoalReached = card.IsGoalReached;
            shownProgress = -1f;
            root.gameObject.SetActive(false);
            SetProgress(0f);
        }

        public void Hide() => root.gameObject.SetActive(false);

        // The cards show together after the coin count-up (D71), each at its old value until its turn.
        public void SetShown(bool isShown)
        {
            if (root.gameObject.activeSelf != isShown)
            {
                root.gameObject.SetActive(isShown);
            }
        }

        // The bar runs from the old value to the new; the check and the note come once it has filled.
        public void SetProgress(float progress)
        {
            if (progress == shownProgress)
            {
                return;
            }

            shownProgress = progress;
            bar.SetFraction(Mathf.Lerp(fromFraction, toFraction, UiMotion.InOut(progress)));

            check.gameObject.SetActive(isGoalReached && progress >= 1f);
            note.gameObject.SetActive(progress >= 1f);
            noteIcon.gameObject.SetActive(hasNoteIcon && progress >= 1f);
            for (var i = 0; i < rewardRoots.Length; i++)
            {
                var isShown = i < shownRewards && progress >= 1f;
                if (rewardRoots[i].gameObject.activeSelf != isShown)
                {
                    rewardRoots[i].gameObject.SetActive(isShown);
                }
            }
        }

        // The rewards right-aligned on the note line after the note's drawn text, shrunk together when they would not fit.
        private void LayoutRewards(IReadOnlyList<Reward> rewards)
        {
            var size = config.EventCardSize;
            var iconSize = config.EventCardRewardIconSize;
            var iconGap = config.EventCardRewardIconGap;
            shownRewards = Mathf.Min(rewards.Count, rewardRoots.Length);
            for (var i = 0; i < shownRewards; i++)
            {
                var reward = rewards[i];
                var text = EventRewardsPresenter.GainText(reward);
                rewardTexts[i].SetText(text);
                var textWidth = rewardTexts[i].GetPreferredValues(text).x;
                rewardIcons[i].sprite = DailyRewardsDialogView.IconOf(sprites, reward);
                rewardIcons[i].transform.localScale = SpriteLibrary.FitInside(rewardIcons[i].sprite, iconSize);
                rewardIcons[i].transform.localPosition = new Vector2(iconSize / 2f, 0f);
                rewardTexts[i].rectTransform.sizeDelta = new Vector2(textWidth, Layout.TextBoxHeight);
                rewardTexts[i].transform.localPosition = new Vector2(iconSize + iconGap + textWidth / 2f, 0f);
                rewardWidths[i] = iconSize + iconGap + textWidth;
            }

            var noteWidth = string.IsNullOrEmpty(note.text) ? 0f : note.GetPreferredValues(note.text).x;
            var noteRect = EventCardLayout.NoteRect(size, config.EventCardNoteIconSize, config.EventCardCheckGap, config.EventCardNoteFontSize);
            var right = EventCardLayout.ContentRight(size);
            var available = right - (noteRect.xMin + noteWidth + config.EventCardRewardGap);
            DialogLayout.RightAlignedRow(rewardWidths, shownRewards, config.EventCardRewardGap, right, available, rewardLefts, out var scale);
            var y = EventCardLayout.NoteY(size);
            for (var i = 0; i < shownRewards; i++)
            {
                rewardRoots[i].localPosition = new Vector2(rewardLefts[i], y);
                rewardRoots[i].localScale = new Vector3(scale, scale, 1f);
            }
        }

        // A text whose box is the layout rectangle, in the cream card style (Module 45 second follow-up: Fredoka Bold in
        // navy, no outline or drop, for the title, the gain, the goal and the note alike).
        private TextMeshPro Text(SpriteLibrary library, string name, float fontSize, TextAlignmentOptions alignment, Rect box, int baseOrder)
        {
            var text = library.MakeCardText(root, name, fontSize, baseOrder + UiLayout.DialogLayer.Text, config.CardTextColor);
            text.alignment = alignment;
            text.rectTransform.sizeDelta = new Vector2(box.width, Layout.TextBoxHeight);
            text.transform.localPosition = box.center;
            return text;
        }
    }

    /// <summary>
    /// The small code-drawn "video" icon of an ad action (x2): a light rounded rectangle with a play
    /// triangle in the secondary button colour, left of the button's label. Built once with its button.
    /// </summary>
    internal static class AdIcon
    {
        /// <summary>Adds the icon under <paramref name="buttonRoot"/>, sorted with the button from <paramref name="baseOrder"/>.</summary>
        public static void AddTo(Transform buttonRoot, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            var frame = sprites.MakeRounded(buttonRoot, "AdIcon", config.ButtonTextColor, baseOrder + UiLayout.DialogLayer.Icon);
            SpriteLibrary.SetRoundedRect(frame, UiLayout.AdIconSize, UiLayout.AdIconCornerRadius);
            frame.transform.localPosition = new Vector2(UiLayout.AdIconOffsetX, 0f);
            var play = sprites.MakeSprite(buttonRoot, "AdIconPlay", sprites.PlayIcon, config.SecondaryButtonColor,
                baseOrder + UiLayout.DialogLayer.Text);
            play.transform.localScale = SpriteLibrary.FitInside(sprites.PlayIcon, UiLayout.AdIconTriangleSize);
            play.transform.localPosition = new Vector2(UiLayout.AdIconOffsetX, 0f);
        }
    }
}
