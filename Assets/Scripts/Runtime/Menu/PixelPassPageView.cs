using System;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of input on the Pixel Pass screen asked for.</summary>
    public enum PixelPassAction
    {
        /// <summary>Nothing (also a scroll).</summary>
        None,

        /// <summary>The close button.</summary>
        Close,

        /// <summary>The Unlock (Demo) button.</summary>
        Unlock
    }

    /// <summary>
    /// The Pixel Pass screen over the Map tab (Module 37, D71). A header with the title, the time left, a star and the
    /// stars, the Unlock button with its Demo label and the Free and Pass column labels; under it one row per tier
    /// (built once for UiConfig passMaxTiers): the stars on a star image in the middle (Module 39), the free rewards on the left, the paid
    /// rewards on the right, reached rows checked, the next row in the highlight colour, paid rewards dimmed with a
    /// lock until the pass is unlocked. The list scrolls like the leaderboard (drag with inertia, wheel); a row shows
    /// while its centre is inside the list, and panel-coloured covers over the header and the bottom edge hide the
    /// half that is out, so the header draws above them. Opening centres the next tier. Draws a
    /// <see cref="PixelPassScreenPresenter"/>.
    /// </summary>
    public sealed class PixelPassPageView : DialogView
    {
        // Header rows as distances from the dialog's top edge: the title, the time and stars line, Unlock, the labels.
        private const float TitleDrop = 1.6f;
        private const float InfoDrop = 3.6f;
        private const float UnlockDrop = 5.4f;
        private const float LabelsDrop = 7f;

        // Header x positions, as fractions of the dialog width from its centre.
        private const float EndsXFraction = -0.22f;
        private const float StarsXFraction = 0.24f;
        private const float StarIconXFraction = 0.12f;
        private const float DemoXFraction = 0.33f;
        private const float ColumnXFraction = 0.25f;

        private const float StarIconSize = 1.1f;
        private const float DemoFontSize = 3.6f;
        private static readonly Vector2 UnlockSize = new Vector2(7.5f, 1.9f);

        // Inside a row, as fractions of its width from its centre: the check, the lock and the reward strips.
        private const float CheckXFraction = -0.45f;
        private const float LockXFraction = 0.45f;
        private const float StripXFraction = 0.24f;

        // Row parts against the row pitch: the panel's height, the badge, the icons and their spacing, their lift.
        private const float RowPanelFraction = 0.88f;
        private const float BadgeFraction = 0.62f;
        private const float IconFraction = 0.42f;
        private const float IconSpacingFraction = 0.62f;
        private const float StripLiftFraction = 0.12f;
        private const float MarkFraction = 0.4f;

        private readonly TextMeshPro titleText;
        private readonly TextMeshPro endsText;
        private readonly TextMeshPro starsText;
        private readonly TextMeshPro demoText;
        private readonly UiButton closeButton;
        private readonly UiButton unlockButton;
        private readonly UiButton[] dialogButtons;
        private readonly Transform list;
        private readonly Row[] rows;
        private readonly MapScroll scroll;
        private readonly float listTop;
        private readonly float listBottom;
        private long shownMinutes = -1;
        private int shownRows;

        // Drag state of a press that started on the list.
        private bool isListPress;
        private bool isDragging;
        private float pressY;
        private float lastPointerY;
        private float dragVelocity;

        /// <summary>Creates the hidden screen under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public PixelPassPageView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "PixelPass", sprites, config, config.EventScreenSize, string.Empty, baseOrder)
        {
            SetCloseVisible(false);
            var size = config.EventScreenSize;
            var top = size.y / 2f;
            var rowHeight = config.PassRowHeight;
            listTop = top - config.EventScreenHeaderHeight;
            listBottom = -top + UiLayout.PanelInnerInset + rowHeight / 2f;

            // The covers and everything of the header draw above the rows.
            var coverOrder = baseOrder + UiLayout.DialogTopOffset;
            var innerWidth = size.x - 2f * UiLayout.PanelInnerInset;
            var topCover = sprites.MakeRounded(Root, "HeaderCover", config.PanelInnerColor, coverOrder);
            SpriteLibrary.SetRoundedRect(topCover, new Vector2(innerWidth, top - UiLayout.PanelInnerInset - listTop), UiLayout.PanelInnerCornerRadius);
            topCover.transform.localPosition = new Vector2(0f, (top - UiLayout.PanelInnerInset + listTop) / 2f);
            var bottomCover = sprites.MakeRounded(Root, "BottomCover", config.PanelInnerColor, coverOrder);
            var bottomHeight = listBottom - (-top + UiLayout.PanelInnerInset);
            SpriteLibrary.SetRoundedRect(bottomCover, new Vector2(innerWidth, bottomHeight), UiLayout.PanelInnerCornerRadius);
            bottomCover.transform.localPosition = new Vector2(0f, -top + UiLayout.PanelInnerInset + bottomHeight / 2f);

            var headerOrder = coverOrder + 1;
            titleText = Text(sprites, "Title", UiLayout.DialogTitleFontSize, headerOrder, new Vector2(0f, top - TitleDrop));
            titleText.SetText(PixelPassScreenPresenter.Title);
            endsText = Text(sprites, "Ends", UiLayout.DialogNoteFontSize, headerOrder, new Vector2(size.x * EndsXFraction, top - InfoDrop));
            starsText = Text(sprites, "Stars", UiLayout.DialogNoteFontSize, headerOrder, new Vector2(size.x * StarsXFraction, top - InfoDrop));
            var star = sprites.MakeSprite(Root, "StarIcon", sprites.Icons.Star, Color.white, headerOrder + UiLayout.DialogLayer.Icon);
            star.transform.localScale = SpriteLibrary.FitInside(star.sprite, StarIconSize);
            star.transform.localPosition = new Vector2(size.x * StarIconXFraction, top - InfoDrop);
            unlockButton = new UiButton(Root, "Unlock", sprites, config, UnlockSize, UiLayout.ButtonFontSize, headerOrder, false);
            unlockButton.SetLabel(PixelPassScreenPresenter.UnlockLabel);
            unlockButton.SetLocalPosition(new Vector2(0f, top - UnlockDrop));
            demoText = Text(sprites, "Demo", DemoFontSize, headerOrder, new Vector2(size.x * DemoXFraction, top - UnlockDrop));
            demoText.SetText(PixelPassScreenPresenter.DemoLabel);
            var free = Text(sprites, "FreeLabel", UiLayout.DialogNoteFontSize, headerOrder, new Vector2(-config.PassRowWidth * ColumnXFraction, top - LabelsDrop));
            free.SetText(PixelPassScreenPresenter.FreeLabel);
            var paid = Text(sprites, "PaidLabel", UiLayout.DialogNoteFontSize, headerOrder, new Vector2(config.PassRowWidth * ColumnXFraction, top - LabelsDrop));
            paid.SetText(PixelPassScreenPresenter.PaidLabel);
            closeButton = new UiButton(Root, "Close", sprites, config, new Vector2(UiLayout.PlusButtonSize, UiLayout.PlusButtonSize),
                UiLayout.ButtonFontSize, headerOrder, true);
            closeButton.SetLabel(CloseLabel);
            closeButton.SetLocalPosition(new Vector2(size.x / 2f - UiLayout.PlusButtonSize / 2f, top - UiLayout.PlusButtonSize / 2f));

            list = new GameObject("Tiers").transform;
            list.SetParent(Root, false);
            rows = new Row[config.PassMaxTiers];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new Row(list, i, sprites, config, baseOrder);
            }

            scroll = new MapScroll(0f, 0f, config.MapScrollDecay);
            dialogButtons = new[] { unlockButton, closeButton };
        }

        /// <summary>Test hook: tier rows drawn for the season.</summary>
        internal int RowsShown => shownRows;

        /// <summary>Test hook: whether the Unlock button shows.</summary>
        internal bool IsUnlockShown => unlockButton.IsVisible;

        /// <summary>Draws <paramref name="presenter"/> and centres its next tier.</summary>
        public void Refresh(PixelPassScreenPresenter presenter)
        {
            var model = presenter.Rows;
            shownRows = Math.Min(model.Count, rows.Length);
            for (var i = 0; i < rows.Length; i++)
            {
                if (i < shownRows)
                {
                    rows[i].Show(model[i]);
                }
                else
                {
                    rows[i].Clear();
                }
            }

            starsText.SetText(presenter.StarsText);
            unlockButton.SetVisible(presenter.CanUnlock);
            demoText.gameObject.SetActive(presenter.CanUnlock);
            shownMinutes = -1;
            RefreshTime(presenter);
            var height = listTop - listBottom + Config.PassRowHeight;
            scroll.SetBounds(0f, LeaderboardPresenter.MaxScroll(shownRows, Config.PassRowHeight, height));
            scroll.JumpTo(LeaderboardPresenter.ScrollFor(Math.Min(presenter.NextIndex, Math.Max(0, shownRows - 1)), shownRows,
                Config.PassRowHeight, height));
            PlaceRows();
        }

        /// <summary>Redraws the time left when its minute changed.</summary>
        public void RefreshTime(PixelPassScreenPresenter presenter)
        {
            var minutes = presenter.RemainingMinutes;
            if (minutes == shownMinutes)
            {
                return;
            }

            shownMinutes = minutes;
            endsText.SetText(presenter.EndsText);
        }

        /// <summary>Handles one frame of <paramref name="input"/>: the buttons, then drags and the wheel on the list.</summary>
        public PixelPassAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                isListPress = false;
                return PixelPassAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped != null)
            {
                isListPress = false;
                return tapped == unlockButton ? PixelPassAction.Unlock : PixelPassAction.Close;
            }

            if (!input.HasPointer)
            {
                isListPress = false;
                return PixelPassAction.None;
            }

            var local = (Vector2)Root.InverseTransformPoint(new Vector3(input.World.x, input.World.y, 0f));
            var isOnList = Mathf.Abs(local.x) <= HalfSize.x && local.y <= listTop && local.y >= listBottom - Config.PassRowHeight / 2f;
            if (input.Wheel != 0f && isOnList)
            {
                scroll.Move(-input.Wheel * Config.MapScrollWheelStep);
            }

            if (input.WasPressed && Press.Held == null && isOnList)
            {
                isListPress = true;
                isDragging = false;
                pressY = local.y;
                lastPointerY = local.y;
                dragVelocity = 0f;
                return PixelPassAction.None;
            }

            if (!isListPress)
            {
                return PixelPassAction.None;
            }

            if (input.IsHeld && !input.WasReleased)
            {
                if (!isDragging && Mathf.Abs(local.y - pressY) > Config.MapDragThreshold)
                {
                    isDragging = true;
                }

                if (isDragging)
                {
                    var delta = local.y - lastPointerY;
                    scroll.Move(delta);
                    var deltaTime = Time.unscaledDeltaTime;
                    dragVelocity = deltaTime > 0f ? delta / deltaTime : 0f;
                }

                lastPointerY = local.y;
                return PixelPassAction.None;
            }

            isListPress = false;
            if (isDragging)
            {
                scroll.Release(dragVelocity);
            }

            return PixelPassAction.None;
        }

        /// <summary>Advances the motion, the press squash and the scroll inertia.</summary>
        public void Animate(float deltaSeconds)
        {
            AnimateDialog(deltaSeconds, dialogButtons);
            if (!IsShown)
            {
                return;
            }

            if (!isListPress)
            {
                scroll.Advance(deltaSeconds);
            }

            PlaceRows();
        }

        private TextMeshPro Text(SpriteLibrary sprites, string name, float fontSize, int order, Vector2 position)
        {
            var text = sprites.MakeUiText(Root, name, fontSize, order + UiLayout.DialogLayer.Text);
            text.color = Config.TextColor;
            text.transform.localPosition = position;
            return text;
        }

        // Row i's centre sits (i + 0.5) pitches below the list's top, moved up by the scroll; a row shows while its
        // centre is inside the list (the covers hide the half that is out).
        private void PlaceRows()
        {
            var pitch = Config.PassRowHeight;
            for (var i = 0; i < shownRows; i++)
            {
                var y = listTop - (i + 0.5f) * pitch + scroll.Position;
                rows[i].Place(y, y <= listTop && y >= listBottom);
            }
        }

        // One tier row: a rounded panel, the stars badge, the free and paid reward strips, a check and a lock.
        private sealed class Row
        {
            private readonly UiConfig config;
            private readonly Transform root;
            private readonly SpriteRenderer panel;
            private readonly TextMeshPro stars;
            private readonly RewardStrip free;
            private readonly RewardStrip paid;
            private readonly SpriteRenderer check;
            private readonly SpriteRenderer lockIcon;
            private bool isUsed;

            public Row(Transform parent, int index, SpriteLibrary sprites, UiConfig config, int baseOrder)
            {
                this.config = config;
                root = new GameObject("Tier" + index).transform;
                root.SetParent(parent, false);
                var width = config.PassRowWidth;
                var pitch = config.PassRowHeight;
                panel = sprites.MakeRounded(root, "Panel", config.PanelColor, baseOrder + UiLayout.DialogLayer.Inner);
                SpriteLibrary.SetRoundedRect(panel, new Vector2(width, pitch * RowPanelFraction), UiLayout.PanelInnerCornerRadius);
                // Module 39 (D73): the tier's badge is the star image with the stars on it.
                var badge = sprites.MakeSprite(root, "Badge", sprites.Icons.Star, Color.white, baseOrder + UiLayout.DialogLayer.ButtonFace);
                badge.transform.localScale = SpriteLibrary.FitInside(badge.sprite, pitch * BadgeFraction);
                stars = sprites.MakeUiText(root, "Stars", config.PassFontSize, baseOrder + UiLayout.DialogLayer.Text);
                stars.color = config.ButtonTextColor;
                free = new RewardStrip(root, "Free", sprites, config, config.PassRewardsPerSide, baseOrder);
                free.Root.localPosition = new Vector2(-width * StripXFraction, pitch * StripLiftFraction);
                paid = new RewardStrip(root, "Paid", sprites, config, config.PassRewardsPerSide, baseOrder);
                paid.Root.localPosition = new Vector2(width * StripXFraction, pitch * StripLiftFraction);
                check = sprites.MakeSprite(root, "Check", sprites.CheckIcon, config.PassReachedColor, baseOrder + UiLayout.DialogLayer.Text);
                check.transform.localScale = SpriteLibrary.FitInside(check.sprite, pitch * MarkFraction);
                check.transform.localPosition = new Vector2(width * CheckXFraction, 0f);
                lockIcon = sprites.MakeSprite(root, "Lock", sprites.Art.Lock, Color.white, baseOrder + UiLayout.DialogLayer.Text);
                lockIcon.transform.localScale = SpriteLibrary.FitInside(lockIcon.sprite, pitch * MarkFraction);
                lockIcon.transform.localPosition = new Vector2(width * LockXFraction, 0f);
                root.gameObject.SetActive(false);
            }

            public void Show(in PassTierRow model)
            {
                isUsed = true;
                var pitch = config.PassRowHeight;
                var side = pitch * IconFraction;
                var spacing = pitch * IconSpacingFraction;
                panel.color = model.State == PassTierState.Next ? config.PassNextColor : config.PanelColor;
                stars.SetText(model.StarsText);
                free.Show(model.Free, side, spacing, 1f);
                paid.Show(model.Paid, side, spacing, model.IsPaidLocked ? config.PassLockedDim : 1f);
                check.gameObject.SetActive(model.State == PassTierState.Reached);
                lockIcon.gameObject.SetActive(model.IsPaidLocked);
            }

            public void Clear()
            {
                isUsed = false;
                root.gameObject.SetActive(false);
            }

            public void Place(float y, bool isInside)
            {
                var isActive = isUsed && isInside;
                if (root.gameObject.activeSelf != isActive)
                {
                    root.gameObject.SetActive(isActive);
                }

                if (isActive)
                {
                    root.localPosition = new Vector3(0f, y, 0f);
                }
            }
        }
    }
}
