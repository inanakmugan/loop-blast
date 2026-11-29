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

        /// <summary>Play the current level (the Play button).</summary>
        Play,

        /// <summary>A node was tapped; <see cref="MapView.TappedLevel"/> is its level.</summary>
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
    /// per campaign level, the Play button and, in development builds, a Dev
    /// button. Every node is built once when the map is created and only
    /// recoloured or rescaled afterwards; scrolling moves one content transform,
    /// so a 50-level path creates nothing while it runs. Nodes are the Slot pad
    /// sprite. Module 39 (<see cref="MapNodeStyle"/>): won ones are green with a
    /// check, the current one keeps its tier colour, is larger, pulses and has a
    /// yellow ring, locked ones are grey with their number dimmed; Hard and Very
    /// Hard nodes show their label in the tier colour. A vertical drag or the mouse wheel
    /// scrolls (with inertia); a press that did not drag is a tap.
    /// Module 36: everything but the top bar sits under one page transform that
    /// the tab switch slides and hides (the top bar stays on every tab), and a
    /// round daily rewards button with a dot while today's reward waits.
    /// Module 37: the event medallions in a column under the top bar on the left
    /// (<see cref="EventMedallionsView"/>, Map tab only); the Dev button moved to the
    /// right, under the daily rewards button.
    /// </summary>
    public sealed class MapView
    {
        /// <summary>Label of the development button.</summary>
        public const string DevLabel = "Dev";

        // The gift on the daily button (Module 39) and the dot over its top-right edge, as fractions of the button.
        private const float DailyIconFraction = 0.7f;
        private const float DailyBadgeOffsetFraction = 0.36f;

        private readonly SpriteLibrary sprites;
        private readonly UiConfig config;
        private readonly Transform root;
        private readonly Transform page;
        private readonly Transform content;
        private readonly SpriteRenderer bottomBand;
        private readonly UiButton playButton;
        private readonly UiButton devButton;
        private readonly UiButton dailyButton;
        private readonly SpriteRenderer dailyBadge;
        private readonly UiButton[] buttons;
        private readonly UiButton[] topBarButtons;
        private readonly UiPress press = new UiPress();
        private readonly MapScroll scroll;
        private MapPresenter presenter;
        private Node[] nodes = new Node[0];
        private Transform[] dots = new Transform[0];
        private readonly Vector2[] dotPositions = new Vector2[UiLayout.ConnectorDots];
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

            TopBar = new TopBarView(root, sprites, config);
            bottomBand = sprites.MakeSquare(page, "BottomBand", config.TopBarColor, Vector2.one, UiLayout.Sorting.Band);
            var barButtonOrder = UiLayout.Sorting.BarContent - UiLayout.DialogLayer.ButtonShadow;
            playButton = new UiButton(page, "Play", sprites, config, UiLayout.PlayButtonSize, UiLayout.PlayFontSize, barButtonOrder, false);
            if (hasDevButton)
            {
                devButton = new UiButton(page, "Dev", sprites, config, UiLayout.DevButtonSize, UiLayout.ButtonFontSize, barButtonOrder, true);
                devButton.SetLabel(DevLabel);
            }

            var dailySize = config.DailyButtonSize;
            dailyButton = new UiButton(page, "Daily", sprites, config, new Vector2(dailySize, dailySize), UiLayout.ButtonFontSize, barButtonOrder,
                true, dailySize / 2f);
            dailyButton.SetLabel(string.Empty);
            var icon = sprites.MakeSprite(dailyButton.Root, "Gift", sprites.Icons.Gift, Color.white, barButtonOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, dailySize * DailyIconFraction);
            dailyBadge = sprites.MakeSprite(dailyButton.Root, "Badge", sprites.Circle, config.HeartColor, barButtonOrder + UiLayout.DialogLayer.Text);
            dailyBadge.transform.localScale = new Vector3(config.DailyBadgeSize, config.DailyBadgeSize, 1f);
            dailyBadge.transform.localPosition = new Vector2(dailySize * DailyBadgeOffsetFraction, dailySize * DailyBadgeOffsetFraction);
            dailyButton.SetVisible(false);
            Medallions = new EventMedallionsView(page, sprites, config, barButtonOrder);

            buttons = new[] { playButton, TopBar.Plus, TopBar.CoinPlus, TopBar.Settings, devButton, dailyButton, Medallions.Streak, Medallions.Pass };
            topBarButtons = new[] { TopBar.Plus, TopBar.CoinPlus, TopBar.Settings };
            SetPresenter(mapPresenter);
        }

        /// <summary>Whether the current marker's move after a win is still running (map arrivals wait for it, Module 36).</summary>
        public bool IsMarkerMoving => opening.IsMarkerMoving && markerElapsed < config.MarkerMoveSeconds;

        /// <summary>The event medallions (Module 37).</summary>
        public EventMedallionsView Medallions { get; }

        /// <summary>Test hook: whether the daily button shows.</summary>
        internal bool IsDailyButtonShown => dailyButton.IsVisible;

        /// <summary>Shows the daily button from the unlock level, with its dot while today's reward waits (Module 36).</summary>
        public void SetDaily(bool isVisible, bool hasBadge)
        {
            dailyButton.SetVisible(isVisible);
            if (dailyBadge.gameObject.activeSelf != hasBadge)
            {
                dailyBadge.gameObject.SetActive(hasBadge);
            }
        }

        /// <summary>World centre of the daily button (where the calendar's coin burst would start if opened from it).</summary>
        public Vector2 DailyButtonCenter => dailyButton.Root.position;

        /// <summary>Shows or hides the map page (the path, Play and their buttons); the top bar stays (Module 36).</summary>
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

        /// <summary>Test hook (Module 39): the pad colour of <paramref name="level"/>'s node.</summary>
        internal Color NodePadColor(int level) => nodes[level - 1].PadColor;

        /// <summary>Test hook (Module 39): whether <paramref name="level"/>'s node shows the current ring.</summary>
        internal bool IsNodeRingShown(int level) => nodes[level - 1].IsRingShown;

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
            var bandRect = layout.BottomBand;
            bottomBand.transform.localPosition = bandRect.center;
            bottomBand.transform.localScale = new Vector3(bandRect.width, bandRect.height, 1f);
            playButton.SetLocalPosition(layout.PlayButton);
            devButton?.SetLocalPosition(layout.DevButton(config.DailyButtonSize));
            dailyButton.SetLocalPosition(layout.DailyButton(config.DailyButtonSize));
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
            playButton.SetLabel(presenter.PlayLabel);
            for (var i = 0; i < nodes.Length; i++)
            {
                Draw(nodes[i], presenter.NodeOf(i + 1));
            }

            PlaceDots();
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

                return tapped == playButton ? MapAction.Play : tapped == devButton ? MapAction.Dev : MapAction.AddHearts;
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
            playButton.Animate(deltaSeconds);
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
                    // The move is over: the node it left is back to normal size, so only the current node counts as
                    // enlarged and the dots of its gaps are placed again (existing objects moved, nothing created).
                    opening = new MapOpening(opening.MarkerTo, opening.MarkerTo, opening.MarkerTo);
                    PlaceDots();
                }
            }
            else
            {
                scroll.Advance(deltaSeconds);
            }

            PlaceContent();
            ScaleNodes();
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

            var local = content.InverseTransformPoint(new Vector3(worldPoint.x, worldPoint.y, 0f));
            var index = Mathf.RoundToInt(local.y / config.MapNodeSpacing);
            if (index < 0 || index >= nodes.Length)
            {
                return 0;
            }

            var center = NodeCenter(index);
            var half = UiLayout.NodeSize * nodes[index].Scale / 2f;
            return Mathf.Abs(local.x - center.x) <= half && Mathf.Abs(local.y - center.y) <= half ? index + 1 : 0;
        }

        // Level 1 at the bottom; the path swings left and right around the centre line.
        private Vector2 NodeCenter(int index) => MapPath.NodeCenter(index, config.MapNodeSpacing);

        // Built once with the map; placed by PlaceDots whenever the map opens.
        private void BuildNodes(int count)
        {
            for (var i = content.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            }

            nodes = new Node[count];
            dots = new Transform[Math.Max(0, count - 1) * UiLayout.ConnectorDots];
            for (var i = 0; i < count; i++)
            {
                nodes[i] = new Node(content, sprites, config, i + 1, NodeCenter(i), presenter.NodeOf(i + 1).Tier);
            }

            for (var i = 0; i < dots.Length; i++)
            {
                var renderer = sprites.MakeSprite(content, "Dot" + i, sprites.Circle, config.ConnectorColor, UiLayout.Sorting.Connector);
                renderer.transform.localScale = new Vector3(UiLayout.ConnectorDotSize, UiLayout.ConnectorDotSize, 1f);
                dots[i] = renderer.transform;
            }
        }

        // Every gap's dots sit between the two pads, clear of each: the current node and the node the marker leaves
        // count at their largest pulsing size, the others at their normal size; a gap too short holds none.
        private void PlaceDots()
        {
            var largeHalf = MapNodeStyle.RingSide(UiLayout.NodeSize, config.NodeRingWidth) * config.CurrentNodeScale * config.CurrentPulseScale / 2f;
            var normalHalf = UiLayout.NodeSize / 2f;
            for (var gap = 0; gap + 1 < nodes.Length; gap++)
            {
                var from = nodes[gap];
                var to = nodes[gap + 1];
                var fromHalf = IsLarge(from) ? largeHalf : normalHalf;
                var toHalf = IsLarge(to) ? largeHalf : normalHalf;
                var placed = MapPath.ConnectorDots(NodeCenter(gap), NodeCenter(gap + 1), fromHalf, toHalf, UiLayout.ConnectorDotSize, dotPositions);
                for (var i = 0; i < UiLayout.ConnectorDots; i++)
                {
                    var dot = dots[gap * UiLayout.ConnectorDots + i];
                    var isShown = i < placed;
                    if (dot.gameObject.activeSelf != isShown)
                    {
                        dot.gameObject.SetActive(isShown);
                    }

                    if (isShown)
                    {
                        dot.localPosition = dotPositions[i];
                    }
                }
            }
        }

        private bool IsLarge(Node node) => node.State == MapNodeState.Current || (opening.IsMarkerMoving && node.Level == opening.MarkerFrom);

        private void Draw(Node node, MapNode model) => node.Show(model.State, model.Tier);

        // One node's renderers; built once.
        private sealed class Node
        {
            private readonly UiConfig config;
            private readonly Transform root;
            private readonly SpriteRenderer pad;
            private readonly SpriteRenderer ring;
            private readonly SpriteRenderer check;
            private readonly TextMeshPro number;

            public Node(Transform parent, SpriteLibrary sprites, UiConfig config, int level, Vector2 center, DifficultyTier tier)
            {
                this.config = config;
                Level = level;
                root = new GameObject("Node" + level).transform;
                root.SetParent(parent, false);
                root.localPosition = center;

                // Module 39: the current node's ring, a rounded square just larger than the pad, behind it.
                ring = sprites.MakeRounded(root, "Ring", config.NodeRingColor, UiLayout.Sorting.Connector);
                var ringSide = MapNodeStyle.RingSide(UiLayout.NodeSize, config.NodeRingWidth);
                SpriteLibrary.SetRoundedRect(ring, new Vector2(ringSide, ringSide), UiLayout.ButtonCornerRadius + config.NodeRingWidth);
                ring.gameObject.SetActive(false);

                pad = sprites.MakeSprite(root, "Pad", sprites.Art.Slot, config.TintOf(tier), UiLayout.Sorting.Node);
                pad.transform.localScale = SpriteLibrary.FitScale(pad.sprite, UiLayout.NodeSize, UiLayout.NodeSize);
                check = sprites.MakeSprite(root, "Check", sprites.CheckIcon, config.CheckColor, UiLayout.Sorting.NodeIcon);
                check.transform.localScale = SpriteLibrary.FitInside(check.sprite, UiLayout.NodeCheckSize);
                number = sprites.MakeNumberText(root, "Number", UiLayout.NodeFontSize, UiLayout.Sorting.NodeText);
                number.SetText(level.ToString(System.Globalization.CultureInfo.InvariantCulture));

                var text = MapPresenter.TierLabel(tier);
                if (text.Length > 0)
                {
                    var label = sprites.MakeUiText(root, "TierLabel", UiLayout.NodeLabelFontSize, UiLayout.Sorting.NodeText);
                    label.transform.localPosition = new Vector2(0f, -UiLayout.NodeLabelDrop);
                    label.color = MapNodeStyle.LabelColor(config.TintOf(tier));
                    label.SetText(text);
                }
            }

            public int Level { get; }

            public MapNodeState State { get; private set; } = (MapNodeState)(-1);

            public float Scale { get; private set; } = 1f;

            public void Show(MapNodeState state, DifficultyTier tier)
            {
                if (state == State)
                {
                    return;
                }

                State = state;
                pad.color = MapNodeStyle.PadColor(state, config.TintOf(tier), config.NodeWonColor, config.NodeLockedColor);
                SetActive(ring.gameObject, MapNodeStyle.HasRing(state));
                SetActive(check.gameObject, MapNodeStyle.HasCheck(state));
                SetActive(number.gameObject, MapNodeStyle.IsNumberShown(state));
                number.alpha = MapNodeStyle.NumberAlpha(state, config.LockedNodeDim);
            }

            /// <summary>Test hook (Module 39): the pad's colour now.</summary>
            public Color PadColor => pad.color;

            /// <summary>Test hook (Module 39): whether the ring shows.</summary>
            public bool IsRingShown => ring.gameObject.activeSelf;

            public void SetScale(float scale)
            {
                if (scale == Scale)
                {
                    return;
                }

                Scale = scale;
                root.localScale = new Vector3(scale, scale, 1f);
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
