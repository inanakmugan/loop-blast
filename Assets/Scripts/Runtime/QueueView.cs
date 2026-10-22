using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Draws the Queue from QueueState: unlaunched cells shifted up by their
    /// column's front index, the front row bright and rows behind dimmed, hidden
    /// cells as grey "?" until QueueState says they are revealed, and link bars
    /// between linked members. Launchability is the simulation's call; this view
    /// only reports which column's front cell was tapped.
    /// </summary>
    public sealed class QueueView
    {
        private readonly Transform root;
        private readonly List<BotView> botPool = new List<BotView>();
        private readonly List<SpriteRenderer> barPool = new List<SpriteRenderer>();
        private readonly List<QueueCell> barFrom = new List<QueueCell>();
        private readonly List<QueueCell> barTo = new List<QueueCell>();
        private IReadOnlyList<QueueCell> cells;
        private Palette palette;
        private int columnCount;
        private QueueState queue;

        /// <summary>Creates an empty Queue view under <paramref name="parent"/>.</summary>
        public QueueView(Transform parent)
        {
            root = new GameObject("Queue").transform;
            root.SetParent(parent, false);
        }

        /// <summary>
        /// Assigns a pooled Bot to every Queue cell of <paramref name="level"/> and a
        /// pooled bar to every pair of consecutive link members, creating views only
        /// when the pools are too small. Nothing shows until <see cref="Refresh"/>.
        /// </summary>
        public void Build(LevelData level)
        {
            palette = level.Palette;
            cells = level.Queue.Cells;
            columnCount = level.Queue.ColumnCount;

            while (botPool.Count < cells.Count)
            {
                botPool.Add(new BotView(root, "QueueBot" + botPool.Count));
            }

            for (var i = 0; i < botPool.Count; i++)
            {
                botPool[i].Hide();
            }

            barFrom.Clear();
            barTo.Clear();
            foreach (var link in level.Queue.Links.Values)
            {
                for (var i = 0; i + 1 < link.Count; i++)
                {
                    barFrom.Add(link[i]);
                    barTo.Add(link[i + 1]);
                }
            }

            while (barPool.Count < barFrom.Count)
            {
                barPool.Add(SpriteLibrary.MakeSquare(
                    root, "LinkBar" + barPool.Count, Layout.LinkBarColor, Vector2.one, Layout.Sorting.LinkBar));
            }

            for (var i = 0; i < barPool.Count; i++)
            {
                barPool[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Re-lays out every cell and link bar from <paramref name="state"/>.</summary>
        public void Refresh(QueueState state)
        {
            queue = state;
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var front = state.FrontIndex(cell.Column);
                if (cell.Row < front)
                {
                    botPool[i].Hide();
                    continue;
                }

                var shooter = cell.Shooter;
                botPool[i].ShowQueueCell(
                    CellCenter(cell),
                    SpriteLibrary.ParseHex(palette[shooter.Color].Hex),
                    shooter.Ammo,
                    !state.IsRevealed(cell.Column, cell.Row),
                    RowAlpha(cell),
                    Layout.QueueBotSize);
            }

            for (var i = 0; i < barFrom.Count; i++)
            {
                var bar = barPool[i];
                var from = barFrom[i];
                var to = barTo[i];
                if (from.Row < state.FrontIndex(from.Column))
                {
                    bar.gameObject.SetActive(false);
                    continue;
                }

                var a = CellCenter(from);
                var b = CellCenter(to);
                var delta = b - a;
                var t = bar.transform;
                t.localPosition = (a + b) / 2f;
                t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                t.localScale = new Vector3(delta.magnitude, Layout.LinkBarThickness, 1f);
                var color = Layout.LinkBarColor;
                color.a = Mathf.Min(RowAlpha(from), RowAlpha(to));
                bar.color = color;
                bar.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// The column whose front cell contains <paramref name="worldPoint"/>, or null.
        /// Rows behind the front are not tappable (MECHANICS section 5).
        /// </summary>
        public int? HitTest(Vector2 worldPoint)
        {
            if (queue == null)
            {
                return null;
            }

            var half = Layout.QueueBotSize / 2f;
            for (var column = 0; column < columnCount; column++)
            {
                if (!queue.Front(column).HasValue)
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

        // A cell is drawn as many rows down as it is behind its column's front.
        private Vector2 CellCenter(QueueCell cell) =>
            Layout.QueueCellCenter(cell.Column, cell.Row - queue.FrontIndex(cell.Column), columnCount);

        private float RowAlpha(QueueCell cell) =>
            queue.IsFront(cell.Column, cell.Row) ? 1f : Layout.QueueBackRowAlpha;
    }
}
