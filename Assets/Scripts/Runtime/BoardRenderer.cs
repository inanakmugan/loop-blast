using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Draws the Board: one pooled <see cref="CubeView"/> per Cube, one pooled
    /// <see cref="ElementView"/> per Board Element, all drawn with the gameplay
    /// sprites (D49); hits, reveals and breaks play the Module 22 effects. Keys, Doors and Pipes have their own pooled views, and so
    /// do Snakes; Walls are one wall sprite per Cell. Ice is an opaque slab that
    /// hides the Cubes under it until IceBroken. A hidden Surprise Cube is the
    /// Cube tinted grey with a pooled "?" until SurpriseRevealed. It
    /// never decides what is hit; it only shows what CubeDestroyed, CubeRefilled,
    /// ElementHit, DoorRetracted, SnakeRetracted, SurpriseRevealed,
    /// IceCountChanged and IceBroken name.
    /// Module 22: a hit Cube stays drawn until its projectile lands
    /// (<see cref="BeginCubeHit"/>, <see cref="LandCubeHit"/>), then a pooled
    /// pop takes its place and <see cref="PendingCubeHits.IsCubeShown"/>
    /// decides what the Cell shows; an element's last hit hides it on landing
    /// too. Both delays are view-only and never longer than the flight (D52).
    /// </summary>
    public sealed class BoardRenderer
    {
        private const string SurpriseMarkText = "?";

        private readonly Transform root;
        private readonly ShotEffects effects;
        private readonly PendingCubeHits pendingHits = new PendingCubeHits();

        // Per element id: projectiles flying to it, and whether its last hit hides it when they have landed.
        private int[] elementShotsInFlight = new int[0];
        private bool[] isHiddenOnLanding = new bool[0];
        private readonly List<CubeView> cubePool = new List<CubeView>();
        private readonly List<ElementView> elementPool = new List<ElementView>();
        private readonly List<KeyView> keyPool = new List<KeyView>();
        private readonly List<HammerFlightView> hammerFlights = new List<HammerFlightView>();

        // The level's Plank element id (D56), or -1.
        private int plankId = -1;
        private KeyView[] keyAt = new KeyView[0];
        private readonly List<DoorView> doorPool = new List<DoorView>();
        private DoorView[] doorAt = new DoorView[0];
        private readonly List<PipeView> pipePool = new List<PipeView>();
        private PipeView[] pipeAt = new PipeView[0];
        private readonly List<SnakeView> snakePool = new List<SnakeView>();
        private SnakeView[] snakeAt = new SnakeView[0];
        private readonly List<Vector2> snakePath = new List<Vector2>();
        private readonly RefillFlights flights;
        private readonly List<Coord> landedFlights = new List<Coord>();
        private readonly List<SpriteRenderer> flightSprites = new List<SpriteRenderer>();
        private Vector2[,] flightFrom;
        private Color[,] flightColor;
        private IReadOnlyList<BoardElement> elements;

        // Seconds left of each broken Ice Block's fade, by element id; 0 when not fading.
        private readonly PendingRetracts pendingRetracts = new PendingRetracts();

        // Hidden Surprise Cells whose "?" waits for the middle of their flip.
        private readonly List<Coord> flippingMarks = new List<Coord>();
        private CubeView[,] cubeAt;
        private readonly List<TextMeshPro> markPool = new List<TextMeshPro>();
        private readonly Stack<TextMeshPro> freeMarks = new Stack<TextMeshPro>();
        private TextMeshPro[,] markAt;
        private Coord? shakeCell;
        private float shakeElapsed;
        private readonly SpriteLibrary sprites;

        // The level's palette as drawing colours, parsed once per level (R7).
        private IReadOnlyList<Color> colors = new Color[0];

        // R4: per Cell, whether the simulation holds a Cube there, kept from events (CubeDestroyed clears it,
        // CubeRefilled sets it) after ResetFrom; the projectile landing reads it instead of the BoardView.
        private bool[,] hasCube;
        private Rect extent;
        private float cellSize;

        // The "?" mark is drawn as on a Cell of this many world units (Module 28): SurpriseCellScale Cells, never below the floor.
        private float markSize;

        /// <summary>Creates an empty board renderer under <paramref name="parent"/> that pops Cubes through <paramref name="effects"/>.</summary>
        public BoardRenderer(Transform parent, ShotEffects effects)
        {
            this.effects = effects ?? throw new System.ArgumentNullException(nameof(effects));
            sprites = effects.Sprites;
            flights = new RefillFlights(effects.Config.PipeRefillFlightSeconds);
            root = new GameObject("Board").transform;
            root.SetParent(parent, false);
        }

        /// <summary>The size of one board Cell in world units for the current level.</summary>
        public float CellSize => cellSize;

        /// <summary>The Board's world bounds for the current level (the Super Shooter flyover's frame).</summary>
        public Rect Extent => extent;

        /// <summary>
        /// Sizes the board for <paramref name="level"/> and assigns a pooled
        /// CubeView to every non-empty cell, creating views only when the pool is
        /// too small, tinted from <paramref name="paletteColors"/> (R7). Every
        /// object the level can show is created here (R8): a refill flight
        /// sprite per possible flight and a "?" mark per Surprise Cell. Cubes
        /// stay hidden until <see cref="ResetFrom"/>.
        /// </summary>
        public void Build(LevelData level, IReadOnlyList<Color> paletteColors)
        {
            var board = level.Board;
            colors = paletteColors ?? throw new System.ArgumentNullException(nameof(paletteColors));
            hasCube = new bool[board.Width, board.Height];
            cellSize = Layout.CellSize(board.Width, board.Height);
            markSize = ElementMarks.IconSize(cellSize, effects.Config.SurpriseCellScale, effects.Config.SurpriseMinWorldSize);
            extent = Layout.BoardExtent(board.Width, board.Height);
            cubeAt = new CubeView[board.Width, board.Height];
            markAt = new TextMeshPro[board.Width, board.Height];
            freeMarks.Clear();
            while (markPool.Count < board.SurpriseCount)
            {
                var mark = sprites.MakeNumberText(root, "SurpriseMark", Layout.SurpriseMarkFontSizePerUnit, Layout.Sorting.SurpriseMark);
                mark.SetText(SurpriseMarkText);
                markPool.Add(mark);
            }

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
                        cubePool.Add(new CubeView(root, effects.LevelId, sprites));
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
            pendingRetracts.Resize(elements.Count);
            elementShotsInFlight = new int[elements.Count];
            isHiddenOnLanding = new bool[elements.Count];
            pendingHits.Resize(board.Width, board.Height);
            while (elementPool.Count < elements.Count)
            {
                elementPool.Add(new ElementView(root, effects.Config, effects.LevelId, sprites));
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
                    keyPool.Add(new KeyView(root, effects.Config, sprites));
                }

                keyAt[i] = keyPool[keys];
                keys++;
            }

            for (var i = 0; i < keyPool.Count; i++)
            {
                keyPool[i].Hide();
            }

            // One flight view per Hammer in the Queue (Module 25), so every Hammer can be in the air at once.
            plankId = -1;
            for (var i = 0; i < elements.Count; i++)
            {
                if (elements[i].Type == ElementType.Plank)
                {
                    plankId = i;
                    break;
                }
            }

            var hammers = 0;
            foreach (var cell in level.Queue.Cells)
            {
                hammers += cell.IsHammer ? 1 : 0;
            }

            while (hammerFlights.Count < hammers)
            {
                hammerFlights.Add(new HammerFlightView(root, effects.Config, sprites));
            }

            for (var i = 0; i < hammerFlights.Count; i++)
            {
                hammerFlights[i].Hide();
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
                    doorPool.Add(new DoorView(root, effects.Config, effects.LevelId, sprites));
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
                    pipePool.Add(new PipeView(root, effects.Config, effects.LevelId, sprites));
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
                    snakePool.Add(new SnakeView(root, effects.Config, effects.LevelId, sprites));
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
            var flightCount = RefillFlightPoolSize(level);
            while (flightSprites.Count < flightCount)
            {
                flightSprites.Add(sprites.MakeTinted(root, "RefillFlight", sprites.Art.Cube, Color.white, Layout.Sorting.RefillFlight));
            }

            ClearFlights();
        }

        /// <summary>
        /// Most refill flights <paramref name="level"/> can have in the air at once (R8): at most one per Cell, so
        /// no more than the Cells that start with a Cube of some Pipe stage's Colour (a Cell's Colour never
        /// changes), and no more than the Pipes' total capacity over all stages. 0 without Pipes.
        /// </summary>
        public static int RefillFlightPoolSize(LevelData level)
        {
            var capacity = 0;
            var stageColors = new HashSet<int>();
            foreach (var element in level.Elements)
            {
                if (element.Type != ElementType.Pipe)
                {
                    continue;
                }

                foreach (var stage in element.Stages)
                {
                    capacity += stage.Capacity;
                    stageColors.Add(stage.Color.Value);
                }
            }

            if (capacity == 0)
            {
                return 0;
            }

            var board = level.Board;
            var cells = 0;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var color = board[x, y];
                    if (color.HasValue && stageColors.Contains(color.Value.Value))
                    {
                        cells++;
                    }
                }
            }

            return System.Math.Min(capacity, cells);
        }

        /// <summary>Refill flight sprites built for the current level (R8: never more during play).</summary>
        public int RefillFlightSpriteCount => flightSprites.Count;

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
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    hasCube[x, y] = board[x, y].HasValue;
                }
            }

            ClearFlights();
            StopShake();
            pendingHits.Clear();
            pendingRetracts.Clear();
            flippingMarks.Clear();
            System.Array.Clear(elementShotsInFlight, 0, elementShotsInFlight.Length);
            System.Array.Clear(isHiddenOnLanding, 0, isHiddenOnLanding.Length);
            for (var i = 0; i < hammerFlights.Count; i++)
            {
                hammerFlights[i].Hide();
            }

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
                            ColorOf(board.PipeCurrentColor(i)), board.ElementHitsLeft(i), element.HitCount);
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
                        var config = effects.Config;
                        keyAt[i].ShowOnBoard(
                            CellToWorld(element.X, element.Y), ElementMarks.IconSize(cellSize, config.KeyCellScale, config.KeyMinWorldSize));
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

                        snakeAt[i].Show(snakePath, board.SnakeLength(i), cellSize, ColorOf(element.Color.Value));
                    }

                    continue;
                }

                if (element.Type == ElementType.Ice)
                {
                    // Opaque over its Cells while unbroken (D42); a restart's level kill already ended any shatter.
                    if (board.IsElementRemoved(i))
                    {
                        elementPool[i].Hide();
                    }
                    else
                    {
                        elementPool[i].ShowIce(ElementCenter(element), element.Width, element.Height, cellSize, board.ElementHitsLeft(i), element.HitCount);
                    }

                    continue;
                }

                if (element.Type == ElementType.Plank)
                {
                    // Opaque over its Cells while unbroken, like Ice (D56).
                    if (board.IsElementRemoved(i))
                    {
                        elementPool[i].Hide();
                    }
                    else
                    {
                        elementPool[i].ShowPlank(ElementCenter(element), element.Width, element.Height, cellSize, board.ElementHitsLeft(i), element.HitCount);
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
                    ElementCenter(element), element.Width, element.Height, cellSize, ColorOf(element.Color.Value), board.ElementHitsLeft(i),
                    element.HitCount);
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
                view.Show(CellToWorld(x, y), cellSize * Layout.CubeFillFraction, ColorOf(color.Value));
            }
            else
            {
                view.Hide();
            }
        }

        /// <summary>Shows Ice Block <paramref name="elementId"/>'s new count (IceCountChanged; never after it broke).</summary>
        public void SetIceCount(int elementId, int countLeft) => elementPool[elementId].SetHits(countLeft);

        /// <summary>
        /// Ice Block <paramref name="elementId"/> broke (IceBroken, D42): the Cubes
        /// under it show at once as <paramref name="board"/> holds them, the slab
        /// goes, and its shards fly apart over them (Module 22).
        /// </summary>
        public void BreakIce(int elementId, BoardView board)
        {
            var ice = elements[elementId];
            foreach (var cell in ice.Cells)
            {
                ShowCube(cell.X, cell.Y, board);
            }

            elementPool[elementId].Hide();
            effects.ShatterIce(ElementCenter(ice), ice.Width, ice.Height, cellSize);
        }

        /// <summary>
        /// HammerLaunched (D56): a Hammer leaves <paramref name="from"/>, drawn
        /// <paramref name="size"/> wide, and flies to the Plank's centre, landing at
        /// <paramref name="arrivalTick"/>. Nothing when the level has no Plank.
        /// </summary>
        public void BeginHammerFlight(Vector2 from, float size, int departureTick, int arrivalTick)
        {
            if (plankId < 0)
            {
                return;
            }

            for (var i = 0; i < hammerFlights.Count; i++)
            {
                if (!hammerFlights[i].IsFlying)
                {
                    hammerFlights[i].Begin(from, size, ElementCenter(elements[plankId]), departureTick, arrivalTick);
                    return;
                }
            }
        }

        /// <summary>Places every Hammer in the air at simulation time <paramref name="now"/>.</summary>
        public void RefreshHammerFlights(float now)
        {
            for (var i = 0; i < hammerFlights.Count; i++)
            {
                hammerFlights[i].RefreshFlight(now);
            }
        }

        /// <summary>
        /// PlankCountChanged (D56): the Hammer that was due first lands and goes,
        /// the Plank shows <paramref name="countLeft"/> and punches; at 0 PlankBroken follows.
        /// </summary>
        public void LandHammer(int elementId, int countLeft)
        {
            var landing = -1;
            for (var i = 0; i < hammerFlights.Count; i++)
            {
                if (hammerFlights[i].IsFlying && (landing < 0 || hammerFlights[i].ArrivalTick < hammerFlights[landing].ArrivalTick))
                {
                    landing = i;
                }
            }

            if (landing >= 0)
            {
                hammerFlights[landing].Hide();
            }

            elementPool[elementId].SetHits(countLeft);
            var config = effects.Config;
            elementPool[elementId].Punch(config.PlankLandPunch, config.PlankLandPunchSeconds);
        }

        /// <summary>
        /// The Plank broke (PlankBroken, D56): the Cubes under it show at once as
        /// <paramref name="board"/> holds them, the slab goes, and its pieces fly apart as Ice's do.
        /// </summary>
        public void BreakPlank(int elementId, BoardView board)
        {
            var plank = elements[elementId];
            foreach (var cell in plank.Cells)
            {
                ShowCube(cell.X, cell.Y, board);
            }

            elementPool[elementId].Hide();
            effects.ShatterPlank(ElementCenter(plank), plank.Width, plank.Height, cellSize);
        }

        /// <summary>
        /// A Shooter destroyed the Cube at <paramref name="cell"/> (CubeDestroyed):
        /// it stays drawn while its projectile flies (D52). A refilled Cube still
        /// flying to the Cell lands at once, so the shot never aims at an empty Cell.
        /// Call <see cref="LandCubeHit"/> when the projectile lands.
        /// </summary>
        public void BeginCubeHit(Coord cell)
        {
            if (flights.Cancel(cell))
            {
                cubeAt[cell.X, cell.Y]?.Show(CellToWorld(cell.X, cell.Y), cellSize * Layout.CubeFillFraction, flightColor[cell.X, cell.Y]);
            }

            if (shakeCell == cell)
            {
                StopShake();
            }

            ReleaseMark(cell.X, cell.Y);
            pendingHits.Add(cell);
        }

        /// <summary>
        /// The projectile aimed at <paramref name="cell"/> landed: the Cube pops
        /// with its debris, and the Cell then shows what the simulation holds
        /// unless another projectile is still on its way there.
        /// </summary>
        public void LandCubeHit(Coord cell)
        {
            var stillFlying = pendingHits.Land(cell);
            PopCube(cell);
            if (stillFlying == 0)
            {
                ShowSettledCube(cell);
            }
        }

        /// <summary>
        /// Super Shooter's sweep reached the Cube at <paramref name="cell"/> (its
        /// CubeDestroyed came in the use tick): it pops at once, without a
        /// projectile, instead of the old flash.
        /// </summary>
        public void SweepCube(Coord cell)
        {
            flights.Cancel(cell);
            if (shakeCell == cell)
            {
                StopShake();
            }

            ReleaseMark(cell.X, cell.Y);
            PopCube(cell);
            if (pendingHits.Count(cell) == 0)
            {
                ShowSettledCube(cell);
            }
        }

        // The Cube drawn at the Cell pops in its colour, with debris; only the debris when no Cube is drawn there.
        private void PopCube(Coord cell)
        {
            var view = cubeAt[cell.X, cell.Y];
            if (view == null)
            {
                return;
            }

            var config = effects.Config;
            effects.Pop(CellToWorld(cell.X, cell.Y), cellSize, view.Color, cell, view.IsShown, config.DebrisCount);
        }

        /// <summary>
        /// The simulation destroyed the Cube at <paramref name="cell"/> (every CubeDestroyed, a shot's or Super
        /// Shooter's): the view's Cube-presence grid forgets it until a CubeRefilled brings one back (R4).
        /// </summary>
        public void NoteCubeDestroyed(Coord cell) => hasCube[cell.X, cell.Y] = false;

        /// <summary>True while a Cube is drawn at Cell (x, y) (Module 49 Play Mode test: the flight's end state).</summary>
        public bool IsCubeShown(int x, int y) => cubeAt[x, y] != null && cubeAt[x, y].IsShown;

        // No projectile is flying to the Cell any more: it shows a Cube if the events left one there (a Pipe refilled
        // it while the hit was in flight, R4) and no refill flight is still bringing it; that Cube scales in like a
        // refill landing, in the refill's Colour. A Cell that was hit was revealed first (D39) and a refill never
        // hides one, and no hit reaches a covered Cell, so neither needs a check.
        private void ShowSettledCube(Coord cell)
        {
            var view = cubeAt[cell.X, cell.Y];
            if (view == null)
            {
                return;
            }

            if (!PendingCubeHits.IsCubeShown(0, hasCube[cell.X, cell.Y], flights.IsFlying(cell)))
            {
                view.Hide();
                return;
            }

            view.PopIn(
                CellToWorld(cell.X, cell.Y), cellSize * Layout.CubeFillFraction, flightColor[cell.X, cell.Y], effects.Config.RefillPopInSeconds);
        }

        /// <summary>
        /// A hidden Surprise Cube at <paramref name="cell"/> shows its Color for
        /// good (SurpriseRevealed, D39): it flips (Module 22), turning to
        /// <paramref name="color"/> at the middle, and its "?" narrows with it and
        /// goes there (<see cref="AnimateFlips"/>).
        /// </summary>
        public void RevealSurprise(Coord cell, ColorId color)
        {
            var view = cubeAt[cell.X, cell.Y];
            if (view == null)
            {
                ReleaseMark(cell.X, cell.Y);
                return;
            }

            view.Flip(ColorOf(color), effects.Config.SurpriseFlipSeconds);
            if (markAt[cell.X, cell.Y] != null && view.FlipProgress < 0.5f)
            {
                flippingMarks.Add(cell);
            }
            else
            {
                ReleaseMark(cell.X, cell.Y);
            }
        }

        /// <summary>Narrows each flipping Cube's "?" with it and releases it at the flip's middle.</summary>
        public void AnimateFlips()
        {
            for (var i = flippingMarks.Count - 1; i >= 0; i--)
            {
                var cell = flippingMarks[i];
                var mark = markAt[cell.X, cell.Y];
                var view = cubeAt[cell.X, cell.Y];
                var progress = view != null && view.IsShown ? view.FlipProgress : 1f;
                if (mark == null || progress >= 0.5f)
                {
                    ReleaseMark(cell.X, cell.Y);
                    flippingMarks.RemoveAt(i);
                    continue;
                }

                mark.transform.localScale = new Vector3(markSize * EffectCurves.FlipScaleX(progress), markSize, 1f);
            }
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
            if (shakeElapsed >= effects.Config.RejectShakeSeconds)
            {
                StopShake();
                return;
            }

            var cell = shakeCell.Value;
            var position = CellToWorld(cell.X, cell.Y);
            position.x += EffectCurves.ShakeOffset(shakeElapsed, effects.Config.RejectShakeSeconds, Layout.RejectShakeCycles, Layout.RejectShakeAmplitude);
            cubeAt[cell.X, cell.Y].Move(position);
            var mark = markAt[cell.X, cell.Y];
            if (mark != null)
            {
                mark.transform.localPosition = MarkPosition(position);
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
                mark.transform.localPosition = MarkPosition(home);
            }
        }

        // Refilled Cubes in flight and debris share the marks' sorting order; the marks are a step farther from the
        // camera, so what flies passes over the "?" (Module 54).
        private static Vector3 MarkPosition(Vector2 position) => new Vector3(position.x, position.y, Layout.SharedOrderDepthStep);

        // Puts a pooled "?" on the hidden Surprise Cube at (x, y).
        private void ShowMark(int x, int y)
        {
            if (markAt[x, y] != null)
            {
                return;
            }

            // Build made one mark per Surprise Cell (R8), so the pool never runs dry; nothing is created during play.
            if (freeMarks.Count == 0)
            {
                return;
            }

            var mark = freeMarks.Pop();

            mark.transform.localPosition = MarkPosition(CellToWorld(x, y));
            mark.transform.localScale = new Vector3(markSize, markSize, 1f);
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

            // The destroyed Cube stays until its projectile lands (same Colour: a Pipe refills its own).
            if (pendingHits.Count(cell) == 0)
            {
                cubeAt[cell.X, cell.Y]?.Hide();
            }

            hasCube[cell.X, cell.Y] = true;
            var pipeElement = elements[pipeElementId];
            flightFrom[cell.X, cell.Y] = ElementCenter(pipeElement) + PipeView.HoleOffset(sprites.Art.PipeHoleCenter, pipeElement.Width, pipeElement.Height) * cellSize;
            flightColor[cell.X, cell.Y] = ColorOf(color);

            // RefillFlightPoolSize bounds the flights in the air, so a sprite is always free; should one not be, the
            // Cube shows at once instead of flying (an exhausted pool skips the effect, D52).
            if (flights.IsFlying(cell) || flights.Count < flightSprites.Count)
            {
                flights.Start(cell);
            }
            else if (pendingHits.Count(cell) == 0)
            {
                cubeAt[cell.X, cell.Y]?.Show(CellToWorld(cell.X, cell.Y), cellSize * Layout.CubeFillFraction, flightColor[cell.X, cell.Y]);
            }
        }

        /// <summary>
        /// Pipe <paramref name="pipeElementId"/> moved to a later stage
        /// (PipeStageChanged, D47): it shows <paramref name="color"/>, with a
        /// flash when that is a new Colour, and <paramref name="totalLeft"/>.
        /// </summary>
        public void SetPipeStage(int pipeElementId, ColorId color, int totalLeft)
        {
            pipeAt[pipeElementId]?.SetStage(ColorOf(color), totalLeft);
        }

        /// <summary>
        /// Advances the refill flights by
        /// <paramref name="deltaSeconds"/> and shows each Cube that landed,
        /// scaling in; a Cell whose hit is still in flight keeps its Cube and is
        /// settled when the projectile lands. Returns how many refilled Cubes
        /// popped in this call (the refill sound, Module 23).
        /// </summary>
        public int AnimateRefills(float deltaSeconds)
        {
            landedFlights.Clear();
            flights.Advance(deltaSeconds, landedFlights);
            var poppedIn = 0;
            for (var i = 0; i < landedFlights.Count; i++)
            {
                var cell = landedFlights[i];
                if (pendingHits.Count(cell) == 0)
                {
                    cubeAt[cell.X, cell.Y]?.PopIn(
                        CellToWorld(cell.X, cell.Y), cellSize * Layout.CubeFillFraction, flightColor[cell.X, cell.Y], effects.Config.RefillPopInSeconds);
                    poppedIn++;
                }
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

            return poppedIn;
        }

        /// <summary>
        /// A Shooter hit element <paramref name="elementId"/> (ElementHit): a
        /// projectile is on its way, so a last hit leaves the element drawn until
        /// it lands. Call before <see cref="HitElement"/>, and <see cref="LandElementHit"/> on landing.
        /// </summary>
        public void BeginElementHit(int elementId)
        {
            if (elementId >= 0 && elementId < elementShotsInFlight.Length)
            {
                elementShotsInFlight[elementId]++;
                pendingRetracts.AddShot(elementId);
            }
        }

        /// <summary>
        /// The projectile aimed at element <paramref name="elementId"/> landed on
        /// <paramref name="cell"/>: the element squashes and throws debris in its
        /// Colour; after its last hit, once nothing more is flying to it, it hides.
        /// Returns true when this landing removed a Hard Pixel (it sounds like a
        /// Cube pop; every other element landing sounds as a hit, Module 23).
        /// </summary>
        public bool LandElementHit(int elementId, Coord cell)
        {
            if (elementId < 0 || elementId >= elementShotsInFlight.Length)
            {
                return false;
            }

            if (elementShotsInFlight[elementId] > 0)
            {
                elementShotsInFlight[elementId]--;
            }

            // This projectile's Door or Snake step, held back since its DoorRetracted or SnakeRetracted.
            var step = pendingRetracts.Land(elementId);
            if (step != PendingRetracts.NoStep)
            {
                doorAt[elementId]?.Retract(step);
                snakeAt[elementId]?.Retract(step);
            }

            var config = effects.Config;
            var element = elements[elementId];
            if (doorAt[elementId] != null)
            {
                doorAt[elementId].Punch(config.ElementHitPunch, config.ElementHitPunchSeconds);
            }
            else if (snakeAt[elementId] != null)
            {
                snakeAt[elementId].Punch(config.ElementHitPunch, config.ElementHitPunchSeconds);
            }
            else
            {
                elementPool[elementId].Punch(config.ElementHitPunch, config.ElementHitPunchSeconds);
            }

            if (element.Color.HasValue)
            {
                var color = ColorOf(element.Color.Value);
                effects.Pop(CellToWorld(cell.X, cell.Y), cellSize, color, cell, false, config.ElementDebrisCount);
            }

            if (elementShotsInFlight[elementId] == 0 && isHiddenOnLanding[elementId])
            {
                isHiddenOnLanding[elementId] = false;
                HideElement(elementId);
                return element.Type == ElementType.HardPixel;
            }

            return false;
        }

        /// <summary>
        /// Shows element <paramref name="elementId"/>'s new hit count; at 0 the
        /// element hides, once the projectiles flying to it have landed
        /// (<see cref="BeginElementHit"/>). The hit Cell no longer flashes (Module 22).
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
            else if (elementShotsInFlight[elementId] > 0)
            {
                isHiddenOnLanding[elementId] = true;
            }
            else
            {
                HideElement(elementId);
            }
        }

        /// <summary>
        /// Door <paramref name="elementId"/> is <paramref name="newLength"/> cells now (DoorRetracted):
        /// its bar eases there when the projectile of the hit lands (Module 22), or at once with none in flight.
        /// </summary>
        public void RetractDoor(int elementId, int newLength)
        {
            if (!pendingRetracts.SetLatestLength(elementId, newLength))
            {
                doorAt[elementId]?.Retract(newLength);
            }
        }

        /// <summary>Advances every Door's shrink lerp by <paramref name="deltaSeconds"/>.</summary>
        public void AnimateDoors(float deltaSeconds)
        {
            for (var i = 0; i < doorPool.Count; i++)
            {
                doorPool[i].Animate(deltaSeconds);
            }
        }

        /// <summary>
        /// Snake <paramref name="elementId"/> is <paramref name="newLength"/> cells now (SnakeRetracted):
        /// its head eases back when the projectile of the hit lands (Module 22), or at once with none in flight.
        /// </summary>
        public void RetractSnake(int elementId, int newLength)
        {
            if (!pendingRetracts.SetLatestLength(elementId, newLength))
            {
                snakeAt[elementId]?.Retract(newLength);
            }
        }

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

        private Color ColorOf(ColorId color) => colors[color.Value];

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

            // Its line's distance from the nearer Board edge across it: 0 for the outer Door of a stack (Module 28).
            var stackDepth = isHorizontal
                ? Mathf.Min(door.Y, board.Height - 1 - door.Y)
                : Mathf.Min(door.X, board.Width - 1 - door.X);
            doorAt[i].Show(
                CellToWorld(housingX, housingY),
                towardFarEnd,
                board.DoorLength(i),
                cellSize,
                ColorOf(door.Color.Value),
                board.ElementHitsLeft(i),
                door.HitCount,
                stackDepth);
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
    }
}
