using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Draws the Queue from QueueState, one pooled Bot per entry (keyed by
    /// <see cref="QueueEntry.Id"/>). Normally the front row is bright, the row
    /// behind it dimmed and deeper rows hidden behind the booster bar; in Hand
    /// mode the area grows, every row is bright, entries pulse and the Queue
    /// scrolls. Hidden entries are grey "?" until revealed, link bars join
    /// linked members, Shuffle moves lerp, a refused Hand pick shakes and an
    /// entry at 0 Ammo flashes when it vanishes (D40; it shows "0", or "?" while
    /// hidden, until then). Locked entries show a padlock placeholder
    /// without Color or Ammo, never pulse, and flash once when their Lock opens.
    /// Launchability is the simulation's call.
    /// </summary>
    public sealed class QueueView
    {
        private readonly Transform root;
        private readonly List<BotView> botPool = new List<BotView>();
        private readonly List<SpriteRenderer> barPool = new List<SpriteRenderer>();
        private readonly List<(int From, int To)> bars = new List<(int, int)>();
        private Palette palette;
        private int columnCount;
        private QueueState queue;
        private bool isHandMode;
        private float scrollOffset;
        private float pulseTime;
        private int shakeEntryId = -1;
        private float shakeElapsed;

        // Per entry id.
        private Vector2[] shownPosition = new Vector2[0];
        private float[] shownAlpha = new float[0];
        private bool[] isPresent = new bool[0];
        private bool[] isShown = new bool[0];
        private bool[] isLerping = new bool[0];
        private Vector2[] lerpFrom = new Vector2[0];
        private float[] lerpElapsed = new float[0];
        private float[] flashLeft = new float[0];
        private float[] openFlashLeft = new float[0];

        /// <summary>True while the grown Hand-mode layout is showing.</summary>
        public bool IsHandMode => isHandMode;

        /// <summary>Creates an empty Queue view under <paramref name="parent"/>.</summary>
        public QueueView(Transform parent)
        {
            root = new GameObject("Queue").transform;
            root.SetParent(parent, false);
        }

        /// <summary>
        /// Assigns a pooled Bot to every Queue entry of <paramref name="level"/>,
        /// creating views only when the pool is too small. Nothing shows until
        /// <see cref="Reset"/>.
        /// </summary>
        public void Build(LevelData level)
        {
            palette = level.Palette;
            columnCount = level.Queue.ColumnCount;
            var count = level.Queue.Cells.Count;

            while (botPool.Count < count)
            {
                botPool.Add(new BotView(root, "QueueBot" + botPool.Count));
            }

            for (var i = 0; i < botPool.Count; i++)
            {
                botPool[i].Hide();
            }

            shownPosition = new Vector2[count];
            shownAlpha = new float[count];
            isPresent = new bool[count];
            isShown = new bool[count];
            isLerping = new bool[count];
            lerpFrom = new Vector2[count];
            lerpElapsed = new float[count];
            flashLeft = new float[count];
            openFlashLeft = new float[count];
        }

        /// <summary>Shows <paramref name="state"/> from scratch: normal layout, no animation in progress.</summary>
        public void Reset(QueueState state)
        {
            isHandMode = false;
            scrollOffset = 0f;
            shakeEntryId = -1;
            for (var i = 0; i < isLerping.Length; i++)
            {
                isLerping[i] = false;
                flashLeft[i] = 0f;
                openFlashLeft[i] = 0f;
            }

            Refresh(state);
        }

        /// <summary>Re-reads <paramref name="state"/> after the Queue changed: entries, link bars and scroll range.</summary>
        public void Refresh(QueueState state)
        {
            queue = state;
            bars.Clear();
            var entries = state.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (!entry.LinkId.HasValue)
                {
                    continue;
                }

                var group = state.GroupOf(entry);
                if (group[0] != entry)
                {
                    continue;
                }

                for (var k = 0; k + 1 < group.Count; k++)
                {
                    bars.Add((group[k].Id, group[k + 1].Id));
                }
            }

            while (barPool.Count < bars.Count)
            {
                barPool.Add(SpriteLibrary.MakeSquare(
                    root, "LinkBar" + barPool.Count, Layout.LinkBarColor, Vector2.one, Layout.Sorting.LinkBar));
            }

            scrollOffset = QueueScroll.Clamp(scrollOffset, MaxScroll());
            LayOut();
        }

        /// <summary>Switches between the normal and the grown Hand-mode layout; the scroll starts at the front.</summary>
        public void SetHandMode(bool isHand)
        {
            isHandMode = isHand;
            scrollOffset = 0f;
            LayOut();
        }

        /// <summary>Scrolls the Hand-mode Queue by <paramref name="delta"/> world units (positive moves rows up).</summary>
        public void Scroll(float delta)
        {
            if (!isHandMode || delta == 0f)
            {
                return;
            }

            scrollOffset = QueueScroll.Clamp(scrollOffset + delta, MaxScroll());
        }

        /// <summary>Starts the refusal shake of the entry at (column, row), if there is one.</summary>
        public void Shake(int column, int row)
        {
            var entry = queue?.EntryAt(column, row);
            if (entry != null)
            {
                shakeEntryId = entry.Id;
                shakeElapsed = 0f;
            }
        }

        /// <summary>Starts the lerp of every entry Shuffle moved, from its old cell to its new one.</summary>
        public void BeginShuffle(IReadOnlyList<ShuffleMove> moves)
        {
            for (var i = 0; i < moves.Count; i++)
            {
                var move = moves[i];
                if (move.FromColumn == move.ToColumn && move.FromRow == move.ToRow)
                {
                    continue;
                }

                isLerping[move.EntryId] = true;
                lerpElapsed[move.EntryId] = 0f;
                lerpFrom[move.EntryId] = CellCenter(move.FromColumn, move.FromRow);
            }
        }

        /// <summary>
        /// Flashes a Queue entry that vanished at 0 Ammo (ShooterRemoved), where
        /// it was last drawn, before it disappears; nothing for an entry that was
        /// off screen.
        /// </summary>
        public void FlashRemoved(int entryId)
        {
            if (entryId >= 0 && entryId < flashLeft.Length && isShown[entryId])
            {
                flashLeft[entryId] = Layout.RemovedFlashSeconds;
            }
        }

        /// <summary>LockOpened: a short flash on the entry, after which its Color and Ammo show.</summary>
        public void FlashOpened(int entryId)
        {
            if (entryId >= 0 && entryId < openFlashLeft.Length)
            {
                openFlashLeft[entryId] = Layout.LockOpenFlashSeconds;
            }
        }

        /// <summary>Where the front cell of <paramref name="column"/> is drawn now (a Key's landing point).</summary>
        public Vector2 FrontCellCenter(int column) => CellCenter(column, 0);

        /// <summary>Advances the lerps, shake, flashes and pulse by <paramref name="deltaSeconds"/> and re-lays the Queue out.</summary>
        public void Animate(float deltaSeconds)
        {
            if (queue == null)
            {
                return;
            }

            pulseTime += deltaSeconds;
            for (var i = 0; i < isLerping.Length; i++)
            {
                if (isLerping[i])
                {
                    lerpElapsed[i] += deltaSeconds;
                    isLerping[i] = lerpElapsed[i] < Layout.ShuffleLerpSeconds;
                }

                if (flashLeft[i] > 0f)
                {
                    flashLeft[i] -= deltaSeconds;
                }

                if (openFlashLeft[i] > 0f)
                {
                    openFlashLeft[i] -= deltaSeconds;
                }
            }

            if (shakeEntryId >= 0)
            {
                shakeElapsed += deltaSeconds;
                if (shakeElapsed >= Layout.RejectShakeSeconds)
                {
                    shakeEntryId = -1;
                }
            }

            LayOut();
        }

        /// <summary>
        /// The column whose front cell contains <paramref name="worldPoint"/>, or
        /// null. Only the front row is tappable outside Hand mode (MECHANICS 5).
        /// </summary>
        public int? HitTest(Vector2 worldPoint)
        {
            if (queue == null || isHandMode)
            {
                return null;
            }

            var half = Layout.QueueBotSize / 2f;
            for (var column = 0; column < columnCount; column++)
            {
                if (queue.Front(column) == null)
                {
                    continue;
                }

                var center = Layout.QueueCellCenter(column, 0, columnCount);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return column;
                }
            }

            return null;
        }

        /// <summary>In Hand mode, the visible entry under <paramref name="worldPoint"/>, or null (D29: any depth).</summary>
        public QueueEntry HitTestEntry(Vector2 worldPoint)
        {
            if (queue == null || !isHandMode)
            {
                return null;
            }

            var half = Layout.QueueBotSize / 2f;
            var entries = queue.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (!isShown[entry.Id])
                {
                    continue;
                }

                var center = Layout.HandQueueCellCenter(entry.Column, entry.Row, columnCount, scrollOffset);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return entry;
                }
            }

            return null;
        }

        private float MaxScroll()
        {
            if (queue == null)
            {
                return 0f;
            }

            var deepest = 0;
            for (var column = 0; column < queue.ColumnCount; column++)
            {
                deepest = Mathf.Max(deepest, queue.RowCount(column));
            }

            return QueueScroll.MaxOffset(deepest, Layout.QueueRowPitch, Layout.HandQueueFrontRowY - Layout.HandQueueBottomY);
        }

        private Vector2 CellCenter(int column, int row) => isHandMode
            ? Layout.HandQueueCellCenter(column, row, columnCount, scrollOffset)
            : Layout.QueueCellCenter(column, row, columnCount);

        private void LayOut()
        {
            if (queue == null)
            {
                return;
            }

            for (var i = 0; i < isPresent.Length; i++)
            {
                isPresent[i] = false;
            }

            var pulse = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * pulseTime / Layout.HandPulsePeriodSeconds);
            var outlineAlpha = Mathf.Lerp(Layout.HandOutlineMinAlpha, 1f, pulse);
            var entries = queue.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var id = entry.Id;
                isPresent[id] = true;
                var position = CellCenter(entry.Column, entry.Row);
                var isVisible = isHandMode
                    ? QueueScroll.IsVisible(position.y, Layout.HandQueueFrontRowY, Layout.HandQueueBottomY)
                    : position.y >= Layout.NormalQueueBottomY;

                if (isLerping[id])
                {
                    var t = Mathf.SmoothStep(0f, 1f, lerpElapsed[id] / Layout.ShuffleLerpSeconds);
                    position = Vector2.Lerp(lerpFrom[id], position, t);
                }

                if (id == shakeEntryId)
                {
                    var t = shakeElapsed / Layout.RejectShakeSeconds;
                    position.x += Mathf.Sin(t * Layout.RejectShakeCycles * 2f * Mathf.PI) * Layout.RejectShakeAmplitude * (1f - t);
                }

                var bot = botPool[id];
                isShown[id] = isVisible;
                if (!isVisible)
                {
                    bot.Hide();
                    continue;
                }

                var alpha = isHandMode || entry.Row == 0 ? 1f : Layout.QueueBackRowAlpha;
                shownPosition[id] = position;
                shownAlpha[id] = alpha;
                var shooter = entry.Shooter;
                bot.SetHandLayer(isHandMode);
                if (entry.IsLocked)
                {
                    bot.ShowLockedCell(position, alpha, Layout.QueueBotSize);
                }
                else
                {
                    bot.ShowQueueCell(
                        position,
                        SpriteLibrary.ParseHex(palette[shooter.Color].Hex),
                        entry.Ammo,
                        !entry.IsRevealed,
                        alpha,
                        Layout.QueueBotSize);
                }

                if (openFlashLeft[id] > 0f)
                {
                    bot.ShowFlash(Layout.LockOpenFlashColor);
                }

                // Locked entries cannot be picked (D29), so they do not pulse.
                bot.SetOutline(isHandMode && !entry.IsLocked ? outlineAlpha : 0f);
            }

            for (var id = 0; id < isPresent.Length; id++)
            {
                if (isPresent[id])
                {
                    continue;
                }

                // isShown keeps its last value for an entry that left: the
                // simulation reports a vanish (ShooterRemoved) after the launch or
                // Shuffle event that already re-laid the Queue out without it, and
                // FlashRemoved needs to know it was on screen.
                if (flashLeft[id] > 0f)
                {
                    botPool[id].SetOutline(0f);
                    botPool[id].ShowFlash(Layout.RemovedFlashColor);
                }
                else
                {
                    botPool[id].Hide();
                }
            }

            LayOutBars();
        }

        private void LayOutBars()
        {
            for (var i = 0; i < barPool.Count; i++)
            {
                var bar = barPool[i];
                if (i >= bars.Count || !isShown[bars[i].From] || !isShown[bars[i].To])
                {
                    bar.gameObject.SetActive(false);
                    continue;
                }

                var a = shownPosition[bars[i].From];
                var b = shownPosition[bars[i].To];
                var delta = b - a;
                var t = bar.transform;
                t.localPosition = (a + b) / 2f;
                t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                t.localScale = new Vector3(delta.magnitude, Layout.LinkBarThickness, 1f);
                var color = Layout.LinkBarColor;
                color.a = Mathf.Min(shownAlpha[bars[i].From], shownAlpha[bars[i].To]);
                bar.color = color;
                bar.sortingOrder = isHandMode ? Layout.Sorting.HandOutline : Layout.Sorting.LinkBar;
                bar.gameObject.SetActive(true);
            }
        }
    }
}
