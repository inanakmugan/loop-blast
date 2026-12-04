using System;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Leaderboard tab's full-screen page (Module 36, D70): a header with the title and a small "Demo" label,
    /// then one row per player (place, name, levels completed), the player's own row in its own colour. Every row
    /// is built once with the map (the roster is fixed) and only rewritten when the player's place changes. The
    /// list scrolls like the map (drag with inertia, mouse wheel) under the opaque header and tab bands; rows
    /// outside the list are switched off. Opening the tab centres the player's row (clamped to the list's ends).
    /// Module 42 (D76): the kit's title ribbon on the header band with "Demo" beside it, rows on the kit's white card
    /// (the player's tinted yellow), rank and levels in the display font, names in the body font, and gold, silver and
    /// bronze medals with the rank on their face for places 1 to 3, seen by scrolling up.
    /// </summary>
    public sealed class LeaderboardPageView
    {
        // Across a row, as fractions of its width from its left edge: the place's centre, the name's left edge, the
        // levels' right edge.
        private const float RankXFraction = 0.07f;
        private const float NameXFraction = 0.15f;
        private const float LevelsRightFraction = 0.96f;

        // Width of the name and levels text boxes, as fractions of the row width.
        private const float NameWidthFraction = 0.55f;
        private const float LevelsWidthFraction = 0.3f;

        // The gap between two rows, as a fraction of the row pitch.
        private const float RowGapFraction = 0.12f;

        // The header's "Demo" label's font.
        private const float DemoFontSize = 4f;

        private readonly UiConfig config;
        private readonly Transform root;
        private readonly Transform list;
        private readonly SpriteRenderer header;
        private readonly SpriteRenderer ribbon;
        private readonly TextMeshPro title;
        private readonly TextMeshPro demo;
        private readonly Row[] rows;
        private readonly MapScroll scroll;
        private Rect listRect;
        private float pageCenterX;
        private float offsetX;

        // Drag state of a press that started on the list.
        private bool isListPress;
        private bool isDragging;
        private float pressY;
        private float lastPointerY;
        private float dragVelocity;

        /// <summary>Creates the hidden page under <paramref name="parent"/> with <paramref name="rowCount"/> rows.</summary>
        public LeaderboardPageView(Transform parent, SpriteLibrary sprites, UiConfig config, int rowCount)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            if (rowCount < 1 || rowCount > config.LeaderboardMaxRows)
            {
                throw new ArgumentOutOfRangeException(nameof(rowCount), rowCount, $"The leaderboard page holds 1..{config.LeaderboardMaxRows} rows.");
            }

            root = new GameObject("Leaderboard").transform;
            root.SetParent(parent, false);
            list = new GameObject("Rows").transform;
            list.SetParent(root, false);
            header = sprites.MakeSquare(root, "Header", config.TopBarColor, Vector2.one, UiLayout.Sorting.Band);
            ribbon = sprites.MakeSliced(root, "Ribbon", sprites.Kit.DialogTitleOf(LoopBlast.Meta.DifficultyTier.Normal), Color.white,
                UiLayout.Sorting.BarContent);
            SpriteLibrary.SetSlice(ribbon, KitSlice.ByHeight(ribbon.sprite.bounds.size, new Vector2(config.LeaderboardRibbonWidth, config.RibbonHeight)));
            title = sprites.MakeDisplayText(root, "Title", config.RibbonTitleFontSize, UiLayout.Sorting.BarText);
            title.color = config.ButtonTextColor;
            title.SetText(LeaderboardPresenter.Title);
            var titleRoom = DialogLayout.RibbonTextWidth(config.LeaderboardRibbonWidth, config.RibbonHeight, config.RibbonTextInset);
            title.fontSize = DialogLayout.FittedFontSize(config.RibbonTitleFontSize, title.GetPreferredValues(LeaderboardPresenter.Title).x, titleRoom);
            demo = sprites.MakeUiText(root, "Demo", DemoFontSize, UiLayout.Sorting.BarText);
            demo.color = config.ButtonTextColor;
            demo.alignment = TextAlignmentOptions.Left;
            demo.SetText(LeaderboardPresenter.DemoLabel);
            var demoWidth = demo.GetPreferredValues(LeaderboardPresenter.DemoLabel).x;
            demo.rectTransform.sizeDelta = new Vector2(demoWidth, Layout.TextBoxHeight);
            rows = new Row[rowCount];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new Row(list, i, sprites, config);
            }

            scroll = new MapScroll(0f, 0f, config.MapScrollDecay);
            root.gameObject.SetActive(false);
        }

        /// <summary>Whether the page shows.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>Test hook: the scroll position (0 shows the first row at the top).</summary>
        internal float ScrollPosition => scroll.Position;

        /// <summary>Test hook: the row drawn as the player's, or -1.</summary>
        internal int ShownPlayerRow { get; private set; } = -1;

        /// <summary>Test hook (Module 42): the medal row <paramref name="index"/> shows, or null for a plain number.</summary>
        internal Sprite MedalOfRow(int index) => rows[index].MedalSprite;

        /// <summary>Capture hook (Module 42): scrolls to the first row, so the medals are in view.</summary>
        internal void ScrollToTop()
        {
            CancelPress();
            scroll.JumpTo(0f);
            PlaceRows();
        }

        /// <summary>Test hook: whether row <paramref name="index"/> is drawn inside the list now.</summary>
        internal bool IsRowInView(int index) => index >= 0 && index < rows.Length && rows[index].IsActive && listRect.Contains(rows[index].WorldCenter);

        /// <summary>Places the header and the list in <paramref name="layout"/>'s page area.</summary>
        public void ApplyLayout(in MenuLayout layout)
        {
            var visible = layout.Visible;
            var page = layout.PageArea;
            pageCenterX = page.center.x;
            var headerHeight = config.LeaderboardHeaderHeight;
            listRect = Rect.MinMaxRect(page.xMin, page.yMin, page.xMax, page.yMax - headerHeight);
            var headerRect = Rect.MinMaxRect(visible.xMin, listRect.yMax, visible.xMax, page.yMax);
            header.transform.localPosition = new Vector3(headerRect.center.x - pageCenterX, headerRect.center.y, 0f);
            header.transform.localScale = new Vector3(headerRect.width, headerRect.height, 1f);
            ribbon.transform.localPosition = new Vector2(0f, headerRect.center.y);
            title.transform.localPosition = new Vector2(0f, headerRect.center.y + config.RibbonTitleLift);
            var demoLeft = LeaderboardRowLayout.DemoLeft(config.LeaderboardRibbonWidth, config.LeaderboardDemoGap);
            demo.transform.localPosition = new Vector2(demoLeft + demo.rectTransform.sizeDelta.x / 2f, headerRect.center.y);
            scroll.SetBounds(0f, LeaderboardPresenter.MaxScroll(rows.Length, config.LeaderboardRowHeight, listRect.height));
            ApplyOffset();
            PlaceRows();
        }

        /// <summary>Writes every row of <paramref name="presenter"/> and centres the player's row.</summary>
        public void Refresh(LeaderboardPresenter presenter)
        {
            var model = presenter.Rows();
            ShownPlayerRow = -1;
            for (var i = 0; i < rows.Length; i++)
            {
                if (i >= model.Count)
                {
                    rows[i].Clear();
                    continue;
                }

                rows[i].Show(model[i]);
                if (model[i].Entry.IsPlayer)
                {
                    ShownPlayerRow = i;
                }
            }

            scroll.JumpTo(LeaderboardPresenter.ScrollFor(presenter.PlayerIndex, rows.Length, config.LeaderboardRowHeight, listRect.height));
            PlaceRows();
        }

        /// <summary>Shows the page at once.</summary>
        public void ShowPage()
        {
            CancelPress();
            root.gameObject.SetActive(true);
            PlaceRows();
        }

        /// <summary>Hides the page at once.</summary>
        public void HidePage()
        {
            CancelPress();
            root.gameObject.SetActive(false);
        }

        /// <summary>Moves the page sideways by <paramref name="value"/> world units (the tab slide).</summary>
        public void SetPageOffset(float value)
        {
            offsetX = value;
            ApplyOffset();
        }

        /// <summary>Drops a drag without coasting.</summary>
        public void CancelPress()
        {
            isListPress = false;
            isDragging = false;
        }

        /// <summary>Scrolls with one frame of <paramref name="input"/>: drags that start on the list, and the wheel.</summary>
        public void Poll(in UiPointer input)
        {
            if (!input.HasPointer)
            {
                CancelPress();
                return;
            }

            if (input.Wheel != 0f && listRect.Contains(input.World))
            {
                scroll.Move(-input.Wheel * config.MapScrollWheelStep);
            }

            if (input.WasPressed && listRect.Contains(input.World))
            {
                isListPress = true;
                isDragging = false;
                pressY = input.World.y;
                lastPointerY = input.World.y;
                dragVelocity = 0f;
                return;
            }

            if (!isListPress)
            {
                return;
            }

            if (input.IsHeld && !input.WasReleased)
            {
                if (!isDragging && Mathf.Abs(input.World.y - pressY) > config.MapDragThreshold)
                {
                    isDragging = true;
                }

                if (isDragging)
                {
                    var delta = input.World.y - lastPointerY;
                    scroll.Move(delta);
                    var deltaTime = Time.unscaledDeltaTime;
                    dragVelocity = deltaTime > 0f ? delta / deltaTime : 0f;
                }

                lastPointerY = input.World.y;
                return;
            }

            isListPress = false;
            if (isDragging)
            {
                scroll.Release(dragVelocity);
            }
        }

        /// <summary>Advances the scroll inertia and places the rows.</summary>
        public void Animate(float deltaSeconds)
        {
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

        private void ApplyOffset() => root.localPosition = new Vector3(pageCenterX + offsetX, 0f, 0f);

        // Row i's centre sits (i + 0.5) pitches below the list's top, moved up by the scroll; rows wholly outside the
        // list are switched off (the bands hide the ones half out).
        private void PlaceRows()
        {
            var pitch = config.LeaderboardRowHeight;
            for (var i = 0; i < rows.Length; i++)
            {
                var y = listRect.yMax - (i + 0.5f) * pitch + scroll.Position;
                var isInside = y - pitch / 2f < listRect.yMax && y + pitch / 2f > listRect.yMin;
                rows[i].Place(y, isInside);
            }
        }

        // One row (Module 42): the kit's white card, the place (a medal with the number on it for 1 to 3), the name and
        // the levels completed.
        private sealed class Row
        {
            private readonly UiConfig config;
            private readonly SpriteLibrary sprites;
            private readonly Transform root;
            private readonly UiCard card;
            private readonly SpriteRenderer medal;
            private readonly TextMeshPro rank;
            private readonly TextMeshPro name;
            private readonly TextMeshPro levels;
            private readonly Vector2 rankCenter;
            private readonly float medalHeight;
            private int shownRank = -1;
            private string shownName;
            private int shownLevels = -1;

            public Row(Transform parent, int index, SpriteLibrary sprites, UiConfig config)
            {
                this.config = config;
                this.sprites = sprites;
                root = new GameObject("Row" + index).transform;
                root.SetParent(parent, false);
                var width = config.LeaderboardRowWidth;
                var height = config.LeaderboardRowHeight * (1f - RowGapFraction);
                card = new UiCard(root, "Card", sprites, config, new Vector2(width, height), UiLayout.Sorting.LeaderboardRow);
                var left = -width / 2f;
                rankCenter = new Vector2(LeaderboardRowLayout.RankX(width, RankXFraction), 0f);
                medalHeight = LeaderboardRowLayout.MedalHeight(config.LeaderboardRowHeight, config.LeaderboardMedalHeightFraction);
                medal = sprites.MakeSprite(root, "Medal", sprites.Kit.MedalOf(1), Color.white, UiLayout.Sorting.LeaderboardRowMedal);
                medal.transform.localPosition = rankCenter;
                medal.gameObject.SetActive(false);
                rank = sprites.MakeDisplayText(root, "Rank", config.LeaderboardFontSize, UiLayout.Sorting.LeaderboardRowText);
                rank.color = config.ButtonTextColor;
                rank.transform.localPosition = rankCenter;
                name = sprites.MakeUiText(root, "Name", config.LeaderboardFontSize, UiLayout.Sorting.LeaderboardRowText);
                name.color = config.TextColor;
                name.alignment = TextAlignmentOptions.Left;
                name.rectTransform.sizeDelta = new Vector2(width * NameWidthFraction, Layout.TextBoxHeight);
                name.transform.localPosition = new Vector2(left + width * NameXFraction + width * NameWidthFraction / 2f, 0f);
                levels = sprites.MakeDisplayText(root, "Levels", config.LeaderboardFontSize, UiLayout.Sorting.LeaderboardRowText);
                levels.color = config.ButtonTextColor;
                levels.alignment = TextAlignmentOptions.Right;
                levels.rectTransform.sizeDelta = new Vector2(width * LevelsWidthFraction, Layout.TextBoxHeight);
                levels.transform.localPosition = new Vector2(left + width * LevelsRightFraction - width * LevelsWidthFraction / 2f, 0f);
            }

            public bool IsActive => root.gameObject.activeSelf;

            public Vector2 WorldCenter => root.position;

            public Sprite MedalSprite => medal.gameObject.activeSelf ? medal.sprite : null;

            public void Show(in LeaderboardRow model)
            {
                if (model.Rank != shownRank)
                {
                    shownRank = model.Rank;
                    rank.SetText(model.RankText);
                    ShowMedal(model.Rank);
                }

                if (!string.Equals(model.Entry.Name, shownName, StringComparison.Ordinal))
                {
                    shownName = model.Entry.Name;
                    name.SetText(shownName);
                }

                if (model.Entry.LevelsCompleted != shownLevels)
                {
                    shownLevels = model.Entry.LevelsCompleted;
                    levels.SetText(model.LevelsText);
                }

                // Multiplies on the white card: the player's row yellow, the others the row colour.
                card.SetTint(model.Entry.IsPlayer ? config.LeaderboardPlayerRowColor : config.LeaderboardRowColor);
            }

            // Places 1 to 3: the medal fitted to its height, the number on its round face in the medal size; others the plain number.
            private void ShowMedal(int place)
            {
                var hasMedal = LeaderboardRowLayout.HasMedal(place);
                medal.gameObject.SetActive(hasMedal);
                if (!hasMedal)
                {
                    rank.fontSize = config.LeaderboardFontSize;
                    rank.transform.localPosition = rankCenter;
                    return;
                }

                medal.sprite = sprites.Kit.MedalOf(place);
                var natural = medal.sprite.bounds.size;
                var scale = medalHeight / natural.y;
                medal.transform.localScale = new Vector3(scale, scale, 1f);
                rank.fontSize = config.MedalNumberFontSize;
                rank.transform.localPosition = LeaderboardRowLayout.NumberCenter(rankCenter, medalHeight, config.MedalFaceCenterY);
            }

            public void Clear()
            {
                shownRank = -1;
                shownName = null;
                shownLevels = -1;
                root.gameObject.SetActive(false);
            }

            public void Place(float y, bool isInside)
            {
                var isActive = isInside && shownRank > 0;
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
