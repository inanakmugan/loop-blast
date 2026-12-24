using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Snake (D44, D49): the body is one textured strip along the
    /// path (<see cref="SnakeStrip"/>) from under the head's back edge to the
    /// nest, tinted per vertex, its corners bending the body texture inside
    /// their Cell; the neckless head sprite, <see cref="Layout.SnakeHeadLengthCells"/>
    /// long, sits on the head with its snout at the head Cell's far edge, turned
    /// to the strip's tangent there, its faded back edge over the strip; the nest
    /// sprite, in the same Colour, sits under the body with its opening toward it and its measured
    /// hole on the last Cell's centre, where the body ends after darkening into the hole. Head, nest
    /// and body cast soft drop shadows. The strips are meshes and draw with the tinted mesh material, the sprites with
    /// the tinted sprite material (Module 54).
    /// The length always comes from the simulation (start, restart,
    /// SnakeRetracted); the head then moves along the path over
    /// EffectsConfig.SnakeRetractSeconds, easing out, and the strip is rebuilt only
    /// while it moves. No hit number is shown (Module 17 plan answer).
    /// </summary>
    public sealed class SnakeView
    {
        private readonly Transform root;
        private readonly SnakeStrip strip = new SnakeStrip(Layout.SnakeArcSteps);
        private readonly Mesh mesh;
        private readonly Mesh shadowMesh;
        private readonly MeshRenderer bodyRenderer;
        private readonly MeshRenderer shadowRenderer;
        private readonly SpriteRenderer head;
        private readonly SpriteRenderer nest;
        private readonly SpriteRenderer headShadow;
        private readonly SpriteRenderer nestShadow;
        private readonly List<Color32> shadowColors = new List<Color32>();
        private Color32 openingColor;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();
        private readonly List<Color32> colors = new List<Color32>();
        private int cellCount;
        private int headIndex;
        private float cellSize;
        private float headLength;

        // The head as drawn (Module 28): headLength, or longer when SnakeMarkMinWorldSize wins.
        private float drawnHeadLength;
        private float headDistance;
        private float fromDistance;
        private float toDistance;
        private float retractElapsed;
        private Color32 color;
        private readonly ProgressTween punch;
        private readonly EffectsConfig config;
        private readonly SpriteLibrary sprites;
        private Transform punched;
        private Vector3 punchedScale;
        private Vector3 headScale;
        private Vector3 nestScale;
        private float punchAmount;

        /// <summary>Creates an inactive Snake view under <paramref name="parent"/>; its hit squash carries <paramref name="levelId"/>.</summary>
        public SnakeView(Transform parent, EffectsConfig config, object levelId, SpriteLibrary sprites)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            punch = new ProgressTween(levelId, ApplyPunch, null);
            root = new GameObject("Snake").transform;
            root.SetParent(parent, false);
            mesh = SpriteLibrary.MakeMesh(root, "Body", sprites.SnakeMaterial, Layout.Sorting.SnakeBody, out bodyRenderer);

            // The body's shadow: the same strip in black at a softer alpha, offset like every shadow.
            shadowMesh = SpriteLibrary.MakeMesh(root, "BodyShadow", sprites.SnakeShadowMaterial, Layout.Sorting.BoardShadow, out shadowRenderer);
            shadowRenderer.transform.localPosition = Layout.ShadowOffset;
            nest = sprites.MakeTinted(root, "Nest", sprites.Art.SnakeNest, Color.white, Layout.Sorting.SnakeNest);
            nestShadow = sprites.MakeShadow(nest, Layout.Sorting.BoardShadow);
            head = sprites.MakeTinted(root, "Head", sprites.Art.SnakeHead, Color.white, Layout.Sorting.SnakeHead);
            headShadow = sprites.MakeShadow(head, Layout.Sorting.BoardShadow);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the Snake is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Moves every part to other sorting orders, keeping the Board's stacking: shadows, then the nest, the body
        /// strip and the head (Module 35: the Snake card draws the game's Snake inside a dialog).
        /// </summary>
        public void SetSortingOrders(int shadowOrder, int nestOrder, int bodyOrder, int headOrder)
        {
            shadowRenderer.sortingOrder = shadowOrder;
            nestShadow.sortingOrder = shadowOrder;
            headShadow.sortingOrder = shadowOrder;
            nest.sortingOrder = nestOrder;
            bodyRenderer.sortingOrder = bodyOrder;
            head.sortingOrder = headOrder;
        }

        /// <summary>
        /// Shows the Snake along <paramref name="path"/> (Cell centres, head
        /// first) with only its last <paramref name="length"/> Cells, in
        /// <paramref name="snakeColor"/>. No head movement is running afterwards.
        /// </summary>
        public void Show(IReadOnlyList<Vector2> path, int length, float cellSize, Color snakeColor)
        {
            // Before the head and nest are sized, so the stop cannot write an old scale back over the new one.
            StopPunch();
            this.cellSize = cellSize;
            cellCount = path.Count;
            // Mesh colours are not converted to linear like SpriteRenderer.color, so the strip gets them converted here.
            var isLinear = ViewColor.IsLinear;
            color = ViewColor.ForVertex(snakeColor, isLinear);
            openingColor = ViewColor.ForVertex(Layout.OpeningColor, isLinear);
            strip.SetPath(path, cellSize);
            headIndex = cellCount - length;
            headDistance = strip.CellDistance(headIndex);
            retractElapsed = config.SnakeRetractSeconds;

            // The nest's opening (its left side) faces the Cell before it, and its measured hole sits exactly on
            // the last Cell's centre, where the body's centreline ends.
            var nestPoint = strip.PointAt(strip.Length, out var nestTangent);
            // Module 28: the nest and head never shrink below SnakeMarkMinWorldSize; the body stays on its Cells.
            var nestSize = ElementMarks.IconSize(cellSize, Layout.TrimmedFillFraction, config.SnakeMarkMinWorldSize);
            var nestRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(nestTangent.y, nestTangent.x) * Mathf.Rad2Deg);
            var hole = sprites.Art.SnakeNestHoleCenter;
            var holeOffset = (Vector2)(nestRotation * new Vector2((hole.x - 0.5f) * nestSize, (0.5f - hole.y) * nestSize));
            nest.transform.localPosition = nestPoint - holeOffset;
            nest.transform.localRotation = nestRotation;
            nest.transform.localScale = SpriteLibrary.FitScale(nest.sprite, nestSize, nestSize);
            SpriteLibrary.SyncShadow(nestShadow, nest);
            nest.color = snakeColor;

            // The neckless head: its back edge as thick as the body, its length scaled on its own to SnakeHeadLengthCells.
            // Below the floor it grows uniformly, its snout kept at the head Cell's far edge, so it overlaps the body behind.
            var headHeight = cellSize * Layout.SnakeBodyThickness / sprites.Art.SnakeHeadBackFraction;
            headLength = cellSize * Layout.SnakeHeadLengthCells;
            drawnHeadLength = ElementMarks.IconSize(cellSize, Layout.SnakeHeadLengthCells, config.SnakeMarkMinWorldSize);
            var grow = drawnHeadLength / headLength;
            head.transform.localScale = SpriteLibrary.FitScale(head.sprite, drawnHeadLength, headHeight * grow);
            head.color = snakeColor;
            headScale = head.transform.localScale;
            nestScale = nest.transform.localScale;

            root.gameObject.SetActive(true);
            ShowHeadUnlessOnlyNest();
            Rebuild();
        }

        /// <summary>
        /// The Snake now has <paramref name="newLength"/> Cells (SnakeRetracted):
        /// the head starts moving from where it is to the new head Cell along the
        /// path, and the strip shortens behind it.
        /// </summary>
        public void Retract(int newLength)
        {
            var newHead = cellCount - newLength;
            if (!IsShown || newHead <= headIndex || newHead >= cellCount)
            {
                return;
            }

            fromDistance = headDistance;
            toDistance = strip.CellDistance(newHead);
            headIndex = newHead;
            ShowHeadUnlessOnlyNest();
            retractElapsed = 0f;
        }

        /// <summary>Advances the head's movement by <paramref name="deltaSeconds"/>, easing out (Module 22), rebuilding the strip while it moves.</summary>
        public void Animate(float deltaSeconds)
        {
            if (!IsShown || retractElapsed >= config.SnakeRetractSeconds)
            {
                return;
            }

            retractElapsed += deltaSeconds;
            var t = EffectCurves.EaseOut(retractElapsed / config.SnakeRetractSeconds);
            headDistance = Mathf.Lerp(fromDistance, toDistance, t);
            Rebuild();
        }

        /// <summary>
        /// A hit landed (Module 22): the head (or the nest, once only the nest is
        /// left) swells by <paramref name="amount"/> and back over <paramref name="seconds"/>;
        /// the body strip, which follows every Cell of the path, stays as it is.
        /// Nothing for a hidden Snake.
        /// </summary>
        public void Punch(float amount, float seconds)
        {
            if (!IsShown)
            {
                return;
            }

            StopPunch();
            punchAmount = amount;
            punched = head.gameObject.activeSelf ? head.transform : nest.transform;
            punchedScale = punched == head.transform ? headScale : nestScale;
            punch.Start(seconds);
        }

        /// <summary>Hides the Snake; it stays in the pool, and a running squash stops.</summary>
        public void Hide()
        {
            StopPunch();
            root.gameObject.SetActive(false);
        }

        private void ApplyPunch()
        {
            if (punched != null)
            {
                punched.localScale = punchedScale * EffectCurves.Punch(punch.Elapsed, punch.Seconds, punchAmount);
            }
        }

        private void StopPunch()
        {
            punch.Stop();
            if (punched != null)
            {
                punched.localScale = punchedScale;
                punched = null;
            }
        }

        // The head sprite on the head, turned to the strip's tangent there so it continues the body, and the
        // strip from under the head's faded back edge to the nest, so no body shows anywhere else under the head.
        private void Rebuild()
        {
            var thickness = cellSize * Layout.SnakeBodyThickness;
            var texture = sprites.Art.SnakeBody;
            var tileLength = thickness * texture.width / texture.height;
            var behindHead = headLength - cellSize * 0.5f - cellSize * Layout.SnakeHeadBlendCells;
            var start = headDistance + Mathf.Max(0f, behindHead);
            strip.Build(start, thickness, tileLength, vertices, uvs, triangles, cellSize * Layout.SnakeTaperCells, Layout.SnakeTaperMinFraction);

            // The last stretch darkens toward the hole, so the body looks like it comes out of the nest.
            var fadeLength = cellSize * Layout.SnakeEnterFadeCells;
            var shadow = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(Layout.SnakeShadowAlpha * 255f));
            colors.Clear();
            shadowColors.Clear();
            for (var i = 0; i < vertices.Count; i++)
            {
                var toNest = strip.Length - (start + uvs[i].x * tileLength);
                var t = fadeLength > 0f ? Mathf.Clamp01(1f - toNest / fadeLength) : 0f;
                colors.Add(Color32.Lerp(color, openingColor, t));
                shadowColors.Add(shadow);
            }

            Fill(mesh, colors);
            Fill(shadowMesh, shadowColors);

            var point = strip.PointAt(headDistance, out var tangent);
            var facing = -tangent;
            head.transform.localPosition = point + facing * (cellSize * 0.5f - drawnHeadLength * 0.5f);
            head.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg);
            SpriteLibrary.SyncShadow(headShadow, head);
        }

        // With only the nest left there is no head to show: the nest stands alone until its last hit removes it.
        private void ShowHeadUnlessOnlyNest()
        {
            var isShown = headIndex < cellCount - 1;
            if (head.gameObject.activeSelf != isShown)
            {
                head.gameObject.SetActive(isShown);
            }
        }

        private void Fill(Mesh target, List<Color32> vertexColors)
        {
            target.Clear();
            target.SetVertices(vertices);
            target.SetUVs(0, uvs);
            target.SetColors(vertexColors);
            target.SetTriangles(triangles, 0);
        }
    }
}
