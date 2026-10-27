using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Draws the Board: one pooled <see cref="CubeView"/> per Cube, one pooled
    /// <see cref="ElementView"/> per Board Element, and a one-frame flash where a
    /// Cube is destroyed or an element is hit. It never decides what is hit; it
    /// only shows what CubeDestroyed, ElementHit and ElementRemoved name.
    /// </summary>
    public sealed class BoardRenderer
    {
        private readonly Transform root;
        private readonly List<CubeView> cubePool = new List<CubeView>();
        private readonly List<ElementView> elementPool = new List<ElementView>();
        private readonly List<KeyView> keyPool = new List<KeyView>();
        private KeyView[] keyAt = new KeyView[0];
        private IReadOnlyList<BoardElement> elements;
        private readonly Stack<SpriteRenderer> freeFlashes = new Stack<SpriteRenderer>();
        private readonly List<SpriteRenderer> activeFlashes = new List<SpriteRenderer>();
        private CubeView[,] cubeAt;
        private Palette palette;
        private Rect extent;
        private float cellSize;

        /// <summary>Creates an empty board renderer under <paramref name="parent"/>.</summary>
        public BoardRenderer(Transform parent)
        {
            root = new GameObject("Board").transform;
            root.SetParent(parent, false);
        }

        /// <summary>
        /// Sizes the board for <paramref name="level"/> and assigns a pooled
        /// CubeView to every non-empty cell, creating views only when the pool is
        /// too small. Cubes stay hidden until <see cref="ResetFrom"/>.
        /// </summary>
        public void Build(LevelData level)
        {
            var board = level.Board;
            palette = level.Palette;
            cellSize = Layout.CellSize(board.Width, board.Height);
            extent = Layout.BoardExtent(board.Width, board.Height);
            cubeAt = new CubeView[board.Width, board.Height];

            var used = 0;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board[x, y].HasValue)
                    {
                        continue;
                    }

                    if (used == cubePool.Count)
                    {
                        cubePool.Add(new CubeView(root));
                    }

                    cubeAt[x, y] = cubePool[used];
                    used++;
                }
            }

            for (var i = 0; i < cubePool.Count; i++)
            {
                cubePool[i].Hide();
            }

            elements = level.Elements;
            while (elementPool.Count < elements.Count)
            {
                elementPool.Add(new ElementView(root));
            }

            for (var i = 0; i < elementPool.Count; i++)
            {
                elementPool[i].Hide();
            }

            // Keys get their own pooled view, which can leave the Board and fly (Module 12).
            keyAt = new KeyView[elements.Count];
            var keys = 0;
            for (var i = 0; i < elements.Count; i++)
            {
                if (elements[i].Type != ElementType.Key)
                {
                    continue;
                }

                if (keys == keyPool.Count)
                {
                    keyPool.Add(new KeyView(root));
                }

                keyAt[i] = keyPool[keys];
                keys++;
            }

            for (var i = 0; i < keyPool.Count; i++)
            {
                keyPool[i].Hide();
            }
        }

        /// <summary>World centre of cell (x, y); row 0 is the top row.</summary>
        public Vector2 CellToWorld(int x, int y) =>
            new Vector2(extent.xMin + (x + 0.5f) * cellSize, extent.yMax - (y + 0.5f) * cellSize);

        /// <summary>
        /// The board cell under <paramref name="worldPoint"/>, or null outside the
        /// board. Used by the Super Shooter colour pick; whether the cell holds a
        /// Cube is the caller's question to the simulation state.
        /// </summary>
        public Coord? HitTestCell(Vector2 worldPoint)
        {
            if (cubeAt == null || !extent.Contains(worldPoint))
            {
                return null;
            }

            var x = Mathf.FloorToInt((worldPoint.x - extent.xMin) / cellSize);
            var y = Mathf.FloorToInt((extent.yMax - worldPoint.y) / cellSize);
            if (x < 0 || y < 0 || x >= cubeAt.GetLength(0) || y >= cubeAt.GetLength(1))
            {
                return null;
            }

            return new Coord(x, y);
        }

        /// <summary>Shows exactly the Cubes and elements still on <paramref name="board"/>; used at start and on restart.</summary>
        public void ResetFrom(BoardView board)
        {
            ReleaseFlashes();
            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                if (keyAt[i] != null)
                {
                    elementPool[i].Hide();
                    if (board.IsElementRemoved(i))
                    {
                        keyAt[i].Hide();
                    }
                    else
                    {
                        keyAt[i].ShowOnBoard(CellToWorld(element.X, element.Y), cellSize * Layout.KeyCellFraction);
                    }

                    continue;
                }

                if (board.IsElementRemoved(i) || !element.Color.HasValue)
                {
                    elementPool[i].Hide();
                    continue;
                }

                var center = (CellToWorld(element.X, element.Y) + CellToWorld(element.X + element.Width - 1, element.Y + element.Height - 1)) * 0.5f;
                elementPool[i].Show(
                    center, element.Width, element.Height, cellSize, SpriteLibrary.ParseHex(palette[element.Color.Value].Hex), board.ElementHitsLeft(i));
            }

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var view = cubeAt[x, y];
                    if (view == null)
                    {
                        continue;
                    }

                    var color = board[x, y];
                    if (color.HasValue)
                    {
                        view.Show(CellToWorld(x, y), cellSize * Layout.CubeCellFraction, SpriteLibrary.ParseHex(palette[color.Value].Hex));
                    }
                    else
                    {
                        view.Hide();
                    }
                }
            }
        }

        /// <summary>Hides the destroyed Cube at <paramref name="cell"/> and flashes its cell for one frame.</summary>
        /// <remarks>Element hits flash the same way through <see cref="HitElement"/>.</remarks>
        public void DestroyCube(Coord cell)
        {
            cubeAt[cell.X, cell.Y]?.Hide();
            Flash(cell);
        }

        /// <summary>
        /// Shows element <paramref name="elementId"/>'s new hit count and flashes
        /// the hit <paramref name="cell"/>; at 0 the element is hidden.
        /// </summary>
        public void HitElement(int elementId, Coord cell, int hitsLeft)
        {
            if (hitsLeft > 0)
            {
                elementPool[elementId].SetHits(hitsLeft);
            }
            else
            {
                elementPool[elementId].Hide();
            }

            Flash(cell);
        }

        /// <summary>True while element <paramref name="elementId"/> is on screen.</summary>
        public bool IsElementShown(int elementId) => elementPool[elementId].IsShown;

        /// <summary>Hides element <paramref name="elementId"/> (Super Shooter sweep).</summary>
        public void HideElement(int elementId) => elementPool[elementId].Hide();

        /// <summary>The view of Key element <paramref name="elementId"/>, or null when that element is not a Key.</summary>
        public KeyView Key(int elementId) => elementId >= 0 && elementId < keyAt.Length ? keyAt[elementId] : null;

        /// <summary>Advances every Key's bob and fade by <paramref name="deltaSeconds"/>.</summary>
        public void AnimateKeys(float deltaSeconds)
        {
            for (var i = 0; i < keyPool.Count; i++)
            {
                keyPool[i].Animate(deltaSeconds);
            }
        }

        private void Flash(Coord cell)
        {
            var flash = freeFlashes.Count > 0
                ? freeFlashes.Pop()
                : SpriteLibrary.MakeSquare(root, "Flash", Layout.FlashColor, Vector2.one, Layout.Sorting.Flash);
            var size = cellSize * Layout.FlashCellFraction;
            flash.transform.localPosition = CellToWorld(cell.X, cell.Y);
            flash.transform.localScale = new Vector3(size, size, 1f);
            flash.gameObject.SetActive(true);
            activeFlashes.Add(flash);
        }

        /// <summary>Returns last frame's flashes to the pool; call once at the start of every frame.</summary>
        public void ReleaseFlashes()
        {
            for (var i = 0; i < activeFlashes.Count; i++)
            {
                activeFlashes[i].gameObject.SetActive(false);
                freeFlashes.Push(activeFlashes[i]);
            }

            activeFlashes.Clear();
        }
    }
}
