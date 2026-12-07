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

        /// <summary>A node or the Play button was tapped; <see cref="MapView.TappedLevel"/> is its level.</summary>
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
        PixelPass,

        /// <summary>The player's avatar at the top bar's left (Module 47): open the Profile dialog.</summary>
        Profile
    }

    /// <summary>
    /// The map screen (Module 31): the top bar, a vertical path with one node
    /// per campaign level and, in development builds, a Dev button. Every node is built once when the map is created and only changes
    /// its image or scale afterwards; scrolling moves one content transform, so a
    /// 50-level path creates nothing while it runs. A won node shows a check, the
    /// current one is larger and pulsing, locked ones show their number dimmed
    /// (<see cref="MapNodeStyle"/>); Hard and Very Hard nodes keep their tier colour
    /// in every state and show their label on a plate; a curved path joins the
    /// nodes and fades out at both edges. Taps count only in the viewport. A
    /// vertical drag or the mouse wheel scrolls (with inertia); a press that did
    /// not drag is a tap.
    /// Module 36: everything but the top bar sits under one page transform that
    /// the tab switch slides and hides (the top bar stays on every tab), and a
    /// round daily rewards button with an alert badge while today's reward waits.
    /// Module 37: the event medallions in a column under the top bar on the left
    /// (<see cref="EventMedallionsView"/>, Map tab only); the Dev button on the
    /// right, under the daily rewards button.
    /// Module 43 (D78): every part is a toy kit part placed by its face. The
    /// current node has a soft glow behind it (one renderer, moved from node to
    /// node); the path is gold up to the current node and cream beyond it; the
    /// yellow Play button floats above the tab bar and does exactly what a tap on
    /// the current node does; it is hidden when every level is won. Module 48 follow-up: the current node
    /// rests just above the button, its lowest point one rest gap above the button's top (<see cref="MenuLayout.RestFocusY"/>);
    /// passed levels go below it.
    /// Module 43 second follow-up: a node is picked only inside <see cref="MenuLayout.PickBand"/>, from the Play
    /// button's top to the top fade; nodes in the faded edges show but take no tap, while a drag still scrolls from
    /// anywhere in the viewport.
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
        private readonly SpriteRenderer glow;
        private readonly UiButton playButton;
        private readonly UiButton devButton;
        private readonly UiButton dailyButton;
        private readonly GameObject dailyBadge;
        private readonly UiButton[] buttons;
        private readonly UiButton[] topBarButtons;
        private readonly UiPress press = new UiPress();
        private readonly MapScroll scroll;
        private MapPresenter presenter;
        private Node[] nodes = new Node[0];
        private Vector2[] nodeFaces = new Vector2[0];
        private float[] nodeScales = new float[0];
        private SpriteRenderer[] pathPieces = new SpriteRenderer[0];
        private MenuLayout layout;
        private float focusY;
        private float playTop;
        private bool isPlayShown;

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

            // The one glow; Open moves it under the current node, so it grows and pulses with it.
            var glowSize = new Vector2(config.NodeGlowSize, config.NodeGlowSize);
            glow = sprites.MakeToy(content, "Glow", kit.ToyGlow, glowSize, Vector2.zero, UiLayout.Sorting.NodeGlow);
            glow.color = config.NodeGlowColor;
            glow.gameObject.SetActive(false);

            playButton = UiButton.MakeToy(page, "Play", sprites, config, kit.ToyButtonYellow, config.PlayButtonSize, config.PlayButtonFontSize,
                barButtonOrder);
            playButton.SetLabel(MapPresenter.PlayLabel);
            playButton.SetVisible(false);
            if (hasDevButton)
            {
                var devSize = new Vector2(config.DevButtonDiameter, config.DevButtonDiameter);
                devButton = UiButton.MakeToy(page, "Dev", sprites, config, kit.ToyButtonRoundNavy, devSize, config.DevFontSize, barButtonOrder);
                devButton.SetLabel(DevLabel);
            }

            var dailySize = config.MedallionSize;
            dailyButton = UiButton.MakeToy(page, "Daily", sprites, config, kit.ToyButtonRoundBlue, new Vector2(dailySize, dailySize), 0f, barButtonOrder);
            var icon = sprites.MakeSprite(dailyButton.Root, "Gift", sprites.Icons.Gift, Color.white, barButtonOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, SideButtonLayout.IconSide(dailySize, config.MedallionIconFraction));
            icon.transform.localPosition = SideButtonLayout.IconCenter(dailySize, config.MedallionIconLift);
            var plate = new EventMedallionsView.PillLabel(dailyButton.Root, "DailyLabel", sprites, config,
                SideButtonLayout.NumberPill(dailySize, config.SidePillDrop), barButtonOrder + UiLayout.DialogLayer.Text);
            plate.Set(MapPresenter.DailyLabel);
            DailyPlate = plate.Plate;
            dailyBadge = new GameObject("Badge");
            dailyBadge.transform.SetParent(dailyButton.Root, false);
            dailyBadge.transform.localPosition = new Vector2(dailySize * config.DailyBadgeOffset, dailySize * config.DailyBadgeOffset);
            var badgeOrder = barButtonOrder + UiLayout.DialogLayer.Text + 2;
            DailyBadgeFace = sprites.MakeToy(dailyBadge.transform, "Face", kit.ToyBadge, new Vector2(config.DailyBadgeSize, config.DailyBadgeSize),
                Vector2.zero, badgeOrder);
            var mark = sprites.MakeDisplayText(dailyBadge.transform, "Mark", config.BadgeFontSize, badgeOrder + 1);
            mark.color = config.ButtonTextColor;
            mark.SetText(BadgeMark);
            dailyButton.SetVisible(false);
            Medallions = new EventMedallionsView(page, sprites, config, barButtonOrder);

            buttons = new[]
            {
                TopBar.Plus, TopBar.CoinPlus, TopBar.Settings, TopBar.AvatarButton, devButton, dailyButton, Medallions.Streak, Medallions.Pass, playButton
            };
            topBarButtons = new[] { TopBar.Plus, TopBar.CoinPlus, TopBar.Settings, TopBar.AvatarButton };
            SetPresenter(mapPresenter);
        }

        /// <summary>Whether the current marker's move after a win is still running (map arrivals wait for it, Module 36).</summary>
        public bool IsMarkerMoving => opening.IsMarkerMoving && markerElapsed < config.MarkerMoveSeconds;

        /// <summary>The event medallions (Module 37).</summary>
        public EventMedallionsView Medallions { get; }

        /// <summary>Test hook (Module 40): the daily button's image.</summary>
        internal Sprite DailyButtonSprite => dailyButton.FaceSprite;

        /// <summary>Test hook (Module 43): the plate under the daily button.</summary>
        internal SpriteRenderer DailyPlate { get; }

        /// <summary>Test hook (Module 43): the daily button's alert badge.</summary>
        internal SpriteRenderer DailyBadgeFace { get; }

        /// <summary>Test hook: whether the daily button shows.</summary>
        internal bool IsDailyButtonShown => dailyButton.IsVisible;

        /// <summary>Test hook (Module 43): the Play button's image.</summary>
        internal Sprite PlayButtonSprite => playButton.FaceSprite;

        /// <summary>Test hook (Module 43): whether the Play button shows.</summary>
        internal bool IsPlayButtonShown => playButton.IsVisible;

        /// <summary>Test hook (Module 43): the Play button's centre in world units.</summary>
        internal Vector2 PlayButtonWorldCenter => playButton.Root.position;

        /// <summary>Test hook (Module 43): the glow's image.</summary>
        internal Sprite GlowSprite => glow.sprite;

        /// <summary>Test hook (Module 43): the level whose node has the glow behind it, or 0.</summary>
        internal int GlowLevel
        {
            get
            {
                if (!glow.gameObject.activeSelf)
                {
                    return 0;
                }

                foreach (var node in nodes)
                {
                    if (glow.transform.parent == node.Root)
                    {
                        return node.Level;
                    }
                }

                return 0;
            }
        }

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

            if (tapped == TopBar.AvatarButton)
            {
                return MapAction.Profile;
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

        /// <summary>Test hook: the scroll position (world units from level 1 at the focus line).</summary>
        internal float ScrollPosition => scroll.Position;

        /// <summary>Test hook (Module 40): the image of <paramref name="level"/>'s node.</summary>
        internal Sprite NodeSprite(int level) => nodes[level - 1].PadSprite;

        /// <summary>Test hook (Module 40): whether <paramref name="level"/>'s node shows the check.</summary>
        internal bool IsNodeCheckShown(int level) => nodes[level - 1].IsCheckShown;

        /// <summary>Test hook (Module 40): the first path piece above <paramref name="level"/>'s node.</summary>
        internal SpriteRenderer PathPiece(int level) => pathPieces[(level - 1) * config.PathPiecesPerGap];

        /// <summary>Test hook (Module 40): the fades at the map's edges.</summary>
        internal MapEdgeFades EdgeFades { get; }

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
            var play = layout.PlayButton(config.PlayButtonSize, config.PlayButtonFaceLift);
            playButton.SetLocalPosition(play.center);
            playTop = play.yMax;
            focusY = MenuLayout.RestFocusY(playTop, config.CurrentNodeRestGap, config.CurrentNodeReachBelow(false));
            dailyButton.SetLocalPosition(layout.SideButton(true, DailySlot, config.MedallionSize, config.MedallionGap));
            devButton?.SetLocalPosition(layout.SideButton(true, DevSlot, config.MedallionSize, config.MedallionGap));
            Medallions.ApplyLayout(layout);
            scroll.SetBounds(MinScroll, MaxScroll);
            PlaceContent();
        }

        /// <summary>
        /// Redraws every node for the session's progress and opens as <paramref name="mapOpening"/> says: centred
        /// on its scroll level, with the current marker moving to the next node after a win. The glow goes behind the
        /// current node and the Play button shows only while there is one.
        /// </summary>
        public void Open(MapOpening mapOpening)
        {
            opening = mapOpening;
            press.Cancel();
            isPathPress = false;
            Transform glowParent = null;
            for (var i = 0; i < nodes.Length; i++)
            {
                var state = presenter.NodeOf(i + 1).State;
                nodes[i].Show(state);
                nodeFaces[i] = nodes[i].FaceSize;
                if (MapNodeStyle.HasGlow(state))
                {
                    glowParent = nodes[i].Root;
                }
            }

            PlaceGlow(glowParent);
            isPlayShown = presenter.TryPickCurrent(out _);
            playButton.SetVisible(isPlayShown);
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
                if (tapped == playButton)
                {
                    // Module 43 (D78): exactly a tap on the current node.
                    if (!presenter.TryPickCurrent(out var current))
                    {
                        return MapAction.None;
                    }

                    TappedLevel = current;
                    return MapAction.Node;
                }

                if (tapped == TopBar.CoinPlus)
                {
                    return MapAction.Shop;
                }

                if (tapped == TopBar.Settings)
                {
                    return MapAction.Settings;
                }

                if (tapped == TopBar.AvatarButton)
                {
                    return MapAction.Profile;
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
            playButton.Animate(deltaSeconds);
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
        }

        // Module 48 follow-up: the scroll that rests <paramref name="level"/> just above the Play button. The focus line holds a
        // node without a tier plate; a Hard or Very Hard node rests higher by what its plate adds under the face.
        private float ScrollOf(int level)
        {
            var clamped = Mathf.Clamp(level, 1, Math.Max(1, nodes.Length));
            return Mathf.Clamp((clamped - 1) * config.MapNodeSpacing - TierLift(clamped), MinScroll, MaxScroll);
        }

        // From level 1 resting on the focus line (lower when it has a tier plate) to the last level resting on it.
        private float MinScroll => nodes.Length > 0 ? Math.Min(0f, -TierLift(1)) : 0f;

        private float MaxScroll => Math.Max(0, nodes.Length - 1) * config.MapNodeSpacing;

        // How much higher than the focus line <paramref name="level"/>'s node rests: its tier plate's extra reach.
        private float TierLift(int level) => ReachBelowOf(level) - config.CurrentNodeReachBelow(false);

        /// <summary>Test hook (Module 48 follow-up): how far <paramref name="level"/>'s node reaches below its centre when current.</summary>
        internal float ReachBelowOf(int level) => config.CurrentNodeReachBelow(MapPresenter.TierLabel(presenter.NodeOf(level).Tier).Length > 0);

        /// <summary>Test hook (Module 48 follow-up): the Play button's top edge in world units.</summary>
        internal float PlayTopWorld => page.TransformPoint(new Vector3(0f, playTop, 0f)).y;

        private void PlaceContent()
        {
            var position = new Vector3(layout.Column.center.x, focusY - scroll.Position, 0f);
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
                nodeScales[i] = scale;
            }
        }

        /// <summary>Test hook (Module 43 second follow-up): where a tap may pick a node now.</summary>
        internal Rect PickBand => layout.PickBand(isPlayShown, playTop, config.EdgeFadeBottomHeight, config.EdgeFadeTopHeight);

        // Module 43 second follow-up: only inside the pick band; nodes in the faded edges show but take no tap.
        private int HitNode(Vector2 worldPoint)
        {
            if (!layout.Viewport.Contains(worldPoint))
            {
                return 0;
            }

            // The path content is only moved, never scaled or turned, so its level 1 sits at its world position.
            return MapPath.PickLevel(worldPoint, PickBand, content.position, config.MapNodeSpacing, nodeFaces, nodeScales);
        }

        // Under the node it belongs to, so it grows and pulses with it; hidden without a current node (campaign done).
        private void PlaceGlow(Transform node)
        {
            var parent = node != null ? node : content;
            if (glow.transform.parent != parent)
            {
                glow.transform.SetParent(parent, false);
            }

            if (glow.gameObject.activeSelf != (node != null))
            {
                glow.gameObject.SetActive(node != null);
            }
        }

        // Gold up to the current node, cream beyond it: the sprite is swapped, never tinted.
        private void TintPath()
        {
            var kit = sprites.Kit;
            for (var i = 0; i < pathPieces.Length; i++)
            {
                var upper = nodes[MapPath.GapOf(i, config.PathPiecesPerGap) + 1];
                var sprite = MapNodeStyle.IsPathWalked(upper.State) ? kit.ToyPathGold.Sprite : kit.ToyPathCream.Sprite;
                if (pathPieces[i].sprite != sprite)
                {
                    pathPieces[i].sprite = sprite;
                }
            }
        }

        // Level 1 at the bottom; the path swings left and right around the centre line.
        private Vector2 NodeCenter(int index) => MapPath.NodeCenter(index, config.MapNodeSpacing);

        // Built once with the map: the nodes and, behind them, the path's pieces along the curve through their centres.
        private void BuildNodes(int count)
        {
            // Off the nodes that go away; the glow stays.
            PlaceGlow(null);
            for (var i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i);
                if (child != glow.transform)
                {
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }

            nodes = new Node[count];
            nodeFaces = new Vector2[count];
            nodeScales = new float[count];
            for (var i = 0; i < count; i++)
            {
                nodes[i] = new Node(content, sprites, config, i + 1, NodeCenter(i), presenter.NodeOf(i + 1).Tier);
                nodeScales[i] = nodes[i].Scale;
            }

            var pieces = config.PathPiecesPerGap;
            var cream = sprites.Kit.ToyPathCream.Sprite;
            pathPieces = new SpriteRenderer[Math.Max(0, count - 1) * pieces];
            for (var i = 0; i < pathPieces.Length; i++)
            {
                var piece = MapPath.Piece(MapPath.GapOf(i, pieces), i % pieces, pieces, config.MapNodeSpacing, config.PathPieceOverlap);
                var renderer = sprites.MakeSprite(content, "Path", cream, Color.white, UiLayout.Sorting.Connector);
                renderer.transform.localScale = SpriteLibrary.FitScale(renderer.sprite, config.PathWidth, piece.Length);
                renderer.transform.localPosition = piece.Center;
                renderer.transform.localRotation = Quaternion.Euler(0f, 0f, piece.Degrees);
                pathPieces[i] = renderer;
            }
        }

        // One node's renderers; built once. Its root is the face's centre.
        private sealed class Node
        {
            private readonly SpriteLibrary sprites;
            private readonly UiConfig config;
            private readonly Transform root;
            private readonly SpriteRenderer pad;
            private readonly SpriteRenderer check;
            private readonly TextMeshPro number;
            private readonly DifficultyTier tier;

            public Node(Transform parent, SpriteLibrary sprites, UiConfig config, int level, Vector2 center, DifficultyTier tier)
            {
                this.sprites = sprites;
                this.config = config;
                this.tier = tier;
                Level = level;
                root = new GameObject("Node" + level).transform;
                root.SetParent(parent, false);
                root.localPosition = center;

                pad = sprites.MakeToy(root, "Pad", sprites.Kit.ToyNodeOf(MapNodeState.Locked, tier), FaceBox, Vector2.zero, UiLayout.Sorting.Node);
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
                    MakeTierLabel(text, MapNodeStyle.LabelColor(tier, config.HardLabelColor, config.VeryHardLabelColor));
                }
            }

            public int Level { get; }

            public Transform Root => root;

            public MapNodeState State { get; private set; } = (MapNodeState)(-1);

            public float Scale { get; private set; } = 1f;

            /// <summary>The node's face at scale 1, from its toy image's aspect.</summary>
            public Vector2 FaceSize { get; private set; }

            /// <summary>Test hook (Module 40): the pad's image now.</summary>
            public Sprite PadSprite => pad.sprite;

            /// <summary>Test hook (Module 40): whether the check shows.</summary>
            public bool IsCheckShown => check.gameObject.activeSelf;

            // A toy node is placed by its face's width; its height follows the image.
            private Vector2 FaceBox => new Vector2(config.NodeSize, config.NodeSize);

            public void Show(MapNodeState state)
            {
                if (state == State)
                {
                    return;
                }

                State = state;
                var part = sprites.Kit.ToyNodeOf(state, tier);
                SpriteLibrary.SetToyFace(pad, part, FaceBox, Vector2.zero);
                var face = part.Face.Rect;
                FaceSize = new Vector2(config.NodeSize, config.NodeSize * face.height / face.width);
                SetActive(check.gameObject, MapNodeStyle.HasCheck(state));
                SetActive(number.gameObject, MapNodeStyle.IsNumberShown(state));
                number.alpha = MapNodeStyle.NumberAlpha(state, config.LockedNodeDim);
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

            // "Hard" or "Very Hard" on a navy toy plate over the node's lower edge, as wide as the words need. Module 48: never
            // wider than NodeLabelMaxWidth (a longer label shrinks), so the plate stays clear of the side buttons.
            private void MakeTierLabel(string text, Color color)
            {
                var labelRoot = new GameObject("TierLabel").transform;
                labelRoot.SetParent(root, false);
                labelRoot.localPosition = new Vector3(0f, -config.NodeLabelDrop, 0f);
                var label = sprites.MakeDisplayText(labelRoot, "Label", config.NodeLabelFontSize, UiLayout.Sorting.NodeText);
                label.color = color;
                label.SetText(text);
                var textWidth = label.GetPreferredValues(text).x;
                var fontSize = KitSlice.FitFontSize(config.NodeLabelFontSize, textWidth, config.PillTextPadding, config.NodeLabelMaxWidth,
                    UiConfig.MinTextFontSize);
                if (fontSize < config.NodeLabelFontSize)
                {
                    label.fontSize = fontSize;
                    textWidth = label.GetPreferredValues(text).x;
                }

                var width = KitSlice.PillWidth(textWidth, config.PillTextPadding, config.NodeLabelMinWidth, config.NodeLabelMaxWidth);
                sprites.MakePlate(labelRoot, "Face", new Vector2(width, config.NodeLabelPillHeight), Vector2.zero, UiLayout.Sorting.NodeIcon);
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
