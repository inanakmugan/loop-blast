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
        BoosterBought
    }

    /// <summary>
    /// The dialogs of a level (Module 32): the pause panel, Booster purchase and
    /// the coin-pack card over it, with their dim backdrops, on their own
    /// <see cref="ScreenStack"/> whose full screen is the level. Any open dialog
    /// pauses the level (D66): GameBootstrap holds the simulation while
    /// <see cref="IsOpen"/>. The purchase flow runs here: too few coins opens the
    /// card; buying coins closes the card and leaves Booster purchase open for
    /// the second tap (D25). Built once per Game scene under the bootstrap, so it
    /// outlives restarts; nothing is created while a level plays.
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
        private BoosterPurchasePresenter purchase;
        private CoinPackCardPresenter card;

        /// <summary>Creates the hidden dialogs under <paramref name="parent"/>; taps play UiTap through <paramref name="sound"/>.</summary>
        public LevelDialogs(Transform parent, SpriteLibrary sprites, UiConfig config, SoundPlayer sound)
        {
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
            stack.ShowFull(ScreenId.Level);
        }

        /// <summary>Whether any dialog is open: the level is paused.</summary>
        public bool IsOpen => stack.IsDialogOpen;

        /// <summary>The pause panel's logic while it is open (its sound values); null otherwise.</summary>
        public PausePresenter Pause { get; private set; }

        /// <summary>The booster of the last <see cref="LevelDialogEvent.BoosterBought"/>.</summary>
        public BoosterId BoughtBooster { get; private set; }

        /// <summary>Test hook: the dialog on top, or <see cref="ScreenId.Level"/>.</summary>
        internal ScreenId Top => stack.Top;

        /// <summary>Places the dialogs on the safe rect and the backdrops over the visible rect of <paramref name="layout"/>.</summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            var menu = MenuLayout.From(layout);
            pauseView.ApplyLayout(menu);
            purchaseView.ApplyLayout(menu);
            cardView.ApplyLayout(menu);
            Cover(backdrop, menu.Visible);
            Cover(backdropOver, menu.Visible);
        }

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

        /// <summary>The back action (Escape): closes the top dialog. False when none is open.</summary>
        public bool Back()
        {
            switch (stack.Top)
            {
                case ScreenId.Pause:
                    ClosePause();
                    return true;
                case ScreenId.BoosterPurchase:
                    ClosePurchase();
                    return true;
                case ScreenId.CoinPackCard:
                    CloseCard();
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Closes every dialog at once (a restart or leaving the level).</summary>
        public void CloseAll()
        {
            while (Back())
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
                default:
                    return LevelDialogEvent.None;
            }
        }

        /// <summary>Advances the dialogs' motion and the backdrops on frame time (the level's own time is held).</summary>
        public void Animate(float deltaSeconds)
        {
            pauseView.Animate(deltaSeconds);
            purchaseView.Animate(deltaSeconds);
            cardView.Animate(deltaSeconds);
            ShowBackdrop(backdrop, Mathf.Max(pauseView.Alpha, purchaseView.Alpha));
            ShowBackdrop(backdropOver, cardView.Alpha);
        }

        private LevelDialogEvent PollPause(in UiPointer input)
        {
            var action = pauseView.Poll(input);
            switch (action)
            {
                case SettingsAction.Resume:
                    sound.Play(SoundCue.UiTap);
                    ClosePause();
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
                            ClosePurchase();
                            return LevelDialogEvent.BoosterBought;
                        case PurchaseOutcome.NeedsCoins:
                            OpenCard(purchase.CoinPackCard());
                            return LevelDialogEvent.None;
                        default:
                            return LevelDialogEvent.None;
                    }

                case PurchaseAction.Close:
                    sound.Play(SoundCue.UiTap);
                    ClosePurchase();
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

            // Bought or closed: back to Booster purchase, which shows the new balance; the player taps Buy again.
            CloseCard();
            purchaseView.Refresh(purchase);
        }

        private void OpenCard(CoinPackCardPresenter presenter)
        {
            if (!stack.Push(ScreenId.CoinPackCard))
            {
                return;
            }

            card = presenter;
            cardView.Configure(card);
            cardView.Open();
        }

        private void ClosePause()
        {
            stack.Close(ScreenId.Pause);
            pauseView.Close();
            Pause = null;
        }

        private void ClosePurchase()
        {
            stack.Close(ScreenId.BoosterPurchase);
            purchaseView.Close();
            purchase = null;
        }

        private void CloseCard()
        {
            stack.Close(ScreenId.CoinPackCard);
            cardView.Close();
            card = null;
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
