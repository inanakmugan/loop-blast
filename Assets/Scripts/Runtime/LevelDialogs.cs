using System;
using LoopBlast.Meta;
using LoopBlast.UI;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of the level's dialogs asks GameBootstrap to do.</summary>
    public enum LevelDialogEvent
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>The pause panel's Restart.</summary>
        Restart,

        /// <summary>The pause panel's Return (to the map, or to the level list).</summary>
        Return,

        /// <summary>The Sound toggle changed: apply and save <see cref="LevelDialogs.Pause"/>'s mute state.</summary>
        SoundChanged,

        /// <summary>A slider moved: apply the volumes now (not saved yet).</summary>
        VolumeChanged,

        /// <summary>A slider was let go: save the volumes.</summary>
        VolumeReleased,

        /// <summary>A booster pack was bought: <see cref="LevelDialogs.BoughtBooster"/> has a new count.</summary>
        BoosterBought,

        /// <summary>The win screen's Continue (Module 33): back to the map.</summary>
        WinContinue,

        /// <summary>The continue was paid (or free) and the offer closed (Module 33): send the simulation's continue.</summary>
        ContinueAccepted,

        /// <summary>The continue offer was closed (Module 33): the loss warning, or the decline at once when it is skipped.</summary>
        ContinueDeclined,

        /// <summary>The loss warning's action was confirmed (Module 33): <see cref="LevelDialogs.ConfirmedAction"/> says which.</summary>
        WarningConfirmed,

        /// <summary>The Defeated card's Retry (Module 33).</summary>
        DefeatedRetry,

        /// <summary>The Defeated card's Map (Module 33).</summary>
        DefeatedMap,

        /// <summary>A New Feature or booster intro card was tapped closed (Module 35): the next card, or play.</summary>
        IntroCardClosed,

        /// <summary>The free play result card's Next level (a win) or Try again (a loss) (Module 50).</summary>
        FreePlayMain,

        /// <summary>The free play result card's Level Select (Module 50).</summary>
        FreePlayLevelSelect
    }

    /// <summary>
    /// The dialogs of a level (Module 32): the pause panel, Booster purchase and
    /// the coin-pack card over it, with their dim backdrops, on their own
    /// <see cref="ScreenStack"/> whose full screen is the level. Any open dialog
    /// pauses the level (D66): GameBootstrap holds the simulation while
    /// <see cref="IsOpen"/>. The purchase flow runs here: too few coins opens the
    /// card; buying coins closes the card and leaves the opener open for
    /// the second tap (D25). Built once per Game scene under the bootstrap, so it
    /// outlives restarts; nothing is created while a level plays.
    /// Module 33: the result flow's dialogs, the win screen (its ad wait runs here
    /// on frame time), the continue offer (the coin-pack card opens over it; "Show
    /// the game" hides it and its backdrop while held), the single loss warning
    /// over the continue offer or the pause panel ("Keep playing" closes only the
    /// warning) and the Defeated card. Which dialog opens when is GameBootstrap's
    /// call, with presenters it builds; this class only shows them and reports taps.
    /// Module 35: the New Feature and booster intro cards of a level start (one
    /// <see cref="IntroCardView"/>, closed by one tap, not by Escape).
    /// Module 50: the free play result card (<see cref="FreePlayResultView"/>), closed only by its buttons.
    /// </summary>
    public sealed class LevelDialogs
    {
        private readonly ScreenStack stack = new ScreenStack();
        private readonly UiConfig config;
        private readonly SoundPlayer sound;
        private readonly SpriteRenderer backdrop;
        private readonly SpriteRenderer backdropOver;
        private readonly SettingsPanelView pauseView;
        private readonly BoosterPurchaseDialogView purchaseView;
        private readonly CoinPackCardView cardView;
        private readonly WinScreenView winView;
        private readonly ContinueOfferView continueView;
        private readonly LossWarningView warningView;
        private readonly DefeatedCardView defeatedView;
        private readonly IntroCardView introView;
        private readonly FreePlayResultView freePlayView;
        private readonly Action<PausePresenter> pauseClosing;
        private BoosterPurchasePresenter purchase;
        private CoinPackCardPresenter card;
        private WinScreenPresenter win;
        private ContinueOfferPresenter offer;
        private LossWarningPresenter warning;

        /// <summary>
        /// Creates the hidden dialogs under <paramref name="parent"/>; taps play UiTap through <paramref name="sound"/>.
        /// <paramref name="effects"/> sizes the game pieces the intro card draws (link bolts, the Snake).
        /// <paramref name="pauseClosing"/> gets the pause panel's logic just before the panel closes, whichever way it
        /// does (Resume, Escape, Restart, leaving), so a volume still being dragged is saved (Module 53).
        /// </summary>
        public LevelDialogs(Transform parent, SpriteLibrary sprites, UiConfig config, EffectsConfig effects, SoundPlayer sound,
            Action<PausePresenter> pauseClosing)
        {
            this.pauseClosing = pauseClosing ?? throw new ArgumentNullException(nameof(pauseClosing));
            if (sprites == null)
            {
                throw new ArgumentNullException(nameof(sprites));
            }

            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            this.sound = sound ?? throw new ArgumentNullException(nameof(sound));
            var root = new GameObject("LevelDialogs").transform;
            root.SetParent(parent, false);
            backdrop = sprites.MakeSquare(root, "Backdrop", config.BackdropColor, Vector2.one, Layout.Sorting.LevelBackdrop);
            backdropOver = sprites.MakeSquare(root, "BackdropOver", config.BackdropColor, Vector2.one, Layout.Sorting.LevelBackdropOver);
            backdrop.gameObject.SetActive(false);
            backdropOver.gameObject.SetActive(false);
            pauseView = new SettingsPanelView(root, sprites, config, Layout.Sorting.LevelDialog);
            purchaseView = new BoosterPurchaseDialogView(root, sprites, config, Layout.Sorting.LevelDialog);
            cardView = new CoinPackCardView(root, sprites, config, Layout.Sorting.LevelDialogOver);
            winView = new WinScreenView(root, sprites, config, Layout.Sorting.LevelDialog);
            continueView = new ContinueOfferView(root, sprites, config, Layout.Sorting.LevelDialog);
            warningView = new LossWarningView(root, sprites, config, Layout.Sorting.LevelDialogOver);
            defeatedView = new DefeatedCardView(root, sprites, config, Layout.Sorting.LevelDialog);
            introView = new IntroCardView(root, sprites, config, effects, Layout.Sorting.LevelDialog);
            freePlayView = new FreePlayResultView(root, sprites, config, Layout.Sorting.LevelDialog);
            stack.ShowFull(ScreenId.Level);
        }

        /// <summary>Whether any dialog is open: the level is paused.</summary>
        public bool IsOpen => stack.IsDialogOpen;

        /// <summary>The pause panel's logic while it is open (its sound values); null otherwise.</summary>
        public PausePresenter Pause { get; private set; }

        /// <summary>The booster of the last <see cref="LevelDialogEvent.BoosterBought"/>.</summary>
        public BoosterId BoughtBooster { get; private set; }

        /// <summary>The action of the last <see cref="LevelDialogEvent.WarningConfirmed"/>.</summary>
        public LossAction ConfirmedAction { get; private set; }

        /// <summary>The continue offer while it is open; null otherwise.</summary>
        public ContinueOfferPresenter Offer => offer;

        /// <summary>Test hook: the dialog on top, or <see cref="ScreenId.Level"/>.</summary>
        internal ScreenId Top => stack.Top;

        /// <summary>Test hook: the win screen's presenter while it is open.</summary>
        internal WinScreenPresenter Win => win;

        /// <summary>Test hook (Module 37): the win screen view, for its event cards and tier rewards.</summary>
        internal WinScreenView WinView => winView;

        /// <summary>Test hook (Module 41): the pause panel view.</summary>
        internal SettingsPanelView PauseView => pauseView;

        /// <summary>Test hook (Module 41): the continue offer view.</summary>
        internal ContinueOfferView ContinueView => continueView;

        /// <summary>Test hook (Module 50): the free play result card.</summary>
        internal FreePlayResultView FreePlayView => freePlayView;

        /// <summary>Places the dialogs on the safe rect and the backdrops over the visible rect of <paramref name="layout"/>.</summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            var menu = MenuLayout.From(layout);
            pauseView.ApplyLayout(menu);
            purchaseView.ApplyLayout(menu);
            cardView.ApplyLayout(menu);
            winView.ApplyLayout(menu);
            continueView.ApplyLayout(menu);
            warningView.ApplyLayout(menu);
            defeatedView.ApplyLayout(menu);
            introView.ApplyLayout(menu);
            freePlayView.ApplyLayout(menu);
            Cover(backdrop, menu.Visible);
            Cover(backdropOver, menu.Visible);
        }

        /// <summary>The level's tier tints every dialog of the level by the one rule of <see cref="DialogTint"/> (D65).</summary>
        public void SetTier(DifficultyTier tier)
        {
            pauseView.ApplyTier(tier);
            purchaseView.ApplyTier(tier);
            cardView.ApplyTier(tier);
            winView.ApplyTier(tier);
            continueView.ApplyTier(tier);
            warningView.ApplyTier(tier);
            defeatedView.ApplyTier(tier);
            introView.ApplyTier(tier);
            freePlayView.ApplyTier(tier);
        }

        /// <summary>
        /// Opens <paramref name="card"/> (Module 35) before play: a booster card draws <paramref name="boosterIcon"/>.
        /// Like every dialog it holds the level; one tap closes it (<see cref="LevelDialogEvent.IntroCardClosed"/>).
        /// </summary>
        public void OpenIntroCard(IntroCard card, Sprite boosterIcon)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            if (!stack.Push(card.IsBooster ? ScreenId.BoosterCard : ScreenId.FeatureCard))
            {
                return;
            }

            introView.Configure(card, boosterIcon);
            introView.Open();
        }

        /// <summary>Test hook: the open intro card's tap, exactly as a press on it; None when no card is on top.</summary>
        internal LevelDialogEvent CloseIntroCard()
        {
            if (stack.Top != ScreenId.FeatureCard && stack.Top != ScreenId.BoosterCard)
            {
                return LevelDialogEvent.None;
            }

            CloseTop();
            return LevelDialogEvent.IntroCardClosed;
        }

        /// <summary>Test hook: picture parts the intro card draws now.</summary>
        internal int IntroPartsShown => introView.PartsShown;

        private static void Cover(SpriteRenderer dim, Rect visible)
        {
            dim.transform.localPosition = visible.center;
            dim.transform.localScale = new Vector3(visible.width, visible.height, 1f);
        }

        /// <summary>Opens the pause panel for <paramref name="presenter"/> (its sound values already loaded).</summary>
        public void OpenPause(PausePresenter presenter)
        {
            if (!stack.Push(ScreenId.Pause))
            {
                return;
            }

            Pause = presenter ?? throw new ArgumentNullException(nameof(presenter));
            pauseView.Configure(presenter);
            pauseView.Open();
        }

        /// <summary>Opens Booster purchase for <paramref name="presenter"/>'s booster, drawn with <paramref name="icon"/>.</summary>
        public void OpenPurchase(BoosterPurchasePresenter presenter, Sprite icon)
        {
            if (!stack.Push(ScreenId.BoosterPurchase))
            {
                return;
            }

            purchase = presenter ?? throw new ArgumentNullException(nameof(presenter));
            purchaseView.Configure(presenter, icon);
            purchaseView.Open();
        }

        /// <summary>Opens the win screen for <paramref name="presenter"/> (Module 33).</summary>
        public void OpenWin(WinScreenPresenter presenter)
        {
            if (!stack.Push(ScreenId.WinResult))
            {
                return;
            }

            win = presenter ?? throw new ArgumentNullException(nameof(presenter));
            winView.Configure(presenter);
            winView.Open();
        }

        /// <summary>Opens the continue offer for <paramref name="presenter"/> (Module 33).</summary>
        public void OpenContinue(ContinueOfferPresenter presenter)
        {
            if (!stack.Push(ScreenId.ContinueOffer))
            {
                return;
            }

            offer = presenter ?? throw new ArgumentNullException(nameof(presenter));
            continueView.Configure(presenter);
            continueView.Open();
        }

        /// <summary>Opens the loss warning for <paramref name="presenter"/> over the dialog on top (Module 33).</summary>
        public void OpenWarning(LossWarningPresenter presenter)
        {
            if (!stack.Push(ScreenId.LossWarning))
            {
                return;
            }

            warning = presenter ?? throw new ArgumentNullException(nameof(presenter));
            CoverBelow();
            warningView.Configure(presenter);
            warningView.Open();
        }

        // Module 41 follow-up: the dialog under the one just opened is hidden, not drawn behind it.
        private void CoverBelow() => ViewOf(stack.Below)?.SetCovered(true);

        // The view of a dialog of this stack; null for the level itself.
        private DialogView ViewOf(ScreenId screen)
        {
            switch (screen)
            {
                case ScreenId.Pause:
                    return pauseView;
                case ScreenId.BoosterPurchase:
                    return purchaseView;
                case ScreenId.CoinPackCard:
                    return cardView;
                case ScreenId.WinResult:
                    return winView;
                case ScreenId.ContinueOffer:
                    return continueView;
                case ScreenId.LossWarning:
                    return warningView;
                case ScreenId.Defeated:
                    return defeatedView;
                case ScreenId.FreePlayWin:
                case ScreenId.FreePlayLoss:
                    return freePlayView;
                case ScreenId.FeatureCard:
                case ScreenId.BoosterCard:
                    return introView;
                default:
                    return null;
            }
        }

        /// <summary>Test hook (Module 41 follow-up): whether the pause panel is hidden under another dialog.</summary>
        internal bool IsPauseCovered => pauseView.IsCovered;

        /// <summary>Test hook (Module 41 follow-up): the loss warning's "Keep playing", exactly as a tap on it.</summary>
        internal void KeepPlaying()
        {
            if (stack.Top == ScreenId.LossWarning)
            {
                KeepPlayingFromWarning();
            }
        }

        // "Keep playing": back to the game. In front of the pause panel both close and the level plays on; in front of the
        // continue offer the offer comes back (LossWarningPresenter.KeepPlayingClosesBelow).
        private void KeepPlayingFromWarning()
        {
            var isBelowClosed = LossWarningPresenter.KeepPlayingClosesBelow(stack.Below);
            CloseTop(!isBelowClosed);
            if (isBelowClosed)
            {
                CloseTop();
            }
        }

        /// <summary>Opens the Defeated card for <paramref name="presenter"/> (Module 33).</summary>
        public void OpenDefeated(DefeatedCardPresenter presenter)
        {
            if (!stack.Push(ScreenId.Defeated))
            {
                return;
            }

            defeatedView.Configure(presenter ?? throw new ArgumentNullException(nameof(presenter)));
            defeatedView.Open();
        }

        /// <summary>Opens the free play result card for <paramref name="presenter"/> (Module 50): a win's or a loss's.</summary>
        public void OpenFreePlayResult(FreePlayResultPresenter presenter)
        {
            if (presenter == null)
            {
                throw new ArgumentNullException(nameof(presenter));
            }

            if (!stack.Push(presenter.IsWon ? ScreenId.FreePlayWin : ScreenId.FreePlayLoss))
            {
                return;
            }

            freePlayView.Configure(presenter);
            freePlayView.Open();
        }

        /// <summary>Test hook (Module 50): the free play result card's main button (Next level or Try again), exactly as a tap on it.</summary>
        internal LevelDialogEvent PressFreePlayMain() =>
            stack.Top == ScreenId.FreePlayWin || stack.Top == ScreenId.FreePlayLoss ? LevelDialogEvent.FreePlayMain : LevelDialogEvent.None;

        /// <summary>Test hook (Module 50): the free play result card's Level Select, exactly as a tap on it.</summary>
        internal LevelDialogEvent PressFreePlayLevelSelect() =>
            stack.Top == ScreenId.FreePlayWin || stack.Top == ScreenId.FreePlayLoss ? LevelDialogEvent.FreePlayLevelSelect : LevelDialogEvent.None;

        /// <summary>
        /// The back action (Escape): closes the top dialog that a back may close (pause, purchase, the card, the warning
        /// as "Keep playing"). The win screen, the continue offer and the Defeated card wait for their buttons. False
        /// when nothing was closed.
        /// </summary>
        public bool Back()
        {
            switch (stack.Top)
            {
                case ScreenId.Pause:
                case ScreenId.BoosterPurchase:
                case ScreenId.CoinPackCard:
                    CloseTop();
                    return true;
                case ScreenId.LossWarning:
                    KeepPlayingFromWarning();
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Closes every dialog at once (a restart, leaving the level, or after a continue).</summary>
        public void CloseAll()
        {
            while (CloseTop(false))
            {
            }
        }

        /// <summary>Handles one frame of <paramref name="input"/> on the top dialog.</summary>
        public LevelDialogEvent Poll(in UiPointer input)
        {
            switch (stack.Top)
            {
                case ScreenId.Pause:
                    return PollPause(input);
                case ScreenId.BoosterPurchase:
                    return PollPurchase(input);
                case ScreenId.CoinPackCard:
                    PollCard(input);
                    return LevelDialogEvent.None;
                case ScreenId.WinResult:
                    return PollWin(input);
                case ScreenId.ContinueOffer:
                    return PollContinue(input);
                case ScreenId.LossWarning:
                    return PollWarning(input);
                case ScreenId.Defeated:
                    return PollDefeated(input);
                case ScreenId.FreePlayWin:
                case ScreenId.FreePlayLoss:
                    return PollFreePlay(input);
                case ScreenId.FeatureCard:
                case ScreenId.BoosterCard:
                    if (!introView.Poll(input))
                    {
                        return LevelDialogEvent.None;
                    }

                    sound.Play(SoundCue.UiTap);
                    CloseTop();
                    return LevelDialogEvent.IntroCardClosed;
                default:
                    return LevelDialogEvent.None;
            }
        }

        /// <summary>Advances the dialogs' motion, the win screen's ad wait and the backdrops on frame time (the level's own time is held).</summary>
        public void Animate(float deltaSeconds)
        {
            win?.Advance(deltaSeconds);
            pauseView.Animate(deltaSeconds);
            purchaseView.Animate(deltaSeconds);
            cardView.Animate(deltaSeconds);
            winView.Animate(deltaSeconds);
            continueView.Animate(deltaSeconds);
            warningView.Animate(deltaSeconds);
            defeatedView.Animate(deltaSeconds);
            introView.Animate(deltaSeconds);
            freePlayView.Animate(deltaSeconds);
            var baseAlpha = Mathf.Max(Mathf.Max(Mathf.Max(pauseView.Alpha, purchaseView.Alpha), Mathf.Max(winView.Alpha, defeatedView.Alpha)),
                Mathf.Max(introView.Alpha, freePlayView.Alpha));
            ShowBackdrop(backdrop, Mathf.Max(baseAlpha, continueView.Alpha));
            ShowBackdrop(backdropOver, Mathf.Max(cardView.Alpha, warningView.Alpha));
        }

        private LevelDialogEvent PollPause(in UiPointer input)
        {
            var action = pauseView.Poll(input);
            switch (action)
            {
                case SettingsAction.Resume:
                    sound.Play(SoundCue.UiTap);
                    CloseTop();
                    return LevelDialogEvent.None;
                case SettingsAction.Restart:
                    sound.Play(SoundCue.UiTap);
                    return LevelDialogEvent.Restart;
                case SettingsAction.Return:
                    sound.Play(SoundCue.UiTap);
                    return LevelDialogEvent.Return;
                case SettingsAction.ToggleSound:
                    Pause.ToggleSound();
                    pauseView.Refresh(Pause);
                    return LevelDialogEvent.SoundChanged;
                case SettingsAction.MusicMoved:
                case SettingsAction.MusicReleased:
                    var musicChanged = Pause.SetMusic(pauseView.Raw);
                    pauseView.Refresh(Pause);
                    return action == SettingsAction.MusicReleased ? LevelDialogEvent.VolumeReleased
                        : musicChanged ? LevelDialogEvent.VolumeChanged : LevelDialogEvent.None;
                case SettingsAction.EffectsMoved:
                case SettingsAction.EffectsReleased:
                    var effectsChanged = Pause.SetEffects(pauseView.Raw);
                    pauseView.Refresh(Pause);
                    return action == SettingsAction.EffectsReleased ? LevelDialogEvent.VolumeReleased
                        : effectsChanged ? LevelDialogEvent.VolumeChanged : LevelDialogEvent.None;
                default:
                    return LevelDialogEvent.None;
            }
        }

        private LevelDialogEvent PollPurchase(in UiPointer input)
        {
            switch (purchaseView.Poll(input))
            {
                case PurchaseAction.Buy:
                    sound.Play(SoundCue.UiTap);
                    switch (purchase.TapBuy())
                    {
                        case PurchaseOutcome.Bought:
                            BoughtBooster = purchase.Id;
                            CloseTop();
                            return LevelDialogEvent.BoosterBought;
                        case PurchaseOutcome.NeedsCoins:
                            OpenCard(purchase.CoinPackCard());
                            return LevelDialogEvent.None;
                        default:
                            return LevelDialogEvent.None;
                    }

                case PurchaseAction.Close:
                    sound.Play(SoundCue.UiTap);
                    CloseTop();
                    return LevelDialogEvent.None;
                default:
                    return LevelDialogEvent.None;
            }
        }

        private void PollCard(in UiPointer input)
        {
            var picked = cardView.Poll(input);
            if (picked == CoinPackCardView.NothingPicked)
            {
                return;
            }

            sound.Play(SoundCue.UiTap);
            if (picked >= 0 && card.Buy(picked) <= 0)
            {
                // A disabled pack (wallet cap): nothing bought, the card stays.
                return;
            }

            // Bought or closed: back to the opener, which shows the new balance; the player taps its button again (D25).
            CloseTop();
            if (purchase != null)
            {
                purchaseView.Refresh(purchase);
            }

            if (offer != null)
            {
                continueView.Refresh(offer);
            }
        }

        private LevelDialogEvent PollWin(in UiPointer input)
        {
            switch (winView.Poll(input))
            {
                case WinAction.Double:
                    if (win.TapDouble())
                    {
                        sound.Play(SoundCue.UiTap);
                    }

                    return LevelDialogEvent.None;
                case WinAction.Continue:
                    if (!win.TapContinue())
                    {
                        return LevelDialogEvent.None;
                    }

                    sound.Play(SoundCue.UiTap);
                    return LevelDialogEvent.WinContinue;
                default:
                    return LevelDialogEvent.None;
            }
        }

        private LevelDialogEvent PollContinue(in UiPointer input)
        {
            var action = continueView.Poll(input);
            offer.SetShowingGame(continueView.IsShowingGame);
            switch (action)
            {
                case ContinueAction.Continue:
                    sound.Play(SoundCue.UiTap);
                    switch (offer.TapContinue())
                    {
                        case ContinueOutcome.Accepted:
                            return LevelDialogEvent.ContinueAccepted;
                        case ContinueOutcome.NeedsCoins:
                            OpenCard(offer.CoinPackCard());
                            return LevelDialogEvent.None;
                        default:
                            return LevelDialogEvent.None;
                    }

                case ContinueAction.Decline:
                    sound.Play(SoundCue.UiTap);
                    return LevelDialogEvent.ContinueDeclined;
                default:
                    return LevelDialogEvent.None;
            }
        }

        private LevelDialogEvent PollWarning(in UiPointer input)
        {
            switch (warningView.Poll(input))
            {
                case WarningAction.Confirm:
                    sound.Play(SoundCue.UiTap);
                    ConfirmedAction = warning.Action;
                    return LevelDialogEvent.WarningConfirmed;
                case WarningAction.KeepPlaying:
                    sound.Play(SoundCue.UiTap);
                    KeepPlayingFromWarning();
                    return LevelDialogEvent.None;
                default:
                    return LevelDialogEvent.None;
            }
        }

        /// <summary>
        /// Test hook (Module 41 capture): the Buy button of Booster purchase, or the Continue button of the continue
        /// offer, exactly as a tap on it: too few coins opens the coin-pack card over it.
        /// </summary>
        internal LevelDialogEvent PressBuy()
        {
            switch (stack.Top)
            {
                case ScreenId.BoosterPurchase:
                    switch (purchase.TapBuy())
                    {
                        case PurchaseOutcome.Bought:
                            BoughtBooster = purchase.Id;
                            CloseTop();
                            return LevelDialogEvent.BoosterBought;
                        case PurchaseOutcome.NeedsCoins:
                            OpenCard(purchase.CoinPackCard());
                            return LevelDialogEvent.None;
                        default:
                            return LevelDialogEvent.None;
                    }

                case ScreenId.ContinueOffer:
                    switch (offer.TapContinue())
                    {
                        case ContinueOutcome.Accepted:
                            return LevelDialogEvent.ContinueAccepted;
                        case ContinueOutcome.NeedsCoins:
                            OpenCard(offer.CoinPackCard());
                            return LevelDialogEvent.None;
                        default:
                            return LevelDialogEvent.None;
                    }

                default:
                    return LevelDialogEvent.None;
            }
        }

        /// <summary>Test hook: the loss warning's action button, exactly as a tap on it.</summary>
        internal LevelDialogEvent ConfirmWarning()
        {
            if (stack.Top != ScreenId.LossWarning)
            {
                return LevelDialogEvent.None;
            }

            ConfirmedAction = warning.Action;
            return LevelDialogEvent.WarningConfirmed;
        }

        private LevelDialogEvent PollDefeated(in UiPointer input)
        {
            switch (defeatedView.Poll(input))
            {
                case DefeatedAction.Retry:
                    sound.Play(SoundCue.UiTap);
                    return LevelDialogEvent.DefeatedRetry;
                case DefeatedAction.Map:
                    sound.Play(SoundCue.UiTap);
                    return LevelDialogEvent.DefeatedMap;
                default:
                    return LevelDialogEvent.None;
            }
        }

        private LevelDialogEvent PollFreePlay(in UiPointer input)
        {
            switch (freePlayView.Poll(input))
            {
                case FreePlayResultAction.Main:
                    sound.Play(SoundCue.UiTap);
                    return LevelDialogEvent.FreePlayMain;
                case FreePlayResultAction.LevelSelect:
                    sound.Play(SoundCue.UiTap);
                    return LevelDialogEvent.FreePlayLevelSelect;
                default:
                    return LevelDialogEvent.None;
            }
        }

        private void OpenCard(CoinPackCardPresenter presenter)
        {
            if (!stack.Push(ScreenId.CoinPackCard))
            {
                return;
            }

            card = presenter;
            CoverBelow();
            cardView.Configure(card);
            cardView.Open();
        }

        // Closes the dialog on top, whatever it is, and brings back the one under it unless <paramref name="isBelowShown"/>
        // is false (it closes too, or every dialog closes); false when none is open.
        private bool CloseTop(bool isBelowShown = true)
        {
            var top = stack.Top;
            switch (top)
            {
                case ScreenId.Pause:
                    pauseClosing(Pause);
                    pauseView.Close();
                    Pause = null;
                    break;
                case ScreenId.BoosterPurchase:
                    purchaseView.Close();
                    purchase = null;
                    break;
                case ScreenId.CoinPackCard:
                    cardView.Close();
                    card = null;
                    break;
                case ScreenId.WinResult:
                    winView.Close();
                    win = null;
                    break;
                case ScreenId.ContinueOffer:
                    continueView.Close();
                    offer = null;
                    break;
                case ScreenId.LossWarning:
                    warningView.Close();
                    warning = null;
                    break;
                case ScreenId.Defeated:
                    defeatedView.Close();
                    break;
                case ScreenId.FreePlayWin:
                case ScreenId.FreePlayLoss:
                    freePlayView.Close();
                    break;
                case ScreenId.FeatureCard:
                case ScreenId.BoosterCard:
                    introView.Close();
                    break;
                default:
                    return false;
            }

            var isClosed = stack.Close(top);
            if (isClosed && isBelowShown)
            {
                ViewOf(stack.Top)?.SetCovered(false);
            }

            return isClosed;
        }

        private void ShowBackdrop(SpriteRenderer dim, float alpha)
        {
            var isShown = alpha > 0f;
            if (dim.gameObject.activeSelf != isShown)
            {
                dim.gameObject.SetActive(isShown);
            }

            if (isShown)
            {
                var color = config.BackdropColor;
                color.a *= alpha;
                dim.color = color;
            }
        }
    }
}
