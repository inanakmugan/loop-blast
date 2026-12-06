using System;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Leaderboard tab's page (Module 36, D70): one row per player (place, name, levels completed), the player's own
    /// row marked. Every row is built once with the map (the roster is fixed) and only rewritten when the player's place
    /// changes. The list scrolls like the map (drag with inertia, mouse wheel); opening the tab centres the player's row
    /// (clamped to the list's ends). Module 42 (D76): gold, silver and bronze medals with the rank on their face for
    /// places 1 to 3, seen by scrolling up. Module 46 (D81): the page is a blue toy panel like the Shop
    /// (<see cref="UiDialogFrame"/>, no close button) with the purple title plate and "Demo" as a panel note under it; the
    /// ribbon header and the grey band are gone. Rows are cream toy cards at least 150 px high with even gaps, the
    /// player's yellow (<see cref="LeaderboardRowLayout.CardOf"/>), each with the rank, an avatar slot, the name and
    /// "N levels" right aligned, all cream text. Module 47 (D82): the slot shows an avatar on the white disc
    /// (<see cref="AvatarBadgeView"/>; the player's choice on the player's row, the name's avatar on the others, as
    /// <see cref="LeaderboardRow.AvatarIndex"/> says), the player's row carries the profile name, and a tap on it opens the
    /// Profile dialog (<see cref="Poll"/>). Module 46 follow-up: rows fill the panel's list area, from one stack gap under "Demo" to the face's
    /// content edge; a row is drawn only while its whole card is inside the list area, so no cover is needed, and at rest
    /// the list settles on whole rows (<see cref="MapScroll.SettleTo"/>), the first card's top on the list area's top.
    /// </summary>
    public sealed class LeaderboardPageView
    {
        private readonly UiConfig config;
        private readonly Transform root;
        private readonly Transform list;
        private readonly Row[] rows;
        private readonly MapScroll scroll;
        private readonly Rect listArea;
        private readonly float pitch;
        private readonly float faceHeight;
        private readonly float extentBelow;
        private float pageCenterX;
        private float pageCenterY;
        private float offsetX;

        // Drag state of a press that started on the list.
        private bool isListPress;
        private bool isDragging;
        private float pressY;
        private bool isPressOnPlayer;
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
            var baseOrder = UiLayout.Sorting.Page;
            Frame = new UiDialogFrame(root, sprites, config, UiLayout.ShopSize, baseOrder);
            Frame.SetTitle(LeaderboardPresenter.Title);

            var demo = sprites.MakePanelText(root, "Demo", config.DialogNoteFontSize, baseOrder + UiLayout.DialogLayer.Text, config);
            demo.SetText(LeaderboardPresenter.DemoLabel);
            demo.transform.localPosition = new Vector2(0f, config.LeaderboardDemoY);
            Demo = demo;

            listArea = config.LeaderboardListArea;
            pitch = config.LeaderboardRowPitch;
            var face = config.LeaderboardRowFaceHeight;
            faceHeight = face;
            extentBelow = face / 2f + config.CardLip;
            var rowWidth = listArea.width;
            var parts = LeaderboardRowLayout.Parts(rowWidth, face, config.LeaderboardRowSizes);

            list = new GameObject("Rows").transform;
            list.SetParent(root, false);
            rows = new Row[rowCount];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new Row(list, i, sprites, config, new Vector2(rowWidth, face), parts, baseOrder);
            }

            scroll = new MapScroll(0f, 0f, config.MapScrollDecay);
            scroll.SetBounds(0f, LeaderboardPresenter.MaxScroll(rows.Length, pitch, ViewHeight));
            root.gameObject.SetActive(false);
        }

        private float ViewHeight => LeaderboardRowLayout.ScrollViewHeight(listArea, config.LeaderboardRowGap);

        /// <summary>Whether the page shows.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>Test hook (Module 46): the panel and its title plate.</summary>
        internal UiDialogFrame Frame { get; }

        /// <summary>Test hook (Module 46): the "Demo" note.</summary>
        internal TextMeshPro Demo { get; }

        /// <summary>Test hook (Module 46): the list area in the page.</summary>
        internal Rect ListArea => listArea;

        /// <summary>Test hook: the scroll position (0 shows the first row at the top).</summary>
        internal float ScrollPosition => scroll.Position;

        /// <summary>Test hook: the row drawn as the player's, or -1.</summary>
        internal int ShownPlayerRow { get; private set; } = -1;

        /// <summary>Test hook (Module 42): the medal row <paramref name="index"/> shows, or null for a plain number.</summary>
        internal Sprite MedalOfRow(int index) => rows[index].MedalSprite;

        /// <summary>Test hook (Module 46): the card sprite of row <paramref name="index"/>.</summary>
        internal Sprite CardSpriteOfRow(int index) => rows[index].CardSprite;

        /// <summary>Test hook (Module 47): the avatar picture of row <paramref name="index"/>.</summary>
        internal Sprite AvatarSpriteOfRow(int index) => rows[index].AvatarSprite;

        /// <summary>Test hook (Module 47): the avatar index row <paramref name="index"/> shows.</summary>
        internal int AvatarIndexOfRow(int index) => rows[index].AvatarIndex;

        /// <summary>Test hook (Module 47): the world centre of the player's row card, or null while it is not drawn.</summary>
        internal Vector2? PlayerRowWorldCenter =>
            ShownPlayerRow >= 0 && rows[ShownPlayerRow].IsActive ? (Vector2?)list.TransformPoint(rows[ShownPlayerRow].LocalCenter) : null;

        /// <summary>Capture hook (Module 42): scrolls to the first row, so the medals are in view.</summary>
        internal void ScrollToTop()
        {
            CancelPress();
            scroll.JumpTo(0f);
            PlaceRows();
        }

        /// <summary>Test hook: whether row <paramref name="index"/> is drawn now (drawn rows lie wholly inside the list area).</summary>
        internal bool IsRowInView(int index) => index >= 0 && index < rows.Length && rows[index].IsActive;

        /// <summary>Centres the panel in <paramref name="layout"/>'s page area, as the Shop.</summary>
        public void ApplyLayout(in MenuLayout layout)
        {
            var page = layout.PageArea;
            pageCenterX = page.center.x;
            pageCenterY = page.center.y;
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

            // Centred on the player's row, then on whole rows, so the first card's top rests on the list area's top.
            scroll.JumpTo(LeaderboardPresenter.ScrollFor(presenter.PlayerIndex, rows.Length, pitch, ViewHeight));
            scroll.JumpTo(scroll.SnapTarget(pitch));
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

        /// <summary>
        /// Scrolls with one frame of <paramref name="input"/>: drags that start on the list, and the wheel. Module 47: returns
        /// true on the frame a press that did not drag is let go on the player's row card, where it also started (that
        /// opens the Profile dialog).
        /// </summary>
        public bool Poll(in UiPointer input)
        {
            if (!input.HasPointer)
            {
                CancelPress();
                return false;
            }

            var local = (Vector2)root.InverseTransformPoint(new Vector3(input.World.x, input.World.y, 0f));
            var isOnList = listArea.Contains(local);
            if (input.Wheel != 0f && isOnList)
            {
                scroll.Move(-input.Wheel * config.MapScrollWheelStep);
            }

            if (input.WasPressed && isOnList)
            {
                isListPress = true;
                isDragging = false;
                pressY = local.y;
                lastPointerY = local.y;
                dragVelocity = 0f;
                isPressOnPlayer = IsOnPlayerCard(local);
                return false;
            }

            if (!isListPress)
            {
                return false;
            }

            if (input.IsHeld && !input.WasReleased)
            {
                if (!isDragging && Mathf.Abs(local.y - pressY) > config.MapDragThreshold)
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
                return false;
            }

            isListPress = false;
            if (isDragging)
            {
                scroll.Release(dragVelocity);
                return false;
            }

            return isPressOnPlayer && IsOnPlayerCard(local);
        }

        // Whether a point local to the page lies on the player's row card while that row is drawn (rows sit in the list at the page's origin).
        private bool IsOnPlayerCard(Vector2 local) => ShownPlayerRow >= 0 && rows[ShownPlayerRow].IsOnCard(local);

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
                scroll.SettleTo(pitch, deltaSeconds);
            }

            PlaceRows();
        }

        private void ApplyOffset() => root.localPosition = new Vector3(pageCenterX + offsetX, pageCenterY, 0f);

        // A row is drawn only while its whole card lies in the list area.
        private void PlaceRows()
        {
            for (var i = 0; i < rows.Length; i++)
            {
                var y = LeaderboardRowLayout.RowCenterY(i, listArea.yMax, pitch, faceHeight, scroll.Position);
                rows[i].Place(y, LeaderboardRowLayout.IsRowShown(y, listArea, faceHeight / 2f, extentBelow));
            }
        }

        // One row (Module 46): a cream or yellow card, the place (a medal with the number on it for 1 to 3), the avatar
        // on its white disc (Module 47), the name and the levels completed.
        private sealed class Row
        {
            private readonly UiConfig config;
            private readonly SpriteLibrary sprites;
            private readonly Transform root;
            private readonly UiCard card;
            private readonly SpriteRenderer medal;
            private readonly TextMeshPro rank;
            private readonly TextMeshPro medalNumber;
            private readonly AvatarBadgeView avatar;
            private readonly Vector2 faceSize;
            private readonly TextMeshPro name;
            private readonly TextMeshPro levels;
            private readonly LeaderboardRowParts parts;
            private readonly float medalHeight;
            private readonly float nameWidth;
            private int shownRank = -1;
            private string shownName;
            private int shownLevels = -1;

            public Row(Transform parent, int index, SpriteLibrary sprites, UiConfig config, Vector2 faceSize, in LeaderboardRowParts parts, int baseOrder)
            {
                this.config = config;
                this.sprites = sprites;
                this.parts = parts;
                root = new GameObject("Row" + index).transform;
                root.SetParent(parent, false);
                card = new UiCard(root, "Card", sprites, config, faceSize, baseOrder + UiLayout.DialogLayer.Inner);
                var textOrder = baseOrder + UiLayout.DialogLayer.Text;
                var fontSize = config.LeaderboardFontSize;

                medalHeight = LeaderboardRowLayout.MedalHeight(faceSize.y, config.LeaderboardMedalHeightFraction);
                medal = sprites.MakeSprite(root, "Medal", sprites.Kit.MedalOf(1), Color.white, baseOrder + UiLayout.DialogLayer.Icon);
                medal.transform.localPosition = parts.RankCenter;
                medal.gameObject.SetActive(false);
                rank = sprites.MakeCardText(root, "Rank", fontSize, textOrder, config.CardTextColor);
                rank.transform.localPosition = parts.RankCenter;
                medalNumber = sprites.MakePanelText(root, "MedalNumber", config.MedalNumberFontSize, textOrder, config);
                medalNumber.gameObject.SetActive(false);

                // Module 47 (D82): the avatar on the white disc in the slot.
                avatar = AvatarBadgeView.Make(root, "Avatar", sprites, config, config.AvatarDiscFaceSize, baseOrder);
                avatar.SetLocalPosition(parts.AvatarCenter);
                this.faceSize = faceSize;

                name = sprites.MakeCardText(root, "Name", fontSize, textOrder, config.CardTextColor);
                name.alignment = TextAlignmentOptions.Left;
                nameWidth = parts.Name.width;
                name.rectTransform.sizeDelta = new Vector2(nameWidth, Layout.TextBoxHeight);
                name.transform.localPosition = parts.Name.center;
                levels = sprites.MakeCardText(root, "Levels", fontSize, textOrder, config.CardTextColor);
                levels.alignment = TextAlignmentOptions.Right;
                levels.rectTransform.sizeDelta = new Vector2(parts.Levels.width, Layout.TextBoxHeight);
                levels.transform.localPosition = parts.Levels.center;
            }

            public bool IsActive => root.gameObject.activeSelf;

            public Sprite MedalSprite => medal.gameObject.activeSelf ? medal.sprite : null;

            public Sprite CardSprite => card.Sprite;

            public Sprite AvatarSprite => avatar.PictureSprite;

            public int AvatarIndex => avatar.Index;

            public Vector2 LocalCenter => root.localPosition;

            public bool IsPlayer { get; private set; }

            // Whether a point local to the list lies on this row's card face (only while the row is drawn).
            public bool IsOnCard(Vector2 listLocal)
            {
                if (!IsActive)
                {
                    return false;
                }

                var center = (Vector2)root.localPosition;
                return Mathf.Abs(listLocal.x - center.x) <= faceSize.x / 2f && Mathf.Abs(listLocal.y - center.y) <= faceSize.y / 2f;
            }

            public void Show(in LeaderboardRow model)
            {
                if (model.Rank != shownRank)
                {
                    shownRank = model.Rank;
                    rank.SetText(model.RankText);
                    medalNumber.SetText(model.RankText);
                    ShowMedal(model.Rank);
                }

                if (!string.Equals(model.Entry.Name, shownName, StringComparison.Ordinal))
                {
                    shownName = model.Entry.Name;
                    name.fontSize = config.LeaderboardFontSize;
                    name.SetText(shownName);
                    name.fontSize = DialogLayout.FittedFontSize(config.LeaderboardFontSize, name.GetPreferredValues(shownName).x, nameWidth);
                }

                avatar.Show(model.AvatarIndex);
                IsPlayer = model.Entry.IsPlayer;

                if (model.Entry.LevelsCompleted != shownLevels)
                {
                    shownLevels = model.Entry.LevelsCompleted;
                    levels.SetText(model.LevelsText);
                }

                card.SetImage(LeaderboardRowLayout.CardOf(model.Entry.IsPlayer));
            }

            // Places 1 to 3: the medal fitted inside the rank column, the number on its round face in white with the
            // panel outline; others the plain number in the cream text style.
            private void ShowMedal(int place)
            {
                var hasMedal = LeaderboardRowLayout.HasMedal(place);
                medal.gameObject.SetActive(hasMedal);
                medalNumber.gameObject.SetActive(hasMedal);
                rank.gameObject.SetActive(!hasMedal);
                if (!hasMedal)
                {
                    return;
                }

                medal.sprite = sprites.Kit.MedalOf(place);
                medal.transform.localScale = SpriteLibrary.FitInside(medal.sprite, new Vector2(parts.RankWidth, medalHeight));
                var drawnHeight = medal.sprite.bounds.size.y * medal.transform.localScale.y;
                medalNumber.transform.localPosition = LeaderboardRowLayout.NumberCenter(parts.RankCenter, drawnHeight, config.MedalFaceCenterY);
            }

            public void Clear()
            {
                shownRank = -1;
                shownName = null;
                shownLevels = -1;
                IsPlayer = false;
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
