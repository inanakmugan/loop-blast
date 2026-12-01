using System;
using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of input on the map asked for.</summary>
    public enum MapAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>A node or the current node's PLAY pill was tapped;<see cref="MapView.TappedLevel"/> is its level.</summary>
        Node,

        /// <summary>The top bar's "+": open Heart refill.</summary>
        AddHearts,

        /// <summary>The development button.</summary>
        Dev,

        /// <summary>The "+" after the coins: the demo shop (Module 32).</summary>
        Shop,

        /// <summary>The settings gear (Module 32).</summary>
        Settings,

        /// <summary>The daily rewards button (Module 36).</summary>
        Daily,

        /// <summary>The Win Streak medallion (Module 37).</summary>
        WinStreak,

        /// <summary>The Pixel Pass medallion (Module 37).</summary>
        PixelPass
    }

    /// <summary>
    /// The map screen (Module 31): the top bar, a vertical path with one node
    /// per campaign level and, in development builds, a Dev button. Every node is built once when the map is created and only changes
    /// its image or scale afterwards; scrolling moves one content transform, so a
    /// 50-level path creates nothing while it runs. Module 40 (D74): everything is
    /// the UI kit's images. A won node is blue with a check, the current one
    /// yellow, larger and pulsing, locked ones grey with their number dimmed
    /// (<see cref="MapNodeStyle"/>); Hard and Very Hard nodes are red and magenta
    /// in every state and show their label on a pill under them; a curved path joins
    /// the nodes, gold up to the current one, and fades out at both edges. There is no Play button: a tap on the current node, or on the one
    /// PLAY pill under it, starts the level. Nothing hides the path behind the top
    /// bar, but taps count only in the viewport. A
    /// vertical drag or the mouse wheel scrolls (with inertia); a press that did
    /// not drag is a tap.
    /// Module 36: everything but the top bar sits under one page transform that
    /// the tab switch slides and hides (the top bar stays on every tab), and a
    /// round daily rewards button with an alert badge while today's reward waits.
    /// Module 37: the event medallions in a column under the top bar on the left
    /// (<see cref="EventMedallionsView"/>, Map tab only); the Dev button moved to the
    /// right, under the daily rewards button.
    /// </summary>
    public sealed class MapView
    {
        /// <summary>Label of the development button.</summary>
        public const string DevLabel = "Dev";

        // What the daily button's badge says.
        private const string BadgeMark = "!";

        // The right column's slots, top to bottom.
        private const int DailySlot = 0;
        private const int DevSlot = 1;

        private readonly SpriteLibrary sprites;
        private readonly UiConfig config;
        private readonly Transform root;
        private readonly Transform page;
        private readonly Transform content;
        private readonly Transform playPill;
        private readonly Vector2 playPillSize;
        private readonly UiButton devButton;
        private readonly UiButton dailyButton;
        private readonly GameObject dailyBadge;
        private readonly UiButton[] buttons;
        private readonly UiButton[] topBarButtons;
        private readonly UiPress press = new UiPress();
        private readonly MapScroll scroll;
        private MapPresenter presenter;
        private Node[] nodes = new Node[0];
        private SpriteRenderer[] pathPieces = new SpriteRenderer[0];
        private MenuLayout layout;

        // Drag state of a press that started on the path.
        private bool isPathPress;
        private bool isDragging;
        private Vector2 pressWorld;
        private float lastPointerY;
        private float dragVelocity;

        // The current marker's move after a win, and the pulse clock.
        private MapOpening opening;
        private float markerElapsed = float.MaxValue;
        private float scrollFrom;
        private float scrollTo;
        private float pulseTime;

        /// <summary>
        /// Creates the screen under <paramref name="parent"/> for <paramref name="mapPresenter"/>; the Dev button
        /// exists only when <paramref name="hasDevButton"/> (development builds).
        /// </summary>
        public MapView(Transform parent, SpriteLibrary sprites, UiConfig config, MapPresenter mapPresenter, bool hasDevButton)
        {
            this.sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            root = new GameObject("Map").transform;
            root.SetParent(parent, false);
            page = new GameObject("Page").transform;
            page.SetParent(root, false);
            content = new GameObject("Path").transform;
            content.SetParent(page, false);
            scroll = new MapScroll(0f, 0f, config.MapScrollDecay);

            EdgeFades = new MapEdgeFades(page, sprites, config);
            TopBar = new TopBarView(root, sprites, config);
            var kit = sprites.Kit;
            var barButtonOrder = UiLayout.Sorting.BarContent - UiLayout.DialogLayer.ButtonShadow;
            playPill = MakePlayPill(out playPillSize);
            if (hasDevButton)
            {
                var devSize = new Vector2(config.DevButtonDiameter, config.DevButtonDiameter);
                devButton = UiButton.MakeImage(page, "Dev", sprites, config, kit.ButtonRound, devSize, config.DevFontSize, barButtonOrder);
                devButton.SetLabel(DevLabel);
            }

            var dailySize = config.MedallionSize;
            dailyButton = UiButton.MakeImage(page, "Daily", sprites, config, kit.MedallionDisc, new Vector2(dailySize, dailySize), 0f, barButtonOrder);
            var icon = sprites.MakeSprite(dailyButton.Root, "Gift", sprites.Icons.Gift, Color.white, barButtonOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, SideButtonLayout.IconSide(dailySize, config.MedallionIconFraction));
            icon.transform.localPosition = SideButtonLayout.IconCenter(dailySize, config.MedallionIconLift);
            dailyBadge = new GameObject("Badge");
            dailyBadge.transform.SetParent(dailyButton.Root, false);
            dailyBadge.transform.localPosition = new Vector2(dailySize * config.DailyBadgeOffset, dailySize * config.DailyBadgeOffset);
            var badge = sprites.MakeSprite(dailyBadge.transform, "Face", kit.BadgeAlert, Color.white, barButtonOrder + UiLayout.DialogLayer.Text);
            badge.transform.localScale = SpriteLibrary.FitInside(badge.sprite, config.DailyBadgeSize);
            var mark = sprites.MakeDisplayText(dailyBadge.transform, "Mark", config.BadgeFontSize, barButtonOrder + UiLayout.DialogLayer.Text + 1);
            mark.color = config.ButtonTextColor;
            mark.SetText(BadgeMark);
            dailyButton.SetVisible(false);
            Medallions = new EventMedallionsView(page, sprites, config, barButtonOrder);

            buttons = new[] { TopBar.Plus, TopBar.CoinPlus, TopBar.Settings, devButton, dailyButton, Medallions.Streak, Medallions.Pass };
            topBarButtons = new[] { TopBar.Plus, TopBar.CoinPlus, TopBar.Settings };
            SetPresenter(mapPresenter);
        }

        /// <summary>Whether the current marker's move after a win is still running (map arrivals wait for it, Module 36).</summary>
        public bool IsMarkerMoving => opening.IsMarkerMoving && markerElapsed < config.MarkerMoveSeconds;

        /// <summary>The event medallions (Module 37).</summary>
        public EventMedallionsView Medallions { get; }

        /// <summary>Test hook (Module 40): the daily button's image.</summary>
        internal Sprite DailyButtonSprite => dailyButton.FaceSprite;

        /// <summary>Test hook: whether the daily button shows.</summary>
        internal bool IsDailyButtonShown => dailyButton.IsVisible;

        /// <summary>Shows the daily button from the unlock level, with its badge while today's reward waits (Module 36).</summary>
        public void SetDaily(bool isVisible, bool hasBadge)
        {
            dailyButton.SetVisible(isVisible);
            if (dailyBadge.activeSelf != hasBadge)
            {
                dailyBadge.SetActive(hasBadge);
            }
        }

        /// <summary>World centre of the daily button (where the calendar's coin burst would start if opened from it).</summary>
        public Vector2 DailyButtonCenter => dailyButton.Root.position;

        /// <summary>Shows or hides the map page (the path and its buttons); the top bar stays (Module 36).</summary>
        public void SetPageVisible(bool isVisible)
        {
            if (page.gameObject.activeSelf != isVisible)
            {
                page.gameObject.SetActive(isVisible);
            }

            if (!isVisible)
            {
                press.Cancel();
                isPathPress = false;
            }
        }

        /// <summary>Moves the map page sideways by <paramref name="offsetX"/> world units (the tab slide).</summary>
        public void SetPageOffset(float offsetX) => page.localPosition = new Vector3(offsetX, 0f, 0f);

        /// <summary>The top bar's buttons only, for the Shop and Leaderboard tabs where the map page takes no input.</summary>
        public MapAction PollTopBar(in UiPointer input)
        {
            var tapped = press.Poll(input, topBarButtons);
            if (tapped == null)
            {
                return MapAction.None;
            }

            return tapped == TopBar.CoinPlus ? MapAction.Shop : tapped == TopBar.Settings ? MapAction.Settings : MapAction.AddHearts;
        }

        /// <summary>Drops a held button without a tap.</summary>
        public void CancelPress()
        {
            press.Cancel();
            isPathPress = false;
        }

        /// <summary>The top bar.</summary>
        public TopBarView TopBar { get; }

        /// <summary>The level of the last <see cref="MapAction.Node"/>.</summary>
        public int TappedLevel { get; private set; }

        /// <summary>Test hook: the scroll position (world units from level 1 at the viewport centre).</summary>
        internal float ScrollPosition => scroll.Position;

        /// <summary>Test hook (Module 40): the image of <paramref name="level"/>'s node.</summary>
        internal Sprite NodeSprite(int level) => nodes[level - 1].PadSprite;

        /// <summary>Test hook (Module 40): whether <paramref name="level"/>'s node shows the check.</summary>
        internal bool IsNodeCheckShown(int level) => nodes[level - 1].IsCheckShown;

        /// <summary>Test hook (Module 40): the first path piece above <paramref name="level"/>'s node.</summary>
        internal SpriteRenderer PathPiece(int level) => pathPieces[(level - 1) * config.PathPiecesPerGap];

        /// <summary>Test hook (Module 40): the fades at the map's edges.</summary>
        internal MapEdgeFades EdgeFades { get; }

        /// <summary>Test hook (Module 40): the PLAY pill's image.</summary>
        internal Sprite PlayPillSprite => playPill.GetComponentInChildren<SpriteRenderer>(true).sprite;

        /// <summary>Test hook (Module 40): whether <paramref name="level"/>'s node carries the PLAY pill.</summary>
        internal bool IsPlayPillOn(int level) => playPill.gameObject.activeSelf && playPill.parent == nodes[level - 1].Root;

        /// <summary>Test hook (Module 40): the world position of <paramref name="level"/>'s node now.</summary>
        internal Vector2 NodeWorldCenter(int level) => content.TransformPoint(NodeCenter(level - 1));

        /// <summary>Test hook: the level drawn as current, or 0.</summary>
        internal int ShownCurrentLevel
        {
            get
            {
                foreach (var node in nodes)
                {
                    if (node.State == MapNodeState.Current)
                    {
                        return node.Level;
                    }
                }

                return 0;
            }
        }

        /// <summary>
        /// Uses <paramref name="mapPresenter"/> (a new session after Clear Saved Data). Builds the nodes the first
        /// time, or again only when the campaign length changed.
        /// </summary>
        public void SetPresenter(MapPresenter mapPresenter)
        {
            presenter = mapPresenter ?? throw new ArgumentNullException(nameof(mapPresenter));
            if (nodes.Length != presenter.LevelCount)
            {
                BuildNodes(presenter.LevelCount);
            }
        }

        /// <summary>Shows or hides the whole screen.</summary>
        public void SetVisible(bool isVisible)
        {
            if (root.gameObject.activeSelf != isVisible)
            {
                root.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>Places everything for <paramref name="menuLayout"/> and keeps the scroll within the path.</summary>
        public void ApplyLayout(in MenuLayout menuLayout)
        {
            layout = menuLayout;
            TopBar.ApplyLayout(layout);
            EdgeFades.ApplyLayout(layout);
            dailyButton.SetLocalPosition(layout.SideButton(true, DailySlot, config.MedallionSize, config.MedallionGap));
            devButton?.SetLocalPosition(layout.SideButton(true, DevSlot, config.MedallionSize, config.MedallionGap));
            Medallions.ApplyLayout(layout);
            scroll.SetBounds(0f, Math.Max(0, nodes.Length - 1) * config.MapNodeSpacing);
            PlaceContent();
        }

        /// <summary>
        /// Redraws every node for the session's progress and opens as <paramref name="mapOpening"/> says: centred
        /// on its scroll level, with the current marker moving to the next node after a win.
        /// </summary>
        public void Open(MapOpening mapOpening)
        {
            opening = mapOpening;
            press.Cancel();
            isPathPress = false;
            Transform pillParent = null;
            for (var i = 0; i < nodes.Length; i++)
            {
                var state = presenter.NodeOf(i + 1).State;
                nodes[i].Show(state);
                if (MapNodeStyle.HasPlayPill(state))
                {
                    pillParent = nodes[i].Root;
                }
            }

            PlacePlayPill(pillParent);
            TintPath();

            scrollFrom = ScrollOf(opening.ScrollLevel);
            scrollTo = ScrollOf(opening.MarkerTo);
            scroll.JumpTo(scrollFrom);
            markerElapsed = opening.IsMarkerMoving ? 0f : float.MaxValue;
            pulseTime = 0f;
            PlaceContent();
            ScaleNodes();
        }

        /// <summary>Centres the path on <paramref name="level"/> at once.</summary>
        public void CenterOn(int level)
        {
            scroll.JumpTo(ScrollOf(level));
            PlaceContent();
        }

        /// <summary>Handles one frame of <paramref name="input"/>; the top bar's "+" and the buttons count on release.</summary>
        public MapAction Poll(in UiPointer input)
        {
            var tapped = press.Poll(input, buttons);
            if (tapped != null)
            {
                if (tapped == TopBar.CoinPlus)
                {
                    return MapAction.Shop;
                }

                if (tapped == TopBar.Settings)
                {
                    return MapAction.Settings;
                }

                if (tapped == dailyButton)
                {
                    return MapAction.Daily;
                }

                if (tapped == Medallions.Streak)
                {
                    return MapAction.WinStreak;
                }

                if (tapped == Medallions.Pass)
                {
                    return MapAction.PixelPass;
                }

                return tapped == devButton ? MapAction.Dev : MapAction.AddHearts;
            }

            if (!input.HasPointer)
            {
                isPathPress = false;
                return MapAction.None;
            }

            if (input.Wheel != 0f)
            {
                scroll.Move(input.Wheel * config.MapScrollWheelStep);
            }

            if (input.WasPressed && press.Held == null && layout.Viewport.Contains(input.World))
            {
                isPathPress = true;
                isDragging = false;
                pressWorld = input.World;
                lastPointerY = input.World.y;
                dragVelocity = 0f;
                return MapAction.None;
            }

            if (!isPathPress)
            {
                return MapAction.None;
            }

            if (input.IsHeld && !input.WasReleased)
            {
                if (!isDragging && Mathf.Abs(input.World.y - pressWorld.y) > config.MapDragThreshold)
                {
                    isDragging = true;
                }

                if (isDragging)
                {
                    var delta = input.World.y - lastPointerY;
                    scroll.Move(-delta);
                    var deltaTime = Time.unscaledDeltaTime;
                    dragVelocity = deltaTime > 0f ? -delta / deltaTime : 0f;
                }

                lastPointerY = input.World.y;
                return MapAction.None;
            }

            // Released this frame (or the press ended while not polled).
            isPathPress = false;
            if (isDragging)
            {
                scroll.Release(dragVelocity);
                return MapAction.None;
            }

            var level = HitNode(pressWorld);
            if (level == 0)
            {
                return MapAction.None;
            }

            TappedLevel = level;
            return MapAction.Node;
        }

        /// <summary>Advances the scroll inertia, the marker move, the current node's pulse and the press squash.</summary>
        public void Animate(float deltaSeconds)
        {
            TopBar.Animate(deltaSeconds);
            devButton?.Animate(deltaSeconds);
            dailyButton.Animate(deltaSeconds);
            Medallions.Animate(deltaSeconds);
            pulseTime += deltaSeconds;

            if (markerElapsed < config.MarkerMoveSeconds)
            {
                markerElapsed += deltaSeconds;
                if (!isPathPress)
                {
                    scroll.JumpTo(Mathf.Lerp(scrollFrom, scrollTo, UiMotion.InOut(markerElapsed / config.MarkerMoveSeconds)));
                }

                if (markerElapsed >= config.MarkerMoveSeconds && opening.IsMarkerMoving)
                {
                    // The move is over: the node it left is back to normal size and only the current node is enlarged.
                    opening = new MapOpening(opening.MarkerTo, opening.MarkerTo, opening.MarkerTo);
                }
            }
            else
            {
                scroll.Advance(deltaSeconds);
            }

            PlaceContent();
            ScaleNodes();
            BouncePlayPill();
        }

        private float ScrollOf(int level) => Mathf.Clamp(level - 1, 0, Math.Max(0, nodes.Length - 1)) * config.MapNodeSpacing;

        private void PlaceContent()
        {
            var y = layout.Viewport.center.y - scroll.Position;
            var position = new Vector3(layout.Column.center.x, y, 0f);
            if (content.localPosition != position)
            {
                content.localPosition = position;
            }
        }

        // The pulse on the current node; during the marker move the won node shrinks and the next one grows.
        private void ScaleNodes()
        {
            var move = opening.IsMarkerMoving ? UiMotion.InOut(markerElapsed / config.MarkerMoveSeconds) : 1f;
            for (var i = 0; i < nodes.Length; i++)
            {
                var node = nodes[i];
                var scale = 1f;
                if (node.State == MapNodeState.Current)
                {
                    scale = Mathf.Lerp(1f, config.CurrentNodeScale, move);
                    if (move >= 1f)
                    {
                        scale *= UiMotion.Pulse(pulseTime, config.CurrentPulseSeconds, config.CurrentPulseScale);
                    }
                }
                else if (opening.IsMarkerMoving && node.Level == opening.MarkerFrom)
                {
                    scale = Mathf.Lerp(config.CurrentNodeScale, 1f, move);
                }

                node.SetScale(scale);
            }
        }

        private int HitNode(Vector2 worldPoint)
        {
            if (!layout.Viewport.Contains(worldPoint) || nodes.Length == 0)
            {
                return 0;
            }

            var local = (Vector2)content.InverseTransformPoint(new Vector3(worldPoint.x, worldPoint.y, 0f));

            // The PLAY pill first: it can reach past the half-way line to the node below.
            var playLevel = playPill.gameObject.activeSelf ? ShownCurrentLevel : 0;
            if (playLevel > 0 && IsOnNode(playLevel - 1, local, playPillSize))
            {
                return playLevel;
            }

            var index = Mathf.RoundToInt(local.y / config.MapNodeSpacing);
            return index >= 0 && index < nodes.Length && IsOnNode(index, local, Vector2.zero) ? index + 1 : 0;
        }

        private bool IsOnNode(int index, Vector2 local, Vector2 pillSize) =>
            MapPath.IsOnNode(local - NodeCenter(index), config.NodeSize, pillSize, config.PlayPillDrop, nodes[index].Scale);

        // The one PLAY pill, as wide as its word needs; it moves from node to node and is never made again.
        private Transform MakePlayPill(out Vector2 size)
        {
            var pillRoot = new GameObject("PlayPill").transform;
            pillRoot.SetParent(page, false);
            var label = sprites.MakeDisplayText(pillRoot, "Label", config.PlayPillFontSize, UiLayout.Sorting.NodeText);
            label.color = config.ButtonTextColor;
            label.SetText(MapPresenter.PlayLabel);
            var width = KitSlice.PillWidth(label.GetPreferredValues(MapPresenter.PlayLabel).x, config.PlayPillTextPadding, config.PlayPillHeight);
            size = new Vector2(width, config.PlayPillHeight);
            var face = sprites.MakeSliced(pillRoot, "Face", sprites.Kit.ButtonGreen, Color.white, UiLayout.Sorting.NodeIcon);
            SpriteLibrary.SetSlice(face, KitSlice.ByHeight(face.sprite.bounds.size, size));
            pillRoot.gameObject.SetActive(false);
            return pillRoot;
        }

        // Under the node it belongs to, so it grows and pulses with it; hidden without a current node (campaign done).
        private void PlacePlayPill(Transform node)
        {
            var parent = node != null ? node : page;
            if (playPill.parent != parent)
            {
                playPill.SetParent(parent, false);
            }

            playPill.localPosition = new Vector3(0f, -config.PlayPillDrop, 0f);
            if (playPill.gameObject.activeSelf != (node != null))
            {
                playPill.gameObject.SetActive(node != null);
            }
        }

        // A slow hop on its own loop, upward only, so the tier label below it stays clear.
        private void BouncePlayPill()
        {
            if (!playPill.gameObject.activeSelf)
            {
                return;
            }

            var hop = UiMotion.Pulse(pulseTime, config.PlayPillBounceSeconds, 1f + config.PlayPillBounce) - 1f;
            playPill.localPosition = new Vector3(0f, hop - config.PlayPillDrop, 0f);
        }

        // Gold up to the current node, cream beyond it.
        private void TintPath()
        {
            for (var i = 0; i < pathPieces.Length; i++)
            {
                var upper = nodes[i / config.PathPiecesPerGap + 1];
                pathPieces[i].color = MapNodeStyle.IsPathWalked(upper.State) ? config.PathWalkedColor : config.PathAheadColor;
            }
        }

        // Level 1 at the bottom; the path swings left and right around the centre line.
        private Vector2 NodeCenter(int index) => MapPath.NodeCenter(index, config.MapNodeSpacing);

        // Built once with the map: the nodes and, behind them, the path's pieces along the curve through their centres.
        private void BuildNodes(int count)
        {
            // Off the nodes that go away.
            PlacePlayPill(null);
            for (var i = content.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            }

            nodes = new Node[count];
            for (var i = 0; i < count; i++)
            {
                nodes[i] = new Node(content, sprites, config, i + 1, NodeCenter(i), presenter.NodeOf(i + 1).Tier);
            }

            var pieces = config.PathPiecesPerGap;
            pathPieces = new SpriteRenderer[Math.Max(0, count - 1) * pieces];
            for (var i = 0; i < pathPieces.Length; i++)
            {
                var piece = MapPath.Piece(i / pieces, i % pieces, pieces, config.MapNodeSpacing, config.PathPieceOverlap);
                var renderer = sprites.MakeSprite(content, "Path", sprites.Kit.Path, config.PathAheadColor, UiLayout.Sorting.Connector);
                renderer.transform.localScale = SpriteLibrary.FitScale(renderer.sprite, config.PathWidth, piece.Length);
                renderer.transform.localPosition = piece.Center;
                renderer.transform.localRotation = Quaternion.Euler(0f, 0f, piece.Degrees);
                pathPieces[i] = renderer;
            }
        }

        // One node's renderers; built once.
        private sealed class Node
        {
            private readonly SpriteLibrary sprites;
            private readonly UiConfig config;
            private readonly Transform root;
            private readonly SpriteRenderer pad;
            private readonly SpriteRenderer check;
            private readonly TextMeshPro number;
            private readonly DifficultyTier tier;
            private readonly Transform tierLabel;

            public Node(Transform parent, SpriteLibrary sprites, UiConfig config, int level, Vector2 center, DifficultyTier tier)
            {
                this.sprites = sprites;
                this.config = config;
                this.tier = tier;
                Level = level;
                root = new GameObject("Node" + level).transform;
                root.SetParent(parent, false);
                root.localPosition = center;

                pad = sprites.MakeSprite(root, "Pad", sprites.Kit.NodeOf(MapNodeState.Locked, tier), Color.white, UiLayout.Sorting.Node);
                var shadow = sprites.MakeSprite(root, "Shadow", sprites.RewardGlow, config.NodeShadowColor, UiLayout.Sorting.NodeShadow);
                shadow.transform.localScale = SpriteLibrary.FitInside(shadow.sprite, config.NodeSize * config.NodeShadowSizeFraction);
                shadow.transform.localPosition = new Vector2(0f, -config.NodeShadowDrop);
                var lift = new Vector2(0f, config.NodeNumberLift);
                check = sprites.MakeSprite(root, "Check", sprites.Kit.IconCheck, Color.white, UiLayout.Sorting.NodeIcon);
                check.transform.localScale = SpriteLibrary.FitInside(check.sprite, config.NodeCheckSize);
                check.transform.localPosition = lift;
                number = sprites.MakeDisplayText(root, "Number", config.NodeNumberFontSize, UiLayout.Sorting.NodeText);
                number.color = config.ButtonTextColor;
                number.transform.localPosition = lift;
                number.SetText(level.ToString(System.Globalization.CultureInfo.InvariantCulture));

                var text = MapPresenter.TierLabel(tier);
                if (text.Length > 0)
                {
                    tierLabel = MakeTierLabel(text, MapNodeStyle.LabelColor(tier, config.HardLabelColor, config.VeryHardLabelColor));
                }
            }

            public int Level { get; }

            public Transform Root => root;

            public MapNodeState State { get; private set; } = (MapNodeState)(-1);

            public float Scale { get; private set; } = 1f;

            /// <summary>Test hook (Module 40): the pad's image now.</summary>
            public Sprite PadSprite => pad.sprite;

            /// <summary>Test hook (Module 40): whether the check shows.</summary>
            public bool IsCheckShown => check.gameObject.activeSelf;

            public void Show(MapNodeState state)
            {
                if (state == State)
                {
                    return;
                }

                State = state;
                pad.sprite = sprites.Kit.NodeOf(state, tier);
                pad.transform.localScale = SpriteLibrary.FitInside(pad.sprite, config.NodeSize);
                SetActive(check.gameObject, MapNodeStyle.HasCheck(state));
                SetActive(number.gameObject, MapNodeStyle.IsNumberShown(state));
                number.alpha = MapNodeStyle.NumberAlpha(state, config.LockedNodeDim);
                if (tierLabel != null)
                {
                    tierLabel.localPosition = new Vector3(0f, -MapNodeStyle.LabelDrop(state, config.NodeLabelDrop, config.CurrentLabelDrop), 0f);
                }
            }

            public void SetScale(float scale)
            {
                if (scale == Scale)
                {
                    return;
                }

                Scale = scale;
                root.localScale = new Vector3(scale, scale, 1f);
            }

            // "Hard" or "Very Hard" under the node, on a small pill as wide as the words need; Show places it.
            private Transform MakeTierLabel(string text, Color color)
            {
                var labelRoot = new GameObject("TierLabel").transform;
                labelRoot.SetParent(root, false);
                var label = sprites.MakeDisplayText(labelRoot, "Label", config.NodeLabelFontSize, UiLayout.Sorting.NodeText);
                label.color = color;
                label.SetText(text);
                var width = KitSlice.PillWidth(label.GetPreferredValues(text).x, config.PillTextPadding, config.NodeLabelPillHeight);
                sprites.MakePill(labelRoot, "Face", new Vector2(width, config.NodeLabelPillHeight), UiLayout.Sorting.NodeIcon);
                return labelRoot;
            }

            private static void SetActive(GameObject go, bool isActive)
            {
                if (go.activeSelf != isActive)
                {
                    go.SetActive(isActive);
                }
            }
        }
    }
}
