using System;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Level Select dialog (Module 50) over the map's settings panel: the blue toy panel with the purple title plate
    /// "Level Select" and the red toy close (D80), a note that free play pays and costs nothing, and every campaign level
    /// as a smaller copy of the map's toy node (<see cref="MapNodeParts"/>) in a grid of <see cref="UiConfig.LevelSelectColumns"/>
    /// columns. Every node keeps its tier's colour and shows its number; the current level has the yellow current node
    /// (on a Normal level) and the glow; a won level has the map's check beside its number. The grid scrolls like the
    /// Leaderboard (drag with inertia, the wheel, settling on whole rows), and a row is drawn only while all of it is
    /// inside the list area, so no mask is needed. A press and release on one node without a drag picks it. Everything is
    /// built once with the menu; opening only redraws the marks and moves the scroll.
    /// </summary>
    public sealed class LevelSelectDialogView : DialogView
    {
        /// <summary>No pick this frame.</summary>
        public const int NothingPicked = 0;

        /// <summary>The close button was tapped.</summary>
        public const int ClosePicked = -1;

        private readonly MapNodeParts[] nodes;
        private LevelSelectPresenter presenter;
        private readonly SpriteRenderer glow;
        private readonly MapScroll scroll;
        private readonly Rect listArea;
        private readonly float rowPitch;
        private readonly float columnPitch;
        private readonly float above;
        private readonly float below;
        private readonly float nodeScale;
        private readonly UiButton[] dialogButtons;

        // Drag state of a press that started on the list.
        private bool isListPress;
        private bool isDragging;
        private float pressY;
        private float lastPointerY;
        private float dragVelocity;
        private int pressedLevel;

        /// <summary>
        /// Creates the hidden dialog under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>, with one node
        /// per level of <paramref name="levelSelect"/>.
        /// </summary>
        public LevelSelectDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder, LevelSelectPresenter levelSelect)
            : base(parent, "LevelSelect", sprites, config, config.LevelSelectPanelSize, LevelSelectPresenter.Title, baseOrder)
        {
            presenter = levelSelect ?? throw new ArgumentNullException(nameof(levelSelect));
            Note = Line("Note", config.LevelSelectNoteY, config.DialogNoteFontSize);
            Note.SetText(LevelSelectPresenter.NoteText);

            listArea = config.LevelSelectListArea;
            rowPitch = config.LevelSelectRowPitch;
            columnPitch = config.LevelSelectColumnPitch;
            above = config.LevelSelectRowAbove;
            below = config.LevelSelectRowBelow;
            nodeScale = config.LevelSelectNodeScale;

            var list = new GameObject("Nodes").transform;
            list.SetParent(Root, false);
            var orders = MapNodeOrders.InDialog(baseOrder);
            nodes = new MapNodeParts[presenter.LevelCount];
            for (var i = 0; i < nodes.Length; i++)
            {
                var level = i + 1;
                var node = new MapNodeParts(list, sprites, config, level, Vector2.zero, presenter.NodeOf(level).Tier, orders);
                node.SetScale(nodeScale);
                node.PlaceCheck(config.LevelSelectCheckOffset, config.LevelSelectCheckSize);
                nodes[i] = node;
            }

            var glowSize = new Vector2(config.LevelSelectGlowSize, config.LevelSelectGlowSize);
            glow = sprites.MakeToy(list, "Glow", sprites.Kit.ToyGlow, glowSize, Vector2.zero, baseOrder + UiLayout.DialogLayer.Inner);
            glow.color = config.NodeGlowColor;
            glow.gameObject.SetActive(false);

            scroll = new MapScroll(0f, MaxScroll, config.MapScrollDecay);
            dialogButtons = new[] { CloseButton };
        }

        /// <summary>The note under the title.</summary>
        public TextMeshPro Note { get; }

        /// <summary>Nodes built (every campaign level).</summary>
        public int NodeCount => nodes.Length;

        /// <summary>The list area in the dialog.</summary>
        public Rect ListArea => listArea;

        /// <summary>The scroll position (0 shows the first row at the top).</summary>
        public float ScrollPosition => scroll.Position;

        /// <summary>The level whose node has the glow, or 0.</summary>
        public int GlowLevel { get; private set; }

        /// <summary>Whether <paramref name="level"/>'s node is drawn now (its whole row inside the list area).</summary>
        public bool IsNodeShown(int level) => nodes[level - 1].Root.gameObject.activeSelf;

        /// <summary>The node image of <paramref name="level"/> now.</summary>
        public Sprite NodeSprite(int level) => nodes[level - 1].PadSprite;

        /// <summary>Whether <paramref name="level"/>'s node shows the check.</summary>
        public bool IsNodeCheckShown(int level) => nodes[level - 1].IsCheckShown;

        /// <summary>Whether <paramref name="level"/>'s node shows its number.</summary>
        public bool IsNodeNumberShown(int level) => nodes[level - 1].IsNumberShown;

        /// <summary>The world centre of <paramref name="level"/>'s node (a test's tap).</summary>
        public Vector2 NodeWorldCenter(int level) => nodes[level - 1].Root.position;

        /// <summary>The close button's world centre (a test's tap).</summary>
        public Vector2 CloseWorldCenter => CloseButton.Root.position;

        private float MaxScroll => LevelSelectLayout.MaxScroll(presenter.RowCount, rowPitch, above, below, listArea.height);

        /// <summary>
        /// Draws the marks of <paramref name="levelSelect"/> (the session now; a new player's after Clear Saved Data) and
        /// scrolls so <paramref name="focusLevel"/>'s row shows (the current level when it is 0 or out of range, else
        /// level 1). Throws when the presenter has another level count than the nodes built.
        /// </summary>
        public void Refresh(LevelSelectPresenter levelSelect, int focusLevel)
        {
            if (levelSelect == null)
            {
                throw new ArgumentNullException(nameof(levelSelect));
            }

            if (levelSelect.LevelCount != nodes.Length)
            {
                throw new ArgumentException($"Level Select was built for {nodes.Length} levels, not {levelSelect.LevelCount}.", nameof(levelSelect));
            }

            presenter = levelSelect;
            Transform glowParent = null;
            GlowLevel = 0;
            for (var i = 0; i < nodes.Length; i++)
            {
                var model = presenter.NodeOf(i + 1);
                nodes[i].Show(model.ImageState, true, model.IsWon);
                if (model.IsCurrent)
                {
                    glowParent = nodes[i].Root;
                    GlowLevel = model.Level;
                }
            }

            glow.transform.SetParent(glowParent != null ? glowParent : nodes[0].Root.parent, false);
            glow.gameObject.SetActive(glowParent != null);

            var focus = focusLevel >= 1 && focusLevel <= presenter.LevelCount ? focusLevel : Math.Max(1, presenter.CurrentLevel);
            CancelList();
            scroll.SetBounds(0f, MaxScroll);
            scroll.JumpTo(LevelSelectLayout.ScrollFor(presenter.RowOf(focus), presenter.RowCount, rowPitch, above, below, listArea.height));
            PlaceRows();
        }

        /// <summary>
        /// Handles one frame of <paramref name="input"/>: <see cref="ClosePicked"/> for the close button, a level for a tap on
        /// its node, else <see cref="NothingPicked"/>. Drags that start on the list and the wheel scroll it.
        /// </summary>
        public int Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                CancelList();
                return NothingPicked;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped != null)
            {
                return ClosePicked;
            }

            if (Press.Held != null || !input.HasPointer)
            {
                CancelList();
                return NothingPicked;
            }

            var local = (Vector2)Root.InverseTransformPoint(new Vector3(input.World.x, input.World.y, 0f));
            var isOnList = listArea.Contains(local);
            if (input.Wheel != 0f && isOnList)
            {
                scroll.Move(-input.Wheel * Config.MapScrollWheelStep);
            }

            if (input.WasPressed)
            {
                if (!isOnList)
                {
                    return NothingPicked;
                }

                isListPress = true;
                isDragging = false;
                pressY = local.y;
                lastPointerY = local.y;
                dragVelocity = 0f;
                pressedLevel = HitNode(local);
                return NothingPicked;
            }

            if (!isListPress)
            {
                return NothingPicked;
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
                return NothingPicked;
            }

            isListPress = false;
            if (isDragging)
            {
                isDragging = false;
                scroll.Release(dragVelocity);
                return NothingPicked;
            }

            var level = HitNode(local);
            return level > 0 && level == pressedLevel && presenter.TryPick(level, out var picked) ? picked : NothingPicked;
        }

        /// <summary>Advances the motion, the close button's squash, the scroll's inertia and settle, and places the rows.</summary>
        public void Animate(float deltaSeconds)
        {
            AnimateDialog(deltaSeconds, dialogButtons);
            if (!IsShown || IsCovered)
            {
                return;
            }

            if (!isListPress)
            {
                scroll.Advance(deltaSeconds);
                scroll.SettleTo(rowPitch, deltaSeconds);
            }

            PlaceRows();
        }

        private void CancelList()
        {
            isListPress = false;
            isDragging = false;
            pressedLevel = 0;
        }

        // Each node at its column and row; a row is drawn only while it lies wholly inside the list area.
        private void PlaceRows()
        {
            var columns = presenter.Columns;
            for (var i = 0; i < nodes.Length; i++)
            {
                var level = i + 1;
                var y = LevelSelectLayout.RowCenterY(presenter.RowOf(level), listArea.yMax, rowPitch, above, scroll.Position);
                var x = listArea.center.x + LevelSelectLayout.ColumnX(presenter.ColumnOf(level), columns, columnPitch);
                var root = nodes[i].Root;
                var isShown = LevelSelectLayout.IsRowShown(y, listArea.yMin, listArea.yMax, above, below);
                if (root.gameObject.activeSelf != isShown)
                {
                    root.gameObject.SetActive(isShown);
                }

                if (isShown)
                {
                    root.localPosition = new Vector3(x, y, 0f);
                }
            }
        }

        // The level whose drawn node face holds a point local to the dialog, or 0.
        private int HitNode(Vector2 local)
        {
            for (var i = 0; i < nodes.Length; i++)
            {
                var node = nodes[i];
                if (!node.Root.gameObject.activeSelf)
                {
                    continue;
                }

                var half = node.FaceSize * nodeScale / 2f;
                var center = (Vector2)node.Root.localPosition;
                if (Mathf.Abs(local.x - center.x) <= half.x && Mathf.Abs(local.y - center.y) <= half.y)
                {
                    return node.Level;
                }
            }

            return 0;
        }
    }
}
