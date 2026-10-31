using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Draws the Board: one pooled <see cref="CubeView"/> per Cube, one pooled
    /// <see cref="ElementView"/> per Board Element, and a one-frame flash where a
    /// Cube is destroyed or an element is hit, all drawn with the gameplay
    /// sprites (D49). Keys, Doors and Pipes have their own pooled views, and so
    /// do Snakes; Walls are one wall sprite per Cell. Ice is an opaque slab that
    /// hides the Cubes under it until IceBroken. A hidden Surprise Cube is the
    /// Cube tinted grey with a pooled "?" until SurpriseRevealed. It
    /// never decides what is hit; it only shows what CubeDestroyed, CubeRefilled,
    /// ElementHit, DoorRetracted, SnakeRetracted, SurpriseRevealed,
    /// IceCountChanged and IceBroken name.
    /// </summary>
    public sealed class BoardRenderer
    {
        private const string SurpriseMarkText = "?";

        private readonly Transform root;
        private readonly List<CubeView> cubePool = new List<CubeView>();
        private readonly List<ElementView> elementPool = new List<ElementView>();
        private readonly List<KeyView> keyPool = new List<KeyView>();
        private KeyView[] keyAt = new KeyView[0];
        private readonly List<DoorView> doorPool = new List<DoorView>();
        private DoorView[] doorAt = new DoorView[0];
        private readonly List<PipeView> pipePool = new List<PipeView>();
        private PipeView[] pipeAt = new PipeView[0];
        private readonly List<SnakeView> snakePool = new List<SnakeView>();
        private SnakeView[] snakeAt = new SnakeView[0];
        private readonly List<Vector2> snakePath = new List<Vector2>();
        private readonly RefillFlights flights = new RefillFlights(Layout.PipeRefillFlightSeconds);
        private readonly List<Coord> landedFlights = new List<Coord>();
        private readonly List<SpriteRenderer> flightSprites = new List<SpriteRenderer>();
        private Vector2[,] flightFrom;
        private Color[,] flightColor;
        private IReadOnlyList<BoardElement> elements;

        // Seconds left of each broken Ice Block's fade, by element id; 0 when not fading.
        private float[] iceShatterLeft = new float[0];
        private readonly Stack<SpriteRenderer> freeFlashes = new Stack<SpriteRenderer>();
        private readonly List<SpriteRenderer> activeFlashes = new List<SpriteRenderer>();
        private CubeView[,] cubeAt;
        private readonly List<TextMeshPro> markPool = new List<TextMeshPro>();
        private readonly Stack<TextMeshPro> freeMarks = new Stack<TextMeshPro>();
        private TextMeshPro[,] markAt;
        private Coord? shakeCell;
        private float shakeElapsed;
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
            markAt = new TextMeshPro[board.Width, board.Height];
            freeMarks.Clear();
            for (var i = 0; i < markPool.Count; i++)
            {
                markPool[i].gameObject.SetActive(false);
                freeMarks.Push(markPool[i]);
            }

            shakeCell = null;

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
            iceShatterLeft = new float[elements.Count];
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

            // Doors get a bar and housing view that shrinks toward the housing (Module 13).
            doorAt = new DoorView[elements.Count];
            var doors = 0;
            for (var i = 0; i < elements.Count; i++)
            {
                if (elements[i].Type != ElementType.Door)
                {
                    continue;
                }

                if (doors == doorPool.Count)
                {
                    doorPool.Add(new DoorView(root));
                }

                doorAt[i] = doorPool[doors];
                doors++;
            }

            for (var i = 0; i < doorPool.Count; i++)
            {
                doorPool[i].Hide();
            }

            // Pipes get a bordered block whose number follows CubeRefilled (Module 14).
            pipeAt = new PipeView[elements.Count];
            var pipes = 0;
            for (var i = 0; i < elements.Count; i++)
            {
                if (elements[i].Type != ElementType.Pipe)
                {
                    continue;
                }

                if (pipes == pipePool.Count)
                {
                    pipePool.Add(new PipeView(root));
                }

                pipeAt[i] = pipePool[pipes];
                pipes++;
            }

            for (var i = 0; i < pipePool.Count; i++)
            {
                pipePool[i].Hide();
            }

            // Snakes get a joined band with a nest block and a head marker (Module 17).
            snakeAt = new SnakeView[elements.Count];
            var snakes = 0;
            for (var i = 0; i < elements.Count; i++)
            {
                if (elements[i].Type != ElementType.Snake)
                {
                    continue;
                }

                if (snakes == snakePool.Count)
                {
                    snakePool.Add(new SnakeView(root));
                }

                snakeAt[i] = snakePool[snakes];
                snakes++;
            }

            for (var i = 0; i < snakePool.Count; i++)
            {
                snakePool[i].Hide();
            }

            flightFrom = new Vector2[board.Width, board.Height];
            flightColor = new Color[board.Width, board.Height];
            ClearFlights();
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
            ClearFlights();
            StopShake();
            for (var y = 0; y < markAt.GetLength(1); y++)
            {
                for (var x = 0; x < markAt.GetLength(0); x++)
                {
                    ReleaseMark(x, y);
                }
            }

            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                if (pipeAt[i] != null)
                {
                    elementPool[i].Hide();
                    if (board.IsElementRemoved(i) || element.Stages.Count == 0)
                    {
                        pipeAt[i].Hide();
                    }
                    else
                    {
                        // The current stage's Colour and the total left over all stages (D47).
                        pipeAt[i].Show(
                            ElementCenter(element), element.Width, element.Height, cellSize,
                            SpriteLibrary.ParseHex(palette[board.PipeCurrentColor(i)].Hex), board.ElementHitsLeft(i));
                    }

                    continue;
                }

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

                if (doorAt[i] != null)
                {
                    elementPool[i].Hide();
                    if (board.IsElementRemoved(i) || !element.Color.HasValue)
                    {
                        doorAt[i].Hide();
                    }
                    else
                    {
                        ShowDoor(i, board);
                    }

                    continue;
                }

                if (snakeAt[i] != null)
                {
                    elementPool[i].Hide();
                    if (board.IsElementRemoved(i) || !element.Color.HasValue)
                    {
                        snakeAt[i].Hide();
                    }
                    else
                    {
                        snakePath.Clear();
                        foreach (var cell in element.Cells)
                        {
                            snakePath.Add(CellToWorld(cell.X, cell.Y));
                        }

                        snakeAt[i].Show(snakePath, board.SnakeLength(i), cellSize, SpriteLibrary.ParseHex(palette[element.Color.Value].Hex));
                    }

                    continue;
                }

                if (element.Type == ElementType.Ice)
                {
                    // Opaque over its Cells while unbroken (D42); a restart also ends a running fade.
                    iceShatterLeft[i] = 0f;
                    if (board.IsElementRemoved(i))
                    {
                        elementPool[i].Hide();
                    }
                    else
                    {
                        elementPool[i].ShowIce(ElementCenter(element), element.Width, element.Height, cellSize, board.ElementHitsLeft(i));
                    }

                    continue;
                }

                if (element.Type == ElementType.Wall)
                {
                    // Never hit and never removed (D39).
                    elementPool[i].ShowWall(ElementCenter(element), element.Width, element.Height, cellSize);
                    continue;
                }

                if (board.IsElementRemoved(i) || !element.Color.HasValue)
                {
                    elementPool[i].Hide();
                    continue;
                }

                elementPool[i].Show(
                    ElementCenter(element), element.Width, element.Height, cellSize, SpriteLibrary.ParseHex(palette[element.Color.Value].Hex), board.ElementHitsLeft(i));
            }

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    // Cubes under unbroken Ice are not visible (D42); IceBroken shows them.
                    if (board.IsCovered(x, y))
                    {
                        cubeAt[x, y]?.Hide();
                    }
                    else
                    {
                        ShowCube(x, y, board);
                    }
                }
            }
        }

        // Shows the Cube the simulation holds at (x, y): grey with a "?" while hidden (D39), else in its Color; hides an empty Cell.
        private void ShowCube(int x, int y, BoardView board)
        {
            var view = cubeAt[x, y];
            if (view == null)
            {
                return;
            }

            var color = board[x, y];
            if (color.HasValue && board.IsHidden(x, y))
            {
                view.Show(CellToWorld(x, y), cellSize * Layout.CubeFillFraction, Layout.SurpriseColor);
                ShowMark(x, y);
            }
            else if (color.HasValue)
            {
                view.Show(CellToWorld(x, y), cellSize * Layout.CubeFillFraction, SpriteLibrary.ParseHex(palette[color.Value].Hex));
            }
            else
            {
                view.Hide();
            }
        }

        /// <summary>Shows Ice Block <paramref name="elementId"/>'s new count (IceCountChanged).</summary>
        public void SetIceCount(int elementId, int countLeft)
        {
            if (iceShatterLeft[elementId] <= 0f)
            {
                elementPool[elementId].SetHits(countLeft);
            }
        }

        /// <summary>
        /// Ice Block <paramref name="elementId"/> broke (IceBroken, D42): the Cubes
        /// under it show at once as <paramref name="board"/> holds them, and the
        /// block flashes white and fades out over <see cref="Layout.IceShatterSeconds"/>.
        /// </summary>
        public void BreakIce(int elementId, BoardView board)
        {
            foreach (var cell in elements[elementId].Cells)
            {
                ShowCube(cell.X, cell.Y, board);
            }

            var view = elementPool[elementId];
            view.ClearHits();
            view.SetBodyColor(Layout.IceShatterColor);
            iceShatterLeft[elementId] = Layout.IceShatterSeconds;
        }

        /// <summary>Advances every breaking Ice Block's fade by <paramref name="deltaSeconds"/>; a finished one hides.</summary>
        public void AnimateIce(float deltaSeconds)
        {
            for (var i = 0; i < iceShatterLeft.Length; i++)
            {
                if (iceShatterLeft[i] <= 0f)
                {
                    continue;
                }

                iceShatterLeft[i] -= deltaSeconds;
                if (iceShatterLeft[i] <= 0f)
                {
                    iceShatterLeft[i] = 0f;
                    elementPool[i].Hide();
                    continue;
                }

                var color = Layout.IceShatterColor;
                color.a = iceShatterLeft[i] / Layout.IceShatterSeconds;
                elementPool[i].SetBodyColor(color);
            }
        }

        /// <summary>
        /// Hides the destroyed Cube at <paramref name="cell"/> and flashes its cell
        /// for one frame. A refilled Cube still flying to the Cell lands first, so
        /// the hit is never shown on an empty Cell.
        /// </summary>
        /// <remarks>Element hits flash the same way through <see cref="HitElement"/>.</remarks>
        public void DestroyCube(Coord cell)
        {
            flights.Cancel(cell);
            if (shakeCell == cell)
            {
                StopShake();
            }

            ReleaseMark(cell.X, cell.Y);
            cubeAt[cell.X, cell.Y]?.Hide();
            Flash(cell);
        }

        /// <summary>
        /// A hidden Surprise Cube at <paramref name="cell"/> shows its Color for
        /// good (SurpriseRevealed, D39): the Cell flashes, the "?" goes and the
        /// Cube takes <paramref name="color"/>.
        /// </summary>
        public void RevealSurprise(Coord cell, ColorId color)
        {
            ReleaseMark(cell.X, cell.Y);
            cubeAt[cell.X, cell.Y]?.SetColor(SpriteLibrary.ParseHex(palette[color].Hex));
            Flash(cell);
        }

        /// <summary>
        /// Shakes the Cube at <paramref name="cell"/> with the reject shake (a
        /// colour pick refused on a hidden Surprise Cube); a shake already running
        /// elsewhere stops first.
        /// </summary>
        public void ShakeCube(Coord cell)
        {
            StopShake();
            if (cubeAt[cell.X, cell.Y] == null)
            {
                return;
            }

            shakeCell = cell;
            shakeElapsed = 0f;
        }

        /// <summary>Advances the refusal shake by <paramref name="deltaSeconds"/>.</summary>
        public void AnimateShake(float deltaSeconds)
        {
            if (!shakeCell.HasValue)
            {
                return;
            }

            shakeElapsed += deltaSeconds;
            if (shakeElapsed >= Layout.RejectShakeSeconds)
            {
                StopShake();
                return;
            }

            var cell = shakeCell.Value;
            var t = shakeElapsed / Layout.RejectShakeSeconds;
            var position = CellToWorld(cell.X, cell.Y);
            position.x += Mathf.Sin(t * Layout.RejectShakeCycles * 2f * Mathf.PI) * Layout.RejectShakeAmplitude * (1f - t);
            cubeAt[cell.X, cell.Y].Move(position);
            var mark = markAt[cell.X, cell.Y];
            if (mark != null)
            {
                mark.transform.localPosition = position;
            }
        }

        // Puts the shaking Cube and its mark back on their Cell.
        private void StopShake()
        {
            if (!shakeCell.HasValue)
            {
                return;
            }

            var cell = shakeCell.Value;
            shakeCell = null;
            var home = CellToWorld(cell.X, cell.Y);
            cubeAt[cell.X, cell.Y]?.Move(home);
            var mark = markAt[cell.X, cell.Y];
            if (mark != null)
            {
                mark.transform.localPosition = home;
            }
        }

        // Puts a pooled "?" on the hidden Surprise Cube at (x, y).
        private void ShowMark(int x, int y)
        {
            if (markAt[x, y] != null)
            {
                return;
            }

            TextMeshPro mark;
            if (freeMarks.Count > 0)
            {
                mark = freeMarks.Pop();
            }
            else
            {
                mark = SpriteLibrary.MakeNumberText(root, "SurpriseMark", Layout.SurpriseMarkFontSizePerUnit, Layout.Sorting.SurpriseMark);
                mark.SetText(SurpriseMarkText);
                markPool.Add(mark);
            }

            mark.transform.localPosition = CellToWorld(x, y);
            mark.transform.localScale = new Vector3(cellSize, cellSize, 1f);
            mark.gameObject.SetActive(true);
            markAt[x, y] = mark;
        }

        private void ReleaseMark(int x, int y)
        {
            var mark = markAt[x, y];
            if (mark == null)
            {
                return;
            }

            mark.gameObject.SetActive(false);
            freeMarks.Push(mark);
            markAt[x, y] = null;
        }

        /// <summary>
        /// A Pipe put the Cube at <paramref name="cell"/> back (CubeRefilled): the
        /// Pipe shows <paramref name="totalLeft"/>, or hides at 0, and a small
        /// Cube flies from the hole of that Pipe to the Cell, where the Cube
        /// shows on landing.
        /// </summary>
        public void RefillCube(Coord cell, ColorId color, int pipeElementId, int totalLeft)
        {
            var pipe = pipeAt[pipeElementId];
            if (totalLeft > 0)
            {
                pipe?.SetCapacity(totalLeft);
            }
            else
            {
                HideElement(pipeElementId);
            }

            cubeAt[cell.X, cell.Y]?.Hide();
            var pipeElement = elements[pipeElementId];
            flightFrom[cell.X, cell.Y] = ElementCenter(pipeElement) + PipeView.HoleOffset(pipeElement.Width, pipeElement.Height) * cellSize;
            flightColor[cell.X, cell.Y] = SpriteLibrary.ParseHex(palette[color].Hex);
            flights.Start(cell);
        }

        /// <summary>
        /// Pipe <paramref name="pipeElementId"/> moved to a later stage
        /// (PipeStageChanged, D47): it shows <paramref name="color"/>, with a
        /// flash when that is a new Colour, and <paramref name="totalLeft"/>.
        /// </summary>
        public void SetPipeStage(int pipeElementId, ColorId color, int totalLeft)
        {
            pipeAt[pipeElementId]?.SetStage(SpriteLibrary.ParseHex(palette[color].Hex), totalLeft);
        }

        /// <summary>
        /// Advances the refill flights and the Pipe stage flashes by
        /// <paramref name="deltaSeconds"/> and shows each Cube that landed.
        /// </summary>
        public void AnimateRefills(float deltaSeconds)
        {
            for (var i = 0; i < pipeAt.Length; i++)
            {
                pipeAt[i]?.Animate(deltaSeconds);
            }

            landedFlights.Clear();
            flights.Advance(deltaSeconds, landedFlights);
            for (var i = 0; i < landedFlights.Count; i++)
            {
                var cell = landedFlights[i];
                cubeAt[cell.X, cell.Y]?.Show(CellToWorld(cell.X, cell.Y), cellSize * Layout.CubeFillFraction, flightColor[cell.X, cell.Y]);
            }

            while (flightSprites.Count < flights.Count)
            {
                flightSprites.Add(SpriteLibrary.MakeTinted(root, "RefillFlight", SpriteLibrary.Art.Cube, Color.white, Layout.Sorting.RefillFlight));
            }

            var size = cellSize * Layout.CubeFillFraction * Layout.PipeFlightCubeScale;
            for (var i = 0; i < flightSprites.Count; i++)
            {
                var sprite = flightSprites[i];
                if (i >= flights.Count)
                {
                    sprite.gameObject.SetActive(false);
                    continue;
                }

                var cell = flights.CellAt(i);
                sprite.transform.localPosition = Vector2.Lerp(flightFrom[cell.X, cell.Y], CellToWorld(cell.X, cell.Y), flights.Progress(i));
                sprite.transform.localScale = SpriteLibrary.FitScale(sprite.sprite, size, size);
                sprite.color = flightColor[cell.X, cell.Y];
                sprite.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Shows element <paramref name="elementId"/>'s new hit count and flashes
        /// the hit <paramref name="cell"/>; at 0 the element is hidden.
        /// </summary>
        public void HitElement(int elementId, Coord cell, int hitsLeft)
        {
            var door = doorAt[elementId];
            if (hitsLeft > 0)
            {
                if (door != null)
                {
                    door.SetHits(hitsLeft);
                }
                else if (snakeAt[elementId] == null)
                {
                    // A Snake shows no number; SnakeRetracted shortens it.
                    elementPool[elementId].SetHits(hitsLeft);
                }
            }
            else
            {
                HideElement(elementId);
            }

            Flash(cell);
        }

        /// <summary>Starts Door <paramref name="elementId"/>'s bar shrinking to <paramref name="newLength"/> cells (DoorRetracted).</summary>
        public void RetractDoor(int elementId, int newLength) => doorAt[elementId]?.Retract(newLength);

        /// <summary>Advances every Door's shrink lerp by <paramref name="deltaSeconds"/>.</summary>
        public void AnimateDoors(float deltaSeconds)
        {
            for (var i = 0; i < doorPool.Count; i++)
            {
                doorPool[i].Animate(deltaSeconds);
            }
        }

        /// <summary>Hides Snake <paramref name="elementId"/>'s freed head Cell and moves its head marker on (SnakeRetracted).</summary>
        public void RetractSnake(int elementId, int newLength) => snakeAt[elementId]?.Retract(newLength);

        /// <summary>Advances every Snake's head marker lerp by <paramref name="deltaSeconds"/>.</summary>
        public void AnimateSnakes(float deltaSeconds)
        {
            for (var i = 0; i < snakePool.Count; i++)
            {
                snakePool[i].Animate(deltaSeconds);
            }
        }

        /// <summary>Hides element <paramref name="elementId"/> (its last hit or refill).</summary>
        public void HideElement(int elementId)
        {
            if (doorAt[elementId] != null)
            {
                doorAt[elementId].Hide();
            }
            else if (snakeAt[elementId] != null)
            {
                snakeAt[elementId].Hide();
            }
            else if (pipeAt[elementId] != null)
            {
                pipeAt[elementId].Hide();
            }
            else
            {
                elementPool[elementId].Hide();
            }
        }

        private Vector2 ElementCenter(BoardElement element) =>
            (CellToWorld(element.X, element.Y) + CellToWorld(element.X + element.Width - 1, element.Y + element.Height - 1)) * 0.5f;

        private void ClearFlights()
        {
            flights.Clear();
            for (var i = 0; i < flightSprites.Count; i++)
            {
                flightSprites[i].gameObject.SetActive(false);
            }
        }

        // Shows Door i at the length and hits the simulation holds now; the housing sits on its end Cell (D37).
        private void ShowDoor(int i, BoardView board)
        {
            var door = elements[i];
            var isHorizontal = door.Width > 1;
            var housingX = door.HousingAtStart ? door.X : door.X + door.Width - 1;
            var housingY = door.HousingAtStart ? door.Y : door.Y + door.Height - 1;
            // Board rows grow downward and world y upward, so a vertical Door housed at the top extends toward -y.
            var towardFarEnd = isHorizontal
                ? new Vector2(door.HousingAtStart ? 1f : -1f, 0f)
                : new Vector2(0f, door.HousingAtStart ? -1f : 1f);
            doorAt[i].Show(
                CellToWorld(housingX, housingY),
                towardFarEnd,
                board.DoorLength(i),
                cellSize,
                SpriteLibrary.ParseHex(palette[door.Color.Value].Hex),
                board.ElementHitsLeft(i));
        }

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
