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
    /// lock until the pass is unlocked. The list scrolls like the leaderboard (drag with inertia, wheel). Opening centres
    /// the next tier. Module 41 (D75): the rows on white cards, Unlock orange. Module 46 (D81): the header lines are white
    /// panel text ("Demo" a panel note), the row amounts cream text at the card text size, and the tier number on the
    /// star white with the panel outline. Module 46 follow-up: the screen is sized to whole rows (PixelPassLayout), a row
    /// shows only while its whole card is in the list (no covers), and the list settles on whole rows at rest. Draws a
    /// <see cref="PixelPassScreenPresenter"/>.
    /// </summary>
    public sealed class PixelPassPageView : DialogView
    {
        // Header rows (the time and stars line, Unlock, the labels) follow the stack gap rule: UiConfig PixelPassInfoDrop,
        // PixelPassUnlockDrop and PixelPassLabelsDrop (Module 46 second follow-up).

        // Header x positions, as fractions of the dialog width from its centre.
        private const float EndsXFraction = -0.22f;
        private const float StarsXFraction = 0.24f;
        private const float StarIconXFraction = 0.12f;
        private const float DemoXFraction = 0.33f;
        private const float ColumnXFraction = 0.25f;

        private const float StarIconSize = 1.1f;

        // Inside a row, as fractions of its width from its centre: the check, the lock and the reward strips.
        private const float CheckXFraction = -0.45f;
        private const float LockXFraction = 0.45f;
        private const float StripXFraction = 0.24f;

        // Row parts against the row pitch: the badge, the icons' spacing, the marks (the card and icon fractions are
        // PixelPassLayout's). Module 46: the strip (icon and its amount) is centred on the card, so no lift.
        private const float BadgeFraction = 0.62f;
        private const float IconSpacingFraction = 0.62f;
        private const float MarkFraction = 0.4f;

        private readonly TextMeshPro endsText;
        private readonly TextMeshPro starsText;
        private readonly TextMeshPro demoText;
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
            : base(parent, "PixelPass", sprites, config, config.PixelPassScreenSize, PixelPassScreenPresenter.Title, baseOrder)
        {
            // Module 46 follow-up: the screen is sized to the labels, one stack gap, whole rows and the padding
            // (PixelPassLayout); a row is drawn only while its whole card is in the list, so no cover is needed.
            var size = config.PixelPassScreenSize;
            var top = size.y / 2f;
            listTop = top - config.PixelPassListTopDrop;
            listBottom = -top + config.DialogPadding.y;

            // Module 46 (D81): the header lines are panel text in white; "Demo" a panel note.
            var headerOrder = baseOrder + UiLayout.DialogTopOffset + 1;
            var lineSize = config.PanelLineFontSize;
            var infoY = top - config.PixelPassInfoDrop;
            var unlockY = top - config.PixelPassUnlockDrop;
            endsText = Text(sprites, "Ends", lineSize, headerOrder, new Vector2(size.x * EndsXFraction, infoY));
            starsText = Text(sprites, "Stars", lineSize, headerOrder, new Vector2(size.x * StarsXFraction, infoY));
            var star = sprites.MakeSprite(Root, "StarIcon", sprites.Icons.Star, Color.white, headerOrder + UiLayout.DialogLayer.Icon);
            star.transform.localScale = SpriteLibrary.FitInside(star.sprite, StarIconSize);
            star.transform.localPosition = new Vector2(size.x * StarIconXFraction, infoY);
            unlockButton = UiButton.MakeKit(Root, "Unlock", sprites, config, UiButtonKind.Special, PixelPassLayout.UnlockSize, headerOrder);
            unlockButton.SetLabel(PixelPassScreenPresenter.UnlockLabel);
            unlockButton.SetLocalPosition(new Vector2(0f, unlockY));
            demoText = Text(sprites, "Demo", config.DialogNoteFontSize, headerOrder, new Vector2(size.x * DemoXFraction, unlockY));
            demoText.SetText(PixelPassScreenPresenter.DemoLabel);
            var labelsY = top - config.PixelPassLabelsDrop;
            var free = Text(sprites, "FreeLabel", lineSize, headerOrder, new Vector2(-config.PassRowWidth * ColumnXFraction, labelsY));
            free.SetText(PixelPassScreenPresenter.FreeLabel);
            var paid = Text(sprites, "PaidLabel", lineSize, headerOrder, new Vector2(config.PassRowWidth * ColumnXFraction, labelsY));
            paid.SetText(PixelPassScreenPresenter.PaidLabel);

            list = new GameObject("Tiers").transform;
            list.SetParent(Root, false);
            rows = new Row[config.PassMaxTiers];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new Row(list, i, sprites, config, baseOrder);
            }

            scroll = new MapScroll(0f, 0f, config.MapScrollDecay);
            dialogButtons = new[] { unlockButton, CloseButton };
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
            var pitch = Config.PassRowHeight;
            var height = ViewHeight;
            scroll.SetBounds(0f, LeaderboardPresenter.MaxScroll(shownRows, pitch, height));
            scroll.JumpTo(LeaderboardPresenter.ScrollFor(Math.Min(presenter.NextIndex, Math.Max(0, shownRows - 1)), shownRows, pitch, height));
            scroll.JumpTo(scroll.SnapTarget(pitch));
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
            var isOnList = Mathf.Abs(local.x) <= HalfSize.x && local.y <= listTop && local.y >= listBottom;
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
                scroll.SettleTo(Config.PassRowHeight, deltaSeconds);
            }

            PlaceRows();
        }

        // The height the scroll measures the rows against (PixelPassLayout.ScrollViewHeight).
        private float ViewHeight => PixelPassLayout.ScrollViewHeight(listTop - listBottom, Config.PassRowHeight, Config.CardLip);

        private TextMeshPro Text(SpriteLibrary sprites, string name, float fontSize, int order, Vector2 position)
        {
            var text = sprites.MakePanelText(Root, name, fontSize, order + UiLayout.DialogLayer.Text, Config);
            text.transform.localPosition = position;
            return text;
        }

        // The first card's top on the list's top, moved up by the scroll; a row shows only while its whole card is in the list.
        private void PlaceRows()
        {
            var pitch = Config.PassRowHeight;
            for (var i = 0; i < shownRows; i++)
            {
                var y = PixelPassLayout.RowCenterY(i, listTop, pitch, scroll.Position);
                rows[i].Place(y, PixelPassLayout.IsRowShown(y, listTop, listBottom, pitch, Config.CardLip));
            }
        }

        // One tier row: a white card, the stars badge, the free and paid reward strips, a check and a lock.
        private sealed class Row
        {
            private readonly UiConfig config;
            private readonly Transform root;
            private readonly UiCard card;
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
                card = new UiCard(root, "Card", sprites, config, new Vector2(width, PixelPassLayout.CardFace(pitch)), baseOrder + UiLayout.DialogLayer.Inner);

                // Module 39 (D73): the tier's badge is the star image with the stars on it.
                var badge = sprites.MakeSprite(root, "Badge", sprites.Icons.Star, Color.white, baseOrder + UiLayout.DialogLayer.ButtonFace);
                badge.transform.localScale = SpriteLibrary.FitInside(badge.sprite, pitch * BadgeFraction);
                // Module 46 (D81): the tier's number is white with the panel outline, centred on the star.
                stars = sprites.MakePanelText(root, "Stars", config.PassFontSize, baseOrder + UiLayout.DialogLayer.Text, config);

                // The icon and its cream amount (card text size) centred together on the card.
                var side = pitch * PixelPassLayout.IconFraction;
                var lift = (DailyBoxLayout.StackHeight(side, config.CardTextFontSize, config.RewardAmountGapFraction) - side) / 2f;
                free = new RewardStrip(root, "Free", sprites, config, config.PassRewardsPerSide, baseOrder);
                free.Root.localPosition = new Vector2(-width * StripXFraction, lift);
                paid = new RewardStrip(root, "Paid", sprites, config, config.PassRewardsPerSide, baseOrder);
                paid.Root.localPosition = new Vector2(width * StripXFraction, lift);
                check = sprites.MakeSprite(root, "Check", sprites.Kit.IconCheck, config.PassReachedColor, baseOrder + UiLayout.DialogLayer.Text);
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
                var side = pitch * PixelPassLayout.IconFraction;
                var spacing = pitch * IconSpacingFraction;
                card.SetTint(model.State == PassTierState.Next ? config.PassNextColor : Color.white);
                stars.SetText(model.StarsText);
                free.Show(model.Free, side, spacing, 1f, -1, config.CardTextFontSize);
                paid.Show(model.Paid, side, spacing, model.IsPaidLocked ? config.PassLockedDim : 1f, -1, config.CardTextFontSize);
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
