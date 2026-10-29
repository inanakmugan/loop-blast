using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Snake (D44): an inset square per path Cell in the Snake's
    /// Color, joined by a connector between each pair of consecutive Cells so the
    /// body reads as one band through its bends, a darker nest block on the last
    /// Cell and a marker on the current head. The length always comes from the
    /// simulation (start, restart, SnakeRetracted); the view hides the freed Cell
    /// and only lerps the head marker to the next Cell of the path. No hit
    /// number is shown (Module 17 plan answer).
    /// </summary>
    public sealed class SnakeView
    {
        private readonly Transform root;
        private readonly List<SpriteRenderer> segments = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> links = new List<SpriteRenderer>();
        private readonly List<Vector2> centres = new List<Vector2>();
        private readonly SpriteRenderer nest;
        private readonly SpriteRenderer head;
        private int headIndex;
        private Vector2 headFrom;
        private float retractElapsed;

        /// <summary>Creates an inactive Snake view under <paramref name="parent"/>.</summary>
        public SnakeView(Transform parent)
        {
            root = new GameObject("Snake").transform;
            root.SetParent(parent, false);
            nest = SpriteLibrary.MakeSquare(root, "Nest", Color.white, Vector2.one, Layout.Sorting.SnakeNest);
            head = SpriteLibrary.MakeSquare(root, "Head", Layout.SnakeHeadMarkColor, Vector2.one, Layout.Sorting.SnakeHead);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the Snake is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Shows the Snake along <paramref name="path"/> (Cell centres, head
        /// first) with only its last <paramref name="length"/> Cells, in
        /// <paramref name="color"/>. No lerp is running afterwards.
        /// </summary>
        public void Show(IReadOnlyList<Vector2> path, int length, float cellSize, Color color)
        {
            centres.Clear();
            for (var i = 0; i < path.Count; i++)
            {
                centres.Add(path[i]);
            }

            while (segments.Count < path.Count)
            {
                segments.Add(SpriteLibrary.MakeSquare(root, "Segment", Color.white, Vector2.one, Layout.Sorting.Board));
            }

            while (links.Count < path.Count)
            {
                links.Add(SpriteLibrary.MakeSquare(root, "Link", Color.white, Vector2.one, Layout.Sorting.Board));
            }

            headIndex = path.Count - length;
            var inset = cellSize * Layout.CubeCellFraction;
            for (var i = 0; i < segments.Count; i++)
            {
                var isShown = i < path.Count && i >= headIndex;
                var segment = segments[i];
                segment.gameObject.SetActive(isShown);
                if (isShown)
                {
                    segment.color = color;
                    segment.transform.localPosition = path[i];
                    segment.transform.localScale = new Vector3(inset, inset, 1f);
                }
            }

            // Link i joins Cell i to Cell i + 1, a cell long, so it bridges the inset gap between them.
            for (var i = 0; i < links.Count; i++)
            {
                var isShown = i + 1 < path.Count && i >= headIndex;
                var link = links[i];
                link.gameObject.SetActive(isShown);
                if (isShown)
                {
                    var from = path[i];
                    var to = path[i + 1];
                    var isHorizontal = Mathf.Abs(to.x - from.x) > Mathf.Abs(to.y - from.y);
                    link.color = color;
                    link.transform.localPosition = (from + to) * 0.5f;
                    link.transform.localScale = isHorizontal ? new Vector3(cellSize, inset, 1f) : new Vector3(inset, cellSize, 1f);
                }
            }

            nest.color = new Color(color.r * Layout.SnakeNestDarken, color.g * Layout.SnakeNestDarken, color.b * Layout.SnakeNestDarken, color.a);
            nest.transform.localPosition = path[path.Count - 1];
            nest.transform.localScale = new Vector3(inset, inset, 1f);
            var mark = cellSize * Layout.SnakeHeadMarkFraction;
            head.transform.localScale = new Vector3(mark, mark, 1f);
            head.transform.localPosition = path[headIndex];
            retractElapsed = Layout.SnakeRetractSeconds;
            root.gameObject.SetActive(true);
        }

        /// <summary>
        /// The Snake now has <paramref name="newLength"/> Cells (SnakeRetracted):
        /// every Cell before the new head hides, and the head marker starts
        /// moving from where it is to the new head along the path.
        /// </summary>
        public void Retract(int newLength)
        {
            var newHead = centres.Count - newLength;
            if (!IsShown || newHead <= headIndex || newHead >= centres.Count)
            {
                return;
            }

            for (var i = headIndex; i < newHead; i++)
            {
                segments[i].gameObject.SetActive(false);
                links[i].gameObject.SetActive(false);
            }

            headFrom = head.transform.localPosition;
            headIndex = newHead;
            retractElapsed = 0f;
        }

        /// <summary>Advances the head marker's lerp by <paramref name="deltaSeconds"/>.</summary>
        public void Animate(float deltaSeconds)
        {
            if (!IsShown || retractElapsed >= Layout.SnakeRetractSeconds)
            {
                return;
            }

            retractElapsed += deltaSeconds;
            var t = Mathf.Clamp01(retractElapsed / Layout.SnakeRetractSeconds);
            head.transform.localPosition = Vector2.Lerp(headFrom, centres[headIndex], t);
        }

        /// <summary>Hides the Snake; it stays in the pool.</summary>
        public void Hide() => root.gameObject.SetActive(false);
    }
}
