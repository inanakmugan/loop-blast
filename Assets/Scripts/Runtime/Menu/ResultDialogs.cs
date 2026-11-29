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
    /// and title. Module 39 (D73): "Completed" and the coin amount larger and bold, the coin
    /// coin and the tier rewards without a card, each on a soft warm glow, the tier rewards smaller (<see cref="RewardCardRow"/>).
    /// </summary>
    public sealed class WinScreenView : DialogView
    {
        private readonly TextMeshPro subtitle;
        private readonly EventCardView[] eventCards = new EventCardView[EventCardCount];

        // Module 39: the coin cards and the tier reward cards share one look (RewardCardRow, D73).
        private readonly RewardCardRow coinCards;
        private readonly RewardCardRow tierCards;
        private IReadOnlyList<Reward> shownTierRewards;
        private int shownEventCards;
        private int revealedTierRewards = -1;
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

            // Module 39: "Completed" and the coin amount larger and bold.
            subtitle = Line("Subtitle", EventCardLayout.SubtitleY(UiLayout.WinScreenSize.y), config.WinCompletedFontSize);
            subtitle.fontStyle = FontStyles.Bold;
            subtitle.SetText(WinScreenPresenter.SubtitleText);
            coinCards = new RewardCardRow(Root, "Cards", sprites, config, config.RewardCardCapacity, baseOrder);

            continueButton = Button("Continue", UiLayout.DialogButtonSize, WinScreenPresenter.ContinueLabel, false);

            // x2 is an ad action: the secondary colour and a code-drawn "video" icon left of the label.
            doubleButton = Button("Double", UiLayout.DialogButtonSize, WinScreenPresenter.DoubleLabel, true);
            AdIcon.AddTo(doubleButton.Root, sprites, config, baseOrder);
            dialogButtons = new[] { continueButton, doubleButton };
            for (var i = 0; i < eventCards.Length; i++)
            {
                eventCards[i] = new EventCardView(Root, i, sprites, config, baseOrder);
            }

            tierCards = new RewardCardRow(Root, "TierRewards", sprites, config, config.TierRewardCardCapacity, baseOrder);
        }

        /// <summary>Test hook: the coin number shown now.</summary>
        internal int ShownCount => shownCount;

        /// <summary>Test hook (Module 39): the icon of the first coin card.</summary>
        internal SpriteRenderer CoinCardIcon => coinCards.IconAt(0);

        /// <summary>Test hook (Module 39 follow-up): the glow under the first coin.</summary>
        internal SpriteRenderer CoinCardGlow => coinCards.GlowAt(0);

        /// <summary>Test hook (Module 39): the largest tier reward card scale of this screen's UiConfig.</summary>
        internal float TierCardScale => Config.TierRewardCardScale;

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

        /// <summary>Test hook (Module 37): the added line of event card <paramref name="index"/> as drawn ("+2 stars").</summary>
        internal string EventCardAdded(int index) => eventCards[index].AddedShown;

        /// <summary>Test hook (Module 37): the merged tier rewards this win shows (at most the cards built).</summary>
        internal int TierRewardCount => tierCards.Count;

        /// <summary>Test hook (Module 37): the event card height of this screen's UiConfig.</summary>
        internal float EventCardHeight => Config.EventCardSize.y;

        /// <summary>Test hook (Module 37): the tallest this screen may grow (UiConfig winScreenEventsHeight).</summary>
        internal float MaxHeight => Config.WinScreenEventsHeight;

        /// <summary>Test hook (Module 37): tier reward cards popped in so far.</summary>
        internal int TierRewardsShown => tierCards.Shown;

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
            var tierCount = Mathf.Min(presenter.TierRewards.Count, tierCards.Capacity);
            var tierScale = Config.TierRewardCardScale;
            Resize(EventCardLayout.ScreenSize(shownEventCards, tierCount, Config.EventCardSize.y, tierScale, Config.WinScreenEventsHeight));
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

            // Module 39: the merged tier rewards on cards like the coin card, popping in one by one.
            shownTierRewards = presenter.TierRewards;
            tierCards.Root.localPosition = new Vector2(0f, EventCardLayout.TierRowY(height, shownEventCards, Config.EventCardSize.y, tierCount, tierScale));
            tierCards.Layout(tierCount, tierScale);
            for (var i = 0; i < tierCount; i++)
            {
                var reward = shownTierRewards[i];
                tierCards.SetCard(i, DailyRewardsDialogView.IconOf(Sprites, reward), EventRewardsPresenter.AmountText(reward));
            }

            revealedTierRewards = -1;
            sequenceElapsed = 0f;
            ShowTierRewards(0);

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
            // slot while a card waits), then the tier rewards pop in.
            sequenceElapsed += deltaSeconds;
            var areCardsShown = EventCardLayout.AreCardsShown(sequenceElapsed, Config.WinCountUpSeconds);
            for (var i = 0; i < shownEventCards; i++)
            {
                eventCards[i].SetShown(areCardsShown);
                eventCards[i].SetProgress(EventCardLayout.CardProgress(sequenceElapsed, i, Config.WinCountUpSeconds, Config.EventCardFillSeconds,
                    Config.EventCardDelaySeconds));
            }

            ShowTierRewards(EventCardLayout.RewardsShown(sequenceElapsed, tierCards.Count, shownEventCards, Config.WinCountUpSeconds,
                Config.EventCardFillSeconds, Config.EventCardDelaySeconds, Config.TierRewardRevealSeconds));
        }

        private void ShowTierRewards(int count)
        {
            if (count == revealedTierRewards)
            {
                return;
            }

            revealedTierRewards = count;
            tierCards.Reveal(count);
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
        private readonly SpriteRenderer[] lineIcons = new SpriteRenderer[UiLayout.MaxLossLines];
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

            // Module 39 (D73): the heart left of the heart line and the flame left of the Win Streak line, placed from
            // the line's drawn width; one icon per line, built once.
            for (var i = 0; i < lineIcons.Length; i++)
            {
                lineIcons[i] = sprites.MakeSprite(Root, "LineIcon" + i, sprites.Icons.Heart, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
                lineIcons[i].gameObject.SetActive(false);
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
                var hasLine = i < presenter.Lines.Count;
                lines[i].SetText(hasLine ? presenter.Lines[i].Text : string.Empty);
                var sprite = hasLine ? IconOf(presenter.Lines[i].Item) : null;
                var icon = lineIcons[i];
                icon.gameObject.SetActive(sprite != null);
                if (sprite == null)
                {
                    continue;
                }

                // The line is centred; its icon sits left of its drawn text with a gap.
                icon.sprite = sprite;
                icon.transform.localScale = SpriteLibrary.FitInside(sprite, Config.LineIconSize);
                var line = lines[i];
                var width = line.GetPreferredValues(line.text).x;
                icon.transform.localPosition = new Vector2(
                    RewardIconLayout.LineIconX(width, Config.LineIconSize, Config.LineIconGap), line.transform.localPosition.y);
            }

            actionButton.SetLabel(presenter.ActionLabel);
        }

        /// <summary>Test hook (Module 39): the icon left of line <paramref name="index"/>, or null when it has none.</summary>
        internal Sprite LineIconOf(int index) => lineIcons[index].gameObject.activeSelf ? lineIcons[index].sprite : null;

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
            heart = sprites.MakeSprite(Root, "Heart", sprites.Icons.Heart, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            heart.transform.localPosition = new Vector2(0f, HeartY);
            heart.transform.localScale = SpriteLibrary.FitInside(heart.sprite, UiLayout.DefeatedHeartSize);
            leavingHeart = sprites.MakeSprite(Root, "LeavingHeart", sprites.Icons.Heart, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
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

    /// <summary>
    /// One event card of the win screen (Module 37): a panel with the event's name and "before -> after" on the top
    /// line, "+N stars" for the Pixel Pass, a bar in the event's colour that fills from the old value to the new one,
    /// the goal (the checkpoint's wins or "Tier N") at the bar's end, checked once reached, and a note line. Built
    /// once with the win screen.
    /// </summary>
    internal sealed class EventCardView
    {
        private readonly SpriteLibrary sprites;
        private readonly UiConfig config;
        private readonly Transform root;
        private readonly SpriteRenderer icon;
        private readonly TextMeshPro title;
        private readonly TextMeshPro value;
        private readonly TextMeshPro added;
        private readonly TextMeshPro goal;
        private readonly SpriteRenderer noteIcon;
        private readonly TextMeshPro note;
        private readonly SpriteRenderer fill;
        private readonly SpriteRenderer check;
        private readonly float barWidth;
        private readonly float barLeft;
        private readonly float barY;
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
            var panel = sprites.MakeRounded(root, "Panel", config.PanelColor, baseOrder + UiLayout.DialogLayer.Inner);
            SpriteLibrary.SetRoundedRect(panel, size, UiLayout.PanelInnerCornerRadius);

            // Module 39 (D73): every part has its own place (EventCardLayout), so the check never covers a count or label.
            icon = sprites.MakeSprite(root, "Icon", sprites.Icons.Streak, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, iconSize);
            icon.transform.localPosition = EventCardLayout.TitleIconRect(size, iconSize).center;
            title = Text(sprites, "Title", EventCardLayout.CardFontSize, TextAlignmentOptions.Left, EventCardLayout.TitleRect(size, iconSize, gap), baseOrder);
            value = Text(sprites, "Value", EventCardLayout.CardFontSize, TextAlignmentOptions.Right, EventCardLayout.ValueRect(size), baseOrder);
            added = Text(sprites, "Added", EventCardLayout.NoteFontSize, TextAlignmentOptions.Right, EventCardLayout.AddedRect(size), baseOrder);

            barY = EventCardLayout.BarY(size);
            barLeft = EventCardLayout.ContentLeft(size);
            barWidth = EventCardLayout.BarWidth(size, checkSize, gap);
            var barHeight = config.EventCardBarHeight;
            var track = sprites.MakeRounded(root, "Track", config.ButtonDisabledColor, baseOrder + UiLayout.DialogLayer.ButtonShadow);
            SpriteLibrary.SetRoundedRect(track, new Vector2(barWidth, barHeight), barHeight / 2f);
            track.transform.localPosition = new Vector2(barLeft + barWidth / 2f, barY);
            fill = sprites.MakeRounded(root, "Fill", Color.white, baseOrder + UiLayout.DialogLayer.ButtonFace);
            goal = Text(sprites, "Goal", EventCardLayout.CardFontSize, TextAlignmentOptions.Center, EventCardLayout.GoalRect(size, checkSize, gap), baseOrder);
            check = sprites.MakeSprite(root, "Check", sprites.CheckIcon, config.PassReachedColor, baseOrder + UiLayout.DialogLayer.Icon);
            check.transform.localScale = SpriteLibrary.FitInside(check.sprite, checkSize);
            check.transform.localPosition = EventCardLayout.CheckRect(size, checkSize).center;
            noteIcon = sprites.MakeSprite(root, "NoteIcon", sprites.Icons.Chest, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            noteIcon.transform.localScale = SpriteLibrary.FitInside(noteIcon.sprite, noteIconSize);
            noteIcon.transform.localPosition = EventCardLayout.NoteIconRect(size, noteIconSize).center;
            note = Text(sprites, "Note", EventCardLayout.NoteFontSize, TextAlignmentOptions.Left, EventCardLayout.NoteRect(size, noteIconSize, gap), baseOrder);
            root.gameObject.SetActive(false);
        }

        public bool IsShown => root.gameObject.activeSelf;

        public string TitleShown => title.text;

        public string AddedShown => added.text;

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
            value.SetText(card.ValueText);
            added.SetText(card.AddedText);
            goal.SetText(card.GoalText);
            note.SetText(card.NoteText);

            // The chest goes with the Win Streak's "Chest earned!" note: a reached checkpoint pays its chest.
            hasNoteIcon = isStreak && card.IsGoalReached && !string.IsNullOrEmpty(card.NoteText);
            fill.color = isStreak ? config.StreakColor : config.PassColor;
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
            noteIcon.gameObject.SetActive(hasNoteIcon && progress >= 1f);
        }

        // A text whose box is the layout rectangle.
        private TextMeshPro Text(SpriteLibrary library, string name, float fontSize, TextAlignmentOptions alignment, Rect box, int baseOrder)
        {
            var text = library.MakeUiText(root, name, fontSize, baseOrder + UiLayout.DialogLayer.Text);
            text.color = config.TextColor;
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
