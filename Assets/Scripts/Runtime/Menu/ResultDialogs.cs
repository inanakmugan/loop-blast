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
    /// after the other, then the merged tier rewards popping in one by one
    /// (<see cref="EventCardLayout"/>); the screen is as tall as the cards and the tier row it
    /// shows, at most UiConfig winScreenEventsHeight, and the tier tint stays on its frame
    /// and title.
    /// </summary>
    public sealed class WinScreenView : DialogView
    {
        private readonly TextMeshPro subtitle;
        private readonly EventCardView[] eventCards = new EventCardView[EventCardCount];
        private readonly RewardStrip tierRewards;
        private IReadOnlyList<Reward> shownTierRewards;
        private int shownEventCards;
        private int revealedTierRewards = -1;
        private float sequenceElapsed;

        // The win screen shows at most one card per event kind.
        private const int EventCardCount = 2;

        // Each card: an unscaled root (the row scale goes on it) holding the panel, the icon and the amount as
        // siblings, because SetRoundedRect scales the panel's own transform.
        private readonly Transform[] cardRoots;
        private readonly SpriteRenderer[] cardPanels;
        private readonly SpriteRenderer[] cardIcons;
        private readonly TextMeshPro[] cardTexts;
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
            subtitle = Line("Subtitle", EventCardLayout.SubtitleY(UiLayout.WinScreenSize.y), UiLayout.DialogBodyFontSize);
            subtitle.SetText(WinScreenPresenter.SubtitleText);
            var capacity = config.RewardCardCapacity;
            cardRoots = new Transform[capacity];
            cardPanels = new SpriteRenderer[capacity];
            cardIcons = new SpriteRenderer[capacity];
            cardTexts = new TextMeshPro[capacity];
            for (var i = 0; i < capacity; i++)
            {
                cardRoots[i] = new GameObject("Card" + i).transform;
                cardRoots[i].SetParent(Root, false);
                cardPanels[i] = sprites.MakeRounded(cardRoots[i], "Panel", config.PanelColor, baseOrder + UiLayout.DialogLayer.ButtonFace);
                SpriteLibrary.SetRoundedRect(cardPanels[i], UiLayout.RewardCardSize, UiLayout.PanelInnerCornerRadius);
                cardIcons[i] = sprites.MakeSprite(cardRoots[i], "Icon", sprites.Circle, config.CoinColor, baseOrder + UiLayout.DialogLayer.Icon);
                cardIcons[i].transform.localScale = SpriteLibrary.FitInside(sprites.Circle, UiLayout.RewardCardIconSize);
                cardIcons[i].transform.localPosition = RewardCardLayout.IconCenter;
                cardTexts[i] = sprites.MakeUiText(cardRoots[i], "Amount", UiLayout.DialogBodyFontSize, baseOrder + UiLayout.DialogLayer.Text);
                cardTexts[i].color = config.TextColor;
                cardTexts[i].transform.localPosition = RewardCardLayout.AmountCenter;
                cardRoots[i].gameObject.SetActive(false);
            }

            continueButton = Button("Continue", UiLayout.DialogButtonSize, WinScreenPresenter.ContinueLabel, false);

            // x2 is an ad action: the secondary colour and a code-drawn "video" icon left of the label.
            doubleButton = Button("Double", UiLayout.DialogButtonSize, WinScreenPresenter.DoubleLabel, true);
            AdIcon.AddTo(doubleButton.Root, sprites, config, baseOrder);
            dialogButtons = new[] { continueButton, doubleButton };
            for (var i = 0; i < eventCards.Length; i++)
            {
                eventCards[i] = new EventCardView(Root, i, sprites, config, baseOrder);
            }

            tierRewards = new RewardStrip(Root, "TierRewards", sprites, config, config.TierRewardCardCapacity, baseOrder);
        }

        /// <summary>Test hook: the coin number shown now.</summary>
        internal int ShownCount => shownCount;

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

        /// <summary>Test hook (Module 37): the added line of event card <paramref name="index"/> as drawn ("+2 stars").</summary>
        internal string EventCardAdded(int index) => eventCards[index].AddedShown;

        /// <summary>Test hook (Module 37): the merged tier rewards this win shows.</summary>
        internal int TierRewardCount => shownTierRewards?.Count ?? 0;

        /// <summary>Test hook (Module 37): the event card height of this screen's UiConfig.</summary>
        internal float EventCardHeight => Config.EventCardSize.y;

        /// <summary>Test hook (Module 37): the tallest this screen may grow (UiConfig winScreenEventsHeight).</summary>
        internal float MaxHeight => Config.WinScreenEventsHeight;

        /// <summary>Test hook (Module 37): tier reward cards popped in so far.</summary>
        internal int TierRewardsShown => tierRewards.Shown;

        /// <summary>Test hook (Module 37): the screen's height now.</summary>
        internal float Height => Size.y;

        /// <summary>Shows <paramref name="presenter"/>'s win: its cards from 0, Continue, and x2 when offered.</summary>
        public void Configure(WinScreenPresenter presenter)
        {
            shown = presenter;
            SetTitle(presenter.TitleText);
            coinCard = -1;

            // Module 37: the screen is as tall as the event cards and the tier reward row it shows (D71); every row is
            // measured from the top edge.
            shownEventCards = Mathf.Min(presenter.EventCards.Count, eventCards.Length);
            var hasTierRow = presenter.TierRewards.Count > 0;
            Resize(EventCardLayout.ScreenSize(shownEventCards, hasTierRow, Config.EventCardSize.y, Config.WinScreenEventsHeight));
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

            shownTierRewards = presenter.TierRewards;
            tierRewards.Root.localPosition = new Vector2(0f, EventCardLayout.TierRowY(height, shownEventCards, Config.EventCardSize.y));
            revealedTierRewards = -1;
            sequenceElapsed = 0f;
            ShowTierRewards(0);

            var cards = presenter.Cards;
            var count = Mathf.Min(cards.Count, cardRoots.Length);
            var scale = RewardCardLayout.RowScale(count);
            for (var i = 0; i < cardRoots.Length; i++)
            {
                var isShown = i < count;
                cardRoots[i].gameObject.SetActive(isShown);
                if (!isShown)
                {
                    continue;
                }

                cardRoots[i].localPosition = new Vector2(RewardCardLayout.CardX(i, count), cardsY);
                cardRoots[i].localScale = new Vector3(scale, scale, 1f);
                var card = cards[i];
                cardIcons[i].gameObject.SetActive(card.IsCoins);
                if (card.IsCoins && coinCard < 0)
                {
                    coinCard = i;
                }
                else
                {
                    cardTexts[i].SetText(card.Reward.ToString());
                }
            }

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
            // slot while a card waits), then the tier rewards pop in.
            sequenceElapsed += deltaSeconds;
            var areCardsShown = EventCardLayout.AreCardsShown(sequenceElapsed, Config.WinCountUpSeconds);
            for (var i = 0; i < shownEventCards; i++)
            {
                eventCards[i].SetShown(areCardsShown);
                eventCards[i].SetProgress(EventCardLayout.CardProgress(sequenceElapsed, i, Config.WinCountUpSeconds, Config.EventCardFillSeconds,
                    Config.EventCardDelaySeconds));
            }

            ShowTierRewards(EventCardLayout.RewardsShown(sequenceElapsed, shownTierRewards?.Count ?? 0, shownEventCards, Config.WinCountUpSeconds,
                Config.EventCardFillSeconds, Config.EventCardDelaySeconds, Config.TierRewardRevealSeconds));
        }

        private void ShowTierRewards(int count)
        {
            if (count == revealedTierRewards)
            {
                return;
            }

            revealedTierRewards = count;
            tierRewards.Show(shownTierRewards, EventCardLayout.TierIconSize, EventCardLayout.TierIconSpacing, 1f, count);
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
            cardTexts[coinCard].SetText("+{0}", value);
        }
    }

    /// <summary>
    /// The continue offer (Module 33, D25, D67): title and line per loss reason, a
    /// placeholder icon (the Slot or the Lock image), Continue with its price, the
    /// coin balance, "Show the game" and close (decline). While "Show the game" is
    /// held the dialog hides, and with it the backdrop, so the Board shows;
    /// releasing brings it back.
    /// </summary>
    public sealed class ContinueOfferView : DialogView
    {
        private const float IconY = 3.8f;
        private const float LineY = 0.9f;
        private const float ContinueY = -1.8f;
        private const float ShowGameY = -4.6f;
        private const float CoinsY = -6.9f;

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
            icon = sprites.MakeSprite(Root, "Icon", sprites.Art.Slot, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localPosition = new Vector2(0f, IconY);
            line = Line("Line", LineY, UiLayout.DialogNoteFontSize);
            continueButton = Button("Continue", UiLayout.WideButtonSize, string.Empty, false);
            continueButton.SetLocalPosition(new Vector2(0f, ContinueY));
            showGameButton = Button("ShowGame", UiLayout.WideButtonSize, ContinueOfferPresenter.ShowGameLabel, true);
            showGameButton.SetLocalPosition(new Vector2(0f, ShowGameY));
            coins = Line("Coins", CoinsY, UiLayout.DialogNoteFontSize);
            dialogButtons = new[] { continueButton, showGameButton, CloseButton };
        }

        /// <summary>Whether "Show the game" is held now: the dialog is hidden.</summary>
        public bool IsShowingGame { get; private set; }

        /// <summary>Shows <paramref name="presenter"/>'s reason, price and balance.</summary>
        public void Configure(ContinueOfferPresenter presenter)
        {
            SetTitle(presenter.Title);
            line.SetText(presenter.Line);
            icon.sprite = presenter.Kind == LossKind.Locked ? Sprites.Art.Lock : Sprites.Art.Slot;
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, UiLayout.ContinueIconSize);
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
                shownPrice = presenter.ContinueText;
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
    /// list of what it would lose (lines built once, UiLayout.MaxLossLines), the
    /// action's button and "Keep playing". Draws a <see cref="LossWarningPresenter"/>.
    /// </summary>
    public sealed class LossWarningView : DialogView
    {
        private const float FirstLineY = 2.2f;
        private const float ButtonsY = -3.6f;

        private readonly TextMeshPro[] lines = new TextMeshPro[UiLayout.MaxLossLines];
        private readonly UiButton actionButton;
        private readonly UiButton keepButton;
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden warning under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public LossWarningView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "LossWarning", sprites, config, UiLayout.LossWarningSize, string.Empty, baseOrder)
        {
            SetCloseVisible(false);
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i] = Line("Line" + i, FirstLineY - i * UiLayout.LossLineSpacing, UiLayout.DialogNoteFontSize);
            }

            actionButton = Button("Action", UiLayout.DialogButtonSize, string.Empty, true);
            actionButton.SetLocalPosition(new Vector2(-UiLayout.DialogButtonSpacing / 2f, ButtonsY));
            keepButton = Button("KeepPlaying", UiLayout.DialogButtonSize, LossWarningPresenter.KeepPlayingLabel, false);
            keepButton.SetLocalPosition(new Vector2(UiLayout.DialogButtonSpacing / 2f, ButtonsY));
            dialogButtons = new[] { actionButton, keepButton };
        }

        /// <summary>Shows <paramref name="presenter"/>'s title, lines and action.</summary>
        public void Configure(LossWarningPresenter presenter)
        {
            SetTitle(presenter.Title);
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i].SetText(i < presenter.Lines.Count ? presenter.Lines[i].Text : string.Empty);
            }

            actionButton.SetLabel(presenter.ActionLabel);
        }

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
        private const float SubtitleY = 4.2f;
        private const float HeartY = 0.9f;
        private const float LostTextX = 2.6f;
        private const float ButtonsY = -4.2f;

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
            subtitle = Line("Subtitle", SubtitleY, UiLayout.DialogBodyFontSize);
            subtitle.SetText(DefeatedCardPresenter.SubtitleText);
            heart = sprites.MakeSprite(Root, "Heart", sprites.HeartIcon, config.HeartColor, baseOrder + UiLayout.DialogLayer.Icon);
            heart.transform.localPosition = new Vector2(0f, HeartY);
            heart.transform.localScale = SpriteLibrary.FitInside(heart.sprite, UiLayout.DefeatedHeartSize);
            leavingHeart = sprites.MakeSprite(Root, "LeavingHeart", sprites.HeartIcon, config.HeartColor, baseOrder + UiLayout.DialogLayer.Icon);
            leavingHeart.transform.localScale = heart.transform.localScale;
            leavingHeart.gameObject.SetActive(false);
            count = sprites.MakeUiText(Root, "Count", UiLayout.DialogTitleFontSize, baseOrder + UiLayout.DialogLayer.Text);
            count.color = config.ButtonTextColor;
            count.transform.localPosition = new Vector2(0f, HeartY);
            lost = Line("Lost", HeartY, UiLayout.DialogTitleFontSize);
            lost.transform.localPosition = new Vector2(LostTextX, HeartY);
            lost.color = config.HeartColor;
            retryButton = Button("Retry", UiLayout.DialogButtonSize, DefeatedCardPresenter.RetryLabel, false);
            retryButton.SetLocalPosition(new Vector2(-UiLayout.DialogButtonSpacing / 2f, ButtonsY));
            mapButton = Button("Map", UiLayout.DialogButtonSize, DefeatedCardPresenter.MapLabel, true);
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
            var color = Config.HeartColor;
            color.a = 1f - t;
            leavingHeart.color = color;
            if (t >= 1f)
            {
                isLeaving = false;
                leavingHeart.gameObject.SetActive(false);
                count.SetText(shown.AfterText);
                lost.SetText(shown.LostText);
            }
        }
    }

    /// <summary>
    /// One event card of the win screen (Module 37): a panel with the event's name and "before -> after" on the top
    /// line, "+N stars" for the Pixel Pass, a bar in the event's colour that fills from the old value to the new one,
    /// the goal (the checkpoint's wins or "Tier N") at the bar's end, checked once reached, and a note line. Built
    /// once with the win screen.
    /// </summary>
    internal sealed class EventCardView
    {
        // Rows inside the card as fractions of its height from its centre: the top line, the bar, the note.
        private const float TopLineYFraction = 0.28f;
        private const float BarYFraction = -0.04f;
        private const float NoteYFraction = -0.32f;

        // Across the card: the side margin, the goal's width at the bar's right end, each text box's share of the
        // width, the goal's check and the font sizes.
        private const float SideMargin = 0.7f;
        private const float GoalWidth = 2.6f;
        private const float TextWidthFraction = 0.45f;
        private const float CheckSize = 0.9f;
        private const float CardFontSize = 4.4f;
        private const float NoteFontSize = 3.8f;

        private readonly UiConfig config;
        private readonly Transform root;
        private readonly TextMeshPro title;
        private readonly TextMeshPro value;
        private readonly TextMeshPro added;
        private readonly TextMeshPro goal;
        private readonly TextMeshPro note;
        private readonly SpriteRenderer fill;
        private readonly SpriteRenderer check;
        private readonly float barWidth;
        private readonly float barLeft;
        private readonly float barY;
        private float fromFraction;
        private float toFraction;
        private bool isGoalReached;
        private float shownProgress = -1f;

        public EventCardView(Transform parent, int index, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            this.config = config;
            var size = config.EventCardSize;
            root = new GameObject("EventCard" + index).transform;
            root.SetParent(parent, false);
            var panel = sprites.MakeRounded(root, "Panel", config.PanelColor, baseOrder + UiLayout.DialogLayer.Inner);
            SpriteLibrary.SetRoundedRect(panel, size, UiLayout.PanelInnerCornerRadius);
            var left = -size.x / 2f + SideMargin;
            var textWidth = size.x * TextWidthFraction;
            var topY = size.y * TopLineYFraction;
            title = sprites.MakeUiText(root, "Title", CardFontSize, baseOrder + UiLayout.DialogLayer.Text);
            title.color = config.TextColor;
            title.alignment = TextAlignmentOptions.Left;
            title.rectTransform.sizeDelta = new Vector2(textWidth, Layout.TextBoxHeight);
            title.transform.localPosition = new Vector2(left + textWidth / 2f, topY);
            value = sprites.MakeUiText(root, "Value", CardFontSize, baseOrder + UiLayout.DialogLayer.Text);
            value.color = config.TextColor;
            value.alignment = TextAlignmentOptions.Right;
            value.rectTransform.sizeDelta = new Vector2(textWidth, Layout.TextBoxHeight);
            value.transform.localPosition = new Vector2(size.x / 2f - SideMargin - textWidth / 2f, topY);
            var noteY = size.y * NoteYFraction;
            added = sprites.MakeUiText(root, "Added", NoteFontSize, baseOrder + UiLayout.DialogLayer.Text);
            added.color = config.TextColor;
            added.alignment = TextAlignmentOptions.Right;
            added.rectTransform.sizeDelta = new Vector2(textWidth, Layout.TextBoxHeight);
            added.transform.localPosition = new Vector2(size.x / 2f - SideMargin - textWidth / 2f, noteY);

            barY = size.y * BarYFraction;
            barLeft = left;
            barWidth = size.x - 2f * SideMargin - GoalWidth;
            var barHeight = config.EventCardBarHeight;
            var track = sprites.MakeRounded(root, "Track", config.ButtonDisabledColor, baseOrder + UiLayout.DialogLayer.ButtonShadow);
            SpriteLibrary.SetRoundedRect(track, new Vector2(barWidth, barHeight), barHeight / 2f);
            track.transform.localPosition = new Vector2(barLeft + barWidth / 2f, barY);
            fill = sprites.MakeRounded(root, "Fill", Color.white, baseOrder + UiLayout.DialogLayer.ButtonFace);
            var goalX = size.x / 2f - SideMargin - GoalWidth / 2f;
            goal = sprites.MakeUiText(root, "Goal", CardFontSize, baseOrder + UiLayout.DialogLayer.Text);
            goal.color = config.TextColor;
            goal.transform.localPosition = new Vector2(goalX, barY);
            check = sprites.MakeSprite(root, "Check", sprites.CheckIcon, config.PassReachedColor, baseOrder + UiLayout.DialogLayer.Icon);
            check.transform.localScale = SpriteLibrary.FitInside(check.sprite, CheckSize);
            check.transform.localPosition = new Vector2(goalX + GoalWidth / 2f - CheckSize / 2f, barY + CheckSize / 2f);
            note = sprites.MakeUiText(root, "Note", NoteFontSize, baseOrder + UiLayout.DialogLayer.Text);
            note.color = config.TextColor;
            note.alignment = TextAlignmentOptions.Left;
            note.rectTransform.sizeDelta = new Vector2(textWidth, Layout.TextBoxHeight);
            note.transform.localPosition = new Vector2(left + textWidth / 2f, noteY);
            root.gameObject.SetActive(false);
        }

        public bool IsShown => root.gameObject.activeSelf;

        public string TitleShown => title.text;

        public string AddedShown => added.text;

        public void Configure(in EventCard card, Vector2 position)
        {
            root.localPosition = position;
            title.SetText(card.Title);
            value.SetText(card.ValueText);
            added.SetText(card.AddedText);
            goal.SetText(card.GoalText);
            note.SetText(card.NoteText);
            fill.color = card.Kind == EventKind.WinStreak ? config.StreakColor : config.PassColor;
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
            var fraction = Mathf.Lerp(fromFraction, toFraction, UiMotion.InOut(progress));
            var width = barWidth * fraction;
            var barHeight = config.EventCardBarHeight;
            var isFilled = width >= barHeight;
            fill.gameObject.SetActive(isFilled);
            if (isFilled)
            {
                SpriteLibrary.SetRoundedRect(fill, new Vector2(width, barHeight), barHeight / 2f);
                fill.transform.localPosition = new Vector2(barLeft + width / 2f, barY);
            }

            check.gameObject.SetActive(isGoalReached && progress >= 1f);
            note.gameObject.SetActive(progress >= 1f);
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
